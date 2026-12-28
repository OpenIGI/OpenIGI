using OpenIGI.Scripting.Runtime;

namespace OpenIGI.Engine.Flow;

/// <summary>
/// The script surface of the flow state machine: one command and five constants.
/// </summary>
/// <remarks>
/// Registered by the original at <c>0x401FC0</c>, alongside the <c>Flow</c> task type itself. This is
/// how mission and menu scripts drive the game between states — <c>Flow_RequestEvent(FLOW_EVENT_GAME)</c>
/// and friends.
/// </remarks>
public sealed class FlowScriptCommands
{
    /// <summary>The script name of the state-request command.</summary>
    public const string RequestEvent = "Flow_RequestEvent";

    private readonly FlowTask _flow;

    /// <summary>Initializes a new instance of the <see cref="FlowScriptCommands"/> class.</summary>
    /// <param name="flow">The flow task requests are routed to.</param>
    /// <exception cref="ArgumentNullException"><paramref name="flow"/> is <see langword="null"/>.</exception>
    public FlowScriptCommands(FlowTask flow)
    {
        ArgumentNullException.ThrowIfNull(flow);
        _flow = flow;
    }

    /// <summary>Gets or sets the title's translation of numeric script requests into engine actions.</summary>
    /// <remarks>An unconfigured, standalone engine loop accepts the engine values directly.</remarks>
    public Func<int, FlowEvent>? DecodeEvent { get; set; }

    /// <summary>The script-visible names of the five flow events that have one, paired with their values.</summary>
    /// <remarks>
    /// Both games register only these five names. A script can still pass a number directly.
    /// </remarks>
    public static IReadOnlyList<KeyValuePair<string, FlowEvent>> Constants { get; } =
    [
        new("FLOW_EVENT_QUIT", FlowEvent.Quit),
        new("FLOW_EVENT_INTRO", FlowEvent.Intro),
        new("FLOW_EVENT_MAINMENU", FlowEvent.MainMenu),
        new("FLOW_EVENT_GAME", FlowEvent.Game),
        new("FLOW_EVENT_RESTART_GAME", FlowEvent.RestartGame),
    ];

    /// <summary>Registers the command and the constants in a script namespace.</summary>
    /// <param name="symbols">The namespace to register into.</param>
    /// <exception cref="ArgumentNullException"><paramref name="symbols"/> is <see langword="null"/>.</exception>
    public void Register(NativeRegistry symbols)
    {
        ArgumentNullException.ThrowIfNull(symbols);

        symbols.RegisterFunction(RequestEvent, OnRequestEvent, argumentCount: 1);

        foreach ((string name, FlowEvent value) in Constants)
        {
            symbols.RegisterConstant(name, (int)value);
        }
    }

    private QvmValue OnRequestEvent(QvmCallContext call)
    {
        int raw = call.ArgumentCount > 0 ? call.GetInt32(0) : 0;
        _flow.Request(DecodeEvent?.Invoke(raw) ?? (FlowEvent)raw);

        // Both retail callbacks report success immediately, before the next flow dispatch.
        // IGI 1 Flow_RequestEvent (0x402780), IGI 2 Flow_RequestEventCB.
        return QvmValue.FromInt32(1);
    }
}
