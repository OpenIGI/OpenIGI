using OpenIGI.Core.Numerics;
using OpenIGI.Game.Physics;
using OpenIGI.Game.Weapons;
using Xunit;
using OpenIGI.Game.Igi1.Physics;

namespace OpenIGI.Game.Tests;

/// <summary>
/// Covers what a round does to the body it kills — that the throw follows the shot rather than a table
/// of canned falls.
/// </summary>
public sealed class RagdollImpulseTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0.9)]
    [InlineData(5, 0.5)]
    [InlineData(9, 0.1)]
    [InlineData(10, 0)]
    [InlineData(11, 0)]
    public void BlastMomentumFadesFromTheEpicentreToTheOuterEdge(double distance, double fraction)
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        double scale = 1.5;
        Vector3d offset = -Vector3d.UnitX * (distance * RagdollImpulse.UnitsPerMetre);
        Vector3d impulse = RagdollImpulse.BlastMomentum(offset, 10 * RagdollImpulse.UnitsPerMetre, scale);
        double full = RagdollImpulse.MomentumOf(rig, WeaponCategory.Grenade, scale);
        Assert.Equal(fraction * full, impulse.Length, 6);
        if (fraction > 0)
        {
            Assert.True(impulse.Z > 0);
            Assert.Equal(0, impulse.Y);
            Assert.True(distance == 0 ? impulse.X == 0 : impulse.X < 0);
        }
    }

    [Fact]
    public void ABlastWakesAnOldBodyAndAddsToItsMotionWithoutRevivingItsMuscles()
    {
        RagdollBody body = RagdollRig.Standing(RagdollRig.Rig());
        body.GoLimp();
        body.AddVelocity(Vector3d.UnitY * 40);
        for (int tick = 0; tick < RagdollBody.MaximumActiveTicks; tick++)
        {
            body.Step(RagdollWorld.Empty, substeps: 2, gravityScale: 0);
        }

        Assert.True(body.IsAtRest);
        Vector3d start = body.Centre;
        Blast(0, 1);
        Blast(100, 0);
        Blast(10, 1);
        Assert.True(body.IsAtRest);
        Blast(20, 1);
        Blast(20, 1);
        for (int tick = 0; tick < 3; tick++)
        {
            body.Step(RagdollWorld.Empty, substeps: 8, gravityScale: 0);
        }

        Assert.True(body.IsValid && body.IsLimp && !body.IsAtRest);
        Assert.Equal(RagdollBody.MaximumActiveTicks + 3, body.Age);
        Vector3d moved = body.Centre - start;
        Assert.True(moved.X > 0 && moved.Z > 0);
        Assert.Equal(0, moved.Y, 0.1);
        double full = RagdollImpulse.MomentumOf(body.Rig, WeaponCategory.ProximityMine, 1);
        // Two half-strength blasts give one full throw, less the solver's air drag.
        double undamped = 3 * full / body.Rig.TotalMass;
        Assert.InRange(moved.Length, undamped * 0.99, undamped);

        void Blast(double reach, double scale) =>
            body.AddWholeBodyImpulse(RagdollImpulse.BlastMomentum(Vector3d.UnitX * 10, reach, scale));
    }

    [Fact]
    public void AHitAfterTheSleepDeadlineRestartsPhysicsWithoutRestartingTheFall()
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        RagdollBody body = RagdollRig.Standing(rig);
        // Coast without contacts until the solver reaches its hard sleep deadline.
        body.AddVelocity(Vector3d.UnitX * 40);
        for (int tick = 0; tick < RagdollBody.MaximumActiveTicks; tick++)
        {
            body.Step(RagdollWorld.Empty, substeps: 2, gravityScale: 0);
        }

        Assert.True(body.IsValid && body.IsAtRest);
        Assert.Equal(RagdollBody.MaximumActiveTicks, body.Age);
        int head = rig.BodyOf(RagdollRig.Head);
        body.AddBodyImpulse(head, Vector3d.Zero, Vector3d.Zero);
        Assert.True(body.IsAtRest);

        Vector3d start = body.Centre;
        Quaternion32 facing = body.OrientationOf(RagdollRig.Head);
        double momentum = RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 1);
        body.AddBodyImpulse(head, Vector3d.UnitY * momentum, Vector3d.UnitX * rig.BodyAt(head).Radius);
        Assert.False(body.IsAtRest);
        for (int tick = 0; tick < 3; tick++)
        {
            body.Step(RagdollWorld.Empty, substeps: 8, gravityScale: 0);
        }

        Assert.Equal(RagdollBody.MaximumActiveTicks + 3, body.Age);
        Assert.Equal(start.X, body.Centre.X, 0.1);
        Assert.True(body.Centre.Y > start.Y);
        Assert.NotEqual(facing, body.OrientationOf(RagdollRig.Head));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void HittingOppositeSidesOfTheHeadTurnsItInOppositeDirections(int side)
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        RagdollBody body = RagdollRig.Standing(rig);
        body.CapsuleOf(rig.BodyOf(RagdollRig.Head), out Vector3d a, out Vector3d b, out double radius);
        Vector3d point = ((a + b) * 0.5) + (Vector3d.UnitX * (side * radius * 0.5));
        RagdollImpulse.HitCorpse(body, RagdollRig.Head, point, Vector3d.UnitY, WeaponCategory.Pistol, 1, 1);
        body.Step(RagdollWorld.Empty, substeps: 8, gravityScale: 0);

        Assert.True(body.OrientationOf(RagdollRig.Head).Z * side > 0);
    }

    [Theory]
    [InlineData(0, 0.4)]
    [InlineData(1, -1.0)]
    public void DownwardShotsReboundOnlyAgainstANearbyFloor(double clearance, double verticalShare)
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        RagdollBody body = RagdollRig.Standing(rig);
        body.CapsuleOf(rig.BodyOf(RagdollRig.Chest), out Vector3d a, out Vector3d b, out double radius);
        double floor = Math.Min(a.Z, b.Z) - radius - (clearance * RagdollImpulse.UnitsPerMetre);
        Vector3d start = body.Centre;
        RagdollImpulse.HitCorpse(body, RagdollRig.Chest, (a + b) * 0.5, -Vector3d.UnitZ,
            WeaponCategory.Gun, 1, 1, RagdollWorld.Plane(floor));

        // Measure the impulse alone, before the next floor contact can change it.
        body.Step(RagdollWorld.Empty, substeps: 8, gravityScale: 0);
        double speed = (body.Centre.Z - start.Z) * RagdollImpulse.TicksPerSecond / RagdollImpulse.UnitsPerMetre;
        Assert.Equal(6.8 * 1.65 * verticalShare, speed * rig.TotalMass, 0.02);
    }

    [Theory]
    [InlineData(WeaponCategory.Pistol, 1, 1, 1.0, 2.9)]
    [InlineData(WeaponCategory.Gun, 1, 1, 0.5, 3.4)]
    [InlineData(WeaponCategory.Shotgun, 8, 1, 1.0, 1.6)]
    [InlineData(WeaponCategory.Shotgun, 8, 8, 1.0, 12.8)]
    public void FollowUpShotsBoostOnlyTheMomentumOfProjectilesThatLanded(
        WeaponCategory category, int pellets, int hits, double scale, double expected)
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        RagdollBody body = RagdollRig.Standing(rig);
        Vector3d start = body.Centre;
        Vector3d point = body.PositionOf(RagdollRig.Chest);
        for (int i = 0; i < hits; i++)
        {
            RagdollImpulse.HitCorpse(body, RagdollRig.Chest, point, Vector3d.UnitY, category, pellets, scale);
        }

        body.Step(RagdollWorld.Empty, substeps: 8, gravityScale: 0);
        double speed = (body.Centre.Y - start.Y) * RagdollImpulse.TicksPerSecond / RagdollImpulse.UnitsPerMetre;
        Assert.Equal(1.65 * expected, speed * rig.TotalMass, 0.02);
    }

    [Theory]
    [InlineData(RagdollRig.Head)]
    [InlineData(RagdollRig.Chest)]
    [InlineData(RagdollRig.LeftHand)]
    public void RifleMomentumIsConservedAcrossTheWholeRig(int bone)
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        RagdollBody body = RagdollRig.Standing(rig);
        Vector3d start = body.Centre;
        double momentum = RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 1.0);
        RagdollImpulse.Apply(body, bone, Vector3d.UnitY, momentum);
        body.Step(RagdollWorld.Empty, substeps: 8, gravityScale: 0.0);

        double speed = (body.Centre.Y - start.Y) * RagdollImpulse.TicksPerSecond / RagdollImpulse.UnitsPerMetre;
        Assert.Equal(6.8, speed * rig.TotalMass, 0.02);
    }

    /// <summary>The body is thrown the way the round was travelling, not the way it was facing.</summary>
    [Theory]
    [InlineData(1.0, 0.0, 0.0)]
    [InlineData(-1.0, 0.0, 0.0)]
    [InlineData(0.0, 1.0, 0.0)]
    [InlineData(0.0, 0.0, -1.0)]
    public void ABodyIsThrownAlongTheRound(double x, double y, double z)
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        RagdollBody body = RagdollRig.Standing(rig);
        Vector3d start = body.PositionOf(RagdollRig.Chest);
        Vector3d travel = new(x, y, z);

        RagdollImpulse.Apply(
            body, RagdollRig.Chest, travel, RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 1.0));
        body.Step(RagdollWorld.Empty, substeps: 8);

        Vector3d moved = body.PositionOf(RagdollRig.Chest) - start;
        Assert.True(
            Vector3d.Dot(moved.Normalized(), travel.Normalized()) > 0.5,
            $"The body went {moved} for a round travelling {travel}.");
    }

    /// <summary>A more powerful weapon throws a body further, in the order the real momenta run.</summary>
    /// <remarks>
    /// This is the part of the model that is genuinely physical: the relative magnitudes are exterior
    /// ballistics, so a shotgun beats a rifle beats a pistol beats a knife without any of it being
    /// authored.
    /// </remarks>
    [Fact]
    public void AMorePowerfulWeaponThrowsABodyFurther()
    {
        RagdollSkeleton rig = RagdollRig.Rig();

        double ThrowDistance(WeaponCategory category)
        {
            RagdollBody body = RagdollRig.Standing(rig);
            Vector3d start = body.PositionOf(RagdollRig.Chest);
            RagdollImpulse.Apply(
                body,
                RagdollRig.Chest,
                new Vector3d(0.0, 1.0, 0.0),
                RagdollImpulse.MomentumOf(rig, category, 1.0));
            body.Step(RagdollWorld.Empty, substeps: 8);
            return Vector3d.Distance(start, body.PositionOf(RagdollRig.Chest));
        }

        double knife = ThrowDistance(WeaponCategory.Knife);
        double pistol = ThrowDistance(WeaponCategory.Pistol);
        double rifle = ThrowDistance(WeaponCategory.Gun);
        double shotgun = ThrowDistance(WeaponCategory.Shotgun);

        Assert.True(knife < pistol, $"knife {knife:F0} vs pistol {pistol:F0}");
        Assert.True(pistol < rifle, $"pistol {pistol:F0} vs rifle {rifle:F0}");
        Assert.True(rifle < shotgun, $"rifle {rifle:F0} vs shotgun {shotgun:F0}");
    }

    /// <summary>The player's own multiplier scales the whole thing, and zero means the body simply falls.</summary>
    [Fact]
    public void TheForceMultiplierScalesTheThrowAndZeroRemovesIt()
    {
        RagdollSkeleton rig = RagdollRig.Rig();

        Assert.Equal(0.0, RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 0.0));
        Assert.Equal(
            RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 1.0) * 2.0,
            RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 2.0),
            1e-6);
    }

    /// <summary>
    /// The bone the round went through takes the most of it, and the rest of the body less the further
    /// it is — so a head shot snaps the head and a leg shot drops the body onto that leg.
    /// </summary>
    [Fact]
    public void TheStruckBoneTakesTheMostOfIt()
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        RagdollBody body = RagdollRig.Standing(rig);

        Vector3d headStart = body.PositionOf(RagdollRig.Head);
        Vector3d footStart = body.PositionOf(RagdollRig.LeftFoot);

        RagdollImpulse.Apply(
            body,
            RagdollRig.Head,
            new Vector3d(0.0, 1.0, 0.0),
            RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 1.0));
        body.Step(RagdollWorld.Empty, substeps: 8);

        double head = Vector3d.Distance(headStart, body.PositionOf(RagdollRig.Head));
        double foot = Vector3d.Distance(footStart, body.PositionOf(RagdollRig.LeftFoot));

        Assert.True(head > foot, $"the head moved {head:F0} and a foot {foot:F0}");
    }

    /// <summary>A rifle kill drops a standing body near where it stood, falling the way the round went.</summary>
    /// <remarks>
    /// <para>
    /// <b>A man shot dead crumples; he does not fly.</b> A 7.62 round carries about 6.8 N·s, a tenth of a
    /// metre a second on an eighty-kilogram body. The old model multiplied that forty-five-fold and threw
    /// every guard a metre and a half backwards, which is the cartoon this replaces.
    /// </para>
    /// <para>
    /// It still has to <em>read</em> as a hit: the body goes down on the side away from the shooter, and
    /// a standing guard is in contact with the floor at the instant the round arrives, so nothing that
    /// damps a body on contact may take the knock straight back off him.
    /// </para>
    /// </remarks>
    [Fact]
    public void ARifleKillDropsTheBodyNearWhereItStood()
    {
        (double carried, double along) = Shot(WeaponCategory.Gun);

        Assert.True(carried < 1.2 * 4096.0, $"The body was thrown {carried / 4096.0:F2} m.");
        Assert.True(along > 0.0, "The body did not go the way the round did.");
    }

    /// <summary>A shotgun at close range throws a body harder than a rifle round does.</summary>
    /// <remarks>
    /// The relative momenta are the weapons' real ones, so the ordering is physical even though the
    /// scale on top of them is a choice.
    /// </remarks>
    [Fact]
    public void AShotgunThrowsABodyFurtherThanARifle()
    {
        (double rifle, _) = Shot(WeaponCategory.Gun);
        (double shotgun, double along) = Shot(WeaponCategory.Shotgun);

        Assert.True(shotgun > rifle, $"The shotgun carried it {shotgun:F0}, the rifle {rifle:F0}.");
        Assert.True(along > 0.0);
    }

    // A standing body, feet on the floor, shot in the chest from behind along +Y at the default force,
    // and how far its centre of mass ended up across the floor and along the round.
    private static (double Carried, double Along) Shot(WeaponCategory category)
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        RagdollWorld plane = RagdollWorld.Plane(0.0);
        RagdollBody body = RagdollRig.Standing(rig, new Vector3d(0.0, 0.0, 2_400.0));
        Vector3d start = body.Centre;

        RagdollImpulse.Apply(
            body,
            RagdollRig.Chest,
            new Vector3d(0.0, 1.0, 0.0),
            RagdollImpulse.MomentumOf(rig, category, 1.0));

        for (int tick = 0; tick < 300 && !body.IsAtRest; tick++)
        {
            body.Step(plane, substeps: 8);
        }

        Vector3d moved = body.Centre - start;
        return (Math.Sqrt((moved.X * moved.X) + (moved.Y * moved.Y)), moved.Y);
    }

    /// <summary>A round with no direction at all does nothing rather than throwing the body somewhere.</summary>
    [Fact]
    public void ARoundWithNoDirectionDoesNothing()
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        RagdollBody body = RagdollRig.Standing(rig);
        Vector3d start = body.PositionOf(RagdollRig.Chest);

        RagdollImpulse.Apply(
            body, RagdollRig.Chest, Vector3d.Zero, RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 1.0));

        Assert.Equal(start, body.PositionOf(RagdollRig.Chest));
    }

    /// <summary>An unnamed bone pushes the body as a whole, rather than throwing or refusing.</summary>
    /// <remarks>
    /// <c>HumanHit.Bone</c> is <c>-1</c> when the body was not posed and no bone could be named, which is
    /// ordinary rather than exceptional.
    /// </remarks>
    [Fact]
    public void AnUnnamedBonePushesTheBodyAsAWhole()
    {
        RagdollSkeleton rig = RagdollRig.Rig();
        RagdollBody body = RagdollRig.Standing(rig);
        Vector3d start = body.PositionOf(RagdollRig.Pelvis);

        RagdollImpulse.Apply(
            body, -1, new Vector3d(0.0, 1.0, 0.0), RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 1.0));
        body.Step(RagdollWorld.Empty, substeps: 8);

        Assert.True(body.PositionOf(RagdollRig.Pelvis).Y > start.Y);
    }
}
