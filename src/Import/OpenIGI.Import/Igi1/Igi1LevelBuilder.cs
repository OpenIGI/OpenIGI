using System.Globalization;
using System.Text;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Engine.Level;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.World;
using OpenIGI.Game.Multiplayer.Modes;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.Scene;
using static OpenIGI.Editor.Core.Missions.MissionTaskValues;

namespace OpenIGI.Import.Igi1;

/// <summary>The level an imported map is built on: one of the game's own missions, its sky, sun and ground.</summary>
/// <param name="Directory">Its folder, relative to the installation, as <c>missions/location0/level1</c>.</param>
/// <param name="Script">Its <c>mission.qvm</c>.</param>
/// <param name="Files">Every file of its folder, with its path relative to the folder.</param>
public sealed record Igi1ImportBase(
    string Directory,
    ReadOnlyMemory<byte> Script,
    IReadOnlyList<(string RelativePath, ReadOnlyMemory<byte> Bytes)> Files);

/// <summary>What an import built, for the person who asked for it.</summary>
/// <param name="Models">How many models.</param>
/// <param name="Placements">How many placed objects.</param>
/// <param name="Textures">How many textures.</param>
/// <param name="Triangles">How many drawn triangles.</param>
/// <param name="CollisionTriangles">How many solid triangles, on the level rounds meet.</param>
/// <param name="MissingTextures">The source pictures the source files did not hold.</param>
public sealed record Igi1ImportReport(
    int Models,
    int Placements,
    int Textures,
    int Triangles,
    int CollisionTriangles,
    IReadOnlyList<string> MissingTextures);

/// <summary>An imported map as a new Project I.G.I. mission.</summary>
/// <param name="Files">Every file of the mission, with its path relative to the installation.</param>
/// <param name="Layout">Its multiplayer layout, also among <paramref name="Files"/>.</param>
/// <param name="Report">What was built.</param>
public sealed record Igi1ImportResult(IReadOnlyList<(string GamePath, byte[] Bytes)> Files, MpLayout Layout, Igi1ImportReport Report);

/// <summary>Builds an imported map into a new Project I.G.I. mission, ready to play in every multiplayer mode it lays out.</summary>
/// <remarks>
/// <para>
/// The mission is a blank one on its base level (<see cref="BlankMission"/>): the level's sky, sun, light and ground kept, its
/// buildings, soldiers and scripts gone. The map stands high over that ground (<see cref="Igi1WorldFrame.Above"/>), made of
/// models the base level's pack gains -- its own models and textures kept, so whatever the kept tasks draw still resolves --
/// and placed by <c>EditRigidObj</c> tasks, the game's plain static object, which no sector or portal machinery touches.
/// </para>
/// <para>
/// The player starts on the attackers' first start, and the blank mission's exit stands on the first bomb site, so a person
/// alone can walk the map from one to the other; the multiplayer layout is written beside the mission as
/// <c>multiplayer/igi1/&lt;id&gt;.json</c>, which is what makes the versus modes offer it.
/// </para>
/// <para>
/// Nothing depends on the clock, the machine or the order a dictionary happens to keep, so the same map and options always
/// build the same bytes.
/// </para>
/// </remarks>
public static class Igi1LevelBuilder
{
    /// <summary>The task type an imported model is placed by.</summary>
    public const string ObjectType = "EditRigidObj";

    /// <summary>The task type placed instead when a base level does not declare <see cref="ObjectType"/>.</summary>
    public const string FallbackObjectType = "Building";

    /// <summary>The label of the container the imported objects are placed in.</summary>
    public const string ContainerLabel = "Imported map";

    /// <summary>Gets where a mission's multiplayer layout goes, relative to the installation.</summary>
    /// <param name="id">The mission.</param>
    /// <returns>The path.</returns>
    public static string LayoutPath(int id) => $"multiplayer/igi1/{id.ToString(CultureInfo.InvariantCulture)}.json";

