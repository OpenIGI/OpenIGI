using System.Buffers.Binary;
using System.Text;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.GoldSrc;

/// <summary>A plane of a version 30 map.</summary>
/// <param name="Normal">Its normal.</param>
/// <param name="Distance">Its distance from the origin.</param>
internal readonly record struct BspPlane(Vector3d Normal, double Distance);

/// <summary>A node of a map's drawing tree: a plane and the two sides of it.</summary>
/// <param name="Plane">Its plane.</param>
/// <param name="Front">What is in front: a node when not negative, else the leaf <c>-(Front + 1)</c>.</param>
/// <param name="Back">What is behind, the same way.</param>
internal readonly record struct BspNode(int Plane, int Front, int Back);

/// <summary>A node of a collision hull's tree: a plane and the two sides of it.</summary>
/// <param name="Plane">Its plane.</param>
/// <param name="Front">What is in front: a node when not negative, else a contents value.</param>
/// <param name="Back">What is behind, the same way.</param>
internal readonly record struct BspClipNode(int Plane, int Front, int Back);

/// <summary>How a face is textured: its two texture axes with their offsets, and its picture.</summary>
/// <param name="S">The across axis.</param>
/// <param name="SOffset">The across offset, in texels.</param>
/// <param name="T">The down axis.</param>
/// <param name="TOffset">The down offset, in texels.</param>
/// <param name="Texture">The picture's index in the texture lump.</param>
/// <param name="Flags">Its flags; bit 0 marks a special surface (sky, water).</param>
internal readonly record struct BspTexInfo(Vector3d S, double SOffset, Vector3d T, double TOffset, int Texture, int Flags);

/// <summary>A drawn face: a run of edges on a plane.</summary>
/// <param name="Plane">Its plane.</param>
/// <param name="Back">Whether it faces the plane's back.</param>
/// <param name="FirstEdge">Its first surface edge.</param>
/// <param name="EdgeCount">How many.</param>
/// <param name="TexInfo">How it is textured.</param>
internal readonly record struct BspFace(int Plane, bool Back, int FirstEdge, int EdgeCount, int TexInfo);

/// <summary>A model of a map: the world (model 0), or a brush entity's shape.</summary>
/// <param name="Min">Its lowest corner.</param>
/// <param name="Max">Its highest corner.</param>
/// <param name="Origin">Its origin.</param>
/// <param name="Hulls">The root of each of its four hulls: the drawing tree's node, then the three collision trees'.</param>
/// <param name="FirstFace">Its first face.</param>
/// <param name="FaceCount">How many.</param>
internal readonly record struct BspModel(Vector3d Min, Vector3d Max, Vector3d Origin, int[] Hulls, int FirstFace, int FaceCount);

/// <summary>A picture entry of a map's texture lump: its name, its size, and its pixels when the map carries them.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
/// <param name="Embedded">The whole miptex record when the map carries the picture, else empty (it lives in a WAD).</param>
internal readonly record struct BspTexture(string Name, int Width, int Height, ReadOnlyMemory<byte> Embedded);

/// <summary>
/// A Half-Life engine map, BSP version 30: what Counter-Strike 1.6 ships its maps as.
/// </summary>
/// <remarks>
/// <para>
/// A version word and fifteen lumps, each an offset and a length: entities, planes, textures, vertices, visibility, nodes,
/// texture info, faces, lighting, clip nodes, leaves, mark surfaces, edges, surface edges, models. Little-endian throughout.
/// </para>
/// <para>
/// Read here: what is drawn (faces, their edges and texture info, the pictures), what is solid (the drawing tree and its
/// leaves' contents for hull 0, the clip trees for the player hulls), the models and the entities. Visibility and lighting
/// are not: our renderer sees and lights the map itself.
/// </para>
/// </remarks>
internal sealed class Bsp30
{
    /// <summary>The version a Half-Life map carries.</summary>
    public const int Version = 30;

    /// <summary>A leaf of empty space.</summary>
    public const int ContentsEmpty = -1;

    /// <summary>A solid leaf.</summary>
    public const int ContentsSolid = -2;

    /// <summary>A water leaf.</summary>
    public const int ContentsWater = -3;

    /// <summary>A sky leaf: outside the map.</summary>
    public const int ContentsSky = -6;

    private const int LumpCount = 15;

    private Bsp30()
    {
    }

    /// <summary>Gets the entity lump.</summary>
    public ReadOnlyMemory<byte> Entities { get; private init; }

    /// <summary>Gets the planes.</summary>
    public BspPlane[] Planes { get; private init; } = [];

    /// <summary>Gets the pictures.</summary>
    public BspTexture[] Textures { get; private init; } = [];

