using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>The beam of a torch a guard carries: what of the world it lights. <b>Not retail.</b></summary>
public static class TorchBeam
{
    /// <summary>Gets whether a beam lights a point.</summary>
    /// <param name="lens">Where the torch is, in world units.</param>
    /// <param name="ahead">Which way it points, level: a unit vector.</param>
    /// <param name="point">The point, in world units.</param>
    /// <param name="tuning">The numbers: the beam's reach, its width, and how much of a body it need only catch.</param>
    /// <returns>Whether the point is within the beam's reach, within its width to either side, and within its height there.</returns>
    /// <remarks>
    /// The beam is as wide up and down as it is across, and a body is no point: one whose middle is that much above or below
    /// the beam's edge is still caught by it.
    /// </remarks>
    public static bool Lights(Vector3d lens, Vector3d ahead, Vector3d point, StealthTuning tuning)
    {
        ArgumentNullException.ThrowIfNull(tuning);
        double dx = point.X - lens.X, dy = point.Y - lens.Y, dz = point.Z - lens.Z;
        double flat = Math.Sqrt((dx * dx) + (dy * dy));
        if ((flat * flat) + (dz * dz) > tuning.TorchReach * tuning.TorchReach)
        {
            return false;
        }

        double along = (dx * ahead.X) + (dy * ahead.Y);
        if (flat > 0.0 && along < flat * tuning.TorchCosine)
        {
            return false;
        }

        double cosine = tuning.TorchCosine;
        double rise = flat * Math.Sqrt(1.0 - (cosine * cosine)) / cosine;
        return Math.Abs(dz) <= rise + tuning.TorchBodyReach;
    }
}