    /// <summary>Builds the mission.</summary>
    /// <param name="scene">The imported map.</param>
    /// <param name="baseLevel">The level it is built on.</param>
    /// <param name="id">The new mission's id.</param>
    /// <param name="name">Its name, as the menus show it.</param>
    /// <param name="missionTexts">Each language's <c>missions.res</c>, for the name; none to write it into the script.</param>
    /// <param name="surfaces">The game materials surfaces are built as.</param>
    /// <param name="options">How it is built.</param>
    /// <param name="standIns">The game's textures standing in for the map's, by scene texture (<see cref="SurfacePlanner.StandIns"/>); none for the map's own.</param>
    /// <returns>The mission's files, its layout and a report.</returns>
    /// <exception cref="ArgumentException">The scene has nothing to stand on, or the base level lacks what a blank mission keeps.</exception>
    public static Igi1ImportResult Build(
        ImportedScene scene,
        Igi1ImportBase baseLevel,
        int id,
        string name,
        IEnumerable<(string GamePath, ReadOnlyMemory<byte> Bytes)>? missionTexts,
        Igi1SurfaceMaterials surfaces,
        Igi1ImportOptions options,
        IReadOnlyDictionary<int, Igi1StandIn>? standIns = null)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(baseLevel);
        ArgumentNullException.ThrowIfNull(surfaces);
        ArgumentNullException.ThrowIfNull(options);
        if (scene.Spawns.Count == 0)
        {
            throw new ArgumentException($"{scene.Name} has no player start to play from.", nameof(scene));
        }

        string pack = PackName(baseLevel);
        ReadOnlyMemory<byte> objects = Find(baseLevel, LevelLoader.ObjectsScriptName);
        MissionDocument document = BlankMission.Make(objects);
        RemoveGround(document);
        MissionTask player = document.EnumerateTasks().First(static t => t.TypeName == "HumanPlayer");
        double[] start = Numbers(player, "Position") ?? [0, 0, 0];

        (Vector3d min, Vector3d max) = scene.Bounds();
        Igi1WorldFrame frame = Igi1WorldFrame.Above(new Vector3d(start[0], start[1], start[2]), min, max, options.ClearanceMetres);

        standIns ??= new Dictionary<int, Igi1StandIn>();
        Dictionary<int, UvTransform> uv = [];
        for (int m = 0; m < scene.Materials.Count; m++)
        {
            if (standIns.TryGetValue(scene.Materials[m].Texture, out Igi1StandIn? standIn))
            {
                uv[m] = standIn.Uv;
            }
        }

        Igi1ModelPacker packer = new Igi1ModelPacker(scene, frame, surfaces, options, uv).Pack();
        (IReadOnlyList<Igi1PackedTexture> packed, IReadOnlyDictionary<int, string> textureOf, IReadOnlyList<string> missing) =
            Igi1TexturePacker.Pack(scene, packer.Models.SelectMany(static m => m.SlotMaterials), options.TextureLimit, standIns, options.UpscaleTo);

