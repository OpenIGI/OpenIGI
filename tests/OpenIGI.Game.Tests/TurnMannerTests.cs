using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>
/// A body drawn turning and setting off in a manner of its own: standing, a small turn is its upper body's and its legs stay; a
/// larger one brings them all the way round, faster in a fight; its head goes ahead of its trunk; and it leans into a start and is
/// set back by a stop.
/// </summary>
public sealed class TurnMannerTests
{
    private const float Tick = 1f / 30f;
    private const float Degree = MathF.PI / 180f;

    private static readonly StealthTuning Tuning = new();

    /// <summary>Standing, a turn of twenty-five degrees leaves the legs where they are: the trunk takes it, at its own speed.</summary>
    [Fact]
    public void A_small_turn_standing_is_the_upper_bodys_and_the_legs_stay()
    {
        TurnManner calm = Tuning.CalmTurn;
        BodyTurn turn = Standing(calm);
        float was = Step(turn, 25f * Degree, calm);
        Assert.Equal(-25f * Degree, turn.Lag, 1e-4f);
        Assert.True(MathF.Abs(was) > 20f * Degree, $"the trunk came round {25f - (MathF.Abs(was) / Degree):0.0} degrees in one tick");

        int ticks = 1;
        while (turn.UpperYaw != 0f && ticks < 60)
        {
            float now = Step(turn, 25f * Degree, calm);
            Assert.True(MathF.Abs(was - now) <= (calm.TrunkSpeed * Tick) + 1e-4f, "the trunk turns no faster than its manner has it");
            Assert.Equal(-25f * Degree, turn.Lag, 1e-4f);
            Assert.False(turn.Turning);
            was = now;
            ticks++;
        }

        // Twenty-five degrees at ninety a second.
        Assert.InRange(ticks, 8, 10);
        Assert.Equal(25f * Degree, turn.Lead, 1e-4f);
    }

    /// <summary>Past thirty degrees the legs come all the way round, no faster than the manner has them, and stop within three.</summary>
    [Fact]
    public void Past_thirty_degrees_the_legs_come_all_the_way_round()
    {
        TurnManner calm = Tuning.CalmTurn;
        BodyTurn turn = Standing(calm);
        Step(turn, 90f * Degree, calm);
        Assert.True(turn.Turning);

        float was = MathF.Abs(turn.Lag);
        int ticks = 1;
        while (turn.Turning && ticks < 90)
        {
            Step(turn, 90f * Degree, calm);
            float now = MathF.Abs(turn.Lag);
            Assert.True(now < was || !turn.Turning, "the legs only ever come round");
            Assert.True(was - now <= (calm.HipsSpeed * Tick) + 1e-4f, "no faster than the manner has them");
            Assert.True(turn.Lead * -turn.Lag >= -1e-6f, "the trunk never trails the legs");
            Assert.True(MathF.Abs(turn.Lead) <= IkTuning.MostTrunkLead + 1e-5f);
            was = now;
            ticks++;
        }

        Assert.True(was <= IkTuning.TurnDone, $"they stopped {was / Degree:0.0} degrees short");
        Assert.InRange(ticks, 12, 30);

        // What is left is the trunk's, and a further small turn is too.
        for (int i = 0; i < 20; i++)
        {
            Step(turn, 90f * Degree, calm);
        }

        Assert.Equal(0f, turn.UpperYaw);
        float left = turn.Lag;
        Step(turn, 100f * Degree, calm);
        Assert.Equal(left - (10f * Degree), turn.Lag, 1e-4f);
        Assert.False(turn.Turning);
    }

    /// <summary>In a fight the legs come round a half turn in well under the time they take with nothing on his mind.</summary>
    [Fact]
    public void In_a_fight_the_legs_come_round_faster()
    {
        int calm = TicksToTurn(Tuning.CalmTurn, 180f * Degree);
        int search = TicksToTurn(Tuning.SearchTurn, 180f * Degree);
        int fight = TicksToTurn(Tuning.FightTurn, 180f * Degree);

        Assert.Equal(calm, search);
        Assert.True(fight * 4 < calm * 3, $"{fight} ticks in a fight, {calm} calm");
        Assert.Equal(Tuning.FightTurn, Tuning.TurnOf(StealthTier.Combat));
        Assert.Equal(Tuning.SearchTurn, Tuning.TurnOf(StealthTier.Searching));
        Assert.Equal(Tuning.InvestigateTurn, Tuning.TurnOf(StealthTier.Suspicious));
        Assert.Equal(Tuning.CalmTurn, Tuning.TurnOf(StealthTier.Unaware));
    }

    /// <summary>On the move the legs follow a small turn too: he goes the way he faces.</summary>
    [Fact]
    public void On_the_move_the_legs_follow_any_turn()
    {
        TurnManner calm = Tuning.CalmTurn;
        BodyTurn turn = Standing(calm);
        for (int i = 0; i < 30; i++)
        {
            turn.Step(20f * Degree, on: true, Tick, calm, moving: true, look: 0f);
        }

        Assert.Equal(0f, turn.Lag);
        Assert.Equal(0f, turn.UpperYaw);

        // And standing twisted, setting off brings them round.
        Step(turn, 45f * Degree, calm);
        Assert.False(turn.Turning);
        turn.Step(45f * Degree, on: true, Tick, calm, moving: true, look: 0f);
        Assert.True(turn.Turning);
    }

