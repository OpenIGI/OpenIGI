using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Host.Lighting;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>The share of the sun the first-person rig is lit by (issue #73).</summary>
public sealed class ViewModelSunlightTests
{
    [Fact]
    public void A_roof_between_the_eye_and_the_sun_shades_the_rig()
    {
        // A slab ten metres up: a line going up meets it, one going sideways does not.
        static bool Roof(Vector3d origin, Vector3d end, out WorldRayHit hit)
        {
            hit = default;
            double roof = 10d * WorldScene.UnitsPerMetre;
            return end.Z > roof && origin.Z < roof;
        }

        Vector3d eye = new(0d, 0d, 1.7d);
        Assert.False(ViewModelSunlight.SunReaches(eye, new Vector3f(0f, 0f, 1f), Roof));
        Assert.True(ViewModelSunlight.SunReaches(eye, new Vector3f(1f, 0f, 0f), Roof));
        Assert.True(ViewModelSunlight.SunReaches(eye, new Vector3f(0f, 0f, 1f), null));
    }

    [Fact]
    public void A_roof_hides_the_sky_and_a_wall_only_part_of_it()
    {
        double roofZ = 10d * WorldScene.UnitsPerMetre;
        bool Roof(Vector3d origin, Vector3d end, out WorldRayHit hit)
        {
            hit = default;
            return end.Z > roofZ && origin.Z < roofZ;
        }

        // A wall to the east: the line out that way meets it, the others do not.
        static bool EastWall(Vector3d origin, Vector3d end, out WorldRayHit hit)
        {
            hit = default;
            return end.X > origin.X + (5d * WorldScene.UnitsPerMetre);
        }

        Vector3d eye = new(0d, 0d, 1.7d);
        Assert.Equal(0f, ViewModelSunlight.SkySeen(eye, Roof));
        Assert.Equal(0.8f, ViewModelSunlight.SkySeen(eye, EastWall), 4);
        Assert.Equal(1f, ViewModelSunlight.SkySeen(eye, null));
    }

    [Fact]
    public void The_first_answer_is_taken_whole_and_later_ones_are_eased()
    {
        ViewModelSunlight sunlight = new();

        sunlight.Update(sunReaches: false, skySeen: 0.4f, 1f / 60f);
        Assert.Equal(0f, sunlight.Share);
        Assert.Equal(0.4f, sunlight.Sky);

        sunlight.Update(sunReaches: true, skySeen: 1f, 1f / 60f);
        Assert.InRange(sunlight.Share, 0.05f, 0.3f);

        for (int frame = 0; frame < 60; frame++)
        {
            sunlight.Update(sunReaches: true, skySeen: 1f, 1f / 60f);
        }

        Assert.InRange(sunlight.Share, 0.99f, 1f);
        Assert.InRange(sunlight.Sky, 0.99f, 1f);

        sunlight.Reset();
        sunlight.Update(sunReaches: false, skySeen: 0f, 1f / 60f);
        Assert.Equal(0f, sunlight.Share);
        Assert.Equal(0f, sunlight.Sky);
    }
}
