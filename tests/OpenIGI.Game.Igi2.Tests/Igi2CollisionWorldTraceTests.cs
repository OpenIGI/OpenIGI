using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Igi2.Collision;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Physics;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>The world answers the other game's world trace: what it meets, as what kind, and what it passes through.</summary>
public sealed class Igi2CollisionWorldTraceTests
{
    private static readonly Vector3d From = new(0, 0, 0);
    private static readonly Vector3d To = new(10_000, 0, 0);

    [Fact]
    public void An_object_is_met_as_a_static_object_with_its_owner_and_the_fraction_along_the_line()
    {
        GameTask owner = new PlainTask();
        Igi2CollisionWorld world = World(new Wall(4_000, owner, group: 0x4, material: 7));

        Assert.True(world.Trace(new WorldTraceRequest(From, To), out WorldTraceHit hit));
        Assert.Equal(WorldTraceHitKind.StaticObject, hit.Kind);
        Assert.Same(owner, hit.Owner);
        Assert.Equal(4_000, hit.Distance, 6);
        Assert.Equal(0.4, hit.Fraction, 6);
        Assert.Equal(7, hit.Material);
    }

    [Fact]
    public void A_human_is_passed_through_unless_humans_are_asked_for()
    {
        Igi2CollisionWorld world = World(
            new Wall(2_000, new PlainTask(), Igi2CollisionWorld.HumanGroup, material: 1),
            new Wall(6_000, new PlainTask(), group: 0x4, material: 2));

        Assert.True(world.Trace(new WorldTraceRequest(From, To), out WorldTraceHit blocked));
        Assert.Equal(WorldTraceHitKind.StaticObject, blocked.Kind);
        Assert.Equal(6_000, blocked.Distance, 0);

        Assert.True(world.Trace(new WorldTraceRequest(From, To, WorldTraceMask.All), out WorldTraceHit human));
        Assert.Equal(WorldTraceHitKind.Human, human.Kind);
        Assert.Equal(2_000, human.Distance, 6);
    }

    [Fact]
    public void An_ignored_owner_is_passed_through_and_a_line_past_everything_is_clear()
    {
        GameTask ignored = new PlainTask();
        Igi2CollisionWorld world = World(new Wall(3_000, ignored, group: 0x4, material: 1));

        Assert.False(world.Trace(new WorldTraceRequest(From, To, IgnoredOwner: ignored), out _));
        Assert.False(world.Trace(new WorldTraceRequest(From, To, WorldTraceMask.Terrain), out _));
    }

    [Fact]
    public void The_orbit_probes_oblique_walls_and_previews_them_without_moving_the_tick_camera()
    {
        Wall wall = new(1_500, new PlainTask(), group: 0x4, material: 1);
        Igi2CollisionWorld world = World(wall);
        Igi2TitlePlayer player = Igi2TitlePlayer.Spawn(world,
            Igi2HumanPlayerGeneral.Unset with { MaxDamageScale = 1f }, default, 0f, Game.Ai.AiDifficulty.Normal);
        world.AddCollider(new Wall(128, player.Human, Igi2CollisionWorld.HumanGroup, material: 1));
        Igi2EyeCollision eye = new(player);
        HumanOrbitCamera camera = new();
        camera.Begin(default, death: true, eye.FindOrbit(default, 0.0));
        camera.Tick(default, default);

        // Just the two oblique rays (0.850651, 0, ±0.525731) reach this wall. Both have the
        // same travelled length along the ray, so their average push equals that of one ray.
        Vector3d placed = camera.Camera.Position;
        double height = 1500.0 * 0.525731f / 0.850651f;
        double travelled = Math.Sqrt((1500.0 * 1500.0) + (height * height));
        Assert.Equal(travelled - 2048.0, placed.X * HumanOrbitCamera.UnitsPerMetre, 6);
        world.RemoveCollider(wall);
        Assert.Equal(0d, camera.Preview(1f, 0f, 0f, MouseLookSettings.Default).Position.X);
        Assert.Equal(placed, camera.Camera.Position);
        camera.Tick(default, default);
        Assert.Equal(0d, camera.Camera.Position.X);
    }

    [Fact]
    public void The_orbit_searches_to_the_side_of_a_blocked_body_before_changing_elevation()
    {
        Wall wall = new(1_500, new PlainTask(), group: 0x4, material: 1);
        Igi2CollisionWorld world = World(wall);
        Igi2TitlePlayer player = Igi2TitlePlayer.Spawn(world,
            Igi2HumanPlayerGeneral.Unset with { MaxDamageScale = 1f }, default, 0f, Game.Ai.AiDifficulty.Normal);
        OrbitPlacement start = new Igi2EyeCollision(player).FindOrbit(default, Math.PI / 2.0);
        Assert.Equal(Math.PI, start.Heading, 8);
        Assert.Equal(33.375, start.Pitch * 180.0 / Math.PI, 5);
        Assert.Equal(HumanOrbitCamera.TargetDistanceInUnits, start.Distance);

        world.RemoveCollider(wall);
        HumanOrbitCamera camera = new();
        camera.Begin(default, death: true, start);
        Vector3d high = camera.Preview(1f, 0f, -5000f, MouseLookSettings.Default).Position;
        Assert.Equal(89.0, Math.Asin(high.Z / high.Length) * 180.0 / Math.PI, 3);
    }

    private static Igi2CollisionWorld World(params IWorldLineCollider[] colliders)
    {
        Igi2CollisionWorld world = new([], null);
        foreach (IWorldLineCollider collider in colliders)
        {
            world.AddCollider(collider);
        }

        return world;
    }

    private sealed class PlainTask : GameTask;

    // A wall across the line at a distance along X: every line from the origin out along X meets it there.
    private sealed class Wall(double x, object owner, uint group, int material) : IWorldLineCollider
    {
        public object Owner => owner;

        public uint Group => group;

        public void NextZ(WorldLineTrace trace)
        {
        }

        public void TraceLines(WorldLineTrace trace)
        {
            for (int i = 0; i < trace.Count; i++)
            {
                Vector3d start = trace.Starts[i];
                Vector3d end = trace.Ends[i];
                if (start.X >= x || end.X < x)
                {
                    continue;
                }

                Vector3d position = Vector3d.Lerp(start, end, (x - start.X) / (end.X - start.X));
                double distance = Vector3d.Distance(start, position);
                WorldIntersection hit = trace.Intersections[i];
                if (hit.IsHit && hit.Distance <= distance)
                {
                    continue;
                }

                hit.IsHit = true;
                hit.Distance = distance;
                hit.Position = position;
                hit.Normal = new Vector3f(-1f, 0f, 0f);
                hit.HitObject = this;
                hit.EnterMaterial = material;
                hit.LeaveMaterial = null;
            }
        }

        public void LineOfSight(WorldLineOfSight sight)
        {
        }
    }
}
