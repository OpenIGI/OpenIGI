using OpenIGI.Core.Titles;
using OpenIGI.Game.Events;
using OpenIGI.Game.Hosting;
using OpenIGI.Modding.Testing;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Modding.Tests;

/// <summary>Exercises the shared SDK hooks on running games with real services and tasks.</summary>
public sealed class SimulationFixtureTests
{
    [RequiresTitleDataFact("igi1")]
    public void First_game_runs_the_common_mod_on_start_restart_and_shutdown() => Play(GameTitle.Igi1, 1);

    [RequiresTitleDataFact("igi2")]
    public void Second_game_runs_the_common_mod_on_start_restart_and_shutdown() => Play(GameTitle.Igi2, 11);

    [RequiresTitleDataFact("igi1")]
    public void First_game_mounts_installed_data_without_a_code_module() => ReadData(GameTitle.Igi1, 1);

    [RequiresTitleDataFact("igi2")]
    public void Second_game_mounts_installed_data_without_a_code_module() => ReadData(GameTitle.Igi2, 11);

    [RequiresTitleDataFact("igi1")]
    public void First_game_fixture_exposes_the_active_scene_and_graphs()
    {
        using Igi1Mission level = MissionFixture.Igi1(1);
        SimulationSession session = Assert.IsType<SimulationSession>(level.Simulation);
        Assert.Same(level.Level, session.World.LevelRoot);
        Assert.Same(level.Scene, session.Prepared!.Result.Scene);
        Assert.NotEmpty(level.Graphs);
        Assert.Same(level.Graphs, session.NavigationGraphs);
        Assert.NotNull(level.Player);
        session.Step();
        Assert.Equal(1, session.Ticks);
    }

    private static void ReadData(GameTitle title, int id)
    {
        DirectoryInfo mods = Directory.CreateTempSubdirectory("openigi-mod-data-");
        try
        {
            DirectoryInfo mod = mods.CreateSubdirectory("inventory");
            File.WriteAllText(Path.Combine(mod.FullName, "mod.json"),
                """{ "id": "inventory", "name": "Inventory", "version": "1", "apiVersion": 1 }""");
            DirectoryInfo data = mod.CreateSubdirectory("data/common");
            File.WriteAllText(Path.Combine(data.FullName, "inventory.txt"), "field kit");
            ModHarness installed = ModHarness.Load(mods.FullName, "inventory");
            Assert.Null(installed.Mod.Code);

            using SimulationSession game = MissionFixture.Start(title, id, installed);
            Assert.True(game.Resources.FileSystem.TryOpenRead("LOCAL:common/inventory.txt", out Stream? stream));
            using StreamReader reader = new(stream);
            Assert.Equal("field kit", reader.ReadToEnd());
        }
        finally
        {
            mods.Delete(recursive: true);
        }
    }

    private static void Play(GameTitle title, int id)
    {
        Audit audit = new();
        using (SimulationSession session = MissionFixture.Start(title, id, ModHarness.Of(audit)))
        {
            session.Step();
            Assert.NotNull(session.Player);
            session.StartMission(id);
            session.Step();
            Assert.Equal(1, session.Ticks);
        }

        Assert.Equal(["ai", "start1", "end1", "ai", "start2", "end2"], audit.Calls);
        Assert.All(audit.Levels, level => Assert.Equal((title, id), level));
    }

    private sealed class Audit : IOpenIgiMod
    {
        public List<string> Calls { get; } = [];
        public List<(GameTitle, int)> Levels { get; } = [];

        public void Configure(IModBuilder builder)
        {
            builder.BeforeAI("audit.ai", _ => Calls.Add("ai"));
            builder.OnStarted(session =>
            {
                session.Events.Subscribe((in MissionStarted started) =>
                {
                    Calls.Add($"start{started.PlaythroughId}");
                    Levels.Add((started.Title, started.MissionId));
                });
                session.Events.Subscribe((in MissionUnloading unloaded) =>
                {
                    Calls.Add($"end{unloaded.PlaythroughId}");
                    Levels.Add((unloaded.Title, unloaded.MissionId));
                });
            });
        }
    }
}
