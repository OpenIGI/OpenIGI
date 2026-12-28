using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Both ways of supplying a guard's forward axis use the same planar body search.</summary>
public sealed class GuardBodySightTests
{
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(0, 0.99, false)]
    [InlineData(0, 1, true)]
    [InlineData(0, 61440, true)]
    [InlineData(0, 61440.01, false)]
    [InlineData(0, -4096, false)]
    [InlineData(1732, 1000, true)]
    [InlineData(1733, 1000, false)]
    public void Guard_yaw_and_orientation_agree_at_the_limits(double x, double y, bool visible)
    {
        Vector3d eye = new(100, 200, 300);
        Vector3d body = new(100 + x, 200 + y, -90000);
        GuardBodySight sight = new(eye, body);
        Assert.Equal(visible, sight.InCone(0.0));
        Assert.Equal(visible, sight.InCone(Matrix3f.Identity));
        Assert.Equal(new Vector3d(body.X, body.Y, body.Z + 1228.8), sight.Target);
    }

    [Fact]
    public void Rotating_left_uses_the_second_column_and_preserves_a_tilted_forward_axis()
    {
        GuardBodySight sight = new(default, new Vector3d(-4096, 0, 0));
        Assert.True(sight.InCone(Math.PI / 2));
        Assert.True(sight.InCone(new Matrix3f(0, -1, 0, 1, 0, 0, 0, 0, 1)));
        Assert.True(sight.InCone(new Matrix3f(0, -0.5f, 0, 1, 0, 0, 0, 0.866f, 1)));
        Assert.False(sight.InCone(new Matrix3f(0, -0.499f, 0, 1, 0, 0, 0, 0.866f, 1)));
    }

    [Fact]
    public void A_level_wide_sweep_and_staggered_guards_share_the_simulation_interval()
    {
        int[] ticks = [.. Enumerable.Range(1, 20)];
        Assert.Equal([10, 20], ticks.Where(tick => GuardBodySight.IsDue(tick)));
        Assert.Equal([3, 13], ticks.Where(tick => GuardBodySight.IsDue(tick, 107)));
    }
}
