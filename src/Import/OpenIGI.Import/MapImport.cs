using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.Igi1;
using OpenIGI.Import.Scene;
using OpenIGI.Import.Sources;

namespace OpenIGI.Import;

/// <summary>An import to make: which map, as which mission, on which level, with which look.</summary>
/// <param name="MapPath">The map file.</param>
/// <param name="Reader">What reads it.</param>
/// <param name="MissionId">The new mission's number.</param>
/// <param name="Name">Its name, as the menus show it.</param>
/// <param name="BaseMission">The number of the game's own mission it is built on.</param>
/// <param name="BaseLevel">That mission's level.</param>
/// <param name="Choices">The look and any choices made already.</param>
public sealed record MapImportRequest(
    string MapPath,
    IMapReader Reader,
    int MissionId,
    string Name,
    int BaseMission,
    Igi1ImportBase BaseLevel,
    AssetChoices Choices)
{
    /// <summary>Gets a person's earlier choices, which pre-fill the same textures here.</summary>
    public AssetChoices? Library { get; init; }

    /// <summary>Gets how the level is built.</summary>
    public Igi1ImportOptions Options { get; init; } = new();

    /// <summary>Gets each language's <c>missions.res</c>, for the mission's name.</summary>
    public IReadOnlyList<(string GamePath, ReadOnlyMemory<byte> Bytes)> MissionTexts { get; init; } = [];

    /// <summary>Gets the game's materials, as the surfaces are built.</summary>
    public Igi1SurfaceMaterials Surfaces { get; init; } = Igi1SurfaceMaterials.Retail;
}

/// <summary>What an imported mission was made from, kept beside it: what a server and a player compare, and what the editor rebuilds from.</summary>
/// <param name="Format">The manifest's format.</param>
/// <param name="Key">The map's key, as sessions name it: game and map, <c>cs16:de_dust2</c>.</param>
/// <param name="Game">The source game.</param>
/// <param name="Map">The map's name.</param>
/// <param name="Fingerprint">The map and every file read for it, hashed (<see cref="ImportedScene.Fingerprint"/>).</param>
/// <param name="Reader">The reader and its version.</param>
/// <param name="SourcePath">Where the map was read from on this machine.</param>
/// <param name="Mission">The mission it became.</param>
/// <param name="BaseMission">The game's own mission it was built on.</param>
public sealed record MapImportManifest(
    int Format,
    string Key,
    string Game,
    string Map,
    string Fingerprint,
    string Reader,
    string SourcePath,
    int Mission,
    int BaseMission)
{
    /// <summary>The format this build writes.</summary>
    public const int CurrentFormat = 1;

    /// <summary>Writes it.</summary>
    /// <returns>Its text.</returns>
    public string ToJson() => JsonSerializer.Serialize(this, ManifestJson.Default.MapImportManifest);

    /// <summary>Reads one.</summary>
    /// <param name="json">Its text.</param>
    /// <returns>It, or <see langword="null"/> when unreadable or of a newer format.</returns>
    public static MapImportManifest? FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, ManifestJson.Default.MapImportManifest) is { Format: <= CurrentFormat } manifest ? manifest : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>What an import made.</summary>
/// <param name="Files">Every file to write, with its path relative to the installation.</param>
/// <param name="Manifest">What it was made from.</param>
/// <param name="Plans">What each of the map's textures is drawn as, most of the map first.</param>
/// <param name="Built">The level and its report.</param>
/// <param name="Scene">The map as it was read.</param>
public sealed record MapImportResult(
    IReadOnlyList<(string GamePath, byte[] Bytes)> Files,
    MapImportManifest Manifest,
    IReadOnlyList<SurfacePlan> Plans,
    Igi1ImportResult Built,
    ImportedScene Scene);

/// <summary>A map imported in one go: read, its surfaces planned, built into a mission, its manifest and choices beside it.</summary>
/// <remarks>
/// <para>
/// Headless, so the editor and a dedicated server import alike. The manifest and the choices go under
/// <see cref="FolderFor"/> -- names and hashes only, nothing of either game's art -- beside the mission's own files.
/// </para>
/// <para>Progress is told in stages with the share of the whole done, so whatever shows it can draw a bar.</para>
/// </remarks>
public static class MapImport
{
    /// <summary>The manifest's file name.</summary>
    public const string ManifestName = "manifest.json";

    /// <summary>The choices' file name.</summary>
    public const string ChoicesName = "substitutions.json";

    /// <summary>Gets the folder an imported mission's manifest and choices are kept in, relative to the installation.</summary>
    /// <param name="missionId">The mission.</param>
    /// <returns>The folder.</returns>
    public static string FolderFor(int missionId) => string.Create(CultureInfo.InvariantCulture, $"imports/igi1/{missionId}");

    /// <summary>Gets a map's key, as sessions and manifests name it.</summary>
    /// <param name="game">The source game.</param>
    /// <param name="map">The map.</param>
    /// <returns>The key, lower case.</returns>
    public static string KeyOf(string game, string map) => $"{game}:{map}".ToLowerInvariant();

    /// <summary>Makes an import.</summary>
    /// <param name="request">What to import.</param>
    /// <param name="planner">What plans the surfaces, or <see langword="null"/> to keep every one as it is.</param>
    /// <param name="progress">Told each stage and the share done, or <see langword="null"/>.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>What it made.</returns>
    public static MapImportResult Run(
        MapImportRequest request,
        SurfacePlanner? planner,
        IProgress<(string Stage, double Done)>? progress = null,
        CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        progress?.Report(("Reading the map", 0.05));
        ImportedScene scene = request.Reader.Read(request.MapPath, cancel);

        cancel.ThrowIfCancellationRequested();
        progress?.Report(("Matching surfaces", 0.35));
        IReadOnlyList<SurfacePlan> plans = planner?.Plan(scene, request.Choices, request.Library) ?? [];
        IReadOnlyDictionary<int, Igi1StandIn> standIns = planner?.StandIns(plans, scene) ?? new Dictionary<int, Igi1StandIn>();

        cancel.ThrowIfCancellationRequested();
        progress?.Report(("Building the mission", 0.55));
        Igi1ImportResult built = Igi1LevelBuilder.Build(scene, request.BaseLevel, request.MissionId, request.Name, request.MissionTexts,
            request.Surfaces, request.Options, standIns);

        // The choices as they were made, every texture's, so the editor shows and rebuilds exactly this.
        AssetChoices kept = new() { Look = request.Choices.Look };
        foreach (SurfacePlan plan in plans)
        {
            kept.Textures[plan.Name] = plan.Choice;
        }

        MapImportManifest manifest = new(
            MapImportManifest.CurrentFormat,
            KeyOf(request.Reader.Game, scene.Name),
            request.Reader.Game,
            scene.Name,
            scene.Fingerprint,
            request.Reader.Version,
            Path.GetFullPath(request.MapPath),
            request.MissionId,
            request.BaseMission);
        string folder = FolderFor(request.MissionId);
        List<(string, byte[])> files =
        [
            .. built.Files,
            ($"{folder}/{ManifestName}", Encoding.UTF8.GetBytes(manifest.ToJson())),
            ($"{folder}/{ChoicesName}", Encoding.UTF8.GetBytes(kept.ToJson())),
        ];
        progress?.Report(("Done", 1));
        return new MapImportResult(files, manifest, plans, built, scene);
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MapImportManifest))]
internal sealed partial class ManifestJson : JsonSerializerContext;
