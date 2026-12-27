using OpenIGI.Core.Numerics;
using OpenIGI.Game.Physics;

namespace OpenIGI.Game.Igi1.Physics;

/// <content>
/// The contacts: the ground surveyed once a tick, the bones projected out of it and out of each other,
/// and the friction and restitution read back from the contact velocities.
/// </content>
public sealed partial class RagdollBody
{
    private Vector3d? _missingFloor;

    // A guard can stand on a navigation node with no collision face under it. Preserve that
    // support locally only when the original standing point itself fails the ground query.
    // A body leaving a real ledge must still fall, and nearby geometry always takes priority.
    internal void RememberStandingFloor(RagdollWorld world, Vector3d feet)
    {
        if (!world.TryGround(feet, out _))
        {
            _missingFloor = feet;
        }
    }

    private bool TryGround(RagdollWorld world, Vector3d at, out double height)
    {
        if (world.TryGround(at, out height))
        {
            return true;
        }

        return OnMissingFloor(_missingFloor, at, out height);
    }

    internal Vector3d? MissingFloor => _missingFloor;

    // At the instant a death clip hands over to physics there is no contact cache yet.
    internal bool NearFloor(RagdollWorld world, int body, double clearance)
    {
        CapsuleOf(body, out Vector3d a, out Vector3d b, out double radius);
        Vector3d low = a.Z < b.Z ? a : b;
        return TryGround(world, low, out double floor) && low.Z - radius - floor < clearance;
    }

    internal static bool OnMissingFloor(Vector3d? standing, Vector3d at, out double height)
    {
        height = default;
        if (standing is not { } floor || at.Z + RagdollWorld.GroundSearchAboveInUnits < floor.Z)
        {
            return false;
        }

        const double reach = 2.0 * WorldUnits.PerMetre;
        double x = at.X - floor.X;
        double y = at.Y - floor.Y;
        height = floor.Z;
        return (x * x) + (y * y) <= reach * reach;
    }

    /// <summary>Finds the ground under every probe, once for the whole tick.</summary>
    /// <remarks>
    /// <para>
    /// <b>The one thing that decides whether ragdolls are affordable.</b> Asking the world where the
    /// floor is costs a ray cast against every placed collision mesh plus a terrain lookup — easily the
    /// most expensive call in the solver, and thousands of times more expensive than the arithmetic
    /// around it. Doing it inside the projection meant <b>1349 of them per corpse per tick</b>: three
    /// probes a bone, sixteen substeps, two passes. Ten corpses were costing more than the frame.
    /// </para>
    /// <para>
    /// It is also unnecessary. A bone moves a few units in a substep, so the <em>surface</em> under it
    /// does not change within a tick even though its distance to that surface does — and only the
    /// distance is wanted per projection. So the plane is found once and the penetration recomputed
    /// against it every time, which is the same split the XPBD paper makes between collecting collision
    /// pairs once a frame and recomputing each contact every substep.
    /// </para>
    /// <para>
    /// What it costs is a tick of lag on the surface itself: a bone that slides over a step edge uses the
    /// old floor until the next tick. At thirty ticks a second, on a corpse, that is not observable.
    /// </para>
    /// </remarks>
    private void Survey(RagdollWorld world)
    {
        Vector3d middle = Vector3d.Zero;
        for (int bone = 0; bone < _position.Length; bone++)
        {
            middle += _position[bone];
        }

        middle /= _position.Length;

        for (int bone = 0; bone < _position.Length; bone++)
        {
            if (Sleeping(bone))
            {
                continue;
            }

            // Whatever is beside this bone: one probe along its travel, one straight out from the body.
            //
            // The reach INCLUDES THE TICK'S TRAVEL, and it has to. The surfaces are collected once a tick
            // and resolved every substep, which is what makes them affordable — but a bone moving at ten
            // metres a second covers a metre and a half between two surveys, so a reach of only its own
            // size looks at empty air, finds nothing, and the bone is through the wall before anything is
            // asked again. Padding the look-ahead by the distance about to be travelled is the same thing
            // a broad phase does when it expands its bounds by velocity times the step.
            double reach =
                _radius[bone] + _halfLength[bone] + PenetrationSlop + _velocity[bone].Length;
            Vector3d outward = _position[bone] - middle;

            // The two wall probes have distinct jobs: travel catches a body thrown INTO a wall while
            // outward catches one already resting AGAINST it. They become the exact same ray only when
            // they are positively parallel: TrySurface normalizes direction, and both probes start at
            // this bone with the same reach. In that case a second world traversal cannot find a
            // different surface, so retain both contact slots but share the one result. This deliberately
            // uses exact parallelism, not an angular tolerance: nearly parallel rays can cross different
            // geometry and must remain independently safe.
            int travelSlot = bone * WallProbes;
            Vector3d travel = _velocity[bone];
            _walled[travelSlot] = world.TrySurface(
                _position[bone], travel, reach, out _wallPoint[travelSlot], out _wallNormal[travelSlot]);

            int outwardSlot = travelSlot + 1;
            if (SameRayDirection(travel, outward))
            {
                _walled[outwardSlot] = _walled[travelSlot];
                _wallPoint[outwardSlot] = _wallPoint[travelSlot];
                _wallNormal[outwardSlot] = _wallNormal[travelSlot];
            }
            else
            {
                _walled[outwardSlot] = world.TrySurface(
                    _position[bone], outward, reach, out _wallPoint[outwardSlot], out _wallNormal[outwardSlot]);
            }

            Vector3d along = Turned(bone, _aim[bone]) * _halfLength[bone];

            // A bone shorter than it is wide is a sphere, and its three probes are the same probe -- so
            // it is asked once and the answer shared. A human rig is full of them (a hand, a foot, the
            // head's tip, every short spine segment), and each one skipped is two fewer ray casts
            // against the world per corpse per tick.
            if (_halfLength[bone] <= _radius[bone])
            {
                int only = bone * 3;
                _grounded[only] = TryGround(world, _position[bone], out _surface[only]);
                _grounded[only + 1] = _grounded[only];
                _grounded[only + 2] = _grounded[only];
                _surface[only + 1] = _surface[only];
                _surface[only + 2] = _surface[only];
                continue;
            }

            for (int end = -1; end <= 1; end++)
            {
                int probe = (bone * 3) + end + 1;
                _grounded[probe] =
                    TryGround(world, _position[bone] + (along * end), out _surface[probe]);
            }
        }

        GatherTriangles(world);
    }

