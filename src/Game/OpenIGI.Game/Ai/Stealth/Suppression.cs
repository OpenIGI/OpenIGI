namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// A guard kept down by fire: the rounds lately past his head counted, and how long enough of them keep him so. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// <see cref="StealthTuning.SuppressedByRounds"/> rounds past him within <see cref="StealthTuning.SuppressedCountTicks"/> keep him
/// down for <see cref="StealthTuning.SuppressedTicks"/> from the last of them; the count then starts afresh, so as many again
/// keep him down again. Rounds in one tick count as one: a shotgun's blast is one shot, and a round the game tells him of
/// twice is still one round.
/// </remarks>
public sealed class Suppression
{
    private const int Never = -1_000_000;

    private readonly StealthTuning _tuning;
    private readonly int[] _rounds;
    private int _count;
    private int _next;
    private int _lastRound = Never;
    private int _until = Never;

    /// <summary>Initializes a new instance of the <see cref="Suppression"/> class.</summary>
    /// <param name="tuning">The tuning.</param>
    public Suppression(StealthTuning tuning)
    {
        _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        _rounds = new int[Math.Max(1, tuning.SuppressedByRounds)];
    }

    /// <summary>Gets the tick fire last put him down; long ago for never.</summary>
    public int Since { get; private set; } = Never;

    /// <summary>Gets whether fire keeps him down at a tick.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether it does.</returns>
    public bool Active(int tick) => tick < _until;

    /// <summary>Counts a round past his head.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether that round put him down: it was the last of enough of them, close enough together.</returns>
    public bool RoundPast(int tick)
    {
        if (tick == _lastRound)
        {
            return false;
        }

        _lastRound = tick;
        _rounds[_next] = tick;
        _next = (_next + 1) % _rounds.Length;
        _count = Math.Min(_count + 1, _rounds.Length);

        // Once the ring is full, the slot to be written next holds the oldest round counted.
        if (_count < _rounds.Length || tick - _rounds[_next] >= _tuning.SuppressedCountTicks)
        {
            return false;
        }

        _count = 0;
        Since = tick;
        _until = tick + _tuning.SuppressedTicks;
        return true;
    }

    /// <summary>Forgets the rounds counted and lets him up.</summary>
    public void Clear()
    {
        _count = 0;
        _lastRound = Never;
        _until = Never;
        Since = Never;
    }
}
