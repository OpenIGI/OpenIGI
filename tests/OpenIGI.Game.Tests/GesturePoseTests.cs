using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>
/// The gestures built in code on a human rig -- a hand to the ear, a hand to the neck, the weight on one leg, the back stretched --
/// how far into one a body is over its time, and the upper body of one pose mixed onto another.
/// </summary>
public sealed class GesturePoseTests
{
    private const float Metre = StickFigure.Metre;
    private static readonly BodyFrame Unrotated = StickFigure.Unrotated;

    /// <summary>Reporting in, his left hand comes up to his ear, elbow out and down; nothing else of him moves, and halfway in it is halfway there.</summary>
    [Fact]
    public void Reporting_in_his_left_hand_comes_to_his_ear_and_nothing_else_moves()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        HandMark hand = GesturePose.ShapeOf(GestureKind.Radio)!.Value.Hand!.Value;
        Vector3f ear = standing.Positions[rig.Head] + (new Vector3f(-hand.Out, hand.Ahead, hand.Up) * Metre);

        BonePose reporting = GesturePose.Apply(standing, rig, new BodyGesture(GestureKind.Radio, 1f, 0f), Unrotated, Unrotated);
        BonePose halfway = GesturePose.Apply(standing, rig, new BodyGesture(GestureKind.Radio, 0.5f, 0f), Unrotated, Unrotated);

        Assert.True((reporting.Positions[rig.LeftArm.End] - ear).Length < 0.015f * Metre, $"the hand is {(reporting.Positions[rig.LeftArm.End] - ear).Length / Metre:0.000} m off his ear");
        Assert.True(reporting.Positions[rig.LeftArm.Lower].X < reporting.Positions[rig.LeftArm.Upper].X, "the elbow is out to his left");
        Assert.True(reporting.Positions[rig.LeftArm.Lower].Z < reporting.Positions[rig.LeftArm.End].Z, "the elbow is below the hand");
        float whole = (standing.Positions[rig.LeftArm.End] - ear).Length;
        Assert.InRange((halfway.Positions[rig.LeftArm.End] - ear).Length, 0.4f * whole, 0.6f * whole);
        foreach (int bone in (ReadOnlySpan<int>)[rig.Pelvis, rig.Spine, rig.Neck, rig.Head, StickFigure.Eye, rig.RightArm.Upper, rig.RightArm.End, rig.LeftLeg.End, rig.RightLeg.End, rig.LeftArm.Upper])
        {
            Assert.Equal(standing.Positions[bone], reporting.Positions[bone]);
        }