    // TrySurface casts from the same origin to the same distance after it normalizes its direction.
    // Sharing is therefore exact only for non-zero, co-directed vectors with a zero cross product; an
    // opposite vector is a different ray, and an approximate comparison could miss a thin wall.
    private static bool SameRayDirection(Vector3d first, Vector3d second) =>
        first.LengthSquared > 0.0
        && second.LengthSquared > 0.0
        && Vector3d.Cross(first, second) == Vector3d.Zero
        && Vector3d.Dot(first, second) > 0.0;

    // Every bone is a capsule, and it is tested along its whole length rather than at its centre -- which
    // is the difference between a corpse lying ON a floor and a corpse buried to its waist in one.
    private void SolveContacts(double step, bool record)
    {
        double budget = MaximumDepenetrationSpeed * step;

        for (int bone = 0; bone < _position.Length; bone++)
        {
            if (Sleeping(bone))
            {
                continue;
            }

            Vector3d along = Turned(bone, _aim[bone]) * _halfLength[bone];

            // Both caps and the middle. Three probes is what a capsule against a heightfield needs to
            // stop it standing on one end.
            for (int end = -1; end <= 1; end++)
            {
                int index = (bone * 3) + end + 1;
                if (!_grounded[index])
                {
                    continue;
                }

                Vector3d probe = _position[bone] + (along * end);
                double depth = _surface[index] + _radius[bone] - probe.Z - PenetrationSlop;
                if (depth <= 0.0)
                {
                    continue;
                }

                // Record on the first pass, before the position correction clears the contact.
                Vector3d arm = probe - _position[bone];

                // Only ever a substep's worth of it -- see MaximumDepenetrationSpeed for why that cap
                // is what stops a corpse launching off the floor rather than landing on it.
                // Friction acts at the sole. At the capsule axis it pins the ankle in place
                // instead of letting the heel roll up as the knee buckles.
                Remember(record, bone, arm - (Vector3d.UnitZ * _radius[bone]), Vector3d.UnitZ);
                ApplyPositional(
                    -1, bone, Vector3d.Zero, arm, Vector3d.UnitZ, Math.Min(depth, budget));
            }

            // And the walls. Pushed at the bone's centre rather than at the contact point: a wall shove
            // that also spins the bone reads as a body crawling up the wall it was thrown against.
            for (int probe = 0; probe < WallProbes; probe++)
            {
                int slot = (bone * WallProbes) + probe;
                if (!_walled[slot])
                {
                    continue;
                }

                double clear = Vector3d.Dot(_position[bone] - _wallPoint[slot], _wallNormal[slot]);
                double into = _radius[bone] - clear - PenetrationSlop;
                if (into <= 0.0)
                {
                    continue;
                }

                Remember(record, bone, -_wallNormal[slot] * _radius[bone], _wallNormal[slot]);
                ApplyPositional(
                    -1,
                    bone,
                    Vector3d.Zero,
                    Vector3d.Zero,
                    _wallNormal[slot],
                    Math.Min(into, budget));
            }

            SolveTriangles(bone, budget, record);
        }
    }