    /// <summary>Gets the vertices.</summary>
    public Vector3d[] Vertices { get; private init; } = [];

    /// <summary>Gets the drawing tree's nodes.</summary>
    public BspNode[] Nodes { get; private init; } = [];

    /// <summary>Gets the texture info.</summary>
    public BspTexInfo[] TexInfo { get; private init; } = [];

    /// <summary>Gets the faces.</summary>
    public BspFace[] Faces { get; private init; } = [];

    /// <summary>Gets the collision trees' nodes.</summary>
    public BspClipNode[] ClipNodes { get; private init; } = [];

    /// <summary>Gets each leaf's contents.</summary>
    public int[] LeafContents { get; private init; } = [];

    /// <summary>Gets the edges, as vertex pairs.</summary>
    public (int A, int B)[] Edges { get; private init; } = [];

    /// <summary>Gets the surface edges: an edge, negative when walked backwards.</summary>
    public int[] SurfEdges { get; private init; } = [];

    /// <summary>Gets the models.</summary>
    public BspModel[] Models { get; private init; } = [];

    /// <summary>Gets whether a file starts like a version 30 map.</summary>
    /// <param name="data">The file's first bytes.</param>
    /// <returns><see langword="true"/> for one.</returns>
    public static bool Is(ReadOnlySpan<byte> data) => data.Length >= 4 && BinaryPrimitives.ReadInt32LittleEndian(data) == Version;

    /// <summary>Reads a map.</summary>
    /// <param name="data">The file.</param>
    /// <returns>The map.</returns>
    /// <exception cref="InvalidDataException">It is not a version 30 map, or a lump runs past its end.</exception>
    public static Bsp30 Read(ReadOnlyMemory<byte> data)
    {
        ReadOnlySpan<byte> span = data.Span;
        if (!Is(span) || span.Length < 4 + (LumpCount * 8))
        {
            throw new InvalidDataException("Not a Half-Life (version 30) map.");
        }

        ReadOnlyMemory<byte> Lump(int index)
        {
            int offset = BinaryPrimitives.ReadInt32LittleEndian(data.Span[(4 + (index * 8))..]);
            int length = BinaryPrimitives.ReadInt32LittleEndian(data.Span[(8 + (index * 8))..]);
            if (offset < 0 || length < 0 || (long)offset + length > data.Length)
            {
                throw new InvalidDataException($"Lump {index} runs past the end of the map.");
            }

            return data.Slice(offset, length);
        }

        return new Bsp30
        {
            Entities = Lump(0),
            Planes = Records(Lump(1), 20, static r => new BspPlane(Vector(r), F(r[12..]))),
            Textures = ReadTextures(Lump(2)),
            Vertices = Records(Lump(3), 12, static r => Vector(r)),
            Nodes = Records(Lump(5), 24, static r => new BspNode(I(r), S(r[4..]), S(r[6..]))),
            TexInfo = Records(Lump(6), 40, static r => new BspTexInfo(Vector(r), F(r[12..]), Vector(r[16..]), F(r[28..]), I(r[32..]), I(r[36..]))),
            Faces = Records(Lump(7), 20, static r => new BspFace(U(r), S(r[2..]) != 0, I(r[4..]), S(r[8..]), S(r[10..]))),
            ClipNodes = Records(Lump(9), 8, static r => new BspClipNode(I(r), S(r[4..]), S(r[6..]))),
            LeafContents = Records(Lump(10), 28, static r => I(r)),
            Edges = Records(Lump(12), 4, static r => ((int)U(r), (int)U(r[2..]))),
            SurfEdges = Records(Lump(13), 4, static r => I(r)),
            Models = Records(Lump(14), 64, static r => new BspModel(
                Vector(r), Vector(r[12..]), Vector(r[24..]), [I(r[36..]), I(r[40..]), I(r[44..]), I(r[48..])], I(r[56..]), I(r[60..]))),
        };
    }

    /// <summary>Gets a face's corners in the order its edges walk them.</summary>
    /// <param name="face">The face.</param>
    /// <returns>Its corners.</returns>
    public Vector3d[] Corners(BspFace face)
    {
        Vector3d[] corners = new Vector3d[face.EdgeCount];
        for (int i = 0; i < face.EdgeCount; i++)
        {
            int surf = SurfEdges[face.FirstEdge + i];
            (int a, int b) = Edges[Math.Abs(surf)];
            corners[i] = Vertices[surf >= 0 ? a : b];
        }

        return corners;
    }

