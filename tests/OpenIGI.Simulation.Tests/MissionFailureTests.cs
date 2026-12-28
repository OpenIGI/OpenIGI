using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Events;
using OpenIGI.Game.Events;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Player;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Simulation.Tests;

[Collection(WorldStateSettings.Name)]
public sealed class MissionFailureTests
{
    [RequiresTitleDataFact("igi1")]
    public void First_game_reports_a_fatal_blow_then_restarts_with_a_live_player() =>
        FailAndRestart(SimulationCatalog.Igi1, GameDataSource.Igi1, 1, game =>
        {
            var play = Assert.IsType<Igi1Gameplay>(game.Gameplay);
            play.Harm.StrikePlayer(game.Player!.Position + Vector3d.UnitX, play.World.PlayerLife.MaximumHealth * 10);
            Assert.True(play.World.IsPlayerDead);
        });

    [RequiresTitleDataFact("igi2")]
    public void Second_game_reports_a_fatal_hit_then_restarts_with_a_live_player() =>
        FailAndRestart(SimulationCatalog.Igi2, GameDataSource.Igi2, 11, game =>
        {
            var human = Assert.IsType<Igi2TitlePlayer>(game.Player).Human;
            human.HandleDamage(Igi2DamagePart.UpperBody, human.Damage.MaxDamage * 10f, new Vector3f(1, 0, 0));
        });

    private static void FailAndRestart(SimulationPackage package, GameDataSource data, int id, Action<SimulationSession> strike)
    {
        using SimulationSession game = new(package, data.RequireRoot());
        List<MissionEnded> outcomes = [];
        List<long> starts = [];
        List<long> unloads = [];
        GameEvents events = game.Title.Services.Require<GameEvents>();
        events.Subscribe((in MissionEnded end) => outcomes.Add(end));
        events.Subscribe((in MissionStarted start) => starts.Add(start.PlaythroughId));
        events.Subscribe((in MissionUnloading end) => unloads.Add(end.PlaythroughId));
        game.StartMission(id);
        var player = Assert.IsAssignableFrom<ITitlePlayer>(game.Player);
        for (int tick = 0; tick < 120; tick++)
        {
            game.Step();
        }

        Assert.Equal(TitleMissionOutcome.Running, game.Outcome);
        strike(game);
        for (int tick = 0; tick < 900 && game.Outcome == TitleMissionOutcome.Running; tick++)
        {
            game.Step();
        }

        Assert.Equal(TitleMissionOutcome.Failed, game.Outcome);
        game.Step();
        Assert.Equal(new MissionEnded(id, false), Assert.Single(outcomes));
        game.StartMission(id);
        Assert.Equal([1L, 2L], starts);
        Assert.Equal([1L], unloads);
        Assert.NotSame(player, game.Player);
        Assert.Equal(0, game.Ticks);
        game.Step();
        Assert.False(game.World.IsPlayerDead);
        Assert.Equal(TitleMissionOutcome.Running, game.Outcome);
        Assert.Single(outcomes);
        Assert.Equal(0, game.Loop.Clock.FrameCount);
        game.ReleaseMission();
        Assert.Equal([1L, 2L], unloads);
    }
}
