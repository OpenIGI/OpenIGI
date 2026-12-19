namespace OpenIGI.Game.Ai.Stealth;

/// <summary>How whoever a guard looks at stands or moves, as it tells on how long he takes to make them out. <b>Not retail.</b></summary>
public enum TargetStance
{
    /// <summary>Upright, still or walking.</summary>
    Standing,

    /// <summary>Crouched.</summary>
    Crouched,

    /// <summary>Running.</summary>
    Running,
}

/// <summary>The frame of mind a guard watches in, as it tells on how long he takes to make someone out. <b>Not retail.</b></summary>
public enum SightState
{
    /// <summary>Nothing has happened, or nothing worse than something to look into.</summary>
    Calm,

    /// <summary>He is in a fight.</summary>
    Fighting,

    /// <summary>He searches after a fight.</summary>
    AfterFight,
}

/// <summary>How long a guard takes to be sure of someone he keeps in sight: right by him, and at the far edge of where he can make them out.</summary>
/// <param name="Near">The time right by him, in seconds.</param>
/// <param name="Far">The time at the far edge, in seconds.</param>
public readonly record struct DetectTime(float Near, float Far)
{
    /// <summary>Gets the time at a share of the way out.</summary>
    /// <param name="share">How far out, nought (by him) to one (the far edge).</param>
    /// <returns>The time, in seconds.</returns>
    public float At(float share) => Near + ((Far - Near) * Math.Clamp(share, 0f, 1f));

    /// <summary>The time part of the way from this one to another.</summary>
    /// <param name="other">The other.</param>
    /// <param name="share">How far toward it, nought to one.</param>
    /// <returns>The time between.</returns>
    public DetectTime Toward(DetectTime other, float share) =>
        new(Near + ((other.Near - Near) * share), Far + ((other.Far - Far) * share));
}

/// <summary>
/// How long a guard takes to be sure of someone in his sight, by where in his view they are, how they stand or move, and the
/// frame of mind he watches in. <b>Not retail</b>: Project I.G.I.'s guards see a human or do not.
/// </summary>
/// <remarks>
/// Three places in his view: straight ahead (his long primary cone), off to the side (his wide secondary cone, the slower the
/// farther round), and close by, where he senses them almost at once whichever cone they are in.
/// </remarks>
public sealed class DetectionTimes
{
    // The angles off straight ahead the side times are given at, in radians: 30, 60 and 90 degrees.
    private static readonly float[] SideAngles = [0.5235988f, 1.047198f, 1.570796f];

    // Straight ahead, by frame of mind then stance.
    private readonly DetectTime[][] _ahead =
    [
        [new(0.1f, 2.5f), new(0.1f, 3.5f), new(0.1f, 2.0f)],
        [new(0.1f, 1.0f), new(0.1f, 2.0f), new(0.1f, 0.5f)],
        [new(0.1f, 2.0f), new(0.1f, 3.0f), new(0.5f, 1.0f)],
    ];

    // Off to the side, by frame of mind, then stance, then angle.
    private readonly DetectTime[][][] _aside =
    [
        [
            [new(0.5f, 3.0f), new(0.5f, 3.2f), new(0.5f, 3.5f)],
            [new(0.5f, 4.0f), new(0.5f, 4.75f), new(1.0f, 5.5f)],
            [new(0.5f, 1.0f), new(0.5f, 2.0f), new(0.5f, 2.5f)],
        ],
        [
            [new(0.5f, 0.5f), new(0.5f, 1.0f), new(1.0f, 1.5f)],
            [new(0.5f, 0.5f), new(0.5f, 1.0f), new(1.0f, 1.5f)],
            [new(0.5f, 0.5f), new(0.5f, 1.0f), new(0.5f, 1.0f)],
        ],
        [
            [new(0.5f, 4.0f), new(0.5f, 4.75f), new(0.5f, 5.5f)],
            [new(0.5f, 4.0f), new(0.5f, 4.75f), new(1.0f, 5.5f)],
            [new(0.5f, 2.0f), new(0.5f, 3.0f), new(0.5f, 1.5f)],
        ],
    ];

    // Close by, by frame of mind then stance. After a fight he senses as he does calm.
    private readonly DetectTime[][] _close =
    [
        [new(0.1f, 0.48f), new(0.1f, 0.66f), new(0.1f, 0.33f)],
        [new(0.1f, 0.21f), new(0.1f, 0.21f), new(0.1f, 0.21f)],
        [new(0.1f, 0.48f), new(0.1f, 0.66f), new(0.1f, 0.33f)],
    ];

    /// <summary>Gets the times the game plays by.</summary>
    public static DetectionTimes Standard { get; } = new();

    /// <summary>Gets how long he takes with someone straight ahead of him.</summary>
    /// <param name="stance">How they stand or move.</param>
    /// <param name="state">The frame of mind he watches in.</param>
    /// <returns>The time, by him and at the far edge.</returns>
    public DetectTime StraightAhead(TargetStance stance, SightState state) => _ahead[(int)state][(int)stance];

    /// <summary>Gets how long he takes with someone off to his side: longer the farther round they are.</summary>
    /// <param name="stance">How they stand or move.</param>
    /// <param name="state">The frame of mind he watches in.</param>
    /// <param name="bearing">How far off straight ahead they are, radians.</param>
    /// <returns>The time, by him and at the far edge.</returns>
    public DetectTime ToTheSide(TargetStance stance, SightState state, float bearing)
    {
        DetectTime[] row = _aside[(int)state][(int)stance];
        float off = MathF.Abs(bearing);
        if (off <= SideAngles[0])
        {
            return row[0];
        }

        for (int i = 1; i < SideAngles.Length; i++)
        {
            if (off <= SideAngles[i])
            {
                return row[i - 1].Toward(row[i], (off - SideAngles[i - 1]) / (SideAngles[i] - SideAngles[i - 1]));
            }
        }

        return row[^1];
    }

    /// <summary>Gets how long he takes with someone close by him.</summary>
    /// <param name="stance">How they stand or move.</param>
    /// <param name="state">The frame of mind he watches in.</param>
    /// <returns>The time, right by him and at the edge of close by.</returns>
    public DetectTime CloseBy(TargetStance stance, SightState state) => _close[(int)state][(int)stance];
}
