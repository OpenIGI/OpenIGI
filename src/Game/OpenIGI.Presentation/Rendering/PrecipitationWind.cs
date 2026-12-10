using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>The wind a weather is blowing at this instant: a wander inside its <see cref="WindRange"/>.</summary>
/// <remarks>
/// <para>
/// A target inside the range, eased towards, and replaced before it is reached. What that gives is
/// weather whose lean is never quite the same twice and never changes abruptly either — the two things a
/// single fixed wind speed cannot do. A step change would be worse than no wind at all: the whole column
/// shears in one frame, which reads as the camera being knocked rather than as air.
/// </para>
/// <para>
/// The easing is per second and independent of the target, so an unusually large change takes
/// proportionally longer rather than snapping — and the hold before the next target is itself
/// randomised, so the wind has no period for the eye to lock onto.
/// </para>
/// <para>
/// <b>It draws from its owner's stream.</b> The random source is handed in rather than owned, so a
/// weather that has always drawn its wind and its drops from one stream goes on drawing them in the same
/// order.
/// </para>
/// </remarks>
internal sealed class PrecipitationWind
{
    private float _speed = float.NaN;
    private float _degrees;
    private float _toSpeed;
    private float _toDegrees;
    private float _hold;

    /// <summary>Gets the lateral speed the wind has reached, in metres per second.</summary>
    internal float Speed => float.IsFinite(_speed) ? _speed : 0f;

    /// <summary>Gets the compass heading the wind blows towards now, in degrees.</summary>
    internal float Degrees => _degrees;

    /// <summary>Forgets where the wind had got to, so the next step starts it at its mean again.</summary>
    internal void Reset() => _speed = float.NaN;

    /// <summary>Wanders the wind one step and returns it as a velocity.</summary>
    /// <param name="random">The owner's stream.</param>
    /// <param name="step">The step, in seconds.</param>
    /// <param name="range">What it wanders over.</param>
    /// <returns>The wind velocity now, in metres per second.</returns>
    internal (float X, float Y, float Z) Step(Random random, float step, in WindRange range)
    {
        float mean = range.MeanMetresPerSecond;
        float gust = MathF.Max(0f, range.GustMetresPerSecond);
        float swing = MathF.Max(0f, range.SwingDegrees);

        // Started at the mean rather than at zero, so the first seconds of a storm are not a dead calm
        // that then picks up for no reason anyone can see.
        if (!float.IsFinite(_speed))
        {
            _speed = mean;
            _degrees = range.DirectionDegrees;
            _hold = 0f;
        }

        _hold -= step;
        if (_hold <= 0f)
        {
            // Two uniforms summed, which is a triangular distribution: signed about the mean, and far
            // more likely to land near it than at either extreme. A flat range between a floor and a
            // ceiling never crosses back through vertical and spends as long at its limits as anywhere
            // else, which is what made the lean look bolted on.
            float signed = ((float)random.NextDouble() + (float)random.NextDouble()) - 1f;
            _toSpeed = mean + (signed * gust);
            _toDegrees = range.DirectionDegrees + (((float)random.NextDouble() * 2f) - 1f) * swing;
            _hold = MathF.Max(0.5f, range.VariationSeconds) * (0.6f + ((float)random.NextDouble() * 0.8f));
        }

        float ease = Math.Clamp(step / MathF.Max(0.5f, range.VariationSeconds), 0f, 1f);
        _speed += (_toSpeed - _speed) * ease;
        _degrees += (_toDegrees - _degrees) * ease;

        return range.Velocity(_speed, _degrees);
    }
}
