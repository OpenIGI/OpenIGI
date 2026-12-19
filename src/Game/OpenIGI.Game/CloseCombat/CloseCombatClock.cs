namespace OpenIGI.Game.CloseCombat;

/// <summary>The phase a move is in.</summary>
public enum CloseCombatPhase
{
    /// <summary>The victim is being drawn into the attacker's hold, eased from where they stood to where the hold puts them.</summary>
    Align,

    /// <summary>The hold, from the grab until the victim goes limp.</summary>
    Hold,

    /// <summary>Letting go: the victim is put down, or handed straight to a drag.</summary>
    Release,

    /// <summary>Over.</summary>
    Done,
}

/// <summary>The moments a step of a move passed.</summary>
[Flags]
public enum CloseCombatMoments
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>The attacker has hold of the victim: the victim's own mind and movement stop.</summary>
    Grabbed = 1 << 0,

    /// <summary>The struggle is loud enough for others to hear.</summary>
    Noise = 1 << 1,

    /// <summary>The victim went limp: the outcome is theirs now.</summary>
    Limp = 1 << 2,

    /// <summary>The attacker has their own control back.</summary>
    Control = 1 << 3,

    /// <summary>The move is over.</summary>
    Finished = 1 << 4,
}

/// <summary>A move's clock: its phase and progress through it, and the moments each step passes.</summary>
/// <remarks>
/// <para>
/// Each phase runs a progress from 0 to 1 at <c>dt / length</c>. A moment fires on the first step past its fraction and
/// never again. The victim's frame is eased from where they stood into the hold over the align phase. Every moment fires
/// on exactly one step, however large the step, and in phase order.
/// </para>
/// <para>
/// The clock is plain state: a save or a co-op snapshot carries <see cref="Phase"/>, <see cref="Progress"/> and
/// <see cref="Presses"/>, and <see cref="Restore"/> puts them back. A restored clock does not fire the moments it is already past.
/// </para>
/// <para>
/// <b>The choke is counted in presses, not in time.</b> Its hold loops until the attacker has pressed the move's key
/// <see cref="ChokePresses"/> times, when the victim goes out. From <see cref="KillAllowedPresses"/> presses on, the
/// lethal finish may be asked for instead (<see cref="TryFinishLethally"/>).
/// </para>
/// </remarks>
public sealed class CloseCombatClock
{
    private bool _noiseFired;
    private bool _controlFired;

    /// <summary>Initializes a new instance of the <see cref="CloseCombatClock"/> class.</summary>
    /// <param name="move">The move.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="move"/> is <see cref="CloseCombatMove.None"/> or unknown.</exception>
    public CloseCombatClock(CloseCombatMove move)
    {
        Move = move;
        Timing = CloseCombatTiming.Of(move);
    }

    /// <summary>How many presses of the move's key put a choked victim out.</summary>
    public const int ChokePresses = 10;

    /// <summary>How many presses into a choke the lethal finish may first be asked for.</summary>
    public const int KillAllowedPresses = 5;

    /// <summary>Gets the move: a choke turns into a neck break when its lethal finish is asked for (<see cref="TryFinishLethally"/>).</summary>
    public CloseCombatMove Move { get; private set; }

    /// <summary>Gets the move's timing.</summary>
    public CloseCombatTiming Timing { get; private set; }

    /// <summary>Gets the phase.</summary>
    public CloseCombatPhase Phase { get; private set; }

    /// <summary>Gets how far through the phase the move is, 0 to 1.</summary>
    public float Progress { get; private set; }

    /// <summary>Gets whether the attacker has their own control back.</summary>
    public bool AttackerControls => _controlFired || Phase == CloseCombatPhase.Done;

    /// <summary>Gets how far the victim has been drawn into the hold, 0 to 1.</summary>
    public float AlignWeight => Phase == CloseCombatPhase.Align ? Progress : 1f;

    /// <summary>Gets how many times the move's key has been pressed during a choke's hold.</summary>
    public int Presses { get; private set; }

    /// <summary>Gets whether this move's hold is counted in presses: a choke's.</summary>
    public bool CountsPresses => Move == CloseCombatMove.Choke;

    /// <summary>Gets how far the presses have taken a choke, 0 to 1, as a prompt shows it: one press shows a step already.</summary>
    public float PressProgress => CountsPresses ? Math.Clamp((Presses + 1f) / ChokePresses, 0f, 1f) : 0f;

    /// <summary>Gets whether a choke has had enough presses for its lethal finish to be asked for.</summary>
    public bool KillAllowed => CountsPresses && Phase == CloseCombatPhase.Hold && Presses >= KillAllowedPresses;