        // A stand-in the base level already carries is drawn from its own copy.
        HashSet<string> carried = new(MtpPack.Read(Find(baseLevel, $"{pack}.mtp")).TextureNames, StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<Igi1PackedTexture> textures = [.. packed.Where(t => !carried.Contains(t.Name))];

        MpLayout layout = Igi1LayoutBuilder.Build(scene, frame, id.ToString(CultureInfo.InvariantCulture), options);
        PlaceObjects(document, packer.Placements);
        Igi1LogicBuilder.Write(document, scene, frame, packer.LogicModels, packer.ShardModels);
        StartAndExit(document, player, layout);

        Dictionary<string, ReadOnlyMemory<byte>> replaced = new(StringComparer.OrdinalIgnoreCase)
        {
            [LevelLoader.ObjectsScriptName] = document.ToImage(),
            [$"{pack}.mtp"] = Pack(Find(baseLevel, $"{pack}.mtp"), packer.Models, textures, textureOf),
            [$"models/{pack}.res"] = Archive(Find(baseLevel, $"models/{pack}.res"), packer.Models.Select(static m => ($"LOCAL:models/{m.Name}.mef", (ReadOnlyMemory<byte>)MefWriter.Write(m.Source)))),
            [$"textures/{pack}.res"] = Archive(Find(baseLevel, $"textures/{pack}.res"), textures.Select(static t => ($"LOCAL:textures/{t.Name}.tex", (ReadOnlyMemory<byte>)t.Bytes))),
        };

        IEnumerable<(string RelativePath, ReadOnlyMemory<byte> Bytes)> level = baseLevel.Files
            .Where(static f => BlankMission.Keeps(f.RelativePath) && !BlankMission.IsGroundFile(f.RelativePath))
            .Select(f => replaced.TryGetValue(Normalised(f.RelativePath), out ReadOnlyMemory<byte> bytes) ? (f.RelativePath, bytes) : f)
            .Concat(scene.Sounds.Select(static s => ($"sounds/{s.Key}.wav", (ReadOnlyMemory<byte>)s.Value)));
        List<(string GamePath, byte[] Bytes)> files =
        [
            .. NewMission.Build(baseLevel.Directory, baseLevel.Script, level, id, name, previous: null, missionTexts),
            (LayoutPath(id), Encoding.UTF8.GetBytes(layout.ToJson())),
        ];

        Igi1ImportReport report = new(
            packer.Models.Count,
            packer.Placements.Count,
            textures.Count,
            packer.Models.Sum(static m => m.Source.Runs.Sum(static r => r.Indices.Length / 3)),
            packer.Models.Sum(static m => m.Source.Collision?.Triangles.Count ?? 0),
            missing);
        return new Igi1ImportResult(files, layout, report);
    }

    // A map brings no ground of its own, and stands far above the base level's: none of the base's is kept, so none is
    // loaded, drawn, lit or collided with (SceneEdges gives the map its sky and a floor that ends a fall).
    private static void RemoveGround(MissionDocument document)
    {
        foreach (MissionTask task in document.EnumerateTasks().Where(static t => t.Label == "TerrainModifiers").ToList())
        {
            document.Remove(task);
        }

        foreach (MissionTask task in document.EnumerateTasks().Where(BlankMission.IsGround).ToList())
        {
            document.Remove(task);
        }
    }

    // The level pack a level's folder holds: the name of the one pack at its root (level1 for level1.mtp).
    private static string PackName(Igi1ImportBase baseLevel) =>
        baseLevel.Files.Select(static f => Normalised(f.RelativePath))
            .Where(static p => !p.Contains('/', StringComparison.Ordinal) && p.EndsWith(".mtp", StringComparison.OrdinalIgnoreCase))
            .Select(static p => p[..^4])
            .Order(StringComparer.Ordinal)
            .FirstOrDefault()
        ?? throw new ArgumentException($"{baseLevel.Directory} has no level pack.", nameof(baseLevel));

    private static ReadOnlyMemory<byte> Find(Igi1ImportBase baseLevel, string relativePath) =>
        baseLevel.Files.FirstOrDefault(f => Normalised(f.RelativePath).Equals(relativePath, StringComparison.OrdinalIgnoreCase)) is { RelativePath: not null } found
            ? found.Bytes
            : throw new ArgumentException($"{baseLevel.Directory} has no {relativePath}.", nameof(baseLevel));

    private static string Normalised(string path) => path.Replace('\\', '/');

