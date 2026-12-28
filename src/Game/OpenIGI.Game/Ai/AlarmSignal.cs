using OpenIGI.Game.Saves;

namespace OpenIGI.Game.Ai;

/// <summary>
/// The script state shared by <c>AlarmControl_Run</c> and <c>AlarmControl_RunHandler</c>. A trigger can
/// update the clock before the alarm expression reads it. Each game decides how to notify its guards.
/// </summary>
public sealed class AlarmSignal : IExchangedState
{
    /// <summary>The value exported as <c>isTrigger</c>. Some scripts read the signed result as an integer.</summary>
    public int Trigger { get; set; }

    /// <summary>The value exported as <c>isAlarm</c>.</summary>
    public int Alarm { get; set; }

    /// <summary>Whether the alarm sounded at the start of this tick.</summary>
    public bool WasOn { get; private set; }

    /// <summary>The last tick with a live trigger, or the original games' sentinel before the first trigger.</summary>
    public int LastTriggeredTick { get; set; } = -10000;

    /// <summary>Runs both expressions against the same live script bindings, in their original order.</summary>
    /// <typeparam name="TContext">The caller's evaluation context.</typeparam>
    /// <param name="tick">The current level tick.</param>
    /// <param name="active">Whether the terminal is powered and intact.</param>
    /// <param name="context">State supplied to the expression readers without creating a closure per tick.</param>
    /// <param name="trigger">Reads the trigger, returning null to keep its existing value.</param>
    /// <param name="alarm">Reads the alarm, returning null to keep its existing value.</param>
    /// <returns>False if the terminal was inactive and both flags were cleared without evaluating the scripts.</returns>
    public bool Advance<TContext>(int tick, bool active, TContext context, Func<TContext, int?> trigger, Func<TContext, int?> alarm)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(alarm);
        WasOn = Alarm != 0;
        if (!active)
        {
            Trigger = 0;
            Alarm = 0;
            return false;
        }

        Trigger = trigger(context) ?? Trigger;
        if (Trigger != 0)
        {
            LastTriggeredTick = tick;
        }

        Alarm = alarm(context) ?? Alarm;
        return true;
    }

    /// <inheritdoc/>
    public void Exchange(StateExchange exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        // The save layout stores three booleans. Writing it must leave live signed script values intact.
        bool trigger = exchange.Bool(Trigger != 0);
        bool alarm = exchange.Bool(Alarm != 0);
        WasOn = exchange.Bool(WasOn);
        LastTriggeredTick = exchange.Int(LastTriggeredTick);
        if (exchange.IsReading)
        {
            Trigger = trigger ? 1 : 0;
            Alarm = alarm ? 1 : 0;
        }
    }
}
