using OpenIGI.Core.Numerics;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Tests;

/// <summary>Small hand-built maps to import.</summary>
internal static class SceneFixtures
{
    /// <summary>
    /// An L-shaped yard, 1 m walls, its long arm along +X (20 m) and its short arm along +Y (10 m), so a mirror or a quarter
    /// turn shows: the attackers start at the end of the long arm facing back along -X, the defenders at the end of the short
    /// one facing -Y, a site in the corner, a player clip across the long arm's mouth.
    /// </summary>
    public static ImportedScene LYard()
    {
        ImportedScene scene = new() { Name = "l_yard", SourceGame = "test" };
        scene.Textures.Add(new ImportedTexture("floor", Formats.Textures.TextureImage.FromPixels(4, 4, Grey(4 * 4))));
        scene.Textures.Add(new ImportedTexture("lost", null));
        scene.Materials.Add(new ImportedMaterial("floor", 0, SurfaceKind.Sand));
        scene.Materials.Add(new ImportedMaterial("wall", 1, SurfaceKind.Concrete));
        scene.Materials.Add(new ImportedMaterial("clip", -1, SurfaceKind.Default, IsDrawn: false));

        ImportedMesh world = new("world");
        // The floor: two quads of the L, facing up.
        Quad(world, new(0, 0, 0), new(20, 0, 0), new(20, 4, 0), new(0, 4, 0), 0);
        Quad(world, new(0, 4, 0), new(4, 4, 0), new(4, 10, 0), new(0, 10, 0), 0);

        // One wall along the long arm's far side (y = 0), facing +Y into the yard.
        Quad(world, new(20, 0, 0), new(0, 0, 0), new(0, 0, 3), new(20, 0, 3), 1);

        // A clip across the long arm's mouth: bodies only.
        world.Collision.Add(new CollisionTriangle(new(19, 0, 0), new(19, 4, 0), new(19, 4, 3), SurfaceKind.Default, CollisionRole.PlayerClip));
        scene.World.Add(world);

        scene.Spawns.Add(new ImportedSpawn(new(18, 2, 0), 180, TeamSide.Attackers));
        scene.Spawns.Add(new ImportedSpawn(new(2, 9, 0), 270, TeamSide.Defenders));
        scene.Spawns.Add(new ImportedSpawn(new(10, 2, 0), 0, TeamSide.Anyone, IsDeathmatch: true));
        scene.Zones.Add(new ImportedZone(ZoneKind.BombSite, TeamSide.Defenders, new(0, 0, 0), new(4, 4, 2), "b"));
        scene.Zones.Add(new ImportedZone(ZoneKind.BombSite, TeamSide.Defenders, new(12, 0, 0), new(16, 4, 2)));
        scene.Zones.Add(new ImportedZone(ZoneKind.BuyZone, TeamSide.Attackers, new(16, 0, 0), new(20, 4, 2)));
        return scene;
    }

    /// <summary>The L yard with working parts: a trap plate that fires a door swinging about X, and a ladder up the yard's wall.</summary>
    /// <returns>The scene.</returns>
    public static ImportedScene LYardWithParts()
    {
        ImportedScene scene = LYard();
        ImportedMesh lid = new("trap");
        Quad(lid, new(-0.5, -0.5, 0), new(0.5, -0.5, 0), new(0.5, 0.5, 0), new(-0.5, 0.5, 0), 0);
        ImportedLogic trap = new() { Kind = LogicKind.Mover, ClassName = "func_door_rotating", Name = "mousetrap", Origin = new(8, 2, 0.1), Mesh = lid };
        trap.Values["Kind"] = 1;
        trap.Values["Axis"] = new Vector3d(1, 0, 0);
        trap.Values["Distance"] = 180.0;
        trap.Values["Speed"] = 500.0;
        trap.Values["Wait"] = 4.0;
        trap.Values["Crush damage"] = 99.0;
        scene.Logic.Add(trap);

        ImportedLogic plate = new() { Kind = LogicKind.Trigger, ClassName = "trigger_multiple", Origin = new(8, 2, 0) };
        plate.Volume.Add((new Vector3d(-0.5, -0.5, 0), new Vector3d(0.5, 0.5, 0.3)));
        plate.Values["Wait"] = 6.0;
        plate.Outputs.Add(new LogicOutput("OnTrigger", "mousetrap", "Use"));
        scene.Logic.Add(plate);

        // A ladder volume against the wall at y = 0, a quarter of a metre deep: it faces +Y, into the yard.
        ImportedLogic ladder = new() { Kind = LogicKind.Ladder, ClassName = "func_ladder", Origin = new(14, 0.125, 1.5) };
        ladder.Volume.Add((new Vector3d(-0.4, -0.125, -1.5), new Vector3d(0.4, 0.125, 1.5)));
        scene.Logic.Add(ladder);
        scene.FitLadders();
        return scene;
    }

