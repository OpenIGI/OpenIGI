using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using OpenIGI.Rendering.Headless;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>Builds the lying snow's own surface over the ground it stands on.</summary>
public sealed class SnowLayerTests
{
    private const double Cell = 0.125;

    // A flat floor at 10 m, 32 m square from the origin, with a block 3 m high standing on its east half.
    private static SnowGround Ground(bool block = false)
    {
        const int Cells = 256;
        float[] height = new float[Cells * Cells];
        for (int y = 0; y < Cells; y++)
        {
            for (int x = 0; x < Cells; x++)
            {
                height[(y * Cells) + x] = block && x >= Cells / 2 ? 13f : 10f;
            }
        }

        return new SnowGround { Near = ShelterHeightField.FromHeights(height, Cells, Cells, 0.0, 0.0, Cell) };
    }

    private static (Vertex3D[] Vertices, ushort[] Indices, int Count) Build(
        SnowGround ground, SnowPrintField? prints, int tileX, int tileY, double cell = 0.08, float depth = 0.2f)
    {
        Vertex3D[] vertices = new Vertex3D[SnowLayerTile.MaximumVertices];
        ushort[] indices = new ushort[SnowLayerTile.MaximumIndices];
        SnowLayerSource source = new(ground, prints, depth, 0f, 0f, Vector3d.Zero);
        int count = SnowLayerTile.Build(source, cell, tileX, tileY, 0, vertices, indices, out _);
        return (vertices, indices, count);
    }

    [Fact]
    public void Snow_on_flat_ground_stands_as_deep_as_it_lies()
    {
        (Vertex3D[] vertices, _, int count) = Build(Ground(), null, 2, 2);

        Assert.Equal((SnowLayerTile.Cells * SnowLayerTile.Cells * 6) + (4 * SnowLayerTile.Cells * 6), count);
        float z = vertices[(16 * SnowLayerTile.Corners) + 16].Position.Z;
        Assert.InRange(z, 10f + (0.2f * 0.7f), 10f + (0.2f * 1.3f));
        Assert.True(vertices[(16 * SnowLayerTile.Corners) + 16].Normal.Z > 0.99f, "flat snow faces up");
    }

    [Fact]
    public void A_thin_raised_collision_strip_cannot_suspend_snow_but_a_broad_roof_can()
    {
        const int Cells = 256;
        float[] heights = new float[Cells * Cells];
        for (int y = 0; y < Cells; y++)
        {
            for (int x = 0; x < Cells; x++)
            {
                heights[(y * Cells) + x] = x is >= 128 and < 134 ? 13f : 10f;
            }
        }

        SnowGround ground = new()
        {
            Near = ShelterHeightField.FromHeights(heights, Cells, Cells, 0.0, 0.0, Cell),
            Terrain = Ground().Near,
        };
        (Vertex3D[] vertices, ushort[] indices, int count) = Build(ground, null, 6, 3, depth: 0.3f);
        Assert.True(count > 0);
        for (int i = 0; i < count; i++)
        {
            Assert.True(vertices[indices[i]].Position.Z < 11f);
        }

        ground.Near = Ground(block: true).Near;
        (vertices, _, _) = Build(ground, null, 6, 3, depth: 0.3f);
        Assert.True(vertices[(16 * SnowLayerTile.Corners) + 24].Position.Z > 13.2f);
    }

    [Fact]
    public void A_wall_banks_snow_on_the_lower_side_without_cutting_a_groove()
    {
        (Vertex3D[] flat, _, _) = Build(Ground(), null, 6, 3);
        (Vertex3D[] bank, _, _) = Build(Ground(block: true), null, 6, 3);
        int row = 16 * SnowLayerTile.Corners;
        float Extra(int i) => bank[row + i].Position.Z - flat[row + i].Position.Z;

        Assert.InRange(Extra(7), 0.01f, 0.06f);
        Assert.True(Extra(7) > Extra(5));
        Assert.Equal(0f, Extra(0), 5);
        Assert.Equal(13f, bank[row + 8].Position.Z, 5);
    }

