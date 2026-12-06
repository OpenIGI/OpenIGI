using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>A mission's walls and ground, as one collision anything can ask.</summary>
public sealed class LevelCollisionTests
{
    [Fact]
    public void Daylight_passes_a_fence_and_stops_at_a_wall()
    {
        // A fence (row 18) two metres along the line and a concrete wall (row 3) five metres along it: issue #73's sun line
        // through a chain-link fence stopped at the fence, and the gun went dark in the open.
        static bool Cast(Vector3d origin, Vector3d end, out WorldRayHit hit, bool wall)
        {
            foreach ((double at, int row) in new[] { (2d, 18), (5d, 3) })
            {
                double x = at * WorldScene.UnitsPerMetre;
                if ((row != 3 || wall) && origin.X < x && end.X >= x)
                {
                    hit = new WorldRayHit(new Vector3d(x, 0d, 0d), default, x - origin.X, row);
                    return true;
                }
            }

            hit = default;
            return false;
        }

        Vector3d end = new(100d * WorldScene.UnitsPerMetre, 0d, 0d);
        WorldRayCast walled = LevelCollision.PastSeeThrough((Vector3d o, Vector3d e, out WorldRayHit h) => Cast(o, e, out h, wall: true));
        WorldRayCast open = LevelCollision.PastSeeThrough((Vector3d o, Vector3d e, out WorldRayHit h) => Cast(o, e, out h, wall: false));

        Assert.True(walled(Vector3d.Zero, end, out WorldRayHit blocked));
        Assert.Equal(3, blocked.Material);
        Assert.False(open(Vector3d.Zero, end, out _));
    }

    [Fact]
    public void A_level_with_nothing_placed_casts_through_everything()
    {
        LevelCollision empty = new MissionState().Collision;

        Assert.True(empty.IsEmpty);
        Assert.False(empty.Cast(Vector3d.Zero, new Vector3d(0, 0, -1000), out _));
        Assert.Null(empty.Ground);
    }

    [Fact]
    public void The_missions_collision_is_kept_until_what_it_is_made_of_changes()
    {
        MissionState mission = new();
        LevelCollision first = mission.Collision;

        Assert.Same(first, mission.Collision);

        Flat ground = new();
        mission.Ground = ground;
        LevelCollision second = mission.Collision;

        Assert.NotSame(first, second);
        Assert.Same(ground, second.Ground);
        Assert.Same(second, mission.Collision);
    }

    private sealed class Flat : IGroundHeightField
    {
        public bool TryGetGround(double x, double y, double z, double aboveUnits, out TerrainGround ground)
        {
            ground = new TerrainGround(0, 0, 0, 1);
            return true;
        }

        public bool TryTraceDescent(Vector3d from, Vector3d target, out TerrainGround ground)
        {
            ground = new TerrainGround(0, 0, 0, 1);
            return true;
        }
    }
}
