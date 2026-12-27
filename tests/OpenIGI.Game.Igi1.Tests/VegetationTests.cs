using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Igi1.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

/// <summary>Procedural vegetation respects the level's placements, terrain and material masks.</summary>
public sealed class VegetationTests
{
    /// <summary>The HD profile can change blade lengths without changing root placement.</summary>
    [Fact]
    public void PackedGrassProfileControlsBladeHeightAndCoverage()
    {
        var profile = GrassProfile.Read("""{"Short":0.1,"Tall":0.1,"Density":{"Grass A":0.5}}"""u8.ToArray());
        Assert.Equal(0.5f, profile.Weight("Grass A"));
        Assert.Equal(0f, profile.Weight("Snow"));
        GrassPatch patch = new() { Profile = profile };
        patch.Build(Ground(0), Vector3d.Zero, [profile.Weight("Grass A")]);
        var shortBlades = patch.Vertices.ToArray();
        Assert.NotEmpty(shortBlades);
        patch.Profile = profile with { Short = 0.4f, Tall = 0.4f };
        patch.Build(Ground(0), Vector3d.Zero, [profile.Weight("Grass A")]);
        Assert.Equal(shortBlades.Length, patch.Vertices.Length);
        Assert.True(patch.Vertices[4].Position.Z > shortBlades[4].Position.Z);
        Assert.Equal(shortBlades[4].DiffuseU, patch.Vertices[4].DiffuseU);
        Assert.Equal(shortBlades[4].DiffuseV, patch.Vertices[4].DiffuseV);
    }

    /// <summary>Bad overrides must not turn non-vegetated terrain into grass or scatter unbounded blades.</summary>
    [Theory]
    [InlineData("""{"Short":0.1,"Tall":0.5,"Density":{"Snow":1}}""")]
    [InlineData("""{"Short":0.1,"Tall":5,"Density":{"Grass B":1}}""")]
    [InlineData("""{"Short":0.1,"Tall":0.5,"Density":{"Grass C":-1}}""")]
    public void RejectsInvalidGrassProfile(string json) =>
        Assert.Throws<InvalidDataException>(() => GrassProfile.Read(System.Text.Encoding.UTF8.GetBytes(json)));

    /// <summary>Applying Vanilla resets both switches even when later console overrides select Custom.</summary>
    [Theory]
    [InlineData(GraphicsPreset.Vanilla, "0")]
    [InlineData(GraphicsPreset.Enhanced, "1")]
    [InlineData(GraphicsPreset.High, "1")]
    [InlineData(GraphicsPreset.Ultra, "1")]
    public void VegetationDefaultsFollowPreset(GraphicsPreset preset, string expected)
    {
        var trees = MaterialCVars.Trees;
        var grass = MaterialCVars.Grass;
        var values = GraphicsPresetRegistry.Default.ValuesOf(preset);
        Assert.Contains(values, v => v.Variable == trees && v.Value == expected);
        Assert.Contains(values, v => v.Variable == grass && v.Value == expected);
    }