    [Fact]
    public void Adjacent_tiles_agree_on_bank_height_and_normals()
    {
        SnowGround ground = Ground(block: true);
        (Vertex3D[] south, _, _) = Build(ground, null, 6, 3, depth: 0.4f);
        (Vertex3D[] north, _, _) = Build(ground, null, 6, 4, depth: 0.4f);
        for (int i = 0; i < SnowLayerTile.Corners; i++)
        {
            Vertex3D end = south[(SnowLayerTile.Cells * SnowLayerTile.Corners) + i];
            Assert.Equal(end.Position, north[i].Position);
            Assert.Equal(end.Normal, north[i].Normal);
        }
    }

    [Fact]
    public void Empty_tiles_do_not_disable_shaded_snow()
    {
        using SnowLayer layer = new(new RecordingGraphicsDevice());
        layer.Update(Vector3d.Zero, 0.3f, 0f, 0f, null);
        Assert.True(layer.Tiles > 0);
        Assert.False(layer.HasSurface);
    }

    [Fact]
    public void The_snow_tears_at_a_wall_rather_than_draping_over_it()
    {
        // A tile across the block's foot: x from 15.36 m to 17.92 m at 8 cm a cell, the wall at 16 m.
        (Vertex3D[] vertices, ushort[] indices, int count) = Build(Ground(block: true), null, 6, 3);

        Assert.True(count > 0);
        for (int i = 0; i < count; i += 3)
        {
            float low = MathF.Min(vertices[indices[i]].Position.Z, MathF.Min(vertices[indices[i + 1]].Position.Z, vertices[indices[i + 2]].Position.Z));
            float high = MathF.Max(vertices[indices[i]].Position.Z, MathF.Max(vertices[indices[i + 1]].Position.Z, vertices[indices[i + 2]].Position.Z));
            Assert.True(high - low < 1f, "no triangle climbs the wall");
        }
    }

    [Fact]
    public void A_print_deeper_than_the_shading_draws_presses_the_surface_by_the_rest()
    {
        SnowPrints prints = new() { Enabled = true, DepthMetres = 0.4f, RefillPerSecond = 0f, DeepestMetres = float.MaxValue };
        Vector3d at = new(2.0, 2.0, 10.0);
        prints.Update(at, 0f);
        prints.Body(at, 0f);

        SnowGround ground = Ground();
        (Vertex3D[] pressed, _, _) = Build(ground, prints.Field, 1, 1, cell: 0.04, depth: 0.4f);
        (Vertex3D[] untouched, _, _) = Build(ground, null, 1, 1, cell: 0.04, depth: 0.4f);
        float most = 0f;
        for (int v = 0; v < SnowLayerTile.Corners * SnowLayerTile.Corners; v++)
        {
            most = MathF.Max(most, untouched[v].Position.Z - pressed[v].Position.Z);
        }

        // A body goes 0.24 m in; the shading draws the top 0.12 m of it, the surface the rest.
        float rest = (0.4f * SnowPrints.PackedShare * 0.7f) - SnowPrints.ShadedDeepestMetres;
        Assert.InRange(most, rest - 0.03f, rest + 0.001f);
    }

    [Fact]
    public void A_print_the_shading_draws_whole_leaves_the_surface_unsunk()
    {
        SnowPrints prints = new() { Enabled = true, DepthMetres = 0.1f, RefillPerSecond = 0f, DeepestMetres = float.MaxValue };
        Vector3d at = new(2.0, 2.0, 10.0);
        prints.Update(at, 0f);
        prints.Boot(at, 0f);

        SnowGround ground = Ground();
        (Vertex3D[] pressed, _, _) = Build(ground, prints.Field, 1, 1, cell: 0.04, depth: 0.1f);
        (Vertex3D[] untouched, _, _) = Build(ground, null, 1, 1, cell: 0.04, depth: 0.1f);
        for (int v = 0; v < SnowLayerTile.Corners * SnowLayerTile.Corners; v++)
        {
            // Its rim stands up out of the surface; its hollow is left to the shading.
            Assert.True(pressed[v].Position.Z >= untouched[v].Position.Z - 1e-6f);
        }
    }