    /// <summary>
    /// A body turned under a head that looks at something leaves the head looking at it: the drawn head does not swing with the
    /// trunk that is still coming round.
    /// </summary>
    [Fact]
    public void The_head_keeps_looking_where_it_looked_while_the_body_comes_round_under_it()
    {
        TurnManner calm = Tuning.CalmTurn;
        BodyTurn turn = new();
        const float Look = 28f * Degree, Turned = 24f * Degree;
        for (int i = 0; i < 5; i++)
        {
            turn.Step(0f, on: true, Tick, calm, moving: false, look: Look);
        }

        Assert.Equal(0f, turn.HeadCarry);

        // His body is turned toward what he looks at, and his look is what is left.
        for (int i = 0; i < 30; i++)
        {
            turn.Step(Turned, on: true, Tick, calm, moving: false, look: Look - Turned);
            float drawn = Turned + turn.UpperYaw + (Look - Turned) + turn.HeadCarry;
            Assert.Equal(Look, drawn, 1e-4f);
        }

        Assert.Equal(0f, turn.HeadCarry);
        Assert.Equal(0f, turn.UpperYaw);
    }

    /// <summary>Turned with nothing to look at, his head goes round first, no faster than a head turns, and his trunk after it.</summary>
    [Fact]
    public void Turned_with_nothing_to_look_at_his_head_goes_first_and_his_trunk_after()
    {
        TurnManner calm = Tuning.CalmTurn;
        BodyTurn turn = Standing(calm);
        float was = -25f * Degree;
        bool led = false;
        for (int i = 0; i < 20; i++)
        {
            Step(turn, 25f * Degree, calm);
            float head = turn.UpperYaw + turn.HeadCarry;
            Assert.True(MathF.Abs(head - was) <= (calm.HeadSpeed * Tick) + 1e-4f, "the head turns no faster than its manner has it");
            Assert.True(MathF.Abs(head) <= MathF.Abs(turn.UpperYaw) + 1e-5f, "the head is never behind the trunk");
            led |= MathF.Abs(head) < MathF.Abs(turn.UpperYaw) - (2f * Degree);
            was = head;
        }

        Assert.True(led, "the head never went ahead of the trunk");
        Assert.Equal(0f, was);
    }

    /// <summary>With no manner of its own a body turns as ever: its legs after every turn, its trunk straight to its lead, no head of its own.</summary>
    [Fact]
    public void With_no_manner_of_its_own_it_turns_in_the_plain_one()
    {
        BodyTurn plain = new(), none = new();
        plain.Step(0f, on: true, Tick);
        none.Step(0f, on: true, Tick, default, moving: false, look: 0.3f);
        for (int i = 0; i < 40; i++)
        {
            float yaw = i < 20 ? 25f * Degree : 140f * Degree;
            plain.Step(yaw, on: true, Tick);
            none.Step(yaw, on: true, Tick, default, moving: i % 2 == 0, look: 0.3f);
            Assert.Equal(plain.Lag, none.Lag);
            Assert.Equal(plain.UpperYaw, none.UpperYaw);
            Assert.Equal(plain.Lag + Math.Clamp(-plain.Lag, -IkTuning.MostTrunkLead, IkTuning.MostTrunkLead), plain.UpperYaw, 1e-6f);
            Assert.Equal(0f, none.HeadCarry);
        }

        Assert.True(default(TurnManner).IsPlain);
        Assert.False(Tuning.CalmTurn.IsPlain);
    }

    /// <summary>Setting off he leans in, and comes back up as he gets used to his walk; stopping sets him back, less far.</summary>
    [Fact]
    public void Setting_off_he_leans_in_and_stopping_sets_him_back()
    {
        BodyLean lean = new();
        Vector3d at = default;
        Walk(lean, ref at, 0f, 10);
        Assert.Equal(0f, lean.Pitch);

        (float most, float jump) = Walk(lean, ref at, 1.5f, 8);
        Assert.InRange(most, 2f * Degree, IkTuning.MostLean);
        Assert.True(jump < 2.5f * Degree, $"the lean came on {jump / Degree:0.0} degrees in a tick");
        Assert.Equal(1.5f, lean.Speed, 1e-3f);
        Assert.Equal(1.5f, lean.Pace, 1e-3f);

        Walk(lean, ref at, 1.5f, 60);
        Assert.Equal(0f, lean.Pitch);

        (float back, _) = Walk(lean, ref at, 0f, 8, least: true);
        Assert.True(back < -1f * Degree, $"a stop set him back {back / Degree:0.0} degrees");
        Assert.True(-back < most * 0.75f, "a stop sets him back less far than a start leans him in");
        Walk(lean, ref at, 0f, 60);
        Assert.Equal(0f, lean.Pitch);
    }

