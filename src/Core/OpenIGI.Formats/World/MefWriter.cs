using System.Buffers.Binary;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ilff;

namespace OpenIGI.Formats.World;

/// <summary>Writes a new static Project I.G.I. model: the <c>.mef</c> container <see cref="MefModel"/> reads.</summary>
/// <remarks>
/// <para>
/// The chunks come in the order and at the alignment every retail level model uses: <c>HSEM ATTA XTVM TROP XVTP CFTP D3DR
/// DNER XTRV [PMTL] [HSMC XTVC ECFC TAMC HPSC XTVC ECFC TAMC HPSC]</c>, all aligned to four, the empty ones kept.
/// </para>
/// <para>
/// The mesh header's fields, as measured on retail models: the version at 0; a build stamp at 4..0x1C (written as nought, so
/// a model always writes the same bytes); the format at 0x20; the render sphere at 0x30 and the collision sphere at 0x40 and
/// 0x50; the triangle and vertex counts at 0x60 and 0x64; the render chunks' bytes at 0x68; level zero's face and vertex
/// counts at 0x6C and 0x70 and every collision chunk's bytes at 0x74; and at 0x78 the farthest vertex from the model's
/// origin, which the original measures a placed model's reach by (<c>0x4D0950</c>).
/// </para>
/// <para>
/// Level one is the collision bodies move against and level zero the one rounds meet (see <c>ObjectCollisionIndexBuilder</c>).
/// A model with none writes no collision chunk at all, as a retail low level of detail does.
/// </para>
/// </remarks>
public static class MefWriter
{
    private const int Align = 4;
    private const int RenderHeaderTag = 4;

    /// <summary>Writes a model.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The <c>.mef</c> bytes.</returns>
    /// <exception cref="ArgumentException">The model breaks a limit of the format.</exception>
    public static byte[] Write(MefModelSource model)
    {
        ArgumentNullException.ThrowIfNull(model);
        Validate(model);

        bool lightmapped = model.Format == MefMeshFormat.Lightmapped;
        int triangles = model.Runs.Sum(static r => r.Indices.Length / 3);
        byte[] render = RenderHeader(model, triangles);
        byte[] records = DrawRecords(model);
        byte[] vertices = Vertices(model);
        List<IlffContainerWriter.Chunk> collision = CollisionChunks(model, out int faces0, out int vertices0, out MefCollisionSphere? root);

        (Vector3f renderCentre, float renderRadius) = Sphere(model.Vertices.Select(static v => v.Position));
        (Vector3f collisionCentre, float collisionRadius) = root is { } r ? (r.Centre, r.Radius) : (renderCentre, renderRadius);
        float reach = model.Vertices.Count == 0 ? 0f : model.Vertices.Max(static v => v.Position.Length);

        byte[] mesh = new byte[MefModel.MeshHeaderSize];
        Span<byte> m = mesh;
        BinaryPrimitives.WriteSingleLittleEndian(m, MefModel.SupportedVersion);
        BinaryPrimitives.WriteUInt32LittleEndian(m[0x20..], (uint)model.Format);
        WriteSphere(m[0x30..], renderCentre, renderRadius);
        WriteSphere(m[0x40..], collisionCentre, collisionRadius);
        WriteSphere(m[0x50..], collisionCentre, collisionRadius);
        BinaryPrimitives.WriteInt32LittleEndian(m[0x60..], triangles);
        BinaryPrimitives.WriteInt32LittleEndian(m[0x64..], model.Vertices.Count);
        BinaryPrimitives.WriteInt32LittleEndian(m[0x68..], render.Length + records.Length + vertices.Length);
        BinaryPrimitives.WriteInt32LittleEndian(m[0x6C..], faces0);
        BinaryPrimitives.WriteInt32LittleEndian(m[0x70..], vertices0);
        BinaryPrimitives.WriteInt32LittleEndian(m[0x74..], collision.Sum(static c => c.Payload.Length));
        BinaryPrimitives.WriteSingleLittleEndian(m[0x78..], reach);

        List<IlffContainerWriter.Chunk> chunks =
        [
            new(MefTags.Mesh, Align, mesh),
            new(MefTags.Attachments, Align, ReadOnlyMemory<byte>.Empty),
            new(MefTags.LegacyVertices, Align, ReadOnlyMemory<byte>.Empty),
            new(MefTags.Portals, Align, ReadOnlyMemory<byte>.Empty),
            new(MefTags.PortalVertices, Align, ReadOnlyMemory<byte>.Empty),
            new(MefTags.PortalFaces, Align, ReadOnlyMemory<byte>.Empty),
            new(MefTags.RenderHeader, Align, render),
            new(MefTags.DrawRecords, Align, records),
            new(MefTags.Vertices, Align, vertices),
        ];

        if (lightmapped)
        {
            chunks.Add(new(MefTags.LightmapPages, Align, LightmapPages(model)));
        }

        chunks.AddRange(collision);
        return IlffContainerWriter.Write(IlffTags.Ocem, chunks, Align);
    }

