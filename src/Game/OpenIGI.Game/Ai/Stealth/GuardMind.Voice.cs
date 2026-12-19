namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// What a guard calls out in his fight: that an enemy is found, the first he sees of them, and that he sees them again after
/// losing them a while. Whether he is heard is the base's (<see cref="BarkGovernor"/>). <b>Not retail.</b>
/// </content>
public sealed partial class GuardMind
{
    // The last tick of this fight he saw whom he fights, or -1 while he has not yet.
    private int _sawFoeTick = -1;

    /// <summary>Gets what he last called out, or <see langword="null"/> while he has called nothing.</summary>
    public Bark? LastBark { get; private set; }

    /// <summary>Gets the tick he last called out on, or -1.</summary>
    public int LastBarkTick { get; private set; } = -1;

    // He sees whom he fights. The first he sees of them in this fight, he calls that they are found; seeing them again after
    // longer out of his sight than a moment, he calls that.
    private void CallOutSighting(int tick)
    {
        Bark? call = _sawFoeTick < 0 ? Bark.Detected
            : tick - _sawFoeTick > Tuning.SeenAgainTicks ? Bark.SeenAgain
            : null;
        _sawFoeTick = tick;

        // An enemy he keeps to himself yet is called out when that call falls due, not at first sight.
        if (call is { } bark && !(bark == Bark.Detected && KeepsItToHimself))
        {
            Call(bark, tick);
        }
    }

    // Calls something out, if the base's talk leaves room for it.
    private void Call(Bark bark, int tick)
    {
        if (_director.Barks.Ask(bark, tick))
        {
            LastBark = bark;
            LastBarkTick = tick;
            _agent.Say(bark);
        }
    }
}
