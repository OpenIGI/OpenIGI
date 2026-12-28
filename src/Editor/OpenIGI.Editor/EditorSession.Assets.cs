using System.Globalization;
using System.Text;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Editor.Panels;
using OpenIGI.Formats.Textures;
using OpenIGI.Game.World;
using OpenIGI.Import;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.Igi1;
using OpenIGI.Import.Scene;
using OpenIGI.Import.Sources;

namespace OpenIGI.Editor;

/// <summary>The Assets panel's side of the session: an imported map's surfaces, loaded when it opens, changed a step at a time, applied by a rebuild.</summary>
/// <remarks>
/// <para>
/// A mission is an import when the project keeps a manifest for it (<see cref="MapImport.FolderFor"/>). Its board is made off
/// the frame -- the map read again from where it was imported from, the game's catalogue kept from the import -- and is ready
/// a moment after the mission opens.
/// </para>
/// <para>
/// A change is recorded in the mission's history as the board's choices before and after, so Ctrl+Z takes it back exactly.
/// Apply rebuilds the mission with the choices made (on the worker), writes it over the project's copy, keeps the person's
/// choices in their library, and reloads.
/// </para>
/// </remarks>
internal sealed partial class EditorSession
{
    private readonly AssetsPanel _assets;
    private SurfaceBoard? _board;
    private MissionDocument? _boardDocument;
    private CancellationTokenSource? _assetLifetime;
    private Task<LoadedBoard?>? _boardLoading;
    private PendingRebuild? _applying;
    private ImportedScene? _boardScene;

    // The Assets panel, docked with the others.
    private AssetsPanel RegisterAssetsPanel(Host.Editor.IEditorHost host)
    {
        AssetsPanel panel = new(_theme, AssetsLinks(), new UI.Rhi.RhiImageFactory(host.Device));
        _dock.Register(new UI.Editor.Docking.DockPanel("assets", "Assets", panel) { Icon = UI.Kit.KitIcon.Image });
        return panel;
    }

    private AssetsLinks AssetsLinks() => new(
        () => _board,
        name => _boardScene?.Textures.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Image,
        GamePicture,
        ChangeSurfaces,
        ApplySurfaces,
        () => _applying is not null,
        static _ => { });

    // Once a frame: the board follows the open mission.
    private void UpdateAssets()
    {
        if (!_host.Authoring.CanImportGeometry)
        {
            return;
        }

        if (!ReferenceEquals(_boardDocument, _workspace.Document))
        {
            ReleaseBoard();
            _boardDocument = _workspace.Document;
            if (_workspace.Mission is { } mission && ReadManifest(mission.Id) is { } manifest)
            {
                _assetLifetime = new CancellationTokenSource();
                _boardLoading = LoadBoard(manifest, _assetLifetime.Token);
            }
        }

        if (!_host.IsWarmingUp && _applying is { Work.IsCompleted: true } pending)
        {
            _applying = null;
            FinishRebuild(pending);
        }

        if (_boardLoading is { IsCompleted: true } loaded)
        {
            _boardLoading = null;
            if (loaded.IsCompletedSuccessfully && loaded.Result is { } made)
            {
                _board = made.Board;
                _boardScene = made.Scene;
                _catalogue ??= made.Catalogue;
            }

            if (_board is null)
            {
                _host.Logger.Warning("Editor", $"The imported map's surfaces could not be loaded: {loaded.Exception?.GetBaseException().Message ?? "its map is no longer where it was imported from"}.");
            }
            else if (_board.Counts.Review > 0)
            {
                _dock.Show("assets", beside: "inspector");
                _assets.SelectFirst();
                Notify(string.Create(CultureInfo.InvariantCulture, $"{_board.Counts.Review} surface match{(_board.Counts.Review == 1 ? string.Empty : "es")} need a look: Assets > Review."));
            }
        }
    }

