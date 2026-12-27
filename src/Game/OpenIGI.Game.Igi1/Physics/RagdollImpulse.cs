using OpenIGI.Core.Numerics;
using OpenIGI.Game.Physics;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Igi1.Physics;

/// <summary>
/// What rounds and blasts do to a body at death and on subsequent hits.
/// </summary>
/// <remarks>Follow-up shots amplify the local impulse. Blast pressure acts over the whole body.</remarks>
public static class RagdollImpulse
{
    /// <summary>Engine units in a metre.</summary>
    public const double UnitsPerMetre = WorldUnits.PerMetre;

    /// <summary>Simulation ticks in a second.</summary>
    public const double TicksPerSecond = 30.0;

    /// <summary>Blast pressure acts over a wider area than a projectile impact.</summary>
    private const double BlastScale = 4.0;

    /// <summary>How much of the impulse survives each hop away from the bone that was struck.</summary>
    /// <remarks>
    /// The struck bone takes the most of it and its neighbours progressively less, so a body reacts as a
    /// body. Giving the whole impulse to one bone flails that limb about on the end of the torso;
    /// spreading it evenly makes every hit read the same wherever it landed.
    /// </remarks>
    public const double SpreadPerHop = 0.55;

    /// <summary>Beyond how many hops a bone is left out of it entirely.</summary>
    public const int SpreadReach = 6;

    /// <summary>How much of the momentum moves the whole body rather than the part that was hit.</summary>
    /// <remarks>
    /// <para>
    /// Three tenths, down from seven: a round moves the part it goes through first, and the rest of the
    /// body only through the joints. A large uniform share made every hit a shove of the whole man.
    /// </para>
    /// <para> A round genuinely does two things to a body — it moves all of it, and it snaps the
    /// bit it went through — and the split matters because the two behave completely differently under
    /// the rig's masses. The body-wide share is applied as a <em>velocity</em>, so every particle gets
    /// the same one and the corpse travels as a piece; the local share is applied as a
    /// <em>momentum</em>, so a light limb takes far more of it than the trunk does.
    /// </para>
    /// <para>
    /// Giving the whole thing to the local term is what makes a ragdoll look like a rag: a rifle round
    /// carrying enough momentum to visibly throw eighty kilograms will throw a two-kilogram forearm at a
    /// speed nothing about the shot justifies.
    /// </para>
    /// </remarks>
    public const double BodyShare = 0.3;

    /// <summary>How much an explosion lifts a body, as a fraction of its push.</summary>
    /// <remarks>
    /// A blast at the ground pushes up as well as out — the ground it goes off against reflects it — so a
    /// body caught by one leaves its feet rather than sliding along the floor.
    /// </remarks>
    public const double BlastLift = 0.5;

    /// <summary>The momentum a weapon's projectile carries, in newton-seconds.</summary>
    /// <param name="category">The weapon type that fired.</param>
    /// <returns>The momentum.</returns>
    /// <remarks>
    /// Ordinary exterior ballistics for the classes of weapon this game ships, not values read from the
    /// game's own data — the original has no such quantity, because nothing in it is ever pushed by a
    /// round. A 9 mm side-arm is about 2.9, a rifle round about 6.8, a shotgun's whole charge about 12.8,
    /// and a grenade at the body an order more than any of them.
    /// </remarks>
    public static double NewtonSecondsOf(WeaponCategory category) => category switch
    {
        WeaponCategory.Pistol => 2.9,
        WeaponCategory.Gun => 6.8,
        WeaponCategory.Shotgun => 12.8,
        WeaponCategory.Knife => 0.5,
        WeaponCategory.Grenade => 40.0,
        WeaponCategory.ProximityMine => 40.0,
        _ => 3.0,
    };

    /// <summary>The momentum a shot delivers, in the solver's own units.</summary>
    /// <param name="rig">The rig being hit, whose masses the momentum is measured against.</param>
    /// <param name="category">The weapon that fired.</param>
    /// <param name="scale">The player's own multiplier — <c>g_ragdoll_force</c>.</param>
    /// <returns>The momentum, in kilogram engine-units per tick.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="rig"/> is <see langword="null"/>.</exception>
    public static double MomentumOf(RagdollSkeleton rig, WeaponCategory category, double scale)
    {
        ArgumentNullException.ThrowIfNull(rig);
        return ScaledMomentum(category, scale);
    }

    private static double ScaledMomentum(WeaponCategory category, double scale)
    {
        double multiplier = category is WeaponCategory.Grenade or WeaponCategory.ProximityMine ? BlastScale : 1.0;
        return NewtonSecondsOf(category) * multiplier * scale * UnitsPerMetre / TicksPerSecond;
    }

    private static Vector3d BlastDirection(Vector3d direction) =>
        (direction + (Vector3d.UnitZ * BlastLift)).Normalized();

    // Pressure fades over the whole reach, even for a mine with no damage falloff. Compute it
    // before creating a rig so a blast outside the death pose leaves the animation alone.
    internal static Vector3d BlastMomentum(Vector3d offset, double reach, double scale)
    {
        double distance = offset.Length;
        if (!(distance < reach) || scale <= 0.0)
        {
            return Vector3d.Zero;
        }

        Vector3d direction = distance > 0.0 ? offset / distance : Vector3d.UnitZ;
        double strength = scale * (1.0 - (distance / reach));
        return BlastDirection(direction) * ScaledMomentum(WeaponCategory.Grenade, strength);
    }

