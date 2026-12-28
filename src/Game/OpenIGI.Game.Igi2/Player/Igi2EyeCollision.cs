using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi2.Collision;
using OpenIGI.Game.Igi2.World;
using OpenIGI.Game.Physics;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi2.Player;

/// <summary>
/// The level's collision as a player's own eye looks across it: every wall, object, body and the ground, but not the player's own
/// body, which a line from the eye starts inside. Also keeps the orbit clear of nearby surfaces.
/// </summary>
/// <param name="player">The player whose eye it is; its world is read at each cast, as a level loaded anew gives it another.</param>
internal sealed class Igi2EyeCollision(Igi2TitlePlayer player) : ICollisionWorld
{
    private readonly Func<object, bool> _notSelf = owner => !ReferenceEquals(owner, player.Human);
    private WorldLineTrace? _orbitProbe;

    // igi2 0x4DE830 samples the vertices of a regular icosahedron half a metre from the eye.
    // The unit directions measured at 0x6B80C8 in igi2_1.0.exe are cyclic permutations of
    // (0, ±0.525731, ±0.850651), with residuals below 1e-9 on the zero components.
    private const double Reach = 2048.0;
    private const double Ease = 136.53334f; // HumanCamera_UpdateAlphaAndGammaWithCollisions, one metre per second.
    private const double Short = Reach * 0.525731f;
    private const double Long = Reach * 0.850651f;
    private static readonly Vector3d[] ProbeOffsets =
    [
        new(0, Short, Long), new(0, -Short, Long), new(0, Short, -Long), new(0, -Short, -Long),
        new(Long, 0, Short), new(-Long, 0, Short), new(Long, 0, -Short), new(-Long, 0, -Short),
        new(Short, Long, 0), new(-Short, Long, 0), new(Short, -Long, 0), new(-Short, -Long, 0),
    ];

    /// <inheritdoc/>
    public IGroundHeightField? Ground => player.CollisionWorld.Ground;

    /// <inheritdoc/>
    public bool Cast(Vector3d origin, Vector3d target, out WorldRayHit hit) =>
        player.CollisionWorld.Cast(origin, target, _notSelf, out hit, observeOnly: true);

    // Both MovementInit and DeathCameraInit call 0x4DE380. For each elevation at 0x6B8158
    // try eight headings, starting behind the body. Prefer a full orbit with room for its probes.
    internal OrbitPlacement FindOrbit(Vector3d look, double facing)
    {
        ReadOnlySpan<double> degrees = [33.375, 11.125, 0, 55.625, 77.875, -22.25, -44.5, -66.75];
        const double range = HumanOrbitCamera.TargetDistanceInUnits + Reach;
        WorldLineTrace line = new(1) { Includes = _notSelf, ObserveOnly = true };
        line.Starts[0] = look;
        double best = 0.0, heading = facing, pitch = 0.0;
        foreach (double elevation in degrees)
        {
            double angle = elevation * (Math.PI / 180.0);
            for (int step = 0; step < 8; step++)
            {
                double candidate = facing + (step * (Math.PI / 4.0));
                line.Ends[0] = look + (OrbitPlacement.Direction(candidate, angle) * range);
                player.CollisionWorld.TraceLines(line, Igi2CollisionWorld.EveryTypeGroup | Igi2CollisionWorld.TerrainGroup);
                WorldIntersection hit = line.Intersections[0];
                if (!hit.IsHit || (angle > 0.0 && hit.HitObject is Igi2WaterBody))
                {
                    return Placement(candidate, angle, HumanOrbitCamera.TargetDistanceInUnits);
                }

                if (hit.Distance > best)
                {
                    best = hit.Distance;
                    heading = candidate;
                    pitch = angle;
                }
            }
        }

        return Placement(heading, pitch, Math.Max(0.0, best - Reach));
    }

    // HumanCamera_UpdateAlphaAndGammaWithCollisions keeps elevation between -71.2° and 89°.
    // The highest starting view (77.875°) is already above Project I.G.I.'s 75° limit.
    private OrbitPlacement Placement(double heading, double pitch, double distance) =>
        new(heading, pitch, distance, Ease, ClearOrbitEye)
        {
            MinimumPitch = -1.24267447f,
            MaximumPitch = 1.55334306f,
        };

    // The camera is aimed at the body again after this correction. Each hit pushes it along the face
    // normal by the untravelled length of its ray. Averaging the pushes avoids counting a wall twice.
    private Vector3d ClearOrbitEye(Vector3d eye)
    {
        WorldLineTrace probe = _orbitProbe ??= new(ProbeOffsets.Length) { Includes = _notSelf, ObserveOnly = true };
        for (int i = 0; i < probe.Count; i++)
        {
            probe.Starts[i] = eye;
            probe.Ends[i] = eye + ProbeOffsets[i];
        }

        player.CollisionWorld.TraceLines(probe, Igi2CollisionWorld.EveryTypeGroup | Igi2CollisionWorld.TerrainGroup);
        Vector3d offset = default;
        int count = 0;
        foreach (WorldIntersection hit in probe.Intersections)
        {
            if (hit.IsHit)
            {
                offset += hit.Normal.ToVector3d() * (Reach - hit.Distance);
                count++;
            }
        }

        return count == 0 ? eye : eye + (offset / count);
    }
}
