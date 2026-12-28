namespace OpenIGI.Game.Animation.Ik;

/// <summary>
/// Every number the body's IK runs on, in one place.
/// </summary>
public static class IkTuning
{
    /// <summary>Duration of one step of the body and its feet in the simulation, in seconds.</summary>
    public const float TickSeconds = 1f / 30f;

    /// <summary>The share of a limb's full length the two-bone solve stretches it to at most.</summary>
    public const float ReachShare = 0.99f;

    /// <summary>The share of a leg's reach the softening starts at, putting a foot on the ground.</summary>
    public const float LegSoften = 0.97f;

    /// <summary>How long the IK takes to fade fully in or out, in seconds; the fade is linear.</summary>
    public const float FadeSeconds = 0.2f;

    /// <summary>How far the hips may drop to let a leg reach lower ground, in metres.</summary>
    public const float MostHipDrop = 0.35f;

    /// <summary>How quickly the hips and the feet follow the ground: the time constant of their easing, in seconds.</summary>
    public const float GroundEaseSeconds = 0.06f;

    /// <summary>How far a foot is tipped to lie along sloping ground at most, in radians (30°).</summary>
    public const float MostAnkleTilt = 0.5235988f;

    /// <summary>The flattest ground a foot is put on: the least upward part of its normal.</summary>
    public const float SteepestGround = 0.5f;

    /// <summary>How far above a foot its ground is looked for, in metres.</summary>
    public const float ProbeAbove = 0.5f;

    /// <summary>How far below a foot its ground is looked for, in metres.</summary>
    public const float ProbeBelow = 0.75f;

    /// <summary>How far from the player the ground under each of a body's feet is found, in metres; past it they stand on its own.</summary>
    public const float FarthestBody = 40f;

    /// <summary>How quickly a drawn body catches up with its facing: the time constant of its easing, in seconds.</summary>
    public const float TurnEaseSeconds = 0.15f;

    /// <summary>How fast a drawn body turns after its facing at most, in radians a second (270°).</summary>
    public const float MostTurnSpeed = 4.712389f;

    /// <summary>How near its facing a drawn body counts as come round, in radians (0.6°).</summary>
    public const float SettledTurn = 0.01f;

    /// <summary>
    /// How near its facing the hips of a body turning on the spot in a manner of its own count as come round, in radians (3°): what
    /// is left is its upper body's.
    /// </summary>
    public const float TurnDone = 0.05235988f;

    /// <summary>How far a head turns ahead of a trunk still coming round, in radians (60°).</summary>
    public const float MostHeadCarry = 1.047198f;

    /// <summary>A body going faster than this over the ground is on the move, in metres a second: its hips follow its facing.</summary>
    public const float MovingSpeed = 0.5f;

    /// <summary>A body that has gone faster than this in a tick was put somewhere else, not carried there, in metres a second.</summary>
    public const float CarriedSpeed = 15f;

    /// <summary>How long a body's lean into a change of speed lasts: the time constant it gets used to its speed with, in seconds.</summary>
    public const float LeanSeconds = 0.3f;

    /// <summary>How quickly a lean comes on: the time constant of its easing, in seconds.</summary>
    public const float LeanEaseSeconds = 0.1f;

    /// <summary>How far a body leans into a start at most, in radians (12°).</summary>
    public const float MostLean = 0.2094395f;

    /// <summary>The share of a lean into a start that a body is set back by on a stop.</summary>
    public const float StopLeanShare = 0.5f;

    /// <summary>A lean smaller than this is none, in radians.</summary>
    public const float SettledLean = 0.002f;

    /// <summary>How far a turning body's trunk leads its hips at most, in radians (40°).</summary>
    public const float MostTrunkLead = 0.6981317f;

    /// <summary>A foot slower than this, over the ground or on the body, plants, in metres a second.</summary>
    public const float PlantSpeed = 0.6f;

    /// <summary>A foot higher than this over its ground does not plant, in metres.</summary>
    public const float PlantHeight = 0.12f;

    /// <summary>How far a planted foot is left behind where the clip has it before it steps, in metres.</summary>
    public const float StepReach = 0.12f;

    /// <summary>How far a planted foot is left turned from the body's facing before it steps, in radians (35°).</summary>
    public const float StepTurn = 0.6108652f;

    /// <summary>How long a foot's step takes, lifted, carried and set down, in seconds.</summary>
    public const float StepSeconds = 0.22f;

    /// <summary>How high a foot is lifted at the middle of its step, in metres.</summary>
    public const float StepHeight = 0.08f;

    /// <summary>
    /// How far a planted foot is left behind where the clip has it before it steps even while the other foot is stepping, in
    /// metres.
    /// </summary>
    public const float UnplantReach = 0.35f;

    /// <summary>
    /// How far a planted foot is held turned from the body's facing at most, in radians (45°): turned further while it waits for the
    /// other foot to finish its step, it pivots where it stands.
    /// </summary>
    public const float UnplantTurn = 0.7853982f;

    /// <summary>
    /// How near the clip's foot a foot the clip took over must have come back, as a share of <see cref="UnplantReach"/> and of
    /// <see cref="UnplantTurn"/>, before it plants again.
    /// </summary>
    public const float ReplantShare = 0.35f;

    /// <summary>How long a foot the clip took over takes to come back to the clip's, in seconds.</summary>
    public const float ReleaseSeconds = 0.15f;

    /// <summary>
    /// The shares of a head turn each joint of the trunk takes, lower spine to neck; the head takes the rest, so the whole turn is
    /// always reached.
    /// </summary>
    public static ReadOnlySpan<float> LookShares => [0.1f, 0.15f, 0.3f];

    /// <summary>The most each joint of <see cref="LookShares"/> turns, softly, in radians (10°, 15°, 30°).</summary>
    public static ReadOnlySpan<float> LookLimits => [0.1745329f, 0.2617994f, 0.5235988f];

    /// <summary>
    /// The shares of what the trunk carries of a look each joint of <see cref="LookShares"/> takes: the lower spine and the chest,
    /// none of it the neck.
    /// </summary>
    public static ReadOnlySpan<float> TrunkLookShares => [0.4f, 0.6f, 0f];

    /// <summary>The share of a nod the neck takes; the head takes the rest.</summary>
    public const float NeckNodShare = 0.4f;

    /// <summary>How fast a look nobody asks for any longer is let go, in radians a second (100°).</summary>
    public const float LookSettleSpeed = 1.745329f;

    /// <summary>How long a gun takes to come up to the shoulder over the body's own clip, in seconds.</summary>
    public const float GunRaiseSeconds = 0.35f;

    /// <summary>How long it takes to be let down again, in seconds.</summary>
    public const float GunLowerSeconds = 0.45f;
}
