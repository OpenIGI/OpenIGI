using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Presentation.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class WeaponInspectionTests
{
    private static readonly InspectableWeapon Wire = new("WEAPON_ID_GARROTE", WeaponCategory.Garrote);

    [Fact]
    public void EveryFamilyMovesAndReturnsToIdleWithoutChangingThePlayerEye()
    {
        Camera3D eye = new(new Vector3d(300, -170, 42), Camera3D.LookRotation(.75f, -.3f));
        foreach (WeaponCategory category in Enum.GetValues<WeaponCategory>())
        {
            WeaponInspection animation = new();
            InspectableWeapon item = new("custom", category);
            Assert.Null(animation.Update(eye, item, false, 50));
            var first = animation.Update(eye, item, true, 100);
            Assert.Equal(eye.Position, first!.Value.Eye.Position);
            var held = animation.Update(eye, item, false, 900);
            Assert.True((held!.Value.Eye.Position - eye.Position).Length > .001);
            Assert.Equal(1f, held.Value.Eye.Orientation.Row3.Length, 5);
            Assert.Null(animation.Update(eye, item, false, 4600));
            Assert.False(animation.Active);
        }
    }

    [Fact]
    public void WireGathersAndPullsTwiceAtBothTickAndDisplayRates()
    {
        foreach (int step in new[] { 7, 33, 66 })
        {
            WeaponInspection animation = new();
            int pulls = 0;
            bool slack = false;
            for (int time = 0; time < 2450; time += step)
            {
                var frame = animation.Update(Camera3D.Default, Wire, time == 0, time);
                float spread = frame!.Value.Spread;
                slack |= spread < -.03f;
                if (spread > .02f && slack)
                {
                    pulls++;
                    slack = false;
                }
            }

            Assert.Equal(2, pulls);
            Assert.Null(animation.Update(Camera3D.Default, Wire, false, 2450));
        }
    }

    [Fact]
    public void ActionAndEquipmentChangeInterruptWithoutRestarting()
    {
        WeaponInspection animation = new();
        Camera3D eye = Camera3D.Default;
        Assert.NotNull(animation.Update(eye, Wire, true, 0));
        Assert.Null(animation.Update(eye, null, false, 300));
        Assert.Null(animation.Update(eye, Wire, false, 400));
        Assert.NotNull(animation.Update(eye, Wire, true, 500));
        Assert.Null(animation.Update(eye, new InspectableWeapon("GLOCK", WeaponCategory.Pistol), false, 600));
        Assert.False(animation.Active);
    }

    [Fact]
    public void SecondPressLowersFromTheCurrentPose()
    {
        WeaponInspection animation = new();
        Camera3D eye = Camera3D.Default;
        animation.Update(eye, Wire, true, 0);
        var pose = animation.Update(eye, Wire, false, 600);
        Assert.Equal(pose, animation.Update(eye, Wire, true, 600));
        Assert.InRange(animation.Update(eye, Wire, false, 720)!.Value.Spread, .001f, pose!.Value.Spread);
        Assert.Null(animation.Update(eye, Wire, false, 840));
    }

    [Fact]
    public void HoldingRepeatsWithoutCutsAndReleasingCompletesTheExit()
    {
        foreach (WeaponCategory category in Enum.GetValues<WeaponCategory>())
        {
            WeaponInspection animation = new();
            InspectableWeapon item = new("custom", category);
            InspectionFrame previous = animation.Update(Camera3D.Default, item, true, 0, true)!.Value;
            for (int time = 10; time <= 12500; time += 10)
            {
                InspectionFrame next = animation.Update(Camera3D.Default, item, false, time, true)!.Value;
                Assert.InRange((next.Hands.Travel - previous.Hands.Travel).Length, 0, .009f);
                Assert.InRange((next.Eye.Position - previous.Eye.Position).Length, 0, .05);
                Assert.InRange(MathF.Abs(next.Spread - previous.Spread), 0, .009f);
                previous = next;
            }

            Assert.Equal(previous, animation.Update(Camera3D.Default, item, false, 12500));
            Assert.Null(animation.Update(Camera3D.Default, item, false, 18000));
        }
    }

    [Fact]
    public void ReleaseRegripAndAlternatePresentationFollowTheSameWeapon()
    {
        WeaponInspection animation = new();
        InspectableWeapon rifle = new("WEAPON_ID_AK47", WeaponCategory.Gun);
        Camera3D eye = Camera3D.Default;
        animation.Update(eye, rifle, true, 0);
        InspectionFrame first = animation.Update(eye, rifle, false, 900)!.Value;
        Assert.True(first.Hands.Open > .3f);
        Assert.True(first.Hands.Travel.Length > .02f);
        Assert.Equal(default, animation.Update(eye, rifle, false, 3000)!.Value.Hands);
        Assert.Null(animation.Update(eye, rifle, false, 4000));
        animation.Update(eye, rifle, true, 4100);
        InspectionFrame reverse = animation.Update(eye, rifle, false, 5000)!.Value;
        Assert.NotEqual(first.Eye, reverse.Eye);
        Assert.Equal(reverse, animation.Update(eye, rifle, true, 5000));
        Assert.InRange(animation.Update(eye, rifle, false, 5120)!.Value.Hands.Open, .01f, reverse.Hands.Open);
        Assert.Null(animation.Update(eye, rifle, false, 5240));
    }

    [Fact]
    public void TwinWeaponsStayInBothHandsEvenWhenClassifiedAsPistols()
    {
        WeaponInspection animation = new();
        InspectableWeapon item = new("WEAPON_ID_UZIX2", WeaponCategory.Pistol);
        animation.Update(Camera3D.Default, item, true, 0);
        InspectionHands hands = animation.Update(Camera3D.Default, item, false, 1300)!.Value.Hands;
        Assert.Equal(default, hands.Travel);
        Assert.Equal(default, hands.Angles);
    }

    [Fact]
    public void SequelSleeveRootStaysInTheSamePlaceInViewSpace()
    {
        Camera3D eye = new(new Vector3d(12, -43, 4), Camera3D.LookRotation(.73f, -.21f));
        Vector3d origin = eye.Position * WorldUnits.PerMetre;
        Matrix3f orientation = Matrix3f.RotationZ(.6f);
        Vector3f root = new(100, -500, 300);
        BonePose body = BonePose.FromBones([Matrix3f.Identity], [root], [-1]);
        WeaponInspection animation = new();
        InspectableWeapon item = new("WEAPON_ID_AK47", WeaponCategory.Gun, CloseRig: true);
        animation.Update(eye, item, true, 0);
        Camera3D moved = animation.Update(eye, item, false, 1100)!.Value.Eye;
        BonePose result = InspectionArms.Solve(body, eye, moved, origin, orientation, 5, 6, anchorTorso: true);
        Vector3d View(Camera3D camera, BonePose pose)
        {
            Vector3f vertex = pose.Positions[0] + pose.Rotations[0].Transposed().Transform(new Vector3f(-120, 80, 20));
            Vector3d world = origin + orientation.Transposed().Transform(new Vector3d(vertex.X, vertex.Y, vertex.Z));
            return camera.Orientation.Transposed().Transform(world - (camera.Position * WorldUnits.PerMetre));
        }

        Assert.InRange((View(eye, body) - View(moved, result)).Length, 0, .002);
    }

    [Fact]
    public void InterleavedFingerChainsExtendWithoutMovingTheFiringGripOrChangingLengths()
    {
        Vector3f[] points = [new(-700, 0, 0), new(-800, 600, -600), new(-600, 1350, -350),
            new(700, 0, 0), new(800, 600, -600), new(600, 1350, -350),
            new(-600, 1500, -350), new(600, 1500, -350), new(-500, 1500, -350), new(500, 1500, -350),
            new(-500, 1500, -250), new(500, 1500, -250), new(-400, 1500, -250), new(400, 1500, -250)];
        int[] parents = [-1, 0, 1, -1, 3, 4, 2, 5, 2, 5, 6, 7, 8, 9];
        BonePose original = BonePose.FromBones(Enumerable.Repeat(Matrix3f.Identity, points.Length).ToArray(), points, parents);
        InspectionHands hands = new(new(-.03f, 0, -.05f), new(.15f, -.1f, 0), .54f, .22f);
        BonePose result = InspectionArms.Solve(original, Camera3D.Default, Camera3D.Default, default, Matrix3f.Identity, 2, 5, hands: hands);
        Assert.Equal(points[5], result.Positions[5]);
        Assert.NotEqual(points[2], result.Positions[2]);
        Assert.NotEqual(points[11], result.Positions[11]);
        Assert.Equal(points[13], result.Positions[13]);
        for (int i = 0; i < parents.Length; i++)
        {
            int parent = parents[i];
            if (parent < 0)
            {
                continue;
            }

            float before = (points[i] - points[parent]).Length;
            float after = (result.Positions[i] - result.Positions[parent]).Length;
            Assert.InRange(MathF.Abs(before - after), 0, .002f);
        }
    }

    [Fact]
    public void SleeveSolvePreservesBothBoneLengthsAndFingerOffsets()
    {
        Vector3f[] points = [new(-700, 0, 0), new(-800, 600, -600), new(-600, 1350, -350), new(-620, 1500, -360),
            new(700, 0, 0), new(800, 600, -600), new(600, 1350, -350), new(620, 1500, -360)];
        BonePose original = BonePose.FromBones(Enumerable.Repeat(Matrix3f.Identity, 8).ToArray(), points, [-1, 0, 1, 2, -1, 4, 5, 6]);
        Vector3f delta = new(115, 0, 0);
        Camera3D moved = new(new Vector3d(0, .02, -.08), Camera3D.LookRotation(.05f, 0));
        BonePose pose = InspectionArms.Solve(original, Camera3D.Default, moved, default, Matrix3f.Identity, 2, 6, delta);
        for (int i = 0; i < 8; i += 4)
        {
            Assert.Equal(points[i + 2] + (i == 0 ? -delta : delta), pose.Positions[i + 2]);
            Assert.Equal(points[i + 3] - points[i + 2], pose.Positions[i + 3] - pose.Positions[i + 2]);
            for (int j = i; j < i + 2; j++)
            {
                float before = (points[j] - points[j + 1]).Length;
                float after = (pose.Positions[j] - pose.Positions[j + 1]).Length;
                Assert.InRange(MathF.Abs(before - after), 0f, .002f);
            }
        }
    }
}
