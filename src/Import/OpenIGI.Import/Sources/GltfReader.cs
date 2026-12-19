using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Textures;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Sources;

/// <summary>
/// Reads a glTF 2.0 model (<c>.gltf</c> with its buffers, or a single <c>.glb</c>) into a scene of one prop mesh: every mesh of its
/// default scene, placed by its nodes, turned from glTF's Y up and +Z front to Z up and +Y front, in metres. Base-colour pictures
/// (PNG or JPEG) become textures; a material without one is drawn in its base colour.
/// </summary>
public static class GltfReader
{
    private const uint GlbMagic = 0x46546C67;
    private const uint JsonChunk = 0x4E4F534A;
    private const uint BinChunk = 0x004E4942;

    /// <summary>Reads a model.</summary>
    /// <param name="data">The <c>.gltf</c> or <c>.glb</c> bytes.</param>
    /// <param name="name">The model's name.</param>
    /// <param name="resolve">Reads a file the model names (its buffers, its pictures) by its relative path; none when it names none.</param>
    /// <param name="scale">Metres per glTF unit.</param>
    /// <param name="surface">What every surface is to walk on and shoot; none to guess from each material's name.</param>
    /// <param name="solid">Whether the shape is solid (its drawn triangles its collision).</param>
    /// <returns>The scene.</returns>
    /// <exception cref="InvalidDataException">The file is not a glTF model this reads.</exception>
    public static ImportedScene Read(ReadOnlySpan<byte> data, string name, Func<string, byte[]?>? resolve = null, double scale = 1, SurfaceKind? surface = null, bool solid = true)
    {
        (byte[] json, byte[]? bin) = Split(data);
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        Context context = new(root, bin, resolve);

        ImportedScene scene = new() { Name = name, SourceGame = "gltf" };
        ImportedMesh mesh = new(name);
        Dictionary<int, int> materials = [];

        int sceneIndex = root.TryGetProperty("scene", out JsonElement s) ? s.GetInt32() : 0;
        IEnumerable<int> roots = root.TryGetProperty("scenes", out JsonElement scenes) && scenes.GetArrayLength() > sceneIndex
            ? scenes[sceneIndex].GetProperty("nodes").EnumerateArray().Select(static n => n.GetInt32())
            : root.TryGetProperty("nodes", out JsonElement all) ? Enumerable.Range(0, all.GetArrayLength()) : [];
        foreach (int node in roots)
        {
            ImportNode(context, node, Matrix4x4.Identity, scene, mesh, materials, scale, surface, solid, depth: 0);
        }

        if (mesh.Triangles.Count == 0)
        {
            throw new InvalidDataException("The model holds no triangles.");
        }

        scene.PropMeshes.Add(mesh);
        return scene;
    }

    private static (byte[] Json, byte[]? Bin) Split(ReadOnlySpan<byte> data)
    {
        if (data.Length < 12 || BinaryPrimitives.ReadUInt32LittleEndian(data) != GlbMagic)
        {
            return (data.ToArray(), null);
        }

        byte[]? json = null, bin = null;
        int at = 12;
        while (at + 8 <= data.Length)
        {
            int length = (int)BinaryPrimitives.ReadUInt32LittleEndian(data[at..]);
            uint kind = BinaryPrimitives.ReadUInt32LittleEndian(data[(at + 4)..]);
            if (length < 0 || at + 8 + length > data.Length)
            {
                throw new InvalidDataException("A chunk of the GLB runs past its end.");
            }

            ReadOnlySpan<byte> body = data.Slice(at + 8, length);
            if (kind == JsonChunk)
            {
                json ??= body.ToArray();
            }
            else if (kind == BinChunk)
            {
                bin ??= body.ToArray();
            }

            at += 8 + length;
        }

        return (json ?? throw new InvalidDataException("The GLB has no JSON chunk."), bin);
    }

