using OpenIGI.Core.Numerics;
using OpenIGI.Formats;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;
using Xunit.Abstractions;

namespace OpenIGI.Game.Tests;

/// <summary>
/// A body's IK on a human rig: on flat ground the pose is the clip's own; a foot on a step bends its leg up to it, a foot over a drop
/// takes the hips down with it, each foot tips onto its slope; off, nothing is laid on; a glance spread down the trunk turns the head
/// as far as was asked.
/// </summary>
public sealed class BodyIkTests(ITestOutputHelper output)
{
    private const float Metre = StickFigure.Metre;
    private const float Tick = 1f / 30f;

    private static readonly FootGround Flat = new(true, 0f, Vector3f.UnitZ);

    [Theory]
    [InlineData(0.125)]
    [InlineData(-0.125)]
    public void Foot_hits_use_the_turned_world_frame_and_keep_small_height_differences(double step)
    {
        BodyFrame frame = BodyFrame.FromWorld(new Matrix3f(0, -1, 0, 1, 0, 0, 0, 0, 1));
        Assert.Equal(4096f, frame.Metre);
        const double ground = 12345678.0;
        FootGround foot = FootGround.FromWorld(frame, ground, ground + step, new Vector3f(-0.6f, 0f, 0.8f));
        Assert.Equal(new FootGround(true, (float)step, new Vector3f(0f, 0.6f, 0.8f)), foot);
    }

    /// <summary>On flat ground, all the way in, the feet and hips are where the clip has them.</summary>
    [Fact]
    public void On_flat_ground_the_pose_is_the_clips()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();

        BonePose placed = Settled(standing, rig, Flat, Flat, out BodyIk ik);

