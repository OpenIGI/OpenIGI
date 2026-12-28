using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Level;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Host.Menu;
using OpenIGI.Host.Services;
using OpenIGI.Presentation;
using OpenIGI.Presentation.Lighting;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Host;

public sealed partial class GameHost
{
    // The mission being played: which, its level tree, and how far it has got to being decided.
    private readonly MissionSession _session;

    /// <summary>Gets whether the mission-failed page is up: what a versus test checks never opens.</summary>
    internal bool ShowsMissionFailed => _session.FailedMenu;

    // How many levels have been loaded, for the editor to know whether what it saved is in the level that is up.
    private int _levelLoads;

    // The hour supplied for a directly launched mission, if any.
    private float? _launchHour;

    internal void StartMission(int id)
    {
        if (!_missions.TryGet(id, out MissionDescriptor? chosen))
        {
            _logger.Warning("Mission", $"Asked to start mission {id}, which is not registered.");
            return;
        }

        // A co-op host's players load the mission alongside it, from now rather than once its own is up.
        if (TickObserver is Multiplayer.ISessionHold hosting)
        {
            hosting.AnnounceGoing(id.ToString(System.Globalization.CultureInfo.InvariantCulture));

            // And the mission after it, whose files a player's copy may differ in: fetched while this one is played, so going on
            // to it waits for nothing.
            if (_missions.TryGet(chosen.NextMissionId, out MissionDescriptor? next) && next is not null)
            {
                hosting.Foresee(next.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        // The hold starts before anything blocks, and so does the panel. Everything below this line
        // runs on the render thread without presenting, so without a frame pushed out here the window
        // simply freezes on whatever it was last showing for the half second it takes -- and the warm-up
        // panel cannot cover that, being drawn by the loop this is blocking. One frame now, holding the
        // picture the player was looking at, and the panel is already up when the load blocks.
        BeginMissionWarmUp(chosen);
        PresentLoadingFrame();

        // A community map being played stays laid over the game for its own mission started again; and a race goes on over its
        // own mission started again.
        _missionStarting = id;
        try
        {
            ReleasePlayedMission(keepMap: _playedMap?.MissionId == id);
        }
        finally
        {
            _missionStarting = null;
        }

        _logger.Information("Mission", $"Starting {chosen}.");
        _levelLoads++;
        LevelTask levelRoot = (LevelTask)_loop.Tasks.New(_loop.Tasks.Root, _loop.Types.Get(EngineTaskTypes.Level));
        _session.Begin(chosen, levelRoot);

        // The menu's lite profile ends here, before anything below reads the variables it overrides.
        UpdateBackdropProfile();
        _computerOpen = false;
        _computerFlight.Reset();

        // The marker belongs to a task in the level being torn down; carrying its fade into the next
        // one would project a dead anchor for a frame.
        _interactionPrompt.Reset();
        // Start with just the menu sounds. The loader mounts this level's bank after rebinding its alias.
        ResetSoundsForMission();

        // The resource registry may have arrived from a promoted preview, but audio and other session
        // services retain the file system created at startup. Both aliases must move before the loader
        // reads through either side.
        if (!ReferenceEquals(_resourceFileSystem, _fileSystem))
        {
            _fileSystem.SetAlias(VirtualFileSystem.MissionAlias, chosen.MissionAliasTarget);
        }

        LoadedMission loaded;
        try
        {
            loaded = MissionPreparation.Load(
                _missions, _loop, levelRoot, _resources, _titleRuntime.Formats, id, _logger, _audioOut.Bank);
        }
        catch
        {
            ReleasePlayedMission();
            throw;
        }

        BringMissionUp(loaded, levelRoot, id);
    }

    /// <summary>Applies what a title reads off a level once and the renderer keeps for the whole of it.</summary>
    /// <param name="levelRoot">The level's task tree.</param>
    /// <remarks>
    /// <para>
    /// Two title seams, both constants of the level rather than of the frame. The AIR: I.G.I. 2 reads
    /// a fog colour, a fog density and a flat ambient off its <c>GlobalLight</c> and fogs every surface
    /// against them; Project I.G.I. authors none of this and answers nothing, which leaves its picture
    /// exactly as it was (<see cref="IGraphicsDevice.SetFog"/>). The OBJECT SHADING: the sequel's
    /// bakes are <c>MODULATE2X</c> and its unlightmapped objects are lit by a fixed-function sun read off
    /// the level; the other title keeps <see cref="ObjectShading.Default"/>, the compositing it always
    /// had. The gain and the sun's direction are the world renderer's, per draw; the sun's colours are
    /// the device's, baked in beside the fog.
    /// </para>
    /// <para>
    /// Called from BOTH ways a level comes up: <see cref="AdoptPreview"/>, where the menu builds it as a
    /// backdrop, and the cold path of <see cref="BringMissionUp"/>. It used to live in the latter's
    /// not-promoted block alone, so a mission entered through the menu -- the way the game is played --
    /// had no haze, white tanks and unlit objects, while one launched straight to had all three.
    /// </para>
    /// </remarks>
    private void ApplyLevelConstants(GameTask levelRoot)
    {
        // The level's own fog and flat model light, which every frame sets on the device. Read for every level, however it
        // came up: a mission loaded cold used to keep whatever the last backdrop had left here -- another level's fog and
        // light, or none at all.
        _globalLight = GlobalLightSettings.Read(levelRoot);

        SceneAtmosphere? air = _presentation.ReadAtmosphere(levelRoot);
        _atmosphere = air;
        // Through the SAME SceneFog every world draw already wears, rather than a mechanism of its own.
        // Two were built independently -- this game's air as pipeline specialization constants, and
        // Project I.G.I.'s retail fog as device state with a per-vertex factor. The second is strictly
        // the more capable: it changes per draw without a pipeline variant, and SceneFog.ColourFor
        // already knows an additive pass fogs to black.
        _device.SetFog(air is { } authored
            ? new SceneFog(authored.FogColour, authored.FogDensity)
            : SceneFog.None);
        if (air is { } reported)
        {
            _logger.Information(
                "Mission",
                $"The level's air: fog {reported.FogColour} at {reported.FogDensity:G4} per metre, "
                    + $"ambient {reported.Ambient}.");
        }

        // How the level drives the dynamic renderer, for a title whose sun is a lighting direction
        // rather than a position in the sky, or for a level whose night only its sky dome says. Project
        // I.G.I. answers nothing for its daylit levels, which keep the sweep as it was.
        _deferredLighting = _presentation.ReadDeferredLighting(levelRoot);
        if (_deferredLighting is { } lit)
        {
            _logger.Information(
                "Mission",
                $"The level's own light: ambient {lit.Ambient}, nightfall {lit.Nightfall:F2} "
                    + "(its sun is authored, so the day/night sweep is off).");
        }

        ObjectShading shading = _presentation.ReadObjectShading(levelRoot) ?? ObjectShading.Default;
        if (_world is { } shadedWorld)
        {
            shadedWorld.Shading = shading;
        }

        LightLooseModels(shading.Sun);

        // How the level's models give up detail, which only the original's look draws by.
        _modelLod = _presentation.ReadModelLod(levelRoot, _resources, _title?.Services);

        _device.SetSceneSun(shading.Sun?.Ambient ?? Vector3f.Zero, shading.Sun?.Colour ?? Vector3f.Zero);
        if (shading.Sun is { } fixedFunctionSun)
        {
            _logger.Information(
                "Light",
                $"Objects without a bake are lit by the level's sun: ambient {fixedFunctionSun.Ambient}, "
                    + $"colour {fixedFunctionSun.Colour}, towards {fixedFunctionSun.Direction}; "
                    + string.Create(System.Globalization.CultureInfo.InvariantCulture, $"bakes are multiplied by {shading.LightmapGain:G2}."));
        }
    }

    /// <summary>Builds everything a loaded level needs in order to be played, and stands the player in it.</summary>
    /// <param name="loaded">The mission's descriptor, packs and terrain.</param>
    /// <param name="levelRoot">The level's task tree, already loaded and gated.</param>
    /// <param name="id">The mission id, for the colour grade and the log.</param>
    /// <param name="prepared">The menu's existing world when promoting a compatible preview.</param>
    private void BringMissionUp(LoadedMission loaded, LevelTask levelRoot, int id, PreparedWorld? prepared = null)
    {
        bool promoted = prepared is not null;
        BeginStage();

        MissionLevelBuild build = new(new LevelUpdateWalker(levelRoot), _title.Services, loaded, levelRoot, id, promoted, _mission)
        {
            Logger = _logger,
            PreparedWorld = prepared,
        };
        if (TickObserver is Multiplayer.HostedSession hosted)
        {
            hosted.PrepareMap(_simulation.Multiplayer, _missions, loaded.Descriptor);
        }
        string? mode = (TickObserver as Multiplayer.ISessionMode)?.Mode;
        _soldiers?.Dispose();
        ISoldierRoster? promotedRoster;
        (promotedRoster, _soldiers) = promoted && !Game.Multiplayer.Modes.ArenaLevel.IsVersus(mode)
            ? _menuBackdrop.TakeSoldiers()
            : default;
        MissionLaunch launch = new(_simulation, _loop, _resources)
        {
            Difficulty = EffectiveDifficulty(),
            Audio = _audioOut.Sounds is { } sounds && _audioOut.Bank is { } bank ? new Audio.TitleAudio(sounds, bank) : null,
            Opening = _options.CameraPosition is { } at ? new Vector3d(at.X, at.Y, at.Z) : null,
            OpeningYaw = _options.CameraYaw,
            OpeningHeight = _options.CameraHeight,
            PlayerLook = TickObserver is Multiplayer.ISessionLook { OwnSkin.Length: > 0 } session
                ? _simulation.Multiplayer.Looks.Of(session.OwnSkin).Model
                : null,
            BorrowLevel = ModelSource(loaded, _resources),
            Mode = mode,
            PreparedSoldiers = promotedRoster,
            ArenaPrepared = posts =>
            {
                if (TickObserver is Multiplayer.ISessionMode arena)
                {
                    string map = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    arena.Layout = ArenaLayout(ActiveTitle.Id, map)
                        ?? Game.Multiplayer.Modes.ArenaLevel.Generated(ActiveTitle.Id, map, posts);
                }
            },
        };

        try
        {
            _lifecycle.Activate(_hosted, build, launch, PresentMissionStage, () =>
            {
                _outcome.MissionBegun();
                ArmMissionReplay(id);
            });
        }
        catch
        {
            ReleasePlayedMission();
            throw;
        }
        finally
        {
            if (promotedRoster is not null && !ReferenceEquals(promotedRoster, ActorRoster))
            {
                promotedRoster.Dispose();
            }
        }
    }

    private void PresentMissionStage(string name, MissionLevelBuild build)
    {
        switch (name)
        {
            case MissionSystemNames.Sounds:
                MissionSounds(build);
                break;
            case MissionSystemNames.TestCaptures:
                MissionTestCaptures(build);
                break;
            case MissionSystemNames.Computer:
                MissionComputer(build);
                break;
            case MissionSystemNames.Scene:
                MissionScene(build);
                break;
            case MissionSystemNames.SceneView:
                MissionSceneView(build);
                break;
            case MissionSystemNames.Soldiers:
                MissionSoldiers(build);
                break;
            case MissionSystemNames.InteractionsView:
                MissionInteractionsView(build);
                break;
            case MissionSystemNames.CamerasView:
                MissionCamerasView(build);
                break;
            case MissionSystemNames.LightBakes:
                MissionLightBakes(build);
                break;
            case MissionSystemNames.AlarmsView:
                MissionAlarmsView(build);
                break;
            case MissionSystemNames.Picture:
                MissionPicture(build);
                break;
            case MissionSystemNames.Player:
                MissionPlayer(build);
                break;
            case MissionSystemNames.Adornments:
                MissionAdornments(build);
                break;
        }
    }

    // A system ran before the one it depends on.
    private static InvalidOperationException MissingSystem(string name) =>
        new($"The mission system '{name}' has not run.");

    /// <summary>The difficulty every guard reads its combat row at.</summary>
    /// <returns>The <c>-difficulty</c> override, or else the active profile's.</returns>
    /// <remarks>
    /// Faithfully the ACTIVE PLAYER PROFILE's (sub_406F70 takes it from sub_406220()'s first field), so the difficulty the
    /// player picked in the menu reaches the AI; -difficulty still overrides, for testing one without editing a profile.
    /// </remarks>
    private AiDifficulty EffectiveDifficulty() => PlaybackDifficulty
        ?? RaceDifficulty
        ?? _options.Difficulty
        ?? (AiDifficulty)Math.Clamp(
            _configuration.Active?.Difficulty ?? (int)AiDifficulty.Normal,
            (int)AiDifficulty.Easy,
            (int)AiDifficulty.Hard);

    /// <summary>Where <see cref="EffectiveDifficulty"/> came from, for the log.</summary>
    private string DifficultySource => _options.Difficulty is null
        ? $"from profile '{_configuration.Active?.Name ?? "(none)"}'."
        : "from -difficulty override.";

    private void MissionPlayer(MissionLevelBuild b)
    {
        LoadedMission loaded = b.Loaded;
        if (b.Rig is { } rig)
        {
            _soldiers?.PresentWeapons(loaded);
            EndStage("the guards' weapon models");

            if (rig.UsesViewRig)
            {
                _arms?.Dispose();
                _arms = _presentation.Presenters.Create<ViewModelPresentationRequest, IViewModelPresenter>(ViewModelRequest());
                if (_arms is not null && !_arms.Load(loaded))
                {
                    _arms.Dispose();
                    _arms = null;
                }
            }

            EndStage("the first-person rig and the arms");

            // The activated rig supplies the weapon models for this level.
            WorldView?.ReleaseLyingWeaponsAndMarks();
            _heldWeapon?.Dispose();
            _hud?.Dispose();
            _effects.Release();
            _heldWeapon = null;

            // Set whether or not the level declares a loadout: a weapon the all-weapons cheat grants
            // later is loaded from this mission's packs like any other.
            _loadedMissionForWeapon = loaded;

            if (rig.HasLoadout)
            {
                _heldWeapon = rig.Carried ? CreateHeldWeapon() : null;
                WorldView?.LoadMarks(WorldObjects(loaded));

                // The world's effects: the bursts where rounds land, the original's own dust, chips and blood,
                // the fireball every blast shares, and the smoke rockets and blasts leave.
                _effects.Load(loaded, _hosted, _presentation.Presenters, _resources, _fileSystem);

                _hud?.Dispose();
                _hud = _presentation.Presenters.Create<HudPresentationRequest, IHudPresenter>(new HudPresentationRequest(_device, _logger));
                if (_hud is not null && !_hud.Load(_fileSystem))
                {
                    _hud.Dispose();
                    _hud = null;
                }
            }
        }

        _remasteredHud?.Dispose();
        _remasteredHud = _presentation.Presenters.Create<HudPresentationRequest, IRemasteredHudPresenter>(new HudPresentationRequest(_device, _logger));
        if (_remasteredHud is not null && !_remasteredHud.Load())
        {
            _remasteredHud.Dispose();
            _remasteredHud = null;
        }

        _debugOverlay?.Dispose();
        _debugOverlay = new DebugOverlayRenderer(_device, _logger);
        if (!_debugOverlay.Load())
        {
            _debugOverlay.Dispose();
            _debugOverlay = null;
        }

        // The weapons lying in the level and what flies in it are the title's to draw, with its own models.
        WorldView?.LoadLooseObjects(WorldObjects(loaded), _mission.LyingGuns);
        LightLooseModels(_world?.Shading.Sun);

        EndStage("the loadout, the bullet marks and the HUD");

        // A level with neither a declared spawn nor an opening camera is simply not placed, which the
        // warning below already covers.
        if (b.Rig is { Stood: true } standing)
        {
            if (standing.HasBody)
            {
                _soldiers?.PresentPlayerBody();
            }
            EndStage("standing the player up and building its third-person body");
            _playerMode = !_options.StartFlying;
        }

        AttachPlayerView(b.PreparedWorld ?? throw MissingSystem(MissionSystemNames.Scene), b.Player);
        ResumePose();
    }

    /// <summary>Turns the menu's backdrop into the mission being played, without loading anything.</summary>
    /// <param name="preview">The backdrop, which must be the mission the player asked for.</param>
    /// <returns><see langword="true"/> when the mission is up and the player is standing in it.</returns>
    /// <remarks>
    /// <para>
    /// The level under the menu is not a picture of the mission — it <em>is</em> the mission, built by
    /// <see cref="MissionPreviewLoader"/> on a worker thread while the player was reading the briefing.
    /// The only reason it was not playable is that it was built into its own private
    /// <see cref="GameLoop"/>, which is exactly what made building it off the render thread safe: its
    /// task tree, its script namespace and its variables are unreachable from the running game, so
    /// nothing in it could ever be ticked. Promotion is the game changing which loop it advances.
    /// </para>
    /// <para>
    /// What that buys is the whole of the load: the packs are parsed, the scene walked, the collision
    /// index built, the terrain surface built and — the single largest cost — every ground tile's detail
    /// map derived, all of it already done and none of it on this thread. What is left is the part that
    /// genuinely cannot leave the render thread, which is the GL uploads, and those are the subject of
    /// the arming that runs while the menu is idle.
    /// </para>
    /// <para>
    /// The outgoing loop and its resource registry are dropped here. That is not housekeeping: a
    /// resource registry holds a level's worth of packs, and <see cref="AdoptPreview"/>
    /// already carries the scar of a leak in the same shape — a world renderer dropped without being
    /// disposed leaked a level's textures per row of the mission list.
    /// </para>
    /// </remarks>
    private bool PromoteBackdrop(MissionPreview preview)
    {
        ArgumentNullException.ThrowIfNull(preview);

        // A map, mod or mode can change under the entry shot. Never adopt an older world into the new session.
        if (!ReferenceEquals(_menuBackdrop.Preview, preview)
            || !preview.IsCurrent(_previewContext)
            || !ReferenceEquals(preview.FileSystem.Pins, _fileSystem.Pins)
            || Game.Modifiers.MissionModifiers.Current.RewritesLevel
            || Game.Hardcore.HardcoreCVars.IsOn
            || (TickObserver is Multiplayer.ISessionMode session && Game.Multiplayer.Modes.ArenaLevel.IsVersus(session.Mode)))
        {
            return false;
        }

        if (!_missions.TryGet(preview.MissionId, out MissionDescriptor? chosen))
        {
            _logger.Warning("Mission", $"Asked to promote mission {preview.MissionId}, which is not registered.");
            return false;
        }

        if (!ReferenceEquals(chosen, preview.Mission.Descriptor))
        {
            return false;
        }

        var clock = System.Diagnostics.Stopwatch.StartNew();

        // The level is about to be built; it is not yet worth looking at. Everything temporal -- the
        // probe gather, the radiance cache, the resolve's history, the eye -- needs frames rather than
        // load time, so those frames are drawn with the picture withheld, under the entry shot's hold.
        // See GameHost.MissionWarmUp.cs.
        BeginMissionWarmUp(chosen);

        // A mission with an authored intro is promoted straight from the menu with no shot to cover it,
        // so it goes in behind the sequence's card, over the picture the menu held.
        if (!_entry.IsRunning)
        {
            PresentLoadingFrame();
        }

        // The schedule moves across before the incoming loop runs a single frame. A fresh GameLoop builds
        // its own GameClock starting at tick zero, and -lockstep derives its synthetic milliseconds FROM
        // the frame count, so letting the counters restart would make wall-clock time jump backwards.
        GameLoop outgoing = _loop;
        preview.Loop.Clock.AdoptScheduleFrom(outgoing.Clock);

        _loop = preview.Loop;
        _title.AdoptLoopServices(preview.Session);
        _resourceFileSystem = preview.FileSystem;
        _resources = preview.Resources;
        // A preview's discovery scripts, mission choice and audio commands were isolated from this session.
        SimulationTitle.RegisterNatives(_loop, _missions, _missionState, _audioOut.Music);
        MountLanguage(_resources);
        // The backdrop showed every section the level streams in by area; the mission starts as a cold load does.
        preview.BeforePlay();

        // A level loaded, as a cold load counts one: its ticks are counted from nought, not on from the menu's that ran over the
        // backdrop, so a run recorded from the menu begins on its first tick, and a replay or race begun from it on its own.
        _levelLoads++;
        _session.Begin(chosen, preview.LevelRoot);

        // The backdrop stops being drawn lite before BringMissionUp reads the lighting variables: the
        // real-time structures it skipped are built from here, under the warm-up's hold.
        UpdateBackdropProfile();
        _computerOpen = false;
        _computerFlight.Reset();

        // The outgoing loop's level tasks, if it had any. Coming from the front end it has none — the
        // shell is drawn over a backdrop, not over a played mission — but a promotion reached from
        // anywhere else must not leave the previous level's tree alive in a loop nobody advances.
        if (outgoing.Tasks.Root is { } outgoingRoot)
        {
            foreach (GameTask child in outgoingRoot.Children.ToArray())
            {
                if (child is LevelTask level && !level.IsDeleted)
                {
                    MissionLifecycle.ReleaseLevel(outgoing, level);
                }
            }
        }

        BringMissionUp(preview.Mission, preview.LevelRoot, preview.MissionId, preview.PreparedWorld);

        _logger.Information(
            "Mission",
            $"Promoted the backdrop for mission {preview.MissionId} in {clock.Elapsed.TotalMilliseconds:F1} ms "
                + "on the render thread.");
        return true;
    }

    /// <param name="keepMap">Whether a community map being played stays laid over the game: a mission starting, not the game left.</param>
    private void ReleasePlayedMission(bool keepMap = false)
    {
        // StartMission also calls this before the first load. Wait until a
        // mission actually leaves, before the next menu backdrop is lit.
        // Keep a later change made through the console or the settings page.
        if (_launchHour is float hour && _session.Mission is not null)
        {
            if (ExposureCVars.TimeOfDay.Value == hour)
            {
                ExposureCVars.TimeOfDay.Value = _conditions.StartHour;
            }

            _launchHour = null;
        }

        _lifecycle.Deactivate();
        PlaybackLevelReleased();
        RaceLevelReleased();
        ReleaseTaskPresenters();
        if (!keepMap)
        {
            LeaveMap(rescan: true);
        }

        // First, because both are worker threads tracing the level that is going and they hold the whole
        // of what they trace: the lightmap bake's texel maps, triangles and BVH run to a few hundred
        // megabytes, and nothing here released them. A bake was only ever cancelled by the NEXT one
        // starting, so leaving a level left every core path-tracing a level nobody was in -- which is
        // what the new level then had to load against -- and a session that entered a handful of missions
        // carried a handful of those at once. The heap stood at one and a half gigabytes of lightmap
        // texels alone by the sixth.
        _baked.Abandon();

        _computerOpen = false;
        _computerFlight.Reset();
        _session.ResetOutcome();
        _mapComputer?.Dispose();
        _mapComputer = null;
        _mapComputerDevice?.Dispose();
        _mapComputerDevice = null;
        _tacticalComputer?.Dispose();
        _tacticalComputer = null;
        _messages?.Dispose();
        _messages = null;
        _computerHighlights = null;
        _cutsceneSounds.StopAll();
        _session.Mission = null;

        // The level's own sun goes with the level. It is read on load only when it is not already set --
        // which is how a promoted backdrop hands its own in -- so a sun left standing here was taken for
        // one that had been handed in, and the next mission was lit and BAKED by the one before it. The
        // backdrop the menu puts up next sets its own in AdoptPreview, so nothing that needs one is left
        // without.
        _timeOfDay.Sun = null;
        _timeOfDay.EffectiveSun = null;
        _timeOfDay.Sunless = false;
        _earCamera = null;

        // And so does what the level said about its own light. Left standing, the next title's mission
        // would be lit by the last one's answer -- and for Project I.G.I. that means its sky model would
        // stay switched off after a visit to the sequel.
        _deferredLighting = null;
        _timeOfDay.BoundSun = null;

        // Before a single mesh is destroyed. The backend has assembled its own copy of the level from
        // the frames it drew -- the traceable world, and the material records a hit is looked up in --
        // and destroying the meshes one by one tells it each has gone without telling it the level has.
        // Left to accumulate, the records ran up to their ceiling over half a dozen mission entries and
        // the traced world went on holding structures nothing would place again.
        _device.ReleaseWorld();

        // And the residency walk, which holds the world renderer being disposed below and is stepped by
        // the idle loop for as long as a backdrop is up. Left standing it keeps calling MakeResident on
        // a disposed renderer -- reliably, on the first frame after a title switch, because that path
        // releases the level while the menu is still arming the next backdrop.
        _arming = null;

        _sky?.Dispose();
        _terrain?.Dispose();
        _world?.Dispose();
        _soldiers?.Dispose();
        DisposeModePoints();
        _menuBackdrop.ReleaseSoldiers();

        // The backdrop's renderer, scene and collision index were just released with the level, so the preview they came
        // from can no longer be promoted. Left standing, a mission started for the same id took it for a level still up:
        // a co-op joiner whose tables were read again for the host's files promoted a gutted backdrop and stopped the game.
        _menuBackdrop.Clear();
        _heldWeapon?.Dispose();
        WorldView?.ReleaseLevel();
        _hud?.Dispose();
        _remasteredHud?.Dispose();
        _debugOverlay?.Dispose();
        _effects.Release();
        _modelGlows?.Dispose();
        _arms?.Dispose();
        _titleArms?.Dispose();
        _titleWorldModels?.Dispose();
        _sky = null;
        _rainFalls = false;
        _storm?.Dispose();
        _storm = null;
        _levelWeather = default;
        _snowFalls = false;
        _blizzard?.Dispose();
        _blizzard = null;
        _snowPrints?.Clear();
        _device.SetSnowPrints(null);
        _snowCover.Clear();
        ReleaseShelterField();
        _terrain = null;
        _world = null;
        _soldiers = null;
        _heldWeapon = null;
        _hud = null;
        _remasteredHud = null;
        _debugOverlay = null;
        _modelGlows = null;
        _arms = null;
        _standingGameplay = null;
        _titleFeatures = null;
        _titleHud?.Dispose();
        _titleHud = null;
        _titleArms = null;
        _titleWorldModels = null;
        _playerMode = false;
        _scene = null;
        _loadedMissionForWeapon = null;

        // A vehicle's engines and guns must not keep sounding into the next run.
        _vehicleSounds?.StopAll();
        _vehicleSounds = null;

        _lifecycle.Release(_hosted, _loop, _session.LevelRoot);
        _session.LevelRoot = null;

        // Back to the front end, so back to the menu theme. Every voice the level started goes with it:
        // an ambience bed outliving its level would follow the player into the menus.
        _audioOut.Sounds?.StopAll();
        _audioOut.Music?.Play(MusicPlayer.MenuMusic);
    }

    // The presenter for the player's hand, which follows whatever weapon ends up in it (Igi1PlayerSetup.Carry hands
    // the player everything the mission declares).
    private IHeldWeaponPresenter? CreateHeldWeapon()
    {
        IHeldWeaponPresenter? presenter = _presentation.Presenters.Create<ViewModelPresentationRequest, IHeldWeaponPresenter>(ViewModelRequest());
        if (presenter is not null)
        {
            presenter.Materials = _materials;
        }

        return presenter;
    }

    // The all-weapons cheat put weapons in the player's hands (Igi1MissionTick tops the inventory up).
    private void ShowCheatWeapons()
    {
        // A level that declared no loadout never built a presenter for the hand, so the first granted
        // weapon would be carried but never drawn.
        if (_heldWeapon is null && _mission.HasOwnPlayer
            && _presentation.Presenters.Create<ViewModelPresentationRequest, IHeldWeaponPresenter>(ViewModelRequest()) is { } presenter)
        {
            presenter.Materials = _materials;
            _heldWeapon = presenter;
        }
    }

    /// <summary>The three things the small world-effect presenters are built from.</summary>
    private EffectsPresentationRequest EffectsRequest() => new(_device, _resources, _logger);

    /// <summary>What the title's world view makes its loose objects' presenters from, for a loaded level.</summary>
    private WorldObjectsRequest WorldObjects(LoadedMission loaded) =>
        new(_presentation.Presenters, ViewModelRequest(), EffectsRequest(), loaded, _materials);

    /// <summary>The four things every first-person and projectile presenter is built from.</summary>
    /// <remarks>
    /// A helper because five call sites want the same value and the magic-object table is not readable
    /// until a mission has loaded, so it cannot be cached beside the provider.
    /// </remarks>
    private ViewModelPresentationRequest ViewModelRequest() =>
        new(_device, _resources, _mission.MagicObjects, _logger, _work, _detailMaps);

    private void TickMission(FrameLoopState state)
    {
        _missionHost.State = state;
        _lifecycle.Advance(TickObserver, _prepareCommand ??= PrepareCommand);
        ObserveMissionDaylight();
        FollowInDemo();
    }

    private Action? _prepareCommand;

    private void PrepareCommand()
    {
        AdvanceSolve();
        BeginTickInput();
    }

    private void ObserveMissionDaylight()
    {
        if (_lifecycle.Daylight is { } daylight)
        {
            _timeOfDay.DayNight.Observe(daylight);
        }
    }

    /// <summary>Leaves a smoke trail along each missile's most recent path.</summary>
    private void PresentMissileTrails()
    {
        // The launcher rockets in the air lay their smoke trail, one column of puffs per
        // segment they crossed this tick.
        if (_mission.PlayerMissiles is { } missiles)
        {
            _effects.SpawnMissileTrails(missiles, _mission.VehicleMissiles);
        }
        else
        {
            _effects.SpawnMissileTrails(_mission.VehicleMissiles);
        }
    }

    /// <summary>Lights the pickups, grenades and missiles by the level's light, as the original lights any unbaked model.</summary>
    private void LightLooseModels(FixedFunctionSun? sun)
    {
        _bombSun = sun;
        WorldView?.Light(sun);
    }
}
