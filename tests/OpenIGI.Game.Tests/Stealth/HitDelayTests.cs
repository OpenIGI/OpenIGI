using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// How long a guard's rounds cannot hit a target who has come into his sight: a second and a half, less for a target close by,
/// rushing him or fought by many, more for one moving across him or part hidden, and never under a tenth of a second or over
/// a second and a half.
/// </summary>
public sealed class HitDelayTests
{
    private const double Metre = StealthTuning.Metre;
    private static readonly HitDelay Wait = HitDelay.Standard;
    private static readonly TargetExposure Open = new(0f, 0f, 0f, 1);

    /// <summary>The factors are the ones set down.</summary>
    [Fact]
    public void TheFactorsAreTheOnesSetDown()
    {
        Assert.Equal(0.5f, Wait.ForDistance(0));
        Assert.Equal(0.75f, Wait.ForDistance(5 * Metre));
        Assert.Equal(0.875f, Wait.ForDistance(7.5 * Metre), 4);
        Assert.Equal(1f, Wait.ForDistance(10 * Metre));
        Assert.Equal(2f, Wait.ForDistance(20 * Metre));
        Assert.Equal(2.5f, Wait.ForDistance(60 * Metre));

        Assert.Equal(1f, Wait.ForMovement(0f, 0f));
        Assert.Equal(1f, Wait.ForMovement(0f, 90f));
        Assert.Equal(0.5f, Wait.ForMovement(2f, 0f));
        Assert.Equal(0.75f, Wait.ForMovement(1f, 0f));
        Assert.Equal(2f, Wait.ForMovement(2f, 60f));
        Assert.Equal(2f, Wait.ForMovement(5f, 180f));
        Assert.Equal(1.25f, Wait.ForMovement(2f, 30f));

        Assert.Equal(1f, Wait.ForCover(0f));
        Assert.Equal(1.5f, Wait.ForCover(0.3f));
        Assert.Equal(2f, Wait.ForCover(0.6f));
        Assert.Equal(2f, Wait.ForCover(1f));

        Assert.Equal(1f, Wait.ForAttackers(0));
        Assert.Equal(1f, Wait.ForAttackers(1));
        Assert.Equal(0.9f, Wait.ForAttackers(2));
        Assert.Equal(0.7f, Wait.ForAttackers(4));
        Assert.Equal(0.7f, Wait.ForAttackers(9));
    }

    /// <summary>The wait is the base times every factor, held between its bounds.</summary>
    [Fact]
    public void TheWaitIsTheBaseTimesEveryFactorWithinItsBounds()
    {
        Assert.Equal(1.5f, Wait.Seconds(10 * Metre, Open));
        Assert.Equal(1.5f, Wait.Seconds(50 * Metre, Open));
        Assert.Equal(0.75f, Wait.Seconds(0, Open));
        Assert.Equal(1.125f, Wait.Seconds(5 * Metre, Open));

        // Rushing him from ten metres: half. Across him there: twice, which the most it may be cuts back.
        Assert.Equal(0.75f, Wait.Seconds(10 * Metre, new TargetExposure(2f, 0f, 0f, 1)));
        Assert.Equal(1.5f, Wait.Seconds(10 * Metre, new TargetExposure(2f, 90f, 0f, 1)));

        // Right by him, rushing him, four on him: 1.5 x 0.5 x 0.5 x 0.7.
        Assert.Equal(0.2625f, Wait.Seconds(0, new TargetExposure(2f, 0f, 0f, 4)), 4);

        // Right by him and hidden to the chest: 1.5 x 0.5 x 2.
        Assert.Equal(1.5f, Wait.Seconds(0, new TargetExposure(0f, 0f, 0.67f, 1)));
        Assert.Equal(45, Wait.Ticks(10 * Metre, Open));
        Assert.Equal(45, Wait.MostTicks);
        Assert.Equal(1.5f, Wait.Seconds(10 * Metre, default));
    }
}
