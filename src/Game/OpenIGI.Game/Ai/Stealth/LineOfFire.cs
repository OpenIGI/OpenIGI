using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>Whether someone stands in a line of fire. <b>Not retail.</b></summary>
public static class LineOfFire
{
    // Half a metre: the round is clear of the shooter's own body. At the far end there is no such margin -- the line runs on past
    // the target by the radius: a friend at the target's shoulder, on the near side or the far, is in the way as much as one
    // halfway there, and a round that misses the target flies on into him.
    private const double ClearOfMuzzle = 0.5 * StealthTuning.Metre;

    // Two metres: how far below the line a man's feet may be and his body still stand in it.
    private const double BodyHeight = 2.0 * StealthTuning.Metre;

    /// <summary>Gets whether a man stands in the line between two points.</summary>
    /// <param name="from">Where the round leaves, in world units.</param>
    /// <param name="to">Where it goes, in world units.</param>
    /// <param name="feet">The man's feet, in world units.</param>
    /// <param name="radius">How near the line, across it, counts as in it, in world units.</param>
    /// <returns>Whether he is in the way: across the line within the radius, along it from clear of the muzzle to the radius past the
    /// target, and under it no further than a body's height.</returns>
    public static bool Blocks(Vector3d from, Vector3d to, Vector3d feet, double radius)
    {
        double lx = to.X - from.X, ly = to.Y - from.Y;
        double length = Math.Sqrt((lx * lx) + (ly * ly));
        if (length <= ClearOfMuzzle)
        {
            return false;
        }

        double px = feet.X - from.X, py = feet.Y - from.Y;
        double along = ((px * lx) + (py * ly)) / length;
        if (along < ClearOfMuzzle || along > length + radius)
        {
            return false;
        }

        double across = Math.Abs((px * ly) - (py * lx)) / length;
        if (across > radius)
        {
            return false;
        }

        double lineHeight = from.Z + ((to.Z - from.Z) * (along / length));
        double below = lineHeight - feet.Z;
        return below >= -0.5 * StealthTuning.Metre && below <= BodyHeight;
    }
}
