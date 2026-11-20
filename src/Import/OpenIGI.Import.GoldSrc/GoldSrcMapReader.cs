using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using OpenIGI.Core.Numerics;
using OpenIGI.Import.Scene;
using OpenIGI.Import.Sources;

namespace OpenIGI.Import.GoldSrc;

/// <summary>Reads a Counter-Strike 1.6 map (a Half-Life engine BSP, version 30) into an <see cref="ImportedScene"/>.</summary>
/// <remarks>
/// <para>
/// <b>Drawn:</b> the world's faces and those of the brush entities that are seen (walls, doors at rest, breakables, fences),
/// each as its edges walk it, turned to face front counter-clockwise. A tool texture -- sky, clip, trigger, origin, hint,
/// skip, null -- is not drawn. A <c>{</c> texture is cut out where its palette index is 255; an entity drawn see-through
/// (render mode texture or colour with an amount under 255) is translucent, one drawn additive is additive, one drawn solid
/// (mode 4) is cut out.
/// </para>
/// <para>
/// <b>Solid:</b> hull 0's solid leaves for rounds and bodies alike, and the player clips hull 1 still holds for bodies only
/// (<see cref="GoldSrcHulls"/>). Each solid face is made of what the drawn face on its plane is made of, by the game's own
/// <c>sound/materials.txt</c>; a breakable is made of its <c>material</c>.
/// </para>
/// <para>
/// <b>Played for:</b> the 1.6 spawns -- <c>info_player_deathmatch</c> is a terrorist (the attackers), <c>info_player_start</c>
/// a counter-terrorist -- placed at their feet (the entity stands at the centre of the 72-unit player); bomb targets and buy
/// zones by their brushes' boxes, or around a point for the point kinds; hostages and rescue zones; the sun from
/// <c>light_environment</c>; and the sky's name. A map with no buy zone buys around each side's starts, as the game does.
/// </para>
/// <para>Units are inches, the world right-handed with Z up, so a point is scaled to metres and nothing more.</para>
/// </remarks>
public static partial class GoldSrcMapReader
{
    /// <summary>The source game a scene read here names.</summary>
    public const string Game = "cs16";

    /// <summary>What a fingerprint names the reader as: a change that alters what it builds changes this too.</summary>
    public const string ReaderVersion = "goldsrc-1";

    /// <summary>Metres in a map unit.</summary>
    public const double MetresPerUnit = 0.0254;

    private const double FeetBelowOrigin = 36;
    private const double PointSiteHalfWidth = 96, PointSiteHalfHeight = 72, ImplicitBuyReach = 200;

    private static readonly HashSet<string> ToolTextures = new(StringComparer.OrdinalIgnoreCase)
    {
        "sky", "clip", "origin", "aaatrigger", "null", "hint", "skip", "bevel", "noclip", "clipbevel", "black_hidden",
    };

    // Brush entities that are seen; of them, those not solid.
    private static readonly HashSet<string> Drawn = new(StringComparer.OrdinalIgnoreCase)
    {
        "func_wall", "func_wall_toggle", "func_breakable", "func_pushable", "func_door", "func_door_rotating", "func_rotating",
        "func_illusionary", "func_water", "func_conveyor", "func_plat", "func_platrot", "func_train", "func_tracktrain",
        "func_button", "func_rot_button", "func_vehicle", "func_guntarget", "func_pendulum", "momentary_door", "momentary_rot_button",
    };

    private static readonly HashSet<string> NotSolid = new(StringComparer.OrdinalIgnoreCase) { "func_illusionary", "func_water" };

    /// <summary>Gets whether a file is a map this reads.</summary>
    /// <param name="head">The file's first bytes.</param>
    /// <returns><see langword="true"/> for a version 30 map.</returns>
    public static bool CanRead(ReadOnlySpan<byte> head) => Bsp30.Is(head);

