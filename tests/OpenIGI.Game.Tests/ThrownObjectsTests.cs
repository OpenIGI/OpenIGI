using OpenIGI.Core.Numerics;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>The modern AI's thrown magazine: it arcs, lands where it first strikes, and is never more than a few.</summary>
public sealed class ThrownObjectsTests
{
    private const double Metre = 4096.0;

    /// <summary>Thrown level from head height over flat ground, it lands once, ahead, on the ground.</summary>
    [Fact]
    public void AThrowLandsOnTheGroundAhead()
    {
        ThrownObjects thrown = new();
        Assert.True(thrown.Throw(new Vector3d(0, 0, 1.6 * Metre), new Vector3f(0f, ThrownObjects.ThrowSpeedPerTick, 0f)));

        Vector3d? landed = null;
        for (int tick = 0; tick < ThrownObjects.MaximumFlightTicks && landed is null; tick++)
        {
            thrown.Tick(Floor);
            landed = thrown.Landed.Count > 0 ? thrown.Landed[0] : null;
        }

        Assert.NotNull(landed);
        Assert.Equal(0.0, landed.Value.Z, 3);
        Assert.InRange(landed.Value.Y, 3 * Metre, 15 * Metre);
        Assert.Empty(thrown.Live);
    }

    /// <summary>Nothing to strike, it is given up after its longest flight; and only a few fly at once.</summary>
    [Fact]
    public void AThrowIntoNothingIsLostAndFewFlyAtOnce()
    {
        ThrownObjects thrown = new();
        for (int i = 0; i < ThrownObjects.MaximumLive; i++)
        {
            Assert.True(thrown.Throw(default, default));
        }

        Assert.False(thrown.Throw(default, default));
        for (int tick = 0; tick < ThrownObjects.MaximumFlightTicks; tick++)
        {
            thrown.Tick(walls: null);
            Assert.Empty(thrown.Landed);
        }

        Assert.Empty(thrown.Live);
    }

    // The ground at height zero.
    private static bool Floor(Vector3d origin, Vector3d end, out WorldRayHit hit)
    {
        if (end.Z > 0.0 || origin.Z < 0.0)
        {
            hit = default;
            return false;
        }

        double t = origin.Z / (origin.Z - end.Z);
        Vector3d at = origin + ((end - origin) * t);
        hit = new WorldRayHit(at, new Vector3f(0f, 0f, 1f), Vector3d.Distance(origin, at));
        return true;
    }
}
