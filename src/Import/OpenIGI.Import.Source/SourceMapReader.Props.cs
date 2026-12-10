using OpenIGI.Core.Numerics;
using OpenIGI.Import.Scene;
using OpenIGI.Import.Sources;
using static OpenIGI.Import.Source.LittleEndian;

namespace OpenIGI.Import.Source;

/// <summary>A model a map places: the static props compiled into it, and the prop entities drawn where they stand.</summary>
/// <param name="Model">The model's path, as the map names it.</param>
/// <param name="Origin">Where it stands, in map units.</param>
/// <param name="Angles">How it is turned: pitch, yaw and roll, in degrees.</param>
/// <param name="Skin">Its skin.</param>
/// <param name="Solid">Whether it is solid.</param>
internal readonly record struct PlacedProp(string Model, Vector3d Origin, Vector3d Angles, int Skin, bool Solid);

public static partial class SourceMapReader
{
    // Prop entities stand where the map puts them, closed and at rest: doors shut, physics props unmoved.
    private static readonly HashSet<string> PropEntities = new(StringComparer.OrdinalIgnoreCase)
    {
        "prop_dynamic", "prop_dynamic_override", "prop_physics", "prop_physics_override", "prop_physics_multiplayer", "prop_door_rotating",
    };

    /// <summary>Reads the static props compiled into a map: its <c>sprp</c> game lump.</summary>
    /// <param name="map">The map.</param>
    /// <returns>The props.</returns>
    /// <remarks>
    /// The lump is the model names (128 bytes each), the leaves the props stand in, then the props. Every version starts each
    /// prop the same way -- origin, angles, model, first leaf, leaf count, solid, flags, skin -- and only adds after it, so a
    /// prop's size is taken from the lump and only that common start is read.
    /// </remarks>
    internal static List<PlacedProp> StaticProps(Vbsp map)
    {
        List<PlacedProp> props = [];
        if (!map.GameLumps.TryGetValue("sprp", out (int Version, ReadOnlyMemory<byte> Data) lump))
        {
            return props;
        }

        ReadOnlySpan<byte> data = lump.Data.Span;
        int names = data.Length >= 4 ? I(data) : -1;
        if (names < 0 || !Holds(data, 4, names * 128L))
        {
            return props;
        }

        string[] models = new string[names];
        for (int n = 0; n < names; n++)
        {
            models[n] = Text(data.Slice(4 + (n * 128), 128), 0);
        }

        int at = 4 + (names * 128);
        int leaves = Holds(data, at, 4) ? I(data[at..]) : -1;
        at += 4 + (leaves * 2);
        int count = leaves >= 0 && Holds(data, at, 4) ? I(data[at..]) : 0;
        at += 4;
        int size = count > 0 ? (data.Length - at) / count : 0;
        if (size < 36)
        {
            return props;
        }

        for (int i = 0; i < count; i++)
        {
            ReadOnlySpan<byte> prop = data.Slice(at + (i * size), size);
            int model = U(prop[24..]);
            if (model < names)
            {
                props.Add(new PlacedProp(models[model], V(prop), V(prop[12..]), I(prop[32..]), prop[30] != 0));
            }
        }

        return props;
    }

    private static IEnumerable<PlacedProp> EntityProps(IEnumerable<MapEntity> entities) =>
        entities.Where(static e => PropEntities.Contains(e.ClassName) && (e.Get("model") ?? string.Empty).EndsWith(".mdl", StringComparison.OrdinalIgnoreCase))
            .Select(static e => new PlacedProp(
                e.Get("model")!,
                e.Point("origin") ?? Vector3d.Zero,
                e.Point("angles") ?? new Vector3d(0, e.Yaw, 0),
                e.Int("skin"),
                !e.ClassName.StartsWith("prop_dynamic", StringComparison.OrdinalIgnoreCase) || e.Int("solid", 6) != 0));