    /// <summary>Reads a map, finding its textures in the game folders around it.</summary>
    /// <param name="path">The <c>.bsp</c>.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>The scene.</returns>
    /// <exception cref="InvalidDataException">The file is not a version 30 map.</exception>
    public static ImportedScene Read(string path, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(path);
        byte[] bytes = File.ReadAllBytes(path);
        return Read(Path.GetFileNameWithoutExtension(path), bytes, new GoldSrcFiles(GoldSrcFiles.FoldersFor(path, SteamLibraries.Installed("Half-Life"))), cancel);
    }

    /// <summary>Reads a map from its bytes, finding its textures in the given folders.</summary>
    /// <param name="name">The map's name.</param>
    /// <param name="bytes">The <c>.bsp</c>.</param>
    /// <param name="folders">The folders its files are searched in.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>The scene.</returns>
    public static ImportedScene Read(string name, byte[] bytes, IReadOnlyList<string> folders, CancellationToken cancel = default) =>
        Read(name, bytes, new GoldSrcFiles(folders), cancel);

    private static ImportedScene Read(string name, byte[] bytes, GoldSrcFiles files, CancellationToken cancel)
    {
        Bsp30 map = Bsp30.Read(bytes);
        IReadOnlyList<MapEntity> entities = MapEntityText.Read(map.Entities.Span);
        MapEntity world = entities.FirstOrDefault(static e => e.ClassName.Equals("worldspawn", StringComparison.OrdinalIgnoreCase))
            ?? new MapEntity(new Dictionary<string, string>());
        IReadOnlyList<Wad3> archives = files.Archives(world.Get("wad"));
        GoldSrcMaterialTypes types = files.MaterialTypes();

        Builder builder = new(map, archives, types);
        builder.AddModel(0, Vector3d.Zero, MaterialBlend.Opaque, solid: true, breakable: null);
        foreach (MapEntity entity in entities)
        {
            cancel.ThrowIfCancellationRequested();

            // A part that moves or breaks keeps its model to itself (GoldSrcLogic); the rest join the world.
            if (Drawn.Contains(entity.ClassName) && !GoldSrcLogic.OwnModels.Contains(entity.ClassName)
                && ModelOf(entity) is int model and > 0 && model < map.Models.Length)
            {
                builder.AddModel(model, entity.Point("origin") ?? Vector3d.Zero, BlendOf(entity), !NotSolid.Contains(entity.ClassName),
                    entity.ClassName.Equals("func_breakable", StringComparison.OrdinalIgnoreCase) ? entity.Int("material") : null);
            }
        }

        cancel.ThrowIfCancellationRequested();
        builder.AddClips();

        ImportedScene scene = new()
        {
            Name = name,
            SourceGame = Game,
            Fingerprint = Fingerprint(bytes, files.Read),
            Sky = world.Get("skyname"),
        };
        GoldSrcLogic.Read(map, entities, scene, (model, origin, pivot, entity) => builder.PartMesh(
            model,
            origin,
            pivot,
            BlendOf(entity),
            entity.ClassName.Equals("func_breakable", StringComparison.OrdinalIgnoreCase) ? entity.Int("material") : null,
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{entity.ClassName} *{model}")));

        // The parts' own shapes add their pictures too: the scene takes them all once every shape is built.
        scene.Textures.AddRange(builder.Textures);
        scene.Materials.AddRange(builder.Materials);
        GoldSrcShards.Attach(scene, files);
        scene.World.Add(builder.Mesh);
        AddPlay(scene, map, entities);
        scene.SettleSpawns();
        scene.FitLadders();
        scene.PadWalls();
        scene.AddSkyAndFloor();
        return scene;
    }

    private static int? ModelOf(MapEntity entity) =>
        entity.Get("model") is ['*', .. string digits] && int.TryParse(digits, System.Globalization.CultureInfo.InvariantCulture, out int model) ? model : null;

    private static MaterialBlend BlendOf(MapEntity entity)
    {
        int mode = entity.Int("rendermode");
        int amount = entity.Int("renderamt", 255);
        return mode switch
        {
            4 => MaterialBlend.CutOut,
            5 => MaterialBlend.Additive,
            1 or 2 or 3 when amount < 255 => MaterialBlend.Translucent,
            _ => MaterialBlend.Opaque,
        };
    }

    // The starts, zones, hostages and sun.
    private static void AddPlay(ImportedScene scene, Bsp30 map, IReadOnlyList<MapEntity> entities)
    {
        foreach (MapEntity entity in entities)
        {
            Vector3d? origin = entity.Point("origin");
            switch (entity.ClassName.ToLowerInvariant())
            {
                case "info_player_deathmatch" when origin is { } at:
                    scene.Spawns.Add(new ImportedSpawn(Feet(at), entity.Yaw, TeamSide.Attackers));
                    break;
                case "info_player_start" when origin is { } at:
                    scene.Spawns.Add(new ImportedSpawn(Feet(at), entity.Yaw, TeamSide.Defenders));
                    break;
                case "func_bomb_target":
                    AddBrushZone(scene, map, entity, ZoneKind.BombSite, TeamSide.Defenders, SiteLabel(entity.Get("target") ?? entity.Get("targetname")));
                    break;
                case "info_bomb_target" when origin is { } at:
                    scene.Zones.Add(PointZone(at, ZoneKind.BombSite, TeamSide.Defenders, PointSiteHalfWidth, PointSiteHalfHeight, SiteLabel(entity.Get("targetname"))));
                    break;
                case "func_buyzone":
                    AddBrushZone(scene, map, entity, ZoneKind.BuyZone, entity.Int("team") switch { 1 => TeamSide.Attackers, 2 => TeamSide.Defenders, _ => TeamSide.Anyone }, null);
                    break;
                case "func_hostage_rescue":
                    AddBrushZone(scene, map, entity, ZoneKind.HostageRescue, TeamSide.Defenders, null);
                    break;
                case "info_hostage_rescue" when origin is { } at:
                    scene.Zones.Add(PointZone(at, ZoneKind.HostageRescue, TeamSide.Defenders, 128, 64, null));
                    break;
                case "hostage_entity" when origin is { } at:
                    scene.Hostages.Add(Metres(at));
                    break;
                case "light_environment":
                    scene.Sun = Sun(entity);
                    break;
            }
        }

        if (!scene.Zones.Any(static z => z.Kind == ZoneKind.BuyZone))
        {
            foreach (TeamSide side in new[] { TeamSide.Attackers, TeamSide.Defenders })
            {
                Vector3d[] starts = [.. scene.Spawns.Where(s => s.Side == side).Select(static s => s.Feet)];
                if (starts.Length > 0)
                {
                    double reach = ImplicitBuyReach * MetresPerUnit;
                    Vector3d min = new(starts.Min(static p => p.X) - reach, starts.Min(static p => p.Y) - reach, starts.Min(static p => p.Z) - 1);
                    Vector3d max = new(starts.Max(static p => p.X) + reach, starts.Max(static p => p.Y) + reach, starts.Max(static p => p.Z) + 3);
                    scene.Zones.Add(new ImportedZone(ZoneKind.BuyZone, side, min, max));
                }
            }
        }
    }

    private static void AddBrushZone(ImportedScene scene, Bsp30 map, MapEntity entity, ZoneKind kind, TeamSide side, string? label)
    {
        if (ModelOf(entity) is not int index || index <= 0 || index >= map.Models.Length)
        {
            return;
        }

        BspModel model = map.Models[index];
        Vector3d origin = entity.Point("origin") ?? Vector3d.Zero;
        scene.Zones.Add(new ImportedZone(kind, side, Metres(model.Min + origin), Metres(model.Max + origin), label));
    }

    private static ImportedZone PointZone(Vector3d at, ZoneKind kind, TeamSide side, double halfWidth, double halfHeight, string? label) =>
        new(kind, side, Metres(at - new Vector3d(halfWidth, halfWidth, halfHeight)), Metres(at + new Vector3d(halfWidth, halfWidth, halfHeight)), label);

    // "tgt_a", "BombTargetB", "b": the letter a site's name ends in, when it ends in one.
    private static string? SiteLabel(string? name) =>
        name is not null && SiteLetter().Match(name) is { Success: true } match ? match.Groups[1].Value.ToUpperInvariant() : null;

    private static ImportedSun Sun(MapEntity entity)
    {
        double pitch = entity.Numbers("pitch") is [double p, ..] ? p : entity.Numbers("angles") is [double ap, ..] ? -ap : -60;
        double yaw = entity.Yaw;
        double rp = pitch * Math.PI / 180, ry = yaw * Math.PI / 180;

        // The light travels along its facing; the sun is the other way.
        Vector3f towards = new((float)(-Math.Cos(rp) * Math.Cos(ry)), (float)(-Math.Cos(rp) * Math.Sin(ry)), (float)-Math.Sin(rp));
        double[] light = entity.Numbers("_light");
        Vector3f colour = light is [double r, double g, double b, ..] ? new Vector3f((float)(r / 255), (float)(g / 255), (float)(b / 255)) : Vector3f.One;
        float brightness = light is [_, _, _, double amount, ..] ? (float)amount : 200f;
        return new ImportedSun(towards.Normalized(), colour, brightness);
    }

    private static Vector3d Feet(Vector3d origin) => Metres(origin - new Vector3d(0, 0, FeetBelowOrigin));

    private static Vector3d Metres(Vector3d units) => units * MetresPerUnit;

    private static string Fingerprint(byte[] map, IReadOnlyList<(string Name, byte[] Hash)> files)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes(ReaderVersion));
        hash.AppendData(SHA256.HashData(map));
        foreach ((string name, byte[] fileHash) in files.DistinctBy(static f => f.Name).OrderBy(static f => f.Name, StringComparer.Ordinal))
        {
            hash.AppendData(Encoding.UTF8.GetBytes(name));
            hash.AppendData(fileHash);
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    [GeneratedRegex(@"(?:^|[_\s\-]|target)([ab])$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SiteLetter();

    // What the map's models become: drawn triangles with their materials, and solid ones made of what is drawn on them.
    private sealed class Builder(Bsp30 map, IReadOnlyList<Wad3> archives, GoldSrcMaterialTypes types)
    {
        private readonly Dictionary<int, int> _textureOf = [];
        private readonly Dictionary<(int Texture, MaterialBlend Blend, SurfaceKind Surface, bool TwoSided), int> _materialOf = [];
        private readonly GoldSrcHulls _hulls = new(map);
        private readonly SurfaceIndex _surfaces = new();

        public List<ImportedTexture> Textures { get; } = [];

        public List<ImportedMaterial> Materials { get; } = [];

        public ImportedMesh Mesh { get; } = new("world");

        public void AddModel(int index, Vector3d origin, MaterialBlend entityBlend, bool solid, int? breakable) =>
            AddModel(index, origin, entityBlend, solid, breakable, Mesh, Vector3d.Zero);

        // A part's own shape: its model drawn and solid, in a frame about its pivot.
        public ImportedMesh PartMesh(int index, Vector3d origin, Vector3d pivot, MaterialBlend entityBlend, int? breakable, string name)
        {
            ImportedMesh mesh = new(name);
            AddModel(index, origin, entityBlend, solid: true, breakable, mesh, pivot);
            return mesh;
        }

        public void AddClips()
        {
            foreach (Vector3d[] face in _hulls.ClipFaces(map.Models[0]))
            {
                AddSolid(face, SurfaceKind.Default, CollisionRole.PlayerClip, Mesh, Vector3d.Zero);
            }
        }

        private void AddModel(int index, Vector3d origin, MaterialBlend entityBlend, bool solid, int? breakable, ImportedMesh into, Vector3d pivot)
        {
            BspModel model = map.Models[index];
            for (int f = model.FirstFace; f < model.FirstFace + model.FaceCount && f < map.Faces.Length; f++)
            {
                AddFace(map.Faces[f], origin, entityBlend, breakable, into, pivot);
            }

            if (!solid)
            {
                return;
            }

            foreach (Vector3d[] face in _hulls.SolidFaces(model))
            {
                Vector3d[] placed = [.. face.Select(p => p + origin)];
                SurfaceKind surface = breakable is int material ? BreakableSurface(material) : _surfaces.At(placed);
                AddSolid(placed, surface, CollisionRole.Solid, into, pivot);
            }
        }

        private void AddFace(BspFace face, Vector3d origin, MaterialBlend entityBlend, int? breakable, ImportedMesh into, Vector3d pivot)
        {
            if (face.TexInfo < 0 || face.TexInfo >= map.TexInfo.Length || face.EdgeCount < 3)
            {
                return;
            }

            BspTexInfo info = map.TexInfo[face.TexInfo];
            if (info.Texture < 0 || info.Texture >= map.Textures.Length)
            {
                return;
            }

            BspTexture texture = map.Textures[info.Texture];
            if (ToolTextures.Contains(texture.Name) || texture.Name.StartsWith("sky", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            BspPlane plane = map.Planes[face.Plane];
            Vector3d normal = face.Back ? -plane.Normal : plane.Normal;
            Vector3d[] corners = [.. map.Corners(face).Select(p => p + origin)];

            // Edges walk a face clockwise seen from its front; the scene's front is counter-clockwise.
            if (Vector3d.Dot(PolygonNormal(corners), normal) < 0)
            {
                Array.Reverse(corners);
            }

            SurfaceKind surface = breakable is int material ? BreakableSurface(material) : types.Of(texture.Name);
            bool water = surface == SurfaceKind.Water;
            MaterialBlend blend = texture.Name.StartsWith('{') && entityBlend == MaterialBlend.Opaque ? MaterialBlend.CutOut : entityBlend;
            int materialIndex = Material(info.Texture, blend, surface, twoSided: water);
            _surfaces.Add(corners, normal, surface);

            Vector3f n = Metres(normal).Normalized().ToVector3f();
            int first = into.Vertices.Count;
            double width = Math.Max(1, texture.Width), height = Math.Max(1, texture.Height);
            foreach (Vector3d corner in corners)
            {
                // The texture axes are in map units, from the unmoved model.
                Vector3d local = corner - origin;
                double s = Vector3d.Dot(local, info.S) + info.SOffset;
                double t = Vector3d.Dot(local, info.T) + info.TOffset;
                into.Vertices.Add(new ImportedVertex(Metres(corner - pivot), n, (float)(s / width), (float)(t / height)));
            }

            for (int i = 1; i + 1 < corners.Length; i++)
            {
                into.Triangles.Add(new ImportedTriangle(first, first + i, first + i + 1, materialIndex));
            }
        }

        private static void AddSolid(Vector3d[] face, SurfaceKind surface, CollisionRole role, ImportedMesh into, Vector3d pivot)
        {
            for (int i = 1; i + 1 < face.Length; i++)
            {
                into.Collision.Add(new CollisionTriangle(Metres(face[0] - pivot), Metres(face[i] - pivot), Metres(face[i + 1] - pivot), surface, role));
            }
        }

        private int Material(int bspTexture, MaterialBlend blend, SurfaceKind surface, bool twoSided)
        {
            if (!_textureOf.TryGetValue(bspTexture, out int texture))
            {
                BspTexture source = map.Textures[bspTexture];
                texture = Textures.Count;
                Textures.Add(new ImportedTexture(source.Name, GoldSrcFiles.Picture(source, archives)));
                _textureOf.Add(bspTexture, texture);
            }

            if (!_materialOf.TryGetValue((texture, blend, surface, twoSided), out int index))
            {
                index = Materials.Count;
                Materials.Add(new ImportedMaterial(Textures[texture].Name, texture, surface, blend, IsDrawn: true, IsTwoSided: twoSided));
                _materialOf.Add((texture, blend, surface, twoSided), index);
            }

            return index;
        }

        // A breakable's own material key: glass, wood, metal, flesh, cinder block, ceiling tile, computer, unbreakable glass, rock.
        private static SurfaceKind BreakableSurface(int material) => material switch
        {
            0 or 7 => SurfaceKind.Glass,
            1 => SurfaceKind.Wood,
            2 => SurfaceKind.Metal,
            5 => SurfaceKind.Tile,
            6 => SurfaceKind.Plastic,
            _ => SurfaceKind.Concrete,
        };

        private static Vector3d PolygonNormal(Vector3d[] corners)
        {
            Vector3d sum = Vector3d.Zero;
            for (int i = 1; i + 1 < corners.Length; i++)
            {
                sum += Vector3d.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
            }

            return sum;
        }
    }

    // The drawn faces by plane, so a solid face finds what is drawn on it.
    private sealed class SurfaceIndex
    {
        private readonly Dictionary<(int, int, int, int), List<(Vector3d[] Corners, Vector3d Normal, SurfaceKind Surface)>> _byPlane = [];

        public void Add(Vector3d[] corners, Vector3d normal, SurfaceKind surface)
        {
            (int, int, int, int) key = Key(normal, Vector3d.Dot(normal, corners[0]));
            if (!_byPlane.TryGetValue(key, out var list))
            {
                list = [];
                _byPlane.Add(key, list);
            }

            list.Add((corners, normal, surface));
        }

        public SurfaceKind At(Vector3d[] face)
        {
            Vector3d sum = Vector3d.Zero;
            for (int i = 1; i + 1 < face.Length; i++)
            {
                sum += Vector3d.Cross(face[i] - face[0], face[i + 1] - face[0]);
            }

            if (sum.LengthSquared == 0)
            {
                return SurfaceKind.Default;
            }

            Vector3d normal = sum.Normalized();
            Vector3d centre = face.Aggregate(Vector3d.Zero, static (s, p) => s + p) / face.Length;
            if (!_byPlane.TryGetValue(Key(normal, Vector3d.Dot(normal, centre)), out var drawn))
            {
                return SurfaceKind.Default;
            }

            // The drawn face the centre falls in, else the nearest on the plane.
            (Vector3d[] Corners, Vector3d Normal, SurfaceKind Surface) best = drawn[0];
            double nearest = double.MaxValue;
            foreach (var candidate in drawn)
            {
                if (Inside(candidate.Corners, candidate.Normal, centre))
                {
                    return candidate.Surface;
                }

                double distance = Vector3d.DistanceSquared(centre, candidate.Corners.Aggregate(Vector3d.Zero, static (s, p) => s + p) / candidate.Corners.Length);
                if (distance < nearest)
                {
                    nearest = distance;
                    best = candidate;
                }
            }

            return best.Surface;
        }

        private static bool Inside(Vector3d[] polygon, Vector3d normal, Vector3d point)
        {
            for (int i = 0; i < polygon.Length; i++)
            {
                Vector3d edge = polygon[(i + 1) % polygon.Length] - polygon[i];
                if (Vector3d.Dot(Vector3d.Cross(edge, point - polygon[i]), normal) < -1e-3)
                {
                    return false;
                }
            }

            return true;
        }

        // A plane to the nearest hundredth of a normal and the nearest unit of distance: close enough to meet a compiled face.
        private static (int, int, int, int) Key(Vector3d normal, double distance) =>
            ((int)Math.Round(normal.X * 100), (int)Math.Round(normal.Y * 100), (int)Math.Round(normal.Z * 100), (int)Math.Round(distance));
    }
}