    private static void Validate(MefModelSource model)
    {
        if (model.Format is not (MefMeshFormat.Diffuse or MefMeshFormat.Lightmapped))
        {
            throw new ArgumentException($"Only static models are written; format {model.Format} is not one.", nameof(model));
        }

        if (model.Vertices.Count > MefModelSource.MaxVertices)
        {
            throw new ArgumentException($"A model holds at most {MefModelSource.MaxVertices} vertices; this one has {model.Vertices.Count}.", nameof(model));
        }

        if (model.Format == MefMeshFormat.Diffuse && model.LightmapPages.Count > 0)
        {
            throw new ArgumentException("A diffuse model carries no lightmap page.", nameof(model));
        }

        foreach (MefDrawRun run in model.Runs)
        {
            if (run.Indices.Length % 3 != 0 || run.Indices.Length > ushort.MaxValue)
            {
                throw new ArgumentException($"A run's indices must be whole triangles, at most {ushort.MaxValue}; one has {run.Indices.Length}.", nameof(model));
            }

            if (run.BaseVertex < 0 || run.VertexCount < 0 || run.BaseVertex + run.VertexCount > model.Vertices.Count
                || run.BaseVertex > ushort.MaxValue || run.VertexCount > ushort.MaxValue)
            {
                throw new ArgumentException($"A run's vertices {run.BaseVertex}+{run.VertexCount} pass the model's {model.Vertices.Count}.", nameof(model));
            }

            foreach (ushort index in run.Indices.Span)
            {
                if (index >= run.VertexCount)
                {
                    throw new ArgumentException($"A run's index {index} passes its {run.VertexCount} vertices.", nameof(model));
                }
            }

            if (run.LightmapPage != 0 && run.LightmapPage >= model.LightmapPages.Count)
            {
                throw new ArgumentException($"A run samples lightmap page {run.LightmapPage} of {model.LightmapPages.Count}.", nameof(model));
            }
        }

        ValidateLevel(model.Collision);
        ValidateLevel(model.PlayerCollision);
    }

    private static void ValidateLevel(MefCollisionLevel? level)
    {
        if (level is null || level.IsEmpty)
        {
            return;
        }

        if (level.Vertices.Count > MefCollisionLevel.MaxVertices || level.Triangles.Count > MefCollisionLevel.MaxTriangles)
        {
            throw new ArgumentException(
                $"A collision level holds at most {MefCollisionLevel.MaxVertices} vertices and {MefCollisionLevel.MaxTriangles} faces; "
                + $"this one has {level.Vertices.Count} and {level.Triangles.Count}.");
        }

        foreach (MefCollisionTriangle t in level.Triangles)
        {
            if ((uint)t.I0 >= (uint)level.Vertices.Count || (uint)t.I1 >= (uint)level.Vertices.Count
                || (uint)t.I2 >= (uint)level.Vertices.Count || (uint)t.Material >= (uint)level.MaterialRows.Count)
            {
                throw new ArgumentException("A collision face names a vertex or a material its level does not have.");
            }
        }
    }

