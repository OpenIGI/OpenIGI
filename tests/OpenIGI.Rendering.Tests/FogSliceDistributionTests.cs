using Xunit;

namespace OpenIGI.Rendering.Tests;

/// <summary>That the fog grid's nearest slices stay thin whatever the quality dial asks for.</summary>
/// <remarks>
/// A grid of fewer slices once thickened all of them, so on Enhanced the first slice ran eleven metres out, through a
/// room's walls into the sunlit air, and lit the room with a blotchy haze.
/// </remarks>
public sealed class FogSliceDistributionTests
{
    private const float Near = 0.1f;
    private const float Far = 500f;

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(64)]
    public void A_smaller_grid_keeps_the_reference_grids_first_slice(int slices)
    {
        double reference = FirstSliceFarFace(VolumetricFogParameters.NearSliceReference);

        Assert.InRange(FirstSliceFarFace(slices), 0.0, reference * 1.001);
    }

    [Theory]
    [InlineData(96)]
    [InlineData(128)]
    public void A_grid_at_or_above_the_reference_keeps_the_usual_growth(int slices)
    {
        Assert.Equal(VolumetricFogParameters.DepthDistributionScale, VolumetricFogParameters.SliceDistribution(Near, Far, slices).Scale);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(96)]
    public void The_last_slice_still_reaches_the_fogs_distance(int slices)
    {
        Assert.Equal(Far, DepthOf(VolumetricFogParameters.SliceDistribution(Near, Far, slices), slices), Far * 1e-3);
    }

    private static double FirstSliceFarFace(int slices) => DepthOf(VolumetricFogParameters.SliceDistribution(Near, Far, slices), 1);

    // The shaders' inverse, s = S log2(B z + O), solved for z.
    private static double DepthOf(FogSliceDistribution z, int slice) => (Math.Pow(2.0, slice / (double)z.Scale) - z.O) / z.B;
}