    // One contact, kept for the velocity pass -- including the speed the bone was already carrying into
    // the surface, which is the one thing that cannot be recovered afterwards.
    private void Remember(bool record, int bone, Vector3d arm, Vector3d normal)
    {
        if (!record || _contactCount >= _contactBone.Length)
        {
            return;
        }

        _contactBone[_contactCount] = bone;
        _contactArm[_contactCount] = arm;
        _contactNormal[_contactCount] = normal;
        _contactApproach[_contactCount] =
            Vector3d.Dot(_velocity[bone] + Vector3d.Cross(_spin[bone], arm), normal);
        _contactCount++;
    }

    // Minimise squared distance over both segment parameters. Alternating projections can
    // stop far from the contact on nearly parallel limbs. A zero-length axis is a sphere.
    internal static void ClosestPoints(
        Vector3d a0, Vector3d a1, Vector3d b0, Vector3d b1, out Vector3d a, out Vector3d b)
    {
        Vector3d u = a1 - a0;
        Vector3d v = b1 - b0;
        Vector3d offset = a0 - b0;
        double uu = u.LengthSquared;
        double vv = v.LengthSquared;
        double uv = Vector3d.Dot(u, v);
        double du = Vector3d.Dot(offset, u);
        double dv = Vector3d.Dot(offset, v);
        double determinant = (uu * vv) - (uv * uv);

        // Start on the infinite lines, then clamp to the nearest end and recompute
        // the opposite parameter. For parallel lines either end is a valid start.
        double s = determinant > 1e-12 * uu * vv
            ? Math.Clamp(((uv * dv) - (vv * du)) / determinant, 0.0, 1.0)
            : 0.0;
        double t = vv > 0.0 ? Math.Clamp(((uv * s) + dv) / vv, 0.0, 1.0) : 0.0;
        s = uu > 0.0 ? Math.Clamp(((uv * t) - du) / uu, 0.0, 1.0) : 0.0;
        a = a0 + (u * s);
        b = b0 + (v * t);
    }

    private void ContactPoints(int index, out Vector3d onFirst, out Vector3d onSecond)
    {
        RagdollPair pair = _pairs[index];
        CapsuleOf(pair.First, out Vector3d a0, out Vector3d a1, out _);
        CapsuleOf(pair.Second, out Vector3d b0, out Vector3d b1, out _);
        ClosestPoints(a0, a1, index < _socketStart ? b0 : b1, b1, out onFirst, out onSecond);
    }

    // A hand trapped between the floor and the ribs supports the ribs. The floor can
    // transmit a correction along its normal, never a sideways push across the floor.
    private Vector3d SupportNormal(int body, Vector3d push)
    {
        for (int i = 0; i < _contactCount; i++)
        {
            if (_contactBone[i] == body && Vector3d.Dot(_contactNormal[i], push) < -0.5)
            {
                return _contactNormal[i];
            }
        }

        return Vector3d.Zero;
    }

