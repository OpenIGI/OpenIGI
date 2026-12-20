using OpenIGI.Core.Titles;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Events;
using OpenIGI.Game.Flow;
using OpenIGI.Game.Igi2.Ai;
using OpenIGI.Game.Igi2.Ai.Runtime;
using OpenIGI.Game.Igi2.Computer;
using OpenIGI.Game.Igi2.Interaction;
using OpenIGI.Game.Igi2.Pickups;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Host;
using OpenIGI.Input;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Parity.Tests;

/// <summary>Mission 9's map and the handoff from the prisoner in the cell to the running sidekick.</summary>
[Collection(ParityGroup.Name)]
public sealed class Igi2PrisonEscapeTests
{
    [RequiresTitleDataFact("igi2")]
    public void The_last_objective_leads_to_the_roof_then_follows_Priboi_to_the_truck()
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        GameHost host = ParityHost.Create(GameDataSource.Igi2, GameTitle.Igi2, 22, device, 100000, arguments: ["-nosave"]);
        PlayerCheatCVars.CheatsEnabled.Override(true);
        PlayerCheatCVars.InfiniteHealth.Override(true);
        PlayerCheatCVars.Unseen.Override(true);
        try
        {
            host.Start();
            bool? outcome = null;
            host.EventsForTesting!.Subscribe((in MissionEnded ended) => outcome ??= ended.Completed);
            host.ScriptedViewInput = new InputState();
            void Step(int ticks)
            {
                for (int i = 0; i < ticks && outcome is null; i++)
                {
                    Assert.True(host.Step());
                }
            }

            for (int i = 0; i < 20000 && host.TitlePlayerForTesting is not Igi2TitlePlayer { Level: not null }; i++)
            {
                Step(1);
            }

            Igi2TitlePlayer player = Assert.IsType<Igi2TitlePlayer>(host.TitlePlayerForTesting);
            Step(90);
            var tasks = player.LevelTasks().ToLookup(t => t.Id);
            T Get<T>(int id) where T : GameTask => tasks[id].OfType<T>().Single();
            var cell = Get<ConditionalContainerTask>(3900);
            var roof = Get<AreaActivateTask>(1204);
            var priboi = Get<Igi2HumanSoldierTask>(431).Body!;
            var equipment = Get<Igi2GenericPickupTask>(160);
            Assert.True(player.TryPlace(Get<AreaActivateTask>(1205).Position, 0));
            Step(15);
            equipment.Offer(equipment.Position);
            Step(10);
            Assert.True(player.TryPlace(Get<AreaActivateTask>(1057).Position, 0));
            Step(15);

            var computer = player.Computer!;
            computer.StartupMode = Igi2ComputerMenu.Map;
            computer.Open();
            Step(10);
            Assert.True(player.IsMapShown);
            var marks = player.ComputerMapMarks();
            Assert.Contains(marks, mark => mark.Name == "h_5");
            Assert.Contains(marks, mark => mark.Name == "h_6");
            computer.Close();
            Step(5);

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

            Step(160);
            var objectives = player.ComputerObjectives!;
            Assert.Equal(6, objectives.Objectives.Count);
            Assert.All(objectives.Objectives.Take(5), objective => Assert.Equal(MissionObjectiveState.Complete, objective.State));
            Assert.Equal(roof.Position, objectives.Objectives[5].Position);
            Assert.Equal(roof.Position, Assert.Single(objectives.Objectives[5].Places));
            Assert.Contains(player.ComputerMapHighlights, mark => mark.Position == roof.Position);
            Assert.True(cell.IsActive);
            Assert.False(priboi.IsActive);

            Assert.True(player.TryPlace(roof.Position, 0));
            Step(10);
            Assert.True(cell.IsActive);
            Clear(Get<Igi2HumanSoldierTask>(430));
            Step(5);
            Assert.False(cell.IsActive);
            Assert.True(priboi.IsActive && priboi.IsSideKick);
            Assert.Equal(priboi.Position, objectives.Objectives[5].Position);
            Assert.Equal(priboi.Position, Assert.Single(objectives.Objectives[5].Places));

            Step(2400);
            Assert.True(outcome == true, $"Priboi at {priboi.Position}, mission outcome {outcome}");
        }
        finally
        {
            host.Stop();
            Core.Configuration.CVarRegistry.Default.ResetAll();
        }
    }
}
