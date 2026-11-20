using System.Buffers.Binary;
using System.Text;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Textures;

namespace OpenIGI.Import.GoldSrc;

/// <summary>A picture a studio model is painted with.</summary>
/// <param name="Name">Its name in the model.</param>
/// <param name="Image">Its pixels.</param>
/// <param name="IsCutOut">Whether its last palette entry is a hole, as a masked picture's is.</param>
internal sealed record StudioPicture(string Name, TextureImage Image, bool IsCutOut);

/// <summary>A corner of a studio model's triangle, in the model's frame.</summary>
/// <param name="Position">Where, in the source game's units.</param>
/// <param name="Normal">The surface's normal there.</param>
/// <param name="U">Across its picture, in whole repeats.</param>
/// <param name="V">Down its picture, in whole repeats.</param>
internal readonly record struct StudioCorner(Vector3d Position, Vector3f Normal, float U, float V);

/// <summary>One of a studio model's bodies: every triangle drawn when it is chosen, each with its picture's index.</summary>
/// <param name="Triangles">The triangles: three corners and a picture.</param>
internal sealed record StudioBody(IReadOnlyList<(StudioCorner A, StudioCorner B, StudioCorner C, int Picture)> Triangles);

/// <summary>
/// A Half-Life studio model (<c>.mdl</c>, version 10) as the engine draws one with nothing animating it: each body it can be
/// shown as, posed as its first sequence's first frame, with the pictures it carries.
/// </summary>
/// <remarks>
/// <para>
/// A model's bodies are every choice of one model from each of its body parts, numbered as the engine numbers them (the
/// first part's choice changing fastest). A gib model is one part of many small models, so each body is one piece of
/// debris; a temporary entity is drawn as a body picked at random.
/// </para>
/// <para>
/// Every vertex hangs from one bone. The bones' pose is their default position and turn plus their first frame's animation
/// values, the turn read as roll, pitch and yaw in radians and chained to each parent as the engine chains them. A model
/// whose pictures are kept in a companion file (<c>nameT.mdl</c>, for a model with none of its own) reads them from there.
/// </para>
/// </remarks>
internal sealed class GoldSrcStudio
{
    private const int Version = 10;
    private const int HeaderSize = 244;
    private const int BoneSize = 112;
    private const int BodyPartSize = 76;
    private const int ModelSize = 112;
    private const int MeshSize = 20;
    private const int TextureSize = 80;
    private const int SequenceSize = 176;
    private const int SequenceGroupSize = 104;
    private const int MaskedFlag = 0x40;

    private GoldSrcStudio(IReadOnlyList<StudioPicture> pictures, IReadOnlyList<StudioBody> bodies)
    {
        Pictures = pictures;
        Bodies = bodies;
    }

    /// <summary>Gets the pictures, by the index a triangle gives.</summary>
    public IReadOnlyList<StudioPicture> Pictures { get; }

    /// <summary>Gets the bodies, by the number the engine picks.</summary>
    public IReadOnlyList<StudioBody> Bodies { get; }

    /// <summary>Reads a model.</summary>
    /// <param name="model">The model file.</param>
    /// <param name="pictures">Its companion picture file, for a model that keeps its pictures there; or <see langword="null"/>.</param>
    /// <returns>The model, or <see langword="null"/> when the file is not a version 10 studio model or is damaged.</returns>
    public static GoldSrcStudio? Read(byte[] model, byte[]? pictures = null)
    {
        ArgumentNullException.ThrowIfNull(model);
        try
        {
            if (!IsStudio(model))
            {
                return null;
            }

            byte[] paint = I(model, 180) == 0 && pictures is not null && IsStudio(pictures) ? pictures : model;
            List<StudioPicture> painted = ReadPictures(paint);
            int[] skins = Skins(paint);
            (Rotation Turn, Vector3d At)[] bones = Pose(model);
            return new GoldSrcStudio(painted, ReadBodies(model, bones, skins, painted));
        }
        catch (Exception error) when (error is ArgumentOutOfRangeException or IndexOutOfRangeException or OverflowException)
        {
            return null;
        }
    }

    private static bool IsStudio(byte[] file) =>
        file.Length >= HeaderSize && file[0] == 'I' && file[1] == 'D' && file[2] == 'S' && file[3] == 'T' && I(file, 4) == Version;

    private static List<StudioPicture> ReadPictures(byte[] file)
    {
        List<StudioPicture> pictures = [];
        int count = I(file, 180), at = I(file, 184);
        for (int i = 0; i < count; i++)
        {
            int record = at + (i * TextureSize);
            string name = Text(file, record, 64);
            int flags = I(file, record + 64), width = I(file, record + 68), height = I(file, record + 72), data = I(file, record + 76);
            if (width <= 0 || height <= 0 || width > 4096 || height > 4096 || (long)data + (width * height) + 768 > file.Length)
            {
                pictures.Add(new StudioPicture(name, TextureImage.FromPixels(1, 1, [new Bgra32(255, 0, 255, 255)]), IsCutOut: false));
                continue;
            }

            bool cutOut = (flags & MaskedFlag) != 0;
            ReadOnlySpan<byte> indices = file.AsSpan(data, width * height);
            ReadOnlySpan<byte> palette = file.AsSpan(data + (width * height), 768);
            Bgra32[] pixels = new Bgra32[width * height];
            for (int p = 0; p < pixels.Length; p++)
            {
                int c = indices[p];
                pixels[p] = cutOut && c == 255
                    ? new Bgra32(0, 0, 0, 0)
                    : new Bgra32(palette[(c * 3) + 2], palette[(c * 3) + 1], palette[c * 3], 255);
            }

            pictures.Add(new StudioPicture(name, TextureImage.FromPixels(width, height, pixels), cutOut));
        }

        return pictures;
    }

