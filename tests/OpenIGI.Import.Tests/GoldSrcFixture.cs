using System.Buffers.Binary;
using System.Text;

namespace OpenIGI.Import.Tests;

/// <summary>
/// Writes a tiny Half-Life (version 30) map by hand: a 512 x 256 x 128-unit room, a dirt floor, cut-out walls, a ceiling whose
/// picture is in no archive, a player clip across its middle (hull 1 only), a start for each side and a bomb target.
/// </summary>
/// <remarks>Built from the published lump layout, so the reader is tested on a map no game shipped.</remarks>
internal static class GoldSrcFixture
{
    public const double Length = 512, Width = 256, Height = 128;

    /// <summary>The clip slab's two faces along X, as the map's maker drew it: it stops bodies, not rounds.</summary>
    public const double ClipFrom = 256, ClipTo = 272;

    public static byte[] Room()
    {
        List<float[]> planes = [];
        int Plane(float nx, float ny, float nz, float d)
        {
            planes.Add([nx, ny, nz, d]);
            return planes.Count - 1;
        }

        // The six walls' planes, normals pointing into the room.
        int floor = Plane(0, 0, 1, 0), ceiling = Plane(0, 0, -1, -(float)Height);
        int west = Plane(1, 0, 0, 0), east = Plane(-1, 0, 0, -(float)Length);
        int south = Plane(0, 1, 0, 0), north = Plane(0, -1, 0, -(float)Width);

        // Hull 0: a chain down the six walls, the room's side of each going on, the other solid (leaf 0).
        int[] chain = [floor, ceiling, west, east, south, north];
        List<(int Plane, short Front, short Back)> nodes = [];
        for (int i = 0; i < chain.Length; i++)
        {
            short inside = i + 1 < chain.Length ? (short)(i + 1) : (short)-2; // leaf 1, empty
            nodes.Add((chain[i], inside, -1)); // back: leaf 0, solid
        }

        // Hull 1: the same room shrunk by the standing box (16, 16, 36), with the clip slab grown by it across the middle.
        int floor1 = Plane(0, 0, 1, 36), ceiling1 = Plane(0, 0, -1, -(float)(Height - 36));
        int west1 = Plane(1, 0, 0, 16), east1 = Plane(-1, 0, 0, -(float)(Length - 16));
        int south1 = Plane(0, 1, 0, 16), north1 = Plane(0, -1, 0, -(float)(Width - 16));
        int clipWest = Plane(1, 0, 0, (float)(ClipFrom - 16)), clipEast = Plane(1, 0, 0, (float)(ClipTo + 16));
        const short Empty = -1, Solid = -2;
        List<(int Plane, short Front, short Back)> clips = [];
        int[] chain1 = [floor1, ceiling1, west1, east1, south1, north1];
        for (int i = 0; i < chain1.Length; i++)
        {
            clips.Add((chain1[i], (short)(i + 1), Solid));
        }

        // Inside: west of the slab empty; past its west side, the slab solid until its east side, then empty again.
        clips.Add((clipWest, (short)(clips.Count + 1), Empty));
        clips.Add((clipEast, Empty, Solid));

        // Pictures: floor (embedded), {grate (embedded, cut out), lost (named, in no archive).
        List<byte[]> textures = [MipTex("floor", 16, 16, i => (byte)(i % 7)), MipTex("{grate", 16, 16, i => i % 2 == 0 ? (byte)255 : (byte)3), External("lost", 64, 64)];

        // Faces: each its own four corners; texinfo 0 lies flat, 1 stands up.
        List<float[]> vertices = [];
        List<(int A, int B)> edges = [(0, 0)];
        List<int> surfEdges = [];
        List<(int Plane, int FirstEdge, int Edges, int TexInfo)> faces = [];
        void Face(int plane, int texInfo, params float[][] corners)
        {
            int first = surfEdges.Count;
            int at = vertices.Count;
            vertices.AddRange(corners);
            for (int i = 0; i < corners.Length; i++)
            {
                edges.Add((at + i, at + ((i + 1) % corners.Length)));
                surfEdges.Add(edges.Count - 1);
            }

            faces.Add((plane, first, corners.Length, texInfo));
        }

        float l = (float)Length, w = (float)Width, h = (float)Height;
        Face(floor, 0, [0, 0, 0], [0, w, 0], [l, w, 0], [l, 0, 0]);
        Face(ceiling, 2, [0, 0, h], [l, 0, h], [l, w, h], [0, w, h]);
        Face(west, 1, [0, 0, 0], [0, 0, h], [0, w, h], [0, w, 0]);
        Face(east, 1, [l, 0, 0], [l, w, 0], [l, w, h], [l, 0, h]);
        Face(south, 1, [0, 0, 0], [l, 0, 0], [l, 0, h], [0, 0, h]);
        Face(north, 1, [0, w, 0], [0, w, h], [l, w, h], [l, w, 0]);

        string entities =
            "{ \"classname\" \"worldspawn\" \"wad\" \"\\\\sierra\\\\half-life\\\\valve\\\\nowhere.wad\" \"skyname\" \"desert\" }\n"
            + "{ \"classname\" \"info_player_deathmatch\" \"origin\" \"64 128 36\" \"angles\" \"0 0 0\" }\n"
            + "{ \"classname\" \"info_player_start\" \"origin\" \"448 128 36\" \"angles\" \"0 180 0\" }\n"
            + "{ \"classname\" \"func_bomb_target\" \"model\" \"*1\" \"target\" \"tgt_a\" }\n"
            + "{ \"classname\" \"light_environment\" \"pitch\" \"-45\" \"angle\" \"90\" \"_light\" \"255 240 200 180\" }\n";

        byte[][] lumps = new byte[15][];
        lumps[0] = Encoding.Latin1.GetBytes(entities + "\0");
        lumps[1] = Bytes(planes, static (b, p) => { Floats(b, p[0], p[1], p[2], p[3]); b.AddRange(new byte[4]); });
        lumps[2] = TextureLump(textures);
        lumps[3] = Bytes(vertices, static (b, v) => Floats(b, v[0], v[1], v[2]));
        lumps[4] = [];
        lumps[5] = Bytes(nodes, static (b, n) => { Int(b, n.Plane); Short(b, n.Front); Short(b, n.Back); b.AddRange(new byte[16]); });
        (float[] S, float[] T, int Texture)[] texInfo =
        [
            ([1f, 0f, 0f, 0f], [0f, -1f, 0f, 0f], 0),
            ([1f, 1f, 0f, 0f], [0f, 0f, -1f, 0f], 1),
            ([1f, 0f, 0f, 0f], [0f, 1f, 0f, 0f], 2),
        ];
        lumps[6] = Bytes(
            texInfo,
            static (b, t) => { Floats(b, t.S); Floats(b, t.T); Int(b, t.Texture); Int(b, 0); });
        lumps[7] = Bytes(faces, static (b, f) => { Short(b, (short)f.Plane); Short(b, 0); Int(b, f.FirstEdge); Short(b, (short)f.Edges); Short(b, (short)f.TexInfo); Int(b, 0); Int(b, -1); });
        lumps[8] = [];
        lumps[9] = Bytes(clips, static (b, c) => { Int(b, c.Plane); Short(b, c.Front); Short(b, c.Back); });
        lumps[10] = Bytes<int>([-2, -1], static (b, contents) => { Int(b, contents); b.AddRange(new byte[24]); });
        lumps[11] = [];
        lumps[12] = Bytes(edges, static (b, e) => { Short(b, (short)e.A); Short(b, (short)e.B); });
        lumps[13] = Bytes(surfEdges, static (b, s) => Int(b, s));
        (float[] Min, float[] Max, int FirstFace, int Faces)[] models =
        [
            ([0f, 0f, 0f], [l, w, h], 0, faces.Count),
            ([400f, 64f, 0f], [480f, 192f, 64f], faces.Count, 0),
        ];
        lumps[14] = Bytes(
            models,
            static (b, m) => { Floats(b, m.Min); Floats(b, m.Max); Floats(b, 0, 0, 0); Int(b, 0); Int(b, 0); Int(b, 0); Int(b, 0); Int(b, 1); Int(b, m.FirstFace); Int(b, m.Faces); });

        List<byte> file = [];
        Int(file, 30);
        int offset = 4 + (15 * 8);
        foreach (byte[] lump in lumps)
        {
            Int(file, offset);
            Int(file, lump.Length);
            offset += (lump.Length + 3) & ~3;
        }

        foreach (byte[] lump in lumps)
        {
            file.AddRange(lump);
            file.AddRange(new byte[((lump.Length + 3) & ~3) - lump.Length]);
        }

        return [.. file];
    }

