using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using OpenIGI.Core.Numerics;
using OpenIGI.Import.Geometry;
using OpenIGI.Import.Scene;
using OpenIGI.Import.Sources;

namespace OpenIGI.Import.Source;

/// <summary>Reads a Counter-Strike: Source map (a Source engine VBSP) into an <see cref="ImportedScene"/>.</summary>
/// <remarks>
/// <para>
/// <b>Drawn:</b> the world's faces and the seen brush entities', each turned to face front counter-clockwise, textured by
/// their material's <c>$basetexture</c> (its <c>$bumpmap</c> as relief); displacements built from their grids of pushed
/// points. Nothing of the 3D skybox -- the miniature of the surroundings the map keeps far outside <c>world_mins</c> and
/// <c>world_maxs</c> -- and no tool, sky, hint, skip or trigger face.
/// </para>
/// <para>
/// <b>Solid:</b> the brushes, which Source keeps as the planes the maker drew, each cut out as a convex solid: solid,
/// window and grate brushes for rounds and bodies, player clips for bodies only; displacements are solid ground. Each face
/// is made of what its side's material says (<c>$surfaceprop</c>).
/// </para>
/// <para>
/// <b>Played for:</b> <c>info_player_terrorist</c> (the attackers) and <c>info_player_counterterrorist</c> at their feet,
/// bomb targets and buy zones (<c>TeamNum</c> 2 terrorists, 3 counter-terrorists) by their brushes, hostages and rescue zones,
/// the sun from <c>light_environment</c>, the sky's name. A site is lettered from its own names, or the names its outputs
/// fire at (<c>firea</c>, <c>ag_fire_b</c>).
/// </para>
/// </remarks>
public static partial class SourceMapReader
{
    /// <summary>The source game a scene read here names.</summary>
    public const string Game = "css";

    /// <summary>What a fingerprint names the reader as.</summary>
    public const string ReaderVersion = "source-1";

    /// <summary>Metres in a map unit.</summary>
    public const double MetresPerUnit = 0.0254;

    private const double SkyboxMargin = 256;

    private static readonly HashSet<string> Drawn = new(StringComparer.OrdinalIgnoreCase)
    {
        "func_brush", "func_wall", "func_wall_toggle", "func_breakable", "func_breakable_surf", "func_door", "func_door_rotating",
        "func_movelinear", "func_rotating", "func_physbox", "func_physbox_multiplayer", "func_illusionary", "func_lod", "func_tracktrain",
        "func_train", "func_button", "func_rot_button", "func_conveyor",
    };

    /// <summary>Gets whether a file is a map this reads.</summary>
    /// <param name="head">Its first bytes.</param>
    /// <returns><see langword="true"/> for VBSP 19 to 21.</returns>
    public static bool CanRead(ReadOnlySpan<byte> head) => Vbsp.Is(head);

