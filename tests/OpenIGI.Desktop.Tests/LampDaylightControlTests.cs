using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Host.Lighting;
using Xunit;

namespace OpenIGI.Desktop.Tests;

public sealed class LampDaylightControlTests
{
    [Theory]
    [InlineData(20f, -1f, true)]  // Underground control room
    [InlineData(3.2f, -1f, false)] // Open canopy
    [InlineData(20f, 0f, false)]   // Wall-mounted floodlight
    [InlineData(0f, -1f, false)]   // Open yard
    public void OpenCollisionFacesDoNotExtinguishBuriedCeilingLights(float roof, float vertical, bool indoors)
    {
        var field = ShelterHeightField.FromHeights(Enumerable.Repeat(roof, 64).ToArray(), 8, 8, 0, 0, 1);
        var lamp = new LightFixture("316_04_1", new Vector3d(4, 4, 3), 20, Vector3f.One, 1, 1, 2,
            new Vector3f(1 + vertical, 0, vertical));

        Assert.Equal(indoors, LampDaylightControl.IsIndoors(lamp, field, FloorOnly));
    }

    private static bool FloorOnly(Vector3d start, Vector3d end, out WorldRayHit hit)
    {
        hit = new WorldRayHit(end, new Vector3f(0, 0, 1), (end - start).Length, Material: 11);
        return end.Z < start.Z;
    }
}
