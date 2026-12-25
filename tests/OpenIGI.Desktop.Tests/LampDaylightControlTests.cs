using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Host.Lighting;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using Xunit;

namespace OpenIGI.Desktop.Tests;

public sealed class LampDaylightControlTests
{
    [Fact]
    public void SealedRoomAtNoonKeepsPowerWithoutOverridingTheWallSwitch()
    {
        var field = ShelterHeightField.FromHeights(new float[64], 8, 8, 0, 0, 1);
        LightFixture[] lamps = [new("316_04_1", new Vector3d(4, 4, 3), 20, Vector3f.One, 1, 1, 2)];
        var board = new LampSwitchboard(lamps, seed: 14);
        var control = new LampDaylightControl();
        var clock = new DayNightCycle();
        var sun = new DirectionalLightSettings(Vector3f.UnitZ, Vector3f.One, Vector3f.Zero, 0, 0, 12, 18, true, true);
        clock.ResetForLevel(sun, 12);
        Assert.False(LampDaylightControl.IsUnderRoof(lamps[0], field));
        control.Update(board, 0, lamps, 14, field, FloorOnly, false, true, clock, sun, 0);
        Assert.False(control.Photocells!.Follows(0));
        Assert.True(board.IsSupplied(0));
        Assert.Equal(1f, board.LevelOf(0));

        board.Switch(0);
        control.Update(board, 1, lamps, 14, field, FloorOnly, false, true, clock, sun, 0);
        Assert.Equal(LampMode.Off, board.ModeOf(0));
    }

    [Theory]
    [InlineData(LampDaylight.Outdoors)]
    [InlineData(LampDaylight.Everywhere)]
    [InlineData(LampDaylight.Off)]
    public void SealedLevelsHaveNoPhotocellsAndLeavingRestoresTheRequestedMode(LampDaylight requested)
    {
        Assert.Equal(LampDaylight.Off, LampDaylightControl.ResolveMode(requested, deferred: true, sunOverridden: false, sunless: true));
        Assert.Equal(requested, LampDaylightControl.ResolveMode(requested, deferred: true, sunOverridden: false, sunless: false));
        Assert.Equal(LampDaylight.Off, LampDaylightControl.ResolveMode(requested, deferred: false, sunOverridden: false, sunless: false));
        Assert.Equal(LampDaylight.Off, LampDaylightControl.ResolveMode(requested, deferred: true, sunOverridden: true, sunless: false));
    }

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
