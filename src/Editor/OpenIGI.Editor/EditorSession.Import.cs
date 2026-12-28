using System.Globalization;
using System.Security.Cryptography;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Threading;
using OpenIGI.Editor.Core.Projects;
using OpenIGI.Editor.Panels;
using OpenIGI.Game.World;
using OpenIGI.Import;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.GoldSrc;
using OpenIGI.Import.Igi1;
using OpenIGI.Import.Sources;
using OpenIGI.UI.Editor.Actions;

namespace OpenIGI.Editor;

/// <summary>Importing maps from other games: the wizard, the job that builds the mission off the frame, and opening it after.</summary>
/// <remarks>
/// <para>
/// What the game's own files supply -- the base level, the language archives, the level packs the surface catalogue is
/// measured from -- is read on the frame, through the host, as every other editor read is; everything else (reading the map,
/// matching its surfaces, building the mission) runs on the host's worker, so the editor keeps drawing. Progress shows as
/// notes in the corner; the mission opens itself when it is ready.
/// </para>
/// <para>
/// The catalogue of the game's surfaces is measured once and kept in the user folder, keyed by the installation's packs, so
/// the second import starts at once.
/// </para>
/// </remarks>
internal sealed partial class EditorSession
{
    private static readonly IReadOnlyList<IMapReader> MapReaders = [Import.Source.SourceReader.Instance, GoldSrcReader.Instance];

    private Task<(MapImportResult Map, Igi1TextureCatalogue? Catalogue)>? _importing;
    private CancellationTokenSource? _importCancel;
    private Igi1TextureCatalogue? _catalogue;

    private void StopImportWork()
    {
        _importCancel?.Cancel();
        _importCancel?.Dispose();
        _importCancel = null;
        _importing = null;
        ReleaseBoard();
        _importSteps.Clear();
        _pendingSteps.Clear();
    }

    private void RegisterImportActions(ActionTable actions)
    {
        actions.Add(new EditorAction("file.importmap", "Import Counter-Strike Map…", () => OpenImportMap())
        {
            Category = "File",
            CanExecute = () => _host.Authoring.CanImportGeometry && _host.Missions.Count > 0 && _importing is null,
        });
        actions.Add(new EditorAction("file.importmap.cancel", "Stop Importing", () => _importCancel?.Cancel())
        {
            Category = "File",
            CanExecute = () => _importing is not null,
        });
    }

    // The import wizard, in a dialog in the middle of the editor; a map or folder to start on, as one dropped on it is.
    private void OpenImportMap(string? path = null) => ImportMapWizard.Open(_root, _host, MapReaders, StartImport, IsImported, path);