        Assert.True(StickFigure.TurnOf(standing, reporting, rig.Head) < 0.002f, "his head turned");
    }

    /// <summary>With his head turned by a look, the hand goes to where the ear now is.</summary>
    [Fact]
    public void His_hand_follows_his_ear_as_his_head_turns()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        HandMark hand = GesturePose.ShapeOf(GestureKind.Radio)!.Value.Hand!.Value;

        // The head's axes a quarter turn to his left: its right is the body's ahead, its ahead the body's left.
        BodyFrame turned = new(new Vector3f(0f, 1f, 0f), new Vector3f(-1f, 0f, 0f), new Vector3f(0f, 0f, 1f), Metre);
        Vector3f ear = standing.Positions[rig.Head] + (new Vector3f(-hand.Ahead, -hand.Out, hand.Up) * Metre);

        BonePose reporting = GesturePose.Apply(standing, rig, new BodyGesture(GestureKind.Radio, 1f, 0f), Unrotated, turned);

        Assert.True((reporting.Positions[rig.LeftArm.End] - ear).Length < 0.015f * Metre, $"the hand is {(reporting.Positions[rig.LeftArm.End] - ear).Length / Metre:0.000} m off his ear");
    }

    /// <summary>Rubbing his neck, his left hand is behind his head, the elbow up; his head faces as it did.</summary>
    [Fact]
    public void Rubbing_his_neck_his_hand_is_behind_his_head_with_the_elbow_up()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();

        BonePose rubbing = GesturePose.Apply(standing, rig, new BodyGesture(GestureKind.RubNeck, 1f, 0f), Unrotated, Unrotated);

        Assert.True(rubbing.Positions[rig.LeftArm.End].Y < rubbing.Positions[rig.Head].Y - (0.05f * Metre), "the hand is behind his head");
        Assert.True((rubbing.Positions[rig.LeftArm.End] - rubbing.Positions[rig.Head]).Length < 0.2f * Metre, "the hand is by his neck");
        Assert.True(rubbing.Positions[rig.LeftArm.Lower].Z > rubbing.Positions[rig.LeftArm.Upper].Z, "the elbow is up");
        Assert.True(StickFigure.TurnOf(standing, rubbing, rig.Head) < 0.002f, "his head turned");
        Assert.True(StickFigure.TurnOf(standing, rubbing, StickFigure.Eye) < 0.002f, "his eye turned");
    }

    /// <summary>His weight goes onto the leg of the side asked, hips over it and shoulders tilted back over his feet, which stay put.</summary>
    /// <param name="side">The side, along the body's right.</param>
    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void His_weight_goes_onto_one_leg_over_planted_feet(float side)
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        GestureShape shape = GesturePose.ShapeOf(GestureKind.ShiftWeight)!.Value;

        BonePose shifted = GesturePose.Apply(standing, rig, new BodyGesture(GestureKind.ShiftWeight, 1f, side), Unrotated, Unrotated);

        float hips = (shifted.Positions[rig.Pelvis].X - standing.Positions[rig.Pelvis].X) * side;
        float neck = (shifted.Positions[rig.Neck].X - standing.Positions[rig.Neck].X) * side;
        Assert.Equal(shape.Shift * Metre, hips, 2f);
        Assert.True(neck < hips - (0.01f * Metre), $"the shoulders went as far as the hips: {neck / Metre:0.000} m against {hips / Metre:0.000} m");
        Assert.True(shifted.Positions[rig.Pelvis].Z <= standing.Positions[rig.Pelvis].Z, "the hips rose");
        foreach (int foot in (ReadOnlySpan<int>)[rig.LeftLeg.End, rig.RightLeg.End])
        {
            Assert.True((shifted.Positions[foot] - standing.Positions[foot]).Length < 0.01f * Metre, $"foot {foot} moved");
        }

        Assert.True(StickFigure.TurnOf(standing, shifted, rig.Head) < 0.002f, "his head turned");
    }

    /// <summary>Stretching, his hips go forward and his shoulders back over them, his feet where they were and his head facing as it did.</summary>
    [Fact]
    public void Stretching_he_arches_his_back_over_planted_feet()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();

        BonePose stretched = GesturePose.Apply(standing, rig, new BodyGesture(GestureKind.Stretch, 1f, 0f), Unrotated, Unrotated);

        Assert.True(stretched.Positions[rig.Pelvis].Y > standing.Positions[rig.Pelvis].Y + (0.02f * Metre), "the hips went forward");
        Assert.True(stretched.Positions[rig.Neck].Y < stretched.Positions[rig.Pelvis].Y - (0.03f * Metre), "the shoulders are back over the hips");
        Assert.True((stretched.Positions[rig.LeftLeg.End] - standing.Positions[rig.LeftLeg.End]).Length < 0.01f * Metre, "a foot moved");
        Assert.True(StickFigure.TurnOf(standing, stretched, rig.Head) < 0.002f, "his head turned");
    }

    /// <summary>No gesture, one not begun and a listener's cock of the head lay nothing on the body here; the cock is the look's, an ear raised to its side.</summary>
    [Fact]
    public void Nothing_is_laid_on_for_none_and_a_listeners_head_is_the_looks_to_cock()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();

        Assert.Same(standing, GesturePose.Apply(standing, rig, default, Unrotated, Unrotated));
        Assert.Same(standing, GesturePose.Apply(standing, rig, new BodyGesture(GestureKind.Radio, 0f, 0f), Unrotated, Unrotated));
        Assert.Same(standing, GesturePose.Apply(standing, rig, new BodyGesture(GestureKind.Listen, 1f, 1f), Unrotated, Unrotated));
        Assert.Equal(GesturePose.ListenRoll, new BodyGesture(GestureKind.Listen, 1f, 1f).HeadRoll, 5);
        Assert.Equal(-0.5f * GesturePose.ListenRoll, new BodyGesture(GestureKind.Listen, 0.5f, -1f).HeadRoll, 5);
        Assert.Equal(0f, new BodyGesture(GestureKind.Radio, 1f, 1f).HeadRoll);
        Assert.True(default(BodyGesture).IsNone && new BodyGesture(GestureKind.Stretch, 0f, 0f).IsNone && !new BodyGesture(GestureKind.Stretch, 0.1f, 0f).IsNone);
    }

    /// <summary>A gesture comes on smoothly, is held whole and lets go smoothly by its end; cut short it never jumps.</summary>
    /// <param name="kind">Which gesture.</param>
    [Theory]
    [InlineData(GestureKind.Radio)]
    [InlineData(GestureKind.Listen)]
    [InlineData(GestureKind.ShiftWeight)]
    [InlineData(GestureKind.RubNeck)]
    [InlineData(GestureKind.Stretch)]
    public void A_gesture_comes_on_is_held_and_lets_go_without_a_jump(GestureKind kind)
    {
        const float Tick = 1f / 30f;
        (float attack, float release) = BodyGesture.TimesOf(kind);
        float length = attack + release + 1f;

        Assert.Equal(0f, BodyGesture.AmountAt(kind, 0f, length));
        Assert.Equal(0f, BodyGesture.AmountAt(kind, length, length));
        Assert.Equal(0f, BodyGesture.AmountAt(GestureKind.None, 0.5f, length));
        Assert.Equal(1f, BodyGesture.AmountAt(kind, attack + 0.5f, length), 4);
        float before = 0f;
        for (float at = Tick; at < length; at += Tick)
        {
            float amount = BodyGesture.AmountAt(kind, at, length);
            Assert.InRange(amount, 0f, 1f);
            Assert.True(MathF.Abs(amount - before) < 0.2f, $"it jumped {amount - before:0.00} at {at:0.00} s");
            before = amount;
        }

        // Too short to come on whole, it rises and falls all the same.
        float brief = (attack + release) * 0.5f;
        before = 0f;
        for (float at = Tick; at < brief; at += Tick)
        {
            float amount = BodyGesture.AmountAt(kind, at, brief);
            Assert.True(MathF.Abs(amount - before) < 0.2f, $"cut short it jumped {amount - before:0.00} at {at:0.00} s");
            before = amount;
        }

        Assert.True(before < 0.2f, $"cut short it ended at {before:0.00}");
    }

    /// <summary>
    /// One pose's trunk and arms mixed onto another: none of it leaves the pose alone, all of it has the arms as the other's, and
    /// the legs never change. What is mixed faces as it faced in the other pose, however that pose has its hips turned under it.
    /// </summary>
    [Fact]
    public void An_upper_body_is_mixed_onto_a_pose_joint_by_joint_and_faces_as_it_did()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        Vector3f up = new(0f, 0f, 1f), ahead = new(0f, 1f, 0f);

        // The other pose: its right arm swung forward and its trunk bent; and the same with its hips turned away under a trunk
        // that faces as before, as an aiming stance stands.
        BonePose aiming = standing.TurnSubtree(rig.RightArm.Upper, up, 1.2f).TurnSubtree(rig.Spine, new Vector3f(1f, 0f, 0f), -0.3f);
        BonePose bladed = aiming.TurnSubtree(rig.Pelvis, up, 0.9f).TurnSubtree(rig.Spine, up, -0.9f);

        Assert.Same(standing, standing.MixSubtree(rig.Spine, aiming, 0f));
        BonePose whole = standing.MixSubtree(rig.Spine, aiming, 1f);
        BonePose half = standing.MixSubtree(rig.Spine, aiming, 0.5f);
        BonePose ridden = standing.MixSubtree(rig.Spine, bladed, 1f);

        foreach (int bone in (ReadOnlySpan<int>)[rig.Spine, rig.Neck, rig.Head, rig.RightArm.Lower, rig.RightArm.End, rig.LeftArm.End])
        {
            Assert.True((whole.Positions[bone] - aiming.Positions[bone]).Length < 0.002f * Metre, $"bone {bone} is not as the other pose has it");
            Assert.True((ridden.Positions[bone] - aiming.Positions[bone]).Length < 0.002f * Metre, $"bone {bone} does not face as it did over hips turned away");
        }

        foreach (int bone in (ReadOnlySpan<int>)[rig.Pelvis, rig.LeftLeg.Lower, rig.LeftLeg.End, rig.RightLeg.Lower, rig.RightLeg.End])
        {
            Assert.Equal(standing.Positions[bone], whole.Positions[bone]);
            Assert.Equal(standing.Positions[bone], ridden.Positions[bone]);
        }

        float all = StickFigure.TurnOf(standing, aiming, rig.RightArm.Upper);
        Assert.InRange(StickFigure.TurnOf(standing, half, rig.RightArm.Upper), 0.4f * all, 0.6f * all);
        Assert.True(Vector3f.Dot(half.Positions[rig.RightArm.End] - standing.Positions[rig.RightArm.End], ahead) != 0f, "the arm did not move");
    }
}