    private static string ModelPath(string model)
    {
        string path = model.Replace('\\', '/').TrimStart('/').ToLowerInvariant();
        return path.StartsWith("models/", StringComparison.Ordinal) ? path : "models/" + path;
    }

    private sealed partial class Builder
    {
        // Bigger render meshes than this are not made solid triangle by triangle when a model has no physics hull.
        private const int MostSolidTriangles = 4096;

        private readonly Dictionary<(string Model, int Skin, bool Solid), int> _propMeshOf = [];

        public List<ImportedMesh> PropMeshes { get; } = [];

        public List<ImportedProp> Props { get; } = [];

        public List<string> MissingModels { get; } = [];

        public void AddProps(SourceFiles files, IEnumerable<PlacedProp> placed, CancellationToken cancel)
        {
            foreach (PlacedProp prop in placed)
            {
                cancel.ThrowIfCancellationRequested();
                if (!InPlay([prop.Origin]))
                {
                    continue;
                }

                string model = ModelPath(prop.Model);
                if (!_propMeshOf.TryGetValue((model, prop.Skin, prop.Solid), out int mesh))
                {
                    mesh = PropMesh(files, model, prop.Skin, prop.Solid);
                    _propMeshOf.Add((model, prop.Skin, prop.Solid), mesh);
                }

                if (mesh >= 0)
                {
                    const double degrees = Math.PI / 180;
                    Matrix3f turn = Matrix3f.FromEngineEulerAngles((float)(prop.Angles.Z * degrees), (float)(prop.Angles.X * degrees), (float)(prop.Angles.Y * degrees));
                    Props.Add(new ImportedProp(mesh, Metres(prop.Origin), turn));
                }
            }
        }

        // A model's mesh in metres in its own frame, drawn and (when solid) collided with; -1 when its files are not found.
        private int PropMesh(SourceFiles files, string model, int skin, bool solid)
        {
            string stem = model[..^4];
            byte[]? mdl = files.Find(model);
            byte[]? vvd = mdl is null ? null : files.Find(stem + ".vvd");
            byte[]? vtx = vvd is null ? null : files.Find(stem + ".dx90.vtx") ?? files.Find(stem + ".dx80.vtx") ?? files.Find(stem + ".sw.vtx");
            if (mdl is null || vvd is null || vtx is null || StudioModel.Read(mdl, vvd, vtx, skin) is not { } studio || studio.Triangles.Count == 0)
            {
                MissingModels.Add(model);
                return -1;
            }

            (int Material, SurfaceKind Surface)[] materials = [.. studio.Materials.Select(names => PropMaterial(files, names))];
            ImportedMesh mesh = new(model);
            for (int i = 0; i < studio.Positions.Count; i++)
            {
                mesh.Vertices.Add(new ImportedVertex(Metres(studio.Positions[i]), studio.Normals[i].Normalized().ToVector3f(), studio.Uvs[i].U, studio.Uvs[i].V));
            }

            Dictionary<SurfaceKind, int> votes = [];
            foreach ((int a, int b, int c, int slot) in studio.Triangles)
            {
                (int material, SurfaceKind surface) = (uint)slot < (uint)materials.Length ? materials[slot] : (-1, SurfaceKind.Concrete);
                if (material >= 0)
                {
                    mesh.Triangles.Add(new ImportedTriangle(a, b, c, material));
                    votes[surface] = votes.GetValueOrDefault(surface) + 1;
                }
            }

            if (solid)
            {
                SurfaceKind surface = votes.Count > 0 ? votes.MaxBy(static v => v.Value).Key : SurfaceKind.Concrete;
                foreach ((Vector3d a, Vector3d b, Vector3d c) in Solid(files, stem, studio, mesh))
                {
                    mesh.Collision.Add(new CollisionTriangle(a, b, c, surface, CollisionRole.Solid));
                }
            }

            PropMeshes.Add(mesh);
            return PropMeshes.Count - 1;
        }

