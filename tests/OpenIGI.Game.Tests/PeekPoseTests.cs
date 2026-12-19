using OpenIGI.Core.Numerics;
using OpenIGI.Formats;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;
using Xunit.Abstractions;

namespace OpenIGI.Game.Tests;

/// <summary>
/// The peek from cover built in code on a human rig: crouched behind low cover the hips drop and the trunk bends over the planted
/// feet, leaned round a wall the eye goes out to the side, and all the way out the pose is the body's own.
/// </summary>
public sealed class PeekPoseTests(ITestOutputHelper output)
{
    private const float Metre = StickFigure.Metre;
    private const int Pelvis = StickFigure.Pelvis;
    private const int LeftKnee = StickFigure.LeftKnee;
    private const int LeftFoot = StickFigure.LeftFoot;
    private const int RightFoot = StickFigure.RightFoot;
    private const int Eye = StickFigure.Eye;

    private static readonly BodyFrame Unrotated = StickFigure.Unrotated;

    /// <summary>Crouched behind low cover, the hips drop, the trunk bends forward, the knees go forward and the feet stay put.</summary>
    [Fact]
    public void Crouched_the_hips_drop_over_planted_feet()
    {
        (BonePose standing, HumanRig rig) = Stick();

        BonePose crouched = PeekPose.Apply(standing, rig, new BodyPeek(PeekKind.Over, 0f), Unrotated);

        Assert.Equal(standing.Positions[Pelvis].Z - (PeekPose.DuckDrop * Metre), crouched.Positions[Pelvis].Z, 1f);
        AssertPlanted(standing, crouched);
        Assert.True(crouched.Positions[Eye].Z < standing.Positions[Eye].Z - (PeekPose.DuckDrop * Metre), "the trunk bends down over the hips");
        Assert.True(crouched.Positions[Eye].Y > standing.Positions[Eye].Y, "the trunk bends forward");
        Assert.True(crouched.Positions[LeftKnee].Y > 0.1f * Metre, "the knees bend forward");
    }

    /// <summary>Leaned out to either side, the eye goes out that way about as far as the mind reckons it does, and the feet stay put.</summary>
    /// <param name="kind">The side.</param>
    /// <param name="way">Its sign, along the body's right.</param>
    [Theory]
    [InlineData(PeekKind.Right, 1f)]
    [InlineData(PeekKind.Left, -1f)]
    public void Leaned_the_eye_goes_out_to_the_side(PeekKind kind, float way)
    {
        (BonePose standing, HumanRig rig) = Stick();

        BonePose leaned = PeekPose.Apply(standing, rig, new BodyPeek(kind, 1f), Unrotated);

        float side = (leaned.Positions[Eye].X - standing.Positions[Eye].X) / Metre;
        output.WriteLine($"{kind}: eye out {side:0.000} m; the mind reckons {PeekPose.LeanEyeReach:0.000} m");
        Assert.Equal(way * PeekPose.LeanEyeReach, side, 0.05f);
        AssertPlanted(standing, leaned);
    }

    /// <summary>All the way out of low cover, or not in cover at all, the pose is the body's own.</summary>
    [Fact]
    public void All_the_way_out_the_pose_is_the_bodys_own()
    {
        (BonePose standing, HumanRig rig) = Stick();

        Assert.Same(standing, PeekPose.Apply(standing, rig, new BodyPeek(PeekKind.Over, 1f), Unrotated));
        Assert.Same(standing, PeekPose.Apply(standing, rig, new BodyPeek(PeekKind.Left, 0f), Unrotated));
        Assert.Same(standing, PeekPose.Apply(standing, rig, default, Unrotated));
    }

    /// <summary>Halfway out, the body is eased: less than half crouched at a quarter, more than half at three quarters.</summary>
    [Fact]
    public void The_peek_is_eased()
    {
        (BonePose standing, HumanRig rig) = Stick();
        float Drop(float amount) =>
            (standing.Positions[Pelvis].Z - PeekPose.Apply(standing, rig, new BodyPeek(PeekKind.Over, amount), Unrotated).Positions[Pelvis].Z) / (PeekPose.DuckDrop * Metre);

        Assert.InRange(Drop(0.75f), 0.01f, 0.25f);
        Assert.InRange(Drop(0.25f), 0.75f, 0.99f);
    }

    /// <summary>On the first game's own human rig, the lean puts the eye bone out as far as the mind reckons, and the crouch takes it down to a metre.</summary>
    [RequiresGameDataFact]
    public void On_the_first_games_rig_the_eye_goes_where_the_mind_reckons()
    {
        BoneAnimationSet set = AnimationSetExtensions.Read(
            AssetFormatProfile.Igi1,
            File.ReadAllBytes(Path.Combine(GameData.RequireRoot(), "common", "anims", "000.iff")));
        HumanRig rig = HumanRigFinder.Find(set.Skeleton)!;
        BoneObject body = new(set);
        body.Play(0, 2);
        BonePose standing = body.Pose(null, body.SampleRootMotion());
        int eye = HumanAttachPoints.AiEye;

        BonePose leaned = PeekPose.Apply(standing, rig, new BodyPeek(PeekKind.Right, 1f), Unrotated);
        BonePose crouched = PeekPose.Apply(standing, rig, new BodyPeek(PeekKind.Over, 0f), Unrotated);

        float side = (leaned.Positions[eye].X - standing.Positions[eye].X) / Metre;
        float low = (crouched.Positions[eye].Z - Feet(standing, rig)) / Metre;
        output.WriteLine($"eye standing {(standing.Positions[eye].Z - Feet(standing, rig)) / Metre:0.00} m up; leaned out {side:0.00} m; crouched {low:0.00} m up");
        Assert.Equal(PeekPose.LeanEyeReach, side, 0.1f);
        Assert.True(low < 1.05f, $"crouched, the eye is {low:0.00} m up");
        AssertPlanted(standing, crouched, rig.LeftLeg.End, rig.RightLeg.End);
    }

    private static float Feet(BonePose pose, HumanRig rig) => Math.Min(pose.Positions[rig.LeftLeg.End].Z, pose.Positions[rig.RightLeg.End].Z);

    private static void AssertPlanted(BonePose before, BonePose after, int left = LeftFoot, int right = RightFoot)
    {
        foreach (int foot in (ReadOnlySpan<int>)[left, right])
        {
            Assert.True((after.Positions[foot] - before.Positions[foot]).Length < 0.01f * Metre, $"foot {foot} moved {(after.Positions[foot] - before.Positions[foot]).Length / Metre:0.000} m");
            Matrix3f turn = after.Rotations[foot] * before.Rotations[foot].Transposed();
            Assert.True(turn.M11 + turn.M22 + turn.M33 > 2.99f, $"foot {foot} turned");
        }
    }

    private static (BonePose Pose, HumanRig Rig) Stick() => StickFigure.Standing();
}
