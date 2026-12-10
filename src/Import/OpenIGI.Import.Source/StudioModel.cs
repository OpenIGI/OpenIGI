using OpenIGI.Core.Numerics;
using static OpenIGI.Import.Source.LittleEndian;

namespace OpenIGI.Import.Source;

/// <summary>A Source model's most detailed look, in its own frame and in map units: its corners, its triangles and the materials they are drawn with.</summary>
/// <remarks>
/// <para>
/// A model is three files. The <c>.mdl</c> names the materials (a name tried in each of the model's material folders in
/// turn), the skins (which material each mesh slot takes) and the body parts, each made of meshes over a run of corners.
/// The <c>.vvd</c> holds every corner (position, normal, picture coordinates), with fix-ups that pick the most detailed
/// level's corners when the levels share one list. The <c>.vtx</c> holds the triangles, mesh by mesh in the
/// <c>.mdl</c>'s order, as strips or lists over its own corner records, each naming a corner of its mesh.
/// </para>
/// <para>Only each body part's first model is read: the one a map shows when it names no body group.</para>
/// </remarks>
internal sealed class StudioModel
{
    private const int VertexSize = 48;

    private StudioModel()
    {
    }

    /// <summary>Gets the corners' positions.</summary>
    public List<Vector3d> Positions { get; } = [];

    /// <summary>Gets the corners' normals.</summary>
    public List<Vector3d> Normals { get; } = [];

    /// <summary>Gets the corners' picture coordinates.</summary>
    public List<(float U, float V)> Uvs { get; } = [];

    /// <summary>Gets the triangles, each with the material it is drawn with, as an index into <see cref="Materials"/>.</summary>
    public List<(int A, int B, int C, int Material)> Triangles { get; } = [];

    /// <summary>Gets each material's names to try, relative to <c>materials/</c>, in the order the game tries them.</summary>
    public List<string[]> Materials { get; } = [];

    /// <summary>Gets the lowest corner of the box the model says it fits in.</summary>
    public Vector3d HullMin { get; private set; }

    /// <summary>Gets the highest corner of that box.</summary>
    public Vector3d HullMax { get; private set; }

    /// <summary>
    /// Gets whether the model is one bone standing at its origin unturned, as a static prop is compiled. Only then is the
    /// <c>.phy</c>, whose solids are each kept in their own bone's frame, in the model's frame too.
    /// </summary>
    public bool PhysicsInModelFrame { get; private set; } = true;

    /// <summary>Reads a model.</summary>
    /// <param name="mdl">The <c>.mdl</c>.</param>
    /// <param name="vvd">The <c>.vvd</c>.</param>
    /// <param name="vtx">The <c>.vtx</c>.</param>
    /// <param name="skin">The skin it is drawn in.</param>
    /// <returns>The model, or <see langword="null"/> when a file is not what it should be.</returns>
    public static StudioModel? Read(ReadOnlySpan<byte> mdl, ReadOnlySpan<byte> vvd, ReadOnlySpan<byte> vtx, int skin)
    {
        if (mdl.Length < 240 || I(mdl) != 0x54534449 || vvd.Length < 64 || I(vvd) != 0x56534449 || vtx.Length < 36)
        {
            return null;
        }

        Vector3d[]? corners = Corners(vvd, out Vector3d[] normals, out (float, float)[] uvs);
        if (corners is null)
        {
            return null;
        }

        StudioModel model = new() { HullMin = V(mdl[104..]), HullMax = V(mdl[116..]) };
        model.ReadRoot(mdl);
        int[] slots = model.ReadMaterials(mdl, skin);
        int[] used = new int[corners.Length];
        Array.Fill(used, -1);

        // The model's meshes in the .mdl's order, each with the corners it starts at, walked beside the .vtx's.
        List<(int Material, int FirstCorner)> meshes = Meshes(mdl);
        List<List<(int A, int B, int C)>>? triangles = TriangleLists(vtx, 25, 27) ?? TriangleLists(vtx, 33, 35);
        if (triangles is null)
        {
            return null;
        }

        for (int m = 0; m < Math.Min(meshes.Count, triangles.Count); m++)
        {
            (int slot, int first) = meshes[m];
            int material = (uint)slot < (uint)slots.Length ? slots[slot] : 0;
            foreach ((int a, int b, int c) in triangles[m])
            {
                int ca = first + a, cb = first + b, cc = first + c;
                if ((uint)ca >= (uint)corners.Length || (uint)cb >= (uint)corners.Length || (uint)cc >= (uint)corners.Length)
                {
                    continue;
                }

                model.Triangles.Add((model.Take(ca, corners, normals, uvs, used), model.Take(cb, corners, normals, uvs, used), model.Take(cc, corners, normals, uvs, used), material));
            }
        }

        model.FaceOutwards();
        return model;
    }

