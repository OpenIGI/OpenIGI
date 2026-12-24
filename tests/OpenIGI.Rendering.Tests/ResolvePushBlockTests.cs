using Xunit;

namespace OpenIGI.Rendering.Tests;

public sealed class ResolvePushBlockTests
{
    [Theory]
    [InlineData(false, 0.6f, 6f)]
    [InlineData(true, 0.6f, 0.6f)]
    [InlineData(true, 1f, 1f)]
    public void Diagnostic_gain_is_independent_of_scene_exposure(bool mask, float gain, float expected)
    {
        Span<float> block = stackalloc float[ResolvePushBlock.Floats];
        ResolvePushBlock.Write(
            block,
            new PostProcessSettings(Exposure: 3f),
            new ResolveFrameState(AdaptedExposure: 2f, MaskView: mask, MaskScale: gain));

        Assert.Equal(expected, block[0]);
        Assert.Equal(mask ? 1f : 0f, block[3]);
    }
}
