using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Formats.Tests;

/// <summary>Round-trips <see cref="MefWriter"/> through the readers the game draws and collides with.</summary>
public sealed class MefWriterTests
{
    [Theory]
    [InlineData(MefMeshFormat.Diffuse)]
    [InlineData(MefMeshFormat.Lightmapped)]
    public void A_written_model_reads_back_with_its_vertices_and_runs(MefMeshFormat format)
    {
        MefModelSource source = Box(format, collision: true);

        MefModel model = MefModel.Read(MefWriter.Write(source));

        Assert.Equal(format, model.Format);
        Assert.Equal(source.Vertices.Count, model.Vertices.Length);
        for (int i = 0; i < source.Vertices.Count; i++)
        {
            Assert.Equal(source.Vertices[i].Position, model.Vertices[i].Position);
            Assert.Equal(source.Vertices[i].Normal, model.Vertices[i].Normal);
            Assert.Equal(source.Vertices[i].DiffuseU, model.Vertices[i].DiffuseU);
            Assert.Equal(source.Vertices[i].DiffuseV, model.Vertices[i].DiffuseV);
            if (format == MefMeshFormat.Lightmapped)
            {
                Assert.Equal(source.Vertices[i].LightmapU, model.Vertices[i].LightmapU);
            }
        }

        Assert.Equal(source.Runs.Count, model.DrawRecords.Count);
        for (int i = 0; i < source.Runs.Count; i++)
        {
            MefDrawRun run = source.Runs[i];
            MefDrawRecord record = model.DrawRecords[i];
            Assert.Equal(run.MaterialSlot, record.MaterialSlot);
            Assert.Equal(run.BaseVertex, record.BaseVertex);
            Assert.Equal(run.Indices.ToArray(), record.Indices.ToArray());
            Assert.Equal(run.IsTransparent, record.IsTransparent);
        }

        Assert.Equal(12, model.TriangleCount);
        Assert.Equal(format == MefMeshFormat.Lightmapped ? 1 : 0, model.LightmapPages.Count);
    }

    [Fact]
    public void A_transparent_additive_run_keeps_its_blend()
    {
        MefModelSource box = Box(MefMeshFormat.Diffuse, collision: false);
        MefModelSource source = new()
        {
            Format = box.Format,
            Vertices = box.Vertices,
            Runs = [box.Runs[0] with { IsTransparent = true, IsAdditive = true }, box.Runs[1]],
        };

        MefModel model = MefModel.Read(MefWriter.Write(source));

        Assert.True(model.DrawRecords[0].IsTransparent);
        Assert.True(model.DrawRecords[0].IsAdditive);
        Assert.False(model.DrawRecords[1].IsTransparent);
    }

    [Fact]
    public void A_model_without_collision_writes_no_collision_chunk()
    {
        byte[] bytes = MefWriter.Write(Box(MefMeshFormat.Diffuse, collision: false));

        Assert.False(MefCollisionMesh.TryRead(IlffContainer.Read(bytes), out _));
    }

    [Fact]
    public void Both_collision_levels_read_back_with_their_faces_and_materials()
    {
        MefModelSource source = Box(MefMeshFormat.Diffuse, collision: true);
        IlffContainer container = IlffContainer.Read(MefWriter.Write(source));

        Assert.True(MefCollisionMesh.TryRead(container, 0, out MefCollisionMesh? solid));
        Assert.True(MefCollisionMesh.TryRead(container, 1, out MefCollisionMesh? bodies));

        AssertSameFaces(source.Collision!, solid!);
        AssertSameFaces(source.PlayerCollision!, bodies!);
        Assert.Equal([3, 14], solid!.Faces.ToArray().Select(f => solid.GlobalMaterial(f.Material)).Distinct().Order());
        Assert.False(solid.IsPortal(0));
    }

    [Fact]
    public void The_mesh_header_says_how_far_the_model_reaches()
    {
        MefModel model = MefModel.Read(MefWriter.Write(Box(MefMeshFormat.Diffuse, collision: true)));

        // The box's farthest corner is (2048, 2048, 4096) from its origin.
        float reach = new Vector3f(2048, 2048, 4096).Length;
        Assert.Equal(reach, model.NativeMarkerBound, 3);
        Assert.True(model.RenderSphereRadius >= new Vector3f(2048, 2048, 2048).Length - 1);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(1000)]
    public void The_sphere_tree_is_retail_shaped_and_bounds_every_face(int faces)
    {
        MefCollisionLevel level = Strip(faces);

        (MefCollisionTriangle[] ordered, MefCollisionSphere[] spheres) = MefCollisionTree.Build(level);

        Assert.Equal((2 * faces) - 1, spheres.Length);
        Assert.Equal(faces, ordered.Length);
        int[] owners = new int[faces];
        Walk(0, []);
        Assert.All(owners, count => Assert.Equal(1, count));

        void Walk(int node, List<int> ancestors)
        {
            MefCollisionSphere sphere = spheres[node];
            int first = sphere.Field4 & 0xFFFF;
            int count = (sphere.Field4 >> 16) & 0xFFFF;
            List<int> chain = [.. ancestors, node];
            for (int f = first; count > 0 && f < first + count; f++)
            {
                owners[f]++;
                foreach (int held in chain)
                {
                    foreach (int v in new[] { ordered[f].I0, ordered[f].I1, ordered[f].I2 })
                    {
                        Assert.True(Vector3f.Distance(spheres[held].Centre, level.Vertices[v]) <= spheres[held].Radius + 1e-2f);
                    }
                }
            }

            for (int child = sphere.Field5 & 0xFFFF; child != 0; child = (spheres[child].Field5 >> 16) & 0xFFFF)
            {
                Walk(child, chain);
            }
        }
    }

