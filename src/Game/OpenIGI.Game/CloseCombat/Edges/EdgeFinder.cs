using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

namespace OpenIGI.Game.CloseCombat.Edges;

/// <summary>What kind of edge a body can be sent over.</summary>
public enum EdgeKind
{
    /// <summary>The ground ends ahead in a drop.</summary>
    Ledge,

    /// <summary>A rail, a sill or a low wall stands ahead, with a drop beyond it.</summary>
    Rail,
}

/// <summary>An edge found ahead of someone.</summary>
/// <param name="Kind">What kind of edge.</param>
/// <param name="Metres">How far ahead it is, in metres.</param>
/// <param name="TopMetres">For a rail, how high its top stands above the feet, in metres; nought for a ledge.</param>
public readonly record struct Edge(EdgeKind Kind, double Metres, double TopMetres);

/// <summary>Finds a ledge or a rail with a drop beyond it straight ahead, from the level's own surfaces.</summary>
/// <remarks>
/// <para>
/// A line is cast at <see cref="RailLowMetres"/> above the feet. Blocked, by something a line at <see cref="RailHighMetres"/> passes
/// over, what blocks it is a rail, and is one to send a body over if the ground beyond it lies <see cref="DropMetres"/> below the feet.
/// Blocked high as well, it is a wall, and no edge.
/// </para>
/// <para>
/// Unblocked, the ground is sounded every <see cref="StepMetres"/> ahead: the first place it lies <see cref="DropMetres"/> below the
/// feet, or is not found at all, is a ledge.
/// </para>
/// </remarks>
public static class EdgeFinder
{
    /// <summary>How far below the feet the ground beyond an edge must lie, in metres: a fall that kills.</summary>
    public const double DropMetres = 2.5;

    /// <summary>The height of the line a rail blocks, in metres above the feet.</summary>
    public const double RailLowMetres = 0.6;

    /// <summary>The height of the line a rail lets past and a wall does not, in metres above the feet.</summary>
    public const double RailHighMetres = 1.3;

    /// <summary>How far apart the ground is sounded for a ledge, in metres.</summary>
    public const double StepMetres = 0.1;

    // How far past a rail the ground beyond it is sounded, in metres; how far above the feet a sounding starts; and how far
    // below them it gives up, the ground counted as gone.
    private const double BeyondRailMetres = 0.4;
    private const double SoundFromMetres = 0.5;
    private const double SoundDepthMetres = 40.0;

    /// <summary>Finds an edge straight ahead, between two distances.</summary>
    /// <param name="cast">The level's surfaces.</param>
    /// <param name="feet">Where the feet stand, in world units.</param>
    /// <param name="facing">Which way is ahead, in radians, forward <c>(-sin, cos)</c>.</param>
    /// <param name="nearestMetres">The nearest the edge may be, in metres.</param>
    /// <param name="farthestMetres">The farthest it may be, in metres.</param>
    /// <returns>The edge, or <see langword="null"/>.</returns>
    public static Edge? Find(WorldRayCast cast, Vector3d feet, float facing, double nearestMetres, double farthestMetres)
    {
        ArgumentNullException.ThrowIfNull(cast);
        Vector3d ahead = new(-SimMath.Sin(facing), SimMath.Cos(facing), 0.0);
        double metre = WorldUnits.FromMetres(1.0);
        Vector3d At(double metres, double up) => feet + (ahead * (metres * metre)) + new Vector3d(0.0, 0.0, up * metre);

        if (cast(At(0.0, RailLowMetres), At(farthestMetres, RailLowMetres), out WorldRayHit low))
        {
            double railMetres = low.Distance / metre;
            if (railMetres < nearestMetres || cast(At(0.0, RailHighMetres), At(farthestMetres, RailHighMetres), out _))
            {
                return null;
            }

            return DropsAt(cast, At(railMetres + BeyondRailMetres, RailHighMetres), feet.Z, metre)
                ? new Edge(EdgeKind.Rail, railMetres, Top(cast, At, farthestMetres))
                : null;
        }

        for (double metres = nearestMetres; metres <= farthestMetres + 1e-6; metres += StepMetres)
        {
            if (DropsAt(cast, At(metres, SoundFromMetres), feet.Z, metre))
            {
                return new Edge(EdgeKind.Ledge, metres, 0.0);
            }
        }

        return null;
    }

    // Whether the ground straight under a point lies a killing drop below the feet, or is not there at all.
    private static bool DropsAt(WorldRayCast cast, Vector3d from, double feetZ, double metre) =>
        !cast(from, new Vector3d(from.X, from.Y, feetZ - (SoundDepthMetres * metre)), out WorldRayHit ground)
        || ground.Position.Z < feetZ - (DropMetres * metre);

    // How high a rail's top stands above the feet: the highest line ahead it still blocks, halved down to a centimetre or so between
    // the low line it blocks and the high one it lets past. A thin rail is found so as well as a thick one.
    private static double Top(WorldRayCast cast, Func<double, double, Vector3d> at, double farthestMetres)
    {
        double blocked = RailLowMetres;
        double clear = RailHighMetres;
        for (int halving = 0; halving < 7; halving++)
        {
            double height = (blocked + clear) * 0.5;
            if (cast(at(0.0, height), at(farthestMetres, height), out _))
            {
                blocked = height;
            }
            else
            {
                clear = height;
            }
        }

        return (blocked + clear) * 0.5;
    }
}
