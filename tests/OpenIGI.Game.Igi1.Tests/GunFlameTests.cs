using OpenIGI.Presentation.Igi1;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

public sealed class GunFlameTests
{
    [Fact]
    public void OneRoundSurvivesCatchUpTicksButDoesNotRepeatOnUncappedFrames()
    {
        GunFlame flame = new();
        flame.Observe(10, 0);
        Assert.False(flame.Visible(10));

        // One firing tick followed by a quiet tick before rendering. The serial persists.
        flame.Observe(11, 1);
        Assert.True(flame.Visible(11));
        Assert.True(flame.Visible(11));
        for (ulong frame = 12; frame <= 18; frame++)
        {
            flame.Observe(frame, 1);
            Assert.False(flame.Visible(frame));
        }
    }

    [Fact]
    public void ContinuousFireAlternatesAndAQuietGapResetsThePhase()
    {
        GunFlame flame = new();
        for (int i = 0; i < 6; i++)
        {
            ulong frame = (ulong)(40 + i);
            flame.Observe(frame, i + 1);
            Assert.Equal(i % 2 == 0, flame.Visible(frame));
        }

        // The last shot was on an odd frame. Its second eligible frame is even.
        Assert.True(flame.Visible(46));
        Assert.False(flame.Visible(47));
        flame.Observe(49, 7);
        Assert.True(flame.Visible(49));
    }

    [Fact]
    public void FirstVisibleFrameCanBeOneFrameLateButNeverTwo()
    {
        GunFlame flame = new();
        flame.Observe(0, 1);
        Assert.True(flame.Visible(1));
        Assert.False(flame.Visible(2));
        flame.Observe(3, 2);
        Assert.False(flame.Visible(5));
    }

    [Fact]
    public void GunsSharingAModelHaveIndependentPhasesAndHandleSerialWrap()
    {
        GunFlame left = new();
        GunFlame right = new();
        left.Observe(10, 255);
        Assert.True(left.Visible(10));
        Assert.False(right.Visible(10));
        left.Observe(11, 0);
        right.Observe(11, 255);
        Assert.False(left.Visible(11));
        Assert.True(right.Visible(11));
        Assert.True(left.Visible(12));
        Assert.False(right.Visible(12));
    }
}
