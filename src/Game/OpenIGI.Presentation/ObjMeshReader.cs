using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Presentation;

/// <summary>
/// Reads a Wavefront OBJ file's triangles into a mesh: positions in metres, normals and the first texture coordinates, one colour
/// over all of it. For a stand-in model a player keeps in their own folder, until the game has one of its own.
/// </summary>
public static class ObjMeshReader
{
    /// <summary>Reads a file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="colour">The colour every vertex is given.</param>
    /// <returns>The vertices and the triangles, or <see langword="null"/> for a file with none or too many to index.</returns>
    public static (Vertex3D[] Vertices, ushort[] Indices)? Read(string path, Bgra32 colour)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        List<Vector3f> positions = [];
        List<Vector3f> normals = [];
        List<(float U, float V)> uvs = [];
        List<Vertex3D> vertices = [];
        List<ushort> indices = [];
        Dictionary<(int, int, int), ushort> made = [];
        foreach (string line in File.ReadLines(path))
        {
            string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                continue;
            }

            switch (parts[0])
            {
                case "v" when parts.Length >= 4:
                    positions.Add(new Vector3f(Number(parts[1]), Number(parts[2]), Number(parts[3])));
                    break;
                case "vn" when parts.Length >= 4:
                    normals.Add(new Vector3f(Number(parts[1]), Number(parts[2]), Number(parts[3])));
                    break;
                case "vt" when parts.Length >= 3:
                    uvs.Add((Number(parts[1]), 1f - Number(parts[2])));
                    break;
                case "f" when parts.Length >= 4:
                    ushort first = Corner(parts[1]);
                    for (int i = 2; i + 1 < parts.Length; i++)
                    {
                        indices.AddRange([first, Corner(parts[i]), Corner(parts[i + 1])]);
                    }

                    break;
            }

            if (vertices.Count > ushort.MaxValue)
            {
                return null;
            }
        }

        return indices.Count == 0 ? null : ([.. vertices], [.. indices]);

        // A face's corner, made a vertex once for each distinct position, coordinate and normal it names.
        ushort Corner(string corner)
        {
            string[] at = corner.Split('/');
            int p = Index(at, 0, positions.Count), t = Index(at, 1, uvs.Count), n = Index(at, 2, normals.Count);
            if (made.TryGetValue((p, t, n), out ushort known))
            {
                return known;
            }

            (float u, float v) = t >= 0 ? uvs[t] : (0f, 0f);
            ushort index = (ushort)vertices.Count;
            vertices.Add(new Vertex3D(positions[p], n >= 0 ? normals[n] : Vector3f.UnitZ, u, v, colour: colour));
            made[(p, t, n)] = index;
            return index;
        }
    }

    private static int Index(string[] corner, int slot, int count)
    {
        if (slot >= corner.Length || corner[slot].Length == 0)
        {
            return -1;
        }

        int index = int.Parse(corner[slot], CultureInfo.InvariantCulture);
        return index < 0 ? count + index : index - 1;
    }

    private static float Number(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
}
