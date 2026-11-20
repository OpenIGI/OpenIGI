using System.Buffers.Binary;
using System.Text;
using OpenIGI.Core.Numerics;
using static OpenIGI.Import.Source.LittleEndian;

namespace OpenIGI.Import.Source;

/// <summary>A plane of a Source map.</summary>
/// <param name="Normal">Its normal.</param>
/// <param name="Distance">Its distance from the origin.</param>
internal readonly record struct VbspPlane(Vector3d Normal, double Distance);

/// <summary>How a face is textured: its two texture axes (in texels) with their offsets, its flags and its picture.</summary>
/// <param name="S">The across axis.</param>
/// <param name="SOffset">The across offset.</param>
/// <param name="T">The down axis.</param>
/// <param name="TOffset">The down offset.</param>
/// <param name="Flags">Its surface flags (sky, no draw, trigger…).</param>
/// <param name="TexData">Its picture's entry in the texture data.</param>
internal readonly record struct VbspTexInfo(Vector3d S, double SOffset, Vector3d T, double TOffset, int Flags, int TexData);

/// <summary>A picture a map's faces name: its material and its size.</summary>
/// <param name="Material">The material's name, relative to <c>materials/</c>.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
internal readonly record struct VbspTexData(string Material, int Width, int Height);

/// <summary>A drawn face.</summary>
/// <param name="Plane">Its plane.</param>
/// <param name="Back">Which of a pair of planes it names: the odd one, facing the other way. The plane named already faces the way the face does.</param>
/// <param name="FirstEdge">Its first surface edge.</param>
/// <param name="EdgeCount">How many.</param>
/// <param name="TexInfo">How it is textured.</param>
/// <param name="DispInfo">Its displacement, or -1 for a flat face.</param>
internal readonly record struct VbspFace(int Plane, bool Back, int FirstEdge, int EdgeCount, int TexInfo, int DispInfo);

/// <summary>A model: the world (model 0), or a brush entity's shape.</summary>
/// <param name="Min">Its lowest corner.</param>
/// <param name="Max">Its highest corner.</param>
/// <param name="Origin">Its origin.</param>
/// <param name="HeadNode">The node its tree starts at.</param>
/// <param name="FirstFace">Its first face.</param>
/// <param name="FaceCount">How many.</param>
internal readonly record struct VbspModel(Vector3d Min, Vector3d Max, Vector3d Origin, int HeadNode, int FirstFace, int FaceCount);

/// <summary>A brush: a convex solid, its sides, and what it holds.</summary>
/// <param name="FirstSide">Its first side.</param>
/// <param name="SideCount">How many.</param>
/// <param name="Contents">What it is (<see cref="Vbsp.ContentsSolid"/>…).</param>
internal readonly record struct VbspBrush(int FirstSide, int SideCount, int Contents);

/// <summary>A brush's side: its plane and how it is textured.</summary>
/// <param name="Plane">Its plane, facing out of the brush.</param>
/// <param name="TexInfo">How it is textured, or -1.</param>
/// <param name="Bevel">Whether it is a bevel the compiler added, not a side the maker drew.</param>
internal readonly record struct VbspBrushSide(int Plane, int TexInfo, bool Bevel);

/// <summary>A displacement: a face's grid of points pushed off it, for ground that rolls.</summary>
/// <param name="Start">The corner its grid starts at.</param>
/// <param name="FirstVertex">Its first point in the displacement points.</param>
/// <param name="Power">Its size: a grid of <c>2^Power + 1</c> points a side.</param>
/// <param name="Face">The face it is built on.</param>
internal readonly record struct VbspDispInfo(Vector3d Start, int FirstVertex, int Power, int Face);

/// <summary>A displacement point: which way, and how far, it is pushed off its face; and its blend between two pictures.</summary>
/// <param name="Direction">The way it is pushed.</param>
/// <param name="Distance">How far.</param>
/// <param name="Alpha">Its blend, 0 to 255.</param>
internal readonly record struct VbspDispVertex(Vector3d Direction, double Distance, double Alpha);

