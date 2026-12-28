using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Configuration;
using OpenIGI.Engine.Events;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Config;
using OpenIGI.Game.Events;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Multiplayer.Modes;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Hosting;

/// <summary>Session options that can affect gameplay or the resources scripts see.</summary>
public sealed record SimulationSettings
{
    /// <summary>Gets the combat and script difficulty.</summary>
    public AiDifficulty Difficulty { get; init; } = AiDifficulty.Normal;

    /// <summary>Gets whether scripted cinematics run.</summary>
    public bool PlayCutscenes { get; init; }

    /// <summary>Gets the profile used for input and saves, when one is present.</summary>
    public PlayerProfile? Profile { get; init; }

    /// <summary>Gets the selected profile slot.</summary>
    public int ProfileIndex { get; init; }

    /// <summary>Gets the complete layers resolved by the application. By default only the title's mod data is mounted.</summary>
    public ResourceOverrides? Overrides { get; init; }

    /// <summary>Gets inherited services such as the installed titles available for guest play.</summary>
    public ServiceCatalog? Services { get; init; }

    /// <summary>Gets the maximum number of campaign missions, when limited by the application.</summary>
    public int? CampaignLimit { get; init; }
}

/// <summary>Receives the authority callbacks at the point where a title or its player advances.</summary>
public interface ISimulationObserver
{
    /// <summary>Applies pending commands before the title advances.</summary>
    void BeforeTitleTick(object title);

    /// <summary>Reads the resulting authoritative state.</summary>
    void AfterTitleTick(object title);
}

/// <summary>One loaded installation and its successive playthroughs. The caller supplies one input per fixed step.</summary>
public sealed partial class SimulationSession : IDisposable
{
    private readonly ManualTimeSource _time = new();
    private readonly Services _host;
    private readonly MissionLifecycle _lifecycle = new();
    private readonly SimulationSettings _settings;
    private readonly IOpenIgiLogger _logger;
    private bool _disposed;
    private bool _advancing;
    private bool _restart;
    private bool _transitioning;
    private MissionLaunch? _launch;
    private bool _arena;
    private LevelTask? _level;
    private MissionLevelBuild? _build;

    /// <summary>Opens a local installation. No window, renderer, mixer or device is needed.</summary>
    public SimulationSession(
        SimulationPackage package,
        string gamePath,
        SimulationSettings? settings = null,
        IOpenIgiLogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentException.ThrowIfNullOrWhiteSpace(gamePath);
        _settings = settings ?? new SimulationSettings();
        _logger = logger ?? NullLogger.Instance;
        Package = package;
        GamePath = gamePath;
        VirtualFileSystem files = new(_logger);
        files.RegisterDevice(new LocalFileDevice(gamePath));
        FileSystemConfig.LoadOrDefault(Path.Combine(gamePath, FileSystemConfig.DefaultFileName), package.Runtime.Layout)
            .ApplyTo(files);
        Resources = new ResourceRegistry(files, _logger)
        {
            Overrides = _settings.Overrides ?? MountTitleFolders(package.Runtime.ContentFolders, _logger),
        };
        Strings = new MenuStringTable(Resources)
        {
            LanguageDirectory = TitleLanguage.Load(Resources, package.Runtime.Layout, [], _logger),
        };
        Loop = package.CreateLoop(_time, _logger);
        _host = new Services(this);
        Gameplay = package.CreateMission(_host);
        SimulationTitle simulation = new(package, _logger, _settings.CampaignLimit);
        Missions = simulation.Missions;
        ServiceCatalog seed = _settings.Services is { } inherited ? new ServiceCatalog(inherited) : new ServiceCatalog();
        Title = simulation.Register(Loop, Resources, new GameMissionState(), seed, _logger);
        World.AdoptTitleServices(Title.Services);
        simulation.Load(Title, Loop, Resources, _logger);
        (Gameplay as IRiggedMission)?.Prefetch();
    }

