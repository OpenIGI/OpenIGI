using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>A look turned layer by layer: the head straight to it, the trunk after it and only as far as it must.</summary>
public sealed class LookLayersTests
{
    private const float Tick = 1f / StealthTuning.TicksPerSecond;
    private static readonly StealthTuning Tuning = new();

    /// <summary>The head goes to what he looks at; the trunk comes only for what lies past its reach, and then stays where it is.</summary>
    [Fact]
    public void The_trunk_turns_only_for_what_is_past_its_reach_and_then_stays()
    {
        LookMode mode = Tuning.InvestigateLook;
        LookLayers look = new();

        Run(look, mode.Across, 0.2f, mode, 60);
        Assert.Equal(mode.Across, look.Turn, 1e-5f);
        Assert.Equal(0.2f, look.Nod, 1e-5f);
        Assert.Equal(mode.Across - mode.TrunkDead, look.Trunk, 1e-5f);

        // A glance a little the other way is still within its reach: the head alone goes.
        float trunk = look.Trunk;
        Run(look, -0.1f, 0f, mode, 60);
        Assert.Equal(-0.1f, look.Turn, 1e-5f);
        Assert.Equal(trunk, look.Trunk);

        // Nothing to look at: every layer comes back straight.
        for (int i = 0; i < 60; i++)
        {
            look.Straighten(mode, Tick);
        }

        Assert.True(look.Look.IsNone);
    }

    /// <summary>Each layer turns at its own speed, the head the faster.</summary>
    [Fact]
    public void Each_layer_turns_at_its_own_speed()
    {
        LookMode mode = Tuning.SearchLook;
        LookLayers look = new();

        look.Step(1f, 0f, mode, Tuning.TrunkLookLimit, Tick);

        Assert.Equal(mode.HeadSpeed * Tick, look.Turn, 1e-6f);
        Assert.Equal(mode.TrunkSpeed * Tick, look.Trunk, 1e-6f);
        Assert.True(look.Trunk < look.Turn);
    }

    /// <summary>However far aside he looks, his trunk turns no farther than a trunk does.</summary>
    [Fact]
    public void The_trunk_turns_no_farther_than_a_trunk_does()
    {
        LookLayers look = new();

        Run(look, Tuning.HeadGlanceLimit, 0f, Tuning.SearchLook, 90);

        Assert.Equal(Tuning.HeadGlanceLimit, look.Turn, 1e-5f);
        Assert.Equal(Tuning.TrunkLookLimit, look.Trunk, 1e-5f);
    }

    /// <summary>His body turning toward where he looks takes that much out of his look, and never turns it past straight.</summary>
    /// <param name="side">Which side he looks to.</param>
    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void His_body_coming_round_takes_its_turn_out_of_his_look(float side)
    {
        LookLayers look = new();
        Run(look, side * 0.9f, 0.1f, Tuning.SearchLook, 90);
        float trunk = look.Trunk;

        // Away from where he looks: nothing of it is his look's.
        look.Carry(-side * 0.3f);
        Assert.Equal(side * 0.9f, look.Turn, 1e-5f);

        look.Carry(side * 0.3f);
        Assert.Equal(side * 0.6f, look.Turn, 1e-5f);
        Assert.Equal(trunk - (side * 0.3f), look.Trunk, 1e-5f);
        Assert.Equal(0.1f, look.Nod, 1e-5f);

        look.Carry(side * 2f);
        Assert.Equal(0f, look.Turn);
        Assert.Equal(0f, look.Trunk);
    }

    /// <summary>A look let go comes back a step at a time, each part of it.</summary>
    [Fact]
    public void A_look_let_go_comes_back_a_step_at_a_time()
    {
        BodyLook look = new(0.5f, -0.2f, 0.05f);

        BodyLook next = look.Straightened(0.1f);

        Assert.Equal(new BodyLook(0.4f, -0.1f, 0f), next);
        Assert.True(next.Straightened(1f).IsNone);
    }

    private static void Run(LookLayers look, float turn, float nod, in LookMode mode, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            look.Step(turn, nod, mode, Tuning.TrunkLookLimit, Tick);
        }
    }
}
