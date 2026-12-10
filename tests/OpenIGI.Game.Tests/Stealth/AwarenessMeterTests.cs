using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>The modern mind's detection meter and what it reads a human by: light, stance, movement, distance and where in view.</summary>
public sealed class AwarenessMeterTests
{
    private const double Metre = StealthTuning.Metre;
    private static readonly StealthTuning Tuning = new();

    /// <summary>The dark hides, a crouch hides more, and moving gives some of it back.</summary>
    [Fact]
    public void VisibilityFollowsLightStanceAndMovement()
    {
        float lit = TargetVisibility.Of(1f, crouched: false, StealthGait.Still, flash: false);
        float dark = TargetVisibility.Of(0f, crouched: false, StealthGait.Still, flash: false);
        float darkCrouched = TargetVisibility.Of(0f, crouched: true, StealthGait.Still, flash: false);
        float darkRunning = TargetVisibility.Of(0f, crouched: false, StealthGait.Running, flash: false);

        Assert.Equal(1f, lit);
        Assert.True(dark < 0.2f);
        Assert.True(darkCrouched < dark);
        Assert.True(darkRunning > dark);
        Assert.Equal(1f, TargetVisibility.Of(0f, crouched: true, StealthGait.Still, flash: true));
        Assert.True(darkCrouched >= TargetVisibility.Minimum);
    }

    /// <summary>A human he cannot make out at that distance fills nothing; nearer fills faster; the edge of his eye fills slower.</summary>
    [Fact]
    public void TheRateFallsWithDistanceDarkAndTheEdgeOfTheEye()
    {
        float near = AwarenessMeter.RatePerSecond(Seen(5, SightZone.Primary, 1f), Tuning, 1f, baseAlert: false);
        float far = AwarenessMeter.RatePerSecond(Seen(20, SightZone.Primary, 1f), Tuning, 1f, baseAlert: false);
        float edge = AwarenessMeter.RatePerSecond(Seen(5, SightZone.Peripheral, 1f), Tuning, 1f, baseAlert: false);
        float tooDark = AwarenessMeter.RatePerSecond(Seen(20, SightZone.Primary, 0.1f), Tuning, 1f, baseAlert: false);

        Assert.True(near > far);
        Assert.True(edge < near);
        Assert.Equal(0f, tooDark);
        Assert.True(AwarenessMeter.RatePerSecond(Seen(20, SightZone.Primary, 1f), Tuning, 1f, baseAlert: true) > far);
    }

    /// <summary>Watched in the open at ten metres, the meter fills in about a second; never before the player's moment to react.</summary>
    [Fact]
    public void AClearSightingFillsTheMeterInAboutASecond()
    {
        AwarenessMeter meter = new(-1);
        int tick = 0;
        while (!meter.Full && tick < 300)
        {
            tick += 4;
            meter.Observe(Seen(10, SightZone.Primary, 1f), tick, Tuning, 1f, baseAlert: false);
        }

        Assert.InRange(tick, Tuning.MinimumTicksToDetect, 45);
    }

    /// <summary>Right in front of him and close, he knows at once.</summary>
    [Fact]
    public void CloseInFrontIsInstant()
    {
        AwarenessMeter meter = new(-1);
        meter.Observe(Seen(1.5, SightZone.Primary, 0.2f), 4, Tuning, 1f, baseAlert: false);

        Assert.True(meter.Full);
    }

    /// <summary>Out of sight, the meter holds a while, then falls, more slowly for a searcher.</summary>
    [Fact]
    public void TheMeterHoldsThenFades()
    {
        AwarenessMeter calm = new(-1), searcher = new(-1);
        calm.Raise(0.5f, default, 0);
        searcher.Raise(0.5f, default, 0);
        for (int tick = 1; tick <= Tuning.HoldTicks; tick++)
        {
            calm.Fade(tick, Tuning, searching: false);
        }

        Assert.Equal(0.5f, calm.Value);
        for (int tick = Tuning.HoldTicks + 1; tick <= Tuning.HoldTicks + 60; tick++)
        {
            calm.Fade(tick, Tuning, searching: false);
            searcher.Fade(tick, Tuning, searching: true);
        }

        Assert.True(calm.Value < searcher.Value);
        Assert.True(searcher.Value < 0.5f);
    }

    private static StealthSighting Seen(double metres, SightZone zone, float visibility) =>
        new(-1, new Vector3d(0, metres * Metre, 0), metres * Metre, zone, zone == SightZone.Primary ? 26 * Metre : 10 * Metre, visibility, Alive: true);
}
