using System.Runtime.InteropServices;
using System.Security.Cryptography;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;

namespace OpenIGI.Presentation.Igi1;

/// <summary>A render-only subdivision of a player mesh, driven by its existing animated vertices.</summary>
internal sealed class PlayerSkin
{
    private readonly record struct Weight(int Source, float Amount);
    private readonly record struct Point(int End, float Relief);
    private readonly record struct Corner(int Point, float U, float V);

    private readonly Point[] _points;
    private readonly Weight[] _weights;
    private readonly Corner[] _corners;
    private readonly Vector3f[] _positions;
    private readonly Vector3f[] _normals;

    private PlayerSkin(Point[] points, Weight[] weights, Corner[] corners, ushort[] indices, MeshSubset[] subsets, int originalCount)
    {
        _points = points;
        _weights = weights;
        _corners = corners;
        _positions = new Vector3f[points.Length];
        _normals = new Vector3f[points.Length];
        Geometry = new MeshGeometry(new Vertex3D[corners.Length + originalCount], indices, subsets);
    }

    internal MeshGeometry Geometry { get; }

    internal static PlayerSkin? Load(ResourceOverrides? layers, string name, MeshGeometry source, IOpenIgiLogger logger)
    {
        if (layers is not { IsActive: true } || !AuthoredSurface.Enabled)
        {
            return null;
        }

        try
        {
            if (AuthoredSurface.TryMaterialFile(layers, $"PlayerModels/{name}.bin", out var data))
            {
                var skin = Read(data.Span, source);
                logger.Information("Player", $"Loaded {name} with {skin.Geometry.TriangleCount} refined triangles.");
                return skin;
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            logger.Warning("Player", $"Skipping player mesh {name}: {ex.Message}");
        }

        return null;
    }

    internal static PlayerSkin Read(ReadOnlySpan<byte> data, MeshGeometry source)
    {
        // A stencil is only valid for the source topology it was made against.
        bool selective = data.StartsWith("PSK2"u8);
        if (data.Length is < 48 or > 8388608 || (!selective && !data[..4].SequenceEqual("PSK1"u8))
            || !data[4..36].SequenceEqual(SHA256.HashData(MemoryMarshal.AsBytes(source.Indices.AsSpan()))))
        {
            throw new InvalidDataException("Player mesh does not match the rig.");
        }

        using var stream = new MemoryStream(data[36..].ToArray(), writable: false);
        using var reader = new BinaryReader(stream);
        int pointCount = reader.ReadInt32();
        int vertexCount = reader.ReadInt32();
        int factor = reader.ReadInt32();
        if (pointCount is < 1 or > 65535 || vertexCount is < 1 or > 65535 || factor is not (4 or 16)
            || source.Indices.Length == 0 || source.Indices.Length > 600000 / factor || source.Indices.Length % 3 != 0)
        {
            throw new InvalidDataException("Invalid subdivision counts.");
        }

        var points = new Point[pointCount];
        List<Weight> weights = [];
        int maxIndex = source.Indices.Max();
        if (selective && (reader.ReadInt32() != source.Subsets.Length || maxIndex >= source.Vertices.Length
            || vertexCount + maxIndex > ushort.MaxValue))
        {
            throw new InvalidDataException("Invalid source geometry for selective subdivision.");
        }
        for (int i = 0; i < points.Length; i++)
        {
            float relief = reader.ReadSingle();
            int count = reader.ReadByte();
            if (!(MathF.Abs(relief) <= .025f) || count is < 1 or > 48)
            {
                throw new InvalidDataException("Invalid player vertex.");
            }

            float total = 0;
            for (int j = 0; j < count; j++)
            {
                int index = reader.ReadUInt16();
                float amount = reader.ReadSingle();
                if (index > maxIndex || index >= source.Vertices.Length || !(amount is >= 0 and <= 1))
                {
                    throw new InvalidDataException("Invalid player vertex contribution.");
                }

                weights.Add(new(index, amount));
                total += amount;
            }

            if (MathF.Abs(total - 1) > .0001f)
            {
                throw new InvalidDataException("Unnormalized player vertex.");
            }

            points[i] = new(weights.Count, relief);
        }

        var corners = new Corner[vertexCount];
        for (int i = 0; i < corners.Length; i++)
        {
            var c = new Corner(reader.ReadUInt16(), reader.ReadSingle(), reader.ReadSingle());
            if (c.Point >= pointCount || !float.IsFinite(c.U) || !float.IsFinite(c.V))
            {
                throw new InvalidDataException("Invalid player UV.");
            }

            corners[i] = c;
        }

        // PSK2 records one multiplier per draw. A multiplier of one keeps the
        // original triangles and the complete animated vertex stream (including normals).
        var subsets = new MeshSubset[source.Subsets.Length];
        int length = 0;
        for (int i = 0; i < subsets.Length; i++)
        {
            MeshSubset s = source.Subsets[i];
            int scale = selective ? reader.ReadByte() : factor;
            if (scale != 1 && scale != factor)
            {
                throw new InvalidDataException("Invalid player subset scale.");
            }

            subsets[i] = s with
            {
                IndexOffset = selective ? length : s.IndexOffset * factor,
                IndexCount = s.IndexCount * scale,
                SkinIndexCount = s.SkinIndexCount * scale,
            };
            length += subsets[i].IndexCount;
        }

        ushort[] indices = new ushort[selective ? length : source.Indices.Length * factor];
        void ReadIndices(Span<ushort> target)
        {
            for (int i = 0; i < target.Length; i++)
            {
                target[i] = reader.ReadUInt16();
                if (target[i] >= vertexCount)
                {
                    throw new InvalidDataException("Invalid player index.");
                }
            }
        }

        if (!selective)
        {
            ReadIndices(indices);
        }
        else
        {
            for (int i = 0; i < subsets.Length; i++)
            {
                MeshSubset s = source.Subsets[i];
                var target = indices.AsSpan(subsets[i].IndexOffset, subsets[i].IndexCount);
                if (subsets[i].IndexCount != s.IndexCount)
                {
                    ReadIndices(target);
                    continue;
                }

                for (int j = 0; j < s.IndexCount; j++)
                {
                    target[j] = (ushort)(vertexCount + source.Indices[s.IndexOffset + j]);
                }
            }
        }

        if (stream.Position != stream.Length)
        {
            throw new InvalidDataException("Unexpected player data.");
        }

        return new PlayerSkin(points, [.. weights], corners, indices, subsets, selective ? maxIndex + 1 : 0);
    }

    internal Vertex3D[] Apply(ReadOnlySpan<Vertex3D> skin)
    {
        int next = 0;
        for (int i = 0; i < _points.Length; i++)
        {
            Vector3f p = default;
            while (next < _points[i].End)
            {
                Weight w = _weights[next++];
                p += skin[w.Source].Position * w.Amount;
            }

            _positions[i] = p;
        }

        // Accumulate in welded space. UV seams stay split, but their normals and
        // motion match even where several bones pull on one finger or shoulder.
        Array.Clear(_normals);
        var indices = Geometry.Indices;
        for (int i = 0; i < indices.Length; i += 3)
        {
            if (indices[i] >= _corners.Length)
            {
                continue;
            }

            int a = _corners[indices[i]].Point;
            int b = _corners[indices[i + 1]].Point;
            int c = _corners[indices[i + 2]].Point;
            Vector3f n = Vector3f.Cross(_positions[b] - _positions[a], _positions[c] - _positions[a]);
            _normals[a] += n;
            _normals[b] += n;
            _normals[c] += n;
        }

        for (int i = 0; i < _points.Length; i++)
        {
            _normals[i] = _normals[i].NormalizedOr(Vector3f.UnitZ);
            _positions[i] += _normals[i] * _points[i].Relief;
        }

        Vertex3D[] result = Geometry.Vertices;
        skin[..(result.Length - _corners.Length)].CopyTo(result.AsSpan(_corners.Length));
        for (int i = 0; i < _corners.Length; i++)
        {
            Corner c = _corners[i];
            result[i] = new Vertex3D(_positions[c.Point], _normals[c.Point], c.U, c.V, 0f, 0f);
        }

        return result;
    }
}