/// <summary>A Source engine map (<c>VBSP</c>, versions 19 to 21): Counter-Strike: Source ships them.</summary>
/// <remarks>
/// <para>
/// <c>VBSP</c>, a version, sixty-four lumps of offset, length, version and four-character code, then the map revision. Read
/// here: entities, planes, texture data and its name strings, vertices, texture info, faces, edges, surface edges, models,
/// brushes and their sides, displacements and their points, the game lumps (the static props) and the packed files.
/// </para>
/// <para>A lump packed with LZMA (later Source games) is refused with a reason rather than misread.</para>
/// </remarks>
internal sealed class Vbsp
{
    /// <summary>Solid.</summary>
    public const int ContentsSolid = 0x1;

    /// <summary>A window: solid, seen through.</summary>
    public const int ContentsWindow = 0x2;

    /// <summary>A grate: solid to bodies, rounds and sight pass.</summary>
    public const int ContentsGrate = 0x8;

    /// <summary>Water.</summary>
    public const int ContentsWater = 0x20;

    /// <summary>A clip for players alone.</summary>
    public const int ContentsPlayerClip = 0x10000;

    /// <summary>A ladder.</summary>
    public const int ContentsLadder = 0x20000000;

    /// <summary>The sky's flag on a face's texture info.</summary>
    public const int SurfSky = 0x4;

    /// <summary>The 2D sky's flag.</summary>
    public const int SurfSky2D = 0x2;

    /// <summary>A face not drawn.</summary>
    public const int SurfNoDraw = 0x80;

    /// <summary>A hint face.</summary>
    public const int SurfHint = 0x100;

    /// <summary>A skip face.</summary>
    public const int SurfSkip = 0x200;

    /// <summary>A trigger face.</summary>
    public const int SurfTrigger = 0x40;

    private Vbsp()
    {
    }

    /// <summary>Gets the map's version.</summary>
    public int Version { get; private init; }

    /// <summary>Gets the entity lump.</summary>
    public ReadOnlyMemory<byte> Entities { get; private init; }

    /// <summary>Gets the planes.</summary>
    public VbspPlane[] Planes { get; private init; } = [];

    /// <summary>Gets the texture data.</summary>
    public VbspTexData[] TexData { get; private init; } = [];

    /// <summary>Gets the vertices.</summary>
    public Vector3d[] Vertices { get; private init; } = [];

    /// <summary>Gets the texture info.</summary>
    public VbspTexInfo[] TexInfo { get; private init; } = [];

    /// <summary>Gets the faces.</summary>
    public VbspFace[] Faces { get; private init; } = [];

    /// <summary>Gets the edges.</summary>
    public (int A, int B)[] Edges { get; private init; } = [];

    /// <summary>Gets the surface edges.</summary>
    public int[] SurfEdges { get; private init; } = [];

    /// <summary>Gets the models.</summary>
    public VbspModel[] Models { get; private init; } = [];

    /// <summary>Gets the brushes.</summary>
    public VbspBrush[] Brushes { get; private init; } = [];

    /// <summary>Gets each node's two children: a node's index, or a leaf's as <c>-(leaf + 1)</c>.</summary>
    public (int Front, int Back)[] Nodes { get; private init; } = [];

    /// <summary>Gets each leaf's run of brushes in <see cref="LeafBrushes"/>.</summary>
    public (int First, int Count)[] Leaves { get; private init; } = [];

    /// <summary>Gets the brushes the leaves list.</summary>
    public int[] LeafBrushes { get; private init; } = [];

    /// <summary>Gets the brush sides.</summary>
    public VbspBrushSide[] BrushSides { get; private init; } = [];

    /// <summary>Gets the displacements.</summary>
    public VbspDispInfo[] DispInfo { get; private init; } = [];

    /// <summary>Gets the displacement points.</summary>
    public VbspDispVertex[] DispVertices { get; private init; } = [];

