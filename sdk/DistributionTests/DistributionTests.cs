using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1;
using OpenIGI.Game.Igi2;
using OpenIGI.Modding.Testing;
using OpenIGI.Shaders;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Modding.DistributionTests;

/// <summary>Exercises the SDK and templates installed from a local release feed, outside the game's project graph.</summary>
public sealed class DistributionTests
{
    [Fact]
    public void The_code_template_registers_the_script_constant_and_player_step()
    {
        ModHarness mod = ModHarness.Installed("code");
        ModSession session = mod.Start(new Igi1Runtime());
        Assert.True(session.Loop.Natives.TryResolve("CustomCode_Answer", out _));
        Assert.Equal([MissionSystemNames.Player, "CustomCode.Arrive"],
            session.LevelSystems<MissionLevelBuild>(MissionSystemNames.Player));
        Assert.Empty(mod.Extend(new Igi2Runtime()).Mods);
    }

    [Fact]
    public void The_data_template_installs_files_without_an_assembly()
    {
        ModHarness mod = ModHarness.Installed("data");
        Assert.Null(mod.Mod.Code);
        Assert.Empty(Directory.GetFiles(mod.Mod.Directory, "*.dll"));
        TitleContentFolder folder = Assert.Single(mod.Extend(new Igi1Runtime()).ContentFolders);
        Assert.Equal("field kit", File.ReadAllText(Path.Combine(folder.Root, "common", "inventory.txt")));
        Assert.Empty(mod.Extend(new Igi2Runtime()).ContentFolders);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Both_games_load_every_target_of_the_packaged_shader(bool firstGame)
    {
        IGameTitleRuntime runtime = firstGame ? new Igi1Runtime() : new Igi2Runtime();
        TitlePostPass pass = Assert.Single(ModHarness.Installed("shader").Extend(runtime).PostPasses);
        Assert.Equal("shader.Vignette", pass.Name);
        Assert.Equal("mod_shader_vignette", pass.Toggle);
        Assert.Equal(["mod_shader_vignette_amount"], pass.Parameters);
        Assert.Equal(Core.Graphics.PostPassStage.Display, pass.Stage);
        ExternalShaderModule shader = ExternalShaderModule.Read(pass.ShadersDirectory, pass.Module);
        Assert.All(Enum.GetValues<ShaderTarget>(), target => Assert.True(shader.Compiles(target)));
    }

    [RequiresTitleDataFact("igi1")]
    public void The_data_template_mounts_its_files_during_mission_setup()
    {
        using SimulationSession game = MissionFixture.Start(GameTitle.Igi1, 1, ModHarness.Installed("data"));
        Assert.Equal("field kit"u8.ToArray(), game.Resources.FileSystem.ReadAllBytes("LOCAL:common/inventory.txt"));
    }

    [RequiresTitleDataFact("igi1")]
    public void The_two_shared_examples_run_in_project_igi() => RunExamples(GameTitle.Igi1, 1);

    [RequiresTitleDataFact("igi2")]
    public void The_two_shared_examples_run_in_igi_2() => RunExamples(GameTitle.Igi2, 11);

    private static void RunExamples(GameTitle title, int missionId)
    {
        using MemorySink logger = new();
        using (SimulationSession game = MissionFixture.Start(title, missionId, ModHarness.Installed("guard-count"), logger: logger))
        {
            game.Step();
            Assert.Equal(1, game.Ticks);
            Assert.Contains(logger.Snapshot(), line => line.Message.StartsWith($"{title.Id} placed ", StringComparison.Ordinal)
                && line.Message.EndsWith(" soldier tasks.", StringComparison.Ordinal)
                && !line.Message.Contains("placed 0 ", StringComparison.Ordinal));
        }

        // The loader gives the installed mod its own assembly context. Keep its files in the isolated test directory.
        ModHarness logbook = ModHarness.Installed("mission-log");
        string logs = Directory.CreateTempSubdirectory("openigi-logbook-").FullName;
        try
        {
            IOpenIgiMod code = Assert.IsAssignableFrom<IOpenIgiMod>(logbook.Mod.Code);
            code.GetType().GetProperty(nameof(Logbook.MissionLog.LogDirectory))!.SetValue(code, logs);
            using (SimulationSession game = MissionFixture.Start(title, missionId, logbook))
            {
                game.Step();
                game.StartMission(missionId);
                game.Step();
            }

            Assert.Equal(2, Directory.GetFiles(logs).Length);
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                string[] lines = File.ReadAllLines(Path.Combine(logs, $"mission-log-{title.Id}-{missionId}-{attempt}.log"));
                Assert.Equal($"Started {title.Id} mission {missionId}, playthrough {attempt}.", lines[0]);
                Assert.Equal($"Unloaded playthrough {attempt}.", lines[^1]);
            }
        }
        finally
        {
            Directory.Delete(logs, recursive: true);
        }
    }
}
