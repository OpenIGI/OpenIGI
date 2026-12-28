using MyMod;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Events;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1;
using OpenIGI.Game.Igi2;
using OpenIGI.Game.Igi2.Systems;
using OpenIGI.Game.Level;
using OpenIGI.Game.World;
using OpenIGI.Modding.Testing;
using Xunit;

namespace OpenIGI.Modding.Tests;

/// <summary>Both games use the same mod registration, with each title choosing its own AI step.</summary>
public sealed class ModMissionHooksTests
{
    [Fact]
    public void The_igi2_list_runs_shared_and_specialized_edits_in_registration_order()
    {
        ModSession session = ModHarness.Of(new MixedEdits()).Start(new Igi2Runtime());
        LevelSystems<Igi2LevelBuild> systems = session.ApplyLevelEdits(Igi2LevelSystems.Create());
        string[] names = [.. systems.Select(static system => system.Name)];
        int ai = Array.IndexOf(names, Igi2LevelSystems.Ai);

        Assert.Equal(["Shared", "Specialized", "Last"], names[(ai - 3)..ai]);
        Assert.Single(names, static name => name == "Shared");
        // IGI2 also passes through the outer host list. Its common hook belongs only on the inner list.
        Assert.Equal([MissionSystemNames.Player], session.LevelSystems<MissionLevelBuild>(MissionSystemNames.Player));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_guard_census_example_counts_nested_soldier_tasks_once_before_ai(bool firstGame)
    {
        IGameTitleRuntime runtime = firstGame ? new Igi1Runtime() : new Igi2Runtime();
        string ai = firstGame ? MissionSystemNames.NavigationAi : Igi2LevelSystems.Ai;
        ModSession session = ModHarness.Of(new GuardCensus(), "census").Start(runtime);
        TaskTree tree = session.Loop.Tasks;
        GameTask group = tree.New(tree.Root, session.Loop.Types.Register<Placed>("Squad"));
        tree.New(group, session.Loop.Types.Register<Placed>("HumanSoldier"));
        tree.New(group, session.Loop.Types.Register<Placed>("HumanSoldierPistol"));

        using MemorySink log = new();
        TestBuild build = new(new LevelUpdateWalker(tree.Root), session.Services) { Logger = log };
        LevelSystems<TestBuild> systems = new LevelSystems<TestBuild>()
            .Add(new LevelSystem<TestBuild>(ai, b => b.Logger.Information("Test", "AI")))
            .MarkAiSetup(ai);
        session.ApplyLevelEdits(systems).BuildAll(build);

        Assert.Equal([$"{runtime.Title.Id} placed 2 soldier tasks.", "AI"], log.Snapshot().Select(static record => record.Message));
    }

    [Fact]
    public void A_failed_shared_hook_logs_its_owner_and_leaves_the_ai_step_running()
    {
        ModSession session = ModHarness.Of(new FailingHook(), "broken").Start(new Igi1Runtime());
        using MemorySink log = new();
        TestBuild build = new(new LevelUpdateWalker(session.Loop.Tasks.Root), session.Services) { Logger = log };
        bool ran = false;
        LevelSystems<TestBuild> systems = new LevelSystems<TestBuild>()
            .Add(new LevelSystem<TestBuild>("Brains", _ => ran = true))
            .MarkAiSetup("Brains");

        session.ApplyLevelEdits(systems).BuildAll(build);

        Assert.True(ran);
        LogRecord failure = Assert.Single(log.Snapshot());
        Assert.Equal(LogLevel.Error, failure.Level);
        Assert.Contains("'broken'", failure.Message, StringComparison.Ordinal);
        Assert.Contains("'Broke'", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_mission_log_example_closes_only_the_matching_playthrough_even_without_an_outcome(bool firstGame)
    {
        IGameTitleRuntime runtime = firstGame ? new Igi1Runtime() : new Igi2Runtime();
        DirectoryInfo logs = Directory.CreateTempSubdirectory("openigi-mission-logs-");
        try
        {
            ModSession session = ModHarness.Of(new MissionLog { LogDirectory = logs.FullName }, "history").Start(runtime);
            session.Raise(new LevelLoaded(runtime.Title, 1));
            Assert.Empty(logs.GetFiles());

            session.Raise(new MissionStarted(runtime.Title, 1, 21));
            session.Raise(new HumanKilled(10, 2));
            session.Raise(new MissionUnloading(runtime.Title, 1, 21));
            session.Raise(new MissionStarted(runtime.Title, 1, 22));
            session.Raise(new MissionUnloading(runtime.Title, 1, 21));
            session.Raise(new MissionEnded(1, true));
            session.Raise(new HumanKilled(11, 3));
            session.Raise(new MissionUnloading(runtime.Title, 1, 22));
            session.Raise(new HumanKilled(12, 4));

            Assert.Equal(2, logs.GetFiles().Length);
            foreach (int id in new[] { 21, 22 })
            {
                string path = Path.Combine(logs.FullName, $"history-{runtime.Title.Id}-1-{id}.log");
                using FileStream released = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None);
                using StreamReader reader = new(released);
                Assert.Equal($"Started {runtime.Title.Id} mission 1, playthrough {id}.", reader.ReadLine());
                Assert.Equal(id == 21 ? "Casualty 10, team 2." : "Casualty 11, team 3.", reader.ReadLine());
                Assert.Equal($"Unloaded playthrough {id}.", reader.ReadLine());
                Assert.Null(reader.ReadLine());
            }
        }
        finally
        {
            logs.Delete(recursive: true);
        }
    }

    private sealed class MixedEdits : IOpenIgiMod
    {
        public void Configure(IModBuilder builder)
        {
            builder.BeforeAI("Shared", static _ => { });
            builder.LevelSystems<Igi2LevelBuild>().InsertBefore(Igi2LevelSystems.Ai, "Specialized", static _ => { });
            builder.BeforeAI("Last", static _ => { });
        }
    }

    private sealed class FailingHook : IOpenIgiMod
    {
        public void Configure(IModBuilder builder) =>
            builder.BeforeAI("Broke", static _ => throw new InvalidOperationException("Bad setup"));
    }

    private sealed class TestBuild(LevelRun run, IServiceCatalog services) : LevelBuild(run, services);

    private sealed class Placed : GameTask;
}