    private static byte[] RenderHeader(MefModelSource model, int triangles)
    {
        if (!AssetFormatProfile.Igi1.TryGetRenderHeader((uint)model.Format, out MeshRenderHeaderLayout layout))
        {
            throw new ArgumentException($"Project I.G.I. has no render header for format {model.Format}.", nameof(model));
        }

        // Diffuse: {4, triangles, runs, vertices}; lightmapped: {4, pages, triangles, runs, vertices}, the rest the original's
        // binding block, nought on disk.
        byte[] header = new byte[layout.Size];
        Span<byte> h = header;
        BinaryPrimitives.WriteInt32LittleEndian(h, RenderHeaderTag);
        if (model.Format == MefMeshFormat.Lightmapped)
        {
            BinaryPrimitives.WriteInt32LittleEndian(h[4..], model.LightmapPages.Count);
        }

        BinaryPrimitives.WriteInt32LittleEndian(h[(layout.SubMeshOffset - 4)..], triangles);
        BinaryPrimitives.WriteInt32LittleEndian(h[layout.SubMeshOffset..], model.Runs.Count);
        BinaryPrimitives.WriteInt32LittleEndian(h[layout.VertexOffset..], model.Vertices.Count);
        return header;
    }

    private static byte[] DrawRecords(MefModelSource model)
    {
        bool lightmapped = model.Format == MefMeshFormat.Lightmapped;
        int headerSize = MefDrawRecord.HeaderSizeOf(model.Format);
        byte[] bytes = new byte[model.Runs.Sum(r => headerSize + (r.Indices.Length * 2))];
        Span<byte> span = bytes;
        int offset = 0;
        foreach (MefDrawRun run in model.Runs)
        {
            Span<byte> h = span[offset..];
            (Vector3f centre, _) = Sphere(RunPositions(model, run));
            BinaryPrimitives.WriteSingleLittleEndian(h, centre.X);
            BinaryPrimitives.WriteSingleLittleEndian(h[4..], centre.Y);
            BinaryPrimitives.WriteSingleLittleEndian(h[8..], centre.Z);
            BinaryPrimitives.WriteUInt16LittleEndian(h[12..], (ushort)run.Indices.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(h[14..], 0xFFFF);
            BinaryPrimitives.WriteUInt16LittleEndian(h[16..], (ushort)run.MaterialSlot);
            if (lightmapped)
            {
                // {page, base, span, sorted word, -, flags byte}
                BinaryPrimitives.WriteUInt16LittleEndian(h[18..], (ushort)run.LightmapPage);
                BinaryPrimitives.WriteUInt16LittleEndian(h[20..], (ushort)run.BaseVertex);
                BinaryPrimitives.WriteUInt16LittleEndian(h[22..], (ushort)run.VertexCount);
                BinaryPrimitives.WriteUInt16LittleEndian(h[24..], run.IsTransparent ? (ushort)1 : (ushort)0);
                h[28] = run.IsTransparent && run.IsAdditive ? (byte)1 : (byte)0;
            }
            else
            {
                // {base, vertex count, sorted word, flags byte}
                BinaryPrimitives.WriteUInt16LittleEndian(h[18..], (ushort)run.BaseVertex);
                BinaryPrimitives.WriteUInt16LittleEndian(h[20..], (ushort)run.VertexCount);
                BinaryPrimitives.WriteUInt16LittleEndian(h[22..], run.IsTransparent ? (ushort)1 : (ushort)0);
                h[24] = run.IsTransparent && run.IsAdditive ? (byte)1 : (byte)0;
            }

            offset += headerSize;
            foreach (ushort index in run.Indices.Span)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(span[offset..], index);
                offset += 2;
            }
        }

        return bytes;
    }

    private static IEnumerable<Vector3f> RunPositions(MefModelSource model, MefDrawRun run)
    {
        for (int i = 0; i < run.VertexCount; i++)
        {
            yield return model.Vertices[run.BaseVertex + i].Position;
        }
    }