    [Fact]
    public void The_same_model_writes_the_same_bytes()
    {
        Assert.Equal(MefWriter.Write(Box(MefMeshFormat.Lightmapped, true)), MefWriter.Write(Box(MefMeshFormat.Lightmapped, true)));
    }

    [Fact]
    public void A_run_index_past_its_vertices_is_refused()
    {
        MefModelSource box = Box(MefMeshFormat.Diffuse, collision: false);
        MefModelSource broken = new()
        {
            Format = box.Format,
            Vertices = box.Vertices,
            Runs = [box.Runs[0] with { Indices = new ushort[] { 0, 1, 99 } }],
        };

        Assert.Throws<ArgumentException>(() => MefWriter.Write(broken));
    }

    /// <summary>
    /// Every retail static level model the writer can express (no portals, bones, attachments or magic vertices) is written
    /// again from what the reader made of it, and must read back the same: proof that the writer covers what the game ships.
    /// </summary>
    [RequiresGameDataFact]
    public void Every_plain_retail_level_model_writes_back_the_same_geometry()
    {
        int checkedModels = 0;
        foreach (string archive in GameData.EnumerateFiles("*.res").Where(static p => p.Replace('\\', '/').Contains("/models/", StringComparison.OrdinalIgnoreCase)))
        {
            foreach (IresEntry entry in IresArchive.Read(File.ReadAllBytes(archive)).Entries)
            {
                if (!IlffContainer.IsIlff(entry.Data.Span))
                {
                    continue;
                }

                MefModel original = MefModel.Read(entry.Data);
                if (original.Format == MefMeshFormat.Skinned || original.IsSector || original.Attachments.Count > 0 || original.MagicVertexCount > 0)
                {
                    continue;
                }

                MefModelSource source = Rewritten(original);
                MefModel written = MefModel.Read(MefWriter.Write(source));
                Assert.Equal(original.Vertices.ToArray(), written.Vertices.ToArray());
                Assert.Equal(original.TriangleCount, written.TriangleCount);
                Assert.Equal(original.Triangles(), written.Triangles());
                Assert.Equal(original.DrawRecords.Select(static r => r.MaterialSlot), written.DrawRecords.Select(static r => r.MaterialSlot));
                Assert.Equal(original.DrawRecords.Select(static r => r.IsTransparent), written.DrawRecords.Select(static r => r.IsTransparent));
                for (int level = 0; level < MefCollisionMesh.MeshLevels; level++)
                {
                    bool had = MefCollisionMesh.TryRead(original.Container, level, out MefCollisionMesh? before);
                    Assert.Equal(had, MefCollisionMesh.TryRead(written.Container, level, out MefCollisionMesh? after));
                    if (had)
                    {
                        Assert.Equal(Faces(before!), Faces(after!));
                    }
                }

                checkedModels++;
            }
        }

        Assert.True(checkedModels > 3000, $"expected the retail corpus, rewrote {checkedModels}");
    }

    private static MefModelSource Rewritten(MefModel model) => new()
    {
        Format = model.Format,
        Vertices = model.Vertices.ToArray(),
        LightmapPages = model.LightmapPages,
        Runs = [.. model.DrawRecords.Select(r => new MefDrawRun(
            r.MaterialSlot,
            r.BaseVertex,
            r.VertexSpan > 0 ? r.VertexSpan : model.Vertices.Length - r.BaseVertex,
            r.Indices,
            r.IsTransparent,
            r.IsAdditive,
            r.LightmapPage))],
        Collision = Level(model, 0),
        PlayerCollision = Level(model, 1) ?? new MefCollisionLevel([], [], []),
    };

