using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Igi2.World;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>The ground an I.G.I. 2 level declares, loaded and placed in the world.</summary>
public sealed class RetailIgi2TerrainSurfaceTests
{
    /// <summary>Every level's declared tiles load, with their three channels agreeing.</summary>
    /// <remarks>
    /// The level is the authority: 46 tiles are declared across the 24 levels against 50 shipped map
    /// sets, and the four spare belong to no level. Walking the archive instead would put two tiles into
    /// <c>location3/LEVEL4</c>, which declares no terrain at all.
    /// </remarks>
    [RequiresTitleDataFact("igi2")]
    public void Every_declared_tile_loads_with_its_three_channels()
    {
        int levels = 0;
        int tiles = 0;
        int materials = 0;
        int withMaterialMap = 0;
        int withLightmap = 0;

        foreach (Igi2Level level in Igi2Level.All())
        {
            levels++;
            Igi2TerrainSurface surface = level.Terrain();
            materials += surface.Materials.Count;

            foreach (Igi2TerrainTile tile in surface.Tiles)
            {
                tiles++;
                Assert.InRange(tile.Id, 0, 999);
                Assert.True(tile.Width > 0 && tile.Height > 0);
                Assert.True(tile.TexelWidth > 0 && tile.TexelHeight > 0);

                withMaterialMap += tile.Materials is null ? 0 : 1;
                withLightmap += tile.Lightmap is null ? 0 : 1;
            }
        }

        Assert.Equal(24, levels);
        Assert.Equal(46, tiles);
        Assert.Equal(tiles, withMaterialMap);
        Assert.Equal(tiles, withLightmap);
        Assert.True(materials > 40, $"Only {materials} terrain materials were declared.");
    }

    /// <summary>Samples sit at texel centres, so a tile covers exactly its authored extent.</summary>
    /// <remarks>
    /// <para>
    /// The arithmetic worth pinning, because getting it wrong is invisible until the ground is beside
    /// something else. A tile is <c>nWidth</c> texels across, not <c>nWidth - 1</c> spans, so the first
    /// sample sits half a texel inside the left edge and the last half a texel short of the right — and
    /// the distance between them is <c>(nWidth - 1)</c> texels, one texel short of the full extent.
    /// </para>
    /// <para>
    /// A corner-to-corner grid would put the first sample on the edge and stretch the spacing to
    /// <c>extent / (nWidth - 1)</c> — a 0.4% stretch on a 256-sample tile. That difference is too small
    /// to separate the two readings from the shipped data, which is why the arithmetic is taken from the
    /// binary and only asserted here.
    /// </para>
    /// </remarks>
    [RequiresTitleDataFact("igi2")]
    public void A_tile_spans_its_authored_extent_and_is_sampled_at_texel_centres()
    {
        int checkedTiles = 0;

        foreach (Igi2Level level in Igi2Level.All())
        {
            foreach (Igi2TerrainTile tile in level.Terrain().Tiles)
            {
                checkedTiles++;
                Vector3d first = tile.PositionOf(0, 0);
                Vector3d last = tile.PositionOf(tile.Width - 1, tile.Height - 1);

                double halfWidth = tile.Width * tile.TexelWidth * 0.5;
                double halfHeight = tile.Height * tile.TexelHeight * 0.5;

                // Half a texel inside each edge.
                Assert.Equal(tile.Centre.X - halfWidth + (tile.TexelWidth * 0.5), first.X, 3);
                Assert.Equal(tile.Centre.Y - halfHeight + (tile.TexelHeight * 0.5), first.Y, 3);
                Assert.Equal(tile.Centre.X + halfWidth - (tile.TexelWidth * 0.5), last.X, 3);
                Assert.Equal(tile.Centre.Y + halfHeight - (tile.TexelHeight * 0.5), last.Y, 3);

                // And the samples span one texel less than the extent, which is the whole point.
                Assert.Equal((tile.Width - 1) * tile.TexelWidth, last.X - first.X, 3);
            }
        }

        Assert.Equal(46, checkedTiles);
    }

