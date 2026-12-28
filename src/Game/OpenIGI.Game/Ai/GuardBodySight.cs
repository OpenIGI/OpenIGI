using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai;

/// <summary>
/// The remaster's optional body search. The cone is horizontal, but the obstruction test aims a little above
/// the body. Each game supplies its own eye, obstruction query, eligible guards and reaction.
/// </summary>
/// <param name="eye">Where the guard looks from.</param>
/// <param name="body">The fallen soldier's position.</param>
public readonly struct GuardBodySight(Vector3d eye, Vector3d body)
{
    /// <summary>The search radius in world units.</summary>
    public const double Reach = 15.0 * WorldUnits.PerMetre;

    private const int CheckTicks = 10;
    private const double HalfAngleCosine = 0.5;

    private readonly double _dx = body.X - eye.X;
    private readonly double _dy = body.Y - eye.Y;

    /// <summary>The endpoint of the game's own line-of-sight query.</summary>
    public Vector3d Target { get; } = new(body.X, body.Y, body.Z + (0.3 * WorldUnits.PerMetre));

    /// <summary>Whether to check this tick. A guard may be assigned a phase to stagger the work.</summary>
    /// <param name="tick">Current simulation tick.</param>
    /// <param name="phase">Offset in ticks.</param>
    /// <returns>True once every ten ticks.</returns>
    public static bool IsDue(int tick, int phase = 0) => (tick + phase) % CheckTicks == 0;

    /// <summary>Tests a guard's yaw without adding recoil or rounding through a float orientation.</summary>
    /// <param name="yaw">Facing in radians.</param>
    /// <returns>Whether the body is within reach and in front of the guard.</returns>
    public bool InCone(double yaw) =>
        InRange(out double distance) && Faces(-SimMath.Sin(yaw), SimMath.Cos(yaw), distance);

    /// <summary>Tests the guard's own forward axis, the orientation's second column.</summary>
    /// <param name="orientation">The guard's body orientation.</param>
    /// <returns>Whether the body is within reach and in front of the guard.</returns>
    public bool InCone(Matrix3f orientation) =>
        InRange(out double distance) && Faces(orientation.M12, orientation.M22, distance);

    private bool InRange(out double distance)
    {
        distance = Math.Sqrt((_dx * _dx) + (_dy * _dy));
        return distance is >= 1.0 and <= Reach;
    }

    private bool Faces(double x, double y, double distance) => ((x * _dx) + (y * _dy)) / distance >= HalfAngleCosine;
}
