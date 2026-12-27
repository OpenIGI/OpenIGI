using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class PrecipitationShelterTests
{
    [Fact]
    public void TallRoofsStopDropsAndSplashesWithoutCoveringTheYard()
    {
        var field = ShelterHeightField.FromHeights([25.5f, ShelterHeightField.OpenSky, 125f], 3, 1, 0, 0, 1);
        var rain = new PrecipitationSimulation();
        rain.SetShelter(field);
        float reach = PrecipitationSettings.Default.ShelterHeightMetres;
        Assert.Equal((float)ShelterHeightField.MaxOverheadMetres, reach);
        Assert.Equal(reach, BlizzardSettings.Default.ShelterHeightMetres);
        Assert.True(rain.IsSheltered(0.5, 0.5, 1.7, reach));
        Assert.True(rain.IsSheltered(0.5, 0.5, 0.24, reach));
        Assert.False(rain.IsSheltered(0.5, 0.5, 27, reach));
        Assert.False(rain.IsSheltered(1.5, 0.5, 1.7, reach));
        Assert.False(rain.IsSheltered(2.5, 0.5, 1.7, reach));
        Assert.False(rain.IsSheltered(0.5, 0.5, 1.7, 0));
    }
}