    // The first skin family: the picture each of the model's skin references draws with.
    private static int[] Skins(byte[] file)
    {
        int references = I(file, 192), families = I(file, 196), at = I(file, 200);
        if (references <= 0 || families <= 0 || at <= 0)
        {
            return [.. Enumerable.Range(0, Math.Max(0, I(file, 180)))];
        }

        int[] skins = new int[references];
        for (int i = 0; i < references; i++)
        {
            skins[i] = BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(at + (i * 2)));
        }

        return skins;
    }

    // Every bone placed in the model's frame: the first sequence's first frame, chained parent first.
    private static (Rotation Turn, Vector3d At)[] Pose(byte[] file)
    {
        int count = I(file, 140), at = I(file, 144);
        int anim = FirstFrame(file);
        var bones = new (Rotation Turn, Vector3d At)[count];
        Span<double> value = stackalloc double[6];
        for (int b = 0; b < count; b++)
        {
            int record = at + (b * BoneSize);
            for (int j = 0; j < 6; j++)
            {
                value[j] = F(file, record + 64 + (j * 4));
                if (anim > 0)
                {
                    int bone = anim + (b * 12);
                    int offset = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(bone + (j * 2)));
                    if (offset != 0)
                    {
                        // An animation value run: a count pair, then the values; the first frame is the first value.
                        short first = BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(bone + offset + 2));
                        value[j] += first * F(file, record + 88 + (j * 4));
                    }
                }
            }

            Rotation turn = Turn(value[3], value[4], value[5]);
            Vector3d position = new(value[0], value[1], value[2]);
            int parent = I(file, record + 32);
            bones[b] = parent >= 0 && parent < b
                ? (bones[parent].Turn * turn, bones[parent].At + (bones[parent].Turn * position))
                : (turn, position);
        }

        return bones;
    }

    // Where the first sequence's animation starts, or nought for none (the bones' defaults alone).
    private static int FirstFrame(byte[] file)
    {
        if (I(file, 164) <= 0)
        {
            return 0;
        }

        int sequence = I(file, 168);
        int group = I(file, sequence + 156);
        if (group != 0 || I(file, 172) <= 0)
        {
            return 0;
        }

        int data = I(file, I(file, 176) + 100);
        int anim = data + I(file, sequence + 124);
        return anim > 0 && anim + (I(file, 140) * 12) <= file.Length ? anim : 0;
    }

    // A bone's turn from its roll, pitch and yaw in radians, as the engine builds it (by way of a quaternion).
    private static Rotation Turn(double roll, double pitch, double yaw)
    {
        double sr = Math.Sin(roll * 0.5), cr = Math.Cos(roll * 0.5);
        double sp = Math.Sin(pitch * 0.5), cp = Math.Cos(pitch * 0.5);
        double sy = Math.Sin(yaw * 0.5), cy = Math.Cos(yaw * 0.5);
        double x = (sr * cp * cy) - (cr * sp * sy);
        double y = (cr * sp * cy) + (sr * cp * sy);
        double z = (cr * cp * sy) - (sr * sp * cy);
        double w = (cr * cp * cy) + (sr * sp * sy);
        return new Rotation(
            1 - (2 * y * y) - (2 * z * z), (2 * x * y) - (2 * w * z), (2 * x * z) + (2 * w * y),
            (2 * x * y) + (2 * w * z), 1 - (2 * x * x) - (2 * z * z), (2 * y * z) - (2 * w * x),
            (2 * x * z) - (2 * w * y), (2 * y * z) + (2 * w * x), 1 - (2 * x * x) - (2 * y * y));
    }

    private static List<StudioBody> ReadBodies(byte[] file, (Rotation Turn, Vector3d At)[] bones, int[] skins, List<StudioPicture> pictures)
    {
        int parts = I(file, 204), at = I(file, 208);
        int bodies = 1;
        for (int p = 0; p < parts; p++)
        {
            bodies *= Math.Max(1, I(file, at + (p * BodyPartSize) + 64));
        }

        List<StudioBody> found = [];
        for (int body = 0; body < Math.Min(bodies, 256); body++)
        {
            List<(StudioCorner, StudioCorner, StudioCorner, int)> triangles = [];
            for (int p = 0; p < parts; p++)
            {
                int part = at + (p * BodyPartSize);
                int models = I(file, part + 64), stride = Math.Max(1, I(file, part + 68)), first = I(file, part + 72);
                if (models <= 0)
                {
                    continue;
                }

                int chosen = body / stride % models;
                AddModel(file, first + (chosen * ModelSize), bones, skins, pictures, triangles);
            }

            found.Add(new StudioBody(triangles));
        }

        return found;
    }

    private static void AddModel(
        byte[] file,
        int model,
        (Rotation Turn, Vector3d At)[] bones,
        int[] skins,
        List<StudioPicture> pictures,
        List<(StudioCorner, StudioCorner, StudioCorner, int)> triangles)
    {
        int meshes = I(file, model + 72), meshAt = I(file, model + 76);
        int vertexCount = I(file, model + 80), vertexBones = I(file, model + 84), vertexAt = I(file, model + 88);
        int normalCount = I(file, model + 92), normalBones = I(file, model + 96), normalAt = I(file, model + 100);
        StudioCorner Corner(int vertex, int normal, int s, int t, int picture)
        {
            vertex = Math.Clamp(vertex, 0, vertexCount - 1);
            normal = Math.Clamp(normal, 0, Math.Max(0, normalCount - 1));
            (Rotation turn, Vector3d where) = bones[Math.Clamp((int)file[vertexBones + vertex], 0, bones.Length - 1)];
            Vector3d local = new(F(file, vertexAt + (vertex * 12)), F(file, vertexAt + (vertex * 12) + 4), F(file, vertexAt + (vertex * 12) + 8));
            Vector3d n = normalCount > 0
                ? bones[Math.Clamp((int)file[normalBones + normal], 0, bones.Length - 1)].Turn
                    * new Vector3d(F(file, normalAt + (normal * 12)), F(file, normalAt + (normal * 12) + 4), F(file, normalAt + (normal * 12) + 8))
                : new Vector3d(0, 0, 1);
            TextureImage image = pictures[picture].Image;
            return new StudioCorner(where + (turn * local), new Vector3f((float)n.X, (float)n.Y, (float)n.Z), s / (float)image.Width, t / (float)image.Height);
        }

        for (int m = 0; m < meshes; m++)
        {
            int mesh = meshAt + (m * MeshSize);
            int skin = I(file, mesh + 8);
            int picture = skin >= 0 && skin < skins.Length ? skins[skin] : skin;
            if (picture < 0 || picture >= pictures.Count)
            {
                continue;
            }

            int command = I(file, mesh + 4);
            while (true)
            {
                int count = BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(command));
                command += 2;
                if (count == 0)
                {
                    break;
                }

                bool fan = count < 0;
                count = Math.Abs(count);
                StudioCorner[] corners = new StudioCorner[count];
                for (int k = 0; k < count; k++)
                {
                    ReadOnlySpan<byte> v = file.AsSpan(command + (k * 8), 8);
                    corners[k] = Corner(
                        BinaryPrimitives.ReadInt16LittleEndian(v),
                        BinaryPrimitives.ReadInt16LittleEndian(v[2..]),
                        BinaryPrimitives.ReadInt16LittleEndian(v[4..]),
                        BinaryPrimitives.ReadInt16LittleEndian(v[6..]),
                        picture);
                }

                command += count * 8;
                for (int k = 2; k < count; k++)
                {
                    triangles.Add(fan
                        ? (corners[0], corners[k - 1], corners[k], picture)
                        : k % 2 == 0 ? (corners[k - 2], corners[k - 1], corners[k], picture) : (corners[k - 1], corners[k - 2], corners[k], picture));
                }
            }
        }
    }

    // A turn, row by row, kept in doubles while the bones are chained.
    private readonly record struct Rotation(double A, double B, double C, double D, double E, double F, double G, double H, double K)
    {
        public static Rotation operator *(Rotation l, Rotation r) => new(
            (l.A * r.A) + (l.B * r.D) + (l.C * r.G), (l.A * r.B) + (l.B * r.E) + (l.C * r.H), (l.A * r.C) + (l.B * r.F) + (l.C * r.K),
            (l.D * r.A) + (l.E * r.D) + (l.F * r.G), (l.D * r.B) + (l.E * r.E) + (l.F * r.H), (l.D * r.C) + (l.E * r.F) + (l.F * r.K),
            (l.G * r.A) + (l.H * r.D) + (l.K * r.G), (l.G * r.B) + (l.H * r.E) + (l.K * r.H), (l.G * r.C) + (l.H * r.F) + (l.K * r.K));

        public static Vector3d operator *(Rotation m, Vector3d v) => new(
            (m.A * v.X) + (m.B * v.Y) + (m.C * v.Z),
            (m.D * v.X) + (m.E * v.Y) + (m.F * v.Z),
            (m.G * v.X) + (m.H * v.Y) + (m.K * v.Z));
    }

    private static int I(byte[] file, int at) => BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at, 4));

    private static double F(byte[] file, int at) => BinaryPrimitives.ReadSingleLittleEndian(file.AsSpan(at, 4));

    private static string Text(byte[] file, int at, int length)
    {
        ReadOnlySpan<byte> field = file.AsSpan(at, length);
        int end = field.IndexOf((byte)0);
        return Encoding.Latin1.GetString(end < 0 ? field : field[..end]);
    }
}
