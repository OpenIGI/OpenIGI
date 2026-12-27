using System.Buffers.Binary;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Reads metre-independent tree prototypes and batches the placed wood and foliage separately.</summary>
internal static class PackedTree
{
    internal static MeshGeometry[] Place(TreeGeometry.Site[] sites, int variant, ReadOnlyMemory<byte> first,
        ReadOnlyMemory<byte> second)
    {
        List<MeshGeometry> parts = [];
        var wood = new Batch(false);
        var crown = new Batch(true);
        int total = 0;
        for (int i = 0; i < sites.Length; ++i)
        {
            var bytes = (i % 2 == 0 ? first : second).Span;
            if (bytes.Length < 8 || !bytes[..4].SequenceEqual("TRE1"u8))
            {
                throw new InvalidDataException("Unknown tree format.");
            }

            int count = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
            bytes = bytes[8..];
            if (count is < 2 or > 12)
            {
                throw new InvalidDataException("Invalid tree batch count.");
            }

            float angle = (i * 2.4f) + (variant >= 2 ? 2.1f : 0f);
            var (sin, cos) = MathF.SinCos(angle);
            int materials = 0;
            for (int j = 0; j < count; ++j)
            {
                if (bytes.Length < 12)
                {
                    throw new InvalidDataException("Missing tree batch.");
                }

                int material = BinaryPrimitives.ReadInt32LittleEndian(bytes);
                int vertices = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
                int indices = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
                bytes = bytes[12..];
                if (material is < 0 or > 1 || vertices is < 3 or > ushort.MaxValue ||
                    indices is < 3 or > 393216 || indices % 3 != 0 || bytes.Length < (vertices * 16) + (indices * 2) ||
                    total + vertices > 400000)
                {
                    throw new InvalidDataException("Invalid tree batch dimensions.");
                }

                total += vertices;
                materials |= 1 << material;
                var batch = material == 0 ? wood : crown;
                if (batch.Vertices.Count + vertices > ushort.MaxValue)
                {
                    batch.Flush(parts);
                }

                int offset = batch.Vertices.Count;
                var site = sites[i];
                float uvScale = material == 0 ? 1f / 1024 : 1f / 30000;
                for (int k = 0; k < vertices; k++)
                {
                    var p = Rotate(BinaryPrimitives.ReadInt16LittleEndian(bytes),
                        BinaryPrimitives.ReadInt16LittleEndian(bytes[2..]), BinaryPrimitives.ReadInt16LittleEndian(bytes[4..]));
                    var n = Rotate((sbyte)bytes[6], (sbyte)bytes[7], (sbyte)bytes[8]).NormalizedOr(Vector3f.UnitZ);
                    float u = BinaryPrimitives.ReadInt16LittleEndian(bytes[12..]) * uvScale;
                    float v = BinaryPrimitives.ReadInt16LittleEndian(bytes[14..]) * uvScale;
                    batch.Vertices.Add(new Vertex3D(site.Root + (p * (site.Height / 24576f)), n, u, v,
                        colour: new Bgra32(bytes[11], bytes[10], bytes[9], 255)));
                    bytes = bytes[16..];
                }

                for (int k = 0; k < indices; k++)
                {
                    int local = BinaryPrimitives.ReadUInt16LittleEndian(bytes);
                    if (local >= vertices)
                    {
                        throw new InvalidDataException("Tree index outside its batch.");
                    }

                    batch.Indices.Add((ushort)(offset + local));
                    bytes = bytes[2..];
                }
            }

            if (!bytes.IsEmpty || materials != 3)
            {
                throw new InvalidDataException("Incomplete tree or trailing data.");
            }

            Vector3f Rotate(float x, float y, float z) => new((cos * x) - (sin * y), (sin * x) + (cos * y), z);
        }

        wood.Flush(parts);
        crown.Flush(parts);
        return [.. parts];
    }

    private sealed class Batch(bool leaves)
    {
        internal List<Vertex3D> Vertices { get; } = [];
        internal List<ushort> Indices { get; } = [];

        internal void Flush(List<MeshGeometry> parts)
        {
            if (Indices.Count == 0)
            {
                return;
            }

            parts.Add(new MeshGeometry([.. Vertices], [.. Indices],
                [new(0, Indices.Count, leaves ? 1 : 0, -1, Blend: leaves ? SubsetBlend.AlphaTested : SubsetBlend.Opaque)]));
            Vertices.Clear();
            Indices.Clear();
        }
    }
}