    // Copies a corner across the first time a triangle uses it.
    private int Take(int corner, Vector3d[] corners, Vector3d[] normals, (float U, float V)[] uvs, int[] used)
    {
        if (used[corner] < 0)
        {
            used[corner] = Positions.Count;
            Positions.Add(corners[corner]);
            Normals.Add(normals[corner]);
            Uvs.Add(uvs[corner]);
        }

        return used[corner];
    }

    // Source draws triangles clockwise; each is turned to agree with its corners' normals, counter-clockwise from outside.
    private void FaceOutwards()
    {
        for (int i = 0; i < Triangles.Count; i++)
        {
            (int a, int b, int c, int material) = Triangles[i];
            Vector3d face = Vector3d.Cross(Positions[b] - Positions[a], Positions[c] - Positions[a]);
            if (Vector3d.Dot(face, Normals[a] + Normals[b] + Normals[c]) < 0)
            {
                Triangles[i] = (a, c, b, material);
            }
        }
    }

    // A bone keeps its model-to-bone matrix, three rows of a turn and a shift, 96 bytes in.
    private void ReadRoot(ReadOnlySpan<byte> mdl)
    {
        const int PoseToBone = 96, BoneSize = 216;
        const float Tolerance = 1e-3f;
        int bones = I(mdl[156..]), boneAt = I(mdl[160..]);
        if (bones != 1 || !Holds(mdl, boneAt, BoneSize))
        {
            PhysicsInModelFrame = bones <= 0;
            return;
        }

        ReadOnlySpan<byte> m = mdl[(boneAt + PoseToBone)..];
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                float expected = row == column ? 1f : 0f;
                if (MathF.Abs(F(m[((row * 16) + (column * 4))..]) - expected) > Tolerance)
                {
                    PhysicsInModelFrame = false;
                    return;
                }
            }
        }
    }

    // The materials' names, and the material each mesh slot takes in the skin.
    private int[] ReadMaterials(ReadOnlySpan<byte> mdl, int skin)
    {
        int textures = I(mdl[204..]), textureAt = I(mdl[208..]), folders = I(mdl[212..]), folderAt = I(mdl[216..]);
        int slots = I(mdl[220..]), families = I(mdl[224..]), skinAt = I(mdl[228..]);
        List<string> paths = [];
        for (int f = 0; f < Math.Clamp(folders, 0, 64) && Holds(mdl, folderAt + (f * 4L), 4); f++)
        {
            paths.Add(Text(mdl, I(mdl[(folderAt + (f * 4))..])).Replace('\\', '/').TrimStart('/'));
        }

        for (int t = 0; t < Math.Clamp(textures, 0, 1024) && Holds(mdl, textureAt + (t * 64L), 64); t++)
        {
            int at = textureAt + (t * 64);
            string name = Text(mdl, at + I(mdl[at..])).Replace('\\', '/');
            Materials.Add(paths.Count == 0 ? [name] : [.. paths.Select(p => p.Length == 0 || p.EndsWith('/') ? p + name : p + "/" + name)]);
        }

        int family = Math.Clamp(skin, 0, Math.Max(0, families - 1));
        int[] table = new int[Math.Max(0, slots)];
        for (int s = 0; s < table.Length; s++)
        {
            long at = skinAt + (((long)family * slots) + s) * 2;
            table[s] = Holds(mdl, at, 2) ? S(mdl[(int)at..]) : s;
        }

        return table;
    }

    // Each body part's first model's meshes: the skin slot each is drawn with and the corner its own corners count from.
    private static List<(int Material, int FirstCorner)> Meshes(ReadOnlySpan<byte> mdl)
    {
        List<(int, int)> meshes = [];
        int parts = I(mdl[232..]), partAt = I(mdl[236..]);
        for (int p = 0; p < Math.Clamp(parts, 0, 256) && Holds(mdl, partAt + (p * 16L), 16); p++)
        {
            int part = partAt + (p * 16);
            if (I(mdl[(part + 4)..]) <= 0 || !Holds(mdl, part + (long)I(mdl[(part + 12)..]), 148))
            {
                continue;
            }

            int model = part + I(mdl[(part + 12)..]);
            int count = I(mdl[(model + 72)..]), meshAt = model + I(mdl[(model + 76)..]);
            int firstCorner = I(mdl[(model + 84)..]) / VertexSize;
            for (int m = 0; m < Math.Clamp(count, 0, 4096) && Holds(mdl, meshAt + (m * 116L), 116); m++)
            {
                int mesh = meshAt + (m * 116);
                meshes.Add((I(mdl[mesh..]), firstCorner + I(mdl[(mesh + 12)..])));
            }
        }

        return meshes;
    }

    // The most detailed level's corners: the fix-ups' runs when there are fix-ups, else the level's own count from the start.
    private static Vector3d[]? Corners(ReadOnlySpan<byte> vvd, out Vector3d[] normals, out (float, float)[] uvs)
    {
        int count = I(vvd[16..]), fixups = I(vvd[48..]), fixupAt = I(vvd[52..]), dataAt = I(vvd[56..]);
        List<int> order = [];
        if (fixups > 0)
        {
            for (int f = 0; f < fixups && Holds(vvd, fixupAt + (f * 12L), 12); f++)
            {
                int at = fixupAt + (f * 12);
                if (I(vvd[at..]) >= 0)
                {
                    int source = I(vvd[(at + 4)..]), run = I(vvd[(at + 8)..]);
                    order.AddRange(Enumerable.Range(source, Math.Max(0, run)));
                }
            }
        }
        else
        {
            order.AddRange(Enumerable.Range(0, Math.Max(0, count)));
        }

        Vector3d[] positions = new Vector3d[order.Count];
        normals = new Vector3d[order.Count];
        uvs = new (float, float)[order.Count];
        for (int i = 0; i < order.Count; i++)
        {
            long at = dataAt + ((long)order[i] * VertexSize);
            if (!Holds(vvd, at, VertexSize))
            {
                return null;
            }

            ReadOnlySpan<byte> v = vvd[(int)at..];
            positions[i] = V(v[16..]);
            normals[i] = V(v[28..]);
            uvs[i] = (F(v[40..]), F(v[44..]));
        }

        return positions;
    }

    // Each mesh's triangles, in the .mdl's mesh order, over its own corners; or null when the records are not this size.
    private static List<List<(int A, int B, int C)>>? TriangleLists(ReadOnlySpan<byte> vtx, int groupSize, int stripSize)
    {
        List<List<(int, int, int)>> meshes = [];
        int parts = I(vtx[28..]), partAt = I(vtx[32..]);
        for (int p = 0; p < Math.Clamp(parts, 0, 256); p++)
        {
            int part = partAt + (p * 8);
            if (!Holds(vtx, part, 8))
            {
                return null;
            }

            if (I(vtx[part..]) <= 0)
            {
                continue;
            }

            int model = part + I(vtx[(part + 4)..]);
            if (!Holds(vtx, model, 8) || I(vtx[model..]) <= 0)
            {
                continue;
            }

            int lod = model + I(vtx[(model + 4)..]);
            if (!Holds(vtx, lod, 12))
            {
                return null;
            }

            int count = I(vtx[lod..]), meshAt = lod + I(vtx[(lod + 4)..]);
            for (int m = 0; m < Math.Clamp(count, 0, 4096); m++)
            {
                int mesh = meshAt + (m * 9);
                if (!Holds(vtx, mesh, 9) || MeshTriangles(vtx, mesh, groupSize, stripSize) is not { } triangles)
                {
                    return null;
                }

                meshes.Add(triangles);
            }
        }

        return meshes;
    }

    private static List<(int, int, int)>? MeshTriangles(ReadOnlySpan<byte> vtx, int mesh, int groupSize, int stripSize)
    {
        List<(int, int, int)> triangles = [];
        int groups = I(vtx[mesh..]), groupAt = mesh + I(vtx[(mesh + 4)..]);
        for (int g = 0; g < Math.Clamp(groups, 0, 64); g++)
        {
            int group = groupAt + (g * groupSize);
            if (!Holds(vtx, group, groupSize))
            {
                return null;
            }

            int corners = I(vtx[group..]), cornerAt = group + I(vtx[(group + 4)..]);
            int indices = I(vtx[(group + 8)..]), indexAt = group + I(vtx[(group + 12)..]);
            int strips = I(vtx[(group + 16)..]), stripAt = group + I(vtx[(group + 20)..]);
            if (!Holds(vtx, cornerAt, corners * 9L) || !Holds(vtx, indexAt, indices * 2L) || !Holds(vtx, stripAt, strips * (long)stripSize))
            {
                return null;
            }

            for (int s = 0; s < strips; s++)
            {
                int strip = stripAt + (s * stripSize);
                int count = I(vtx[strip..]), first = I(vtx[(strip + 4)..]);
                byte flags = vtx[strip + 18];
                if (first < 0 || count < 0 || first + count > indices)
                {
                    return null;
                }

                bool isStrip = (flags & 2) != 0;
                for (int i = 0; i + 2 < count; i += isStrip ? 1 : 3)
                {
                    int a = Corner(vtx, indexAt, cornerAt, corners, first + i);
                    int b = Corner(vtx, indexAt, cornerAt, corners, first + i + 1);
                    int c = Corner(vtx, indexAt, cornerAt, corners, first + i + 2);
                    if (a < 0 || b < 0 || c < 0 || a == b || b == c || a == c)
                    {
                        continue;
                    }

                    triangles.Add(isStrip && (i & 1) == 1 ? (a, c, b) : (a, b, c));
                }
            }
        }

        return triangles;
    }

    // A strip group's index names a corner record, which names the mesh corner it stands for.
    private static int Corner(ReadOnlySpan<byte> vtx, int indexAt, int cornerAt, int corners, int index)
    {
        int record = U(vtx[(indexAt + (index * 2))..]);
        return record < corners ? U(vtx[(cornerAt + (record * 9) + 4)..]) : -1;
    }
}
