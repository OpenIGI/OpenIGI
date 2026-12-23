using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Presentation.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class MaterialLabelGridTests
{
    private static Vertex3D[] Triangle(float z) =>
    [
        new(new Vector3f(-2, -2, z), Vector3f.Zero, 0, 0),
        new(new Vector3f(2, -2, z), Vector3f.Zero, 0, 0),
        new(new Vector3f(0, 2, z), Vector3f.Zero, 0, 0),
    ];

    [Fact]
    public void OnlyTheNearestSurfaceWinsAndNoLabelsSurviveAFrameReset()
    {
        var grid = new MaterialLabelGrid();
        grid.Clear(Matrix4f.Identity, false);
        grid.Add(Triangle(3), [0, 1, 2], Matrix4f.Identity, "slab", default);
        grid.Add(Triangle(5), [2, 1, 0], Matrix4f.Identity, "back", default);
        grid.Add(Triangle(-1), [0, 1, 2], Matrix4f.Identity, "behind", default);
        Assert.Equal("slab", grid.At(0, 0).Texture);
        Assert.Equal("slab", grid.At(1, 1).Texture);
        grid.Clear(Matrix4f.Identity, true);
        Assert.Null(grid.At(0, 0).Texture);
        grid.Add(Triangle(1), [2, 1, 0], Matrix4f.Identity, "wall", default);
        Assert.Equal("wall", grid.At(0, 0).Texture);
        Assert.Null(grid.At(1, 1).Texture);
    }

    [Fact]
    public void TerrainShowsTheDominantTileUnderTheCrosshair()
    {
        var grid = new MaterialLabelGrid();
        grid.Clear(Matrix4f.Identity, true);
        foreach (bool detail in new[] { true, false })
        {
            grid.AddTerrain(Triangle(1), [0, 1, 2], Matrix4f.Identity, detail ? 7 : 8, 3,
                detail, Vector3f.Zero, 0f, -0.25f, 1f);
        }

        Assert.Equal(7, grid.At(0, 0).Tile);
        Assert.Equal(3, grid.At(0, 0).Layer);
    }
}
