using System.Diagnostics.CodeAnalysis;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Configuration;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Textures;
using OpenIGI.Frontend;
using OpenIGI.Frontend.Saves;
using OpenIGI.Game.Config;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Host.Audio;
using OpenIGI.Host.Content;
using OpenIGI.Host.Menu;
using OpenIGI.Host.Titles;
using OpenIGI.UI.Screens;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Host;

/// <summary>Changing which game the session is running, without the process restarting.</summary>
/// <remarks>
/// <para>
/// <b>Everything a title owns is rebuilt; everything the session owns is kept.</b> The window, the
/// graphics device, the audio device, the console, the settings, the render scheduler and the wall
/// clock belong to the process. The file system's <c>LOCAL</c> device, the resource registry, the task
/// loop, the mission table, the content modules and every renderer belong to the game, and a switch
/// replaces all of them together.
/// </para>
/// <para>
/// The audio <em>device</em> is the session's and what plays through it is the title's, which is a line
/// worth stating because the first version of this did not draw it: the sound bank, the sound
/// definitions and the score all read through the <c>LOCAL</c> device, so a switch that left them
/// standing kept the outgoing game's menu theme playing under the incoming game's menu.
/// <see cref="ResetSoundsForTitle"/> is where that is put right.
/// </para>
/// <para>
/// The mechanism is not new. Promoting a menu backdrop into the played mission already swaps
/// <c>_loop</c>, <c>_resources</c> and <c>_resourceFileSystem</c> for a set built elsewhere, and the
/// mission preview loader already builds a complete title session off the render thread. This is that
/// same handover with the title changed as well.
/// </para>
/// </remarks>
public sealed partial class GameHost
{
    /// <summary>The category title diagnostics are logged under.</summary>
    private const string TitleLogCategory = "Title";

    /// <summary>Gets the title the session is running now.</summary>
    public GameTitle ActiveTitle => _titleRuntime.Title;

    private static string? ResolveTitleDataRoot(
        GameTitle target,
        GameTitle activeTitle,
        string? bindingRoot,
        string? gamePath)
    {
        if (!string.IsNullOrWhiteSpace(bindingRoot))
        {
            return bindingRoot;
        }

        if (target == activeTitle && !string.IsNullOrWhiteSpace(gamePath))
        {
            return gamePath;
        }

        return null;
    }

