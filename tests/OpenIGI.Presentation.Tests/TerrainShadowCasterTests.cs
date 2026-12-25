using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Core.Threading;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Igi1.World;
using OpenIGI.Rendering.Headless;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class TerrainShadowCasterTests
{
    [Fact]
    public void ParallelFillRebasesIndicesWithinEachPageAndKeepsTheRingStableOnReplay()
    {
        using var device = new RecordingGraphicsDevice();
        using var caster = new TerrainShadowCaster(device, ThreadPoolWorkScheduler.Instance);
        TerrainChunkGeometry mesh = new(new Vertex3D[128], [0, 1, 2],
            [new TerrainChunkLayer(0, 0, 0, 3, true, false)]);

        caster.Begin(default, 0, 1);
        for (int i = 0; i < 300; i++)
        {
            caster.Add(new TerrainChunk(new Vector3d(i, 0, 0), 10, 0, 0), mesh);
        }

        caster.Prepare();
        Assert.Empty(device.MeshRangeUploads);
        caster.Commit();
        caster.Commit();
        caster.Submit(default);

        Assert.Equal(300, caster.LastTriangleCount);
        Assert.Equal(3, device.MeshRangeUploads.Values.Sum());
        Assert.Equal(900, device.ShadowCasters.Sum(item => item.IndexCount));
        foreach (var item in device.ShadowCasters)
        {
            ushort[] indices = device.Meshes[item.Mesh.Id].Indices;
            for (int i = 0; i < item.IndexCount; i++)
            {
                Assert.Equal((ushort)(((i / 3) * 128) + (i % 3)), indices[i]);
            }
        }
    }

    [Fact]
    public void LoadingViewsWarmEachSlotOnceAndStopWhenStationary()
    {
        using var device = new RecordingGraphicsDevice();
        using var caster = new TerrainShadowCaster(device);
        TerrainChunkGeometry mesh = new(new Vertex3D[3], [0, 1, 2],
            [new TerrainChunkLayer(0, 0, 0, 3, true, false)]);
        caster.WarmForPlay();
        caster.Begin(default, 0, 1);
        caster.Add(new TerrainChunk(default, 10, 0, 0), mesh);
        for (int i = 0; i < 6; i++)
        {
            caster.Prepare();
            caster.Commit();
            caster.Submit(default);
        }

        Assert.Equal(3, device.MeshRangeUploads.Count);
        Assert.Equal(3, device.MeshRangeUploads.Values.Sum());
        Assert.Equal(6, device.ShadowCasters.Count);
        Assert.Equal(device.ShadowCasters[2].Mesh, device.ShadowCasters[5].Mesh);
    }

    [Fact]
    public void TurningOnlyUploadsPagesWhoseTrianglesChanged()
    {
        using var device = new RecordingGraphicsDevice();
        using var caster = new TerrainShadowCaster(device);
        TerrainChunk chunk = new(default, 10, 0, 0);
        TerrainChunkGeometry mesh = new(new Vertex3D[10000], [0, 1, 2, 1, 2, 3],
            [new TerrainChunkLayer(0, 0, 0, 6, true, false)], Coarse: [0, 1, 2]);

        int Draw(bool coarse, Vector3d camera = default)
        {
            caster.Begin(camera, 0, 1);
            caster.Add(chunk, mesh, coarse);
            caster.Add(chunk with { Position = new Vector3d(10, 0, 0) }, mesh);
            caster.Commit();
            return device.MeshRangeUploads.Values.Sum();
        }

        Assert.Equal(2, Draw(false));
        Assert.Equal(4, caster.LastTriangleCount);
        Assert.Equal(2, Draw(false));
        Assert.Equal(3, Draw(true));
        Assert.Equal(3, caster.LastTriangleCount);
        Assert.Equal(5, Draw(true, new Vector3d(2, 0, 0)));
        caster.Begin(default, 0, 1);
        caster.Commit();
        caster.Submit(default);
        Assert.Equal(0, caster.LastTriangleCount);
        Assert.Empty(device.ShadowCasters);
    }
}