        // The physics hull when the model has one; else the drawn mesh when it is small enough; else the box it fits in.
        private static IEnumerable<(Vector3d A, Vector3d B, Vector3d C)> Solid(SourceFiles files, string stem, StudioModel studio, ImportedMesh mesh)
        {
            // The hull's solids are kept in their bones' frames, which are the model's only for one bone at rest (a static prop);
            // and a hull that strays from what is drawn (a handful of models keep theirs turned) is not trusted either.
            if (studio.PhysicsInModelFrame && files.Find(stem + ".phy") is { } phy && PhysicsModel.Read(phy) is { Count: > 0 } hull && Covers(mesh, hull))
            {
                return hull;
            }

            if (mesh.Triangles.Count <= MostSolidTriangles)
            {
                return mesh.Triangles.Select(t => (mesh.Vertices[t.A].Position, mesh.Vertices[t.B].Position, mesh.Vertices[t.C].Position));
            }

            return Box(Metres(studio.HullMin), Metres(studio.HullMax));
        }

        // Whether a hull lies over what is drawn, give or take a tenth of the drawn size (at least 15 cm).
        private static bool Covers(ImportedMesh mesh, List<(Vector3d A, Vector3d B, Vector3d C)> hull)
        {
            (Vector3d min, Vector3d max) = Bounds(mesh.Vertices.Select(static v => v.Position));
            (Vector3d hmin, Vector3d hmax) = Bounds(hull.SelectMany(static t => new[] { t.A, t.B, t.C }));
            double slack = Math.Max(0.15, (max - min).Length * 0.1);
            return hmin.X >= min.X - slack && hmin.Y >= min.Y - slack && hmin.Z >= min.Z - slack
                && hmax.X <= max.X + slack && hmax.Y <= max.Y + slack && hmax.Z <= max.Z + slack;
        }

        private static (Vector3d Min, Vector3d Max) Bounds(IEnumerable<Vector3d> points)
        {
            Vector3d min = new(double.MaxValue), max = new(double.MinValue);
            foreach (Vector3d p in points)
            {
                min = new Vector3d(Math.Min(min.X, p.X), Math.Min(min.Y, p.Y), Math.Min(min.Z, p.Z));
                max = new Vector3d(Math.Max(max.X, p.X), Math.Max(max.Y, p.Y), Math.Max(max.Z, p.Z));
            }

            return (min, max);
        }

        // The box's twelve triangles, each turned away from its middle.
        private static IEnumerable<(Vector3d, Vector3d, Vector3d)> Box(Vector3d min, Vector3d max)
        {
            Vector3d middle = (min + max) * 0.5;
            Vector3d P(int i) => new((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
            int[][] faces = [[0, 2, 3, 1], [4, 5, 7, 6], [0, 1, 5, 4], [2, 6, 7, 3], [0, 4, 6, 2], [1, 3, 7, 5]];
            foreach (int[] f in faces)
            {
                foreach ((Vector3d a, Vector3d b, Vector3d c) in new[] { (P(f[0]), P(f[1]), P(f[2])), (P(f[0]), P(f[2]), P(f[3])) })
                {
                    bool outwards = Vector3d.Dot(Vector3d.Cross(b - a, c - a), ((a + b + c) / 3) - middle) >= 0;
                    yield return outwards ? (a, b, c) : (a, c, b);
                }
            }
        }

        // The first of a model material's names that a file holds; failing all, the first, drawn as missing.
        private (int Material, SurfaceKind Surface) PropMaterial(SourceFiles files, string[] names)
        {
            foreach (string name in names)
            {
                if (files.Material(name) is { } source)
                {
                    return source.IsTool ? (-1, source.Surface) : (Material(source.Name, source), source.Surface);
                }
            }

            string first = names.FirstOrDefault() ?? "missing";
            return (Material(first, null), Surfaces.Of(null, first));
        }
    }
}