    // Direct callers such as the mod SDK have no launch profile. Application sessions supply their own
    // resolved stack, which already includes these folders and may withhold files during multiplayer.
    private static ResourceOverrides? MountTitleFolders(IReadOnlyList<TitleContentFolder> folders, IOpenIgiLogger logger)
    {
        if (folders.Count == 0)
        {
            return null;
        }

        ResourceOverrides layers = new([.. folders.Select(static folder => folder.ToOverrideLayer())], logger);
        layers.Rescan();
        return layers;
    }

    /// <summary>Gets the selected game registration.</summary>
    public SimulationPackage Package { get; }

    /// <summary>Gets the local installation root.</summary>
    public string GamePath { get; }

    /// <summary>Gets the live registry, including the selected language and game data.</summary>
    public ResourceRegistry Resources { get; }

    /// <summary>Gets the localized mission names.</summary>
    public MenuStringTable Strings { get; }

    /// <summary>Gets the task tree and script context shared by the game's systems.</summary>
    public GameLoop Loop { get; }

    /// <summary>Gets the selected game's mission catalogue.</summary>
    public IMissionCatalogue<MissionDescriptor> Missions { get; }

    /// <summary>Gets the registered content and title services.</summary>
    public TitleSession Title { get; }

    /// <summary>Gets the actual title instance used for every playthrough in this session.</summary>
    public IHostedMission Gameplay { get; }

    /// <summary>Gets the world owned by the active game.</summary>
    public MissionState World => Gameplay.World;

    /// <summary>Gets the mission clock sample used by the active simulation.</summary>
    public MissionDaylight? Daylight => _lifecycle.Daylight;

    /// <summary>Gets the loaded mission while one is active.</summary>
    public LoadedMission? Mission => _build?.Loaded;

    /// <summary>Gets the prepared collision and world data.</summary>
    public PreparedWorld? Prepared => _build?.PreparedWorld;

    /// <summary>Gets navigation graphs loaded by titles that use the shared graph format.</summary>
    public IReadOnlyDictionary<int, Formats.Ai.GraphFile>? NavigationGraphs => _build?.Graphs;

    /// <summary>Gets the selected game or mod player.</summary>
    public ITitlePlayer? Player => _lifecycle.Player?.Player;

    /// <summary>Gets the replication source for both mission-backed and player-backed games.</summary>
    public IReplicatedTitle? ReplicatedTitle => _lifecycle.ReplicatedTitle;

    /// <summary>Gets the active playthrough's identity or zero between missions.</summary>
    public long PlaythroughId => _lifecycle.PlaythroughId;

    /// <summary>Gets the number of completed simulation ticks in this playthrough.</summary>
    public int Ticks { get; private set; }

    /// <summary>Gets the most recent mission decision, before the application chooses what to do next.</summary>
    public TitleMissionOutcome Outcome { get; private set; }

    /// <summary>Gets or sets the optional network observer.</summary>
    public ISimulationObserver? Observer { get; set; }