    private static byte[] Vertices(MefModelSource model)
    {
        if (!AssetFormatProfile.Igi1.TryGetVertexLayout((uint)model.Format, out MeshVertexLayout layout))
        {
            throw new ArgumentException($"Project I.G.I. has no vertex layout for format {model.Format}.", nameof(model));
        }

        byte[] bytes = new byte[layout.Stride * model.Vertices.Count];
        Span<byte> span = bytes;
        for (int i = 0; i < model.Vertices.Count; i++)
        {
            MefVertex v = model.Vertices[i];
            Span<byte> row = span.Slice(i * layout.Stride, layout.Stride);
            WriteVector(row, v.Position);
            WriteVector(row[layout.NormalOffset..], v.Normal);
            BinaryPrimitives.WriteSingleLittleEndian(row[layout.DiffuseUvOffset..], v.DiffuseU);
            BinaryPrimitives.WriteSingleLittleEndian(row[(layout.DiffuseUvOffset + 4)..], v.DiffuseV);
            if (layout.LightmapUvOffset >= 0)
            {
                BinaryPrimitives.WriteSingleLittleEndian(row[layout.LightmapUvOffset..], v.LightmapU);
                BinaryPrimitives.WriteSingleLittleEndian(row[(layout.LightmapUvOffset + 4)..], v.LightmapV);
            }
        }

        return bytes;
    }

    private static byte[] LightmapPages(MefModelSource model)
    {
        byte[] bytes = new byte[model.LightmapPages.Count * MefLightmapPage.Stride];
        for (int i = 0; i < model.LightmapPages.Count; i++)
        {
            Span<byte> entry = bytes.AsSpan(i * MefLightmapPage.Stride);
            BinaryPrimitives.WriteUInt16LittleEndian(entry, (ushort)model.LightmapPages[i].Width);
            BinaryPrimitives.WriteUInt16LittleEndian(entry[2..], (ushort)model.LightmapPages[i].Height);
        }

        return bytes;
    }

    private static List<IlffContainerWriter.Chunk> CollisionChunks(
        MefModelSource model,
        out int faces0,
        out int vertices0,
        out MefCollisionSphere? root)
    {
        faces0 = 0;
        vertices0 = 0;
        root = null;
        MefCollisionLevel? solid = model.Collision is { IsEmpty: false } c ? c : null;
        MefCollisionLevel? bodies = model.PlayerCollision is { } p ? (p.IsEmpty ? null : p) : solid;
        if (solid is null && bodies is null)
        {
            return [];
        }

        byte[] header = new byte[MefCollisionMesh.HeaderSize];
        List<IlffContainerWriter.Chunk> chunks = [new(MefTags.CollisionMesh, Align, header)];
        MefCollisionLevel?[] levels = [solid, bodies];
        for (int i = 0; i < levels.Length; i++)
        {
            (byte[] vertices, byte[] faces, byte[] materials, byte[] spheres, MefCollisionSphere? top, int vertexCount, int faceCount,
                int materialCount, int sphereCount) = Level(levels[i]);
            Span<byte> h = header.AsSpan(i * MefCollisionMesh.MeshHeaderSize);
            BinaryPrimitives.WriteInt32LittleEndian(h, faceCount);
            BinaryPrimitives.WriteInt32LittleEndian(h[4..], vertexCount);
            BinaryPrimitives.WriteInt32LittleEndian(h[8..], materialCount);
            BinaryPrimitives.WriteInt32LittleEndian(h[12..], sphereCount);
            chunks.Add(new(MefTags.CollisionVertices, Align, vertices));
            chunks.Add(new(MefTags.CollisionFaces, Align, faces));
            chunks.Add(new(MefTags.CollisionMaterials, Align, materials));
            chunks.Add(new(MefTags.CollisionSpheres, Align, spheres));
            if (i == 0)
            {
                faces0 = faceCount;
                vertices0 = vertexCount;
                root = top;
            }
        }

        return chunks;
    }

