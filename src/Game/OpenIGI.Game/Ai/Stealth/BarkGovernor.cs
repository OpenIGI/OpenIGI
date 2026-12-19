namespace OpenIGI.Game.Ai.Stealth;

/// <summary>What a guard calls out.</summary>
public enum Bark
{
    /// <summary>An enemy is found: the first he sees of them in his fight.</summary>
    Detected,

    /// <summary>An enemy he had lost sight of in his fight is in his sight again.</summary>
    SeenAgain,
}

/// <summary>
/// Keeps a base's guards from talking over one another. One voice at a time: no call within a second of the last, whoever made
/// it. And each kind keeps its own gap from the last of its kind: ten seconds between calls that an enemy is found, two between
/// calls made in the fight. A call that may not be made is dropped, not kept for later. <b>Not retail.</b>
/// </summary>
public sealed class BarkGovernor
{
    private readonly StealthTuning _tuning;
    private readonly int[] _last = new int[Enum.GetValues<Bark>().Length];
    private int _lastAny;

    /// <summary>Initializes a new instance of the <see cref="BarkGovernor"/> class.</summary>
    /// <param name="tuning">The numbers the base's guards play by.</param>
    public BarkGovernor(StealthTuning tuning)
    {
        _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        Reset();
    }

    /// <summary>Gets the least ticks between two calls of a kind.</summary>
    /// <param name="bark">The call.</param>
    /// <returns>The gap.</returns>
    public int GapTicks(Bark bark) => bark == Bark.Detected ? _tuning.DetectionBarkGapTicks : _tuning.FightBarkGapTicks;

    /// <summary>Gets whether a call may be made at a tick.</summary>
    /// <param name="bark">The call.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether it may.</returns>
    public bool MayBeSaid(Bark bark, int tick) =>
        Since(_lastAny, tick) >= _tuning.BarkLeastGapTicks && Since(_last[(int)bark], tick) >= GapTicks(bark);

    /// <summary>Asks to make a call at a tick, and takes the base's voice for it if it may be made.</summary>
    /// <param name="bark">The call.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether he may make it.</returns>
    public bool Ask(Bark bark, int tick)
    {
        if (!MayBeSaid(bark, tick))
        {
            return false;
        }

        _last[(int)bark] = tick;
        _lastAny = tick;
        return true;
    }

    /// <summary>Forgets every call made.</summary>
    public void Reset()
    {
        Array.Fill(_last, -1);
        _lastAny = -1;
    }

    // The ticks since a call, or as good as for ever when there was none, or none before this tick.
    private static int Since(int last, int tick) => last < 0 || tick < last ? int.MaxValue : tick - last;
}