    /// <summary>The ground lands under the level's objects rather than somewhere else entirely.</summary>
    /// <remarks>
    /// <para>
    /// A wrong origin, unit scale or axis order can put the ground kilometres away or under no
    /// objects at all. The median detects those errors. It cannot reliably distinguish a half-texel
    /// shift, so the tests above check the exact sample positions separately.
    /// </para>
    /// </remarks>
    [RequiresTitleDataFact("igi2")]
    public void Placed_objects_sit_on_the_ground_the_tiles_describe()
    {
        List<double> offsets = [];
        List<double> omitted = [];
        int hiddenWaypoints = 0;
        int destroyedOnly = 0;

        foreach (Igi2Level level in Igi2Level.All())
        {
            Igi2TerrainSurface surface = level.Terrain();
            if (surface.IsEmpty)
            {
                continue;
            }

            foreach (Igi2Placement placement in level.Scene.StaticPlacements)
            {
                if (GroundOffset(surface, placement.Position) is { } offset)
                {
                    offsets.Add(offset);
                }
            }

            // Count the original editor locations separately. Disabled spline waypoints have no
            // object in play. The "none" model has no LODs. A task with a destroyed model still
            // contributes a placement for the moment that model becomes visible.
            foreach (GameTask task in level.Root.Descendants())
            {
                bool waypoint = Igi2WorldScene.IsHiddenWaypoint(task);
                if (Igi2WorldScene.CharacterTypes.Contains(task.Type.Name)
                    || (!waypoint && !Igi2Level.WearsNoModel(task)))
                {
                    continue;
                }

                Igi2PlacementBinding binding = Igi2WorldScene.Bindings.GetValueOrDefault(task.Type.Name, Igi2WorldScene.DefaultBinding);
                if (!Igi2WorldScene.TryGetParameter(task, binding.Position, out object? raw)
                    || raw is not Vector3d position || GroundOffset(surface, position) is not { } offset)
                {
                    continue;
                }

                if (waypoint)
                {
                    // A waypoint can also be just a position with no editor arrow.
                    if (Igi2WorldScene.TryGetParameter(task, binding.Model, out object? arrow)
                        && arrow is string marker && !string.IsNullOrWhiteSpace(marker))
                    {
                        Assert.Equal("ai-arrow", marker);
                        hiddenWaypoints++;
                        omitted.Add(offset);
                    }
                }
                else if (Igi2WorldScene.TryGetParameter(task, Igi2WorldScene.DestroyedModelParameter, out object? model)
                    && model is string name && !string.IsNullOrWhiteSpace(name) && !Igi2WorldScene.IsNoModel(name))
                {
                    Assert.Contains(level.Scene.StaticPlacements, p => p.LevelId == task.Id && p.IsHiddenUntilDestroyed);
                    destroyedOnly++;
                }
                else
                {
                    omitted.Add(offset);
                }
            }
        }

        Assert.Equal(523, hiddenWaypoints);
        Assert.Equal(163, omitted.Count - hiddenWaypoints);
        Assert.Equal(5, destroyedOnly);
        Assert.Equal(10_500, offsets.Count + omitted.Count);
        AssertGroundOffsets(offsets);
        AssertGroundOffsets([.. offsets, .. omitted]);
    }

    private static void AssertGroundOffsets(List<double> offsets)
    {
        offsets.Sort();
        double median = offsets[offsets.Count / 2];
        double absoluteMedian = offsets.Select(Math.Abs).Order().ElementAt(offsets.Count / 2);

        // A signed median catches a systematic shift. Absolute distances catch large errors
        // balanced on either side of the ground, even when their signed median is small.
        Assert.InRange(median, -4096.0, 4096.0);
        Assert.InRange(absoluteMedian, 0.0, 5.0 * 4096.0);
    }

    private static double? GroundOffset(Igi2TerrainSurface surface, Vector3d position)
    {
        foreach (Igi2TerrainTile tile in surface.Tiles)
        {
            double left = tile.Centre.X - (tile.Width * tile.TexelWidth * 0.5);
            double top = tile.Centre.Y - (tile.Height * tile.TexelHeight * 0.5);
            int x = (int)((position.X - left) / tile.TexelWidth);
            int y = (int)((position.Y - top) / tile.TexelHeight);
            if (x >= 0 && y >= 0 && x < tile.Width && y < tile.Height)
            {
                return position.Z - tile.HeightAt(x, y);
            }
        }

        return null;
    }

