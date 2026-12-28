using OpenIGI.Engine.Tasks;
using OpenIGI.Scripting.Runtime;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>All authored <c>AlarmControl</c> tasks in one mission.</summary>
/// <remarks>
/// Each control evaluates its two level expressions in task-update order and exports the three exact
/// retail script fields: <c>isTrigger</c>, <c>isAlarm</c> and <c>nTriggerLastTick</c>. This is deliberately
/// separate from a guard's alert latch; the guard script queries the referenced control before deciding
/// whether to claim and run to its alarm trigger.
/// </remarks>
public sealed partial class AiAlarmControlRegistry
{
    private sealed record Entry(
        DeclaredTask Task,
        AiAlarmControlState State,
        string TriggerExpression,
        string AlarmExpression,
        string OnExpression,
        Func<bool> IsExploded);

    private readonly Dictionary<int, Entry> _controls = [];
    private readonly Dictionary<int, int[]> _switches = [];
    private readonly LevelExpressionRuntime _expressions;
    private readonly bool _legacyAlarmControl = Igi1GameplayCVars.LegacyAlarmControl.Value;
    private Func<int>? _tick;
    private Action<int>? _ticked;

    private AiAlarmControlRegistry(LevelExpressionRuntime expressions) => _expressions = expressions;

    /// <summary>Gets each control's task with what a save game keeps of it.</summary>
    public IEnumerable<KeyValuePair<GameTask, OpenIGI.Game.Saves.ISavedState>> SavedStates =>
        _controls.Values.Select(static entry => new KeyValuePair<GameTask, OpenIGI.Game.Saves.ISavedState>(entry.Task, entry.State));

    /// <summary>Gets the number of controls collected from the task tree.</summary>
    public int Count => _controls.Count;

    /// <summary>Builds and exports every <c>AlarmControl</c> below <paramref name="root"/>.</summary>
    public static AiAlarmControlRegistry Build(GameTask root, ScriptVarRegistry variables, LevelExpressionRuntime? expressions = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(variables);

        AiAlarmControlRegistry registry = new(expressions ?? new LevelExpressionRuntime(variables));
        registry.Collect(root, variables);
        return registry;
    }

    /// <summary>Advances all controls by one fixed tick.</summary>
    public void Tick(int tick)
    {
        foreach (Entry entry in _controls.Values)
        {
            Tick(entry, tick);
        }
    }

    /// <summary>Puts every control into the level's update walk, each where the tree places it.</summary>
    /// <param name="walker">The level walk.</param>
    /// <param name="tick">Reads the tick a control stamps when it triggers.</param>
    /// <param name="ticked">Runs after a control has updated.</param>
    /// <remarks>
    /// The control's update (<c>0x4408A0</c>) runs its base type's update -- the walk of its children -- first,
    /// then latches the previous alarm and evaluates its two expressions.
    /// </remarks>
    public void AttachTo(LevelUpdateWalker walker, Func<int> tick, Action<int>? ticked = null)
    {
        ArgumentNullException.ThrowIfNull(walker);
        ArgumentNullException.ThrowIfNull(tick);
        foreach (Entry entry in _controls.Values)
        {
            _ = OpenIGI.Game.Level.LevelTaskClass.TryAs(entry.Task, walker, out Igi1AlarmControlTask? _);
        }

        _tick = tick;
        _ticked = ticked;
    }

    /// <summary>A control's own update, where the level's walk reaches its task (<c>0x4408A0</c>), after its children.</summary>
    /// <param name="control">The control's task.</param>
    /// <remarks>Until the walk is attached the controls are stepped by <see cref="Tick(int)"/>.</remarks>
    internal void RunFromWalk(Igi1AlarmControlTask control)
    {
        if (_tick is not null && _controls.TryGetValue(control.Id, out Entry? entry) && ReferenceEquals(entry.Task, control))
        {
            Tick(entry, _tick());
            _ticked?.Invoke(control.Id);
        }
    }