    /// <summary>Advances the move.</summary>
    /// <param name="seconds">The step, in seconds.</param>
    /// <returns>The moments the step passed.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="seconds"/> is negative or not finite.</exception>
    public CloseCombatMoments Advance(float seconds)
    {
        if (!float.IsFinite(seconds) || seconds < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "A step is a finite, non-negative time.");
        }

        CloseCombatMoments moments = CloseCombatMoments.None;
        float left = seconds;
        while (Phase != CloseCombatPhase.Done)
        {
            float length = LengthOf(Phase);
            float need = (1f - Progress) * length;
            float take = Math.Min(left, need);
            // Repeated 30 Hz steps can leave a fraction of a microsecond on an
            // exact frame boundary. Carrying it forward delays the cue a whole tick.
            Progress = length <= 0f || take >= need || (take > 0f && need - take < 1e-6f)
                ? 1f : Math.Min(1f, Progress + (take / length));
            left -= take;

            moments |= Within(Phase);
            if (Progress < 1f)
            {
                break;
            }

            // A choke's hold loops until the presses put the victim out: its clip plays round again.
            if (HoldsOn())
            {
                Progress = 0f;
                if (left <= 0f || LengthOf(Phase) <= 0f)
                {
                    break;
                }

                continue;
            }

            moments |= Enter(Phase + 1);
        }

        return moments;
    }

    /// <summary>Counts a press of the move's key during a choke's hold.</summary>
    /// <returns>Whether it was counted: only during a choke's hold, before the victim is out.</returns>
    /// <remarks>The press that reaches <see cref="ChokePresses"/> puts the victim out: the hold ends on the next step.</remarks>
    public bool Press()
    {
        if (!CountsPresses || Phase != CloseCombatPhase.Hold || Presses >= ChokePresses)
        {
            return false;
        }

        Presses++;
        return true;
    }

    /// <summary>Ends a choke's hold now with the lethal finish, the neck broken instead of putting the victim out.</summary>
    /// <returns>Whether it was taken: only during a choke's hold, once <see cref="KillAllowed"/>.</returns>
    /// <remarks>The hold is a loop the victim is held in until either the presses put them out or the attacker breaks the neck.</remarks>
    public bool TryFinishLethally()
    {
        if (!KillAllowed)
        {
            return false;
        }

        Move = CloseCombatMove.NeckSnap;
        Timing = Timing with { ReleaseSeconds = CloseCombatTiming.Of(CloseCombatMove.NeckSnap).ReleaseSeconds };
        _noiseFired = true;
        Progress = 1f;
        return true;
    }

    /// <summary>Puts a saved or replicated clock back.</summary>
    /// <param name="phase">The phase.</param>
    /// <param name="progress">How far through it, 0 to 1.</param>
    /// <param name="presses">How many times a choke's key had been pressed.</param>
    public void Restore(CloseCombatPhase phase, float progress, int presses = 0)
    {
        Phase = phase;
        Progress = Math.Clamp(progress, 0f, 1f);
        Presses = Math.Clamp(presses, 0, ChokePresses);
        _noiseFired = phase > CloseCombatPhase.Hold || (phase == CloseCombatPhase.Hold && Progress >= Timing.NoiseFraction);
        _controlFired = phase > CloseCombatPhase.Release || (phase == CloseCombatPhase.Release && Progress >= Timing.ControlFraction);
    }

    // Whether the hold goes round again rather than ending: a choke's, until the presses have put the victim out.
    private bool HoldsOn() => CountsPresses && Phase == CloseCombatPhase.Hold && Presses < ChokePresses;

    private float LengthOf(CloseCombatPhase phase) => phase switch
    {
        CloseCombatPhase.Align => Timing.AlignSeconds,
        CloseCombatPhase.Hold => Timing.HoldSeconds,
        CloseCombatPhase.Release => Timing.ReleaseSeconds,
        _ => 0f,
    };

    private CloseCombatMoments Within(CloseCombatPhase phase)
    {
        if (phase == CloseCombatPhase.Hold && !_noiseFired && Progress >= Timing.NoiseFraction)
        {
            _noiseFired = true;
            return CloseCombatMoments.Noise;
        }

        if (phase == CloseCombatPhase.Release && !_controlFired && Progress >= Timing.ControlFraction)
        {
            _controlFired = true;
            return CloseCombatMoments.Control;
        }

        return CloseCombatMoments.None;
    }

    private CloseCombatMoments Enter(CloseCombatPhase phase)
    {
        Phase = phase;
        Progress = 0f;
        return phase switch
        {
            CloseCombatPhase.Hold => CloseCombatMoments.Grabbed | Within(phase),
            CloseCombatPhase.Release => CloseCombatMoments.Limp | Within(phase),
            _ => CloseCombatMoments.Finished | (_controlFired ? CloseCombatMoments.None : Mark()),
        };
    }

    private CloseCombatMoments Mark()
    {
        _controlFired = true;
        return CloseCombatMoments.Control;
    }
}