    private static (byte[] Vertices, byte[] Faces, byte[] Materials, byte[] Spheres, MefCollisionSphere? Root, int VertexCount,
        int FaceCount, int MaterialCount, int SphereCount) Level(MefCollisionLevel? level)
    {
        if (level is null || level.IsEmpty)
        {
            return ([], [], [], [], null, 0, 0, 0, 0);
        }

        (MefCollisionTriangle[] faces, MefCollisionSphere[] spheres) = MefCollisionTree.Build(level);

        byte[] vertexBytes = new byte[level.Vertices.Count * MefCollisionMesh.VertexStride];
        for (int i = 0; i < level.Vertices.Count; i++)
        {
            WriteVector(vertexBytes.AsSpan(i * MefCollisionMesh.VertexStride), level.Vertices[i]);
        }

        byte[] faceBytes = new byte[faces.Length * MefCollisionMesh.FaceStride];
        for (int i = 0; i < faces.Length; i++)
        {
            Span<byte> row = faceBytes.AsSpan(i * MefCollisionMesh.FaceStride);
            BinaryPrimitives.WriteUInt16LittleEndian(row, (ushort)faces[i].I0);
            BinaryPrimitives.WriteUInt16LittleEndian(row[2..], (ushort)faces[i].I1);
            BinaryPrimitives.WriteUInt16LittleEndian(row[4..], (ushort)faces[i].I2);
            BinaryPrimitives.WriteUInt16LittleEndian(row[6..], (ushort)faces[i].Material);
        }

        // {f32, iPortal, row index, game material, -}, as retail rows read.
        byte[] materialBytes = new byte[level.MaterialRows.Count * MefCollisionMesh.MaterialStride];
        for (int i = 0; i < level.MaterialRows.Count; i++)
        {
            Span<byte> row = materialBytes.AsSpan(i * MefCollisionMesh.MaterialStride);
            BinaryPrimitives.WriteUInt16LittleEndian(row[MefCollisionMesh.MaterialPortalOffset..], MefCollisionMesh.NotAPortal);
            BinaryPrimitives.WriteUInt16LittleEndian(row[6..], (ushort)i);
            BinaryPrimitives.WriteUInt16LittleEndian(row[MefCollisionMesh.MaterialGlobalOffset..], (ushort)level.MaterialRows[i]);
        }

        byte[] sphereBytes = new byte[spheres.Length * MefCollisionMesh.SphereStride];
        for (int i = 0; i < spheres.Length; i++)
        {
            Span<byte> row = sphereBytes.AsSpan(i * MefCollisionMesh.SphereStride);
            WriteSphere(row, spheres[i].Centre, spheres[i].Radius);
            BinaryPrimitives.WriteInt32LittleEndian(row[16..], spheres[i].Field4);
            BinaryPrimitives.WriteInt32LittleEndian(row[20..], spheres[i].Field5);
        }

        return (vertexBytes, faceBytes, materialBytes, sphereBytes, spheres[0], level.Vertices.Count, faces.Length,
            level.MaterialRows.Count, spheres.Length);
    }

    private static (Vector3f Centre, float Radius) Sphere(IEnumerable<Vector3f> points)
    {
        Vector3f min = new(float.MaxValue);
        Vector3f max = new(float.MinValue);
        List<Vector3f> all = [.. points];
        if (all.Count == 0)
        {
            return (Vector3f.Zero, 0f);
        }

        foreach (Vector3f v in all)
        {
            min = new Vector3f(MathF.Min(min.X, v.X), MathF.Min(min.Y, v.Y), MathF.Min(min.Z, v.Z));
            max = new Vector3f(MathF.Max(max.X, v.X), MathF.Max(max.Y, v.Y), MathF.Max(max.Z, v.Z));
        }

        Vector3f centre = (min + max) * 0.5f;
        return (centre, all.Max(v => Vector3f.Distance(centre, v)));
    }

    private static void WriteSphere(Span<byte> span, Vector3f centre, float radius)
    {
        WriteVector(span, centre);
        BinaryPrimitives.WriteSingleLittleEndian(span[12..], radius);
    }

    private static void WriteVector(Span<byte> span, Vector3f v)
    {
        BinaryPrimitives.WriteSingleLittleEndian(span, v.X);
        BinaryPrimitives.WriteSingleLittleEndian(span[4..], v.Y);
        BinaryPrimitives.WriteSingleLittleEndian(span[8..], v.Z);
    }
}