    // editor import <[game:]map name or path> [original|igi|mixed] [base <n>] [id <n>] [clear <m>]: an import with no wizard, for
    // scripted runs.
    private string? RunImportCommand(IReadOnlyList<string> arguments)
    {
        if (arguments is not [string verb, string what, ..] || !verb.Equals("import", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!_host.Authoring.CanImportGeometry)
        {
            return "Map import is unavailable for this game.";
        }

        AssetLook look = AssetLook.Original;
        int baseId = 1;
        int? id = null;
        double? clearance = null;
        for (int i = 2; i < arguments.Count; i++)
        {
            string word = arguments[i];
            if (Enum.TryParse(word, ignoreCase: true, out AssetLook named))
            {
                look = named;
            }
            else if (word.Equals("base", StringComparison.OrdinalIgnoreCase) && i + 1 < arguments.Count && int.TryParse(arguments[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int b))
            {
                baseId = b;
            }
            else if (word.Equals("clear", StringComparison.OrdinalIgnoreCase) && i + 1 < arguments.Count && double.TryParse(arguments[++i], NumberStyles.Float, CultureInfo.InvariantCulture, out double c))
            {
                clearance = c;
            }
            else if (word.Equals("id", StringComparison.OrdinalIgnoreCase) && i + 1 < arguments.Count && int.TryParse(arguments[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
            {
                id = n;
            }
        }

        _pendingSteps.Enqueue(() =>
        {
            if (_host.IsWarmingUp || _host.Missions.Count == 0)
            {
                return false;
            }

            // A game's prefix (css:de_dust2, cs16:de_dust2) picks its install; a bare name takes the first install holding it.
            int colon = what.IndexOf(':', StringComparison.Ordinal);
            string? game = colon > 1 && !File.Exists(what) ? what[..colon] : null;
            string map = game is null ? what : what[(colon + 1)..];
            string? path = File.Exists(what) ? what
                : MapSources.Installed(MapReaders)
                    .Where(i => game is null || i.Reader.Game.Equals(game, StringComparison.OrdinalIgnoreCase))
                    .Select(i => Path.Combine(i.MapsFolder, map.EndsWith(".bsp", StringComparison.OrdinalIgnoreCase) ? map : map + ".bsp"))
                    .FirstOrDefault(File.Exists);
            IMapReader? reader = path is null ? null : MapSources.ReaderFor(path, MapReaders);
            MapSummary? summary = path is null ? null : reader?.Summarize(path);
            MissionDescriptor? level = _host.Missions.FirstOrDefault(m => m.Id == baseId);
            if (summary is null || reader is null || level is null)
            {
                _host.Logger.Warning("Editor", $"Cannot import {what}: {(summary is null ? "no installed map or file of that name" : "no such base mission")}.");
                return true;
            }

            int number = id ?? Math.Max(ImportMapWizard.FirstNumber, _host.Missions.Max(static m => m.Id) + 1);
            _ = StartImport(new ImportMapRequest(summary, reader, look, summary.Name, number, level) { ClearanceMetres = clearance });
            return true;
        });
        return $"Importing {what} once the editor is up.";
    }

    // The job started: the game's files read here, the rest on the worker; whether it started.
    private bool StartImport(ImportMapRequest request)
    {
        if (!_host.Authoring.CanImportGeometry)
        {
            Notify("Map import is unavailable for this game.", isError: true);
            return false;
        }

        if (_importing is not null)
        {
            Notify("An import is already running.", isError: true);
            return false;
        }

        // A mission an earlier import made is imported over: its files are all the import's, and all written again.
        if (_host.Missions.Any(m => m.Id == request.Id) && !IsImported(request.Id))
        {
            Notify(string.Create(CultureInfo.InvariantCulture, $"Mission {request.Id} is taken already."), isError: true);
            return false;
        }

        string folder = $"{GameDevice}{request.Base.MissionDirectory.TrimEnd('/')}";
        if (!_host.TryReadShippedFile($"{folder}/{Core.Missions.NewMission.ScriptName}", out ReadOnlyMemory<byte> script))
        {
            Notify($"{_host.MissionName(request.Base)} has no {Core.Missions.NewMission.ScriptName} to build on.", isError: true);
            return false;
        }

        Igi1ImportBase level = new(request.Base.MissionDirectory, script, [.. LevelFiles(folder)]);
        MapImportRequest job = new(request.Map.Path, request.Reader, request.Id, request.Name, request.Base.Id, level, new AssetChoices { Look = request.Look })
        {
            Library = ReadLibrary(),
            MissionTexts = [.. MissionTexts()],
            Options = request.ClearanceMetres is { } lift ? new Igi1ImportOptions { ClearanceMetres = lift } : new Igi1ImportOptions(),
        };

        // The surfaces are only matched for a look that uses the game's own; the packs are read here, measured on the worker.
        List<Igi1PackFiles> packs = request.Look == AssetLook.Original && _catalogue is null ? [] : LevelPacks();
        Progress progress = new();
        _importCancel = new CancellationTokenSource();
        CancellationToken cancel = _importCancel.Token;
        _importing = BuildImport(_host.Work, job, packs, _catalogue, progress, cancel);

        Notify($"Importing {request.Map.Name}…");
        _host.Logger.Information("Editor", $"Importing {request.Map.Path} as mission {request.Id} on mission {request.Base.Id}, look {request.Look}.");
        string shown = string.Empty;
        _importSteps.Enqueue(() =>
        {
            if (progress.Stage is { } stage && stage != shown && _importing is { IsCompleted: false })
            {
                shown = stage;
                Notify(string.Create(CultureInfo.InvariantCulture, $"{request.Map.Name}: {stage.ToLowerInvariant()}… {progress.Done:P0}"));
            }

            if (_importing is not { IsCompleted: true } done)
            {
                return false;
            }

            _importing = null;
            _importCancel?.Dispose();
            _importCancel = null;
            if (cancel.IsCancellationRequested || !done.IsCompletedSuccessfully)
            {
                Exception? error = done.Exception?.GetBaseException();
                bool stopped = cancel.IsCancellationRequested || done.IsCanceled || error is OperationCanceledException;
                Notify(stopped ? $"Stopped importing {request.Map.Name}." : $"Could not import {request.Map.Name}: {error?.Message}", isError: !stopped);
                _host.Logger.Warning("Editor", $"Import of {request.Map.Path} ended: {error}");
                return true;
            }

            _catalogue ??= done.Result.Catalogue;
            FinishImport(request, done.Result.Map);
            return true;
        });
        return true;
    }

    // The worker never captures the editor or changes the live catalogue. The owner takes its result on a frame.
    private static Task<(MapImportResult Map, Igi1TextureCatalogue? Catalogue)> BuildImport(
        IWorkScheduler work, MapImportRequest job, List<Igi1PackFiles> packs, Igi1TextureCatalogue? catalogue,
        Progress progress, CancellationToken cancel) =>
        work.Run(() =>
        {
            SurfacePlanner? planner = null;
            if (packs.Count > 0 || catalogue is not null)
            {
                progress.Report(("Measuring I.G.I.'s surfaces", 0.02));
                catalogue ??= Catalogue(packs, cancel);
                planner = new SurfacePlanner(catalogue, Reader(packs));
            }

            return (MapImport.Run(job, planner, progress, cancel), catalogue);
        }, cancel);

    // Whether a mission is one an earlier import made, which a new import may write over.
    // Every file in the written mission's folder that the import does not write again.
    private void RemoveStale(IEnumerable<string> written)
    {
        HashSet<string> keep = new(written.Select(static p => p.Replace('\\', '/')), StringComparer.OrdinalIgnoreCase);
        string? objects = keep.FirstOrDefault(static p => p.EndsWith("/" + OpenIGI.Engine.Level.LevelLoader.ObjectsScriptName, StringComparison.OrdinalIgnoreCase));
        if (objects is null)
        {
            return;
        }

        foreach (string stale in _workspace.Project.FilesUnder(objects[..objects.LastIndexOf('/')]).Where(p => !keep.Contains(p)))
        {
            _workspace.Project.Revert(stale);
        }
    }

    private bool IsImported(int id) => _workspace.Project.Has($"{MapImport.FolderFor(id)}/{MapImport.ManifestName}");

    // An import's own steps: watching its job and opening what it made. They run every frame, whether or not a mission is
    // open -- an import is mostly started with none -- and apart from the scripted steps, which wait for an open mission.
    private readonly Queue<Func<bool>> _importSteps = new();

    private void RunImportSteps()
    {
        if (_importSteps.TryPeek(out Func<bool>? step) && step())
        {
            _importSteps.Dequeue();
        }
    }

    // The mission written into the project, found by the game, and opened with its surfaces beside it.
    private void FinishImport(ImportMapRequest request, MapImportResult result)
    {
        // Over an earlier import of its own, nothing of that one is left behind that this one does not write again: an old
        // build's files (the base level's terrain, a piece no longer thrown) would otherwise go on being loaded with it.
        if (IsImported(request.Id))
        {
            RemoveStale(result.Files.Select(static f => f.Item1));
        }

        foreach ((string path, byte[] bytes) in result.Files)
        {
            _workspace.Project.Write(path, bytes);
        }

        _workspace.Project.SetTarget(request.Id, MissionTarget.OpenIgi);
        _host.MountContent(_workspace.Project.LayerId, _workspace.Project.Name, _workspace.Project.FilesDirectory);
        _host.RescanMissions();

        // Opened a frame on, once the language archives holding its name have been read again.
        _importSteps.Enqueue(() =>
        {
            _host.OpenMission(request.Id);
            return true;
        });

        Igi1ImportReport report = result.Built.Report;
        int review = result.Plans.Count(static p => p.NeedsReview);
        int standing = result.Plans.Count(static p => !p.Choice.KeepsSource);
        _host.Logger.Information("Editor", string.Create(CultureInfo.InvariantCulture,
            $"Imported {result.Manifest.Key} as mission {request.Id}: {report.Models} models, {report.Placements} placed, {report.Triangles} triangles, {report.CollisionTriangles} solid; {result.Plans.Count} source textures ({standing} drawn as I.G.I.'s, {result.Plans.Count - standing} their own, {report.MissingTextures.Count} missing, {review} to review), {report.Textures} texture files added."));
        Notify(string.Create(CultureInfo.InvariantCulture,
            $"Imported {request.Map.Name} as mission {request.Id}. {(review > 0 ? $"{review} surface match{(review == 1 ? string.Empty : "es")} need a look." : "Opening it.")}"));
    }

    // Every level pack of the game's own missions, read as the original reads them.
    private List<Igi1PackFiles> LevelPacks()
    {
        List<Igi1PackFiles> packs = [];
        foreach (MissionDescriptor mission in _host.Missions.Where(static m => m.Id < ImportMapWizard.FirstNumber).OrderBy(static m => m.Id))
        {
            string folder = $"{GameDevice}{mission.MissionDirectory.TrimEnd('/')}";
            string? pack = _host.Files.EnumerateFiles(folder, "*.mtp").Select(Path.GetFileNameWithoutExtension).FirstOrDefault();
            if (pack is null)
            {
                continue;
            }

            string textures = $"{folder}/textures/{pack}.res";
            if (_host.TryReadShippedFile($"{folder}/{pack}.mtp", out ReadOnlyMemory<byte> mtp)
                && _host.TryReadShippedFile($"{folder}/models/{pack}.res", out ReadOnlyMemory<byte> models)
                && _host.TryReadShippedFile(textures, out ReadOnlyMemory<byte> pictures))
            {
                packs.Add(new Igi1PackFiles(textures[GameDevice.Length..], mtp, models, pictures));
            }
        }

        return packs;
    }

    // The catalogue kept from an earlier import of this installation, else measured now and kept.
    private static Igi1TextureCatalogue Catalogue(IReadOnlyList<Igi1PackFiles> packs, CancellationToken cancel)
    {
        string path = Path.Combine(SettingsPaths.GetUserDirectory(), "cache", "import", "igi1-catalogue.json");
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (Igi1PackFiles pack in packs)
        {
            cancel.ThrowIfCancellationRequested();
            hash.AppendData(SHA256.HashData(pack.Pack.Span));
            hash.AppendData(SHA256.HashData(pack.Textures.Span));
        }

        string key = Convert.ToHexStringLower(hash.GetHashAndReset());
        if (File.Exists(path) && Igi1TextureCatalogue.FromJson(File.ReadAllText(path), key) is { } kept)
        {
            return kept;
        }

        Igi1TextureCatalogue built = Igi1TextureCatalogue.Build(packs, Igi1SurfaceMaterials.Retail, cancel);
        cancel.ThrowIfCancellationRequested();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, built.ToJson(key));
        return built;
    }

    // Stand-ins read out of the packs already in hand.
    private static Func<string, string, ReadOnlyMemory<byte>?> Reader(IReadOnlyList<Igi1PackFiles> packs)
    {
        Dictionary<string, Formats.Ilff.IresArchive> archives = new(StringComparer.OrdinalIgnoreCase);
        return (archive, name) =>
        {
            if (!archives.TryGetValue(archive, out Formats.Ilff.IresArchive? opened))
            {
                if (packs.FirstOrDefault(p => p.TexturesPath.Equals(archive, StringComparison.OrdinalIgnoreCase)) is not { } pack)
                {
                    return null;
                }

                opened = Formats.Ilff.IresArchive.Read(pack.Textures);
                archives.Add(archive, opened);
            }

            return opened.Entries.FirstOrDefault(e => Path.GetFileNameWithoutExtension(e.Name.Replace('\\', '/')).Equals(name, StringComparison.OrdinalIgnoreCase))?.Data;
        };
    }

    // The person's earlier choices, which pre-fill the same textures on a new map.
    private static AssetChoices? ReadLibrary()
    {
        string path = LibraryPath;
        try
        {
            return File.Exists(path) ? AssetChoices.FromJson(File.ReadAllText(path)) : null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private static string LibraryPath => Path.Combine(SettingsPaths.GetUserDirectory(), "import", MapImport.ChoicesName);

    // What the worker says it is doing, read on the frame.
    private sealed class Progress : IProgress<(string Stage, double Done)>
    {
        private volatile Said? _now;

        public string? Stage => _now?.Stage;

        public double Done => _now?.Done ?? 0;

        public void Report((string Stage, double Done) value) => _now = new Said(value.Stage, value.Done);

        private sealed record Said(string Stage, double Done);
    }
}