    private MapImportManifest? ReadManifest(int mission)
    {
        string path = _workspace.Project.PathFor($"{MapImport.FolderFor(mission)}/{MapImport.ManifestName}");
        try
        {
            return File.Exists(path) ? MapImportManifest.FromJson(File.ReadAllText(path)) : null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private AssetChoices ReadChoices(int mission)
    {
        string path = _workspace.Project.PathFor($"{MapImport.FolderFor(mission)}/{MapImport.ChoicesName}");
        try
        {
            return (File.Exists(path) ? AssetChoices.FromJson(File.ReadAllText(path)) : null) ?? new AssetChoices();
        }
        catch (IOException)
        {
            return new AssetChoices();
        }
    }

    // The map read again and the catalogue made (or kept), off the frame; the packs read here, as every host read is.
    private Task<LoadedBoard?> LoadBoard(MapImportManifest manifest, CancellationToken cancel)
    {
        AssetChoices choices = ReadChoices(manifest.Mission);
        AssetChoices? library = ReadLibrary();
        List<Igi1PackFiles> packs = LevelPacks();
        Igi1TextureCatalogue? existing = _catalogue;
        return _host.Work.Run<LoadedBoard?>(() =>
        {
            if (!File.Exists(manifest.SourcePath) || MapSources.ReaderFor(manifest.SourcePath, MapReaders) is not { } reader)
            {
                return null;
            }

            ImportedScene scene = reader.Read(manifest.SourcePath, cancel);
            cancel.ThrowIfCancellationRequested();
            Igi1TextureCatalogue catalogue = existing ?? Catalogue(packs, cancel);
            SurfaceBoard board = new(scene, new SurfacePlanner(catalogue, Reader(packs)), choices, library);
            return new LoadedBoard(board, scene, catalogue);
        }, cancel);
    }

    private void ReleaseBoard()
    {
        _assetLifetime?.Cancel();
        _assetLifetime?.Dispose();
        _assetLifetime = null;
        _boardDocument = null;
        _boardLoading = null;
        _applying = null;
        _board = null;
        _boardScene = null;
    }

    private Dictionary<string, TextureImage?>? _gamePictures;

    // One of the game's textures, by name, from the archive the catalogue says holds it.
    private TextureImage? GamePicture(string name)
    {
        _gamePictures ??= new(StringComparer.OrdinalIgnoreCase);
        if (_gamePictures.TryGetValue(name, out TextureImage? known))
        {
            return known;
        }

        TextureImage? picture = null;
        if (_catalogue?.Find(name) is { } entry && _host.TryReadShippedFile($"{GameDevice}{entry.Archive}", out ReadOnlyMemory<byte> archive))
        {
            Formats.Ilff.IresEntry? found = Formats.Ilff.IresArchive.Read(archive).Entries
                .FirstOrDefault(e => Path.GetFileNameWithoutExtension(e.Name.Replace('\\', '/')).Equals(name, StringComparison.OrdinalIgnoreCase));
            if (found is not null && TexFile.IsTexture(found.Data.Span))
            {
                picture = TexFile.LoadLevelZero(found.Data);
            }
        }

        _gamePictures[name] = picture;
        return picture;
    }

    // A change as one step of the mission's history: the board's choices before and after.
    private void ChangeSurfaces(string name, Action<SurfaceBoard> change)
    {
        if (_board is not { } board)
        {
            return;
        }

        AssetChoices before = board.Snapshot();
        change(board);
        _workspace.History.Record(new SurfaceStep(name, board, before, board.Snapshot()));
    }

    // The mission rebuilt with the choices made, on the worker; written, remembered and reloaded when it is done.
    private void ApplySurfaces()
    {
        if (!_host.Authoring.CanImportGeometry || _board is not { } board || _assetLifetime is not { } lifetime || _applying is not null
            || _workspace.Mission is not { } mission || ReadManifest(mission.Id) is not { } manifest
            || _host.Missions.FirstOrDefault(m => m.Id == manifest.BaseMission) is not { } level
            || MapSources.ReaderFor(manifest.SourcePath, MapReaders) is not { } reader)
        {
            Notify("This map cannot be rebuilt: its source map or its base level is gone.", isError: true);
            return;
        }

        string folder = $"{GameDevice}{level.MissionDirectory.TrimEnd('/')}";
        if (!_host.TryReadShippedFile($"{folder}/{Core.Missions.NewMission.ScriptName}", out ReadOnlyMemory<byte> script))
        {
            return;
        }

        AssetChoices choices = board.Snapshot();
        MapImportRequest job = new(manifest.SourcePath, reader, mission.Id, _workspace.MissionName, level.Id,
            new Igi1ImportBase(level.MissionDirectory, script, [.. LevelFiles(folder)]), choices)
        {
            Library = ReadLibrary(),
            MissionTexts = [.. MissionTexts()],
        };
        List<Igi1PackFiles> packs = LevelPacks();
        Igi1TextureCatalogue? catalogue = _catalogue;
        CancellationToken cancel = lifetime.Token;
        Task<MapImportResult> work = _host.Work.Run(() => MapImport.Run(
            job, new SurfacePlanner(catalogue ?? Catalogue(packs, cancel), Reader(packs)), cancel: cancel), cancel);
        _applying = new PendingRebuild(_workspace.History.Revision, work);
        Notify("Rebuilding the map with its surfaces…");
    }

    private void FinishRebuild(PendingRebuild pending)
    {
        if (!pending.Work.IsCompletedSuccessfully)
        {
            Notify($"Could not rebuild the map: {pending.Work.Exception?.GetBaseException().Message}", isError: true);
            return;
        }

        MapImportResult result = pending.Work.Result;
        if (_board is not { } board || _workspace.Mission?.Id != result.Manifest.Mission || pending.Revision != _workspace.History.Revision)
        {
            Notify("The mission changed during the rebuild. Review your edits before applying surfaces again.", isError: true);
            return;
        }

        foreach ((string path, byte[] bytes) in result.Files)
        {
            _workspace.Project.Write(path, bytes);
        }

        AssetChoices library = ReadLibrary() ?? new AssetChoices();
        board.RememberIn(library);
        Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath)!);
        File.WriteAllText(LibraryPath, library.ToJson(), Encoding.UTF8);
        _host.ReloadMission();
        Notify(string.Create(CultureInfo.InvariantCulture, $"Rebuilt with {board.Counts.Igi} of I.G.I.'s surfaces and {board.Counts.Own} of the map's own."));
    }

    private sealed record LoadedBoard(SurfaceBoard Board, ImportedScene Scene, Igi1TextureCatalogue Catalogue);

    private sealed record PendingRebuild(long Revision, Task<MapImportResult> Work);

    // One change of an imported map's surfaces, taken back by putting the choices before it back.
    private sealed class SurfaceStep(string name, SurfaceBoard board, AssetChoices before, AssetChoices after) : IEditorCommand
    {
        public string Name => name;

        public void Apply() => board.Restore(after);

        public void Undo() => board.Restore(before);
    }
}