    /// <summary>Gets the game lumps, by four-character code (<c>sprp</c>), with their versions.</summary>
    public IReadOnlyDictionary<string, (int Version, ReadOnlyMemory<byte> Data)> GameLumps { get; private init; } = new Dictionary<string, (int, ReadOnlyMemory<byte>)>();

    /// <summary>Gets the packed files: a zip archive the map carries its own materials and models in.</summary>
    public ReadOnlyMemory<byte> PakFile { get; private init; }

    /// <summary>Gets whether a file starts like a Source map.</summary>
    /// <param name="head">Its first bytes.</param>
    /// <returns><see langword="true"/> for <c>VBSP</c> 19 to 21.</returns>
    public static bool Is(ReadOnlySpan<byte> head) =>
        head.Length >= 8 && head[..4].SequenceEqual("VBSP"u8) && BinaryPrimitives.ReadInt32LittleEndian(head[4..]) is >= 19 and <= 21;

    /// <summary>Reads a map.</summary>
    /// <param name="data">The file.</param>
    /// <returns>The map.</returns>
    /// <exception cref="InvalidDataException">It is not a Source map this reads, or a lump is out of bounds or compressed.</exception>
    public static Vbsp Read(ReadOnlyMemory<byte> data)
    {
        ReadOnlySpan<byte> span = data.Span;
        if (!Is(span) || span.Length < 8 + (64 * 16))
        {
            throw new InvalidDataException("Not a Source (VBSP 19 to 21) map.");
        }

        int version = BinaryPrimitives.ReadInt32LittleEndian(span[4..]);
        ReadOnlyMemory<byte> Lump(int index)
        {
            ReadOnlySpan<byte> entry = data.Span.Slice(8 + (index * 16), 16);
            int offset = BinaryPrimitives.ReadInt32LittleEndian(entry);
            int length = BinaryPrimitives.ReadInt32LittleEndian(entry[4..]);
            if (offset < 0 || length < 0 || (long)offset + length > data.Length)
            {
                throw new InvalidDataException($"Lump {index} runs past the end of the map.");
            }

            ReadOnlyMemory<byte> lump = data.Slice(offset, length);
            if (length >= 4 && lump.Span[..4].SequenceEqual("LZMA"u8) && index != 40)
            {
                throw new InvalidDataException($"Lump {index} is LZMA-compressed, which this reader does not unpack.");
            }

            return lump;
        }

        // Leaves are 32 bytes, or 56 in lump version 0 (with ambient light cubes after the same start).
        int LumpVersion(int index) => BinaryPrimitives.ReadInt32LittleEndian(data.Span[(8 + (index * 16) + 8)..]);
        string[] strings = Strings(Lump(43).Span, Lump(44).Span);
        return new Vbsp
        {
            Version = version,
            Entities = Lump(0),
            Planes = Records(Lump(1), 20, static r => new VbspPlane(V(r), F(r[12..]))),
            TexData = Records(Lump(2), 32, r =>
            {
                int name = I(r[12..]);
                return new VbspTexData((uint)name < (uint)strings.Length ? strings[name] : string.Empty, I(r[16..]), I(r[20..]));
            }),
            Vertices = Records(Lump(3), 12, static r => V(r)),
            TexInfo = Records(Lump(6), 72, static r => new VbspTexInfo(V(r), F(r[12..]), V(r[16..]), F(r[28..]), I(r[64..]), I(r[68..]))),
            Faces = Records(Lump(7), 56, static r => new VbspFace(U(r), r[2] != 0, I(r[4..]), S(r[8..]), S(r[10..]), S(r[12..]))),
            Edges = Records(Lump(12), 4, static r => ((int)U(r), (int)U(r[2..]))),
            SurfEdges = Records(Lump(13), 4, static r => I(r)),
            Models = Records(Lump(14), 48, static r => new VbspModel(V(r), V(r[12..]), V(r[24..]), I(r[36..]), I(r[40..]), I(r[44..]))),
            Nodes = Records(Lump(5), 32, static r => (I(r[4..]), I(r[8..]))),
            Leaves = Records(Lump(10), LumpVersion(10) == 0 ? 56 : 32, static r => ((int)U(r[24..]), (int)U(r[26..]))),
            LeafBrushes = Records(Lump(17), 2, static r => (int)U(r)),
            Brushes = Records(Lump(18), 12, static r => new VbspBrush(I(r), I(r[4..]), I(r[8..]))),
            BrushSides = Records(Lump(19), 8, static r => new VbspBrushSide(U(r), S(r[2..]), r[6] != 0)),
            DispInfo = Records(Lump(26), 176, static r => new VbspDispInfo(V(r), I(r[12..]), I(r[20..]), U(r[36..]))),
            DispVertices = Records(Lump(33), 20, static r => new VbspDispVertex(V(r), F(r[12..]), F(r[16..]))),
            GameLumps = ReadGameLumps(data, Lump(35)),
            PakFile = Lump(40),
        };
    }

