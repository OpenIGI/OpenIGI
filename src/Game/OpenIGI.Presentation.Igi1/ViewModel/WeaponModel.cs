using System.Text;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>An optional first-person replacement. Each rigid part stays in its own attachment frame.</summary>
internal sealed class WeaponModel(IGraphicsDevice device, MaterialDetailPack maps, TextureHandle texture) : IDisposable
{
    private readonly Dictionary<string, (MeshHandle Mesh, int Count)> _parts = new(StringComparer.OrdinalIgnoreCase);
    internal MinimiBelt? Belt { get; private set; }

    internal static WeaponModel? Load(ResourceOverrides layers, string name, IGraphicsDevice device,
        MaterialDetailPack maps, HashSet<string> expected)
    {
        string prefix = $"ViewModels/{name}/";
        if (!AuthoredSurface.TryMaterialFile(layers, prefix + "model.bin", out var data))
        {
            return null;
        }

        if (data.Length is < 48 or > 16 * 1024 * 1024)
        {
            throw new InvalidDataException("Invalid view-model size.");
        }

        using var stream = new MemoryStream(data.ToArray(), writable: false);
        using var reader = new BinaryReader(stream);
        int width = reader.ReadInt32();
        int height = reader.ReadInt32();
        string digest = Convert.ToHexString(reader.ReadBytes(32));
        var meshes = ReadParts(reader, expected);
        var surface = AuthoredSurface.ReadBlocks(layers, prefix + "surface.tex", digest, width, height);
        TextureHandle atlas = surface.Upload(device, maps, TextureAddressMode.Clamp);
        if (!atlas.IsValid)
        {
            return null;
        }

        var model = new WeaponModel(device, maps, atlas);
        try
        {
            if (meshes.TryGetValue(MinimiBelt.Body, out var body) && meshes.TryGetValue(MinimiBelt.Box, out var box)
                && AuthoredSurface.TryMaterialFile(layers, prefix + "belt.bin", out var belt)
                && BeltRanges.Read(belt.Span, data.Span[40..], body.Indices.Length, box.Indices.Length) is { } ranges)
            {
                model.Belt = new MinimiBelt(ranges);
            }

            foreach (var (key, geometry) in meshes)
            {
                MeshHandle handle = device.CreateMesh(geometry.Vertices, geometry.Indices);
                if (!handle.IsValid)
                {
                    throw new InvalidDataException("Invalid view-model mesh handle.");
                }

                model._parts.Add(key, (handle, geometry.Indices.Length));
            }

            return model;
        }
        catch
        {
            model.Dispose();
            throw;
        }
    }

    // OVM1 stores one shared atlas, named local-space parts, eight floats per vertex
    // (position, unit normal and UV), then a 16-bit triangle list for each part.
    internal static Dictionary<string, MeshGeometry> ReadParts(BinaryReader reader, HashSet<string> expected)
    {
        if (!reader.ReadBytes(4).AsSpan().SequenceEqual("OVM1"u8) || reader.ReadInt32() != expected.Count)
        {
            throw new InvalidDataException("Incompatible view-model attachment tree.");
        }

        var meshes = new Dictionary<string, MeshGeometry>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < expected.Count; i++)
        {
            string key = Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadByte()));
            int count = reader.ReadInt32();
            int length = reader.ReadInt32();
            if (!expected.Contains(key) || meshes.ContainsKey(key) || count is < 3 or > 65536
                || length is < 3 or > 600000 || length % 3 != 0)
            {
                throw new InvalidDataException("Invalid view-model part.");
            }

            var vertices = new Vertex3D[count];
            for (int j = 0; j < count; j++)
            {
                Vector3f p = new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                Vector3f n = new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                float u = reader.ReadSingle();
                float v = reader.ReadSingle();
                if (!(p.LengthSquared < 100f && n.LengthSquared is > 0.9f and < 1.1f
                    && float.IsFinite(u) && float.IsFinite(v)))
                {
                    throw new InvalidDataException("Invalid view-model vertex.");
                }

                vertices[j] = new Vertex3D(p, n, u, v);
            }

            var indices = new ushort[length];
            for (int j = 0; j < length; j++)
            {
                indices[j] = reader.ReadUInt16();
                if (indices[j] >= count)
                {
                    throw new InvalidDataException("Invalid view-model index.");
                }
            }

            meshes.Add(key, new MeshGeometry(vertices, indices, [new MeshSubset(0, length, 0, -1)]));
        }

        if (reader.BaseStream.Position != reader.BaseStream.Length)
        {
            throw new InvalidDataException("Unexpected view-model data.");
        }

        return meshes;
    }

    internal void Draw(string name, Matrix4f modelView, bool animated)
    {
        var part = _parts[name];
        device.SetMaterialOverride(SurfaceMaterial.Default with { AuthoredDetail = true });
        if (animated && Belt is { } belt)
        {
            BeltRanges ranges = belt.Ranges;
            if (name.Equals(MinimiBelt.Body, StringComparison.OrdinalIgnoreCase))
            {
                DrawRange(0, ranges.Start, modelView);
                DrawRange(ranges.End, part.Count - ranges.End, modelView);
                for (int i = 0; i < belt.Visible; i++)
                {
                    DrawRange(ranges.Start, ranges.Round, modelView * belt.RoundPose(i));
                    if (i + 1 < belt.Visible)
                    {
                        DrawRange(ranges.Start + (2 * ranges.Round), ranges.Link, modelView * belt.LinkPose(i));
                    }
                }

                return;
            }

            if (name.Equals(MinimiBelt.Box, StringComparison.OrdinalIgnoreCase) && !belt.BoxLoaded)
            {
                DrawRange(0, ranges.BoxStart, modelView);
                DrawRange(ranges.BoxEnd, part.Count - ranges.BoxEnd, modelView);
                return;
            }
        }

        DrawRange(0, part.Count, modelView);

        void DrawRange(int start, int count, Matrix4f pose) =>
            device.DrawMesh(part.Mesh, start, count, pose, texture, TextureHandle.None, BlendMode.Opaque);
    }

    public void Dispose()
    {
        foreach (var part in _parts.Values)
        {
            device.DestroyMesh(part.Mesh);
        }

        maps.Release(texture);
        device.DestroyTexture(texture);
    }
}