    private static void ImportNode(Context context, int index, Matrix4x4 parent, ImportedScene scene, ImportedMesh mesh, Dictionary<int, int> materials, double scale, SurfaceKind? surface, bool solid, int depth)
    {
        if (depth > 64 || !context.Root.TryGetProperty("nodes", out JsonElement nodes) || index < 0 || index >= nodes.GetArrayLength())
        {
            return;
        }

        JsonElement node = nodes[index];
        Matrix4x4 world = Local(node) * parent;
        if (node.TryGetProperty("mesh", out JsonElement m))
        {
            AddMesh(context, context.Root.GetProperty("meshes")[m.GetInt32()], world, scene, mesh, materials, scale, surface, solid);
        }

        if (node.TryGetProperty("children", out JsonElement children))
        {
            foreach (JsonElement child in children.EnumerateArray())
            {
                ImportNode(context, child.GetInt32(), world, scene, mesh, materials, scale, surface, solid, depth + 1);
            }
        }
    }

    // A node's own transform: its matrix, or its translation, rotation and scale (row vectors: scale, then rotate, then move).
    // glTF's column-major matrix, read in order, is the row-vector matrix System.Numerics uses.
    private static Matrix4x4 Local(JsonElement node)
    {
        if (node.TryGetProperty("matrix", out JsonElement matrix))
        {
            float[] v = [.. matrix.EnumerateArray().Select(static e => e.GetSingle())];
            return v.Length == 16
                ? new Matrix4x4(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12], v[13], v[14], v[15])
                : throw new InvalidDataException("A node's matrix is not sixteen numbers.");
        }

