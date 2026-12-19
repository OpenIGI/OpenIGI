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
/// A man taken aback, built in code on a human rig: his hips sink or step back over planted feet and his trunk bends and turns, his
/// arms with it, while his head keeps facing where it faced.
/// </summary>
public sealed class ReactionPoseTests(ITestOutputHelper output)
{
    private const float Metre = StickFigure.Metre;
    private const int Pelvis = StickFigure.Pelvis;
    private const int Neck = 9;
    private static readonly BodyFrame Unrotated = StickFigure.Unrotated;

    /// <summary>Made to jump, his hips sink, his trunk bends forward over them and his feet stay put.</summary>
    [Fact]
    public void Made_to_jump_he_ducks_over_planted_feet()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        ReactionShape shape = ReactionPose.ShapeOf(ReactionKind.Big)!.Value;

        BonePose ducked = ReactionPose.Apply(standing, rig, new BodyReaction(ReactionKind.Big, 1f, 0f), Unrotated);

        Assert.Equal(standing.Positions[Pelvis].Z - (shape.Drop * Metre), ducked.Positions[Pelvis].Z, 1f);
        Assert.True(ducked.Positions[Neck].Y > standing.Positions[Neck].Y + (0.05f * Metre), "the trunk bends forward");
        AssertPlanted(standing, ducked, StickFigure.LeftFoot, StickFigure.RightFoot);
        AssertFacesAsItDid(standing, ducked, StickFigure.Head, StickFigure.Eye);
    }

    /// <summary>A round past him ducks his shoulders a little and from its side; fire that puts him down folds him far further.</summary>
    [Fact]
    public void Under_fire_he_flinches_from_its_side_and_cowers_far_lower()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        ReactionShape flinch = ReactionPose.ShapeOf(ReactionKind.Flinch)!.Value;
        ReactionShape cower = ReactionPose.ShapeOf(ReactionKind.Cower)!.Value;

        BonePose flinched = ReactionPose.Apply(standing, rig, new BodyReaction(ReactionKind.Flinch, 1f, 1f), Unrotated);
        BonePose cowered = ReactionPose.Apply(standing, rig, new BodyReaction(ReactionKind.Cower, 1f, 1f), Unrotated);

        Assert.Equal(standing.Positions[Pelvis].Z - (flinch.Drop * Metre), flinched.Positions[Pelvis].Z, 1f);
        Assert.True(flinched.Positions[Pelvis].X < standing.Positions[Pelvis].X, "the hips go from the side it came from");
        Assert.True(flinched.Positions[Neck].Y > standing.Positions[Neck].Y + (0.03f * Metre), "the trunk ducks forward");
        Assert.True(cower.Drop > 3f * flinch.Drop && cower.Bend > 2f * flinch.Bend, "cowering is far lower than a flinch");
        Assert.True(cowered.Positions[Neck].Z < flinched.Positions[Neck].Z - (0.1f * Metre), "cowering puts his head well down");
        AssertPlanted(standing, flinched, StickFigure.LeftFoot, StickFigure.RightFoot);
        AssertPlanted(standing, cowered, StickFigure.LeftFoot, StickFigure.RightFoot);
        AssertFacesAsItDid(standing, cowered, StickFigure.Head, StickFigure.Eye);
    }

    /// <summary>Caught off his guard, his hips step back and his trunk leans back, his feet where they stood.</summary>
    [Fact]
    public void Caught_off_his_guard_he_recoils_over_planted_feet()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        ReactionShape shape = ReactionPose.ShapeOf(ReactionKind.Surprise)!.Value;

        BonePose recoiled = ReactionPose.Apply(standing, rig, new BodyReaction(ReactionKind.Surprise, 1f, 0f), Unrotated);

        Assert.Equal(standing.Positions[Pelvis].Y - (shape.Back * Metre), recoiled.Positions[Pelvis].Y, 1f);
        Assert.True(recoiled.Positions[Neck].Y < recoiled.Positions[Pelvis].Y - (0.03f * Metre), "the trunk leans back");
        AssertPlanted(standing, recoiled, StickFigure.LeftFoot, StickFigure.RightFoot);
        AssertFacesAsItDid(standing, recoiled, StickFigure.Head, StickFigure.Eye);
    }

    /// <summary>Taking notice, his trunk turns to the side it came from; the other side, the other way.</summary>
    /// <param name="side">The side, along the body's right.</param>
    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void Taking_notice_his_trunk_turns_to_the_side_it_came_from(float side)
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();

        BonePose noticing = ReactionPose.Apply(standing, rig, new BodyReaction(ReactionKind.Small, 1f, side), Unrotated);

        // His right shoulder goes back of his neck as he turns to his right, forward of it as he turns to his left.
        float shoulder = noticing.Positions[rig.RightArm.Upper].Y - noticing.Positions[Neck].Y;
        Assert.True(shoulder * side < -0.01f * Metre, $"turned to {side}, his right shoulder is {shoulder / Metre:0.000} m forward of his neck");
        AssertPlanted(standing, noticing, StickFigure.LeftFoot, StickFigure.RightFoot);
        AssertFacesAsItDid(standing, noticing, StickFigure.Head, StickFigure.Eye);
    }

    /// <summary>With no start, or none of one yet, the pose is the body's own.</summary>
    [Fact]
    public void No_start_leaves_the_pose_the_bodys_own()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();

        Assert.Same(standing, ReactionPose.Apply(standing, rig, default, Unrotated));
        Assert.Same(standing, ReactionPose.Apply(standing, rig, new BodyReaction(ReactionKind.Big, 0f, 1f), Unrotated));
    }

    /// <summary>A start comes on fast, eases back to what it holds at, and is gone by its end; a jump is over its worst soonest.</summary>
    [Fact]
    public void A_start_comes_on_fast_and_is_let_go()
    {
        foreach (ReactionKind kind in (ReadOnlySpan<ReactionKind>)[ReactionKind.Small, ReactionKind.Big, ReactionKind.Surprise, ReactionKind.Flinch, ReactionKind.Cower])
        {
            const float Length = 2f;
            Assert.Equal(0f, BodyReaction.AmountAt(kind, 0f, Length));
            Assert.Equal(0f, BodyReaction.AmountAt(kind, Length, Length));
            float last = 0f, most = 0f;
            for (float t = 0f; t <= Length; t += 1f / 30f)
            {
                float amount = BodyReaction.AmountAt(kind, t, Length);
                Assert.InRange(amount, 0f, 1f);
                Assert.True(MathF.Abs(amount - last) < 0.55f, $"{kind} jumps {MathF.Abs(amount - last):0.00} in a tick at {t:0.00} s");
                last = amount;
                most = t <= 0.25f ? Math.Max(most, amount) : most;
            }

            Assert.True(most > 0.9f, $"{kind} is only {most:0.00} of the way in within a quarter of a second");
        }

        Assert.True(BodyReaction.AmountAt(ReactionKind.Big, 1f, 2f) < BodyReaction.AmountAt(ReactionKind.Surprise, 1f, 2f));
        Assert.Equal(0f, BodyReaction.AmountAt(ReactionKind.None, 0.5f, 2f));
    }

    /// <summary>On the first game's own human rig, a start leaves the feet where they stood, the eye facing as it did and the gun in the hand.</summary>
    [RequiresGameDataFact]
    public void On_the_first_games_rig_the_eye_faces_as_it_did_and_the_gun_stays_in_the_hand()
    {
        BoneAnimationSet set = AnimationSetExtensions.Read(
            AssetFormatProfile.Igi1,
            File.ReadAllBytes(Path.Combine(GameData.RequireRoot(), "common", "anims", "000.iff")));
        HumanRig rig = HumanRigFinder.Find(set.Skeleton)!;
        BoneObject body = new(set);
        body.Play(0, 2);
        BonePose standing = body.Pose(null, body.SampleRootMotion());

        foreach (ReactionKind kind in (ReadOnlySpan<ReactionKind>)[ReactionKind.Small, ReactionKind.Big, ReactionKind.Surprise, ReactionKind.Flinch, ReactionKind.Cower])
        {
            BonePose started = ReactionPose.Apply(standing, rig, new BodyReaction(kind, 1f, 1f), Unrotated);
            Vector3f eye = (started.Positions[HumanAttachPoints.AiEye] - standing.Positions[HumanAttachPoints.AiEye]) * (1f / Metre);
            output.WriteLine($"{kind}: eye moved {eye.X:0.000} right, {eye.Y:0.000} ahead, {eye.Z:0.000} up (m)");
            Assert.True(eye.Length is > 0.01f and < 0.35f, $"{kind} moved the eye {eye.Length:0.000} m");
            AssertPlanted(standing, started, rig.LeftLeg.End, rig.RightLeg.End);
            AssertFacesAsItDid(standing, started, HumanAttachPoints.AiEye);
            float held = (standing.Positions[HumanAttachPoints.ThirdPersonWeapon] - standing.Positions[rig.RightArm.End]).Length;
            float holds = (started.Positions[HumanAttachPoints.ThirdPersonWeapon] - started.Positions[rig.RightArm.End]).Length;
            Assert.True(MathF.Abs(holds - held) < 0.005f * Metre, $"{kind} took the gun {MathF.Abs(holds - held) / Metre:0.000} m from the hand");
        }
    }

    private static void AssertPlanted(BonePose before, BonePose after, int left, int right)
    {
        foreach (int foot in (ReadOnlySpan<int>)[left, right])
        {
            Assert.True((after.Positions[foot] - before.Positions[foot]).Length < 0.01f * Metre, $"foot {foot} moved {(after.Positions[foot] - before.Positions[foot]).Length / Metre:0.000} m");
            Assert.True(StickFigure.TurnOf(before, after, foot) < 0.02f, $"foot {foot} turned");
        }
    }

    private static void AssertFacesAsItDid(BonePose before, BonePose after, params ReadOnlySpan<int> bones)
    {
        foreach (int bone in bones)
        {
            Assert.True(StickFigure.TurnOf(before, after, bone) < 0.002f, $"bone {bone} turned {StickFigure.TurnOf(before, after, bone):0.0000} rad");
        }
    }
}