    private void Tick(Entry entry, int tick)
    {
        // AlarmControl is a Terminal (0x440710 registers it under word_53C680), and its update (0x4408A0) runs the
        // terminal's first: isOn (+576) is the On expression -- or stays on when there is none -- and is forced off
        // once the panel has exploded (+400). Exploded or off, the control raises nothing: Generator_99.isOn powers
        // the alarms of missions 5 and 7, and !Terminal_94.isHacked those of mission 9.
        bool exploded = entry.IsExploded();
        bool on = !exploded && _expressions.EvaluateCondition(entry.OnExpression, emptyValue: true, entry.Task);
        if (!on && _legacyAlarmControl)
        {
            // Old recordings evaluated this expression even on a disabled terminal, then ignored the result.
            _ = Read(entry.Task, entry.TriggerExpression);
        }

        entry.State.Signal.Advance(tick, on, (Registry: this, Entry: entry),
            static c => c.Registry.Read(c.Entry.Task, c.Entry.TriggerExpression),
            static c => c.Registry.Read(c.Entry.Task, c.Entry.AlarmExpression));
    }

    private int? Read(DeclaredTask task, string expression) =>
        string.IsNullOrWhiteSpace(expression) ? null : _expressions.EvaluateCondition(expression, emptyValue: false, task) ? 1 : 0;

    /// <summary>
    /// Gets the switches a control's trigger names (<c>Switch_N.isLastPressed</c>): the level's alarm buttons, any of which a press
    /// sets it off by. For a guard of the modern mind whose script names no alarm trigger of his own to run to. <b>Not retail.</b>
    /// </summary>
    /// <param name="id">The control's task id.</param>
    /// <returns>The switches' task ids, in the order the trigger names them; none for a control the level does not have.</returns>
    public IReadOnlyList<int> SwitchesOf(int id)
    {
        if (_switches.TryGetValue(id, out int[]? known))
        {
            return known;
        }

        int[] found = _controls.TryGetValue(id, out Entry? entry)
            ? [.. SwitchPress().Matches(entry.TriggerExpression).Select(static m => int.Parse(m.Groups[1].ValueSpan, System.Globalization.CultureInfo.InvariantCulture)).Distinct()]
            : [];
        _switches[id] = found;
        return found;
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"Switch_(\d+)\.isLastPressed")]
    private static partial System.Text.RegularExpressions.Regex SwitchPress();

    /// <summary>Gets whether a task id names a control that is sounding now.</summary>
    public bool IsOn(int id) => _controls.TryGetValue(id, out Entry? entry) && entry.State.IsOn;

    /// <summary>Gets whether any control at all is sounding now — the mission-wide alarm state.</summary>
    public bool AnyOn
    {
        get
        {
            foreach (Entry entry in _controls.Values)
            {
                if (entry.State.IsOn)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Gets a control's state for diagnostics and event delivery.</summary>
    public bool TryGet(int id, out AiAlarmControlState? state)
    {
        if (_controls.TryGetValue(id, out Entry? entry))
        {
            state = entry.State;
            return true;
        }

        state = null;
        return false;
    }

    private void Collect(GameTask task, ScriptVarRegistry variables)
    {
        if (task is Igi1AlarmControlTask declared && task.Id != GameTask.NoId)
        {
            AiAlarmControlState state = new();
            if (_legacyAlarmControl)
            {
                state.Signal.LastTriggeredTick = 0;
            }

            string explodedSymbol = $"{declared.Name}.isExploded";
            Entry entry = new(
                declared,
                state,
                declared.TriggerExpression,
                declared.AlarmExpression,
                declared.OnExpression,
                () => variables.TryRead(explodedSymbol, out QvmValue blown) && blown.ToInt32() != 0);
            _controls[task.Id] = entry;
            declared.Alarms = this;

            // AlarmControl_RegisterScriptSymbolsHandler exports exactly these three names. They are
            // live aliases and the expressions may refer back to the control's previous isAlarm value.
            variables.BindBool(task, "isTrigger", () => state.IsTriggered, _ => { });
            variables.BindBool(task, "isAlarm", () => state.IsOn, _ => { });
            variables.BindInt(task, "nTriggerLastTick", () => state.LastTriggeredTick, _ => { });
        }

        foreach (GameTask child in task.Children)
        {
            Collect(child, variables);
        }
    }

}
