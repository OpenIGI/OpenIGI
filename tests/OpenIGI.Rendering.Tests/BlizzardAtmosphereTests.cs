using OpenIGI.Core.Numerics;
using Xunit;

namespace OpenIGI.Rendering.Tests;

/// <summary>That a blizzard closes the air in by its dial, and never opens it or switches fog on.</summary>
public sealed class BlizzardAtmosphereTests
{
    private static readonly Vector3f Gale = new(10f, 5f, 0f);

    [Fact]
    public void A_full_blizzard_with_full_fog_reaches_the_whiteout()
    {
        VolumetricFogSettings thick = BlizzardAtmosphere.Thicken(
            new VolumetricFogSettings(Density: 0.002f), new BlizzardSettings { Intensity = 1f, FogScale = 1f }, Gale);

        Assert.Equal(BlizzardAtmosphere.ExtinctionFor(BlizzardAtmosphere.WhiteoutVisibilityMetres), thick.Density, 4);
        Assert.Equal(Gale, thick.Gale);
        Assert.True(thick.BlowingSnow > 0f);
    }

    [Fact]
    public void The_fog_dial_at_nought_leaves_the_level_its_own_fog()
    {
        VolumetricFogSettings level = new(Density: 0.002f);
        Assert.Equal(level, BlizzardAtmosphere.Thicken(level, new BlizzardSettings { Intensity = 1f, FogScale = 0f }, Gale));
    }

    [Fact]
    public void A_thicker_level_fog_is_never_thinned_and_an_absent_one_never_switched_on()
    {
        VolumetricFogSettings dense = new(Density: 0.5f);
        Assert.True(BlizzardAtmosphere.Thicken(dense, new BlizzardSettings { Intensity = 1f }, Gale).Density >= 0.5f);
        Assert.Equal(
            VolumetricFogSettings.Off,
            BlizzardAtmosphere.Thicken(VolumetricFogSettings.Off, new BlizzardSettings { Intensity = 1f }, Gale));
    }

    [Fact]
    public void The_lying_snow_is_written_straight_after_the_flashlight()
    {
        float[] block = new float[DeferredLightingParameters.GiFloats];
        DeferredLightingParameters.WriteGi(
            block,
            new DeferredLightingState(
                new DepthUnprojection(1f, 1f, 0.1f, 1000f),
                SnowCover: new SnowCoverSettings(0.75f, 0.12f, 0.6f, -0.8f, 0.5f)),
            [],
            []);

        int at = DeferredLightingParameters.SnowOffset;
        Assert.Equal(DeferredLightingParameters.FlashlightOffset + FlashlightBlock.Floats, at);
        Assert.Equal([0.75f, 0.12f, 0.6f, -0.8f, 0.5f], block.AsSpan(at, 5).ToArray());
        Assert.True(at + 8 <= DeferredLightingParameters.GiFloats, "the snow's two vectors overrun the block");
    }
}
