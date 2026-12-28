using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Events;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Events;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.Computer;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Igi2.Ai.Runtime;
using OpenIGI.Game.Igi2.Computer;
using OpenIGI.Game.Igi2.Flow;
using OpenIGI.Game.Igi2.Menus;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Systems;
using OpenIGI.Game.Igi2.World;
using OpenIGI.Game.Level;
using OpenIGI.Game.Player;
using OpenIGI.Game.Replays;
using OpenIGI.Game.World;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Simulation.Tests;

public sealed class SimulationSessionTests
{
    [Fact]
    public void Neither_registration_requires_a_client_assembly()
    {
        Assert.Equal(["igi1", "igi2"], SimulationCatalog.All.Select(p => p.Title.Id));
        Assert.False(SimulationCatalog.TryResolve("unknown", out _));
        Assert.True(SimulationCatalog.TryResolve(" IGI2 ", out SimulationPackage? selected));
        Assert.Same(SimulationCatalog.Igi2, selected);
        string[] forbidden = ["OpenIGI.Host", "OpenIGI.Presentation", "OpenIGI.Rendering", "OpenIGI.Frontend", "OpenIGI.UI", "OpenIGI.Platform"];
        Assert.DoesNotContain(Directory.EnumerateFiles(AppContext.BaseDirectory, "OpenIGI.*.dll"),
            path => forbidden.Any(name => Path.GetFileName(path).StartsWith(name + ".", StringComparison.Ordinal)));
    }

    [Fact]
    public void Explicit_steps_never_issue_a_render_or_unplanned_tick()
    {
        GameLoop loop = new();
        for (int tick = 1; tick <= 450; tick++)
        {
            Assert.Equal(FrameOutcome.Tick, loop.RunSimulationTick());
            Assert.Equal(tick, loop.Clock.TickCount);
            Assert.Equal(tick, loop.Flow.PublishedTickCount);
            Assert.Equal(0, loop.Clock.FrameCount);
            Assert.Equal(0, loop.Clock.CatchUpCount);
        }
    }

    [RequiresTitleDataFact("igi1")]
    public void First_game_runs_and_restarts_without_a_display() =>
        Play(SimulationCatalog.Igi1, GameDataSource.Igi1, 1);

    [RequiresTitleDataFact("igi1")]
    public void Borrowed_models_use_their_own_level_cache_and_retry_streaming_files()
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        game.StartMission(1);
        LoadedMission mission = Assert.IsType<LoadedMission>(game.Mission);
        int checks = 0;
        var source = MissionPreparation.CreateModelSource(mission, game.Missions, game.Resources, NullLogger.Instance, _ => ++checks > 1);
        Assert.Null(source(2));
        LoadedMission borrowed = Assert.IsType<LoadedMission>(source(2));
        Assert.Same(borrowed, source(2));
        Assert.Equal(2, checks);
        Assert.Same(mission, game.Mission);
        Assert.NotSame(mission.LevelPack, borrowed.LevelPack);

