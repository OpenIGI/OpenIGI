using OpenIGI.Formats.Animation;

namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>
/// A body eased from one pose into whatever it is posed in next, tick by tick: into a move from how it stood, or out of a move back
/// into its own clips, so neither change is a snap.
/// </summary>
/// <remarks>
/// The first pose drawn after it starts is the pose it starts from, exactly, so the body does not jump on the tick it is taken; the
/// weight then eases to the new pose over the fade's length, smoothly at both ends, and the fade ends of itself.
/// </remarks>
public sealed class PoseFade
{
    private const float TicksPerSecond = 30f;

    private BonePose? _from;
    private int _tick;
    private int _length;

    /// <summary>Gets whether a fade is running.</summary>
    public bool IsActive => _from is not null;

    /// <summary>Gets how far the fade has gone, 0 to 1, eased; 1 while none runs.</summary>
    public float Weight
    {
        get
        {
            if (_from is null)
            {
                return 1f;
            }

            float t = Math.Clamp((float)_tick / _length, 0f, 1f);
            return t * t * (3f - (2f * t));
        }
    }

    /// <summary>Starts a fade from a pose.</summary>
    /// <param name="from">The pose to ease from.</param>
    /// <param name="seconds">How long the fade takes; under a tick is no fade.</param>
    public void Start(BonePose from, float seconds)
    {
        ArgumentNullException.ThrowIfNull(from);
        int length = (int)MathF.Round(seconds * TicksPerSecond);
        if (length < 1)
        {
            Stop();
            return;
        }

        _from = from;
        _tick = 0;
        _length = length;
    }

    /// <summary>Ends the fade, leaving the body in its new pose.</summary>
    public void Stop() => _from = null;

    /// <summary>Gets the pose drawn now: the new one, eased from the pose the fade started from.</summary>
    /// <param name="to">The pose the body is posed in now.</param>
    /// <returns>The pose to draw.</returns>
    public BonePose Apply(BonePose to)
    {
        ArgumentNullException.ThrowIfNull(to);
        if (_from is not { } from)
        {
            return to;
        }

        if (from.BoneCount != to.BoneCount)
        {
            Stop();
            return to;
        }

        return BonePose.Blend(from, to, Weight);
    }

    /// <summary>Advances the fade a tick, ending it once it has run its length.</summary>
    public void Step()
    {
        if (_from is not null && ++_tick > _length)
        {
            _from = null;
        }
    }

    /// <summary>Gets the pose drawn this tick and advances the fade.</summary>
    /// <param name="to">The pose the body is posed in this tick.</param>
    /// <returns>The pose to draw.</returns>
    public BonePose Next(BonePose to)
    {
        BonePose drawn = Apply(to);
        Step();
        return drawn;
    }
}