    private static byte[] MipTex(string name, int width, int height, Func<int, byte> index)
    {
        List<byte> b = [];
        b.AddRange(Name16(name));
        Int(b, width);
        Int(b, height);
        int level0 = 40, level1 = level0 + (width * height), level2 = level1 + (width * height / 4), level3 = level2 + (width * height / 16);
        Int(b, level0);
        Int(b, level1);
        Int(b, level2);
        Int(b, level3);
        for (int i = 0; i < width * height; i++)
        {
            b.Add(index(i));
        }

        b.AddRange(new byte[(width * height / 4) + (width * height / 16) + (width * height / 64)]);
        Short(b, 256);
        for (int p = 0; p < 256; p++)
        {
            b.AddRange([(byte)p, (byte)(255 - p), (byte)(p / 2)]);
        }

        return [.. b];
    }

    private static byte[] External(string name, int width, int height)
    {
        List<byte> b = [];
        b.AddRange(Name16(name));
        Int(b, width);
        Int(b, height);
        b.AddRange(new byte[16]);
        return [.. b];
    }

    private static byte[] TextureLump(List<byte[]> textures)
    {
        List<byte> b = [];
        Int(b, textures.Count);
        int at = 4 + (4 * textures.Count);
        foreach (byte[] t in textures)
        {
            Int(b, at);
            at += t.Length;
        }

        textures.ForEach(b.AddRange);
        return [.. b];
    }

    private static byte[] Name16(string name)
    {
        byte[] field = new byte[16];
        Encoding.Latin1.GetBytes(name).CopyTo(field, 0);
        return field;
    }

    private static byte[] Bytes<T>(IEnumerable<T> items, Action<List<byte>, T> write)
    {
        List<byte> b = [];
        foreach (T item in items)
        {
            write(b, item);
        }

        return [.. b];
    }

    private static void Floats(List<byte> b, params float[] values)
    {
        foreach (float v in values)
        {
            byte[] f = new byte[4];
            BinaryPrimitives.WriteSingleLittleEndian(f, v);
            b.AddRange(f);
        }
    }

    private static void Int(List<byte> b, int value)
    {
        byte[] f = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(f, value);
        b.AddRange(f);
    }

    private static void Short(List<byte> b, short value)
    {
        byte[] f = new byte[2];
        BinaryPrimitives.WriteInt16LittleEndian(f, value);
        b.AddRange(f);
    }
}
