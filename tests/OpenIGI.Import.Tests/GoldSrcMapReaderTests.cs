using OpenIGI.Core.Numerics;
using OpenIGI.Import.GoldSrc;
using OpenIGI.Import.Scene;
using Xunit;

namespace OpenIGI.Import.Tests;

/// <summary>Reads the hand-built room (<see cref="GoldSrcFixture"/>): every rule of the reader on a map no game shipped.</summary>
public sealed class GoldSrcMapReaderTests : IDisposable
{
    private const double M = GoldSrcMapReader.MetresPerUnit;
    private readonly string _game;

    public GoldSrcMapReaderTests()
    {
        // A game folder of its own, holding the footstep list a real game would.
        _game = Path.Combine(Path.GetTempPath(), "openigi-goldsrc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_game, "sound"));
        File.WriteAllText(Path.Combine(_game, "sound", "materials.txt"), "// test\nD FLOOR\nG GRATE\n");
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_game, recursive: true);
        }
        catch (IOException)
        {
            // A temp folder left behind is no failure of the reader.
        }
    }

    [Fact]
    public void The_rooms_faces_are_drawn_facing_into_it_counter_clockwise()
    {
        ImportedScene scene = Read();
        ImportedMesh world = Assert.Single(scene.World);

        Assert.Equal(12, world.Triangles.Count);
        Vector3d centre = new(GoldSrcFixture.Length / 2 * M, GoldSrcFixture.Width / 2 * M, GoldSrcFixture.Height / 2 * M);
        foreach (ImportedTriangle t in world.Triangles)
        {
            Vector3d a = world.Vertices[t.A].Position, b = world.Vertices[t.B].Position, c = world.Vertices[t.C].Position;
            Vector3d front = Vector3d.Cross(b - a, c - a);
            Assert.True(Vector3d.Dot(front, world.Vertices[t.A].Normal.ToVector3d()) > 0, "front is counter-clockwise");
            Assert.True(Vector3d.Dot(front, centre - a) > 0, "and faces into the room");
        }
    }

    [Fact]
    public void The_room_is_metres_and_its_floor_tiles_by_its_texture_axes()
    {
        ImportedMesh world = Assert.Single(Read().World);

        ImportedVertex corner = Assert.Single(world.Vertices, v => Near(v.Position, new Vector3d(GoldSrcFixture.Length * M, 0, 0)) && v.Normal.Z > 0.5f);
        Assert.Equal(GoldSrcFixture.Length / 16, corner.U, 3);
    }

    [Fact]
    public void Pictures_come_from_the_map_cut_out_where_marked_and_missing_ones_say_so()
    {
        ImportedScene scene = Read();

        ImportedTexture floor = Assert.Single(scene.Textures, static t => t.Name == "floor");
        ImportedTexture grate = Assert.Single(scene.Textures, static t => t.Name == "{grate");
        ImportedTexture lost = Assert.Single(scene.Textures, static t => t.Name == "lost");
        Assert.NotNull(floor.Image);
        Assert.Equal(0, grate.Image!.Pixels[0].A);
        Assert.Equal(255, grate.Image.Pixels[1].A);
        Assert.True(lost.IsMissing);
        Assert.Contains(scene.Materials, static m => m.Name == "{grate" && m.Blend == MaterialBlend.CutOut);
    }

    [Fact]
    public void The_rooms_shell_is_solid_and_made_of_what_is_drawn_on_it()
    {
        ImportedMesh world = Assert.Single(Read().World);

        CollisionTriangle[] solid = [.. world.Collision.Where(static c => c.Role == CollisionRole.Solid)];
        Assert.NotEmpty(solid);
        double area = solid.Sum(static t => Vector3d.Cross(t.B - t.A, t.C - t.A).Length / 2);
        double shell = 2 * ((GoldSrcFixture.Length * GoldSrcFixture.Width) + (GoldSrcFixture.Length * GoldSrcFixture.Height) + (GoldSrcFixture.Width * GoldSrcFixture.Height)) * M * M;
        Assert.Equal(shell, area, 2);

        // By the game's own list: the floor is dirt, the walls (the cut-out grate) are grating.
        Assert.All(solid.Where(static t => t.A.Z < 0.01 && t.B.Z < 0.01 && t.C.Z < 0.01), static t => Assert.Equal(SurfaceKind.Dirt, t.Surface));
        Assert.Contains(solid, static t => t.Surface == SurfaceKind.MetalGrate);
    }

    [Fact]
    public void The_player_clip_hull_one_holds_comes_back_as_a_wall_for_bodies_where_it_was_drawn()
    {
        ImportedMesh world = Assert.Single(Read().World);

        // Leaving out the walls' padding: copies of solid walls a pad's width off them, which are for bodies too.
        CollisionTriangle[] solid = [.. world.Collision.Where(static c => c.Role == CollisionRole.Solid)];
        CollisionTriangle[] clip = [.. world.Collision.Where(c => c.Role == CollisionRole.PlayerClip && !IsPad(c, solid))];
        Assert.NotEmpty(clip);
        double minX = clip.Min(static t => Math.Min(t.A.X, Math.Min(t.B.X, t.C.X))) / M;
        double maxX = clip.Max(static t => Math.Max(t.A.X, Math.Max(t.B.X, t.C.X))) / M;
        Assert.Equal(GoldSrcFixture.ClipFrom, minX, 1);
        Assert.Equal(GoldSrcFixture.ClipTo, maxX, 1);
    }

    [Fact]
    public void Terrorists_attack_counter_terrorists_defend_and_both_stand_on_the_floor()
    {
        ImportedScene scene = Read();

        ImportedSpawn attacker = Assert.Single(scene.Spawns, static s => s.Side == TeamSide.Attackers);
        ImportedSpawn defender = Assert.Single(scene.Spawns, static s => s.Side == TeamSide.Defenders);
        Assert.Equal(0, attacker.Feet.Z, 6);
        Assert.Equal(64 * M, attacker.Feet.X, 6);
        Assert.Equal(180, defender.YawDegrees);
    }

    [Fact]
    public void The_bomb_target_is_site_a_and_a_map_without_buy_zones_buys_at_its_starts()
    {
        ImportedScene scene = Read();

        ImportedZone site = Assert.Single(scene.Zones, static z => z.Kind == ZoneKind.BombSite);
        Assert.Equal("A", site.Label);
        Assert.Equal(400 * M, site.Min.X, 6);
        Assert.Equal(192 * M, site.Max.Y, 6);
        Assert.Equal(2, scene.Zones.Count(static z => z.Kind == ZoneKind.BuyZone));
    }

    [Fact]
    public void The_sun_shines_from_where_the_light_environment_looks_away_from()
    {
        ImportedScene scene = Read();

        // Pitch -45 at yaw 90: the light runs down along +Y, so the sun stands up and towards -Y.
        Assert.NotNull(scene.Sun);
        Assert.True(scene.Sun!.Direction.Z > 0.6f);
        Assert.True(scene.Sun.Direction.Y < -0.6f);
        Assert.Equal("desert", scene.Sky);
    }

    [Fact]
    public void The_fingerprint_is_the_map_and_the_files_it_was_read_with()
    {
        byte[] map = GoldSrcFixture.Room();
        string first = GoldSrcMapReader.Read("room", map, [_game]).Fingerprint;
        string again = GoldSrcMapReader.Read("room", map, [_game]).Fingerprint;
        map[^1] ^= 1;
        string changed = GoldSrcMapReader.Read("room", map, [_game]).Fingerprint;

        Assert.Equal(first, again);
        Assert.NotEqual(first, changed);
        Assert.Equal(64, first.Length);
    }

    private ImportedScene Read() => GoldSrcMapReader.Read("room", GoldSrcFixture.Room(), [_game]);

    private static bool Near(Vector3d a, Vector3d b) => Vector3d.Distance(a, b) < 1e-6;

    private static bool IsPad(CollisionTriangle clip, CollisionTriangle[] solid) =>
        solid.Any(s => Math.Abs(Vector3d.Distance(clip.A, s.A) - WallPadding.PadMetres) < 1e-6
            && Near(clip.B - clip.A, s.B - s.A) && Near(clip.C - clip.A, s.C - s.A));
}
