using OpenIGI.Engine.Events;
using OpenIGI.Game.Config;
using OpenIGI.Game.Events;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.Completion;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Player;
using OpenIGI.Input;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using OpenIGI.TestSupport.Scenarios;
using Xunit;

namespace OpenIGI.Simulation.Tests;

/// <summary>Assisted completions through the same scripts, tasks and outcome events as an unassisted run.</summary>
[Collection(WorldStateSettings.Name)]
public sealed class MissionOutcomeTests : IDisposable
{
    public MissionOutcomeTests()
    {
        PlayerCheatCVars.CheatsEnabled.Override(true);
        PlayerCheatCVars.InfiniteHealth.Override(true);
    }

    public void Dispose()
    {
        PlayerCheatCVars.Unseen.ClearOverride();
        PlayerCheatCVars.InfiniteHealth.ClearOverride();
        PlayerCheatCVars.CheatsEnabled.ClearOverride();
    }

    [RequiresTitleDataTheory("igi1")]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(14)]
    public void First_game_completes_the_level_and_reports_the_result_once(int mission)
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        game.StartMission(mission);
        Igi1Gameplay gameplay = Assert.IsType<Igi1Gameplay>(game.Gameplay);
        InputState input = new();
        bool usingObject = false;
        GameEvents events = game.Title.Services.Require<GameEvents>();
        List<MissionEnded> outcomes = [];
        events.Subscribe((in MissionEnded value) => outcomes.Add(value));
        MissionSolver solver = new(gameplay, gameplay.World.Player!, new MissionSolveContext(game.Loop, input, Step)
        {
            Events = events,
            ReadFile = path => File.Exists(Path.Combine(game.GamePath, path)) ? File.ReadAllBytes(Path.Combine(game.GamePath, path)) : null,
        });

        solver.Run(30 * 60 * 20);
        Assert.True(solver.Outcome == true, $"Mission {mission} ended as {game.Outcome} after {game.Ticks} ticks.\n{solver.Log}");
        AssertCompletion(game, outcomes, mission);

        bool Step()
        {
            bool held = input.Keyboard.IsDown(DefaultControls.Use);
            game.Step(new TitlePlayerInput(0, 0, held ? PlayerAction.Activate : 0,
                held && !usingObject ? PlayerAction.Activate : 0, 0.4f, false, BreakCutscene: true));
            usingObject = held;
            return true;
        }
    }

    [RequiresTitleDataTheory("igi2")]
    [MemberData(nameof(SequelCampaign.Missions), MemberType = typeof(SequelCampaign))]
    public void Second_game_completes_the_level_and_reports_the_result_once(int mission)
    {
        PlayerCheatCVars.Unseen.Override(true);
        using SimulationSession game = new(SimulationCatalog.Igi2, GameDataSource.Igi2.RequireRoot());
        game.StartMission(mission);
        List<MissionEnded> outcomes = [];
        game.Title.Services.Require<GameEvents>().Subscribe((in MissionEnded value) => outcomes.Add(value));

        new SequelCampaign(Assert.IsType<Igi2TitlePlayer>(game.Player), Step,
            () => outcomes.Count == 0 ? null : outcomes[0].Completed).Play(mission);
        AssertCompletion(game, outcomes, mission);

        void Step(int ticks)
        {
            for (int tick = 0; tick < ticks && outcomes.Count == 0; tick++)
            {
                game.Step();
            }
        }
    }

    private static void AssertCompletion(SimulationSession game, List<MissionEnded> outcomes, int id)
    {
        game.Step();
        Assert.Equal(TitleMissionOutcome.Completed, game.Outcome);
        Assert.Equal(new MissionEnded(id, true), Assert.Single(outcomes));
        Assert.Equal(0, game.Loop.Clock.FrameCount);
        game.ReleaseMission();
        Assert.Null(game.Player);
        Assert.Null(game.World.LevelRoot);
    }
}