    [Fact]
    public void The_surface_and_the_shading_share_a_print_and_always_add_up_to_it()
    {
        const double ShadedDeepest = SnowPrints.ShadedDeepestMetres;
        foreach (double whole in new[] { 0.0, 0.3, 1.0 })
        {
            foreach (double print in new[] { -0.3, -0.1, -0.02, 0.05 })
            {
                double surface = SnowLayerTile.SurfaceShare(print, 0.4, whole);
                double shading = print >= 0.0 ? 0.0 : Math.Max(print, -ShadedDeepest * (1.0 - whole));
                Assert.Equal(print, surface + shading, 6);
            }
        }
    }

    [Fact]
    public void A_trench_in_deep_snow_is_wide_ragged_and_banked()
    {
        SnowPrints prints = new() { Enabled = true, DepthMetres = 0.4f, RefillPerSecond = 0f, DeepestMetres = float.MaxValue };
        Vector3d from = new(2.0, 2.0, 10.0);
        Vector3d to = new(4.0, 2.0, 10.0);
        prints.Update(from, 0f);
        prints.Wade(from, to);

        float floor = 0f;
        float bank = 0f;
        var widths = new HashSet<int>();
        for (double x = 2.2; x < 3.8; x += 0.1)
        {
            int width = 0;
            for (double y = 1.2; y < 2.8; y += 0.02)
            {
                float h = prints.Field.HeightAt(SnowPrintField.CellOf(x), SnowPrintField.CellOf(y));
                floor = MathF.Min(floor, h);
                bank = MathF.Max(bank, h);
                width += h < -0.05f ? 1 : 0;
            }

            widths.Add(width);
        }

        Assert.True(floor < -0.2f, $"the floor is most of the way down, not {floor:0.000} m");
        Assert.True(bank > 0.08f, $"the shoved-out snow is banked up, {bank:0.000} m");
        Assert.True(widths.Max() * 0.02 > 0.45, "as wide as two legs");
        Assert.True(widths.Count > 2, "and its edge wanders rather than running ruler-straight");
    }

    [Fact]
    public void Snow_thins_away_over_the_edge_of_a_ledge()
    {
        // The block's top runs from x = 16 m, the ninth corner of this tile, whose corners stand every 8 cm from 15.36 m.
        (Vertex3D[] vertices, _, _) = Build(Ground(block: true), null, 6, 3);
        float AtEdge(int i) => vertices[(16 * SnowLayerTile.Corners) + i].Position.Z - 13f;

        float lip = AtEdge(8);
        float middle = AtEdge(30);
        Assert.True(middle > 0.13f, $"the snow lies its full depth back from the edge, not {middle:0.000} m");
        Assert.True(lip < 0.012f, $"and thins to nothing at the lip, not {lip:0.000} m");
        Assert.True(AtEdge(10) > lip && AtEdge(10) < middle, "between the two it rises");
    }