    private static T[] Records<T>(ReadOnlyMemory<byte> lump, int size, Func<ReadOnlySpan<byte>, T> read)
    {
        ReadOnlySpan<byte> span = lump.Span;
        T[] records = new T[span.Length / size];
        for (int i = 0; i < records.Length; i++)
        {
            records[i] = read(span.Slice(i * size, size));
        }

        return records;
    }

    private static BspTexture[] ReadTextures(ReadOnlyMemory<byte> lump)
    {
        ReadOnlySpan<byte> span = lump.Span;
        if (span.Length < 4)
        {
            return [];
        }

        int count = I(span);
        BspTexture[] textures = new BspTexture[Math.Max(0, count)];
        for (int i = 0; i < textures.Length && 4 + (i * 4) + 4 <= span.Length; i++)
        {
            int offset = I(span[(4 + (i * 4))..]);
            if (offset < 0 || offset + MipTexture.HeaderSize > span.Length)
            {
                textures[i] = new BspTexture(string.Empty, 0, 0, ReadOnlyMemory<byte>.Empty);
                continue;
            }

            ReadOnlySpan<byte> record = span[offset..];
            string name = MipTexture.ReadName(record);
            int width = I(record[16..]), height = I(record[20..]);
            bool embedded = I(record[24..]) != 0;
            textures[i] = new BspTexture(name, width, height, embedded ? lump[offset..] : ReadOnlyMemory<byte>.Empty);
        }

        return textures;
    }

    private static Vector3d Vector(ReadOnlySpan<byte> r) => new(F(r), F(r[4..]), F(r[8..]));

    private static float F(ReadOnlySpan<byte> r) => BinaryPrimitives.ReadSingleLittleEndian(r);

    private static int I(ReadOnlySpan<byte> r) => BinaryPrimitives.ReadInt32LittleEndian(r);

    private static short S(ReadOnlySpan<byte> r) => BinaryPrimitives.ReadInt16LittleEndian(r);

    private static ushort U(ReadOnlySpan<byte> r) => BinaryPrimitives.ReadUInt16LittleEndian(r);
}

/// <summary>A Half-Life picture: a 16-character name, a size, four mip levels of palette indices, and the palette.</summary>
/// <remarks>
/// The same record in a map's texture lump and in a WAD3 archive: name (16), width, height, four level offsets from the
/// record's start, then the levels, then a 16-bit colour count and that many RGB triples. A name starting with <c>{</c> is
/// cut out where its index is 255.
/// </remarks>
internal static class MipTexture
{
    /// <summary>The record's fixed part.</summary>
    public const int HeaderSize = 40;

    /// <summary>Reads a record's name.</summary>
    /// <param name="record">The record.</param>
    /// <returns>Its name.</returns>
    public static string ReadName(ReadOnlySpan<byte> record)
    {
        ReadOnlySpan<byte> field = record[..16];
        int end = field.IndexOf((byte)0);
        return Encoding.Latin1.GetString(end < 0 ? field : field[..end]);
    }

    /// <summary>Decodes a record's largest level.</summary>
    /// <param name="record">The record.</param>
    /// <returns>Its pixels, or <see langword="null"/> when the record is damaged or carries none.</returns>
    public static Formats.Textures.TextureImage? Decode(ReadOnlySpan<byte> record)
    {
        if (record.Length < HeaderSize)
        {
            return null;
        }

        string name = ReadName(record);
        int width = BinaryPrimitives.ReadInt32LittleEndian(record[16..]);
        int height = BinaryPrimitives.ReadInt32LittleEndian(record[20..]);
        int level0 = BinaryPrimitives.ReadInt32LittleEndian(record[24..]);
        int level3 = BinaryPrimitives.ReadInt32LittleEndian(record[36..]);
        if (width <= 0 || height <= 0 || width > 4096 || height > 4096 || level0 <= 0)
        {
            return null;
        }

        int paletteAt = level3 + ((width / 8) * (height / 8));
        if ((long)level0 + ((long)width * height) > record.Length || paletteAt + 2 + 768 > record.Length)
        {
            return null;
        }

        ReadOnlySpan<byte> indices = record.Slice(level0, width * height);
        ReadOnlySpan<byte> palette = record.Slice(paletteAt + 2, 768);
        bool cutOut = name.StartsWith('{');
        Core.Graphics.Bgra32[] pixels = new Core.Graphics.Bgra32[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            int p = indices[i];
            pixels[i] = cutOut && p == 255
                ? new Core.Graphics.Bgra32(0, 0, 0, 0)
                : new Core.Graphics.Bgra32(palette[(p * 3) + 2], palette[(p * 3) + 1], palette[p * 3], 255);
        }

        return Formats.Textures.TextureImage.FromPixels(width, height, pixels);
    }
}
