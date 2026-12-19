using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>
/// A foot held where it plants: a still foot on the ground plants and stays put while the body turns over it; turned or left too far
/// behind it steps -- lifted, carried under the body and set down -- and plants there; told to wait, it pivots where it stands; moved
/// by the clip, it is the clip's.
/// </summary>
public sealed class FootHoldTests
{
    private const float Metre = StickFigure.Metre;
    private const float Tick = 1f / 30f;

    // A foot a little to the left of the body's middle, a couple of centimetres over its ground.
    private static readonly Vector3f Foot = new(-0.1f * Metre, 0f, 0.02f * Metre);

    /// <summary>A still foot on the ground plants; a lifted one does not.</summary>
    [Fact]
    public void A_still_foot_on_the_ground_plants()
    {
        FootHold planted = new();
        FootHold lifted = new();
        BodyPlacement placement = Facing(0f);

        for (int i = 0; i < 2; i++)
        {
            planted.Step(placement.ToWorld(Foot), 0.02f, placement, Tick);
            lifted.Step(placement.ToWorld(Foot), 0.3f, placement, Tick);
        }

        Assert.True(planted.Planted);
        Assert.False(lifted.Planted);
        Assert.Equal(Vector3f.Zero, planted.Slide);
    }

    /// <summary>Planted, the foot stays where it was while the body turns on the spot: its slide and twist put it back there.</summary>
    [Fact]
    public void Planted_the_foot_stays_put_through_a_turn()
    {
        FootHold hold = Planted();
        Vector3d heldAt = Facing(0f).ToWorld(Foot);
        float turn = 20f * MathF.PI / 180f;
        BodyPlacement turned = Facing(turn);

        hold.Step(turned.ToWorld(Foot), 0.02f, turned, Tick);

        Assert.True(hold.Planted);
        Vector3d drawn = turned.ToWorld(Foot + hold.Slide);
        Assert.True((drawn - heldAt).Length < 0.001 * Metre, $"the foot is drawn {(drawn - heldAt).Length / Metre:0.0000} m from where it planted");
        Assert.Equal(-turn, hold.Twist, 1e-4f);
    }

    /// <summary>Turned past its step, the foot is lifted, carried under the body in an arc and set down, then planted there.</summary>
    [Fact]
    public void Turned_past_its_step_it_lifts_steps_and_plants_again()
    {
        FootHold hold = Planted();
        BodyPlacement turned = Facing(IkTuning.StepTurn + 0.05f);

        float highest = 0f;
        int ticks = 0;
        do
        {
            hold.Step(turned.ToWorld(Foot), 0.02f, turned, Tick);
            highest = Math.Max(highest, hold.Lift);
            ticks++;
        }
        while (!hold.Planted && ticks < 30);

        Assert.True(hold.Planted, "planted again");
        Assert.InRange(ticks, (int)(IkTuning.StepSeconds / Tick), (int)MathF.Ceiling(IkTuning.StepSeconds / Tick) + 1);
        Assert.True(highest > 0.8f * IkTuning.StepHeight * Metre, $"lifted {highest / Metre:0.000} m at most");
        Assert.Equal(0f, hold.Lift);
        Assert.True(hold.Slide.Length < 1f && MathF.Abs(hold.Twist) < 1e-4f, "set down under the clip's foot, facing as the body does");
    }

    /// <summary>Told to wait while the other foot steps, a foot turned past the most a foot turns pivots where it stands.</summary>
    [Fact]
    public void Waiting_a_foot_pivots_where_it_stands()
    {
        FootHold hold = Planted();
        Vector3d heldAt = Facing(0f).ToWorld(Foot);
        BodyPlacement turned = Facing(IkTuning.UnplantTurn + 0.3f);

        hold.Step(turned.ToWorld(Foot), 0.02f, turned, Tick, mayStep: false);

        Assert.True(hold.Planted);
        Assert.False(hold.Stepping);
        Assert.Equal(-IkTuning.UnplantTurn, hold.Twist, 1e-4f);
        Vector3d drawn = turned.ToWorld(Foot + hold.Slide);
        Assert.True((drawn - heldAt).Length < 0.001 * Metre, "it stays on its spot");
    }

    /// <summary>A foot the clip moves at a walk lets go.</summary>
    [Fact]
    public void A_moving_foot_lets_go()
    {
        FootHold hold = Planted();
        BodyPlacement placement = Facing(0f);

        hold.Step(placement.ToWorld(Foot + new Vector3f(0f, 0.05f * Metre, 0f)), 0.02f, placement, Tick);

        Assert.False(hold.Planted);
    }

    private static FootHold Planted()
    {
        FootHold hold = new();
        BodyPlacement placement = Facing(0f);
        hold.Step(placement.ToWorld(Foot), 0.02f, placement, Tick);
        hold.Step(placement.ToWorld(Foot), 0.02f, placement, Tick);
        Assert.True(hold.Planted);
        return hold;
    }

    // The body on the spot, turned about its up from facing along Y.
    private static BodyPlacement Facing(float turn)
    {
        float c = MathF.Cos(turn), s = MathF.Sin(turn);
        BodyFrame frame = new(new Vector3f(c, s, 0f), new Vector3f(-s, c, 0f), Vector3f.UnitZ, Metre);
        return new BodyPlacement(new Vector3d(1000.0, 2000.0, 0.0), frame, 0f);
    }
}
