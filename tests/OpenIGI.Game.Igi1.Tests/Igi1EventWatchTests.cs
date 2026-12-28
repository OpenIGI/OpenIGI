using OpenIGI.Engine.Events;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Events;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Runtime;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

public sealed class Igi1EventWatchTests
{
    [Fact]
    public void The_watch_reports_changes_in_order_and_counts_a_regenerated_guard_again()
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        LevelTask level = (LevelTask)tree.New(null, types.Register<LevelTask>("Level"));
        TaskType soldier = types.Register<HumanSoldierTask>("HumanSoldier");
        HumanSoldierTask deadAtStart = (HumanSoldierTask)tree.New(level, soldier);
        deadAtStart.IsDead = true;
        HumanSoldierTask guard = (HumanSoldierTask)tree.New(level, soldier);
        guard.Team = 2;
        Assert.True(tree.TryBindId(21, guard));

        ScriptVarRegistry variables = new(new NativeRegistry());
        var objectives = (Igi1DefineComputerObjectiveTask)tree.New(level,
            types.Register<Igi1DefineComputerObjectiveTask>(Igi1DefineComputerObjectiveTask.TypeName));
        bool done = false;
        objectives.Text2 = "key";
        objectives.Complete2 = variables.BindInt(guard, "done", () => done ? 1 : 0, value => done = value != 0);
        MissionWorld mission = new()
        {
            LevelRoot = level,
            Objectives = new MissionObjectiveRuntime(level, variables, text => $"localized {text}"),
        };
        HumanHealth health = mission.PlayerLife.Health;
        health.ApplyDirect(0, 2f);
        GameEvents events = new();
        List<IGameEvent> heard = [];
        events.Subscribe((in PlayerDamaged e) => heard.Add(e));
        events.Subscribe((in PlayerKilled e) => heard.Add(e));
        events.Subscribe((in HumanKilled e) => heard.Add(e));
        events.Subscribe((in ObjectiveChanged e) => heard.Add(e));
        events.Subscribe((in LevelTicked e) => heard.Add(e));

        Igi1EventWatch watch = new(mission, events);
        mission.Objectives.Tick();
        watch.Observe();
        health.ApplyDirect(0, 3f);
        mission.IsPlayerDead = true;
        guard.IsDead = true;
        done = true;
        mission.Objectives.Tick();
        watch.Observe();
        watch.Observe();

        // The first listed objective is in the second authored row. The event names the list index.
        Assert.Equal<IGameEvent>(
            [
                new LevelTicked(1),
                new PlayerDamaged(3f, health.RemainingFraction),
                new PlayerKilled(),
                new HumanKilled(21, 2),
                new ObjectiveChanged(0, MissionObjectiveState.Complete, "localized key"),
                new LevelTicked(2),
                new LevelTicked(3),
            ],
            heard);

        heard.Clear();
        guard.IsDead = false;
        mission.IsPlayerDead = false;
        health.Reset();
        watch.Observe();
        guard.IsDead = true;
        health.ApplyDirect(0, 1f);
        watch.Observe();
        Assert.Equal<IGameEvent>(
            [new LevelTicked(4), new PlayerDamaged(1f, health.RemainingFraction), new HumanKilled(21, 2), new LevelTicked(5)],
            heard);
    }
}