    // Give follow-up rounds a sharper local reaction, independent of the fall and blast tuning.
    private const double CorpseShotScale = 1.65;

    internal static void HitCorpse(RagdollBody body, int bone, Vector3d point, Vector3d direction,
        WeaponCategory category, int bulletsPerRound, double scale, RagdollWorld? world = null, bool settledClip = false)
    {
        if (!body.IsValid || scale <= 0 || direction.LengthSquared <= 0)
        {
            return;
        }

        int struck = bone >= 0 && bone < body.BoneCount ? body.Rig.BodyOf(bone) : body.NearestBody(point, out _);
        double momentum = MomentumOf(body.Rig, category, scale * CorpseShotScale) / Math.Max(1, bulletsPerRound);
        Vector3d arm = body.ImpactArm(struck, point);
        if (world is not null && direction.Z < 0 && body.NearFloor(world, struck, 0.12 * UnitsPerMetre))
        {
            // A steep shot at a grounded limb would spend nearly all its impulse driving into
            // the floor. Return some as rebound and keep the tangential motion along the shot.
            arm -= direction * Vector3d.Dot(arm, direction);
            direction = new Vector3d(direction.X, direction.Y, -0.4 * direction.Z);
        }

        Vector3d impulse = direction * momentum;
        body.WakeForShot(struck, settledClip);
        if (body.Rig.Profile.IsHuman && body.Rig.BoneOf(struck) is HumanRagdollProfile.LeftHand or HumanRagdollProfile.RightHand
            or HumanRagdollProfile.LeftFoot or HumanRagdollProfile.RightFoot)
        {
            // Spread a hit at the end of a limb across the wrist or ankle. Putting the full
            // kick into a half-kilogram hand makes it spin into the joint stop in one step.
            int parent = body.Rig.ParentOf(struck);
            body.ApplyBodyImpulse(parent, impulse * 0.55, body.ImpactArm(parent, body.PositionOf(body.Rig.BoneOf(struck))));
            impulse *= 0.45;
        }

        body.ApplyBodyImpulse(struck, impulse, arm);
    }

    /// <summary>Pushes a body with the round that killed it.</summary>
    /// <param name="body">The body to push.</param>
    /// <param name="bone">The bone the round went through; <c>-1</c> pushes the root instead.</param>
    /// <param name="travel">The round's own line, from the muzzle towards where it ended.</param>
    /// <param name="momentum">What <see cref="MomentumOf"/> returned.</param>
    /// <param name="blast">Whether it was an explosion, which lifts as well as pushes.</param>
    /// <param name="at">
    /// Where the round met the body, in world units, or <see langword="null"/> to push the struck bone's
    /// body at its centre. Given a point, the body nearest it takes the round there, off its centre, so a
    /// round high in the back pitches the trunk forwards rather than shoving it along.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="body"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// <para>
    /// The direction is the round's, unchanged and un-flattened: a shot from above drives a body down
    /// into the floor and a shot from below lifts it, which is the whole difference between this and a
    /// canned fall that only ever knows front from back.
    /// </para>
    /// <para>
    /// The local shares are <b>normalized</b>, so the momentum the body actually receives is the
    /// momentum that was asked for however many bones the rig happens to have. Without that a
    /// thirty-three-bone soldier is thrown three times as hard as a sixteen-bone one by the same round.
    /// </para>
    /// </remarks>
    public static void Apply(
        RagdollBody body, int bone, Vector3d travel, double momentum, bool blast = false, Vector3d? at = null)
    {
        ArgumentNullException.ThrowIfNull(body);

        Vector3d direction = travel.Normalized();
        if (direction.LengthSquared <= 0.0 || momentum == 0.0)
        {
            return;
        }

        if (blast)
        {
            body.AddWholeBodyImpulse(BlastDirection(direction) * momentum);
            return;
        }

        // The throw: the same velocity for every particle, so the corpse travels as one piece.
        body.AddVelocity(direction * (momentum * BodyShare / body.Rig.TotalMass));

        int struck = bone >= 0 && bone < body.BoneCount ? body.Rig.BodyOf(bone) : 0;
        Vector3d arm = Vector3d.Zero;
        if (at is { } point)
        {
            struck = body.NearestBody(point, out _);
            arm = body.ImpactArm(struck, point);
        }

        double total = 0.0;
        for (int other = 0; other < body.BodyCount; other++)
        {
            int hops = body.Rig.HopsBetween(struck, other);
            if (hops <= SpreadReach)
            {
                total += SimMath.Pow(SpreadPerHop, hops);
            }
        }

        if (total <= 0.0)
        {
            return;
        }

        // And the snap, around the bone it went through.
        double local = momentum * (1.0 - BodyShare) / total;
        for (int other = 0; other < body.BodyCount; other++)
        {
            int hops = body.Rig.HopsBetween(struck, other);
            if (hops <= SpreadReach)
            {
                body.AddBodyImpulse(
                    other, direction * (local * SimMath.Pow(SpreadPerHop, hops)), other == struck ? arm : Vector3d.Zero);
            }
        }
    }
}