    /// <summary>Gets the brushes a model is made of: those its tree's leaves list.</summary>
    /// <param name="model">The model: 0 for the world, else a brush entity's.</param>
    /// <returns>The brushes' indices.</returns>
    /// <remarks>Every brush of the map is in one list, a trigger's beside the world's; only the tree tells them apart.</remarks>
    public HashSet<int> BrushesOf(int model)
    {
        HashSet<int> brushes = [];
        if ((uint)model >= (uint)Models.Length)
        {
            return brushes;
        }

        Stack<int> open = new([Models[model].HeadNode]);
        HashSet<int> seen = [];
        while (open.Count > 0)
        {
            int node = open.Pop();
            if (node < 0)
            {
                int leaf = -(node + 1);
                if ((uint)leaf < (uint)Leaves.Length)
                {
                    (int first, int count) = Leaves[leaf];
                    for (int i = first; i < first + count && i < LeafBrushes.Length; i++)
                    {
                        brushes.Add(LeafBrushes[i]);
                    }
                }
            }
            else if ((uint)node < (uint)Nodes.Length && seen.Add(node))
            {
                open.Push(Nodes[node].Front);
                open.Push(Nodes[node].Back);
            }
        }

        return brushes;
    }

    /// <summary>Gets a face's corners in the order its edges walk them.</summary>
    /// <param name="face">The face.</param>
    /// <returns>Its corners.</returns>
    public Vector3d[] Corners(VbspFace face)
    {
        Vector3d[] corners = new Vector3d[Math.Max(0, face.EdgeCount)];
        for (int i = 0; i < corners.Length; i++)
        {
            int surf = SurfEdges[face.FirstEdge + i];
            (int a, int b) = Edges[Math.Abs(surf)];
            corners[i] = Vertices[surf >= 0 ? a : b];
        }

        return corners;
    }

    private static Dictionary<string, (int, ReadOnlyMemory<byte>)> ReadGameLumps(ReadOnlyMemory<byte> file, ReadOnlyMemory<byte> lump)
    {
        Dictionary<string, (int, ReadOnlyMemory<byte>)> lumps = new(StringComparer.Ordinal);
        ReadOnlySpan<byte> span = lump.Span;
        if (span.Length < 4)
        {
            return lumps;
        }

        int count = I(span);
        for (int i = 0; i < count && 4 + ((i + 1) * 16) <= span.Length; i++)
        {
            ReadOnlySpan<byte> entry = span.Slice(4 + (i * 16), 16);
            string id = new([.. Encoding.ASCII.GetString(entry[..4]).Reverse()]);
            int version = U(entry[6..]);
            int offset = I(entry[8..]), length = I(entry[12..]);
            if (offset >= 0 && length >= 0 && (long)offset + length <= file.Length)
            {
                lumps[id] = (version, file.Slice(offset, length));
            }
        }

        return lumps;
    }

    private static string[] Strings(ReadOnlySpan<byte> data, ReadOnlySpan<byte> table)
    {
        string[] strings = new string[table.Length / 4];
        for (int i = 0; i < strings.Length; i++)
        {
            strings[i] = Text(data, I(table[(i * 4)..]));
        }

        return strings;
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
}
