using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.World;

/// <summary>The level's reference light and the hour at which play opens.</summary>
/// <param name="Reference">The sun used to calculate the daily arc, including for a level authored at night.</param>
/// <param name="OpeningHour">The opening hour in the absence of an explicit player choice.</param>
public readonly record struct MissionSun(DirectionalLightSettings Reference, float OpeningHour)
{
    /// <summary>Hours in one day. The level format uses 24 for midnight and 0 for an unset reference.</summary>
    public const float HoursPerDay = 24f;

    /// <summary>The first mission's noon light, used when a level has no directional light.</summary>
    public static readonly DirectionalLightSettings Fallback = new(
        DirectionalLightSettings.DirectionFrom(0.5236f, -4.92183f),
        new Vector3f(1.0f, 0.96f, 0.88f),
        new Vector3f(0.27f, 0.29f, 0.33f),
        Beta: 0.5236f,
        Gamma: -4.92183f,
        TimeOfDay: 12f,
        Intensity: 18f,
        AffectsTerrain: true,
        AffectsObjects: true);

    /// <summary>Resolves the opening and the reference direction from the title's authored lighting.</summary>
    /// <param name="authored">The level's directional light, if any.</param>
    /// <param name="night">Whether the title reads the original direction as the moon's.</param>
    /// <param name="openingHour">An optional mission-specific opening, in hours.</param>
    /// <returns>The bound sun.</returns>
    public static MissionSun Bind(DirectionalLightSettings? authored, bool night, float openingHour = -1f)
    {
        DirectionalLightSettings sun = authored ?? Fallback;
        if (night)
        {
            sun = AtNight(sun);
        }

        return new MissionSun(sun, StartHour(sun, openingHour));
    }

    /// <summary>Uses the opposite side of the daily arc for an authored night.</summary>
    /// <param name="authored">The level's original light.</param>
    /// <param name="referenceHour">Its hour on the arc.</param>
    /// <returns>The corresponding sun.</returns>
    public static DirectionalLightSettings AtNight(DirectionalLightSettings authored, float referenceHour = HoursPerDay) =>
        authored with { Direction = -authored.Direction, TimeOfDay = referenceHour };

    /// <summary>Resolves a requested hour, including midnight, ahead of the level's own hour.</summary>
    /// <param name="authored">The reference sun.</param>
    /// <param name="requested">The chosen hour, or a negative number for the authored time.</param>
    /// <returns>The hour, falling back to noon when the level specifies none.</returns>
    public static float StartHour(DirectionalLightSettings? authored, float requested) =>
        requested >= 0f ? requested : authored is { TimeOfDay: > 0f and <= HoursPerDay } sun ? sun.TimeOfDay : 12f;

    /// <summary>Wraps the clock at midnight.</summary>
    /// <param name="hours">Any hour.</param>
    /// <returns>An hour in the range [0, 24).</returns>
    public static float Wrap(float hours) => hours - (MathF.Floor(hours / HoursPerDay) * HoursPerDay);

    /// <summary>Converts sun height to a night fraction shared by guards and the sky.</summary>
    /// <param name="height">The sine of the sun's elevation.</param>
    /// <returns>Zero by day through one in full darkness.</returns>
    public static float Nightfall(float height) => 1f - Smoothstep(-0.35f, 0.10f, height);

    /// <summary>The sun's direction at the current hour and re-orientation, under the horizon included.</summary>
    /// <param name="authored">The level's sun, read at its authored hour.</param>
    /// <param name="hours">The hour in the mission.</param>
    /// <param name="rotation">Additional rotation about each axis, in radians. A simulation uses zero.</param>
    /// <param name="reference">Receives the authored sun's own direction, normalised.</param>
    public static Vector3f DirectionAt(DirectionalLightSettings authored, float hours, Vector3f rotation, out Vector3f reference)
    {
        // The authored sun decomposed into the arc's reference -- its elevation above the horizon and its
        // compass bearing, at its own hour. World Z is up. Direction points towards the sun.
        Vector3f d = authored.Direction;
        float length = d.Length;
        if (length > 1e-5f)
        {
            d /= length;
        }

        float referenceElevation = SimMathF.Asin(Math.Clamp(d.Z, -1f, 1f));
        float referenceAzimuth = SimMathF.Atan2(d.Y, d.X);
        float referenceHour = authored.TimeOfDay is > 0f and <= 24f ? authored.TimeOfDay : 12f;

        // Elevation follows a sine over the day, peaking at noon and dipping below the horizon at night,
        // scaled so that at the authored hour it lands back on the authored elevation. The bearing drifts a
        // full turn over the day, so at the authored hour it too returns to the authored value.
        float referencePhase = ((referenceHour - 6f) / 12f) * MathF.PI;
        float referenceSine = SimMathF.Sin(referencePhase);
        float peakElevation = MathF.Abs(referenceSine) > 0.05f
            ? referenceElevation / referenceSine
            : referenceElevation;
        peakElevation = Math.Clamp(peakElevation, 0.15f, 1.5533f);

        float phase = ((hours - 6f) / 12f) * MathF.PI;
        float height = SimMathF.Sin(phase);
        // A low moon authored at midnight says nothing about the height of the noon sun.
        // Keep the entire night arc and ease towards at least 35 degrees by day. The
        // correction vanishes with zero slope at both horizons.
        if (referenceSine < 0f && height > 0f)
        {
            peakElevation += MathF.Max(0f, (35f * MathF.PI / 180f) - peakElevation) * Smoothstep(0f, 0.35f, height);
        }

        float elevation = peakElevation * height;
        float azimuth = referenceAzimuth + (((hours - referenceHour) / HoursPerDay) * MathF.Tau);

        float cosElevation = SimMathF.Cos(elevation);
        Vector3f arc = new(
            cosElevation * SimMathF.Cos(azimuth),
            cosElevation * SimMathF.Sin(azimuth),
            SimMathF.Sin(elevation));

        // The player's re-orientation of the whole arc, around the three world axes.
        Vector3f direction = (Matrix3f.RotationZ(rotation.Z) * Matrix3f.RotationY(rotation.Y) * Matrix3f.RotationX(rotation.X))
            .Transform(arc);

        float directionLength = direction.Length;
        direction = directionLength > 1e-5f ? direction / directionLength : Vector3f.UnitZ;

        reference = d;
        return direction;
    }

    private static float Smoothstep(float edge0, float edge1, float x)
    {
        float t = Math.Clamp((x - edge0) / (edge1 - edge0), 0f, 1f);
        return t * t * (3f - (2f * t));
    }
}
