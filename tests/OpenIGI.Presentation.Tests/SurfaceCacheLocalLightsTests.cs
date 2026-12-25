using OpenIGI.Presentation.Lighting;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class SurfaceCacheLocalLightsTests
{
    [Fact]
    public void CardMasksCoverTheEntirePageAndCrossVectorBoundaries()
    {
        float[] lights = new float[129 * 12];
        lights[31 * 12] = 8f;
        lights[(31 * 12) + 3] = 2f;
        lights[32 * 12] = 4f;
        lights[127 * 12] = 4.2f;
        lights[128 * 12] = -4f;

        uint[] mask = new uint[8];
        SurfaceCacheLocalLights.MarkCandidates([0f, 0f, 0f, 2f], lights, mask);
        Assert.Equal(uint.MaxValue, mask[0]);
        Assert.Equal(uint.MaxValue, mask[1]);
        Assert.Equal(0x7fffffffu, mask[3]);
        Assert.Equal(1u, mask[4]);
        Assert.Equal(0u, mask[7]);
    }
}
