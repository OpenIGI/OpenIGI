namespace OpenIGI.Game.Ai.Stealth;

/// <summary>How a target a guard fires at is exposed to him, beyond how far off he is: what the wait before the guard's rounds can hit goes by.</summary>
/// <param name="Speed">How fast the target moves over the ground, in metres a second.</param>
/// <param name="HeadingOff">How far the way he moves is off the line from him to the guard, in degrees: nought straight at the guard.</param>
/// <param name="Covered">The share of his body hidden from the guard, nought to one.</param>
/// <param name="Attackers">How many guards fight him; nought counts as one.</param>
public readonly record struct TargetExposure(float Speed, float HeadingOff, float Covered, int Attackers);

/// <summary>
/// How long a guard's rounds cannot hit a target who has come into his sight: a wait, shorter the easier the shot and longer the
/// harder, and never outside its bounds. He fires all the while; his rounds go wide. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// The wait is <see cref="BaseSeconds"/> times a factor for each of: how far off the target is; how fast he moves and whether at
/// the guard or across him; how much of him is hidden; and how many fight him. A factor under one shortens it. The product is
/// held between <see cref="LeastSeconds"/> and <see cref="MostSeconds"/>.
/// </remarks>
public sealed class HitDelay
{
    // How far off, in metres, against the factor: half the wait at arm's length, and the whole of it from ten metres.
    private readonly (float At, float Factor)[] _byDistance = [(0f, 0.5f), (5f, 0.75f), (10f, 1f), (15f, 1.5f), (20f, 2f), (25f, 2.5f)];

    // The share of him hidden, against the factor.
    private readonly (float At, float Factor)[] _byCover = [(0f, 1f), (0.3f, 1.5f), (0.6f, 2f)];

    // How many fight him, against the factor: the more, the sooner each can hit.
    private readonly (float At, float Factor)[] _byAttackers = [(1f, 1f), (2f, 0.9f), (3f, 0.8f), (4f, 0.7f)];

    /// <summary>Gets the standard waits.</summary>
    public static HitDelay Standard { get; } = new();

    /// <summary>Gets the wait before any factor: 1.5 s.</summary>
    public float BaseSeconds { get; init; } = 1.5f;

    /// <summary>Gets the least the wait may be: 0.1 s.</summary>
    public float LeastSeconds { get; init; } = 0.1f;

    /// <summary>Gets the most the wait may be: 1.5 s.</summary>
    public float MostSeconds { get; init; } = 1.5f;

    /// <summary>Gets the speed at which a target's movement counts in full: 2 m a second.</summary>
    public float FullSpeed { get; init; } = 2f;

    /// <summary>Gets how far off the line to the guard a target's way must be to count as across him: 60 degrees.</summary>
    public float AcrossDegrees { get; init; } = 60f;

    /// <summary>Gets the factor for a target coming straight at the guard at <see cref="FullSpeed"/>: half the wait.</summary>
    public float TowardFactor { get; init; } = 0.5f;

    /// <summary>Gets the factor for a target moving across the guard, or from him, at <see cref="FullSpeed"/>: twice the wait.</summary>
    public float AcrossFactor { get; init; } = 2f;

    /// <summary>Gets the most ticks the wait may be.</summary>
    public int MostTicks => (int)MathF.Round(MostSeconds * StealthTuning.TicksPerSecond);

    /// <summary>Gets the factor for how far off the target is.</summary>
    /// <param name="distance">How far, in world units.</param>
    /// <returns>The factor.</returns>
    public float ForDistance(double distance) => Along(_byDistance, (float)(Math.Max(0.0, distance) / StealthTuning.Metre));

    /// <summary>Gets the factor for how the target moves: none standing still, and at speed less for coming at the guard, more for going across him.</summary>
    /// <param name="speed">How fast, in metres a second.</param>
    /// <param name="headingOff">How far his way is off the line to the guard, in degrees.</param>
    /// <returns>The factor.</returns>
    public float ForMovement(float speed, float headingOff)
    {
        float moving = Math.Clamp(speed / FullSpeed, 0f, 1f);
        float across = Math.Clamp(MathF.Abs(headingOff) / AcrossDegrees, 0f, 1f);
        float atSpeed = TowardFactor + ((AcrossFactor - TowardFactor) * across);
        return 1f + ((atSpeed - 1f) * moving);
    }

    /// <summary>Gets the factor for how much of the target is hidden.</summary>
    /// <param name="covered">The share hidden, nought to one.</param>
    /// <returns>The factor.</returns>
    public float ForCover(float covered) => Along(_byCover, covered);

    /// <summary>Gets the factor for how many fight the target.</summary>
    /// <param name="attackers">How many.</param>
    /// <returns>The factor.</returns>
    public float ForAttackers(int attackers) => Along(_byAttackers, attackers);

    /// <summary>Gets how long a guard's rounds cannot hit a target from when he comes into sight.</summary>
    /// <param name="distance">How far off he is, in world units.</param>
    /// <param name="exposure">How he is exposed.</param>
    /// <returns>The wait, in seconds.</returns>
    public float Seconds(double distance, in TargetExposure exposure)
    {
        float factor = ForDistance(distance)
            * ForMovement(exposure.Speed, exposure.HeadingOff)
            * ForCover(exposure.Covered)
            * ForAttackers(exposure.Attackers);
        return Math.Clamp(BaseSeconds * factor, LeastSeconds, MostSeconds);
    }

    /// <summary>Gets <see cref="Seconds"/> in ticks.</summary>
    /// <param name="distance">How far off he is, in world units.</param>
    /// <param name="exposure">How he is exposed.</param>
    /// <returns>The wait, in ticks.</returns>
    public int Ticks(double distance, in TargetExposure exposure) =>
        (int)MathF.Round(Seconds(distance, exposure) * StealthTuning.TicksPerSecond);

    // The factor at a place along rows set down from least to most: a straight line between the two rows about it, and the
    // end row's beyond either end.
    private static float Along((float At, float Factor)[] rows, float at)
    {
        if (at <= rows[0].At)
        {
            return rows[0].Factor;
        }

        for (int i = 1; i < rows.Length; i++)
        {
            if (at <= rows[i].At)
            {
                float share = (at - rows[i - 1].At) / (rows[i].At - rows[i - 1].At);
                return rows[i - 1].Factor + ((rows[i].Factor - rows[i - 1].Factor) * share);
            }
        }

        return rows[^1].Factor;
    }
}