        double[] t = Numbers(node, "translation", [0, 0, 0]);
        double[] r = Numbers(node, "rotation", [0, 0, 0, 1]);
        double[] sc = Numbers(node, "scale", [1, 1, 1]);
        return Matrix4x4.CreateScale((float)sc[0], (float)sc[1], (float)sc[2])
            * Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(new Quaternion((float)r[0], (float)r[1], (float)r[2], (float)r[3])))
            * Matrix4x4.CreateTranslation((float)t[0], (float)t[1], (float)t[2]);
    }

    private static double[] Numbers(JsonElement e, string name, double[] fallback) =>
        e.TryGetProperty(name, out JsonElement a) ? [.. a.EnumerateArray().Select(static x => x.GetDouble())] : fallback;

    private static void AddMesh(Context context, JsonElement gltfMesh, Matrix4x4 world, ImportedScene scene, ImportedMesh mesh, Dictionary<int, int> materials, double scale, SurfaceKind? surface, bool solid)
    {
        bool flips = world.GetDeterminant() < 0;
        foreach (JsonElement primitive in gltfMesh.GetProperty("primitives").EnumerateArray())
        {
            if (primitive.TryGetProperty("mode", out JsonElement mode) && mode.GetInt32() != 4)
            {
                continue; // Only triangle lists are drawn.
            }

            JsonElement attributes = primitive.GetProperty("attributes");
            double[] positions = context.Floats(attributes.GetProperty("POSITION").GetInt32(), out int count);
            double[]? normals = attributes.TryGetProperty("NORMAL", out JsonElement n) ? context.Floats(n.GetInt32(), out _) : null;
            double[]? uvs = attributes.TryGetProperty("TEXCOORD_0", out JsonElement uv) ? context.Floats(uv.GetInt32(), out _) : null;
            int[] indices = primitive.TryGetProperty("indices", out JsonElement ix) ? context.Integers(ix.GetInt32()) : [.. Enumerable.Range(0, count)];
            int material = Material(context, primitive.TryGetProperty("material", out JsonElement mi) ? mi.GetInt32() : -1, scene, materials, surface);

            int first = mesh.Vertices.Count;
            for (int i = 0; i < count; i++)
            {
                Vector3d p = Turn(Vector3.Transform(At(positions, i), world)) * scale;
                Vector3d normal = normals is null ? new Vector3d(0, 0, 1) : Turn(Vector3.TransformNormal(At(normals, i), world));
                double length = normal.Length;
                Vector3f nf = length > 1e-9 ? new Vector3f((float)(normal.X / length), (float)(normal.Y / length), (float)(normal.Z / length)) : new Vector3f(0, 0, 1);
                float u = uvs is null ? 0 : (float)uvs[2 * i];
                float v = uvs is null ? 0 : (float)uvs[(2 * i) + 1];
                mesh.Vertices.Add(new ImportedVertex(p, nf, u, v));
            }

            SurfaceKind kind = scene.Materials[material].Surface;
            for (int t = 0; t + 2 < indices.Length; t += 3)
            {
                int a = first + indices[t], b = first + indices[t + 1], c = first + indices[t + 2];
                if (flips)
                {
                    (b, c) = (c, b);
                }

                if (indices[t] >= count || indices[t + 1] >= count || indices[t + 2] >= count)
                {
                    throw new InvalidDataException("A triangle names a vertex its primitive does not have.");
                }

                mesh.Triangles.Add(new ImportedTriangle(a, b, c, material));
                if (solid)
                {
                    mesh.Collision.Add(new CollisionTriangle(mesh.Vertices[a].Position, mesh.Vertices[b].Position, mesh.Vertices[c].Position, kind, CollisionRole.Solid));
                }
            }
        }
    }

    // glTF's Y up and +Z front to Z up and +Y front: a proper turn, so faces keep their winding.
    private static Vector3d Turn(Vector3 p) => new(-p.X, p.Z, p.Y);

    private static Vector3 At(double[] values, int i) => new((float)values[3 * i], (float)values[(3 * i) + 1], (float)values[(3 * i) + 2]);

    private static int Material(Context context, int index, ImportedScene scene, Dictionary<int, int> made, SurfaceKind? surface)
    {
        if (made.TryGetValue(index, out int existing))
        {
            return existing;
        }

        string name = "default";
        Bgra32 colour = new(200, 200, 200, 255);
        TextureImage? image = null;
        bool twoSided = false;
        MaterialBlend blend = MaterialBlend.Opaque;
        if (index >= 0 && context.Root.TryGetProperty("materials", out JsonElement materials) && index < materials.GetArrayLength())
        {
            JsonElement m = materials[index];
            name = m.TryGetProperty("name", out JsonElement nm) ? nm.GetString() ?? $"material{index}" : $"material{index}";
            twoSided = m.TryGetProperty("doubleSided", out JsonElement ds) && ds.GetBoolean();
            if (m.TryGetProperty("alphaMode", out JsonElement am) && am.GetString() is "MASK" or "BLEND")
            {
                blend = MaterialBlend.CutOut;
            }

            if (m.TryGetProperty("pbrMetallicRoughness", out JsonElement pbr))
            {
                double[] f = Numbers(pbr, "baseColorFactor", [0.8, 0.8, 0.8, 1]);
                colour = new Bgra32(Byte(f[2]), Byte(f[1]), Byte(f[0]), 255);
                if (pbr.TryGetProperty("baseColorTexture", out JsonElement bt))
                {
                    image = context.Picture(bt.GetProperty("index").GetInt32());
                }
            }
        }

        image ??= Solid(colour);
        scene.Textures.Add(new ImportedTexture(name, image));
        scene.Materials.Add(new ImportedMaterial(name, scene.Textures.Count - 1, surface ?? Guess(name), blend, IsDrawn: true, IsTwoSided: twoSided));
        made[index] = scene.Materials.Count - 1;
        return made[index];
    }

    private static byte Byte(double linear) => (byte)Math.Clamp(Math.Round(Math.Pow(Math.Clamp(linear, 0, 1), 1 / 2.2) * 255), 0, 255);

    private static TextureImage Solid(Bgra32 colour)
    {
        Bgra32[] pixels = new Bgra32[8 * 8];
        Array.Fill(pixels, colour);
        return TextureImage.FromPixels(8, 8, pixels).WithMipChain();
    }

    // A surface from a material's name: the first word it holds that names one.
    private static SurfaceKind Guess(string name)
    {
        string n = name.ToLowerInvariant();
        (string Word, SurfaceKind Kind)[] words =
        [
            ("glass", SurfaceKind.Glass), ("water", SurfaceKind.Water), ("corrug", SurfaceKind.MetalSheet), ("grate", SurfaceKind.MetalGrate),
            ("metal", SurfaceKind.Metal), ("steel", SurfaceKind.Metal), ("iron", SurfaceKind.Metal), ("wood", SurfaceKind.Wood),
            ("plank", SurfaceKind.Wood), ("tile", SurfaceKind.Tile), ("carpet", SurfaceKind.Carpet), ("fabric", SurfaceKind.Fabric),
            ("cloth", SurfaceKind.Fabric), ("rubber", SurfaceKind.Rubber), ("tyre", SurfaceKind.Rubber), ("tire", SurfaceKind.Rubber),
            ("plastic", SurfaceKind.Plastic), ("sand", SurfaceKind.Sand), ("dirt", SurfaceKind.Dirt), ("gravel", SurfaceKind.Gravel),
            ("snow", SurfaceKind.Snow), ("cardboard", SurfaceKind.Cardboard), ("concrete", SurfaceKind.Concrete), ("brick", SurfaceKind.Concrete),
            ("stone", SurfaceKind.Concrete), ("rock", SurfaceKind.Concrete),
        ];
        return words.FirstOrDefault(w => n.Contains(w.Word, StringComparison.Ordinal)).Kind;
    }

    // The model's JSON, its buffers (loaded once each) and how it names files.
    private sealed class Context(JsonElement root, byte[]? bin, Func<string, byte[]?>? resolve)
    {
        private readonly Dictionary<int, byte[]> _buffers = [];

        public JsonElement Root { get; } = root;

        public double[] Floats(int accessor, out int count)
        {
            (ReadOnlyMemory<byte> bytes, int stride, int componentType, int components, count, bool normalized) = View(accessor);
            double[] values = new double[count * components];
            int size = Size(componentType);
            for (int i = 0; i < count; i++)
            {
                for (int c = 0; c < components; c++)
                {
                    ReadOnlySpan<byte> at = bytes.Span[((i * stride) + (c * size))..];
                    values[(i * components) + c] = componentType switch
                    {
                        5126 => BinaryPrimitives.ReadSingleLittleEndian(at),
                        5121 => normalized ? at[0] / 255.0 : at[0],
                        5123 => normalized ? BinaryPrimitives.ReadUInt16LittleEndian(at) / 65535.0 : BinaryPrimitives.ReadUInt16LittleEndian(at),
                        5120 => normalized ? Math.Max((sbyte)at[0] / 127.0, -1) : (sbyte)at[0],
                        5122 => normalized ? Math.Max(BinaryPrimitives.ReadInt16LittleEndian(at) / 32767.0, -1) : BinaryPrimitives.ReadInt16LittleEndian(at),
                        _ => throw new InvalidDataException($"Accessor {accessor} has component type {componentType}, which is not read."),
                    };
                }
            }

            return values;
        }

        public int[] Integers(int accessor)
        {
            (ReadOnlyMemory<byte> bytes, int stride, int componentType, _, int count, _) = View(accessor);
            int[] values = new int[count];
            for (int i = 0; i < count; i++)
            {
                ReadOnlySpan<byte> at = bytes.Span[(i * stride)..];
                values[i] = componentType switch
                {
                    5121 => at[0],
                    5123 => BinaryPrimitives.ReadUInt16LittleEndian(at),
                    5125 => checked((int)BinaryPrimitives.ReadUInt32LittleEndian(at)),
                    _ => throw new InvalidDataException($"Index accessor {accessor} has component type {componentType}."),
                };
            }

            return values;
        }

        public TextureImage? Picture(int texture)
        {
            if (!Root.TryGetProperty("textures", out JsonElement textures) || texture >= textures.GetArrayLength()
                || !textures[texture].TryGetProperty("source", out JsonElement source))
            {
                return null;
            }

            JsonElement image = Root.GetProperty("images")[source.GetInt32()];
            byte[]? bytes = image.TryGetProperty("bufferView", out JsonElement view)
                ? ViewBytes(view.GetInt32()).ToArray()
                : image.TryGetProperty("uri", out JsonElement uri) ? Uri(uri.GetString()!) : null;
            return bytes is not null && ImageSniffer.TryDecode(bytes, out TextureImage? decoded) ? decoded?.WithMipChain() : null;
        }

        private (ReadOnlyMemory<byte> Bytes, int Stride, int ComponentType, int Components, int Count, bool Normalized) View(int accessor)
        {
            JsonElement a = Root.GetProperty("accessors")[accessor];
            int componentType = a.GetProperty("componentType").GetInt32();
            int components = a.GetProperty("type").GetString() switch
            {
                "SCALAR" => 1,
                "VEC2" => 2,
                "VEC3" => 3,
                "VEC4" => 4,
                string other => throw new InvalidDataException($"Accessor {accessor} is a {other}, which is not read."),
                null => throw new InvalidDataException($"Accessor {accessor} has no type."),
            };
            int count = a.GetProperty("count").GetInt32();
            bool normalized = a.TryGetProperty("normalized", out JsonElement nz) && nz.GetBoolean();
            if (!a.TryGetProperty("bufferView", out JsonElement viewIndex))
            {
                return (new byte[count * components * Size(componentType)], components * Size(componentType), componentType, components, count, normalized);
            }

            JsonElement view = Root.GetProperty("bufferViews")[viewIndex.GetInt32()];
            int stride = view.TryGetProperty("byteStride", out JsonElement st) ? st.GetInt32() : components * Size(componentType);
            int offset = a.TryGetProperty("byteOffset", out JsonElement o) ? o.GetInt32() : 0;
            ReadOnlyMemory<byte> bytes = ViewBytes(viewIndex.GetInt32())[offset..];
            if (count > 0 && ((count - 1) * stride) + (components * Size(componentType)) > bytes.Length)
            {
                throw new InvalidDataException($"Accessor {accessor} runs past its buffer view.");
            }

            return (bytes, stride, componentType, components, count, normalized);
        }

        private ReadOnlyMemory<byte> ViewBytes(int index)
        {
            JsonElement view = Root.GetProperty("bufferViews")[index];
            byte[] buffer = Buffer(view.GetProperty("buffer").GetInt32());
            int offset = view.TryGetProperty("byteOffset", out JsonElement o) ? o.GetInt32() : 0;
            int length = view.GetProperty("byteLength").GetInt32();
            return offset + length <= buffer.Length ? buffer.AsMemory(offset, length) : throw new InvalidDataException($"Buffer view {index} runs past its buffer.");
        }

        private byte[] Buffer(int index)
        {
            if (_buffers.TryGetValue(index, out byte[]? cached))
            {
                return cached;
            }

            JsonElement buffer = Root.GetProperty("buffers")[index];
            byte[] bytes = buffer.TryGetProperty("uri", out JsonElement uri)
                ? Uri(uri.GetString()!) ?? throw new InvalidDataException($"Buffer {index}'s file could not be read.")
                : bin ?? throw new InvalidDataException("The model's binary chunk is missing.");
            _buffers[index] = bytes;
            return bytes;
        }

        private byte[]? Uri(string uri)
        {
            if (uri.StartsWith("data:", StringComparison.Ordinal))
            {
                int comma = uri.IndexOf(',', StringComparison.Ordinal);
                return comma > 0 && uri[..comma].EndsWith(";base64", StringComparison.Ordinal) ? Convert.FromBase64String(uri[(comma + 1)..]) : null;
            }

            return resolve?.Invoke(System.Uri.UnescapeDataString(uri));
        }

        private static int Size(int componentType) => componentType switch
        {
            5120 or 5121 => 1,
            5122 or 5123 => 2,
            _ => 4,
        };
    }
}