    /// <summary>A run leans him further than a walk, and no further than a body leans; put somewhere else, he does not lean at all.</summary>
    [Fact]
    public void A_run_leans_him_further_and_a_body_put_somewhere_else_does_not_lean()
    {
        BodyLean walking = new(), running = new(), moved = new(), plain = new();
        Vector3d a = default, b = default, c = default, d = default;
        Walk(walking, ref a, 0f, 2);
        Walk(running, ref b, 0f, 2);
        Walk(moved, ref c, 0f, 2);
        Walk(plain, ref d, 0f, 2, gain: 0f);

        (float walk, _) = Walk(walking, ref a, 1.5f, 10);
        (float run, _) = Walk(running, ref b, 5f, 10);
        Assert.True(run > walk * 1.5f, $"a run {run / Degree:0.0}, a walk {walk / Degree:0.0}");
        Assert.True(run <= IkTuning.MostLean + 1e-5f);

        // A hundred metres in a tick.
        c = new Vector3d(c.X, c.Y + (100.0 * StickFigure.Metre), c.Z);
        moved.Step(c, StickFigure.Unrotated, StealthTuning.StartLean, Tick);
        Walk(moved, ref c, 0f, 5);
        Assert.Equal(0f, moved.Pitch);

        (float none, _) = Walk(plain, ref d, 5f, 10, gain: 0f);
        Assert.Equal(0f, none);
    }

    /// <summary>Laid on a pose, a lean bends the trunk forward over feet that stay, and leaves the head, the eye and the arms turned as they were.</summary>
    [Fact]
    public void Laid_on_a_pose_the_trunk_leans_over_planted_feet_and_the_head_and_arms_stay_level()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        BodyLean lean = new();
        Vector3d at = default;
        Walk(lean, ref at, 0f, 2);
        Assert.Same(standing, lean.Apply(standing, rig, StickFigure.Unrotated));
        Walk(lean, ref at, 4f, 6);
        Assert.True(lean.Pitch > 5f * Degree);

        BonePose leaned = lean.Apply(standing, rig, StickFigure.Unrotated);
        Assert.Equal(standing.Positions[StickFigure.LeftFoot], leaned.Positions[StickFigure.LeftFoot]);
        Assert.Equal(standing.Positions[StickFigure.RightFoot], leaned.Positions[StickFigure.RightFoot]);
        Assert.Equal(standing.Positions[StickFigure.Pelvis], leaned.Positions[StickFigure.Pelvis]);
        Assert.True(leaned.Positions[rig.Neck].Y > standing.Positions[rig.Neck].Y + (0.02f * StickFigure.Metre), "the shoulders go forward");
        Assert.Equal(lean.Pitch, StickFigure.TurnOf(standing, leaned, rig.Chest), 1e-3f);
        foreach (int bone in (ReadOnlySpan<int>)[rig.Neck, StickFigure.Head, StickFigure.Eye, rig.LeftArm.End, rig.RightArm.End])
        {
            Assert.True(StickFigure.TurnOf(standing, leaned, bone) < 1e-3f, $"bone {bone} turned with the lean");
        }
    }

    // A body that has stood facing along X for a few ticks.
    private static BodyTurn Standing(in TurnManner manner)
    {
        BodyTurn turn = new();
        for (int i = 0; i < 3; i++)
        {
            Step(turn, 0f, manner);
        }

        return turn;
    }

    // One tick standing, looking straight ahead; the drawn upper body's turn after it.
    private static float Step(BodyTurn turn, float yaw, in TurnManner manner)
    {
        turn.Step(yaw, on: true, Tick, manner, moving: false, look: 0f);
        return turn.UpperYaw;
    }

    // How many ticks a standing body's legs take to come round a turn made in one tick.
    private static int TicksToTurn(in TurnManner manner, float angle)
    {
        BodyTurn turn = Standing(manner);
        int ticks = 0;
        do
        {
            Step(turn, angle, manner);
            ticks++;
        }
        while (turn.Turning && ticks < 300);
        return ticks;
    }

    // So many ticks ahead at a speed; the furthest forward (or back) the trunk leaned in them, and its biggest change in a tick.
    private static (float Most, float Jump) Walk(BodyLean lean, ref Vector3d at, float speed, int ticks, bool least = false, float gain = StealthTuning.StartLean)
    {
        float most = 0f, jump = 0f;
        for (int i = 0; i < ticks; i++)
        {
            float was = lean.Pitch;
            at = new Vector3d(at.X, at.Y + (speed * Tick * StickFigure.Metre), at.Z);
            lean.Step(at, StickFigure.Unrotated, gain, Tick);
            most = least ? Math.Min(most, lean.Pitch) : Math.Max(most, lean.Pitch);
            jump = Math.Max(jump, MathF.Abs(lean.Pitch - was));
        }

        return (most, jump);
    }
}
