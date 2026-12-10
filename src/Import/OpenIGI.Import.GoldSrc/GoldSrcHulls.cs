using OpenIGI.Core.Numerics;
using OpenIGI.Import.Geometry;

namespace OpenIGI.Import.GoldSrc;

/// <summary>Turns a map's compiled trees back into solid shapes: what bodies and rounds collide with.</summary>
/// <remarks>
/// <para>
/// <b>Hull 0</b> is the drawing tree: every leaf a convex region, its contents saying whether it is solid. Each solid leaf is
/// the planes on the way down to it, cut out of the model's box (<see cref="ConvexCell"/>); a face of it counts only where
/// the space just outside is not solid, so the faces buried between two solid leaves are dropped.
/// </para>
/// <para>
/// <b>Hull 1</b> is the standing player's tree, every solid grown by the player's box (32 x 32 x 72 units) so the player can be
/// treated as a point. It is the only place the map's player clips survive compiling. Each solid leaf is shrunk back on the
/// planes that face open space -- by the box's reach along that plane's normal -- which recovers the brush it was grown from.
/// A recovered region hull 0 does not hold is a clip: a wall for bodies, not rounds.
/// </para>
/// </remarks>
internal sealed class GoldSrcHulls(Bsp30 map)
{
    /// <summary>Half the standing player's box, in units: what hull 1 grew every solid by.</summary>
    public static readonly Vector3d StandingHalfExtent = new(16, 16, 36);

    private const double Probe = 0.5;
    private const double Margin = 64;

    /// <summary>Gets the solid faces of a model's hull 0, each counter-clockwise seen from outside, in map units.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The faces.</returns>
    public IEnumerable<Vector3d[]> SolidFaces(BspModel model)
    {
        int root = model.Hulls[0];
        foreach (ConvexCell cell in Leaves(model, root, drawing: true, Bsp30.ContentsSolid))
        {
            foreach (Vector3d[] face in cell.Faces)
            {
                foreach (Vector3d[] part in OpenParts(face, root))
                {
                    yield return part;
                }
            }
        }
    }

    // The parts of a solid leaf's face that look onto open space: the face sent down the tree, split where a plane crosses
    // it, and kept where it comes out in a leaf that is not solid. A part in a node's own plane goes the way the face looks.
    private IEnumerable<Vector3d[]> OpenParts(Vector3d[] face, int root)
    {
        Vector3d normal = Polygons.Normal(face);
        Stack<(int Node, Vector3d[] Part)> pending = new([(root, face)]);
        while (pending.TryPop(out (int Node, Vector3d[] Part) at))
        {
            (int node, Vector3d[] part) = at;
            if (node < 0)
            {
                int leaf = -(node + 1);
                if ((leaf < map.LeafContents.Length ? map.LeafContents[leaf] : Bsp30.ContentsSolid) != Bsp30.ContentsSolid)
                {
                    yield return part;
                }

                continue;
            }

            BspNode n = map.Nodes[node];
            BspPlane p = map.Planes[n.Plane];
            Plane3 plane = new(p.Normal, p.Distance);
            switch (Polygons.Place(part, plane))
            {
                case Polygons.Placing.Front:
                    pending.Push((n.Front, part));
                    break;
                case Polygons.Placing.Back:
                    pending.Push((n.Back, part));
                    break;
                case Polygons.Placing.On:
                    pending.Push((Vector3d.Dot(normal, plane.Normal) > 0 ? n.Front : n.Back, part));
                    break;
                default:
                    (Vector3d[] front, Vector3d[] back) = Polygons.Split(part, plane);
                    if (front.Length >= 3)
                    {
                        pending.Push((n.Front, front));
                    }

                    if (back.Length >= 3)
                    {
                        pending.Push((n.Back, back));
                    }

                    break;
            }
        }
    }

    /// <summary>Gets the player clips of a model: the solids of hull 1 that hull 0 does not hold, shrunk back to their brushes.</summary>
    /// <param name="model">The model.</param>
    /// <returns>Each clip's faces, counter-clockwise seen from outside, in map units.</returns>
    public IEnumerable<Vector3d[]> ClipFaces(BspModel model)
    {
        int drawing = model.Hulls[0], standing = model.Hulls[1];
        if (standing < 0 || standing >= map.ClipNodes.Length)
        {
            yield break;
        }

        foreach ((ConvexCell cell, List<Plane3> planes) in LeavesWithPlanes(model, standing, drawing: false, Bsp30.ContentsSolid))
        {
            // Shrink only the sides that face open space: a side between two solid leaves is a cut the compiler made, and
            // shrinking it would open a gap through the middle of a solid.
            List<Plane3> shrunk = [];
            foreach (Plane3 plane in planes)
            {
                Vector3d[]? side = cell.Faces.FirstOrDefault(f => OnPlane(f, plane));
                bool open = side is not null && OpensOnto(side, p => ClipContents(standing, p) != Bsp30.ContentsSolid);
                shrunk.Add(open ? plane with { Distance = plane.Distance - Reach(plane.Normal) } : plane);
            }

            (Vector3d min, Vector3d max) = Box(model);
            ConvexCell brush = ConvexCell.Behind(shrunk, min, max);
            if (brush.IsEmpty || DrawingContents(drawing, Centre(brush)) == Bsp30.ContentsSolid)
            {
                continue;
            }

            foreach (Vector3d[] face in brush.Faces)
            {
                yield return face;
            }
        }
    }

