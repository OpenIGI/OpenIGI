using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Events;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Events;
using OpenIGI.Game.Level;
using OpenIGI.Game.Multiplayer.Modes;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Hosting;

/// <summary>One sequence for activating, stepping and leaving the missions of a running application.</summary>
public sealed class MissionLifecycle
{
    private long _sequence;
    private bool _starting;
    private bool _advancing;
    private ISimulationObserver? _playerObserver;
    private IHostedMission? _gameplay;
    private GameEvents? _events;
    private MissionUnloading _unloading;

    /// <summary>Gets the light at the last simulation tick, or null between missions.</summary>
    public MissionDaylight? Daylight => _gameplay?.World.DayClock?.Current;
    private MapComputerGate? _mapGate;

    /// <summary>Gets whether the active level currently permits the player to use the computer's map.</summary>
    public bool MapComputerAvailable => _mapGate?.MapAvailable ?? true;

    /// <summary>Gets the current successful activation, or zero between missions.</summary>
    public long PlaythroughId => _gameplay is null ? 0 : _sequence;

    /// <summary>Gets the active player and its provider. Spectator levels may have no player.</summary>
    public MissionPlayer? Player { get; private set; }

    /// <summary>Gets the mission or player which owns the network state for the current game.</summary>
    public Multiplayer.IReplicatedTitle? ReplicatedTitle =>
        _gameplay as Multiplayer.IReplicatedTitle ?? Player?.Player as Multiplayer.IReplicatedTitle;

    /// <summary>Applies exactly one command at the player's position in the title's level walk.</summary>
    /// <param name="source">Supplies a live, scripted or recorded input packet.</param>
    /// <returns>Whether a player is present. A suspended or previously visited player consumes no command.</returns>
    public bool TickPlayer(IPlayerCommandSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!_advancing || Player is not { } active || _gameplay is null)
        {
            return false;
        }

        MissionState world = _gameplay.World;
        if (!source.PlayerMode || world.PlayerTicked || world.Scenes?.IsPlaying == true)
        {
            return true;
        }

        world.PlayerTicked = true;
        ITitlePlayer player = active.Player;
        _playerObserver?.BeforeTitleTick(player);
        TitlePlayerInput input = source.ReadCommand(player);
        if (world is IMissionSoldiers soldiers)
        {
            soldiers.ShotViewBlend = input.ViewBlend;
        }

