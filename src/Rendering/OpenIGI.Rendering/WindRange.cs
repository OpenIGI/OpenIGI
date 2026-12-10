namespace OpenIGI.Rendering;

/// <summary>The range a weather's wind wanders over: where it settles, how far it gusts, how it turns.</summary>
/// <remarks>
/// <para>
/// One description for every kind of falling weather. The storm and the blizzard tune it very
/// differently — rain leans a few degrees in a breeze, a blizzard drives snow sideways in a gale — but
/// the air is the same thing in both, wandered by the same code, so it is described once.
/// </para>
/// <para>
/// Z is up in this world, so the compass angle turns in the XY plane and the updraft is the Z component.
/// </para>
/// </remarks>
/// <param name="MeanMetresPerSecond">The lateral speed the wind settles around.</param>
/// <param name="GustMetresPerSecond">
/// How far either side of the mean it gusts. Signed and weighted towards the middle: the wander is drawn
/// from a triangular distribution about the mean, so it crosses back through calm and only visits the
/// extremes.
/// </param>
/// <param name="DirectionDegrees">The compass direction it blows towards on average.</param>
/// <param name="SwingDegrees">How far either side of that direction it wanders.</param>
/// <param name="VariationSeconds">How often it picks a new speed and heading to ease towards.</param>
/// <param name="UpdraftMetresPerSecond">Vertical wind; positive lifts.</param>
public readonly record struct WindRange(
    float MeanMetresPerSecond,
    float GustMetresPerSecond,
    float DirectionDegrees,
    float SwingDegrees,
    float VariationSeconds,
    float UpdraftMetresPerSecond)
{
    /// <summary>Returns a given wind as a world-space velocity in metres per second.</summary>
    /// <param name="speed">The lateral speed, in metres per second.</param>
    /// <param name="degrees">The compass direction it blows towards.</param>
    /// <returns>The wind velocity, with this range's updraft as its Z.</returns>
    public (float X, float Y, float Z) Velocity(float speed, float degrees)
    {
        float radians = degrees * (MathF.PI / 180f);
        return (MathF.Cos(radians) * speed, MathF.Sin(radians) * speed, UpdraftMetresPerSecond);
    }
}
