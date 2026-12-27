using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Presentation.Igi1;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class BloodMarkTests
{
    [Fact]
    public void WoundWrapsAcrossTheSeamAndFollowsBothPoseStreamsWithoutMarkingTheBack()
    {
        static Vertex3D V(float x, float y, float z = 0) => new(new(x, y, z), Vector3f.UnitZ, 0, 0);
        Vertex3D[] mesh =
        [
            V(-0.2f, -0.2f), V(0.2f, -0.2f), V(0.2f, 0.2f), V(-0.2f, 0.2f),
            V(-0.2f, -0.2f, -0.08f), V(0.2f, -0.2f, -0.08f), V(0.2f, 0.2f, -0.08f),
        ];
        BodyWounds wounds = new();
        wounds.Project(mesh, [0, 1, 2, 0, 2, 3, 4, 5, 6], 0, new(0, 0, 0.018), -Vector3d.UnitZ, 11, -Vector3d.UnitY);
        BodyWounds.Patch patch = Assert.Single(wounds.Marks);
        Assert.Equal(6, patch.Corners.Length);
        Assert.All(patch.Corners, c => Assert.True(c.Index < 4));
        Assert.Equal(patch.Corners[0], patch.Corners[3]);
        Assert.Equal(patch.Corners[2], patch.Corners[4]);
        Assert.Equal(0, patch.Entry.On(mesh).Length, 6);
        wounds.RememberStream(mesh);
        mesh[0] = V(-0.2f, -0.2f, 0.16f);
        Assert.Equal(0.12f, wounds.Position(mesh, 0, 0.25f).Z, 5);
        // The hole is halfway along the shared edge, so its drainage point
        // should follow half the displacement of one corner after the fall.
        Assert.Equal(0.08, patch.Entry.On(mesh).Z, 6);
    }

    [Fact]
    public void RepeatedHitsGrowAPoolContinuouslyUpToItsLimit()
    {
        BloodPool pool = Assert.IsType<BloodPool>(BloodPool.Place(default, 0, 0.34f, p => p));
        BloodFilm film = pool.Film;
        film.Tick();
        float before = film.DepositedMl;
        Assert.True(before > 0);
        pool.Feed(default, 0.17f);
        Assert.Equal(before, film.DepositedMl);
        film.Tick();
        Assert.True(film.DepositedMl > before);
        pool.Feed(default, 0.9f);
        pool.Feed(default, 0.9f);
        for (int i = 0; i < 240; i++)
        {
            film.Tick();
        }

        Assert.InRange(film.DepositedMl, 449.99f, 450.01f);
        int settled = film.Revision;
        film.Tick();
        Assert.Equal(settled, film.Revision);
        Assert.True(film.Depth(BloodFilm.Centre + 6) > 0);
    }

    [Fact]
    public void RaisedSourceReachesFloorAfterFreeFall()
    {
        BloodPool pool = Assert.IsType<BloodPool>(BloodPool.Place(new(0, 0, 0.3), 0, 0.25f, p => new(p.X, p.Y, 0)));
        Assert.Single(pool.Streams);
        for (int tick = 0; tick < 7; tick++)
        {
            pool.Film.Tick();
            Assert.Equal(0, pool.Film.DepositedMl);
        }

        pool.Film.Tick();
        Assert.True(pool.Film.DepositedMl > 0);
    }

    [Fact]
    public void FilmRunsDownhillAndConservesVolumeAtAnEdge()
    {
        BloodFilm film = new();
        const int centre = BloodFilm.Centre;
        for (int x = -6; x <= 6; x++)
        {
            film.SetFloor(centre + x, x * 0.004f);
        }

        film.SetFloor(centre - 8, -0.05f);
        Assert.True(film.Feed(centre, 12));
        Assert.False(film.Feed(centre - 7, 1));
        for (int i = 0; i < 240; i++)
        {
            film.Tick();
        }

        Assert.True(film.Depth(centre - 4) > film.Depth(centre + 4));
        Assert.Equal(0, film.Depth(centre - 8));
        Assert.InRange(film.DepositedMl, 11.999f, 12.001f);
    }

    [Fact]
    public void DropsFallWithDragAndLeaveSmallMarksOnFirstContact()
    {
        BloodDrops drops = new();
        drops.Spray(Vector3d.UnitZ, Vector3d.UnitX, 0, 0);
        BloodDrops.Drop start = drops.Flying[0];
        drops.Tick(1, null, null);
        Assert.True(drops.Flying[0].Velocity.Z < start.Velocity.Z);
        Assert.True(Math.Abs(drops.Flying[0].Velocity.X) < Math.Abs(start.Velocity.X));
        for (int i = 2; i < 60; i++)
        {
            drops.Tick(i, Floor, null);
        }

        Assert.Empty(drops.Flying);
        Assert.Equal(18, drops.Landed.Count());
        Assert.All(drops.Landed, spot =>
        {
            Assert.Equal(0.002, spot.Position.Z, 5);
            Assert.InRange(spot.Across.Length, 0.001, 0.015);
            Assert.True(spot.Along.Length >= spot.Across.Length - 1e-8);
        });

        static bool Floor(Vector3d from, Vector3d to, out WorldRayHit hit)
        {
            hit = default;
            if (to.Z > 0)
            {
                return false;
            }

            Vector3d point = from + ((to - from) * (from.Z / (from.Z - to.Z)));
            hit = new(point, Vector3f.UnitZ, (point - from).Length);
            return true;
        }
    }

    [Fact]
    public void ObliqueTearFollowsShotAndSoakRunsDownTheCloth()
    {
        Vertex3D[] mesh =
        [
            new(new(-0.02f, -0.02f, 0), Vector3f.UnitZ, 0, 0),
            new(new(0.02f, -0.02f, 0), Vector3f.UnitZ, 1, 0),
            new(new(0, 0.02f, 0), Vector3f.UnitZ, 0, 1),
        ];
        BodyWounds wounds = new();
        wounds.Project(mesh, [0, 1, 2], 0, default, new(0.8, 0, -0.6), 0, -Vector3d.UnitY);
        BodyWounds.Corner[] corners = Assert.Single(wounds.Marks).Corners;
        Assert.Equal(corners[0].TearV, corners[1].TearV, 5);
        Assert.True(corners[0].TearU < 0.5f && corners[1].TearU > 0.5f);
        Assert.Equal(0.5f, corners[2].TearU, 5);
        Assert.True(corners[2].V < 0.5f && corners[0].V > 0.5f);
    }

    [Fact]
    public void PoolFollowsSlopesAndStopsAtDropsAndMissingFloor()
    {
        Vector3d source = new(45000, -7000, 1.15);
        Vector3d? Slope(Vector3d p)
        {
            if (p.Y > source.Y + 0.14)
            {
                return null;
            }

            return new(p.X, p.Y, p.X < source.X - 0.08 ? 0.78 : 1 + ((p.X - source.X) * 0.15));
        }

        BloodPool pool = Assert.IsType<BloodPool>(BloodPool.Place(source, 100, 2, Slope));
        Assert.Equal(450, pool.Film.SuppliedMl);
        Assert.NotEmpty(pool.Corners);
        Assert.All(pool.Corners, c =>
        {
            Assert.True(c.Point.X >= source.X - 0.08 && c.Point.Y <= source.Y + 0.14);
            Assert.Equal(1 + ((c.Point.X - source.X) * 0.15), c.Point.Z, 7);
        });
        Assert.Null(BloodPool.Place(source, 100, 2, _ => null));
        Assert.Null(BloodPool.Place(source + Vector3d.UnitZ, 100, 2, Slope));
    }

    [Theory]
    [InlineData("Drop")]
    [InlineData("Soak")]
    [InlineData("Tear")]
    public void ClampBorderIsTransparentAndCentreIsDense(string layer)
    {
        Bgra32[] pixels = BloodStains.Make(Enum.Parse<BloodStains.Layer>(layer));
        const int size = BloodStains.Size;
        Assert.True(pixels[((size / 2) * size) + (size / 2)].A > 220);
        for (int i = 0; i < size; i++)
        {
            Assert.Equal(0, pixels[i].A);
            Assert.Equal(0, pixels[^(i + 1)].A);
            Assert.Equal(0, pixels[i * size].A);
            Assert.Equal(0, pixels[((i + 1) * size) - 1].A);
        }
    }
}