    private static MefCollisionLevel? Level(MefModel model, int index)
    {
        if (!MefCollisionMesh.TryRead(model.Container, index, out MefCollisionMesh? mesh) || mesh is null)
        {
            return null;
        }

        return new MefCollisionLevel(
            mesh.Vertices,
            [.. mesh.Faces.ToArray().Select(static f => new MefCollisionTriangle(f.I0, f.I1, f.I2, f.Material))],
            [.. Enumerable.Range(0, mesh.Materials).Select(mesh.MaterialRow)]);
    }

    // A level's faces as positions and game materials, order-free: the tree decides the order.
    private static List<string> Faces(MefCollisionMesh mesh) =>
        [.. mesh.Faces.ToArray()
            .Select(f => $"{mesh.Vertices[f.I0]}|{mesh.Vertices[f.I1]}|{mesh.Vertices[f.I2]}|{mesh.MaterialRow(f.Material)}|{mesh.IsPortal(f.Material)}")
            .Order(StringComparer.Ordinal)];

    private static void AssertSameFaces(MefCollisionLevel source, MefCollisionMesh mesh)
    {
        List<string> expected = [.. source.Triangles
            .Select(t => $"{source.Vertices[t.I0]}|{source.Vertices[t.I1]}|{source.Vertices[t.I2]}|{source.MaterialRows[t.Material]}")
            .Order(StringComparer.Ordinal)];
        List<string> actual = [.. mesh.Faces.ToArray()
            .Select(f => $"{mesh.Vertices[f.I0]}|{mesh.Vertices[f.I1]}|{mesh.Vertices[f.I2]}|{mesh.MaterialRow(f.Material)}")
            .Order(StringComparer.Ordinal)];
        Assert.Equal(expected, actual);
        Assert.True(mesh.SphereCountIsBinaryTree);
    }

    // A 4096-unit box standing on its origin: two runs (walls, roof+floor), collision of its own faces.
    private static MefModelSource Box(MefMeshFormat format, bool collision)
    {
        Vector3f[] corners =
        [
            new(-2048, -2048, 0), new(2048, -2048, 0), new(2048, 2048, 0), new(-2048, 2048, 0),
            new(-2048, -2048, 4096), new(2048, -2048, 4096), new(2048, 2048, 4096), new(-2048, 2048, 4096),
        ];
        int[][] quads = [[0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7], [3, 2, 1, 0], [4, 5, 6, 7]];
        List<MefVertex> vertices = [];
        List<ushort> walls = [];
        List<ushort> caps = [];
        for (int q = 0; q < quads.Length; q++)
        {
            Vector3f a = corners[quads[q][0]], b = corners[quads[q][1]], c = corners[quads[q][2]];
            Vector3f normal = Vector3f.Cross(b - a, c - a).Normalized();
            List<ushort> target = q < 4 ? walls : caps;
            int start = q < 4 ? q * 4 : (q - 4) * 4;
            for (int k = 0; k < 4; k++)
            {
                vertices.Add(new MefVertex(corners[quads[q][k]], normal, k is 1 or 2 ? 1 : 0, k >= 2 ? 1 : 0, 0.25f * k, 0.5f));
            }

            target.AddRange([(ushort)start, (ushort)(start + 1), (ushort)(start + 2), (ushort)start, (ushort)(start + 2), (ushort)(start + 3)]);
        }

        MefCollisionLevel? level = null;
        MefCollisionLevel? player = null;
        if (collision)
        {
            List<MefCollisionTriangle> triangles = [];
            for (int q = 0; q < quads.Length; q++)
            {
                triangles.Add(new(quads[q][0], quads[q][1], quads[q][2], q == 5 ? 1 : 0));
                triangles.Add(new(quads[q][0], quads[q][2], quads[q][3], q == 5 ? 1 : 0));
            }

            level = new MefCollisionLevel(corners, triangles, [3, 14]);
            player = new MefCollisionLevel(corners, [.. triangles.Take(8).Select(static t => t with { Material = 0 })], [3]);
        }

        return new MefModelSource
        {
            Format = format,
            Vertices = vertices,
            Runs = [new MefDrawRun(0, 0, 16, walls.ToArray()), new MefDrawRun(1, 16, 8, caps.ToArray(), LightmapPage: 0)],
            LightmapPages = format == MefMeshFormat.Lightmapped ? [new MefLightmapPage(32, 32)] : [],
            Collision = level,
            PlayerCollision = player,
        };
    }

    // A row of triangles, each a metre on from the last.
    private static MefCollisionLevel Strip(int faces)
    {
        List<Vector3f> vertices = [];
        List<MefCollisionTriangle> triangles = [];
        for (int i = 0; i < faces; i++)
        {
            float x = i * 4096f;
            vertices.AddRange([new(x, 0, 0), new(x + 4096, 0, 0), new(x, 4096, (i % 3) * 1000f)]);
            triangles.Add(new(3 * i, (3 * i) + 1, (3 * i) + 2, 0));
        }

        return new MefCollisionLevel(vertices, triangles, [1]);
    }
}