        Assert.Equal(1f, ik.Weight);
        AssertNear(standing.Positions[StickFigure.Pelvis], placed.Positions[StickFigure.Pelvis], "the hips");
        AssertNear(standing.Positions[StickFigure.LeftFoot], placed.Positions[StickFigure.LeftFoot], "the left foot");
        AssertNear(standing.Positions[StickFigure.RightFoot], placed.Positions[StickFigure.RightFoot], "the right foot");
    }

    /// <summary>A foot on a step bends its leg up onto it, the knee forward; the hips and the other foot stay.</summary>
    [Fact]
    public void A_foot_on_a_step_bends_its_leg_up()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();

        BonePose placed = Settled(standing, rig, Flat with { Height = 0.15f * Metre }, Flat, out _);

        AssertNear(standing.Positions[StickFigure.LeftFoot] + new Vector3f(0f, 0f, 0.15f * Metre), placed.Positions[StickFigure.LeftFoot], "the left foot");
        AssertNear(standing.Positions[StickFigure.RightFoot], placed.Positions[StickFigure.RightFoot], "the right foot");
        AssertNear(standing.Positions[StickFigure.Pelvis], placed.Positions[StickFigure.Pelvis], "the hips");
        Assert.True(placed.Positions[StickFigure.LeftKnee].Y > 0.1f * Metre, "the knee bends forward");
    }

    /// <summary>A foot over a drop takes the hips down as far as it needs, and the other leg bends to stay on its ground.</summary>
    [Fact]
    public void A_foot_over_a_drop_takes_the_hips_down()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();

        BonePose placed = Settled(standing, rig, Flat, Flat with { Height = -0.2f * Metre }, out BodyIk ik);

        Assert.Equal(0.2f * Metre, ik.HipDrop, 0.002f * Metre);
        AssertNear(standing.Positions[StickFigure.Pelvis] - new Vector3f(0f, 0f, 0.2f * Metre), placed.Positions[StickFigure.Pelvis], "the hips");
        AssertNear(standing.Positions[StickFigure.LeftFoot], placed.Positions[StickFigure.LeftFoot], "the left foot");

        // Reached for at its full length, the leg eases toward straight rather than locking, and stops a touch short.
        Vector3f right = placed.Positions[StickFigure.RightFoot] - (standing.Positions[StickFigure.RightFoot] - new Vector3f(0f, 0f, 0.2f * Metre));
        Assert.True(right.Length < 0.015f * Metre, $"the right foot is {right.Length / Metre:0.000} m off its ground");
    }

    /// <summary>On a slope, each foot tips onto it -- no further than a foot can.</summary>
    /// <param name="degrees">The slope.</param>
    [Theory]
    [InlineData(20f)]
    [InlineData(45f)]
    public void On_a_slope_each_foot_tips_onto_it(float degrees)
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        float slope = degrees * MathF.PI / 180f;
        FootGround rising = Flat with { Normal = new Vector3f(0f, -MathF.Sin(slope), MathF.Cos(slope)) };

        BonePose placed = Settled(standing, rig, rising, rising, out _);

        float tipped = StickFigure.TurnOf(standing, placed, StickFigure.LeftFoot);
        output.WriteLine($"{degrees}° slope: the foot tips {tipped * 180f / MathF.PI:0.0}°");
        Assert.Equal(Math.Min(slope, IkTuning.MostAnkleTilt), tipped, 0.01f);
    }

    /// <summary>Never stepped on, the IK lays nothing on the pose; stepped on once, it is a tick's share of the way in.</summary>
    [Fact]
    public void Off_it_lays_nothing_and_on_it_fades_in()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        BodyIk ik = new();

        Assert.Same(standing, ik.Apply(standing, rig, StickFigure.Unrotated));

        ik.Step(standing, rig, Placement(), Flat, Flat, on: false, Tick);
        Assert.Same(standing, ik.Apply(standing, rig, StickFigure.Unrotated));

        ik.Step(standing, rig, Placement(), Flat, Flat, on: true, Tick);
        Assert.Equal(Tick / IkTuning.FadeSeconds, ik.Weight, 1e-5f);

        // With ground under only one foot, it fades back out.
        ik.Step(standing, rig, Placement(), Flat, FootGround.None, on: true, Tick);
        Assert.Equal(0f, ik.Weight);
    }

    /// <summary>
    /// Turning on the spot, the body steps its feet one at a time -- each foot steps, never both at once -- and a planted foot stays
    /// where it stands.
    /// </summary>
    [Fact]
    public void Turning_on_the_spot_the_feet_step_one_at_a_time()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        BodyIk ik = new();
        float turn = 0f;
        int both = 0, leftSteps = 0, rightSteps = 0;
        bool leftWas = false, rightWas = false;
        for (int i = 0; i < 120; i++)
        {
            // A quarter turn a second, after a moment standing still.
            turn += i < 10 ? 0f : MathF.PI / 2f * Tick;
            float c = MathF.Cos(turn), s = MathF.Sin(turn);
            BodyFrame frame = new(new Vector3f(c, s, 0f), new Vector3f(-s, c, 0f), Vector3f.UnitZ, Metre);
            ik.Step(standing, rig, new BodyPlacement(Vector3d.Zero, frame, 0f), Flat, Flat, on: true, Tick);
            both += ik.LeftHold.Stepping && ik.RightHold.Stepping ? 1 : 0;
            leftSteps += ik.LeftHold.Stepping && !leftWas ? 1 : 0;
            rightSteps += ik.RightHold.Stepping && !rightWas ? 1 : 0;
            (leftWas, rightWas) = (ik.LeftHold.Stepping, ik.RightHold.Stepping);
        }

        output.WriteLine($"a turn of {turn * 180f / MathF.PI:0}°: the left foot stepped {leftSteps} times, the right {rightSteps}");
        Assert.Equal(0, both);
        Assert.True(leftSteps >= 2 && rightSteps >= 2, $"left {leftSteps}, right {rightSteps}");
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.65f, 0.21f)]
    [InlineData(-0.74f, -0.17f)]
    public void BatchedLookKeepsTheTorsoAndHeadTurnsInOrder(float angle, float trunk)
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        var tilted = standing.TurnSubtree(rig.Chest, Vector3f.UnitY, 0.1f);
        var nodded = LookChain.Nodded(tilted, rig, Vector3f.UnitX, -0.12f);
        var reference = LookChain.Apply(nodded, rig, Vector3f.UnitZ, angle, trunk);
        var batched = LookChain.Apply(standing, rig, Vector3f.UnitZ, angle, trunk, [
            (rig.Chest, Vector3f.UnitY, 0.1f),
            (rig.Neck, Vector3f.UnitX, -0.12f * IkTuning.NeckNodShare),
            (rig.Head, Vector3f.UnitX, -0.12f * (1f - IkTuning.NeckNodShare)),
        ]);

        Assert.Equal(reference.Positions.ToArray(), batched.Positions.ToArray());
        Assert.Equal(reference.Rotations.ToArray(), batched.Rotations.ToArray());
    }

    /// <summary>A glance spread down the trunk turns the head as far as was asked, the trunk a little of it, the neck more.</summary>
    [Fact]
    public void A_glance_spread_down_the_trunk_turns_the_head_as_far_as_asked()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        const float Glance = 0.6f;

        BonePose looked = LookChain.Apply(standing, rig, Vector3f.UnitZ, Glance);

        Assert.Equal(Glance, StickFigure.TurnOf(standing, looked, StickFigure.Head), 1e-3f);
        Assert.Equal(Glance, StickFigure.TurnOf(standing, looked, StickFigure.Eye), 1e-3f);
        float spine = StickFigure.TurnOf(standing, looked, StickFigure.Spine);
        Assert.InRange(spine, 0.01f, IkTuning.LookLimits[0]);
        Assert.Same(standing, LookChain.Apply(standing, rig, Vector3f.UnitZ, 0f));
    }

    /// <summary>What the trunk carries of a look turns the lower back and chest farther for it, and the head no farther in all.</summary>
    [Fact]
    public void A_look_the_trunk_carries_part_of_turns_the_trunk_more_and_the_head_as_far()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        const float Glance = 0.9f;

        BonePose headOnly = LookChain.Apply(standing, rig, Vector3f.UnitZ, Glance);
        BonePose withTrunk = LookChain.Apply(standing, rig, Vector3f.UnitZ, Glance, 0.3f);

        Assert.Equal(Glance, StickFigure.TurnOf(standing, withTrunk, StickFigure.Eye), 1e-3f);
        Assert.True(
            StickFigure.TurnOf(standing, withTrunk, StickFigure.Spine) > StickFigure.TurnOf(standing, headOnly, StickFigure.Spine) + 0.05f,
            "the lower back turned no farther for the trunk's part");
        Assert.InRange(StickFigure.TurnOf(standing, withTrunk, StickFigure.Spine), 0.01f, IkTuning.LookLimits[0]);

        // A trunk left turned while he looks straight ahead: his head is turned back on it, and looks ahead.
        BonePose back = LookChain.Apply(standing, rig, Vector3f.UnitZ, 0f, 0.3f);
        Assert.Equal(0f, StickFigure.TurnOf(standing, back, StickFigure.Eye), 1e-3f);
        Assert.True(StickFigure.TurnOf(standing, back, StickFigure.Spine) > 0.05f);
    }

    /// <summary>A nod tips the eye up by as much as was asked, about the body's side, and turns it aside not at all.</summary>
    [Fact]
    public void A_nod_tips_the_head_up_and_turns_it_no_way_aside()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        const float Nod = 0.2f;

        BonePose nodded = LookChain.Nodded(standing, rig, StickFigure.Unrotated.Right, Nod);

        // The eye's own ahead (its matrix's middle column), which lay level, now rises by the sine of the nod and has gone to
        // neither side; and the eye itself, out in front of the neck, has gone up with it.
        Matrix3f turn = nodded.Rotations[StickFigure.Eye] * standing.Rotations[StickFigure.Eye].Transposed();
        Assert.Equal(MathF.Sin(Nod), turn.M32, 1e-3f);
        Assert.Equal(0f, turn.M12, 1e-3f);
        Assert.True(nodded.Positions[StickFigure.Eye].Z > standing.Positions[StickFigure.Eye].Z, "the eye went down");
        Assert.Equal(0f, StickFigure.TurnOf(standing, nodded, StickFigure.Spine), 1e-4f);
        Assert.Same(standing, LookChain.Nodded(standing, rig, StickFigure.Unrotated.Right, 0f));
    }

    /// <summary>The soft limit leaves a small turn as it is, holds a large one short of the limit, and keeps the sign.</summary>
    [Fact]
    public void The_soft_limit_eases_toward_its_limit()
    {
        Assert.Equal(0.01f, LookChain.SoftLimit(0.01f, 0.5f), 1e-4f);
        Assert.InRange(LookChain.SoftLimit(3f, 0.5f), 0.49f, 0.5f);
        Assert.Equal(-LookChain.SoftLimit(3f, 0.5f), LookChain.SoftLimit(-3f, 0.5f));
    }

    /// <summary>On the first game's own human rig, each foot reaches its ground on uneven footing and the hips drop for the lower.</summary>
    [RequiresGameDataFact]
    public void On_the_first_games_rig_each_foot_reaches_its_ground()
    {
        BoneAnimationSet set = AnimationSetExtensions.Read(
            AssetFormatProfile.Igi1,
            File.ReadAllBytes(Path.Combine(GameData.RequireRoot(), "common", "anims", "000.iff")));
        HumanRig rig = HumanRigFinder.Find(set.Skeleton)!;
        BoneObject body = new(set);
        body.Play(0, 2);
        BonePose standing = body.Pose(null, body.SampleRootMotion());
        int left = rig.LeftLeg.End, right = rig.RightLeg.End;
        float ground = Math.Min(standing.Positions[left].Z, standing.Positions[right].Z) - (0.05f * Metre);

        BonePose placed = Settled(standing, rig, Flat with { Height = 0.1f * Metre }, Flat with { Height = -0.1f * Metre }, out BodyIk ik, ground);

        float up = (placed.Positions[left].Z - standing.Positions[left].Z) / Metre;
        float down = (placed.Positions[right].Z - standing.Positions[right].Z) / Metre;
        output.WriteLine($"left foot up {up:0.000} m, right foot down {-down:0.000} m, hips down {ik.HipDrop / Metre:0.000} m");
        Assert.Equal(0.1f, up, 0.01f);
        Assert.Equal(-0.1f, down, 0.015f);
        Assert.Equal(0.1f, ik.HipDrop / Metre, 0.01f);
    }

    // The IK stepped until it has settled on the grounds given, laid on the standing pose.
    private static BonePose Settled(BonePose standing, HumanRig rig, FootGround left, FootGround right, out BodyIk ik, float groundLevel = 0f)
    {
        ik = new BodyIk();
        for (int i = 0; i < 60; i++)
        {
            ik.Step(standing, rig, Placement(groundLevel), left, right, on: true, Tick);
        }

        return ik.Apply(standing, rig, StickFigure.Unrotated);
    }

    private static BodyPlacement Placement(float groundLevel = 0f) => new(Vector3d.Zero, StickFigure.Unrotated, groundLevel);

    private static void AssertNear(Vector3f expected, Vector3f actual, string what) =>
        Assert.True((actual - expected).Length < 0.005f * Metre, $"{what} is {(actual - expected).Length / Metre:0.000} m from where it should be");
}
