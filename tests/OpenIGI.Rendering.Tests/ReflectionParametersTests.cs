using Xunit;

namespace OpenIGI.Rendering.Tests;

public sealed class ReflectionParametersTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SkylessFlagIsClearedWhenReturningOutdoors(bool traces)
    {
        Span<float> block = stackalloc float[ReflectionParameters.Floats];
        ReflectionSettings outdoor = new(48, 1.7f, 0.5f);
        ReflectionFrame frame = new() { Settings = outdoor, Traces = traces, TracedMaxRoughness = 0.6f };
        ReflectionParameters.Write(block, frame with { Settings = outdoor with { Skyless = true } });
        Assert.Equal(1f, block[75]);
        Assert.Equal(0.6f, block[72]);
        Assert.Equal(0f, block[76]);
        ReflectionParameters.Write(block, frame);
        Assert.Equal(0f, block[75]);
        Assert.Equal(0.6f, block[72]);
    }
}
