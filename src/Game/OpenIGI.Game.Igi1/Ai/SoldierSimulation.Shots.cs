using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Formats.Animation;
using OpenIGI.Formats.World;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.Weapons;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>A custom collider can accept, reject or defer a round to the soldier's ordinary body.</summary>
public delegate bool? SoldierRoundOverride(Vector3d origin, Vector3d target, out HumanHit hit);

public sealed partial class SoldierSimulation : IShootableBodies
{
    private sealed class ShotBody(SoldierSimulation simulation, SoldierModelGroup group, SoldierAgent agent) : IShootableBody
    {
        public GameTask Task => agent.View.Soldier;

        public bool TryMeet(Vector3d origin, Vector3d target, out HumanHit hit) =>
            simulation.TryCastMember(group, agent, origin, target, out hit);
    }

    /// <summary>
    /// Gets or sets how far between its last two ticks the player's last picture drew each soldier, from the tick's input
    /// (<see cref="TitlePlayerInput.ViewBlend"/>); <see langword="null"/> when the picture was the tick itself.
    /// </summary>
    public float? ShotViewBlend { get; set; }

    /// <summary>Primes immutable hit-test and corpse-rig data before the first round can arrive.</summary>
    /// <remarks>
    /// Collision geometry and ragdoll rigs are shared by every member of a group. They used to be
    /// created by the first shot/death that touched a group, which made a normal first kill look like a
    /// render stall. A malformed optional collision chunk still falls back to the cylinder path; it must
    /// not make mission loading fail.
    /// </remarks>
    private void WarmHitTestCaches()
    {
        int collisionMeshes = 0;
        int ragdollRigs = 0;
        foreach (SoldierModelGroup group in Roster)
        {
            try
            {
                if (group.Body.CollisionMesh is not null)
                {
                    collisionMeshes++;
                }
            }
            catch (PackFormatException ex)
            {
                _logger.Warning(LogCategory, $"A soldier collision mesh was not usable: {ex.Message}");
            }

            // A grip or follow-up shot can start physics even with ragdoll deaths off.
            if (group.Body.Model is null || group.Agents.Count == 0)
            {
                continue;
            }

            if (RagdollRigFor(group.Agents[0].View.Bones.Set, group.Body.Model) is not null)
            {
                ragdollRigs++;
            }
        }

        _logger.Information(
            LogCategory,
            $"Prepared {collisionMeshes} soldier collision mesh(es) and {ragdollRigs} corpse rig(s) before play.");
    }

    /// <summary>Finds the nearest soldier a ray from the eye meets, for the developer pick.</summary>
    /// <param name="originUnits">Where the ray starts, in world units.</param>
    /// <param name="direction">Which way it points; need not be unit length.</param>
    /// <param name="reachUnits">How far it reaches.</param>
    /// <param name="name">Receives the soldier's model name.</param>
    /// <param name="distanceUnits">Receives how far along the ray it was met.</param>
    /// <param name="feetUnits">Receives where its feet stand.</param>
    /// <param name="zone">Receives the hit zone the ray met.</param>
    /// <returns><see langword="true"/> when a soldier was met.</returns>
    public bool TryPick(
        Vector3d originUnits,
        Vector3d direction,
        double reachUnits,
        out string name,
        out double distanceUnits,
        out Vector3d feetUnits,
        out int zone)
    {
        name = string.Empty;
        distanceUnits = double.MaxValue;
        feetUnits = default;
        zone = -1;

        double length = Math.Sqrt(
            (direction.X * direction.X) + (direction.Y * direction.Y) + (direction.Z * direction.Z));
        if (length <= 0.0)
        {
            return false;
        }

        Vector3d dir = new(direction.X / length, direction.Y / length, direction.Z / length);
        Vector3d end = new(
            originUnits.X + (dir.X * reachUnits),
            originUnits.Y + (dir.Y * reachUnits),
            originUnits.Z + (dir.Z * reachUnits));
        bool found = false;

        foreach (SoldierModelGroup group in Roster)
        {
            if (group.Body.CollisionMesh is not { } mesh)
            {
                continue;
            }

            foreach (SoldierAgent member in group.Agents)
            {
                SoldierView view = member.View;
                if (!ConditionalContainerGate.IsTaskActive(view.Soldier))
                {
                    continue;
                }
                double snappedZ = SnapToGround(view.Position.X, view.Position.Y, view.Position.Z);
                Vector3d feet = new(view.Position.X, view.Position.Y, snappedZ);

                // Broad phase: a generous body sphere, so a ray nowhere near a soldier never touches its mesh.
                Vector3d centre = new(feet.X, feet.Y, feet.Z + SoldierSimulation.PickChestUnits);
                if (!SoldierSimulation.RaySphere(originUnits, dir, centre, SoldierSimulation.PickCullRadiusUnits, reachUnits, out _))
                {
                    continue;
                }

                Matrix3f m = view.Orientation;
                Vector3f facing = new(m.M12, m.M22, m.M32);
                if (HumanHitTest.TryCastMesh(
                        originUnits, end, feet, facing, mesh, view.Pose(), view.RootSample.Z, out HumanHit h)
                    && h.Distance < distanceUnits)
                {
                    distanceUnits = h.Distance;
                    name = view.Soldier.Model ?? "soldier";
                    feetUnits = feet;
                    zone = h.Zone;
                    found = true;
                }
            }
        }

        return found;
    }

