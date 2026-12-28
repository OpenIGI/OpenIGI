using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi2.Flow;
using OpenIGI.Game.Igi2.Interaction;
using OpenIGI.Game.Igi2.Multiplayer;
using OpenIGI.Game.Igi2.Scripting;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Saves;
using OpenIGI.Net;
using OpenIGI.Scripting.Runtime;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>One trigger clock, with the original games' different notification and script rules.</summary>
public sealed class AlarmSignalTests
{
    [Fact]
    public void A_disabled_control_shadows_the_previous_alarm_and_skips_both_expressions()
    {
        AlarmSignal signal = new() { Alarm = 1, Trigger = 1, LastTriggeredTick = 7 };
        Assert.False(signal.Advance(10, false, 0,
            static _ => throw new InvalidOperationException("The disabled trigger ran."),
            static _ => throw new InvalidOperationException("The disabled alarm ran.")));
        Assert.True(signal.WasOn);
        Assert.Equal(0, signal.Alarm);
        Assert.Equal(0, signal.Trigger);
        Assert.Equal(7, signal.LastTriggeredTick);
    }

    [Fact]
    public void The_first_game_repeats_alarm_on_while_the_sequel_reports_only_edges()
    {
        AiAlarmControlState first = new();
        Panel second = new();
        Assert.Equal(-10000, first.LastTriggeredTick);
        Assert.Equal(first.LastTriggeredTick, second.Alarm.TriggerLastTick);
        for (int tick = 0; tick < 4; tick++)
        {
            bool active = tick < 2;
            first.UpdateWithAlarmExpression(tick, disabled: false, enabled: true, active, () => first.IsTriggered);
            second.Trigger = active ? 1 : 0;
            second.Run();
            Assert.Equal(first.IsTriggered, second.Alarm.IsTrigger);
            Assert.Equal(first.LastTriggeredTick, second.Alarm.TriggerLastTick);
            Assert.Equal(first.WasOn, second.Alarm.IsLastAlarm);
            Assert.Equal(first.IsOn, second.Alarm.IsAlarm);
            Assert.Equal(tick switch { 0 or 1 => AiEvent.AlarmOn, 2 => AiEvent.AlarmOff, _ => (AiEvent?)null }, first.PendingEvent);
        }

        Assert.Equal([7, 8], second.Heard);
        Assert.Equal(1, second.Raised);
        Assert.Equal(1, first.LastTriggeredTick);
    }

    [Fact]
    public void Removing_power_clears_the_flags_without_a_sequel_alarm_off_event()
    {
        Panel panel = new() { Trigger = 1 };
        panel.Run();
        panel.Power = 0;
        panel.Run();
        Assert.True(panel.Alarm.IsLastAlarm);
        Assert.False(panel.Alarm.IsAlarm);
        Assert.False(panel.Alarm.IsTrigger);
        Assert.Equal(0, panel.Alarm.TriggerLastTick);
        Assert.Equal([7], panel.Heard);
    }

    [Fact]
    public void Saving_signed_bindings_does_not_change_live_values_and_loading_restores_the_boolean_layout()
    {
        Panel panel = new() { Trigger = 255 };
        panel.Run();
        panel.Run();
        string state = SaveScript.WriteState(panel.Alarm.WriteState);
        Assert.Equal(-1, panel.Read("isTrigger"));
        Assert.Equal(-1, panel.Read("isAlarm"));
        Panel restored = new();
        Assert.True(SaveScript.ReadState(state, restored.Alarm.ReadState));
        Assert.Equal(1, restored.Read("isTrigger"));
        Assert.Equal(1, restored.Read("isAlarm"));
        Assert.True(restored.Alarm.IsLastAlarm);
        Assert.Equal(1, restored.Alarm.TriggerLastTick);
        Assert.Equal(state, SaveScript.WriteState(restored.Alarm.WriteState));
    }

    [Fact]
    public void A_coop_client_receives_the_servers_signed_alarm_and_does_not_recompute_it_locally()
    {
        Panel server = new() { Trigger = 255 };
        Panel client = new();
        client.Level.MirrorsTaskState = true;
        ScriptVariableMirror outbound = new(server.Natives, Igi2LevelState.IsShared);
        ScriptVariableMirror inbound = new(client.Natives, Igi2LevelState.IsShared);
        for (int tick = 0; tick < 3; tick++)
        {
            server.Trigger = tick == 2 ? 0 : 255;
            server.Run();
            BitReader reader = new(outbound.Capture(tick));
            Assert.True(inbound.Apply(ref reader));
            client.Run();
            Assert.Equal(server.Read("isTrigger"), client.Read("isTrigger"));
            Assert.Equal(server.Read("isAlarm"), client.Read("isAlarm"));
            Assert.Equal(server.Alarm.TriggerLastTick, client.Alarm.TriggerLastTick);
        }
    }

    private sealed class Panel
    {
        private readonly ScriptVarRegistry _variables;

        public Panel()
        {
            TaskTypeRegistry types = new();
            TaskTree tree = new(types);
            _variables = new ScriptVarRegistry(Natives);
            Alarm = (Igi2AlarmControlTask)tree.New(tree.Root, types.Register<Igi2AlarmControlTask>(Igi2AlarmControlTask.TypeName));
            Assert.True(tree.TryBindId(8, Alarm));
            Assert.True(_variables.Export(Alarm));
            Natives.RegisterVariable("Power", new QvmIntegerVariable(() => Power, value => Power = value));
            Natives.RegisterVariable("Trip", new QvmIntegerVariable(() => Trigger, _ => { }));
            Alarm.ActiveScript = "Power";
            Alarm.TriggerScript = "Trip";
            Alarm.AlarmScript = "AlarmControl_8.isTrigger";
            Alarm.AiEvents = signal => Heard.Add(signal.Event);
            Alarm.AlarmRaised = () => Raised++;
            Level = new Igi2LevelRun(tree.Root, Natives, new Igi2ScriptFunctions());
        }

        public NativeRegistry Natives { get; } = new();
        public Igi2LevelRun Level { get; }
        public Igi2AlarmControlTask Alarm { get; }
        public List<int> Heard { get; } = [];
        public int Raised { get; private set; }
        public int Power { get; set; } = 1;
        public int Trigger { get; set; }

        public void Run()
        {
            Alarm.Run(Level);
            Level.EndHostedTick();
        }

        public int Read(string field)
        {
            Assert.True(_variables.TryRead("AlarmControl_8." + field, out QvmValue value));
            return value.ToInt32();
        }
    }
}
