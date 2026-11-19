using OpenIGI.Core.Numerics;

namespace OpenIGI.Formats.World;

/// <summary>Builds a collision level's sphere tree: the binary tree over its faces that the original's ray walk descends.</summary>
/// <remarks>
/// <para>
/// The shape retail ships: one leaf a face, so <c>2 × faces − 1</c> nodes, the root first. A node's two dwords pack its links
/// as the walk unpacks them (<c>RetailRayMesh.Links</c>): the low half of the first is the first face, the high half the face
/// count; the low half of the second is the first child, the high half the next sibling, nought for none. An inner node names
/// no face (<c>0xFFFF</c>, count nought), as every retail inner node does.
/// </para>
/// <para>
/// A leaf owns a run of faces, so the faces are written in leaf order: the tree decides the face order, not the caller.
/// Splits are at the median along the longest side of the faces' centres, ties kept in input order, so a model always builds
/// the same tree and the same bytes.
/// </para>
/// </remarks>
public static class MefCollisionTree
{
    /// <summary>What an inner node carries as its first face.</summary>
    public const int NoFace = 0xFFFF;

    /// <summary>Builds the tree.</summary>
    /// <param name="level">The collision level.</param>
    /// <returns>The faces in the order the leaves own them, and the nodes, root first.</returns>
    /// <exception cref="ArgumentException">The level is empty or larger than a level can be.</exception>
    public static (MefCollisionTriangle[] Faces, MefCollisionSphere[] Spheres) Build(MefCollisionLevel level)
    {
        ArgumentNullException.ThrowIfNull(level);
        int count = level.Triangles.Count;
        if (count == 0 || count > MefCollisionLevel.MaxTriangles)
        {
            throw new ArgumentException(
                $"A collision level holds 1 to {MefCollisionLevel.MaxTriangles} faces; this one has {count}.", nameof(level));
        }

        Vector3f[] centres = new Vector3f[count];
        for (int i = 0; i < count; i++)
        {
            MefCollisionTriangle face = level.Triangles[i];
            centres[i] = (level.Vertices[face.I0] + level.Vertices[face.I1] + level.Vertices[face.I2]) / 3f;
        }

        Builder builder = new(level, centres);
        int[] order = new int[count];
        for (int i = 0; i < count; i++)
        {
            order[i] = i;
        }

        _ = builder.Node(order);
        MefCollisionTriangle[] faces = [.. builder.LeafFaces.Select(i => level.Triangles[i])];
        return (faces, [.. builder.Nodes]);
    }

    private sealed class Builder(MefCollisionLevel level, Vector3f[] centres)
    {
        public List<MefCollisionSphere> Nodes { get; } = [];

        public List<int> LeafFaces { get; } = [];

        // Adds the node over these faces, its subtree after it, and returns its index.
        public int Node(int[] faces)
        {
            int index = Nodes.Count;
            (Vector3f centre, float radius) = Bound(faces);
            Nodes.Add(default);
            if (faces.Length == 1)
            {
                int first = LeafFaces.Count;
                LeafFaces.Add(faces[0]);
                Nodes[index] = new MefCollisionSphere(centre, radius, first | (1 << 16), 0);
                return index;
            }

            int axis = LongestAxis(faces);
            int[] sorted = [.. faces.OrderBy(f => Component(centres[f], axis))];
            int half = sorted.Length / 2;
            int left = Node(sorted[..half]);
            int right = Node(sorted[half..]);

            // The left child's next sibling is the right one; the right has none.
            MefCollisionSphere leftNode = Nodes[left];
            Nodes[left] = leftNode with { Field5 = (leftNode.Field5 & 0xFFFF) | (right << 16) };
            Nodes[index] = new MefCollisionSphere(centre, radius, NoFace, left);
            return index;
        }

        private (Vector3f Centre, float Radius) Bound(int[] faces)
        {
            Vector3f min = new(float.MaxValue);
            Vector3f max = new(float.MinValue);
            foreach (int f in faces)
            {
                foreach (Vector3f v in Corners(f))
                {
                    min = new Vector3f(MathF.Min(min.X, v.X), MathF.Min(min.Y, v.Y), MathF.Min(min.Z, v.Z));
                    max = new Vector3f(MathF.Max(max.X, v.X), MathF.Max(max.Y, v.Y), MathF.Max(max.Z, v.Z));
                }
            }

            Vector3f centre = (min + max) * 0.5f;
            float radius = 0f;
            foreach (int f in faces)
            {
                foreach (Vector3f v in Corners(f))
                {
                    radius = MathF.Max(radius, Vector3f.Distance(centre, v));
                }
            }

            return (centre, radius);
        }

        private IEnumerable<Vector3f> Corners(int face)
        {
            MefCollisionTriangle t = level.Triangles[face];
            yield return level.Vertices[t.I0];
            yield return level.Vertices[t.I1];
            yield return level.Vertices[t.I2];
        }

        private int LongestAxis(int[] faces)
        {
            Vector3f min = new(float.MaxValue);
            Vector3f max = new(float.MinValue);
            foreach (int f in faces)
            {
                Vector3f c = centres[f];
                min = new Vector3f(MathF.Min(min.X, c.X), MathF.Min(min.Y, c.Y), MathF.Min(min.Z, c.Z));
                max = new Vector3f(MathF.Max(max.X, c.X), MathF.Max(max.Y, c.Y), MathF.Max(max.Z, c.Z));
            }

            Vector3f size = max - min;
            return size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
        }

        private static float Component(Vector3f v, int axis) => axis switch { 0 => v.X, 1 => v.Y, _ => v.Z };
    }
}