    // The base pack with the imported models and textures after its own: ids continue from its last, and each model's one
    // instance draws, slot by slot, the textures its materials were given.
    private static byte[] Pack(
        ReadOnlyMemory<byte> basePack,
        IReadOnlyList<Igi1PackedModel> models,
        IReadOnlyList<Igi1PackedTexture> textures,
        IReadOnlyDictionary<int, string> textureOf)
    {
        MtpContents own = MtpContents.From(MtpPack.Read(basePack));
        List<string> textureNames = [.. own.Textures, .. textures.Select(static t => t.Name)];
        Dictionary<string, int> textureIndex = new(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < textureNames.Count; i++)
        {
            textureIndex.TryAdd(textureNames[i], i);
        }
        List<MtpMaterial> materials = [.. own.Materials];
        for (int i = own.Materials.Count; i < textureNames.Count; i++)
        {
            materials.Add(new MtpMaterial(new PackId((uint)i), PackId.None));
        }

        List<MtpInstance> instances = [.. own.Instances];
        List<string> modelNames = [.. own.Models];
        foreach (Igi1PackedModel model in models)
        {
            int[] slots = [.. model.SlotMaterials.Select(m => textureIndex[textureOf[m]])];
            instances.Add(new MtpInstance(model.Name, new PackId((uint)modelNames.Count), slots));
            modelNames.Add(model.Name);
        }

        if (modelNames.Count > MtpWriter.MaxEntries || textureNames.Count > MtpWriter.MaxEntries)
        {
            throw new ArgumentException($"The map needs more than the {MtpWriter.MaxEntries} models or textures a level pack can address.");
        }

        return MtpWriter.Write(own with { Models = modelNames, Textures = textureNames, Materials = materials, Instances = instances });
    }

    // The base archive with the new entries after its own, at its own alignment.
    private static byte[] Archive(ReadOnlyMemory<byte> baseArchive, IEnumerable<(string Name, ReadOnlyMemory<byte> Bytes)> added)
    {
        IresArchive archive = IresArchive.Read(baseArchive);
        List<IresWriter.Entry> entries = [.. archive.Entries.Select(static e => new IresWriter.Entry(e.Name, e.Kind, e.Data))];
        entries.AddRange(added.Select(static a => new IresWriter.Entry(a.Name, IresEntryKind.Body, a.Bytes)));
        return IresWriter.Write(entries, Math.Max(IresWriter.DefaultAlignment, archive.Container.Align));
    }

    private static void PlaceObjects(MissionDocument document, IReadOnlyList<Igi1Placement> placements)
    {
        string type = document.Declarations.ContainsKey(ObjectType) ? ObjectType : FallbackObjectType;
        MissionTask container = new("Container", ContainerLabel);
        document.Insert(container, new TaskLocation(null, document.Statements.Count));
        foreach (Igi1Placement placement in placements)
        {
            MissionTask task = New(document, type, string.Empty, -1);
            Set(document, task, "Position", placement.PositionUnits.X, placement.PositionUnits.Y, placement.PositionUnits.Z);
            Set(document, task, "Orientation", placement.Angles.X, placement.Angles.Y, placement.Angles.Z);
            Text(document, task, "Model", placement.Model);

            // The shipped objects' own light: the sun's full share, no added ambient.
            Set(document, task, "Dirlight Angular Effect", 1, 1, 1);
            Set(document, task, "Dirlight Ambient Effect", 0, 0, 0);
            document.Insert(task, new TaskLocation(container, container.Children.Count));
        }
    }

    // The player on the attackers' first start (else the first), and the exit on the first site (else the defenders' start).
    private static void StartAndExit(MissionDocument document, MissionTask player, MpLayout layout)
    {
        MpSpawn first = layout.Spawns.FirstOrDefault(static s => s.Team == Game.Multiplayer.TeamRoster.Good) ?? layout.Spawns[0];
        Set(document, player, "Position", first.Position[0], first.Position[1], first.Position[2]);
        Set(document, player, "Gamma", first.Yaw * Math.PI / 180.0);

        double[]? goal = layout.Points.FirstOrDefault(static p => p.Kind == MpPointKind.BombSite)?.Position
            ?? layout.Spawns.FirstOrDefault(static s => s.Team == Game.Multiplayer.TeamRoster.Bad)?.Position;
        if (goal is null)
        {
            return;
        }

        foreach (MissionTask task in document.EnumerateTasks().Where(static t => t.TypeName is "AreaActivate" or "StatusMessage"))
        {
            Set(document, task, "Position", goal[0], goal[1], goal[2]);
        }
    }
}