        player.Tick(input);
        _playerObserver?.AfterTitleTick(player);
        source.PlayerAdvanced();
        return true;
    }

    /// <summary>Builds a playable mission. A loading screen or preview alone never calls this method.</summary>
    /// <param name="gameplay">The selected session's gameplay.</param>
    /// <param name="build">The loaded level and, when promoted, its prepared world.</param>
    /// <param name="launch">Inputs to the simulation.</param>
    /// <param name="afterStage">Optional client work after each named engine step.</param>
    /// <param name="ready">Finalizes application state before publishing a successful start.</param>
    public void Activate(
        IHostedMission gameplay,
        MissionLevelBuild build,
        MissionLaunch launch,
        Action<string, MissionLevelBuild>? afterStage = null,
        Action? ready = null)
    {
        ArgumentNullException.ThrowIfNull(gameplay);
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(launch);
        if (_starting || _gameplay is not null)
        {
            throw new InvalidOperationException("The previous mission must be released before starting another.");
        }

        if (!ReferenceEquals(build.Mission, gameplay.World))
        {
            throw new ArgumentException("The level must belong to this session.", nameof(build));
        }

        _starting = true;
        try
        {
            // The profile or replay can change between levels. Set the difficulty before any
            // mission system builds a player, prepares soldiers or reads damage scaling.
            build.Mission.ResetPlayerLife((int)launch.Difficulty);
            if (ArenaLevel.IsVersus(launch.Mode))
            {
                PrepareArena(build);
            }

            LevelSystems<MissionLevelBuild> systems = Systems(gameplay, launch, afterStage);
            if (build.Services.TryGet(out LevelSystemEdits? edits))
            {
                edits.Apply(systems);
            }

            systems.BuildAll(build);
            MissionSun sun = launch.Package.WorldBuilder.ReadMissionSun(build.LevelRoot, build.Id);
            MissionDayClock clock = new(sun, GameplayCVars.TimeOfDay.Value, launch.Loop.Clock.TickRate);
            if (gameplay.World is IMissionSoldiers soldiers)
            {
                soldiers.SetNightfall(clock.Current.Nightfall);
            }

            ready?.Invoke();
            _mapGate = new MapComputerGate(build.LevelRoot, launch.Loop.Variables, build.Mission.Expressions);
            Player = build.Player;
            gameplay.World.DayClock = clock;
            _gameplay = gameplay;
            _sequence++;
            _unloading = new MissionUnloading(launch.Package.Title, build.Id, _sequence);
            if (build.Services.TryGet(out GameEvents? events))
            {
                _events = events;
                events.Raise(new MissionStarted(launch.Package.Title, build.Id, _sequence));
            }
        }
        finally
        {
            _starting = false;
        }
    }

    /// <summary>Advances a single simulation tick. Drawing a frame never enters this method.</summary>
    /// <param name="observer">Observes the replicated mission or its player, never both.</param>
    /// <param name="prepare">Optional command preparation after the mission receives network input.</param>
    public void Advance(ISimulationObserver? observer = null, Action? prepare = null)
    {
        if (_gameplay is not { } gameplay)
        {
            return;
        }

        if (_advancing || _starting)
        {
            throw new InvalidOperationException("A mission cannot advance during activation or another tick.");
        }

        _advancing = true;
        try
        {
            // Some titles replicate the whole level, including remote players. Others perform their
            // entire level walk inside the local player tick and receive the same pair of hooks there.
            ISimulationObserver? missionObserver = gameplay is Multiplayer.IReplicatedTitle ? observer : null;
            _playerObserver = missionObserver is null ? observer : null;
            missionObserver?.BeforeTitleTick(gameplay);
            prepare?.Invoke();
            if (gameplay.World.DayClock is { } clock)
            {
                clock.Advance(GameplayCVars.DayNightCycle.Value ? GameplayCVars.DayLength.Value * 60f : 0f);
                if (gameplay.World is IMissionSoldiers soldiers)
                {
                    soldiers.SetNightfall(clock.Current.Nightfall);
                }
            }

            gameplay.Advance();
            missionObserver?.AfterTitleTick(gameplay);
        }
        finally
        {
            _playerObserver = null;
            _advancing = false;
        }
    }

    /// <summary>Ends subscriptions before the outgoing title or its resources are released. Safe to repeat.</summary>
    public void Deactivate()
    {
        if (_gameplay is null)
        {
            return;
        }

        GameEvents? events = _events;
        _gameplay.World.DayClock = null;
        _gameplay = null;
        _mapGate = null;
        _events = null;
        Player = null;
        events?.Raise(_unloading);
    }

    /// <summary>Releases both a completed playthrough and any partial work left by a failed activation.</summary>
    /// <param name="gameplay">The title whose systems own the level.</param>
    /// <param name="loop">The owning task and script runtime.</param>
    /// <param name="root">The level root, if created.</param>
    public void Release(IHostedMission gameplay, GameLoop loop, LevelTask? root)
    {
        ArgumentNullException.ThrowIfNull(gameplay);
        ArgumentNullException.ThrowIfNull(loop);
        if (_starting || (_gameplay is not null && !ReferenceEquals(_gameplay, gameplay)))
        {
            throw new InvalidOperationException("Cannot release a different or still starting mission.");
        }

        Deactivate();
        try
        {
            gameplay.ReleaseRuntimes();
        }
        finally
        {
            try
            {
                gameplay.World.ReleaseWorld();
            }
            finally
            {
                ReleaseLevel(loop, root);
            }
        }
    }

    /// <summary>Removes the mission's exported variables and task tree, including a partially loaded level.</summary>
    /// <param name="loop">The owning task and script runtime.</param>
    /// <param name="root">The level root, if created.</param>
    public static void ReleaseLevel(GameLoop loop, LevelTask? root)
    {
        ArgumentNullException.ThrowIfNull(loop);
        if (root is not null && !root.IsDeleted)
        {
            // Exported task variables outlive a deleted task unless removed explicitly (mission 7's T80).
            loop.Variables.UnexportTree(root);
            loop.Tasks.Delete(root);
        }
    }

    private static LevelSystems<MissionLevelBuild> Systems(
        IHostedMission gameplay,
        MissionLaunch launch,
        Action<string, MissionLevelBuild>? afterStage)
    {
        // View slots remain addressable by existing mods even when no observer is attached.
        LevelSystem<MissionLevelBuild> Stage(string name, Action<MissionLevelBuild>? prepare = null) =>
            new(name, b =>
            {
                prepare?.Invoke(b);
                afterStage?.Invoke(name, b);
            });

        LevelSystems<MissionLevelBuild> systems = new LevelSystems<MissionLevelBuild>()
            .Add(Stage(MissionSystemNames.Terrain, static b =>
                b.Mission.Terrain = b.Loaded.Terrain is { IsUsable: true } terrain ? terrain : null))
            .Add(Stage(MissionSystemNames.Sounds))
            .Add(Stage(MissionSystemNames.TestCaptures))
            .Add(Stage(MissionSystemNames.Computer))
            .Add(Stage(MissionSystemNames.Scene, b => PrepareScene(b, launch)))
            .Add(Stage(MissionSystemNames.SceneView))
            .Add(Stage(MissionSystemNames.Soldiers, b => PrepareSoldiers(b, launch)))
            .Add(Stage(MissionSystemNames.InteractionsView))
            .Add(Stage(MissionSystemNames.CamerasView))
            .Add(Stage(MissionSystemNames.LightBakes))
            .Add(Stage(MissionSystemNames.AlarmsView))
            .Add(Stage(MissionSystemNames.PlayerLife, static b =>
            {
                b.Mission.Ground ??= b.Mission.Terrain;
                b.Mission.ForgetPlayer();
                b.Mission.StartFreshLife();
            }))
            .Add(Stage(MissionSystemNames.Picture))
            .Add(Stage(MissionSystemNames.Player, b => PreparePlayer(gameplay, b, launch)))
            .Add(Stage(MissionSystemNames.Adornments));

        gameplay.AddMissionSystems(systems);
        return systems;
    }

    private static void PrepareArena(MissionLevelBuild build)
    {
        ArenaGates.Report gates = ArenaGates.Prepare(build.LevelRoot, mirror: !build.Promoted);
        int removed = ArenaLevel.RemoveScriptedActivity(build.LevelRoot);
        build.Logger.Information("Session",
            $"Arena setup closed {gates.Toggles} gates, mirrored {gates.Mirrored.Count} switches and removed {removed} scripted tasks.");
    }

    private static void PrepareScene(MissionLevelBuild build, MissionLaunch launch)
    {
        PreparedWorld prepared = build.PreparedWorld ??= PreparedWorld.Build(
            launch.Package.WorldBuilder, build.Loaded, build.LevelRoot, launch.Resources, build.Services, build.Logger);
        prepared.ApplyTo(build.Mission);
        build.Scene = prepared.Result.Scene;
        build.Solids = prepared.Solids;
    }

    private static void PrepareSoldiers(MissionLevelBuild build, MissionLaunch launch)
    {
        bool arena = ArenaLevel.IsVersus(launch.Mode);
        if (arena)
        {
            List<ArenaLevel.Post> posts = [];
            int removed = ArenaLevel.RemoveSoldiers(build.LevelRoot, posts);
            build.Logger.Information("Session", $"Removed {removed} soldiers and generators for the arena.");
            launch.ArenaPrepared?.Invoke(posts);
        }

        if (build.Mission is IMissionSoldiers soldiers)
        {
            ISoldierRoster? roster = arena ? null : launch.PreparedSoldiers;
            roster ??= soldiers.PrepareSoldiers(build.Loaded, build.LevelRoot, build.Mission.Ground ?? build.Mission.Terrain,
                build.Solids?.Caster(), build.Logger);
            soldiers.AdoptRoster(roster);
        }
    }

    private static void PreparePlayer(IHostedMission gameplay, MissionLevelBuild build, MissionLaunch launch)
    {
        PreparedWorld prepared = build.PreparedWorld ?? throw new InvalidOperationException("The player requires a prepared world.");
        if (gameplay is IRiggedMission rig)
        {
            build.Rig = rig.PrepareRig(build, launch);
        }

        TitlePlayerRequest request = new(
            prepared.Request, prepared.Result, build.Services,
            (AiDifficulty)Math.Clamp(build.Mission.PlayerDifficulty, 0, 2), launch.Audio, launch.Loop.Natives);

        // A mod can supply a player for a subset of levels and decline the rest.
        if (build.Services.TryGet(out ITitleGameplay? provided) && provided.CreatePlayer(request) is { } modPlayer)
        {
            build.Player = new MissionPlayer(provided, modPlayer);
        }
        else if (gameplay.CreatePlayer(request) is { } player)
        {
            build.Player = new MissionPlayer(gameplay, player);
        }
        else if (gameplay is not IRiggedMission)
        {
            build.Logger.Warning("Player", "The level places no player for the title to stand.");
        }

        if (build.Player is { } active && (gameplay is not IRiggedMission || !ReferenceEquals(active.Gameplay, gameplay)))
        {
            build.Mission.ForgetPlayer();
        }
    }
}