    /// <summary>A flat field of many small quads in one column: more vertices than one model holds.</summary>
    /// <param name="side">Quads along each side.</param>
    public static ImportedScene Field(int side)
    {
        ImportedScene scene = new() { Name = "field", SourceGame = "test" };
        scene.Textures.Add(new ImportedTexture("grass", Formats.Textures.TextureImage.FromPixels(2, 2, Grey(4))));
        scene.Materials.Add(new ImportedMaterial("grass", 0, SurfaceKind.Dirt));
        ImportedMesh world = new("field");
        double step = 20.0 / side;
        for (int i = 0; i < side; i++)
        {
            for (int j = 0; j < side; j++)
            {
                double x = i * step, y = j * step;
                // Each quad its own UVs, so no corner welds to its neighbour's.
                Quad(world, new(x, y, 0), new(x + step, y, 0), new(x + step, y + step, 0), new(x, y + step, 0), 0, uvOffset: (i * side) + j);
                world.Collision.Add(new CollisionTriangle(new(x, y, 0), new(x + step, y, 0), new(x + step, y + step, 0), SurfaceKind.Dirt, CollisionRole.Solid));
                world.Collision.Add(new CollisionTriangle(new(x, y, 0), new(x + step, y + step, 0), new(x, y + step, 0), SurfaceKind.Dirt, CollisionRole.Solid));
            }
        }

        scene.World.Add(world);
        scene.Spawns.Add(new ImportedSpawn(new(1, 1, 0), 0, TeamSide.Attackers));
        return scene;
    }

    // A quad a, b, c, d counter-clockwise seen from its front, drawn and solid.
    public static void Quad(ImportedMesh mesh, Vector3d a, Vector3d b, Vector3d c, Vector3d d, int material, int uvOffset = 0)
    {
        Vector3f normal = Vector3d.Cross(b - a, c - a).Normalized().ToVector3f();
        int at = mesh.Vertices.Count;
        mesh.Vertices.Add(new ImportedVertex(a, normal, uvOffset, 0));
        mesh.Vertices.Add(new ImportedVertex(b, normal, uvOffset + 1, 0));
        mesh.Vertices.Add(new ImportedVertex(c, normal, uvOffset + 1, 1));
        mesh.Vertices.Add(new ImportedVertex(d, normal, uvOffset, 1));
        mesh.Triangles.Add(new ImportedTriangle(at, at + 1, at + 2, material));
        mesh.Triangles.Add(new ImportedTriangle(at, at + 2, at + 3, material));
        mesh.Collision.Add(new CollisionTriangle(a, b, c, SurfaceKind.Concrete, CollisionRole.Solid));
        mesh.Collision.Add(new CollisionTriangle(a, c, d, SurfaceKind.Concrete, CollisionRole.Solid));
    }

    private static Core.Graphics.Bgra32[] Grey(int count)
    {
        Core.Graphics.Bgra32[] pixels = new Core.Graphics.Bgra32[count];
        Array.Fill(pixels, new Core.Graphics.Bgra32(120, 130, 140, 255));
        return pixels;
    }
}
