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

    /// <summary>A human he cannot make out at that distance is never made out; nearer takes less time; the edge of his eye takes more.</summary>
    [Fact]
    public void TheTimeGrowsWithDistanceDarkAndTheEdgeOfTheEye()
    {
        float near = Seconds(Seen(8, SightZone.Primary, 1f));
        float far = Seconds(Seen(20, SightZone.Primary, 1f));
        float edge = Seconds(Seen(8, SightZone.Peripheral, 1f) with { Bearing = 1.047198f });
        float dim = Seconds(Seen(8, SightZone.Primary, 0.5f));

        Assert.InRange(near, 0.8f, 0.9f);
        Assert.True(far > near);
        Assert.True(edge > near);
        Assert.True(dim > near);
        Assert.Equal(0f, Seconds(Seen(20, SightZone.Primary, 0.1f)));
        Assert.True(AwarenessMeter.SecondsToDetect(Seen(20, SightZone.Primary, 1f), Tuning, SightState.Calm, baseAlert: true) < far);
    }

    /// <summary>A crouch takes him longer and a run less; in a fight he is quick, and after one quicker than calm.</summary>
    [Fact]
    public void TheTimeFollowsTheStanceAndHisFrameOfMind()
    {
        StealthSighting standing = Seen(20, SightZone.Primary, 1f);
        StealthSighting crouched = standing with { Stance = TargetStance.Crouched };
        StealthSighting running = standing with { Stance = TargetStance.Running };

        Assert.True(Seconds(crouched) > Seconds(standing));
        Assert.True(Seconds(running) < Seconds(standing));
        Assert.True(Seconds(standing, SightState.Fighting) < Seconds(standing, SightState.AfterFight));
        Assert.True(Seconds(standing, SightState.AfterFight) < Seconds(standing));
    }

    /// <summary>The times straight ahead, the times to the side between the angles they are given at, and the times close by.</summary>
    [Fact]
    public void TheTimesAreTheOnesSetDown()
    {
        DetectionTimes times = DetectionTimes.Standard;

        Assert.Equal(new DetectTime(0.1f, 2.5f), times.StraightAhead(TargetStance.Standing, SightState.Calm));
        Assert.Equal(new DetectTime(0.1f, 3.5f), times.StraightAhead(TargetStance.Crouched, SightState.Calm));
        Assert.Equal(new DetectTime(0.1f, 0.5f), times.StraightAhead(TargetStance.Running, SightState.Fighting));
        Assert.Equal(new DetectTime(0.5f, 3.0f), times.ToTheSide(TargetStance.Standing, SightState.Calm, 0.2f));
        Assert.Equal(3.1f, times.ToTheSide(TargetStance.Standing, SightState.Calm, 0.7853982f).Far, 3);
        Assert.Equal(0.75f, times.ToTheSide(TargetStance.Crouched, SightState.Calm, -1.308997f).Near, 3);
        Assert.Equal(new DetectTime(0.5f, 3.5f), times.ToTheSide(TargetStance.Standing, SightState.Calm, 2f));
        Assert.Equal(new DetectTime(0.1f, 0.66f), times.CloseBy(TargetStance.Crouched, SightState.Calm));
        Assert.Equal(1.3f, new DetectTime(0.1f, 2.5f).At(0.5f), 3);
    }

    /// <summary>Watched in the open at ten metres, the meter fills in about a second.</summary>
    [Fact]
    public void AClearSightingFillsTheMeterInAboutASecond()
    {
        Assert.InRange(TicksToFill(Seen(10, SightZone.Primary, 1f), 1f), 24, 36);
    }

    /// <summary>Close by he is quick whichever way he faces and however dark it is, but never at once: the player has a moment.</summary>
    [Fact]
    public void CloseByHeIsQuickButNotAtOnce()
    {
        Assert.InRange(TicksToFill(Seen(1.5, SightZone.Primary, 0.2f), 1f), 5, 9);
        Assert.InRange(TicksToFill(Seen(4, SightZone.Peripheral, 1f) with { Bearing = 1.5f }, 1f), 10, 16);
        Assert.InRange(TicksToFill(Seen(4, SightZone.Peripheral, 1f) with { Bearing = 1.5f, Stance = TargetStance.Crouched }, 1f), 14, 20);
    }

    /// <summary>A guard the human has never had in view takes three times as long.</summary>
    [Fact]
    public void AGuardNeverLookedAtTakesThreeTimesAsLong()
    {
        int watched = TicksToFill(Seen(10, SightZone.Primary, 1f), 1f);
        int unwatched = TicksToFill(Seen(10, SightZone.Primary, 1f), Tuning.UnwatchedTimeScale);

        Assert.InRange(unwatched, (watched * 3) - 6, (watched * 3) + 6);
    }

    [Fact]
    public void CloseResponseRequiresAVisibleExposedThreatAhead()
    {
        StealthSighting clear = Seen(5, SightZone.Primary, 1f);
        foreach (StealthSighting other in new[]
        {
            clear with { Zone = SightZone.None },
            clear with { Stance = TargetStance.Crouched },
            Seen(5, SightZone.Peripheral, 1f),
            Seen(5, SightZone.Primary, 0.3f),
            Seen(20, SightZone.Primary, 1f),
        })
        {
            AwarenessMeter meter = new(-1), ordinary = new(-1);
            meter.Observe(clear, 0, Tuning, SightState.Calm, false, closeTicks: Tuning.CloseResponse.Calm);
            Assert.NotNull(meter.ReadyTick);
            ordinary.Observe(clear, 0, Tuning, SightState.Calm, false, closeTicks: Tuning.CloseResponse.Calm);
            meter.Observe(other, 4, Tuning, SightState.Calm, false, closeTicks: Tuning.CloseResponse.Calm);
            ordinary.Observe(other, 4, Tuning, SightState.Calm, false);
            Assert.Null(meter.ReadyTick);
            Assert.Equal(ordinary.Value, meter.Value);
        }
    }

    [Fact]
    public void TurningAroundMidGlimpseOnlyRemovesTheUnwatchedPenalty()
    {
        AwarenessMeter meter = new(-1);
        StealthSighting clear = Seen(8, SightZone.Primary, 1f);
        meter.Observe(clear with { Unwatched = true }, 0, Tuning, SightState.Calm, false,
            Tuning.UnwatchedTimeScale, Tuning.CloseResponse.Calm);
        float initial = meter.Value;
        meter.Observe(clear, 4, Tuning, SightState.Calm, false, closeTicks: Tuning.CloseResponse.Calm);
        Assert.Equal(Tuning.UnwatchedTimeScale, (meter.Value - initial) / initial, 3);
        Assert.Null(meter.ReadyTick);
        meter.Observe(clear with { Zone = SightZone.None }, 8, Tuning, SightState.Calm, false);
        meter.Observe(clear, 12, Tuning, SightState.Calm, false, closeTicks: Tuning.CloseResponse.Calm);
        Assert.NotNull(meter.ReadyTick);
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

    private static float Seconds(in StealthSighting sighting, SightState state = SightState.Calm) =>
        AwarenessMeter.SecondsToDetect(sighting, Tuning, state, baseAlert: false);

    // How many ticks of sweeps, one every other tick, fill a fresh meter.
    private static int TicksToFill(in StealthSighting sighting, float timeScale)
    {
        AwarenessMeter meter = new(-1);
        int tick = 0;
        while (!meter.Full && tick < 600)
        {
            tick += 2;
            meter.Observe(sighting, tick, Tuning, SightState.Calm, baseAlert: false, timeScale);
        }

        return tick;
    }

    private static StealthSighting Seen(double metres, SightZone zone, float visibility) =>
        new(-1, new Vector3d(0, metres * Metre, 0), metres * Metre, zone, zone == SightZone.Primary ? 26 * Metre : 10 * Metre, visibility, Alive: true);
}
