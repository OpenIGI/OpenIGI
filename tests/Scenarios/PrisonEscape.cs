using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Flow;
using OpenIGI.Game.Igi2.Ai;
using OpenIGI.Game.Igi2.Ai.Runtime;
using OpenIGI.Game.Igi2.Computer;
using OpenIGI.Game.Igi2.Interaction;
using OpenIGI.Game.Igi2.Pickups;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.TestSupport.Scenarios;

/// <summary>Exercise the same assisted route on the client and on a standalone simulation.</summary>
internal static class PrisonEscape
{
    internal static void Play(Igi2TitlePlayer player, Action<int> step, Func<bool?> outcome)
    {
        step(90);
        var tasks = player.LevelTasks().ToLookup(t => t.Id);
        T Get<T>(int id) where T : GameTask => tasks[id].OfType<T>().Single();
        var cell = Get<ConditionalContainerTask>(3900);
        var roof = Get<AreaActivateTask>(1204);
        var priboi = Get<Igi2HumanSoldierTask>(431).Body!;
        var equipment = Get<Igi2GenericPickupTask>(160);
        Assert.True(player.TryPlace(Get<AreaActivateTask>(1205).Position, 0));
        step(15);
        equipment.Offer(equipment.Position);
        step(10);
        Assert.True(player.TryPlace(Get<AreaActivateTask>(1057).Position, 0));
        step(15);

        var computer = player.Computer!;
        computer.StartupMode = Igi2ComputerMenu.Map;
        computer.Open();
        step(10);
        Assert.True(player.IsMapShown);
        var marks = player.ComputerMapMarks();
        Assert.Contains(marks, mark => mark.Name == "h_5");
        Assert.Contains(marks, mark => mark.Name == "h_6");
        computer.Close();
        step(5);

        // Simulate clearing the yard, leaving one gate guard alive to test the last condition.
        void Clear(Igi2HumanSoldierTask soldier)
        {
            soldier.Body?.SetDeadLatch(true);
            if (soldier.Body?.Mind is Igi2HumanAi mind)
            {
                mind.IsDead = true;
            }
        }

        foreach (var soldier in player.LevelTasks().OfType<Igi2HumanSoldierTask>().Where(t => t.Id is not (430 or 431)))
        {
            Clear(soldier);
        }

        Get<Igi2TerminalTask>(1300).Finish();
        foreach (int id in new[] { 124, 125, 126 })
        {
            Get<Igi2SwitchTask>(id).Press(0);
        }

        step(160);
        var objectives = player.ComputerObjectives!;
        Assert.Equal(6, objectives.Objectives.Count);
        Assert.All(objectives.Objectives.Take(5), objective => Assert.Equal(MissionObjectiveState.Complete, objective.State));
        Assert.Equal(roof.Position, objectives.Objectives[5].Position);
        Assert.Equal(roof.Position, Assert.Single(objectives.Objectives[5].Places));
        Assert.Contains(player.ComputerMapHighlights, mark => mark.Position == roof.Position);
        Assert.True(cell.IsActive);
        Assert.False(priboi.IsActive);

        Assert.True(player.TryPlace(roof.Position, 0));
        step(10);
        Assert.True(cell.IsActive);
        Clear(Get<Igi2HumanSoldierTask>(430));
        step(5);
        Assert.False(cell.IsActive);
        Assert.True(priboi.IsActive && priboi.IsSideKick);
        Assert.Equal(priboi.Position, objectives.Objectives[5].Position);
        Assert.Equal(priboi.Position, Assert.Single(objectives.Objectives[5].Places));

        step(2400);
        Assert.True(outcome() == true, $"Priboi at {priboi.Position}, mission outcome {outcome()}");
    }
}