    /// <summary>Reads a map, finding its materials in the game folders around it.</summary>
    /// <param name="path">The <c>.bsp</c>.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>The scene.</returns>
    public static ImportedScene Read(string path, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(path);
        // A map downloaded anywhere reads with its package's own files first, then the installed game's.
        string? root = SourceFiles.RootFor(path);
        string? package = root is null && Path.GetDirectoryName(Path.GetFullPath(path)) is { } maps
            && Path.GetFileName(maps).Equals("maps", StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(maps) : null;
        return Read(Path.GetFileNameWithoutExtension(path), File.ReadAllBytes(path), root ?? SteamLibraries.Installed("counter-strike source"), package, cancel);
    }

    /// <summary>Reads a map from its bytes.</summary>
    /// <param name="name">The map's name.</param>
    /// <param name="bytes">The <c>.bsp</c>.</param>
    /// <param name="root">The game's install folder, or <see langword="null"/> for the map's packed files alone.</param>
    /// <param name="package">A downloaded map's own folder (holding <c>maps</c>, <c>materials</c>, <c>models</c>), searched before the game's, or <see langword="null"/>.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>The scene.</returns>
    public static ImportedScene Read(string name, byte[] bytes, string? root, string? package = null, CancellationToken cancel = default)
    {
        Vbsp map = Vbsp.Read(bytes);
        using SourceFiles files = new(map.PakFile, root, package);
        IReadOnlyList<MapEntity> entities = MapEntityText.Read(map.Entities.Span);
        MapEntity world = entities.FirstOrDefault(static e => e.ClassName.Equals("worldspawn", StringComparison.OrdinalIgnoreCase))
            ?? new MapEntity(new Dictionary<string, string>());
        (Vector3d playMin, Vector3d playMax) = PlayBounds(map, world);

        Builder builder = new(map, files, playMin, playMax);
        builder.AddModel(0, Vector3d.Zero);
        builder.AddBrushes(map.BrushesOf(0), Vector3d.Zero, cancel);
        foreach (MapEntity entity in entities)
        {
            cancel.ThrowIfCancellationRequested();
            if (Drawn.Contains(entity.ClassName) && ModelOf(entity) is int model and > 0 && model < map.Models.Length)
            {
                Vector3d origin = entity.Point("origin") ?? Vector3d.Zero;
                builder.AddModel(model, origin);
                if (IsSolid(entity))
                {
                    builder.AddBrushes(map.BrushesOf(model), origin, cancel);
                }
            }
        }

        cancel.ThrowIfCancellationRequested();
        builder.AddDisplacements();
        builder.AddProps(files, StaticProps(map).Concat(EntityProps(entities)), cancel);

        ImportedScene scene = new()
        {
            Name = name,
            SourceGame = Game,
            Fingerprint = Fingerprint(bytes, files.Read),
            Sky = world.Get("skyname"),
        };
        scene.Textures.AddRange(builder.Textures);
        scene.Materials.AddRange(builder.Materials);
        scene.World.Add(builder.Mesh);
        scene.PropMeshes.AddRange(builder.PropMeshes);
        scene.Props.AddRange(builder.Props);
        AddPlay(scene, map, entities);
        scene.SettleSpawns();
        scene.FitLadders();
        scene.PadWalls();
        scene.AddSkyAndFloor();
        return scene;
    }

    // The playable box: worldspawn's world_mins and world_maxs, which the compiler writes, else the world model's own.
    private static (Vector3d Min, Vector3d Max) PlayBounds(Vbsp map, MapEntity world)
    {
        Vector3d margin = new(SkyboxMargin);
        return world.Point("world_mins") is { } min && world.Point("world_maxs") is { } max
            ? (min - margin, max + margin)
            : (map.Models[0].Min - margin, map.Models[0].Max + margin);
    }

    // A seen brush entity stops players and rounds unless it is only for show. Triggers, zones and dust are neither drawn
    // nor solid: their brushes sit in the map's one brush list beside the world's, and only the model trees tell them apart.
    private static bool IsSolid(MapEntity entity) =>
        !entity.ClassName.Equals("func_illusionary", StringComparison.OrdinalIgnoreCase)
        && !(entity.ClassName.Equals("func_brush", StringComparison.OrdinalIgnoreCase) && entity.Int("Solidity") == 1);

    private static int? ModelOf(MapEntity entity) =>
        entity.Get("model") is ['*', .. string digits] && int.TryParse(digits, System.Globalization.CultureInfo.InvariantCulture, out int model) ? model : null;

    private static void AddPlay(ImportedScene scene, Vbsp map, IReadOnlyList<MapEntity> entities)
    {
        foreach (MapEntity entity in entities)
        {
            Vector3d? origin = entity.Point("origin");
            switch (entity.ClassName.ToLowerInvariant())
            {
                case "info_player_terrorist" when origin is { } at:
                    scene.Spawns.Add(new ImportedSpawn(Metres(at), entity.Yaw, TeamSide.Attackers));
                    break;
                case "info_player_counterterrorist" when origin is { } at:
                    scene.Spawns.Add(new ImportedSpawn(Metres(at), entity.Yaw, TeamSide.Defenders));
                    break;
                case "info_player_deathmatch" when origin is { } at:
                    scene.Spawns.Add(new ImportedSpawn(Metres(at), entity.Yaw, TeamSide.Anyone, IsDeathmatch: true));
                    break;
                case "func_bomb_target":
                    AddBrushZone(scene, map, entity, ZoneKind.BombSite, TeamSide.Defenders, SiteLabel(entity));
                    break;
                case "info_bomb_target" when origin is { } at:
                    scene.Zones.Add(PointZone(at, ZoneKind.BombSite, 96, 72, SiteLabel(entity)));
                    break;
                case "func_buyzone":
                    AddBrushZone(scene, map, entity, ZoneKind.BuyZone, entity.Int("TeamNum") switch { 2 => TeamSide.Attackers, 3 => TeamSide.Defenders, _ => TeamSide.Anyone }, null);
                    break;
                case "func_hostage_rescue":
                    AddBrushZone(scene, map, entity, ZoneKind.HostageRescue, TeamSide.Defenders, null);
                    break;
                case "info_hostage_rescue" when origin is { } at:
                    scene.Zones.Add(PointZone(at, ZoneKind.HostageRescue, 128, 64, null));
                    break;
                case "hostage_entity" when origin is { } at:
                    scene.Hostages.Add(Metres(at));
                    break;
                case "light_environment" when scene.Sun is null:
                    scene.Sun = Sun(entity);
                    break;
            }
        }
    }

    private static void AddBrushZone(ImportedScene scene, Vbsp map, MapEntity entity, ZoneKind kind, TeamSide side, string? label)
    {
        if (ModelOf(entity) is not int index || index <= 0 || index >= map.Models.Length)
        {
            return;
        }

        VbspModel model = map.Models[index];
        Vector3d origin = entity.Point("origin") ?? Vector3d.Zero;
        scene.Zones.Add(new ImportedZone(kind, side, Metres(model.Min + origin), Metres(model.Max + origin), label));
    }

    private static ImportedZone PointZone(Vector3d at, ZoneKind kind, double halfWidth, double halfHeight, string? label) =>
        new(kind, TeamSide.Defenders, Metres(at - new Vector3d(halfWidth, halfWidth, halfHeight)), Metres(at + new Vector3d(halfWidth, halfWidth, halfHeight)), label);

    // The letter the site's names end in, or failing that the one most of the names its outputs fire at end in.
    private static string? SiteLabel(MapEntity entity)
    {
        foreach (string key in new[] { "targetname", "target" })
        {
            if (entity.Get(key) is { } own && Letter().Match(own) is { Success: true } match)
            {
                return match.Groups[1].Value.ToUpperInvariant();
            }
        }

        // Outputs share a key, which the entity text keeps only once; the raw values hold "target,input,…".
        IEnumerable<string> fired = entity.Keys.Where(static k => k.Key.StartsWith("On", StringComparison.OrdinalIgnoreCase) || k.Key.Equals("BombExplode", StringComparison.OrdinalIgnoreCase))
            .Select(static k => k.Value.Split(',')[0]);
        return fired.Select(t => Letter().Match(t)).Where(static m => m.Success).Select(static m => m.Groups[1].Value.ToUpperInvariant())
            .GroupBy(static l => l).OrderByDescending(static g => g.Count()).Select(static g => g.Key).FirstOrDefault();
    }

    private static ImportedSun Sun(MapEntity entity)
    {
        double pitch = entity.Numbers("pitch") is [double p, ..] ? p : entity.Numbers("angles") is [double ap, ..] ? -ap : -60;
        double rp = pitch * Math.PI / 180, ry = entity.Yaw * Math.PI / 180;
        Vector3f towards = new((float)(-Math.Cos(rp) * Math.Cos(ry)), (float)(-Math.Cos(rp) * Math.Sin(ry)), (float)-Math.Sin(rp));
        double[] light = entity.Numbers("_light");
        Vector3f colour = light is [double r, double g, double b, ..] ? new Vector3f((float)(r / 255), (float)(g / 255), (float)(b / 255)) : Vector3f.One;
        return new ImportedSun(towards.Normalized(), colour, light is [_, _, _, double amount, ..] ? (float)amount : 200f);
    }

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

    [GeneratedRegex(@"(?:^|[_\s\-]|target|fire|site|bomb)([ab])$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Letter();

    // What the map's faces, displacements and brushes become.
    private sealed partial class Builder(Vbsp map, SourceFiles files, Vector3d playMin, Vector3d playMax)
    {
        private readonly Dictionary<string, int> _textureOf = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<(int Texture, MaterialBlend Blend, SurfaceKind Surface, bool TwoSided), int> _materialOf = [];
        private readonly Dictionary<int, (int Material, SourceMaterial? Source, bool Drawn)> _texInfoMaterial = [];

        public List<ImportedTexture> Textures { get; } = [];

        public List<ImportedMaterial> Materials { get; } = [];

        public ImportedMesh Mesh { get; } = new("world");

        public void AddModel(int index, Vector3d origin)
        {
            VbspModel model = map.Models[index];
            for (int f = model.FirstFace; f < model.FirstFace + model.FaceCount && f < map.Faces.Length; f++)
            {
                VbspFace face = map.Faces[f];
                if (face.DispInfo >= 0 || face.EdgeCount < 3)
                {
                    continue;
                }

                (int material, _, bool drawn) = MaterialOf(face.TexInfo);
                if (!drawn)
                {
                    continue;
                }

                Vector3d[] corners = [.. map.Corners(face).Select(p => p + origin)];
                if (!InPlay(corners))
                {
                    continue;
                }

                VbspPlane plane = map.Planes[face.Plane];
                // Planes come in pairs and a face names the one it faces along; its side flag only says which of the pair that is.
                Vector3d normal = plane.Normal;
                if (Vector3d.Dot(Polygons.Normal(corners), normal) < 0)
                {
                    Array.Reverse(corners);
                }

                AddPolygon(corners, normal, face.TexInfo, material, origin);
            }
        }

        public void AddDisplacements()
        {
            foreach (VbspDispInfo disp in map.DispInfo)
            {
                if ((uint)disp.Face >= (uint)map.Faces.Length)
                {
                    continue;
                }

                VbspFace face = map.Faces[disp.Face];
                Vector3d[] corners = map.Corners(face);
                if (corners.Length != 4 || !InPlay(corners))
                {
                    continue;
                }

                (int material, SourceMaterial? source, bool drawn) = MaterialOf(face.TexInfo);
                Displacement grid = Displacement.Build(disp, corners, map.DispVertices);
                VbspPlane plane = map.Planes[face.Plane];
                Vector3d up = plane.Normal;
                (int A, int B, int C)[] triangles = grid.Triangles(up);
                if (drawn)
                {
                    int first = Mesh.Vertices.Count;
                    BuildUv(face.TexInfo, out Func<Vector3d, (float, float)> uv);
                    for (int i = 0; i < grid.Points.Length; i++)
                    {
                        (float u, float v) = uv(grid.Flat[i]);
                        Vector3d n = Vector3d.Dot(grid.Normals[i], up) < 0 ? -grid.Normals[i] : grid.Normals[i];
                        Mesh.Vertices.Add(new ImportedVertex(Metres(grid.Points[i]), n.ToVector3f(), u, v));
                    }

                    foreach ((int a, int b, int c) in triangles)
                    {
                        Mesh.Triangles.Add(new ImportedTriangle(first + a, first + b, first + c, material));
                    }
                }

                SurfaceKind surface = source?.Surface ?? SurfaceKind.Dirt;
                foreach ((int a, int b, int c) in triangles)
                {
                    Mesh.Collision.Add(new CollisionTriangle(Metres(grid.Points[a]), Metres(grid.Points[b]), Metres(grid.Points[c]), surface, CollisionRole.Solid));
                }
            }
        }

        public void AddBrushes(IEnumerable<int> brushes, Vector3d origin, CancellationToken cancel)
        {
            foreach (int index in brushes.Order())
            {
                cancel.ThrowIfCancellationRequested();
                if ((uint)index >= (uint)map.Brushes.Length)
                {
                    continue;
                }

                VbspBrush brush = map.Brushes[index];
                CollisionRole? role = (brush.Contents & (Vbsp.ContentsSolid | Vbsp.ContentsWindow | Vbsp.ContentsGrate)) != 0 ? CollisionRole.Solid
                    : (brush.Contents & Vbsp.ContentsPlayerClip) != 0 ? CollisionRole.PlayerClip
                    : null;
                if (role is not { } stops || brush.SideCount < 4)
                {
                    continue;
                }

                List<(Plane3 Plane, int TexInfo)> sides = [];
                for (int s = brush.FirstSide; s < brush.FirstSide + brush.SideCount && s < map.BrushSides.Length; s++)
                {
                    VbspBrushSide side = map.BrushSides[s];
                    VbspPlane plane = map.Planes[side.Plane];
                    sides.Add((new Plane3(plane.Normal, plane.Distance + Vector3d.Dot(plane.Normal, origin)), side.TexInfo));
                }

                ConvexCell cell = ConvexCell.Behind(sides.Select(static s => s.Plane), playMin - new Vector3d(4096), playMax + new Vector3d(4096));
                if (cell.IsEmpty || !InPlay([.. cell.Faces.SelectMany(static f => f)]))
                {
                    continue;
                }

                SurfaceKind fallback = (brush.Contents & Vbsp.ContentsWindow) != 0 ? SurfaceKind.Glass
                    : (brush.Contents & Vbsp.ContentsGrate) != 0 ? SurfaceKind.MetalGrate
                    : SurfaceKind.Concrete;
                foreach (Vector3d[] face in cell.Faces)
                {
                    SurfaceKind surface = SideSurface(face, sides) ?? fallback;
                    for (int i = 1; i + 1 < face.Length; i++)
                    {
                        Mesh.Collision.Add(new CollisionTriangle(Metres(face[0]), Metres(face[i]), Metres(face[i + 1]), surface, stops));
                    }
                }
            }
        }

        // What the side a brush face lies on is made of; a tool side (nodraw, clip) says nothing.
        private SurfaceKind? SideSurface(Vector3d[] face, List<(Plane3 Plane, int TexInfo)> sides)
        {
            Vector3d normal = Polygons.Normal(face);
            if (normal.LengthSquared == 0)
            {
                return null;
            }

            normal = normal.Normalized();
            foreach ((Plane3 plane, int texInfo) in sides)
            {
                if (Vector3d.Dot(plane.Normal, normal) > 0.999 && Math.Abs(plane.Side(face[0])) < 0.1)
                {
                    return MaterialOf(texInfo).Source is { IsTool: false } material ? material.Surface : null;
                }
            }

            return null;
        }

        private bool InPlay(Vector3d[] points)
        {
            Vector3d centre = points.Aggregate(Vector3d.Zero, static (s, p) => s + p) / Math.Max(1, points.Length);
            return centre.X >= playMin.X && centre.Y >= playMin.Y && centre.Z >= playMin.Z
                && centre.X <= playMax.X && centre.Y <= playMax.Y && centre.Z <= playMax.Z;
        }

        private void AddPolygon(Vector3d[] corners, Vector3d normal, int texInfo, int material, Vector3d origin)
        {
            BuildUv(texInfo, out Func<Vector3d, (float, float)> uv);
            Vector3f n = normal.Normalized().ToVector3f();
            int first = Mesh.Vertices.Count;
            foreach (Vector3d corner in corners)
            {
                (float u, float v) = uv(corner - origin);
                Mesh.Vertices.Add(new ImportedVertex(Metres(corner), n, u, v));
            }

            for (int i = 1; i + 1 < corners.Length; i++)
            {
                Mesh.Triangles.Add(new ImportedTriangle(first, first + i, first + i + 1, material));
            }
        }

        // The texture axes are in texels: a point's coordinates are the axes' dots over the picture's size.
        private void BuildUv(int texInfo, out Func<Vector3d, (float, float)> uv)
        {
            if ((uint)texInfo >= (uint)map.TexInfo.Length)
            {
                uv = static _ => (0f, 0f);
                return;
            }

            VbspTexInfo info = map.TexInfo[texInfo];
            VbspTexData data = (uint)info.TexData < (uint)map.TexData.Length ? map.TexData[info.TexData] : new VbspTexData(string.Empty, 1, 1);
            double width = Math.Max(1, data.Width), height = Math.Max(1, data.Height);
            uv = p => ((float)((Vector3d.Dot(p, info.S) + info.SOffset) / width), (float)((Vector3d.Dot(p, info.T) + info.TOffset) / height));
        }

        // A face's material in the scene, its Source material, and whether it is drawn at all.
        private (int Material, SourceMaterial? Source, bool Drawn) MaterialOf(int texInfo)
        {
            if (_texInfoMaterial.TryGetValue(texInfo, out var known))
            {
                return known;
            }

            (int, SourceMaterial?, bool) result = (-1, null, false);
            if ((uint)texInfo < (uint)map.TexInfo.Length)
            {
                VbspTexInfo info = map.TexInfo[texInfo];
                string name = (uint)info.TexData < (uint)map.TexData.Length ? map.TexData[info.TexData].Material : string.Empty;
                SourceMaterial? source = files.Material(name);
                bool hidden = (info.Flags & (Vbsp.SurfSky | Vbsp.SurfSky2D | Vbsp.SurfNoDraw | Vbsp.SurfHint | Vbsp.SurfSkip | Vbsp.SurfTrigger)) != 0
                    || name.StartsWith("tools/", StringComparison.OrdinalIgnoreCase) || source is { IsTool: true };
                int material = hidden ? -1 : Material(name, source);
                result = (material, source, !hidden);
            }

            _texInfoMaterial[texInfo] = result;
            return result;
        }

        private static OpenIGI.Formats.Textures.TextureImage Plain(Core.Graphics.Bgra32 colour)
        {
            Core.Graphics.Bgra32[] pixels = new Core.Graphics.Bgra32[16];
            Array.Fill(pixels, colour);
            return OpenIGI.Formats.Textures.TextureImage.FromPixels(4, 4, pixels);
        }

        private int Material(string name, SourceMaterial? source)
        {
            string picture = source?.BaseTexture ?? name;
            if (!_textureOf.TryGetValue(picture, out int texture))
            {
                texture = Textures.Count;
                OpenIGI.Formats.Textures.TextureImage? image = source?.Colour is { } colour ? Plain(colour) : files.Texture(picture);
                Textures.Add(new ImportedTexture(picture, image, source?.BumpMap is { } bump ? files.Texture(bump) : null));
                _textureOf.Add(picture, texture);
            }

            MaterialBlend blend = source?.Blend ?? MaterialBlend.Opaque;
            SurfaceKind surface = source?.Surface ?? SurfaceKind.Concrete;
            bool twoSided = source?.TwoSided ?? false;
            if (!_materialOf.TryGetValue((texture, blend, surface, twoSided), out int index))
            {
                index = Materials.Count;
                Materials.Add(new ImportedMaterial(name, texture, surface, blend, IsDrawn: true, IsTwoSided: twoSided));
                _materialOf.Add((texture, blend, surface, twoSided), index);
            }

            return index;
        }
    }
}
