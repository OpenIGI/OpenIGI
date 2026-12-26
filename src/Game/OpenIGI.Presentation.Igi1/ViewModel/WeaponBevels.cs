using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>Round the shading at machined creases on the held model at upload time.</summary>
internal static class WeaponBevels
{
    // One inset triangle and three strips. The original boundary never moves, so separate
    // material islands, moving parts, sockets and the depth silhouette still line up.
    private const float WidthMetres = 0.0007f;

    internal static MeshGeometry Build(MeshGeometry source)
    {
        Vertex3D[] input = source.Vertices;
        ushort[] ids = source.Indices;
        var faces = new Dictionary<(Vector3f, Vector3f), Vector3f>();
        for (int i = 0; i + 2 < ids.Length; i += 3)
        {
            Vector3f a = input[ids[i]].Position;
            Vector3f b = input[ids[i + 1]].Position;
            Vector3f c = input[ids[i + 2]].Position;
            Vector3f normal = Vector3f.Cross(b - a, c - a).Normalized();
            Add(a, b, normal);
            Add(b, c, normal);
            Add(c, a, normal);
        }

        void Add(Vector3f a, Vector3f b, Vector3f normal)
        {
            // Different UV islands often duplicate positions. Skip ambiguous edges.
            if (!faces.TryAdd((a, b), normal))
            {
                faces[(a, b)] = Vector3f.Zero;
            }
        }

        var vertices = new List<Vertex3D>(input);
        var indices = new List<ushort>(ids.Length);
        var subsets = new MeshSubset[source.Subsets.Length];
        Span<Vector3f> neighbours = stackalloc Vector3f[3];
        Span<ushort> inset = stackalloc ushort[3];
        for (int s = 0; s < subsets.Length; s++)
        {
            MeshSubset subset = source.Subsets[s];
            int start = indices.Count;
            if (subset.IndexCount % 3 != 0 || subset.SkinIndexCount != 0)
            {
                return source;
            }

            for (int i = subset.IndexOffset; i < subset.IndexOffset + subset.IndexCount; i += 3)
            {
                Vertex3D a = input[ids[i]], b = input[ids[i + 1]], c = input[ids[i + 2]];
                Vector3f cross = Vector3f.Cross(b.Position - a.Position, c.Position - a.Position);
                Vector3f face = cross.Normalized();
                bool crease = false;
                for (int j = 0; j < 3; j++)
                {
                    Vector3f p = input[ids[i + j]].Position;
                    Vector3f q = input[ids[i + ((j + 1) % 3)]].Position;
                    Vector3f other = faces.GetValueOrDefault((q, p));
                    float cosine = Vector3f.Dot(face, other);
                    bool hard = other != Vector3f.Zero && cosine is > -0.5f and < 0.90f
                        && faces[(p, q)] != Vector3f.Zero;
                    neighbours[j] = hard ? (face + other).Normalized() : Vector3f.Zero;
                    crease |= hard;
                }

                if (!crease || cross.LengthSquared < 1e-20f || !a.Colour.Equals(b.Colour) || !a.Colour.Equals(c.Colour))
                {
                    indices.AddRange(ids.AsSpan(i, 3));
                    continue;
                }

                if (vertices.Count > ushort.MaxValue - 9)
                {
                    return source;
                }

                // Moving towards the incenter offsets all three edges by the same distance.
                float ab = (a.Position - b.Position).Length;
                float bc = (b.Position - c.Position).Length;
                float ca = (c.Position - a.Position).Length;
                float perimeter = ab + bc + ca;
                float t = MathF.Min(0.45f, WidthMetres * perimeter / cross.Length);
                float wa = t * bc / perimeter, wb = t * ca / perimeter, wc = t * ab / perimeter;
                Vector3f pos = a.Position * wa + b.Position * wb + c.Position * wc;
                Vector3f norm = a.Normal * wa + b.Normal * wb + c.Normal * wc;
                float u = a.DiffuseU * wa + b.DiffuseU * wb + c.DiffuseU * wc;
                float v = a.DiffuseV * wa + b.DiffuseV * wb + c.DiffuseV * wc;
                for (int j = 0; j < 3; j++)
                {
                    Vertex3D p = input[ids[i + j]];
                    inset[j] = (ushort)vertices.Count;
                    vertices.Add(new Vertex3D(p.Position * (1 - t) + pos, p.Normal * (1 - t) + norm,
                        p.DiffuseU * (1 - t) + u, p.DiffuseV * (1 - t) + v, colour: p.Colour));
                }

                indices.AddRange(inset);
                for (int j = 0; j < 3; j++)
                {
                    int next = (j + 1) % 3;
                    ushort p = Rim(ids[i + j], face, neighbours[j]);
                    ushort q = Rim(ids[i + next], face, neighbours[j]);
                    indices.Add(p);
                    indices.Add(q);
                    indices.Add(inset[next]);
                    indices.Add(p);
                    indices.Add(inset[next]);
                    indices.Add(inset[j]);
                }
            }

            subsets[s] = subset with { IndexOffset = start, IndexCount = indices.Count - start };
        }

        return vertices.Count == input.Length ? source : new MeshGeometry(vertices.ToArray(), indices.ToArray(), subsets);

        ushort Rim(ushort index, Vector3f face, Vector3f bisector)
        {
            if (bisector == Vector3f.Zero)
            {
                return index;
            }

            Vertex3D p = input[index];
            Vector3f normal = Vector3f.Dot(face, p.Normal) < 0 ? -bisector : bisector;
            vertices.Add(new Vertex3D(p.Position, normal, p.DiffuseU, p.DiffuseV, colour: p.Colour));
            return (ushort)(vertices.Count - 1);
        }
    }
}
