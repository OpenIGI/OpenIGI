using OpenIGI.Engine.Events;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Events;
using OpenIGI.Game.Igi2.Ai;
using OpenIGI.Game.Igi2.Collision;
using OpenIGI.Game.Igi2.Computer;
using OpenIGI.Game.Igi2.Flow;
using OpenIGI.Game.Igi2.Interaction;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Scripting;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Runtime;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

public sealed class Igi2EventWatchTests
{
    [Fact]
    public void Stand_ins_alarms_and_the_eighth_row_are_reported_before_the_tick()
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        NativeRegistry natives = new();
        ScriptVarRegistry variables = new(natives);
        GameTask alarm = tree.New(tree.Root, types.Register<Igi2AlarmControlTask>(Igi2AlarmControlTask.TypeName));
        Assert.True(tree.TryBindId(8, alarm));
        Assert.True(variables.Export(alarm));
        var soldier = (Igi2HumanSoldierTask)tree.New(tree.Root, types.Register<Igi2HumanSoldierTask>(Igi2HumanSoldierTask.TypeName));
        Assert.True(tree.TryBindId(23, soldier));
        HumanSoldierTask soldierBody = new();
        soldier.StandIn = soldierBody;
        soldier.Team = 4;

        Igi2TitlePlayer player = Player();
        HumanPlayerTask playerBody = new();
        player.StoodFor = new Igi2HumanPlayerTask { StandIn = playerBody };
        player.Human.Damage.MaxDamage = 8f;
        player.Human.Damage.Damage = 2f;
        player.Computer = new Igi2Computer();
        Igi2LevelRun level = new(tree.Root, natives, new Igi2ScriptFunctions());
        var objectives = (Igi2DefineComputerObjectiveTask)tree.New(tree.Root,
            types.Register<Igi2DefineComputerObjectiveTask>(Igi2DefineComputerObjectiveTask.TypeName));
        objectives.Computer = player.Computer;
        objectives.Text8 = "goal";
        objectives.Complete8 = "AlarmControl_8.isAlarm";
        objectives.Failed8 = "AlarmControl_8.isAlarm";

        GameEvents events = new();
        List<IGameEvent> heard = [];
        events.Subscribe((in PlayerDamaged e) => heard.Add(e));
        events.Subscribe((in PlayerKilled e) => heard.Add(e));
        events.Subscribe((in HumanKilled e) => heard.Add(e));
        events.Subscribe((in AlarmChanged e) => heard.Add(e));
        events.Subscribe((in ObjectiveChanged e) => heard.Add(e));
        events.Subscribe((in LevelTicked e) => heard.Add(e));

        Igi2EventWatch watch = new(player, tree.Root, events);
        objectives.Run(level);
        watch.Observe();
        playerBody.IsDead = true;
        soldierBody.IsDead = true;
        player.Human.Damage.Damage = 10f;
        Assert.True(variables.TryWrite("AlarmControl_8.isAlarm", QvmValue.FromInt32(1)));
        objectives.Run(level);
        watch.Observe();
        watch.Observe();

        Assert.Equal<IGameEvent>(
            [
                new LevelTicked(1),
                new PlayerDamaged(8f, 0f),
                new PlayerKilled(),
                new HumanKilled(23, 4),
                new AlarmChanged(true),
                new ObjectiveChanged(7, MissionObjectiveState.Failed, "goal"),
                new LevelTicked(2),
                new LevelTicked(3),
            ],
            heard);

        heard.Clear();
        Assert.True(variables.TryWrite("AlarmControl_8.isAlarm", QvmValue.Zero));
        objectives.Run(level);
        watch.Observe();
        Assert.Equal<IGameEvent>(
            [new AlarmChanged(false), new ObjectiveChanged(7, MissionObjectiveState.Incomplete, "goal"), new LevelTicked(4)],
            heard);
    }

    [Fact]
    public void A_late_listener_sees_only_new_damage_and_the_absolute_tick()
    {
        Igi2TitlePlayer player = Player();
        player.Human.Damage.MaxDamage = 10f;
        GameEvents events = new();
        Igi2EventWatch watch = new(player, new TaskTree(new TaskTypeRegistry()).Root, events);
        player.Human.Damage.Damage = 1f;
        watch.Observe();

        List<IGameEvent> heard = [];
        events.Subscribe((in PlayerDamaged e) => heard.Add(e));
        events.Subscribe((in LevelTicked e) => heard.Add(e));
        player.Human.Damage.Damage = 5f;
        watch.Observe();
        Assert.Equal<IGameEvent>([new PlayerDamaged(4f, 0.5f), new LevelTicked(2)], heard);
    }

    private static Igi2TitlePlayer Player() => Igi2TitlePlayer.Spawn(new Igi2CollisionWorld([], null),
        Igi2HumanPlayerGeneral.Unset with { MaxDamageScale = 1f }, default, 0.3f, Game.Ai.AiDifficulty.Normal);
}