    /// <summary>Every living, active soldier, as the shots find it.</summary>
    /// <returns>The bodies, each made the first time one looks.</returns>
    public IEnumerable<IShootableBody> Bodies()
    {
        foreach (SoldierModelGroup group in Roster)
        {
            foreach (SoldierAgent member in group.Agents)
            {
                SoldierView soldier = member.View;
                if (!ConditionalContainerGate.IsTaskActive(soldier.Soldier) || HealthOf(soldier).IsDead)
                {
                    continue;
                }

                yield return member.ShotBody ??= new ShotBody(this, group, member);
            }
        }
    }

    // The simulation owns both the optional collider and the tick poses used by the ordinary body.
    private bool TryCastMember(SoldierModelGroup group, SoldierAgent member, Vector3d origin, Vector3d rayEnd, out HumanHit candidate)
    {
        if (!Rewound && member.RoundOverride is { } collider)
        {
            if (Contained.Run(_logger, LogCategory, "A mod's soldier collider", (collider, origin, rayEnd),
                static query => (Met: query.collider(query.origin, query.rayEnd, out HumanHit at), at),
                out (bool? Met, HumanHit Hit) answer))
            {
                if (answer.Met is { } handled)
                {
                    candidate = answer.Hit;
                    return handled;
                }
            }
            else if (ReferenceEquals(member.RoundOverride, collider))
            {
                member.RoundOverride = null;
            }
        }

        SoldierView soldier = member.View;
        Vector3d ray = new(rayEnd.X - origin.X, rayEnd.Y - origin.Y, rayEnd.Z - origin.Z);
        double reach = Math.Sqrt((ray.X * ray.X) + (ray.Y * ray.Y) + (ray.Z * ray.Z));
        Vector3d direction = reach > 0.0
            ? new Vector3d(ray.X / reach, ray.Y / reach, ray.Z / reach)
            : default;

        // The body as the player saw it: the blend of its last two ticks the input names, by the picture's own formula; or the
        // tick itself -- the feet grounded onto the floor as the body is drawn on it, the bones a root height above.
        bool presented = !Rewound && ShotViewBlend is not null && member.History.HasTick;
        float alpha = Math.Clamp(ShotViewBlend ?? 1f, 0f, 1f);
        Vector3d feet;
        Vector3d root = default;
        Matrix3f m;
        if (presented)
        {
            (Vector3d where, m) = member.History.Sample(alpha);
            root = where * WorldScene.UnitsPerMetre;
            feet = new Vector3d(root.X, root.Y, root.Z - soldier.RootSample.Z);
        }
        else
        {
            double snappedZ = SnapToGround(soldier.Position.X, soldier.Position.Y, soldier.Position.Z);
            feet = new Vector3d(soldier.Position.X, soldier.Position.Y, snappedZ);
            m = soldier.Orientation;
        }

        Vector3f facing = new(m.M12, m.M22, m.M32);

        // The faithful path: trace the round at the soldier's skinned collision mesh and score it by
        // the bone the round actually went through (BoneDynCubeObj_TraceLinesHandler). Skinning every
        // collision vertex for every guard is far costlier than the ray itself, so reject bodies the
        // segment cannot reach with the same generous body sphere TryPick uses. Starting inside the
        // sphere still reaches the mesh, which preserves point-blank hits even when the round ends
        // before it leaves the broad-phase sphere. Only if the model ships no collision mesh does it
        // fall back to the cylinder-and-nearest-bone stand-in.
        bool met;
        if (group.Body.CollisionMesh is { } collision)
        {
            Vector3d centre = new(feet.X, feet.Y, feet.Z + SoldierSimulation.PickChestUnits);
            double offsetX = origin.X - centre.X;
            double offsetY = origin.Y - centre.Y;
            double offsetZ = origin.Z - centre.Z;
            bool startsInside = (offsetX * offsetX) + (offsetY * offsetY) + (offsetZ * offsetZ)
                <= SoldierSimulation.PickCullRadiusUnits * SoldierSimulation.PickCullRadiusUnits;
            if (reach <= 0.0 || (!startsInside
                && !SoldierSimulation.RaySphere(origin, direction, centre, SoldierSimulation.PickCullRadiusUnits, reach, out _)))
            {
                candidate = default;
                return false;
            }

            if (presented && member.History.Pose is { } currentPose && member.History.PreviousPose is { } previousPose)
            {
                // The pair of tick poses the simulation recorded, whether or not a frame was drawn, at the
                // input's blend: the previous pose weighs 1 - alpha, as the picture weighs it.
                met = HumanHitTest.TryCastMeshBlended(
                    origin, rayEnd, root, facing, collision, currentPose, previousPose, m, 1f - alpha, out candidate);
            }
            else
            {
                // Pose evaluation skins the complete rig: kept behind the ray/sphere rejection so off-ray soldiers do not pay it
                // on every scoped shot.
                BonePose pose = presented ? SoldierSimulation.PoseAtPresentationOrientation(soldier, m) : soldier.Pose();
                met = HumanHitTest.TryCastMesh(
                    origin, rayEnd, feet, facing, collision, pose, soldier.RootSample.Z, out candidate);
            }
        }
        else
        {
            // The cylinder fallback still needs a pose for bone-zone refinement.
            BonePose pose = presented ? SoldierSimulation.PoseAtPresentationOrientation(soldier, m) : soldier.Pose();
            met = HumanHitTest.TryCast(origin, rayEnd, feet, facing, pose, out candidate, soldier.RootSample.Z);
        }

        return met;
    }