    /// <summary>Asks for a different game, to be taken up at the next frame boundary.</summary>
    /// <param name="titleId">The title's id, as <see cref="GameTitle.Id"/> gives it.</param>
    /// <returns><see langword="false"/> when nothing will happen, and the reason is logged.</returns>
    /// <remarks>
    /// Deferred rather than immediate, for the same reason a mission load is: the switch disposes the
    /// loop, the registry and every presenter, and doing that from inside the shell's own update would
    /// pull them out from under the pass that is drawing it.
    /// </remarks>
    public bool RequestTitle(string titleId)
    {
        if (string.IsNullOrWhiteSpace(titleId))
        {
            return false;
        }

        // The catalogue's titles; and where another game is opened anew rather than switched to (a browser's catalogue
        // holds only the game it loaded), every title there is -- the page decides whether it can open it.
        IEnumerable<GameTitle> offered = OpenTitleElsewhere is null ? _titles.Titles : _titles.Titles.Union(GameTitle.All);
        foreach (GameTitle candidate in offered)
        {
            if (!string.Equals(candidate.Id, titleId.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (candidate == ActiveTitle)
            {
                // Picking the game already running is a way back to the landing page, not a reload:
                // tearing a session down and rebuilding it identically would cost a second and change
                // nothing the player can see.
                return false;
            }

            if (!_titles.TryResolve(candidate, out TitleBinding? binding) || !binding.IsInstalled)
            {
                if (OpenTitleElsewhere is { } open)
                {
                    _logger.Information(TitleLogCategory, $"Opening {candidate.DisplayName} anew.");
                    return open(candidate.Id);
                }

                _logger.Warning(
                    TitleLogCategory,
                    $"{candidate.DisplayName} is not installed where this build looks for it, so it cannot be run.");
                return false;
            }

            _pendingTitle = candidate;
            return true;
        }

        _logger.Warning(TitleLogCategory, $"'{titleId}' is not a game this build runs.");
        return false;
    }

    /// <summary>Asks for the next installed game after the one running, wrapping round.</summary>
    /// <remarks>
    /// What <c>-titlecycle</c> drives, and what a selector would do if it only had Next. Skips titles
    /// that are not installed rather than requesting one and being refused, so a machine with one game
    /// simply stays on it instead of logging a warning every cycle.
    /// </remarks>
    private void RequestNextInstalledTitle()
    {
        IReadOnlyList<GameTitle> titles = _titles.Titles;
        int start = 0;
        for (int i = 0; i < titles.Count; i++)
        {
            if (titles[i] == ActiveTitle)
            {
                start = i;
                break;
            }
        }

        for (int step = 1; step <= titles.Count; step++)
        {
            GameTitle candidate = titles[(start + step) % titles.Count];
            if (candidate != ActiveTitle
                && _titles.TryResolve(candidate, out TitleBinding? binding)
                && binding.IsInstalled)
            {
                RequestTitle(candidate.Id);
                return;
            }
        }
    }

    /// <summary>Takes up a requested title. Call between frames, with nothing half-drawn.</summary>
    /// <returns><see langword="true"/> when the session changed games and the shell must be rebuilt.</returns>
    private bool SwitchTitleIfDue()
    {
        if (_pendingTitle is not { } target)
        {
            return false;
        }

        _pendingTitle = null;

        if (!_titles.TryResolve(target, out TitleBinding? binding))
        {
            _logger.Warning(TitleLogCategory, $"'{target.Id}' resolved to nothing between the request and the switch.");
            return false;
        }

        // A reload of the active title keeps the installation the running session already uses.
        // Switching titles still requires the catalogue to provide a usable root.
        string? dataRoot = ResolveTitleDataRoot(target, ActiveTitle, binding.DataRoot, _gamePath);
        if (string.IsNullOrWhiteSpace(dataRoot))
        {
            _logger.Warning(TitleLogCategory, $"Cannot switch to {target.DisplayName}: no data root configured.");
            return false;
        }

        var clock = System.Diagnostics.Stopwatch.StartNew();
        _logger.Information(TitleLogCategory, $"Switching to {target.DisplayName}.");

        // The level first, because it holds the largest things and two of them are worker threads still
        // tracing it. Everything below replaces what the level was built out of, so releasing it after
        // would release it against a session it never belonged to.
        ReleasePlayedMission();
        ReleaseTitleScopedPresentation();

        _titleRuntime = binding.Runtime;
        HoldTitleGraphicsPreset();
        _gameplayFiles = binding.GameplayFiles ?? Game.Multiplayer.GameplayFileLayout.None;
        _presentation = binding.Presentation;
        _hudOverlay = null;
        _firstPerson = null;
        (_worldView as IDisposable)?.Dispose();
        _worldView = null;
        _viewpoint = null;
        _worldBuilder = binding.WorldBuilder;
        BindMission(_titles, binding);
        RestoreTitleInputBindings();
        _missionCatalogue = binding.Missions;
        _gamePath = dataRoot;

        // The shared animation sets are read from _gamePath, so they belong to the title and not to the
        // session. Left standing across a switch they hand the incoming game the outgoing one's
        // skeletons -- and a set that is merely present is enough to send the mission down a path it
        // would otherwise have skipped, which is how a switch to a title with no animations at all
        // ended in an unhandled exception rather than a warning.
        _hosted.Prefetch();

        // The same file system, re-pointed. VirtualFileSystem keys devices by name, so registering a
        // second LOCAL replaces the first -- which matters because the console, the audio system and the
        // settings all hold this instance and would not see a replacement.
        _fileSystem.RegisterDevice(new LocalFileDevice(_gamePath));
        FileSystemConfig
            .LoadOrDefault(Path.Combine(_gamePath, FileSystemConfig.DefaultFileName), _titleRuntime.Layout)
            .ApplyTo(_fileSystem);

        LoadTitleResources();
        _contentLayers.Report(_overrideScan);
        LoadTitleSession();

        // After the session, because the score is one of the things it registers natives against, and
        // after the LOCAL device above, because the menu archive this re-mounts is read through it.
        ResetSoundsForTitle();

        RebuildPreviewContext();

        _logger.Information(
            TitleLogCategory,
            $"{target.DisplayName} is up in {clock.Elapsed.TotalMilliseconds:F0} ms: "
                + $"{_missions.Count} mission(s).");
        return true;
    }

    // The picture the running title offers: a title that holds one preset (GameTitle.GraphicsPresetHeld) is drawn with it, the
    // player's own picture kept aside for a title that offers every preset -- and for the settings file meanwhile.
    private void HoldTitleGraphicsPreset()
    {
        GraphicsPreset? held = ActiveTitle.GraphicsPresetHeld;
        if (GraphicsPresetRegistry.Default.HeldPreset != held)
        {
            GraphicsPresetRegistry.Default.Hold(held);
            _logger.Information(TitleLogCategory, held is { } preset
                ? $"{ActiveTitle.DisplayName} offers the {preset} graphics preset for now; the player's own is kept for later."
                : $"{ActiveTitle.DisplayName} offers every graphics preset; the player's own is back.");
        }
    }

    /// <summary>Builds the running title's resource registry and the archives the menus resolve through.</summary>
    /// <remarks>
    /// The first of the two phases a title comes up in. It is separate because of when each is possible
    /// rather than for tidiness: the menus need their string table before the console, the settings and
    /// the render scheduler exist, and the task loop below cannot be built until they do. A switch runs
    /// both back to back; start-up runs them where each becomes possible.
    /// </remarks>
    private void LoadTitleResources()
    {
        // The session's archives are the TITLE's: menusystem.res holds the menu's own labels and
        // missions.res the mission names, and both are different files in a different installation.
        //
        // Kept as bytes as well as registered, because a mission previewed for the menu builds into its
        // own registry on a worker and that registry becomes the game's if the preview is promoted.
        _sessionArchives.Clear();
        _resourceFileSystem = _fileSystem;
        _resources = new ResourceRegistry(_resourceFileSystem, _logger);

        // The content layers: the player's load order of packs and the game folder's own overrides
        // folder, each a tree mirroring the installation. Anything in one replaces the asset that lives at
        // the same path -- an archived texture by the directory its archive sits in, a loose file by its
        // own path -- and the highest enabled layer that has a path wins it.
        //
        // Rebuilt per title rather than once at boot: the local folder is the INSTALLATION's, and the
        // profile holds a separate list for each game, so a session that switches games has to take the
        // other one's. See ContentLayers for the order and the development and legacy folders.
        string? dataRoot = _resourceFileSystem.TryGetDevice(LocalFileDevice.DeviceName, out IFileDevice? local)
            && local is LocalFileDevice localDevice
                ? localDevice.RootDirectory
                : null;

        _overrides = new ResourceOverrides(
            ContentLayers.Resolve(_titleRuntime.Title.Id, dataRoot, _options, _logger, _titleRuntime.ContentFolders),
            _logger)
        {
            // Carried across a title switch: F8 is the player's, not the title's.
            Bypassed = !_overridesApplied,
        };

        _resources.Overrides = _overrides;

        // A session's shield on the files a level plays from outlives the layers it covers: a game read again keeps it.
        if (_tickObserver is not null)
        {
            _overrides.Withheld = WithheldInSession;
        }

        // Scanned here, because the archives mounted below consult it. Reported by the caller, once the
        // console has started and the player's log verbosity is in force.
        _overrideScan = _overrides.Rescan();

        // The editor's project, played as well as edited: mounted before the missions are looked for, so a mission made in
        // the editor is in the menus.
        string project = Editor.EditorProjects.DefaultFiles(_titleRuntime.Title.Id);
        if (Editor.EditorCVars.PlayProject.Value && Directory.Exists(project))
        {
            _overrideScan = _overrides.Mount(new OverrideLayer(Editor.EditorProjects.DefaultLayerId, "Editor project", project));
        }

        // The text, in the language the player chose (GameHost.Language.cs).
        _textResources = _resources;
        _menuStrings = new MenuStringTable(_resources);
        MountLanguage();
    }

    /// <summary>
    /// Builds the running title's task loop, mission table and content session.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Called once from start-up and again on every switch, which is what keeps the two honest: there is
    /// no separate boot path for a switch to drift away from. What it deliberately does NOT touch is
    /// anything the process owns — the console has already wrapped the log, the settings are loaded, the
    /// audio device is open, and none of that is a game's to replace.
    /// </para>
    /// <para>
    /// The wall clock is kept too, and that is load-bearing rather than incidental: a new
    /// <see cref="GameLoop"/> starts its own <c>GameClock</c> at tick zero, and every elapsed reading in
    /// the frame loop would jump backwards at the moment of the swap. The schedule is carried across the
    /// same way a promoted backdrop carries it.
    /// </para>
    /// </remarks>
    private void LoadTitleSession()
    {
        // The title's structural task types, not the engine's fixed set: what makes a type structural is
        // that the title's own editor emits no declaration for it, and the two games disagree by one
        // name. A loop carrying the wrong set refuses every level of the other game.
        GameLoop outgoing = _loop;
        _loop = new GameLoop(
            time: _timeSource,
            host: _flowHost,
            renderer: _scheduler,
            logger: _logger,
            structuralTypes: _titleRuntime.Layout.StructuralTaskTypes);

        if (outgoing is not null)
        {
            _loop.Clock.AdoptScheduleFrom(outgoing.Clock);
        }

        // A build that offers only the opening of the campaign cuts the catalogue itself, so every route
        // into a mission -- the lists, a save slot, the command line, a finished mission's successor --
        // meets the same limit without knowing there is one.
        IMissionCatalogue<MissionDescriptor> titleMissions = _missionCatalogue(_logger);

        // A mod's campaigns are listed apart from the game's, so their missions are kept out of its progression.
        _sideCampaigns = _titleRuntime.Campaigns.Count > 0 ? new SideCampaignMissionCatalogue(titleMissions, _titleRuntime.Campaigns) : null;
        IMissionCatalogue<MissionDescriptor> gameMissions = (IMissionCatalogue<MissionDescriptor>?)_sideCampaigns ?? titleMissions;
        CampaignLimitedMissionCatalogue? limitedMissions = _options.CampaignMissionLimit is { } limit
            ? new CampaignLimitedMissionCatalogue(gameMissions, limit)
            : null;
        _missions = limitedMissions ?? gameMissions;
        _missions.Register(_loop.Natives);
        _missionState.Register(_loop.Natives);

        if (_audioOut.Music is not null)
        {
            new GameMusicNatives(_audioOut.Music).Register(_loop.Natives);
        }

        // Every session can find the other games' installations, for content that reads one game's data in another.
        ServiceCatalog hostServices = new();
        hostServices.Provide<ITitleDataLocator>(new InstalledTitles(_titles, _titleRuntime.Title, _gamePath));
        hostServices.Provide<ITitleAudioMixer>(new GuestAudioMixer(_audioOut, _logger));
        hostServices.Provide(new PlayedMods(_titleRuntime.Mods));
        _title = TitleSession.Start(
            _titleRuntime.Modules, _loop, _fileSystem, _resources, _logger, loadTables: false, inherited: hostServices);
        LoadModPostPasses();

        _mission.AdoptTitleServices(_title.Services);

        try
        {
            _missions.Scan(_fileSystem, _resources, _loop.Natives);
            _title.LoadTables(_loop, _fileSystem, _resources, _logger);
            _menuMissions = _missions;

            if (limitedMissions is not null)
            {
                _logger.Information(
                    "Mission",
                    $"This build offers the first {limitedMissions.Limit} mission(s) of the campaign; {limitedMissions.Count} are available.");

                // The profiles were read before the scan, and one from the full game can be further along
                // than this build goes.
                foreach (PlayerProfile profile in _configuration.Profiles)
                {
                    string title = _titleRuntime.Title.Id;
                    if (profile.MissionOf(title) is > 0 and var reached)
                    {
                        profile.SetMission(title, limitedMissions.ClampToOffered(reached));
                    }
                }
            }
        }
        catch (EngineFatalException ex)
        {
            _logger.Warning("Mission", $"The mission scan failed, so no missions are selectable: {ex.Message}");
        }

        RebuildPreviewContext();
    }

    /// <summary>Rebuilds what a menu backdrop is built from on a worker.</summary>
    /// <remarks>
    /// Half of it is the title's — its content modules, its structural task types, its format profile
    /// and the service table its modules published — so a switch that left the old one standing would
    /// have the menu previewing the incoming game's levels through the outgoing game's content.
    /// <para>
    /// Its own step because of when it is possible: the detail maps and the lamp manifest it also
    /// carries are built later in start-up than the session is, and none of it is mutated afterwards,
    /// which is what makes it safe to hand to a worker.
    /// </para>
    /// </remarks>
    private void RebuildPreviewContext()
    {
        // What a backdrop needs to be built on a worker, rebuilt because half of it is the title's: its
        // modules, its structural types, its format profile and its service table.
        // The title the backdrop belongs to, so its fixture list is not confused with the other
        // game's: the two number their missions independently and the ranges overlap.
        _previewContext = new MissionPreviewContext(
            _timeSource,
            _flowHost,
            _scheduler,
            _missionState,
            _detailMaps,
            // A copy: a change of language rewrites the session's while a worker may be registering these.
            new Dictionary<string, byte[]>(_sessionArchives),
            _overrides,
            _lampManifest,
            _sdfCache,
            _title.Services,
            _titleRuntime.Modules,
            _titleRuntime.Layout.StructuralTaskTypes,
            _titleRuntime.Formats,
            _worldBuilder,
            _device.Capabilities.SupportsCompute,
            _titleRuntime.Title.Id,
            _device.Capabilities.SupportsBlockCompression,
            _loadGate);
    }

    /// <summary>The campaign as the shell lists it, for the title running now.</summary>
    /// <remarks>
    /// <para>
    /// The <em>progression</em>, not the browser order. Both are the catalogue's to define and they
    /// differ: the progression is the campaign exactly, while the browser order is everything the
    /// install holds with the campaign first. The screen this fills is headed CAMPAIGN, so it wants the
    /// former — and the distinction only started to matter when the sequel could be reached, because
    /// its browser order ends with six deathmatch maps and the screen offered them as missions 20 to 25.
    /// </para>
    /// <para>
    /// Not the scan's order either, which is a directory walk and therefore alphabetical — it listed
    /// level 10 between level 1 and level 2. What the progression is, is the title's: one game chains
    /// each mission to the next and the other numbers them by location and level.
    /// </para>
    /// </remarks>
    private List<MissionInfo> ShellMissions()
    {
        List<MissionInfo> missions = [];
        int number = 1;

        foreach (MissionDescriptor descriptor in _missions.InProgressionOrder())
        {
            missions.Add(ShellMission(descriptor, number++, campaign: null));
        }

        // Each campaign a mod adds, after the game's, numbered from its own first mission. A build cut to the opening of the
        // game's campaign offers none of them: its catalogue does not hand them out.
        if (_sideCampaigns is { } side && ReferenceEquals(_missions, side))
        {
            foreach (TitleCampaign campaign in side.Campaigns)
            {
                number = 1;
                foreach (MissionDescriptor descriptor in side.InSideCampaignOrder(campaign))
                {
                    missions.Add(ShellMission(descriptor, number++, campaign.Name));
                }
            }
        }

        _shellMissions = missions;
        return missions;
    }

    // One mission as the shell lists it, its strings looked up in the menus' language table.
    private MissionInfo ShellMission(MissionDescriptor descriptor, int number, string? campaign) =>
        new(
            descriptor.Id,
            number,
            Shown(descriptor.Name),
            Shown(descriptor.Description),
            descriptor.BriefingSprite,
            campaign);

    /// <summary>A text of the title's menus as the player reads it: a key such as <c>Mission 2 Name</c> looked up in the menus'
    /// strings, in the language they are shown in; the text itself where there is no such key.</summary>
    /// <param name="key">The key, or the text.</param>
    /// <returns>The text shown.</returns>
    internal string Shown(string key) => _menuStrings?.Get(key) ?? key;

    /// <summary>Builds the shell's context for the title running now.</summary>
    /// <param name="host">The seam the shell acts through; it belongs to the session, not to a game.</param>
    /// <param name="theme">The fonts and colours, likewise.</param>
    /// <param name="saves">The player's save slots, likewise.</param>
    /// <returns>A context listing this build's games with the running one current.</returns>
    private ShellContext BuildShellContext(IShellHost host, UiTheme theme, SaveSlotStore saves) =>
        new(
            theme,
            host,
            new ScreenStack { Sounds = new ShellSounds(this) },
            TitleCatalogue(),
            ActiveTitle.Id,
            ShellMissions(),
            CVarRegistry.Default,
            GraphicsPresetRegistry.Default,
            _configuration,
            saves);

    /// <summary>Drops the presenters a title owns, which a switch replaces rather than reuses.</summary>
    /// <remarks>
    /// <see cref="ReleasePlayedMission"/> already drops the world, ground and sky, because those go with
    /// a level. These are the ones the menu keeps up behind it — a backdrop is a level too — and a
    /// switch that left them standing would draw the outgoing game's forest over the incoming one's.
    /// </remarks>
    private void ReleaseTitleScopedPresentation()
    {
        _forest?.Dispose();
        _forest = null;
        _water?.Dispose();
        _water = null;
        _retailWeather?.Dispose();
        _retailWeather = null;
        _shadowPass = null;
        _showcaseCamera = null;

        // NOT _menuCameras. It reads as title-scoped -- a backdrop is a level, and the rest of this
        // method drops what a level owns -- but it is one JSON file covering both games, and every entry
        // names the game it belongs to. Emptied here it was never reloaded: only the boot path loads it,
        // so after the FIRST switch no title had its authored cameras, including the one switched back
        // to. Both games then fell to derived places, and on the first game's large outdoor maps a
        // derived pick is a different and worse shot than the authored one -- which is exactly the
        // "backdrops in the wrong place after switching" this looked like.
    }

    /// <summary>The games the shell lists, each bound to its own installation.</summary>
    /// <remarks>
    /// Rebuilt whenever the shell is, because which entry is the current one moves with the running
    /// title — and because a title's profile is a disk check, so a drive unplugged mid-session shows as
    /// what it is rather than as what it was at boot.
    /// </remarks>
    private IReadOnlyList<GameProfile> TitleCatalogue() =>
        [.. GameProfileResolver.BuildCatalogue(
                ActiveTitle,
                _gamePath,
                null,
                null,
                title => _titles.TryResolve(title, out TitleBinding? other) ? other.DataRoot : null)
            .Select(profile => OpenTitleElsewhere is not null && !profile.IsInstalled
                ? new GameProfile(profile.Title, profile.DataRoot) { PlayableElsewhere = true }
                : profile)];

    /// <summary>Gets or sets how a host that cannot run another game in this session opens it anew instead.</summary>
    /// <remarks>
    /// A browser holds one game's files at a time, so choosing the other reloads the page into it -- downloaded once and
    /// kept, like the first. Given the title's id; returns whether that is happening. Null where a switch is in-process.
    /// </remarks>
    public Func<string, bool>? OpenTitleElsewhere { get; set; }

    /// <summary>Brings what is loaded up to date with the content layers, after anything changed them.</summary>
    /// <param name="report">Receives a sentence on what was reloaded.</param>
    /// <returns>How many registered resources were swapped.</returns>
    /// <remarks>
    /// The one path F8, a rescan and a layer switched on or off all take. Reloading the RESOURCES is only
    /// half of it: everything already decoded from them -- an uploaded texture, the ground, the surface
    /// cache's baked diffuse -- holds its own copy, so those are rebuilt too, and only when something
    /// actually moved, because the reload is a visible hitch.
    /// </remarks>
    private int ApplyOverrideChange(out string report)
    {
        int swapped = _resources.ReapplyOverrides();
        report = $"{swapped} registered resource(s) swapped, {_resources.OverriddenCount} now standing in.";

        if (swapped > 0)
        {
            _world?.ReloadTextures();
            report += RebuildTitleScenery() || ReloadTerrainTiles() ? " Textures and ground reloaded." : " Textures reloaded.";

            // The card atlas has the diffuse baked into it, so the indirect light is still bouncing off
            // the old pixels until it is captured again. Discarding it re-converges the GI with it.
            _gi.DiscardSurfaceCache();
        }

        return swapped;
    }

    /// <summary>Puts the ground back up from whatever the resource registry now hands over.</summary>
    /// <returns><see langword="true"/> when the ground was re-uploaded.</returns>
    /// <remarks>
    /// <para>
    /// A level's ground atlas is a LOOSE file, not an entry in an archive, and the two are replaced by
    /// different halves of the machinery: an archived texture is swapped in the registry and picked up by
    /// <c>WorldRenderer.ReloadTextures</c>, while a loose one is dropped from the registry and re-read on
    /// the next load. Nothing re-loads the ground by itself, because the atlas is decoded once when the
    /// level is built -- so without this the pack goes on and off every wall in the level and the ground
    /// underneath it never moves.
    /// </para>
    /// <para>
    /// Only for a mission being PLAYED. A menu backdrop's terrain was built by the preview's own private
    /// registry, and the session's is not the one holding its bytes.
    /// </para>
    /// </remarks>
    private bool ReloadTerrainTiles()
    {
        if (_terrain is null || _session.Mission is not { } mission)
        {
            return false;
        }

        if (!_resources.TryLoad(mission.TerrainBasePath + ".tex", out ReadOnlyMemory<byte> bytes))
        {
            return false;
        }

        try
        {
            string path = mission.TerrainBasePath + ".tex";
            _terrain.ReloadTiles(TexAtlasFile.Read(bytes),
                _resources.IsOverridden(path) ? OpenIGI.Core.Resources.OverridePath.For(path) : null);
            return true;
        }
        catch (TextureFormatException error)
        {
            _logger.Warning("Overrides", $"The ground atlas did not decode: {error.Message}");
            return false;
        }
    }

    // The games installed beside this one, as the catalogue binds them. The one being played is where the host plays it
    // from: -game names it, and the catalogue only knows the title's variable and the folders it searches, so a run the
    // launcher started (-game, no IGI_GAME_PATH) would otherwise find its own game missing (#19).
    internal sealed class InstalledTitles(ITitleCatalog titles, GameTitle active, string activeRoot) : ITitleDataLocator
    {
        public bool TryGetDataRoot(GameTitle title, [NotNullWhen(true)] out string? dataRoot)
        {
            dataRoot = title == active ? activeRoot
                : titles.TryResolve(title, out TitleBinding? binding) ? binding.DataRoot
                : null;
            return !string.IsNullOrWhiteSpace(dataRoot)
                && Directory.Exists(dataRoot)
                && File.Exists(Path.Combine(dataRoot, title.SignatureFile));
        }
    }
}