    /// <summary>Gets the contents of the drawing tree's leaf a point falls in.</summary>
    /// <param name="node">The tree's root.</param>
    /// <param name="point">The point, in map units.</param>
    /// <returns>The contents.</returns>
    public int DrawingContents(int node, Vector3d point)
    {
        while (node >= 0)
        {
            BspNode n = map.Nodes[node];
            node = Side(n.Plane, point) >= 0 ? n.Front : n.Back;
        }

        int leaf = -(node + 1);
        return leaf < map.LeafContents.Length ? map.LeafContents[leaf] : Bsp30.ContentsSolid;
    }

    private int ClipContents(int node, Vector3d point)
    {
        while (node >= 0)
        {
            BspClipNode n = map.ClipNodes[node];
            node = Side(n.Plane, point) >= 0 ? n.Front : n.Back;
        }

        return node;
    }

    private double Side(int plane, Vector3d point)
    {
        BspPlane p = map.Planes[plane];
        return Vector3d.Dot(p.Normal, point) - p.Distance;
    }

    private IEnumerable<ConvexCell> Leaves(BspModel model, int root, bool drawing, int contents) =>
        LeavesWithPlanes(model, root, drawing, contents).Select(static l => l.Cell);

    // Every leaf of the given contents, as its region and the planes that bound it, walked without recursion so a deep tree
    // cannot run the stack out.
    private IEnumerable<(ConvexCell Cell, List<Plane3> Planes)> LeavesWithPlanes(BspModel model, int root, bool drawing, int contents)
    {
        (Vector3d min, Vector3d max) = Box(model);
        Stack<(int Node, ConvexCell Cell, List<Plane3> Planes)> pending = new([(root, ConvexCell.Box(min, max), [])]);
        while (pending.TryPop(out (int Node, ConvexCell Cell, List<Plane3> Planes) at))
        {
            (int node, ConvexCell cell, List<Plane3> planes) = at;
            if (node < 0)
            {
                int leafContents = drawing ? (-(node + 1) < map.LeafContents.Length ? map.LeafContents[-(node + 1)] : Bsp30.ContentsSolid) : node;
                if (leafContents == contents && !cell.IsEmpty)
                {
                    yield return (cell, planes);
                }

                continue;
            }

            (int planeIndex, int front, int back) = drawing
                ? (map.Nodes[node].Plane, map.Nodes[node].Front, map.Nodes[node].Back)
                : (map.ClipNodes[node].Plane, map.ClipNodes[node].Front, map.ClipNodes[node].Back);
            BspPlane p = map.Planes[planeIndex];
            Plane3 plane = new(p.Normal, p.Distance);

            // The front keeps what is in front of the plane: behind the plane turned round.
            ConvexCell frontCell = cell.Cut(plane.Flipped);
            ConvexCell backCell = cell.Cut(plane);
            if (!frontCell.IsEmpty)
            {
                pending.Push((front, frontCell, [.. planes, plane.Flipped]));
            }

            if (!backCell.IsEmpty)
            {
                pending.Push((back, backCell, [.. planes, plane]));
            }
        }
    }

    private static (Vector3d Min, Vector3d Max) Box(BspModel model) =>
        (model.Min - new Vector3d(Margin), model.Max + new Vector3d(Margin));

    // Whether the space just outside a face, at its centre, is what the test asks for.
    private static bool OpensOnto(Vector3d[] face, Func<Vector3d, bool> isOpen)
    {
        Vector3d centre = Centre(face);
        Vector3d normal = Normal(face);
        return normal.LengthSquared > 0 && isOpen(centre + (normal.Normalized() * Probe));
    }

    private static bool OnPlane(Vector3d[] face, Plane3 plane) => face.All(p => Math.Abs(plane.Side(p)) < 0.01);

    private static double Reach(Vector3d normal) =>
        (Math.Abs(normal.X) * StandingHalfExtent.X) + (Math.Abs(normal.Y) * StandingHalfExtent.Y) + (Math.Abs(normal.Z) * StandingHalfExtent.Z);

    private static Vector3d Centre(Vector3d[] face) => face.Aggregate(Vector3d.Zero, static (s, p) => s + p) / face.Length;

    private static Vector3d Centre(ConvexCell cell) =>
        cell.Faces.SelectMany(static f => f).Aggregate(Vector3d.Zero, static (s, p) => s + p) / cell.Faces.Sum(static f => f.Length);

    private static Vector3d Normal(Vector3d[] face)
    {
        Vector3d sum = Vector3d.Zero;
        for (int i = 1; i + 1 < face.Length; i++)
        {
            sum += Vector3d.Cross(face[i] - face[0], face[i + 1] - face[0]);
        }

        return sum;
    }
}
