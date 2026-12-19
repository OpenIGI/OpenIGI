using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>Whether a guard in a fight turns from the enemy he has onto another he sees.</summary>
public sealed class TargetChoiceTests
{
    private const double Metre = StealthTuning.Metre;
    private static readonly StealthTuning Tuning = new();

    /// <summary>
    /// Seeing his own enemy, he turns only on one nearer by a margin that grows with how far off his own is -- a metre, two, then
    /// five -- and an enemy within three metres he leaves for nobody.
    /// </summary>
    /// <param name="own">How far off his own enemy is, in metres.</param>
    /// <param name="other">How far off the other is, in metres.</param>
    /// <param name="turns">Whether he turns.</param>
    [Theory]
    [InlineData(2.5, 0.5, false)]
    [InlineData(4.0, 3.5, false)]
    [InlineData(4.0, 2.9, true)]
    [InlineData(8.0, 6.5, false)]
    [InlineData(8.0, 5.9, true)]
    [InlineData(20.0, 15.5, false)]
    [InlineData(20.0, 14.9, true)]
    [InlineData(60.0, 55.5, false)]
    [InlineData(60.0, 54.0, true)]
    [InlineData(20.0, 25.0, false)]
    public void HeKeepsHisEnemyUnlessAnotherIsNearerByAMarginThatGrowsWithRange(double own, double other, bool turns) =>
        Assert.Equal(turns, TargetChoice.Switches(Tuning, seesHisOwn: true, own * Metre, other * Metre, unseenTicks: 0));

    /// <summary>His own enemy out of his sight for half a second, he turns on one he does see, nearer or not.</summary>
    [Fact]
    public void HisOwnOutOfSightAMomentHeTurnsOnOneHeSees()
    {
        Assert.False(TargetChoice.Switches(Tuning, seesHisOwn: false, 5 * Metre, 40 * Metre, Tuning.TargetSwitchLostTicks - 1));
        Assert.True(TargetChoice.Switches(Tuning, seesHisOwn: false, 5 * Metre, 40 * Metre, Tuning.TargetSwitchLostTicks));
        Assert.True(TargetChoice.Switches(Tuning, seesHisOwn: false, 2 * Metre, 40 * Metre, Tuning.TargetSwitchLostTicks));
    }
}
