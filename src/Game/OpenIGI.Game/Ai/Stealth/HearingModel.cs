using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// How far the modern mind's guards hear things, and how well: Sniper Elite's and Splinter Cell's sound model on the
/// original's events. A noise carries a radius; a wall between it and the listener makes it seem further off; and the
/// further off it seems, the less exactly he can tell where it was. <b>Not retail.</b>
/// </summary>
public static class HearingModel
{
    /// <summary>The most a shot the original calls quiet carries: a suppressed weapon's record, five metres or less.</summary>
    public const double QuietShotRetailRadius = 5.0 * StealthTuning.Metre;

    /// <summary>How far a suppressed shot carries: eight metres, where the original's barely leaves the barrel.</summary>
    public const double SuppressedShotRadius = 8.0 * StealthTuning.Metre;

    /// <summary>How far a round striking something carries when nothing says what it struck: eight metres.</summary>
    public const double ImpactRadius = 8.0 * StealthTuning.Metre;

    /// <summary>How far a thrown magazine landing carries: twelve metres.</summary>
    public const double DistractionRadius = 12.0 * StealthTuning.Metre;

    /// <summary>How much further a noise seems with something solid between it and the listener.</summary>
    public const double MuffledDistanceScale = 1.6;

    /// <summary>The most a listener can be wrong about where a noise was: three metres, at the edge of its reach.</summary>
    public const double MostJitter = 3.0 * StealthTuning.Metre;

    // A quarter of a metre: an error smaller than this is no error worth drawing for.
    private const double ExactWithin = 0.25 * StealthTuning.Metre;

    /// <summary>Gets how far a shot carries.</summary>
    /// <param name="retailRadius">The weapon record's own figure, in world units.</param>
    /// <returns>A quiet shot's eight metres, or the record's figure for any other.</returns>
    public static double ShotRadius(double retailRadius) =>
        retailRadius <= QuietShotRetailRadius ? Math.Max(retailRadius, SuppressedShotRadius) : retailRadius;

    /// <summary>Gets whether a shot heard at a radius was a quiet one.</summary>
    /// <param name="radius">The radius it was heard at, in world units.</param>
    /// <returns>Whether it carried no further than a suppressed shot does.</returns>
    public static bool IsQuietShot(double radius) => radius <= SuppressedShotRadius;

    /// <summary>Gets how far a footstep carries.</summary>
    /// <param name="materialRadius">The ground's own figure, in world units.</param>
    /// <param name="crouched">Whether the walker is crouched.</param>
    /// <param name="gait">How fast the walker moves.</param>
    /// <returns>
    /// Three tenths of the ground's figure crouched (the original's crouched walker is silent), six tenths walking and all
    /// of it running.
    /// </returns>
    public static double FootstepRadius(double materialRadius, bool crouched, StealthGait gait)
    {
        double share = crouched ? 0.3 : gait == StealthGait.Running ? 1.0 : 0.6;
        return materialRadius * share;
    }

    /// <summary>Gets how far a noise seems to a listener.</summary>
    /// <param name="straight">How far it is, in world units.</param>
    /// <param name="clear">Whether nothing solid stands between them.</param>
    /// <returns>The distance, stretched when muffled.</returns>
    public static double HeardDistance(double straight, bool clear) => clear ? straight : straight * MuffledDistanceScale;

    /// <summary>Gets how far a noise heard from a way off may be from where the listener takes it: nothing near, three metres at its edge.</summary>
    /// <param name="heard">How far it sounded, in world units (<see cref="HeardDistance"/>).</param>
    /// <param name="radius">How far it carries at all, in world units.</param>
    /// <returns>The spread, in world units.</returns>
    public static double Spread(double heard, double radius)
    {
        if (radius <= 0.0 || heard <= 0.0)
        {
            return 0.0;
        }

        double share = Math.Clamp(heard / radius, 0.0, 1.0);
        return MostJitter * share * share;
    }

    /// <summary>Gets where a listener believes a noise was.</summary>
    /// <param name="at">Where it was, in world units.</param>
    /// <param name="heard">How far it seemed, in world units.</param>
    /// <param name="radius">How far it carries, in world units.</param>
    /// <param name="random">The listener's random stream: a number from zero up to, not including, the bound.</param>
    /// <returns>The point, off by up to <see cref="MostJitter"/> as the noise nears the edge of its reach.</returns>
    public static Vector3d Perceived(Vector3d at, double heard, double radius, Func<int, int> random)
    {
        ArgumentNullException.ThrowIfNull(random);
        double reach = Spread(heard, radius);
        if (reach < ExactWithin)
        {
            return at;
        }

        // A direction from a 256-step circle and a distance up to the reach, both from his own stream.
        double angle = random(256) * (2.0 * Math.PI / 256.0);
        double length = reach * (random(1024) / 1023.0);
        (double sin, double cos) = SimMath.SinCos(angle);
        return new Vector3d(at.X + (cos * length), at.Y + (sin * length), at.Z);
    }
}
