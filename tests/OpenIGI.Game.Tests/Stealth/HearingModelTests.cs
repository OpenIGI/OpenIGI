using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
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

    /// <summary>Crouching is quiet, not silent; running is the loudest.</summary>
    [Fact]
    public void FootstepsCarryByCrouchAndGait()
    {
        double ground = 10 * Metre;
        double crouched = HearingModel.FootstepRadius(ground, crouched: true, StealthGait.Running);
        double walking = HearingModel.FootstepRadius(ground, crouched: false, StealthGait.Walking);
        double running = HearingModel.FootstepRadius(ground, crouched: false, StealthGait.Running);

        Assert.Equal(3 * Metre, crouched, 6);
        Assert.Equal(6 * Metre, walking, 6);
        Assert.Equal(ground, running);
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