        game.StartMission(1);
        var reloaded = MissionPreparation.CreateModelSource(game.Mission!, game.Missions, game.Resources, NullLogger.Instance);
        Assert.NotSame(borrowed, Assert.IsType<LoadedMission>(reloaded(2)));
        Assert.Null(reloaded(-1));
    }

    [RequiresTitleDataFact("igi1")]
    public void Mission_scripts_read_the_recorded_number_row_even_when_the_intro_holds_the_player()
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot(),
            new SimulationSettings { PlayCutscenes = true });
        game.StartMission(1);
        TitlePlayerInput press = new(0, 0, default, default, 1, false, Raw: TitleRawKeys.Digit0 | TitleRawKeys.Digit7);
        game.Step(press);
        Assert.True(game.World.Scenes?.IsPlaying);
        Assert.Equal(-128, Key(0));
        Assert.Equal(-128, Key(7));
        Assert.Equal(0, Key(8));
        game.Step();
        Assert.Equal(0, Key(0));
        Assert.Equal(0, Key(7));

        int Key(int digit)
        {
            Assert.True(game.Loop.Variables.TryRead($"Key{digit}.isPressed", out var value));
            return value.ToInt32();
        }
    }

    [RequiresTitleDataFact("igi1")]
    public void A_mod_prompt_uses_the_players_tick_command_once_per_press()
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        game.StartMission(1);
        var world = Assert.IsType<MissionWorld>(game.World);
        int activations = 0;
        world.PromptOffers.Add(() => new PromptOffer("Use", default, () => activations++));
        for (int tick = 0; tick < 300 && world.OfferedPrompt is null; tick++)
        {
            game.Step();
        }

        Assert.NotNull(world.OfferedPrompt);
        Assert.Equal(0, activations);
        TitlePlayerInput press = new(0, 0, default, PlayerAction.Activate, 1f, false);
        game.Step(press);
        game.Step(press with { Held = PlayerAction.Activate, Pressed = default });
        Assert.Equal(1, activations);
        game.Step();
        game.Step(press);
        Assert.Equal(2, activations);
        Assert.Equal(0, game.Loop.Clock.FrameCount);
    }

    [RequiresTitleDataFact("igi2")]
    public void Second_game_runs_and_restarts_without_a_display() =>
        Play(SimulationCatalog.Igi2, GameDataSource.Igi2, 11);

    [RequiresTitleDataFact("igi1")]
    public void Failure_during_setup_unexports_the_partial_level_and_publishes_no_start()
    {
        ServiceCatalog services = new();
        LevelSystemEdits edits = new();
        services.Provide(edits);
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot(), new SimulationSettings { Services = services });
        var gameplay = Assert.IsType<Igi1Gameplay>(game.Gameplay);
        MissionWorld world = gameplay.World;
        var computer = Assert.IsType<Igi1Computer>(world.Computer);
        List<long> starts = [];
        game.Title.Services.Require<GameEvents>().Subscribe<MissionStarted>((in MissionStarted start) => starts.Add(start.PlaythroughId));
        bool fail = true;
        edits.Add<MissionLevelBuild>(steps => steps.InsertBefore(MissionSystemNames.Player,
            new LevelSystem<MissionLevelBuild>("Fault", _ =>
            {
                if (fail)
                {
                    Assert.NotNull(world.RetailWorld);
                    Assert.NotNull(world.GuardRounds);
                    Assert.NotNull(computer.Objectives);
                    throw new InvalidDataException("A deliberately broken setup step.");
                }
            })));
        Assert.Throws<InvalidDataException>(() => game.StartMission(1));
        Assert.Empty(starts);
        AssertDetached();
        fail = false;
        game.StartMission(1);
        Assert.Equal([1L], starts);
        game.Step();

        // A live level also owns the map's task lists, the server's damage callbacks and the mod's closures.
        computer.Open(world.PlayerTask, 640, 480);
        computer.MapStartTask = world.LevelRoot;
        var humans = gameplay.ComputerWorld.Humans();
        Assert.NotEmpty(humans);
        _ = gameplay.CreateReplicatedWorld(includesHost: false);
        Assert.NotNull(gameplay.Harm.HarmTaken);
        Assert.NotNull(gameplay.Impacts.Recorded);
        gameplay.Impacts.Explosions.Spawn(new Igi1ExplosionRequest(default, 1, 1, 0, 100, 0, 2, 1, string.Empty));
        Assert.NotEmpty(gameplay.Impacts.Explosions.FragmentGroups);
        world.BeforePlayerUpdate.Add(static () => { });
        world.TickEnded.Add(static () => { });
        world.PromptOffers.Add(static () => null);
        world.OfferedPrompt = new PromptOffer("Test", default, static () => { });
        world.ViewTakeover = new ViewTakeover(static _ => default);
        game.ReleaseMission();
        AssertDetached();
        Assert.Empty(humans);

        void AssertDetached()
        {
            Assert.Null(world.LevelRoot);
            Assert.DoesNotContain(game.Loop.Tasks.Root!.Children, t => t is LevelTask);
            Assert.Null(world.RetailWorld);
            Assert.Null(world.GuardRounds);
            Assert.Null(world.RotatingObjects);
            Assert.Null(world.Soldiers);
            Assert.Null(world.AlarmSpeakers);
            Assert.Null(world.SmokePlumes);
            Assert.Null(world.MineFieldExpressions);
            Assert.Empty(world.MineFields);
            Assert.Null(world.MapLogic);
            Assert.Null(world.MapWorld);
            Assert.Null(world.Ambience);
            Assert.False(computer.IsOpen);
            Assert.Null(computer.Objectives);
            Assert.Null(computer.MapStartTask);
            Assert.Null(gameplay.ComputerWorld.Strings);
            Assert.Null(gameplay.ComputerWorld.Variables);
            Assert.Null(gameplay.Harm.HarmTaken);
            Assert.Null(gameplay.Impacts.Recorded);
            Assert.Empty(gameplay.Impacts.Explosions.FragmentGroups);
            Assert.Empty(world.BeforePlayerUpdate);
            Assert.Empty(world.TickEnded);
            Assert.Empty(world.PromptOffers);
            Assert.Null(world.OfferedPrompt);
            Assert.Null(world.ViewTakeover);
        }
    }

    [RequiresTitleDataFact("igi2")]
    public void Failed_and_released_levels_detach_script_and_ai_references()
    {
        ServiceCatalog seed = new();
        LevelSystemEdits edits = new();
        seed.Provide(edits);
        using SimulationSession game = new(SimulationCatalog.Igi2, GameDataSource.Igi2.RequireRoot(), new SimulationSettings { Services = seed });
        IServiceCatalog services = game.Title.Services;
        Igi2AiWorld ai = services.Require<Igi2AiWorld>();
        Igi2LevelNatives natives = services.Require<Igi2LevelNatives>();
        Igi2InGameMenu menu = services.Require<Igi2InGameMenu>();
        Igi2Computer computer = services.Require<Igi2Computer>();
        Igi2Water water = services.Require<Igi2Water>();
        bool fail = true;
        edits.Add<Igi2LevelBuild>(steps => steps.InsertAfter(Igi2LevelSystems.Ai,
            new LevelSystem<Igi2LevelBuild>("Fault", _ =>
            {
                if (fail)
                {
                    Assert.NotEmpty(ai.Humans);
                    Assert.NotNull(natives.Player);
                    throw new InvalidDataException("A failure after the level scripts have bound their objects.");
                }
            })));

        Assert.Throws<InvalidDataException>(() => game.StartMission(11));
        AssertDetached();
        fail = false;
        game.StartMission(11);
        game.Step();
        Assert.Equal(1, game.PlaythroughId);
        Assert.NotEmpty(ai.Players);
        Assert.NotNull(natives.Player);
        game.ReleaseMission();
        AssertDetached();

        void AssertDetached()
        {
            Assert.Null(game.Player);
            Assert.Null(game.World.LevelRoot);
            Assert.Null(menu.Manager);
            Assert.Empty(natives.Players);
            Assert.Null(natives.LevelFlow);
            Assert.Empty(ai.Humans);
            Assert.Empty(ai.Players);
            Assert.Empty(ai.Squads);
            Assert.Null(ai.Graphs);
            Assert.Empty(water.Bodies);
            Assert.Null(computer.Objectives);
            Assert.Empty(computer.Plans);
            Assert.DoesNotContain(game.Loop.Tasks.Root!.Children, t => t is LevelTask);
        }
    }

    private static void Play(SimulationPackage package, GameDataSource data, int id)
    {
        ServiceCatalog seed = new();
        LevelSystemEdits edits = new();
        seed.Provide(edits);
        using SimulationSession game = new(package, data.RequireRoot(), new SimulationSettings { Services = seed });
        GameEvents events = game.Title.Services.Require<GameEvents>();
        List<(string, long)> calls = [];
        events.Subscribe<MissionStarted>((in MissionStarted start) => calls.Add(("start", start.PlaythroughId)));
        events.Subscribe<MissionUnloading>((in MissionUnloading end) => calls.Add(("end", end.PlaythroughId)));
        Assert.Throws<InvalidOperationException>(() => game.Step());
        game.StartMission(id);
        Assert.NotNull(game.Prepared);
        if (package == SimulationCatalog.Igi2)
        {
            Assert.DoesNotContain(game.Mission!.PendingSteps, step => step.Contains("terrain", StringComparison.Ordinal));
            Igi2WorldGeometry geometry = Assert.IsType<Igi2WorldGeometry>(game.Prepared.Result.Geometry);
            Assert.Same(geometry.Terrain, Assert.IsType<Igi2Ground>(game.World.Ground).Surface);
            GameTask root = Assert.IsType<LevelTask>(game.World.LevelRoot);
            float hour = Igi2LevelFlowTask.StartingCameraTime(root);
            Assert.Equal(hour, root.Descendants().OfType<Igi2DirlightTask>().First().Time);
            Assert.Equal(hour, root.Descendants().OfType<Igi2GlobalLightTask>().First().Time);
        }
        Assert.NotNull(game.ReplicatedTitle);
        LevelTask first = Assert.IsType<LevelTask>(game.World.LevelRoot);
        Assert.Throws<ArgumentOutOfRangeException>(() => game.StartMission(-1));
        Assert.Same(first, game.World.LevelRoot);
        ITitlePlayer player = Assert.IsAssignableFrom<ITitlePlayer>(game.Player);
        TickProbe probe = new(game);
        game.Observer = probe;
        var originalPosition = player.Position;
        first.IsPaused = true;
        game.Step();
        Assert.Equal(0, game.Ticks);
        Assert.Equal(0, probe.Pairs);
        first.IsPaused = false;
        ulong[] reference = Walk(game);
        Assert.Equal(0, game.Loop.Clock.FrameCount);
        Assert.Equal(90, game.Ticks);
        Assert.Equal(game.Ticks, probe.Pairs);
        Assert.NotEqual(originalPosition, player.Position);
        if (game.Gameplay is Igi1Gameplay firstGame)
        {
            var soldiers = firstGame.World.Soldiers;
            Assert.NotNull(soldiers);
            Assert.Contains(soldiers.SoldierViews, view => soldiers.BrainOf(view) is not null);
            Assert.Equal(90, soldiers.TicksRun);
            firstGame.World.PlayerLife.HitQuietUntil = int.MaxValue;
        }
        else
        {
            var secondGame = Assert.IsType<Igi2TitlePlayer>(player);
            Assert.NotNull(secondGame.Level);
            Assert.NotNull(secondGame.Soldiers);
            Assert.NotEmpty(secondGame.Soldiers.Bodies);
        }

        // A mod replacing the audiovisual stages must still get an identical world and player.
        List<string> views = [];
        edits.Add<MissionLevelBuild>(steps =>
        {
            steps.Replace(MissionSystemNames.Sounds, new LevelSystem<MissionLevelBuild>("Silent", build =>
            {
                // Some games derive ground from the level's placed objects in the scene stage.
                Assert.Same(build.Loaded.Terrain is { IsUsable: true } terrain ? terrain : null, build.Mission.Terrain);
                views.Add("sound");
            }));
            steps.Replace(MissionSystemNames.Picture, new LevelSystem<MissionLevelBuild>("NoDisplay", build =>
            {
                Assert.NotNull(build.PreparedWorld);
                Assert.NotNull(build.Mission.Ground);
                views.Add("picture");
            }));
        });
        game.StartMission(id);
        Assert.Equal(["sound", "picture"], views);
        Assert.True(first.IsDeleted);
        if (game.World is MissionWorld world)
        {
            Assert.Equal(0, world.PlayerLife.HitQuietUntil);
        }
        Assert.NotSame(player, game.Player);
        Assert.Equal(0, game.Ticks);
        Assert.Equal(reference, Walk(game));
        Assert.Equal(180, probe.Pairs);
        game.ReleaseMission();
        game.ReleaseMission();
        Assert.Null(game.Player);
        Assert.Null(game.World.LevelRoot);
        if (game.Gameplay is Igi1Gameplay unloaded)
        {
            Assert.Null(unloaded.PlayerSetup);
            Assert.Null(unloaded.Saves);
        }
        Assert.Equal(0, game.PlaythroughId);
        Assert.Equal([("start", 1L), ("end", 1L), ("start", 2L), ("end", 2L)], calls);
    }

    private sealed class TickProbe(SimulationSession session) : ISimulationObserver
    {
        private object? _active;
        public int Pairs { get; private set; }

        public void BeforeTitleTick(object title)
        {
            Assert.Null(_active);
            Assert.Same(session.ReplicatedTitle, title);
            _active = title;
        }

        public void AfterTitleTick(object title)
        {
            Assert.Same(_active, title);
            _active = null;
            Pairs++;
        }
    }

    private static ulong[] Walk(SimulationSession game)
    {
        ulong[] results = new ulong[90];
        Assert.IsAssignableFrom<ISimulationDigest>(game.ReplicatedTitle);
        for (int i = 0; i < results.Length; i++)
        {
            game.Step(new TitlePlayerInput(0, 0, PlayerAction.MoveUp, i == 0 ? PlayerAction.MoveUp : 0, 1f, false, BreakCutscene: true));
            results[i] = PlaythroughDigest.Of(game.Ticks, game.Loop.Variables, game.Gameplay, game.Player);
        }
        return results;
    }
}