    [Fact]
    public void A_trench_walked_while_the_surface_is_kept_up_is_the_trench_built_afresh()
    {
        var device = new RecordingGraphicsDevice();
        using SnowLayer walked = new(device);
        walked.Ground.Near = Ground().Near;
        SnowPrints prints = new() { Enabled = true, DepthMetres = 0.3f, RefillPerSecond = 0f, DeepestMetres = float.MaxValue };

        Vector3d last = new(12.0, 16.0, 10.0);
        prints.Update(last, 0f);
        for (int stride = 1; stride <= 12; stride++)
        {
            Vector3d feet = new(12.0 + (stride * 0.7), 16.0 + (0.3 * Math.Sin(stride * 0.5)), 10.0);
            prints.Update(feet, 0.1f);
            prints.Wade(last, feet);
            last = feet;
            for (int frame = 0; frame < 3; frame++)
            {
                walked.Update(feet + new Vector3d(0.0, 0.0, 1.7), 0.3f, 0f, 0f, prints.Field);
            }
        }

        Settle(walked, last, prints);

        var fresh = new RecordingGraphicsDevice();
        using SnowLayer built = new(fresh);
        built.Ground.Near = Ground().Near;
        Settle(built, last, prints);

        Dictionary<(int, int, int), float[]> a = Heights(walked, device);
        Dictionary<(int, int, int), float[]> b = Heights(built, fresh);
        Assert.Equal(b.Keys.OrderBy(k => k), a.Keys.OrderBy(k => k));
        foreach ((var key, float[] fromScratch) in b)
        {
            Assert.True(fromScratch.AsSpan().SequenceEqual(a[key]), $"tile {key} was left as it was before the trench reached it");
        }

        static void Settle(SnowLayer layer, Vector3d feet, SnowPrints prints)
        {
            for (int frame = 0; frame < 400 && (frame < 3 || layer.Waiting > 0); frame++)
            {
                layer.Update(feet + new Vector3d(0.0, 0.0, 1.7), 0.3f, 0f, 0f, prints.Field);
            }
        }

        static Dictionary<(int, int, int), float[]> Heights(SnowLayer layer, RecordingGraphicsDevice device)
        {
            Dictionary<(int, int, int), float[]> heights = [];
            foreach (var tile in layer.BuiltTiles())
            {
                (Vertex3D[] vertices, ushort[] indices) = device.Meshes[tile.Mesh.Id];
                int first = indices[tile.FirstIndex];
                int baseVertex = first - (first % SnowLayerTile.MaximumVertices);
                heights[(tile.Level, tile.X, tile.Y)] = [.. vertices.AsSpan(baseVertex, SnowLayerTile.Corners * SnowLayerTile.Corners).ToArray().Select(v => v.Position.Z)];
            }

            return heights;
        }
    }

    [Fact]
    public void The_dunes_keep_their_wind_through_gusts_and_are_laid_anew_when_it_turns()
    {
        Assert.False(SnowLayer.DunesTurned((0.6f, 0.2f), (0.55f, 0.35f)));
        Assert.False(SnowLayer.DunesTurned((0.6f, 0f), (0.6f * MathF.Cos(0.6f), 0.6f * MathF.Sin(0.6f))));
        Assert.True(SnowLayer.DunesTurned((0.6f, 0f), (0f, 0.6f)));
        Assert.True(SnowLayer.DunesTurned((0.8f, 0f), (0.3f, 0f)));
        Assert.False(SnowLayer.DunesTurned((0.05f, 0f), (0f, 0.05f)));
    }

    [Fact]
    public void Dunes_lie_about_the_mean_depth()
    {
        double sum = 0.0;
        double low = double.MaxValue;
        double high = double.MinValue;
        for (int i = 0; i < 4000; i++)
        {
            double d = SnowLayerTile.Dunes(i * 0.37, i * 0.91, 0.8f, 0.2f);
            sum += d;
            low = Math.Min(low, d);
            high = Math.Max(high, d);
        }

        Assert.InRange(sum / 4000.0, 0.9, 1.1);
        Assert.True(low >= 0.6 && high <= 1.4, "the dunes never bare the ground or double the snow");
        Assert.True(high - low > 0.2, "and are there to see");
    }

    [Fact]
    public void Nothing_is_built_where_nothing_stands()
    {
        (_, _, int count) = Build(new SnowGround(), null, 0, 0);
        Assert.Equal(0, count);
    }
}
