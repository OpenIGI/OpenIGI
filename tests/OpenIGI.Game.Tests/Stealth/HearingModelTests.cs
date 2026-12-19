using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>The modern mind's ears: how far things carry, how walls muffle them, and how well a guard places them.</summary>
public sealed class HearingModelTests
{
    private const double Metre = StealthTuning.Metre;

    /// <summary>A suppressed shot carries eight metres; a loud one as far as its record says.</summary>
    [Fact]
    public void QuietShotsCarryEightMetresAndLoudOnesTheirOwn()
    {
        Assert.Equal(8 * Metre, HearingModel.ShotRadius(1 * Metre));
        Assert.Equal(8 * Metre, HearingModel.ShotRadius(5 * Metre));
        Assert.Equal(30 * Metre, HearingModel.ShotRadius(30 * Metre));
        Assert.True(HearingModel.IsQuietShot(HearingModel.ShotRadius(1 * Metre)));
        Assert.False(HearingModel.IsQuietShot(30 * Metre));
    }

    /// <summary>Running is the loudest and walking half of it; crouched, a run is a little quieter and a walk is silent.</summary>
    [Fact]
    public void FootstepsCarryByCrouchAndGait()
    {
        double ground = 10 * Metre;

        Assert.Equal(ground, HearingModel.FootstepRadius(ground, crouched: false, StealthGait.Running));
        Assert.Equal(5 * Metre, HearingModel.FootstepRadius(ground, crouched: false, StealthGait.Walking), 6);
        Assert.Equal(5 * Metre, HearingModel.FootstepRadius(ground, crouched: false, StealthGait.Still), 6);
        Assert.Equal(8 * Metre, HearingModel.FootstepRadius(ground, crouched: true, StealthGait.Running), 6);
        Assert.Equal(0.0, HearingModel.FootstepRadius(ground, crouched: true, StealthGait.Walking));
    }

    /// <summary>Within six tenths of how far they carry, footsteps tell the listener where the walker is.</summary>
    [Fact]
    public void FootstepsCloseByAreKnownForSomeoneThere()
    {
        Assert.Equal(HeardEvent.FootstepClose, HearingModel.FootstepAt(6 * Metre, 10 * Metre));
        Assert.Equal(HeardEvent.Footstep, HearingModel.FootstepAt(6.1 * Metre, 10 * Metre));
        Assert.Equal(HeardEvent.FootstepClose, HearingModel.FootstepAt(3 * Metre, 5 * Metre));
    }

    /// <summary>What the guards do about each kind of thing heard is the table's row for it.</summary>
    [Fact]
    public void TheEventTableIsTheOneSetDown()
    {
        EventTable table = EventTable.Standard;
        const int Second = StealthTuning.TicksPerSecond;

        // Footsteps are lost on him for a second and a half after gunfire; someone heard to fall, for a second.
        Assert.Equal(new EventResponse(ReactionKind.Big, Run: false, 10 * Second, 0, 15, StopDistance: 1 * Metre, DeafTicks: 45), table.Of(HeardEvent.Footstep));
        Assert.Equal(new EventResponse(ReactionKind.Big, Run: true, 0, 0, 6, DeafTicks: 45), table.Of(HeardEvent.FootstepClose));
        Assert.Equal(new EventResponse(ReactionKind.Surprise, Run: false, 0, 3, 6, StopDistance: 2 * Metre), table.Of(HeardEvent.FriendShot));
        Assert.Equal(new EventResponse(ReactionKind.Surprise, Run: false, 0, 6, 12, StopDistance: 2 * Metre), table.Of(HeardEvent.FriendShotFar));
        Assert.Equal(new EventResponse(ReactionKind.Big, Run: false, 10 * Second, 0, 12, DeafTicks: Second), table.Of(HeardEvent.BodyFall));
        Assert.Equal(new EventResponse(ReactionKind.Big, Run: false, 20 * Second, 0, 15, 8 * Metre), table.Of(HeardEvent.ThrownObject));
        Assert.Equal(new EventResponse(ReactionKind.Big, Run: true, 0, 3, 18, 10 * Metre), table.Of(HeardEvent.RoundStrike));
        Assert.Equal(new EventResponse(ReactionKind.Surprise, Run: false, 0, 3, 12, 4 * Metre), table.Of(HeardEvent.RoundPast));
        Assert.Equal(new EventResponse(ReactionKind.Surprise, Run: true, 0, 3, 30), table.Of(HeardEvent.Shot));
        Assert.Equal(new EventResponse(ReactionKind.Surprise, Run: true, 0, 0, 30), table.Of(HeardEvent.Explosion));
        Assert.Equal(ReactionKind.None, table.Of(HeardEvent.Hit).Reaction);
        Assert.Equal(HeardEvent.Shot, EventTable.EventOf(StealthStimulusKind.Gunshot));
        Assert.Equal(HeardEvent.Noise, EventTable.EventOf(StealthStimulusKind.Noise));
    }

    /// <summary>The wait before he sets off goes four fifths by how far off the thing was and one fifth by chance.</summary>
    [Fact]
    public void TheWaitGoesMostlyByDistance()
    {
        EventResponse shot = EventTable.Standard.Of(HeardEvent.Shot);

        Assert.Equal(3, shot.DelayTicks(far: 0f, chance: 0f, distanceShare: 0.8f));
        Assert.Equal(30, shot.DelayTicks(far: 1f, chance: 1f, distanceShare: 0.8f));
        Assert.Equal(25, shot.DelayTicks(far: 1f, chance: 0f, distanceShare: 0.8f));
        Assert.Equal(8, shot.DelayTicks(far: 0f, chance: 1f, distanceShare: 0.8f));
        Assert.Equal(30, shot.DelayTicks(far: 3f, chance: 2f, distanceShare: 0.8f));
    }

    /// <summary>A wall between makes a noise seem further off.</summary>
    [Fact]
    public void AWallMuffles()
    {
        Assert.Equal(5 * Metre, HearingModel.HeardDistance(5 * Metre, clear: true));
        Assert.Equal(8 * Metre, HearingModel.HeardDistance(5 * Metre, clear: false), 6);
    }

    /// <summary>A noise close by is placed exactly; one at the edge of its reach is placed within three metres, the same way each time.</summary>
    [Fact]
    public void FarNoisesArePlacedRoughlyAndRepeatably()
    {
        Vector3d at = new(10 * Metre, 20 * Metre, 0);
        Assert.Equal(at, HearingModel.Perceived(at, 0.5 * Metre, 12 * Metre, Fixed));

        double worst = 0;
        for (int seed = 0; seed < 50; seed++)
        {
#pragma warning disable CA5394 // A seeded stream stands in for the guard's own; nothing here is secret.
            Random stream = new(seed);
            Vector3d guess = HearingModel.Perceived(at, 12 * Metre, 12 * Metre, stream.Next);
#pragma warning restore CA5394
            worst = Math.Max(worst, Vector3d.Distance(at, guess));
            Assert.Equal(at.Z, guess.Z);
        }

        Assert.InRange(worst, 1 * Metre, HearingModel.MostJitter + 1);
        Assert.Equal(HearingModel.Perceived(at, 9 * Metre, 12 * Metre, Fixed), HearingModel.Perceived(at, 9 * Metre, 12 * Metre, Fixed));
    }

    private static int Fixed(int bound) => bound - 1;
}