    /// <summary>Starts a mission with optional multiplayer policy. An invalid id leaves an active mission intact.</summary>
    public void StartMission(int id, string? mode = null, string? playerLook = null, Action<IReadOnlyList<ArenaLevel.Post>>? arenaPrepared = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!Missions.TryGet(id, out MissionDescriptor? descriptor) || descriptor is null)
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, "The installation has no such mission.");
        }

        if (!string.IsNullOrEmpty(mode))
        {
            mode = Package.Multiplayer.ResolveMode(descriptor, mode)
                ?? throw new ArgumentException($"Mission {id} cannot play mode '{mode}'.", nameof(mode));
        }

        EnsureIdle();
        _transitioning = true;
        try
        {
            ReleaseCurrent();
            _arena = ArenaLevel.IsVersus(mode);
            _level = (LevelTask)Loop.Tasks.New(Loop.Tasks.Root, Loop.Types.Get(EngineTaskTypes.Level));
            LoadedMission loaded = MissionPreparation.Load(Missions, Loop, _level, Resources, Package.Runtime.Formats, id, _logger);
            _build = new MissionLevelBuild(new LevelUpdateWalker(_level), Title.Services, loaded, _level, id, false, World)
            {
                Logger = _logger,
            };
            _host.SoundCatalog = MissionSoundCatalog.Load(
                SoundBank.ForSimulation(Resources.FileSystem, _logger), Resources, Loop.Natives, _logger);
            MissionLaunch launch = new(Package, Loop, Resources)
            {
                Difficulty = _settings.Difficulty,
                Mode = mode,
                PlayerLook = playerLook,
                BorrowLevel = MissionPreparation.CreateModelSource(loaded, Missions, Resources, _logger),
                ArenaPrepared = arenaPrepared,
            };
            _launch = launch;
            _lifecycle.Activate(Gameplay, _build, launch);
        }
        catch
        {
            ReleaseCurrent();
            throw;
        }
        finally
        {
            _transitioning = false;
        }
    }

    /// <summary>Advances with no local actions, honoring this session's cutscene policy.</summary>
    public void Step() => Step(new TitlePlayerInput(
        0, 0, default, default,
        _settings.Profile?.MouseSensitivity ?? MouseLookSettings.DefaultSensitivity,
        _settings.Profile?.InvertMouse ?? false,
        BreakCutscene: !_settings.PlayCutscenes));

    /// <summary>Steps the engine task tree first, then the game's ordered systems. Does not advance a paused mission.</summary>
    /// <param name="input">The complete command, including any recorded cutscene decision.</param>
    public void Step(in TitlePlayerInput input)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_advancing || _transitioning || PlaythroughId == 0 || _level is null)
        {
            throw new InvalidOperationException("A simulation step needs a fully loaded, idle playthrough.");
        }
        if (_level.IsPaused)
        {
            return;
        }

        _advancing = true;
        try
        {
            _host.TickInput = input;
            _time.Milliseconds = unchecked((int)Loop.Clock.DueMilliseconds + 1);
            if (Loop.RunSimulationTick() != FrameOutcome.Tick)
            {
                return;
            }

            _lifecycle.Advance(Observer);
            Ticks++;
        }
        finally
        {
            _advancing = false;
        }
        if (_restart)
        {
            MissionLaunch launch = _launch!;
            StartMission(_build!.Id, launch.Mode, launch.PlayerLook, launch.ArenaPrepared);
        }
    }

    /// <summary>Releases the playthrough while preserving the installation, registered settings and title services.</summary>
    public void ReleaseMission()
    {
        EnsureIdle();
        _transitioning = true;
        try
        {
            ReleaseCurrent();
        }
        finally
        {
            _transitioning = false;
        }
    }

    private void EnsureIdle()
    {
        if (_advancing || _transitioning)
        {
            throw new InvalidOperationException("Change missions between simulation steps and outside lifecycle callbacks.");
        }
    }

    private void ReleaseCurrent()
    {
        if (_level is null)
        {
            return;
        }

        try
        {
            _lifecycle.Release(Gameplay, Loop, _level);
        }
        finally
        {
            _host.SoundCatalog = null;
            _host.TickInput = default;
            _level = null;
            _build = null;
            _launch = null;
            _restart = false;
            Ticks = 0;
            Outcome = TitleMissionOutcome.Running;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (!_disposed)
        {
            ReleaseMission();
            Resources.Clear();
            _disposed = true;
        }
    }

    private void CloseTick()
    {
        TitleMissionOutcome result = MissionDecision.Settle(World.Progress, Player, _arena);

        if (Outcome == TitleMissionOutcome.Running)
        {
            Outcome = result;
            if (Outcome != TitleMissionOutcome.Running && Title.Services.TryGet(out GameEvents? events))
            {
                events.Raise(new MissionEnded(_build!.Id, Outcome == TitleMissionOutcome.Completed));
            }
        }
    }
}