    // Bone against bone, so a corpse has a volume instead of folding flat through itself. Capsule
    // against capsule: the nearest points on the two straight sections, pushed apart if they are closer
    // than the two radii together.
    private double SolveSelfCollision(double step)
    {
        // Two moving limbs can close faster than a body against the floor. Allow
        // up to 4.5 m/s of relative correction, isolated from the recovered motion.
        double budget = 3.0 * MaximumDepenetrationSpeed * step;
        double deepest = 0.0;

        for (int i = 0; i < _pairs.Length; i++)
        {
            RagdollPair pair = _pairs[i];
            if (Sleeping(pair.First) && Sleeping(pair.Second))
            {
                continue;
            }

            // Reject distant pairs before rotating either capsule into world space.
            double wanted = _radius[pair.First] + _radius[pair.Second];
            double reach = _halfLength[pair.First] + _halfLength[pair.Second] + wanted;
            if (Vector3d.DistanceSquared(_position[pair.First], _position[pair.Second]) > reach * reach)
            {
                if (_allowance > 0.0)
                {
                    _seedOverlap[i] = 0.0;
                }

                continue;
            }

            ContactPoints(i, out Vector3d onFirst, out Vector3d onSecond);
            Vector3d apart = onFirst - onSecond;
            double distance = apart.Length;
            if (distance >= wanted)
            {
                _seedOverlap[i] = 0.0;
                continue;
            }

            if (_allowance > 0.0 && _seedOverlap[i] > 0.0)
            {
                _seedOverlap[i] = Math.Min(_seedOverlap[i], (wanted - distance) / _allowance);
                wanted -= _seedOverlap[i] * _allowance;
            }

            Vector3d normal;
            if (distance > 1e-8)
            {
                normal = apart / distance;
            }
            else
            {
                // Even coincident axes need a separating direction.
                Vector3d previous = _priorPosition[pair.First] - _priorPosition[pair.Second];
                Vector3d cross = Vector3d.Cross(Turned(pair.First, _aim[pair.First]), Turned(pair.Second, _aim[pair.Second]));
                if (cross.LengthSquared > 1e-12)
                {
                    normal = cross.Normalized();
                    if (Vector3d.Dot(previous, normal) < 0.0)
                    {
                        normal = -normal;
                    }
                }
                else
                {
                    normal = previous.LengthSquared > 0.0 ? previous.Normalized() : Vector3d.UnitX;
                }
            }

            Vector3d armA = onFirst - _position[pair.First];
            Vector3d armB = onSecond - _position[pair.Second];
            Vector3d relative = _velocity[pair.First] + Vector3d.Cross(_spin[pair.First], armA)
                - _velocity[pair.Second] - Vector3d.Cross(_spin[pair.Second], armB);
            double closing = -Vector3d.Dot(relative, normal);
            if (closing > 0.0)
            {
                double weight = GeneralizedMass(pair.First, armA, normal) + GeneralizedMass(pair.Second, armB, normal);
                Vector3d impulse = normal * (closing / weight);
                ApplyVelocityImpulse(pair.First, armA, impulse);
                ApplyVelocityImpulse(pair.Second, armB, -impulse);
            }

            double depth = wanted - distance;
            deepest = Math.Max(deepest, depth);
            double correction = Math.Min(depth, budget);
            Vector3d supportA = SupportNormal(pair.First, normal);
            Vector3d supportB = SupportNormal(pair.Second, -normal);
            if ((supportA != Vector3d.Zero) != (supportB != Vector3d.Zero))
            {
                bool under = supportA != Vector3d.Zero;
                Vector3d support = under ? supportA : supportB;
                int top = under ? pair.Second : pair.First;
                Vector3d arm = under ? armB : armA;
                double projection = Vector3d.Dot(support, under ? -normal : normal);
                double weightA = GeneralizedMass(pair.First, armA, normal);
                double weightB = GeneralizedMass(pair.Second, armB, normal);
                double blocked = (under ? weightA : weightB) / (weightA + weightB);
                double lift = correction * projection * blocked;
                ApplyPositional(top, -1, arm, Vector3d.Zero, support, -lift);
                correction -= lift * projection;
            }

            ApplyPositional(pair.First, pair.Second, armA, armB, normal, -correction);
        }

        return deepest;
    }

    // The velocity pass removes approach speed and dissipates sliding at the point of contact.
    private void SolveContactVelocities()
    {
        for (int i = 0; i < _contactCount; i++)
        {
            int bone = _contactBone[i];
            Vector3d arm = _contactArm[i];
            Vector3d normal = _contactNormal[i];
            Vector3d point = _velocity[bone] + Vector3d.Cross(_spin[bone], arm);

            // The ground can push but cannot pull back a separating limb. Limit the friction
            // impulse by the normal impulse, so a grazing contact does not glue a foot in place.
            double wanted = Math.Max(-Restitution * _contactApproach[i], 0.0);
            double closing = wanted - Vector3d.Dot(point, normal);
            if (closing <= 0.0)
            {
                continue;
            }

            double support = closing / GeneralizedMass(bone, arm, normal);
            ApplyVelocityImpulse(bone, arm, normal * support);

            point = _velocity[bone] + Vector3d.Cross(_spin[bone], arm);
            Vector3d tangent = point - (normal * Vector3d.Dot(point, normal));
            double slip = tangent.Length;
            if (slip > 0.0)
            {
                Vector3d direction = tangent / slip;
                double stop = slip / GeneralizedMass(bone, arm, direction);
                double friction = IsPinned ? DraggedFriction : Friction;
                ApplyVelocityImpulse(bone, arm, -direction * Math.Min(stop, support * friction));
            }

            // And the twisting the sliding friction above cannot see -- a bone turning about the surface
            // it rests on has a contact point that is barely moving, so there is nothing for a velocity
            // at that point to oppose.
            _spin[bone] -= normal * (Vector3d.Dot(_spin[bone], normal) * TorsionalFriction);
        }
    }

    private void ApplyVelocityImpulse(int bone, Vector3d arm, Vector3d impulse)
    {
        if (Sleeping(bone))
        {
            return;
        }

        _velocity[bone] += impulse * _inverseMass[bone];
        _spin[bone] += RagdollSolver.Rotate(_inverseInertia[bone], Vector3d.Cross(arm, impulse));
    }
}
