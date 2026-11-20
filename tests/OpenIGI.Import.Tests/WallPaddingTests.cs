using OpenIGI.Core.Numerics;
using OpenIGI.Import.Scene;
using Xunit;

namespace OpenIGI.Import.Tests;

/// <summary>Walls keep bodies a quarter of a metre off them; steps and floors do not.</summary>
public sealed class WallPaddingTests
{
    [Fact]
    public void A_tall_wall_gets_a_copy_for_bodies_a_quarter_metre_out_on_each_side_and_rounds_still_meet_the_wall()
    {
        ImportedScene scene = SceneFixtures.LYard();
        ImportedMesh world = scene.World[0];
        int solid = world.Collision.Count(static t => t.Role == CollisionRole.Solid);

        scene.PadWalls();

        // The yard's one wall stands at y = 0, three metres tall: two triangles, each copied either side.
        CollisionTriangle[] pads = [.. world.Collision.Where(static t => t.Role == CollisionRole.PlayerClip && t.A.Y is > 0.2 and < 0.3 or < -0.2 and > -0.3)];
        Assert.Equal(4, pads.Length);
        Assert.All(pads, static t => Assert.Equal(WallPadding.PadMetres, Math.Abs(t.A.Y), 6));
        Assert.Equal(solid, world.Collision.Count(static t => t.Role == CollisionRole.Solid));
    }

    [Fact]
    public void A_steps_riser_and_the_floor_are_left_alone()
    {
        ImportedScene scene = new() { Name = "step", SourceGame = "test" };
        ImportedMesh world = new("world");
        SceneFixtures.Quad(world, new(0, 0, 0), new(4, 0, 0), new(4, 4, 0), new(0, 4, 0), 0);
        SceneFixtures.Quad(world, new(4, 0, 0), new(0, 0, 0), new(0, 0, 0.4), new(4, 0, 0.4), 0);
        scene.World.Add(world);

        Assert.Equal(0, scene.PadWalls());
    }
}