    /// <summary>Every root survives both detail levels, including the ten-tree stand.</summary>
    [Theory]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(10, true)]
    public void TreeLodsKeepRootsAndValidIndices(int count, bool pine)
    {
        Vertex3D[] source = new Vertex3D[count * 36];
        for (int i = 0; i < source.Length; i++)
        {
            float x = ((i / 36) * 9) + (i % 3 == 0 ? 0 : 3);
            source[i] = new Vertex3D(new Vector3f(x, 0, (i % 2) * 16), Vector3f.UnitY, 0, 0);
        }

        MeshGeometry original = new(source, new ushort[count * 48], []);
        var near = Assert.IsType<MeshGeometry>(TreeGeometry.Grow(original, count, pine, 1, false));
        var far = Assert.IsType<MeshGeometry>(TreeGeometry.Grow(original, count, pine, 1, true));
        Assert.True(near.TriangleCount > far.TriangleCount);
        foreach (var mesh in new[] { near, far })
        {
            Assert.True(mesh.Indices.Max() < mesh.Vertices.Length);
            Assert.Equal(SubsetBlend.AlphaTested, mesh.Subsets[1].Blend);
            Assert.Equal(mesh.Indices.Length, mesh.Subsets.Sum(part => part.IndexCount));
            for (int i = 0; i < count; ++i)
            {
                Assert.Contains(mesh.Vertices, v => v.Position.Z < 0 && Math.Abs(v.Position.X - (i * 9)) < 1);
            }
        }

        Assert.Null(TreeGeometry.Grow(original, count + 1, pine, 1, false));
        source[1] = new Vertex3D(new Vector3f(20, 0, 16), Vector3f.UnitY, 0, 0);
        Assert.Null(TreeGeometry.Grow(original, count, pine, 1, false));
    }

    [Fact]
    public void PackedCrownsScaleToEveryRootAndSeparateLeavesFromWood()
    {
        var prototype = TreeSample();
        TreeGeometry.Site[] sites = [new(new(5, 6, 3), 9), new(new(-5, 6, 0), 14)];
        var parts = PackedTree.Place(sites, 0, prototype, prototype);
        Assert.Equal(2, parts.Length);
        Assert.Equal(SubsetBlend.Opaque, parts[0].Subsets[0].Blend);
        Assert.Equal(SubsetBlend.AlphaTested, parts[1].Subsets[0].Blend);
        foreach (var piece in parts)
        {
            Assert.Equal(new ushort[] { 0, 1, 2, 3, 4, 5 }, piece.Indices);
            Assert.Equal(sites[0].Root, piece.Vertices[0].Position);
            Assert.Equal(sites[1].Root, piece.Vertices[3].Position);
            Assert.Equal(12, piece.Vertices[1].Position.Z);
            Assert.Equal(14, piece.Vertices[4].Position.Z);
            Assert.Equal(new Bgra32(45, 136, 88, 255), piece.Vertices[1].Colour);
            Assert.All(piece.Vertices, v => Assert.InRange(v.Normal.Length, 0.999f, 1.001f));
            Assert.Equal(1, piece.Vertices[2].DiffuseU);
        }
    }

    [Fact]
    public void PackedTreeRejectsInvalidSizesTruncationOrOutOfRangeIndices()
    {
        TreeGeometry.Site[] sites = [new(Vector3f.Zero, 10)];
        var bytes = TreeSample();
        for (int length = 0; length < bytes.Length; length++)
        {
            Assert.Throws<InvalidDataException>(() => PackedTree.Place(sites, 0, bytes.AsMemory(0, length), default));
        }

        bytes[^2] = 3;
        Assert.Throws<InvalidDataException>(() => PackedTree.Place(sites, 0, bytes, default));
        bytes[15] = 127;
        Assert.Throws<InvalidDataException>(() => PackedTree.Place(sites, 0, bytes, default));
    }

    [Fact]
    public void PackedGrovesStartNewBatchesBeforeIndicesWrap()
    {
        var prototype = TreeSample(32768);
        TreeGeometry.Site[] sites = [new(Vector3f.Zero, 10), new(Vector3f.UnitZ, 12)];
        var parts = PackedTree.Place(sites, 0, prototype, prototype);
        Assert.Equal(4, parts.Length);
        Assert.All(parts, part => Assert.Equal(new ushort[] { 0, 1, 2 }, part.Indices));
        Assert.Equal(2, parts.Count(p => p.Subsets[0].Blend == SubsetBlend.AlphaTested));
        Assert.Equal(2, parts.Count(p => p.Vertices[0].Position == sites[1].Root));
    }

    private static byte[] TreeSample(int vertices = 3)
    {
        using MemoryStream data = new();
        using BinaryWriter writer = new(data);
        writer.Write("TRE1"u8);
        writer.Write(2);
        for (int kind = 0; kind < 2; kind++)
        {
            writer.Write(kind);
            writer.Write(vertices);
            writer.Write(3);
            for (int v = 0; v < vertices; v++)
            {
                writer.Write((short)(v == 2 ? 4096 : 0));
                writer.Write((short)0);
                writer.Write((short)(v == 1 ? 24576 : 0));
                writer.Write(new byte[] { 0, 127, 0, 88, 136, 45 });
                writer.Write((short)(kind == 0 ? 1024 : 30000));
                writer.Write((short)0);
            }

            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)2);
        }

        return data.ToArray();
    }

    /// <summary>No open rims at bends, detached ends or shading seams down the bark.</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void WoodSurfacesAreClosed(bool pine, bool far)
    {
        Vertex3D[] source = new Vertex3D[36];
        for (int i = 0; i < source.Length; i++)
        {
            source[i] = new Vertex3D(new Vector3f(i % 3 == 0 ? 0 : 3, 0, (i % 2) * 12), Vector3f.UnitY, 0, 0);
        }

        MeshGeometry original = new(source, new ushort[48], []);
        var mesh = Assert.IsType<MeshGeometry>(TreeGeometry.Grow(original, 1, pine, 2, far));
        var wood = mesh.Subsets[0];
        var normals = new Dictionary<Vector3f, Vector3f>();
        var edges = new HashSet<(Vector3f, Vector3f)>();
        for (int i = wood.IndexOffset; i < wood.IndexOffset + wood.IndexCount; i += 3)
        {
            for (int j = 0; j < 3; j++)
            {
                var vertex = mesh.Vertices[mesh.Indices[i + j]];
                var next = mesh.Vertices[mesh.Indices[i + ((j + 1) % 3)]];
                Assert.InRange(vertex.Normal.Length, 0.999f, 1.001f);
                if (!normals.TryAdd(vertex.Position, vertex.Normal))
                {
                    Assert.Equal(normals[vertex.Position], vertex.Normal);
                }

                // Compare positions because the longitudinal UV seam duplicates vertices.
                Assert.NotEqual(vertex.Position, next.Position);
                Assert.True(edges.Add((vertex.Position, next.Position)));
            }
        }

        foreach (var (a, b) in edges)
        {
            Assert.Contains((b, a), edges);
        }
    }

    /// <summary>Normals and roughness use linear data. The metal channel must stay zero throughout.</summary>
    [Fact]
    public void BarkDetailIsRoughAndNonmetallic()
    {
        var (colour, detail) = TreeTextures.Bark();
        Assert.Equal(colour.Width * colour.Height, detail.Length);
        var (chain, levels) = LinearMipChain.Build(detail, colour.Width, colour.Height);
        Assert.Equal(colour.MipLevels, levels);
        Assert.DoesNotContain(chain, p => p.A != 0 || p.B < 180);
        Assert.Contains(detail, p => p.B < 205);
        Assert.Contains(detail, p => p.B > 224);
        Assert.Contains(detail, p => p.R > 145);
        Assert.Contains(detail, p => p.R < 111);
        Assert.Contains(detail, p => p.G > 137);
        Assert.Contains(detail, p => p.G < 119);
    }

    /// <summary>Opaque texels must include both transmitting foliage and solid, non-transmitting twigs.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SpraysKeepLeavesAndWoodSeparate(bool pine)
    {
        var spray = TreeTextures.Spray(pine);
        int tissue = 0, twigs = 0;
        foreach (var pixel in spray.Pixels[..(spray.Width * spray.Height)])
        {
            if (pixel.A == 0)
            {
                continue;
            }

            if (pixel.G > pixel.R)
            {
                tissue++;
            }
            else
            {
                twigs++;
            }
        }

        Assert.True(twigs > 0);
        Assert.InRange(tissue, spray.Width * spray.Height / 10, spray.Width * spray.Height / 2);
    }

    /// <summary>Check real placements, including rotated buildings and mission-specific interiors.</summary>
    [RequiresGameDataFact]
    public void GrassMaskCoversBuildingSurfacesAcrossTheCampaign()
    {
        for (int mission = 1; mission <= 14; ++mission)
        {
            var scene = RetailIgi1RenderGroupTests.SceneFor(mission);
            var mask = GrassFloorMask.Build(scene);
            int samples = 0;
            foreach (var placement in scene.Placements)
            {
                if (placement.Owner.Type.Name is not ("Building" or "EditRigidObj")
                    || !ShelterHeightField.IsStaticShelter(placement))
                {
                    continue;
                }

                var vertices = placement.Model.Vertices;
                var rotation = placement.Orientation.Transposed();
                foreach (var (a, b, c) in placement.Model.Triangles())
                {
                    var x = vertices[a].Position.ToVector3d();
                    var y = vertices[b].Position.ToVector3d();
                    var z = vertices[c].Position.ToVector3d();
                    var normal = rotation.Transform(Vector3d.Cross(y - x, z - x));
                    if (Math.Abs(normal.Z) < WorldScene.UnitsPerMetre * WorldScene.UnitsPerMetre
                        || Math.Abs(normal.Z) < 0.95 * normal.Length)
                    {
                        continue;
                    }

                    var centre = placement.Position + WorldScene.ToMetres(rotation.Transform((x + y + z) / 3));
                    Assert.True(mask.Covers(centre - (Vector3d.UnitZ * 0.25)),
                        $"Mission {mission}, {placement.TaskName}, {placement.Instance.Name} at {centre}");
                    ++samples;
                }
            }

            Assert.True(samples > 0);
            if (mission == 1)
            {
                Assert.True(mask.Covers(new Vector3d(6005.44, -13735.19, 42581.4)));
            }
            else if (mission == 2)
            {
                Assert.True(mask.Covers(new Vector3d(30754.75, -9228.05, 42826.99)));
            }
            else if (mission == 3)
            {
                Assert.True(mask.Covers(new Vector3d(5924.16, -13295.41, 42662.56)));
                Assert.False(mask.Covers(new Vector3d(5928.645, -13295.98, 42662.477)));
            }
        }
    }

    [Fact]
    public void LargeSlabsStillRespectTheirEdgesAndHeight()
    {
        GrassFloorMask mask = new();
        mask.Add(new(-1000, -1000, 0), new(1000, -1000, 0), new(-1000, 1000, 0));
        Assert.True(mask.Covers(new(-5, -5, 0)));
        Assert.False(mask.Covers(new(5, 5, 0)));
        Assert.False(mask.Covers(new(-5, -5, -2)));
    }

    [Fact]
    public void GrassFollowsSlopedSlabsAndLeavesOpenGroundBetweenThem()
    {
        GrassFloorMask mask = new();
        mask.Add(new(-4, -4, 0), new(-4, 4, 0), new(0, -4, 2));
        mask.Add(new(0, 4, 0), new(0, -4, 0), new(4, 4, 0));
        Assert.True(mask.Covers(new(-3, -2, 0)));
        Assert.True(mask.Covers(new(-4.1, 0, 0)));
        Assert.False(mask.Covers(new(-1, -3, 0)));
        Assert.True(mask.Covers(new(-1, -3, 0), 1.6));
        Assert.True(mask.Covers(new(1, 2, 0)));
        Assert.False(mask.Covers(new(-1, 2, 0)));
        Assert.False(mask.Covers(new(3, -2, 0)));
        Assert.False(mask.Covers(new(1, 2, 1)));
    }

    [Fact]
    public void GrassScatterSkipsTheSlabButKeepsGrassUnderRaisedStructures()
    {
        var origin = new Vector3d(5666, -13428, 42581);
        var patch = new GrassPatch();
        var ground = Ground(0);
        patch.Build(ground, origin, [1]);
        var original = patch.Vertices.ToArray();
        patch.Build(ground, origin, [1], Slab(0.15));
        Assert.InRange(patch.Vertices.Length, 1, original.Length - 1);
        foreach (var vertex in patch.Vertices)
        {
            Assert.True(Math.Abs(vertex.DiffuseU) >= 1f);
        }

        patch.Build(ground, origin, [1], Slab(3.15));
        Assert.Equal(original, patch.Vertices.ToArray());

        GrassFloorMask Slab(double z)
        {
            GrassFloorMask mask = new();
            var a = origin + new Vector3d(-1, -3, z);
            var b = origin + new Vector3d(1, -3, z);
            var c = origin + new Vector3d(-1, 3, z);
            var d = origin + new Vector3d(1, 3, z);
            mask.Add(a, b, c);
            mask.Add(b, c, d);
            return mask;
        }
    }

    /// <summary>Streaming a chunk again reproduces every blade at the terrain height.</summary>
    [Fact]
    public void GrassFollowsTriangleAndRespectsExclusions()
    {
        GrassPatch patch = new();
        var ground = Ground(0.25f);
        patch.Build(ground, Vector3d.Zero, [1]);
        var blades = patch.Vertices.ToArray();
        var indices = patch.Indices.ToArray();
        Assert.NotEmpty(blades);
        Assert.True(indices.Max() < blades.Length);
        int roots = blades.Length / GrassPatch.VerticesPerRoot;
        int farStart = roots * GrassPatch.NearIndicesPerRoot;
        Assert.Equal(farStart + (roots * GrassPatch.FarIndicesPerRoot), indices.Length);
        for (int i = 0; i < roots; ++i)
        {
            int near = i * GrassPatch.NearIndicesPerRoot;
            int far = farStart + (i * GrassPatch.FarIndicesPerRoot);
            Assert.Equal(indices[near], indices[far]);
            Assert.Equal(indices[near + 8], indices[far + 2]);
            Assert.Equal(indices[near + 11], indices[far + 5]);
        }

        for (int i = 0; i < blades.Length; i += GrassPatch.VerticesPerRoot)
        {
            var root = (blades[i].Position + blades[i + 1].Position) * 0.5f;
            Assert.InRange(root.Z - (0.25f * root.X), -0.023f, -0.021f);
            Assert.NotEqual(blades[i + 2].Normal, blades[i + 3].Normal);
            Assert.InRange(blades[i + 2].Normal.Length, 0.999f, 1.001f);
            Assert.InRange(blades[i + 3].Normal.Length, 0.999f, 1.001f);
            Assert.True(blades[i + 4].Position.Z > root.Z);
            Assert.True(blades[i + 5].Position.Z > root.Z);
            for (int j = i; j < i + GrassPatch.VerticesPerRoot; ++j)
            {
                var vertex = blades[j];
                Assert.InRange((new Vector3f(vertex.DiffuseU, vertex.DiffuseV, vertex.LightmapU) - root).Length, 0, 0.00001f);
                Assert.Equal(blades[i].LightmapV, vertex.LightmapV);
            }
        }

        patch.Build(ground, Vector3d.Zero, [0]);
        Assert.True(patch.Vertices.IsEmpty);
        patch.Build(Ground(2), Vector3d.Zero, [1]);
        Assert.True(patch.Indices.IsEmpty);
        patch.Build(ground, Vector3d.Zero, [1]);
        Assert.True(patch.Vertices.SequenceEqual(blades));
        Assert.True(patch.Indices.SequenceEqual(indices));
    }

    /// <summary>Short and tall stands occur together. Paths stay short and world cell boundaries are continuous.</summary>
    [Fact]
    public void GrowthVariesAcrossTheMeadow()
    {
        float low = 1, high = 0;
        for (int x = -24; x <= 24; ++x)
        {
            float growth = GrassPatch.Growth(x, -1.5f, 1);
            low = Math.Min(low, growth);
            high = Math.Max(high, growth);
            Assert.InRange(GrassPatch.Growth(x, -1.5f, GrassPatch.Density("Grass path")), 0, 0.4f);
            Assert.InRange(Math.Abs(growth - GrassPatch.Growth(x - 0.001f, -1.5f, 1)), 0, 0.004f);
        }

        Assert.True(low < 0.1f && high > 0.9f);
    }

    /// <summary>Fixed-age contact follows the player through turns and recovers after a stop.</summary>
    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    public void GrassTrailUsesSimulationTime(int rate)
    {
        GrassTrail trail = new();
        var camera = new Vector3d(10000, 20000, 40000);
        for (int i = 0; i <= rate; ++i)
        {
            trail.Sample(camera + (Vector3d.UnitX * (5.0 * i / rate)), camera, i, rate, 1);
        }

        var stop = camera + (Vector3d.UnitX * 5);
        var motion = trail.Sample(stop, camera, rate, rate, 1);
        Assert.Equal(5f, motion.Feet.X);
        Assert.Equal(4.1f, motion.Recent.X, 4);
        Assert.Equal(2.2f, motion.Oldest.X, 4);
        var movedCamera = trail.Sample(stop, camera + Vector3d.UnitY, rate, rate, 1);
        Assert.Equal(motion.Oldest - Vector3f.UnitY, movedCamera.Oldest);
        Assert.Equal(motion.Phase, movedCamera.Phase);
        for (int i = rate + 1; i <= 2 * rate; ++i)
        {
            motion = trail.Sample(stop, camera, i, rate, 1);
        }

        Assert.Equal(motion.Feet, motion.Oldest);
        var warp = trail.Sample(camera, camera, (2 * rate) + 1, rate, 1);
        Assert.Equal(Vector3f.Zero, warp.Oldest);
        Assert.Equal(Vector3f.Zero, warp.Recent);
    }

    /// <summary>Only known grassy detail tiles contribute, in either terrain vertex encoding.</summary>
    [Fact]
    public void GrassReadsMaterialWeights()
    {
        Assert.Equal(0f, GrassPatch.Density("Snow"));
        Assert.Equal(0f, GrassPatch.Density(null));
        Assert.Equal(1f, GrassPatch.Density("Grass B"));
        Assert.Equal(0f, GrassPatch.Weight(new Bgra32(255, 255, 255, 85)));
        Assert.Equal(1f, GrassPatch.Weight(new Bgra32(255, 255, 255, 170)));
        Assert.Equal(0.4f, GrassPatch.Weight(new Bgra32(0, 0, 102, 255)));
    }

    [Fact]
    public void MeadowCoverageFollowsTheScanAndRespectsPackExclusions()
    {
        var grass = GrassProfile.Default;
        Assert.Equal(grass.Weight("Grass path"), grass.ScanWeight("Mossy gravel", "meadow"));
        Assert.Equal(grass.Weight("Mossy gravel"), grass.ScanWeight("Mossy gravel", "gravel"));
        Assert.Equal(0, grass.ScanWeight("Wet mud A", "mud"));
        Assert.Equal(0, grass.ScanWeight(null, "meadow"));
        var disabled = GrassProfile.Read("""{"Short":0.1,"Tall":0.3,"Density":{"Grass path":1,"Mossy gravel":0}}"""u8.ToArray());
        Assert.Equal(0, disabled.ScanWeight("Mossy gravel", "meadow"));
    }

    [Fact]
    public void FullMeadowCoversTheEntireEightMetreLeafWithoutWrappingIndices()
    {
        GrassPatch patch = new();
        patch.Build(Ground(0, 4), Vector3d.Zero, [1]);
        var blades = patch.Vertices;
        int roots = blades.Length / GrassPatch.VerticesPerRoot;
        Assert.InRange(roots, 8400, ushort.MaxValue / GrassPatch.VerticesPerRoot);
        Assert.True(patch.Indices.ToArray().Max() < blades.Length);
        int[] counts = new int[64];
        for (int i = 0; i < blades.Length; i += GrassPatch.VerticesPerRoot)
        {
            int x = Math.Clamp((int)(blades[i].DiffuseU + 4), 0, 7);
            int y = Math.Clamp((int)(blades[i].DiffuseV + 4), 0, 7);
            counts[(y * 8) + x]++;
        }

        Assert.All(counts, n => Assert.True(n > 90));
    }

    private static TerrainChunkGeometry Ground(float slope, float r = 2)
    {
        Vertex3D Corner(float x, float y) => new(new Vector3f(x, y, x * slope), Vector3f.UnitZ, 0, 0,
            colour: new Bgra32(255, 255, 255, 255));
        Vertex3D[] pass = [Corner(-r, -r), Corner(r, -r), Corner(-r, r), Corner(r, r)];
        return new TerrainChunkGeometry([.. pass, .. pass], [0, 1, 2, 2, 1, 3, 4, 5, 6, 6, 5, 7],
            [new(1, 0, 0, 6, true, false), new(1, 0, 6, 6, false, true)]);
    }
}