    /// <summary>Resolves an unobstructed round and its near misses.</summary>
    internal bool TryShoot(Vector3d origin, Vector3d rayEnd, float damageFactor, WeaponCategory category, out HumanHit hit) =>
        TryShoot(origin, rayEnd, damageFactor, category, double.PositiveInfinity, alreadyHeard: false, out hit);

    /// <summary>Offers the player’s round to the soldiers short of the surface that stops it.</summary>
    /// <param name="origin">Where the round starts, in world units.</param>
    /// <param name="rayEnd">Where it stops.</param>
    /// <param name="damageFactor">The weapon's <c>Damage Factor</c>.</param>
    /// <param name="category">The firing weapon's category.</param>
    /// <param name="stopDistance">The distance to the surface the round's trace met first; see <see cref="HumanShot"/>.</param>
    /// <param name="alreadyHeard">Whether this round's near miss was already offered; see <see cref="HumanShot"/>.</param>
    /// <param name="hit">The nearest crossing of a soldier's skin; an exit is reported without damage.</param>
    /// <returns><see langword="false"/> when the round meets nobody short of the stop.</returns>
    public bool TryShoot(
        Vector3d origin,
        Vector3d rayEnd,
        float damageFactor,
        WeaponCategory category,
        double stopDistance,
        bool alreadyHeard,
        out HumanHit hit)
    {
        bool met = LevelBodies.Shoot(
            [this],
            origin,
            rayEnd,
            PlayerTask,
            stopDistance,
            alreadyHeard,
            struck => new Igi1WeaponHit(struck, origin, rayEnd, damageFactor, category, Shooter: null, FromPlayer: true).ToShared(),
            out hit, category);

        // The direct inspection shot suppresses the normal first-segment notifications.
        if (alreadyHeard && damageFactor == 0f)
        {
            RoundTravelled(origin, rayEnd, met ? hit.Distance : stopDistance, PlayerTask, category, 1);
        }

        return met;
    }

    /// <inheritdoc/>
    public void RoundCast(Vector3d origin, Vector3d target, GameTask? shooter) => RefreshEyesAlongPlayerRound(origin, target);

    /// <inheritdoc/>
    /// <remarks>
    /// <c>Human_EvaluateGunShotHandler</c> evaluates each live projectile segment independently of ordinary shot
    /// audibility, after the nearest collision is chosen, so the struck guard gets the TAKINGDAMAGE path while nearby
    /// guards get GUNSHOTMISS.
    /// </remarks>
    public void RoundPassed(Vector3d origin, Vector3d target, GameTask? struck) =>
        NotifyGunshotMiss(origin, target, struck is HumanTask human ? ViewOf(human) : null, origin);
}
