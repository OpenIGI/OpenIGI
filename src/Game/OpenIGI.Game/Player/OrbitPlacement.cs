using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Player;

/// <summary>How a title starts and clears an orbit that probes around the eye.</summary>
/// <param name="Heading">Heading in radians, with zero placing the eye behind a body facing +Y.</param>
/// <param name="Pitch">Elevation of the eye in radians.</param>
/// <param name="Distance">Starting radius in world units.</param>
/// <param name="Ease">World units returned to the radius after each unobstructed tick.</param>
/// <param name="ClearEye">A read-only collision query correcting the proposed eye in world units.</param>
public readonly record struct OrbitPlacement(
    double Heading, double Pitch, double Distance, double Ease, Func<Vector3d, Vector3d> ClearEye)
{
    /// <summary>Gets the lowest elevation a turn can reach, in radians.</summary>
    public double MinimumPitch { get; init; } = -HumanOrbitCamera.PitchLimit;

    /// <summary>Gets the highest elevation a turn can reach, in radians.</summary>
    public double MaximumPitch { get; init; } = HumanOrbitCamera.PitchLimit;

    /// <summary>Unit vector from the look point to the eye at the supplied heading and elevation.</summary>
    public static Vector3d Direction(double heading, double pitch)
    {
        double level = SimMath.Cos(pitch);
        return new Vector3d(SimMath.Sin(heading) * level, -SimMath.Cos(heading) * level, SimMath.Sin(pitch));
    }
}
