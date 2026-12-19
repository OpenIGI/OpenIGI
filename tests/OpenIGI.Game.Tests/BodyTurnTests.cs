using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>
/// A body drawn turning after its facing: a facing turned in one tick is drawn coming round over a moment, never faster than a body
/// turns, the trunk leading the hips; off, it is drawn as it faces; laid on the pose, the hips turn about the body's up and the head
/// ends up turned by the upper body's share.
/// </summary>
public sealed class BodyTurnTests
{
    private const float Tick = 1f / 30f;

    /// <summary>A half turn in one tick is drawn coming round over the next moment, easing in, no faster than a body turns.</summary>
    [Fact]
    public void A_snapped_turn_is_drawn_coming_round()
    {
        BodyTurn turn = new();
        turn.Step(0f, on: true, Tick);
        turn.Step(MathF.PI, on: true, Tick);

        float was = MathF.Abs(turn.Lag);
        Assert.True(was > MathF.PI - (IkTuning.MostTurnSpeed * Tick) - 1e-4f, $"it starts {was * 180f / MathF.PI:0}° behind");
        int ticks = 1;
        while (turn.Lag != 0f && ticks < 60)
        {
            turn.Step(MathF.PI, on: true, Tick);
            float now = MathF.Abs(turn.Lag);
            Assert.True(now < was, "it only ever comes round");
            Assert.True(was - now <= (IkTuning.MostTurnSpeed * Tick) + 1e-4f, "no faster than a body turns");
            Assert.True(MathF.Abs(turn.Lead) <= IkTuning.MostTrunkLead, "the trunk leads no further than it can");
            Assert.Equal(turn.Lag + turn.Lead, turn.UpperYaw, 1e-6f);
            was = now;
            ticks++;
        }

        Assert.InRange(ticks, 10, 40);
    }

    /// <summary>Off, the body is drawn as it faces, however its facing turns.</summary>
    [Fact]
    public void Off_it_is_drawn_as_it_faces()
    {
        BodyTurn turn = new();
        turn.Step(0f, on: true, Tick);
        turn.Step(2f, on: false, Tick);

        Assert.Equal(0f, turn.Lag);
        Assert.Equal(0f, turn.UpperYaw);
    }

    /// <summary>Laid on a pose, the feet turn about the body's up by the hips' lag, and the head by the upper body's.</summary>
    [Fact]
    public void Laid_on_a_pose_the_hips_and_the_upper_body_turn_their_shares()
    {
        (BonePose standing, HumanRig rig) = StickFigure.Standing();
        BodyTurn turn = new();
        turn.Step(0f, on: true, Tick);
        turn.Step(MathF.PI / 2f, on: true, Tick);

        BonePose turned = turn.Apply(standing, rig, Vector3f.UnitZ);

        Vector3f foot = new AxisTurn(Vector3f.UnitZ, turn.Lag).Rotate(standing.Positions[StickFigure.LeftFoot]);
        Assert.True((turned.Positions[StickFigure.LeftFoot] - foot).Length < 1f, "the foot turns about the body's up by the hips' lag");
        Assert.Equal(MathF.Abs(turn.Lag), StickFigure.TurnOf(standing, turned, StickFigure.LeftFoot), 1e-3f);
        Assert.Equal(MathF.Abs(turn.UpperYaw), StickFigure.TurnOf(standing, turned, StickFigure.Head), 1e-3f);
        Assert.Same(standing, new BodyTurn().Apply(standing, rig, Vector3f.UnitZ));
    }
}
