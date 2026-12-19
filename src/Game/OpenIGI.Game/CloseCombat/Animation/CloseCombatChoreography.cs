namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>Which stretch of which contact sheet each phase of each move plays.</summary>
/// <param name="Sheet">The sheet's name.</param>
/// <param name="From">Where in the sheet the phase starts, 0 to 1.</param>
/// <param name="To">Where it ends.</param>
/// <param name="Loops">Whether the phase loops its stretch rather than playing it once.</param>
/// <param name="ContactAt">
/// The sheet time the victim's neck is held at the attacker's hands: the victim is moved so it is, the way the move draws its victim
/// into the hold rather than leaving them where the take had them.
/// </param>
/// <param name="RampIn">Whether that pull is eased in from the stretch's start to <paramref name="ContactAt"/>, rather than held throughout.</param>
/// <param name="By">Which of the attacker's hands meets which of the victim's landmarks at <paramref name="ContactAt"/>.</param>
public readonly record struct ContactSegment(
    string Sheet,
    float From,
    float To,
    bool Loops = false,
    float ContactAt = 0f,
    bool RampIn = false,
    ContactGrip By = ContactGrip.HandsToNeck)
{
    /// <summary>Gets how much of the pull into contact applies at a sheet time, 0 to 1.</summary>
    /// <param name="time">The sheet time.</param>
    /// <returns>The share.</returns>
    public float Pull(float time)
    {
        if (!RampIn || ContactAt <= From)
        {
            return 1f;
        }

        float t = Math.Clamp((time - From) / (ContactAt - From), 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    /// <summary>Gets the sheet time for a moment of the phase.</summary>
    /// <param name="progress">How far through the phase, 0 to 1.</param>
    /// <param name="loopSeconds">For a looping phase, how many of its own lengths have passed, which its stretch repeats over.</param>
    /// <returns>The sheet time.</returns>
    public float At(float progress, float loopSeconds = 1f)
    {
        float t = Loops ? (progress * loopSeconds) % 1f : progress;
        return From + ((To - From) * Math.Clamp(t, 0f, 1f));
    }
}

/// <summary>How the attacker holds the victim at a move's moment of contact.</summary>
public enum ContactGrip
{
    /// <summary>Both hands at the neck: an arm across the throat, or a wire.</summary>
    HandsToNeck,

    /// <summary>The left hand on the head: held still for a blow.</summary>
    LeftHandToHead,

}

/// <summary>Each move's phases as stretches of the contact sheets, and the clip id each phase's attacker clip is given.</summary>
/// <remarks>
/// A choke takes the victim down to the ground over its pull-in, holds them in the loop, and lets go in the end clip, or breaks the
/// neck in the snap. The garrote's one long take is spread over its three phases at the moment the victim goes limp. The knockout
/// plays its own continuous animation across the three phases.
/// </remarks>
public static class CloseCombatChoreography
{
    /// <summary>The game's own take of the knockout, among its built-in motion.</summary>
    public const string KnockOutTake = "knockout";

    /// <summary>Last frame index of the built-in take, used to map normalized time to the authored poses.</summary>
    public const float KnockOutLastFrame = 105f;

    /// <summary>Checks whether a clip change continues one paired take without a cut or a cross-fade.</summary>
    /// <param name="previous">The previous attacker clip.</param>
    /// <param name="next">The next attacker clip.</param>
    /// <returns>Whether these are consecutive sections of the same take.</returns>
    public static bool ContinuesTake(int previous, int next) =>
        previous == next - 1 && next > FirstClipId && (next - FirstClipId) % 3 != 0
        && IsPairedTake((CloseCombatMove)(1 + ((next - FirstClipId) / 3)));

    /// <summary>Gets whether both bodies sample one continuous take on the move clock.</summary>
    /// <param name="move">The move.</param>
    /// <returns>Whether the two sides share a clock and root displacement.</returns>
    public static bool IsPairedTake(CloseCombatMove move) => move == CloseCombatMove.KnockOut || move.IsGarrote();

    /// <summary>The first clip id the moves' attacker clips are given, clear of every retail set's own.</summary>
    public const int FirstClipId = 910;

    /// <summary>Gets the stretch a phase of a move plays.</summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase.</param>
    /// <returns>The stretch.</returns>
    public static ContactSegment Segment(CloseCombatMove move, CloseCombatPhase phase) => (move, phase) switch
    {
        (CloseCombatMove.Choke or CloseCombatMove.NeckSnap, CloseCombatPhase.Align) => new("choke_start", 0f, 1f, ContactAt: 1f, RampIn: true),
        (CloseCombatMove.Choke or CloseCombatMove.NeckSnap, CloseCombatPhase.Hold) => new("choke_loop", 0f, 1f, Loops: true),
        (CloseCombatMove.Choke, _) => new("choke_end_pacify", 0f, 1f),
        (CloseCombatMove.NeckSnap, _) => new("choke_finish_snap", 0f, 1f),

        // The take in three stretches at its own marks: the pull-in, the hold to the kill point, and the lost struggle played out
        // after it.
        (CloseCombatMove.Garrote or CloseCombatMove.GarroteLunge, _) => GarroteSegment(GarroteTake.Of(move), phase),

        // Consecutive stretches of one take. Frame 39 is the apex, 44 the contact and 53 the collapse.
        (CloseCombatMove.KnockOut, CloseCombatPhase.Align) => KnockOutSegment(12f, 39f),
        (CloseCombatMove.KnockOut, CloseCombatPhase.Hold) => KnockOutSegment(39f, 53f),
        (CloseCombatMove.KnockOut, _) => KnockOutSegment(53f, KnockOutLastFrame),
        _ => throw new ArgumentOutOfRangeException(nameof(move), move, "Not a move."),
    };

    private static ContactSegment KnockOutSegment(float from, float to) =>
        new(KnockOutTake, from / KnockOutLastFrame, to / KnockOutLastFrame, ContactAt: 44f / KnockOutLastFrame);

    /// <summary>Gets the length a phase of a move lasts, in seconds.</summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase.</param>
    /// <returns>The length.</returns>
    public static float Seconds(CloseCombatMove move, CloseCombatPhase phase)
    {
        CloseCombatTiming timing = CloseCombatTiming.Of(move);
        return phase switch
        {
            CloseCombatPhase.Align => timing.AlignSeconds,
            CloseCombatPhase.Hold => timing.HoldSeconds,
            _ => timing.ReleaseSeconds,
        };
    }

    /// <summary>Gets the id of the attacker's clip for a phase of a move.</summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase: <see cref="CloseCombatPhase.Align"/>, <see cref="CloseCombatPhase.Hold"/> or <see cref="CloseCombatPhase.Release"/>.</param>
    /// <returns>The id.</returns>
    public static int ClipId(CloseCombatMove move, CloseCombatPhase phase) =>
        FirstClipId + (((int)move - 1) * 3) + Math.Min((int)phase, 2);

    /// <summary>The first clip id the moves' victim clips are given.</summary>
    public const int FirstVictimClipId = 960;

    /// <summary>Gets the id of the victim's clip for a phase of a move.</summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase.</param>
    /// <returns>The id.</returns>
    public static int VictimClipId(CloseCombatMove move, CloseCombatPhase phase) =>
        FirstVictimClipId + (((int)move - 1) * 3) + Math.Min((int)phase, 2);

    /// <summary>
    /// Gets the id of the victim's rest clip for a move: its pose as the move lets it go, held, which its death plays so the body
    /// lies where the move laid it rather than falling again from its feet.
    /// </summary>
    /// <param name="move">The move.</param>
    /// <returns>The id.</returns>
    public static int VictimRestClipId(CloseCombatMove move) => 985 + (int)move;

    /// <summary>The first clip id the body drag's clips are given: taking hold, dragging, letting go.</summary>
    public const int FirstDragClipId = 940;

    /// <summary>The clip id standing still with a body in hand is given.</summary>
    public const int DragHoldingClipId = 952;

    // The take standing still with a body in hand plays, when the motion has it; without it the walk's first step is held.
    private const string DragHoldingTake = "drag_idle";
    private const string DragWalkTake = "drag_backwards";

    /// <summary>The clip id the finisher's side of a coup de grâce is built under.</summary>
    public const int CoupDeGraceClipId = 943;

    /// <summary>Gets the coup de grâce's clip: its id, its stretch of sheet and its length.</summary>
    public static (int Id, ContactSegment Segment, float Seconds) CoupDeGrace =>
        (CoupDeGraceClipId, new(CloseCombat.CoupDeGrace.Take, 0f, 1f), CloseCombat.CoupDeGrace.Seconds);

    /// <summary>Gets the drag clip for a stage of a drag.</summary>
    /// <param name="stage">The stage.</param>
    /// <returns>The clip's id, its stretch and its length in seconds.</returns>
    public static (int Id, ContactSegment Segment, float Seconds) Drag(BodyDragStage stage) => stage switch
    {
        BodyDragStage.PickUp => (FirstDragClipId, new("drag_start", 0f, 1f), BodyDrag.PickUpSeconds),
        BodyDragStage.Dragging => (FirstDragClipId + 1, new(DragWalkTake, 0f, 1f, Loops: true), 1.6f),
        BodyDragStage.Holding => DragHolding(),
        _ => (FirstDragClipId + 2, new("drag_end", 0f, 1f), BodyDrag.PutDownSeconds),
    };

    private static (int Id, ContactSegment Segment, float Seconds) DragHolding() =>
        MotionLibrary.Current is { } motion && motion.TryGet(DragHoldingTake, out MotionTake? take)
            ? (DragHoldingClipId, new(DragHoldingTake, 0f, 1f, Loops: true), take.Duration)
            : (DragHoldingClipId, new(DragWalkTake, 0f, 0f, Loops: true), 1.6f);

    /// <summary>Gets whether a clip is the attacker's side of a phase of a garrote move, close by or lunged: the wire is in its hands.</summary>
    /// <param name="clip">The clip id.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsGarroteClip(int clip) =>
        (clip >= ClipId(CloseCombatMove.Garrote, CloseCombatPhase.Align) && clip <= ClipId(CloseCombatMove.Garrote, CloseCombatPhase.Release))
        || (clip >= ClipId(CloseCombatMove.GarroteLunge, CloseCombatPhase.Align) && clip <= ClipId(CloseCombatMove.GarroteLunge, CloseCombatPhase.Release));

    private static ContactSegment GarroteSegment(GarroteTake take, CloseCombatPhase phase)
    {
        float grip = take.GripFraction * take.End;
        float settle = take.KillFraction * take.End;
        return phase switch
        {
            CloseCombatPhase.Align => new(take.Name, 0f, grip, ContactAt: grip, RampIn: true),
            CloseCombatPhase.Hold => new(take.Name, grip, settle, ContactAt: grip),
            _ => new(take.Name, settle, take.End, ContactAt: grip),
        };
    }

    /// <summary>Gets every move and phase that has an attacker clip.</summary>
    public static IEnumerable<(CloseCombatMove Move, CloseCombatPhase Phase)> All()
    {
        foreach (CloseCombatMove move in Enum.GetValues<CloseCombatMove>())
        {
            if (move == CloseCombatMove.None)
            {
                continue;
            }

            yield return (move, CloseCombatPhase.Align);
            yield return (move, CloseCombatPhase.Hold);
            yield return (move, CloseCombatPhase.Release);
        }
    }
}
