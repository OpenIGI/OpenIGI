using OpenIGI.Core.Numerics;
using OpenIGI.Import.Scene;
using Xunit;

namespace OpenIGI.Import.Tests;

/// <summary>A map open to the sky says so, and a floor under it ends any fall out of it.</summary>
public sealed class SceneEdgesTests
{
    [Fact]
    public void A_map_with_a_sky_gets_its_sky_part_and_a_lethal_floor_under_its_lowest_point_wider_than_it()
    {
        ImportedScene scene = SceneFixtures.LYard();
        scene.Sky = "de_dust";
        (Vector3d min, Vector3d max) = scene.Bounds();

        scene.AddSkyAndFloor();

        Assert.Single(scene.Logic, static p => p.Kind == LogicKind.Sky);
        ImportedLogic floor = Assert.Single(scene.Logic, static p => p.Kind == LogicKind.Hurt);
        (Vector3d low, Vector3d high) = floor.Volume[0];
        Assert.Equal(min.Z - SceneEdges.FloorDropMetres, floor.Origin.Z + high.Z, 6);
        Assert.True(floor.Origin.X + low.X < min.X && floor.Origin.X + high.X > max.X);
        Assert.True(floor.Origin.Y + low.Y < min.Y && floor.Origin.Y + high.Y > max.Y);
        Assert.True((double)floor.Values["Damage per second"] >= 100 * 2);
    }

    [Fact]
    public void A_map_without_a_sky_is_left_underground()
    {
        ImportedScene scene = SceneFixtures.LYard();
        scene.Sky = null;

        scene.AddSkyAndFloor();

        Assert.DoesNotContain(scene.Logic, static p => p.Kind == LogicKind.Sky);
    }
}
