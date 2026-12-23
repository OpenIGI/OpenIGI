using OpenIGI.Core.Graphics;
using OpenIGI.Presentation.Igi1.World;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class ReflectedTerrainTests
{
    [Theory]
    [InlineData(0, 0f)]
    [InlineData(85, .25f)]
    [InlineData(170, .75f)]
    [InlineData(255, 1f)]
    public void CasterUsesTheRasterPassSelector(byte selector, float expected) =>
        Assert.Equal(expected, TerrainShadowCaster.PassWeight(Bgra32.White.WithAlpha(selector), .25f));

    [Fact]
    public void RefinedCornersRetainTheirBlendedWeights()
    {
        Bgra32 growing = Bgra32.FromRgb(51, 102, 0);
        Bgra32 shrinking = Bgra32.FromRgb(204, 0, 102);
        Assert.Equal(.3f, TerrainShadowCaster.PassWeight(growing, .25f), 5);
        Assert.Equal(.7f, TerrainShadowCaster.PassWeight(shrinking, .25f), 5);
    }
}