    /// <summary>A sample is measured from the level's own terrain, not from zero.</summary>
    /// <remarks>
    /// <para>
    /// <c>Terrain_GetZFromWorldCoordinates</c> (<c>igi2ed 0x632FF0</c>) adds <c>ptTerrain-&gt;tPos.z</c>
    /// to the interpolated sample — the <em>parent</em> <c>Terrain</c>'s Z, not the tile's. Most of the
    /// shipped levels author it as zero and cannot tell "measured from the terrain" from "measured from
    /// zero" at all; the ones that do not are what this rests on, and the largest of them is nine
    /// kilometres.
    /// </para>
    /// <para>
    /// The footing check is the half that says the offset is applied in the right direction. Without it
    /// a raised level's ground draws kilometres beneath the buildings standing on it, which past a
    /// four-kilometre far plane is not a visibly misplaced terrain but a black screen — the failure that
    /// reads as nothing having loaded at all.
    /// </para>
    /// </remarks>
    [RequiresTitleDataFact("igi2")]
    public void A_sample_is_measured_from_the_levels_terrain_not_from_zero()
    {
        int raised = 0;
        double highest = 0.0;

        foreach (Igi2Level level in Igi2Level.All())
        {
            double declared = TerrainHeight(level.Root);
            Igi2TerrainSurface surface = level.Terrain();

            foreach (Igi2TerrainTile tile in surface.Tiles)
            {
                Assert.Equal(declared, tile.BaseHeight);
                Assert.Equal(declared + tile.Heights.GetHeight(0, 0), tile.HeightAt(0, 0));
                Assert.Equal(tile.HeightAt(0, 0), tile.PositionOf(0, 0).Z);
            }

            if (surface.IsEmpty)
            {
                continue;
            }

            // Whatever the level raised its ground to, the objects standing on it are within a few
            // metres of it -- which is what the offset has to be applied, and applied the right way
            // round, to be true of.
            Assert.InRange(MedianFootingOffset(level, surface), -8.0 * 4096.0, 8.0 * 4096.0);

            if (declared != 0.0)
            {
                raised++;
                highest = Math.Max(highest, Math.Abs(declared));
            }
        }

        // A corpus where every level sat at zero would prove nothing at all.
        Assert.True(raised > 0, "no shipped level raises its terrain, so this test cannot fail.");
        Assert.Equal(9000.0 * WorldScene.UnitsPerMetre, highest);
    }

    // The signed distance from each placed object to the sample beneath it, as
    // Placed_objects_sit_on_the_ground_the_tiles_describe measures it, for one level.
    private static double MedianFootingOffset(Igi2Level level, Igi2TerrainSurface surface)
    {
        List<double> offsets = [];

        foreach (Igi2Placement placement in level.Scene.StaticPlacements)
        {
            foreach (Igi2TerrainTile tile in surface.Tiles)
            {
                double left = tile.Centre.X - (tile.Width * tile.TexelWidth * 0.5);
                double top = tile.Centre.Y - (tile.Height * tile.TexelHeight * 0.5);
                int x = (int)((placement.Position.X - left) / tile.TexelWidth);
                int y = (int)((placement.Position.Y - top) / tile.TexelHeight);

                if (x < 0 || y < 0 || x >= tile.Width || y >= tile.Height)
                {
                    continue;
                }

                offsets.Add(placement.Position.Z - tile.HeightAt(x, y));
                break;
            }
        }

        offsets.Sort();
        Assert.NotEmpty(offsets);
        return offsets[offsets.Count / 2];
    }

    // The Z the level's Terrain task is authored at, which is what every one of its tiles measures from.
    // A level with no Terrain has no tiles either, so the zero is never read.
    private static double TerrainHeight(GameTask root) => FindTerrain(root)?.Position.Z ?? 0.0;

    private static TerrainTask? FindTerrain(GameTask task)
    {
        if (task is TerrainTask terrain)
        {
            return terrain;
        }

        foreach (GameTask child in task.Children)
        {
            if (FindTerrain(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
