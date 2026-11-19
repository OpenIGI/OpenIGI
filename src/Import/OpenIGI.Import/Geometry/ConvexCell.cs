using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.Geometry;

/// <summary>A plane: the points <c>x</c> with <c>Normal · x = Distance</c>; its front is where <c>Normal · x &gt; Distance</c>.</summary>
/// <param name="Normal">Its unit normal.</param>
/// <param name="Distance">Its distance from the origin along the normal.</param>
public readonly record struct Plane3(Vector3d Normal, double Distance)
{
    /// <summary>Gets how far in front of the plane a point is.</summary>
    /// <param name="point">The point.</param>
    /// <returns>Positive in front, negative behind.</returns>
    public double Side(Vector3d point) => Vector3d.Dot(Normal, point) - Distance;

    /// <summary>Gets the same plane facing the other way.</summary>
    public Plane3 Flipped => new(-Normal, -Distance);
}

/// <summary>
/// A convex region of space as the faces that bound it, cut down plane by plane: how a map compiler's tree of planes, or a
/// brush's own sides, are turned back into solid shapes.
/// </summary>
/// <remarks>
/// Starts as a box and keeps the part BEHIND each plane it is cut by (where <see cref="Plane3.Side"/> is not positive), so a
/// brush is its sides cut in turn, and a tree leaf is the planes on the way down to it, each faced the way its branch went.
/// Faces are wound counter-clockwise seen from outside.
/// </remarks>
public sealed class ConvexCell
{
    private const double Epsilon = 1e-6;

    private ConvexCell(List<Vector3d[]> faces) => Faces = faces;

    /// <summary>Gets the bounding faces, each wound counter-clockwise seen from outside.</summary>
    public IReadOnlyList<Vector3d[]> Faces { get; }

    /// <summary>Gets whether nothing is left.</summary>
    public bool IsEmpty => Faces.Count < 4;

    /// <summary>Gets a box.</summary>
    /// <param name="min">Its lowest corner.</param>
    /// <param name="max">Its highest corner.</param>
    /// <returns>The box.</returns>
    public static ConvexCell Box(Vector3d min, Vector3d max)
    {
        static Vector3d P(double x, double y, double z) => new(x, y, z);
        (double x0, double y0, double z0) = (min.X, min.Y, min.Z);
        (double x1, double y1, double z1) = (max.X, max.Y, max.Z);
        return new ConvexCell(
        [
            [P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0), P(x1, y0, z0)], // bottom, facing -Z
            [P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1)], // top, +Z
            [P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1)], // -Y
            [P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0)], // +Y
            [P(x0, y0, z0), P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0)], // -X
            [P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)], // +X
        ]);
    }

    /// <summary>Gets the region behind every plane, within a box.</summary>
    /// <param name="planes">The planes, each facing out of the region.</param>
    /// <param name="min">The box's lowest corner.</param>
    /// <param name="max">The box's highest corner.</param>
    /// <returns>The region.</returns>
    public static ConvexCell Behind(IEnumerable<Plane3> planes, Vector3d min, Vector3d max)
    {
        ArgumentNullException.ThrowIfNull(planes);
        ConvexCell cell = Box(min, max);
        foreach (Plane3 plane in planes)
        {
            cell = cell.Cut(plane);
            if (cell.IsEmpty)
            {
                break;
            }
        }

        return cell;
    }

    /// <summary>Keeps the part behind a plane, closed by a face on it.</summary>
    /// <param name="plane">The plane, facing away from what is kept.</param>
    /// <returns>The part kept.</returns>
    public ConvexCell Cut(Plane3 plane)
    {
        List<Vector3d[]> kept = [];
        List<Vector3d> cap = [];
        bool closed = false;
        foreach (Vector3d[] face in Faces)
        {
            // A face lying in the plane is the cap already when it faces the same way; facing the other way, it means the
            // part behind has no thickness, and it goes.
            if (face.All(p => Math.Abs(plane.Side(p)) <= Epsilon))
            {
                if (Vector3d.Dot(Normal(face), plane.Normal) > 0)
                {
                    kept.Add(face);
                    closed = true;
                }

                continue;
            }

            Vector3d[] clipped = ClipBehind(face, plane, cap);
            if (clipped.Length >= 3)
            {
                kept.Add(clipped);
            }
        }

        if (!closed && cap.Count >= 3 && Order(cap, plane.Normal) is { Length: >= 3 } closing)
        {
            kept.Add(closing);
        }

        return new ConvexCell(kept);
    }

    /// <summary>Gets the faces cut into triangles, each counter-clockwise seen from outside.</summary>
    /// <returns>The triangles.</returns>
    public IEnumerable<(Vector3d A, Vector3d B, Vector3d C)> Triangles()
    {
        foreach (Vector3d[] face in Faces)
        {
            for (int i = 1; i + 1 < face.Length; i++)
            {
                yield return (face[0], face[i], face[i + 1]);
            }
        }
    }

    private static Vector3d Normal(Vector3d[] face)
    {
        Vector3d sum = Vector3d.Zero;
        for (int i = 1; i + 1 < face.Length; i++)
        {
            sum += Vector3d.Cross(face[i] - face[0], face[i + 1] - face[0]);
        }

        return sum;
    }

    private static Vector3d[] ClipBehind(Vector3d[] face, Plane3 plane, List<Vector3d> cap)
    {
        List<Vector3d> output = new(face.Length + 2);
        for (int i = 0; i < face.Length; i++)
        {
            Vector3d a = face[i], b = face[(i + 1) % face.Length];
            double da = plane.Side(a), db = plane.Side(b);
            bool aIn = da <= Epsilon, bIn = db <= Epsilon;
            if (aIn)
            {
                output.Add(a);
                if (Math.Abs(da) <= Epsilon)
                {
                    cap.Add(a);
                }
            }

            if (aIn != bIn && Math.Abs(da - db) > double.Epsilon)
            {
                Vector3d hit = a + ((b - a) * (da / (da - db)));
                output.Add(hit);
                cap.Add(hit);
            }
        }

        return [.. output];
    }

    // The cap's points, deduplicated and wound counter-clockwise seen from the plane's front (outside the kept part).
    private static Vector3d[] Order(List<Vector3d> points, Vector3d normal)
    {
        List<Vector3d> unique = [];
        foreach (Vector3d p in points)
        {
            if (!unique.Any(q => Vector3d.DistanceSquared(p, q) < 1e-10))
            {
                unique.Add(p);
            }
        }

        if (unique.Count < 3)
        {
            return [];
        }

        Vector3d centre = unique.Aggregate(Vector3d.Zero, static (s, p) => s + p) / unique.Count;
        Vector3d u = (unique[0] - centre).Normalized();
        Vector3d w = Vector3d.Cross(normal, u);
        return [.. unique.OrderBy(p => Math.Atan2(Vector3d.Dot(p - centre, w), Vector3d.Dot(p - centre, u)))];
    }
}
