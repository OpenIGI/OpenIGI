using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.Geometry;

/// <summary>Convex polygons cut by planes: what a face is split into on its way down a tree of planes.</summary>
public static class Polygons
{
    /// <summary>How near a plane a point counts as on it, in map units.</summary>
    public const double OnPlane = 1e-4;

    /// <summary>Where a polygon lies against a plane.</summary>
    public enum Placing
    {
        /// <summary>Wholly in front.</summary>
        Front,

        /// <summary>Wholly behind.</summary>
        Back,

        /// <summary>In the plane itself.</summary>
        On,

        /// <summary>Across it.</summary>
        Across,
    }

    /// <summary>Gets where a polygon lies against a plane.</summary>
    /// <param name="polygon">The polygon.</param>
    /// <param name="plane">The plane.</param>
    /// <returns>Where it lies.</returns>
    public static Placing Place(IReadOnlyList<Vector3d> polygon, Plane3 plane)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        bool front = false, back = false;
        foreach (Vector3d p in polygon)
        {
            double d = plane.Side(p);
            front |= d > OnPlane;
            back |= d < -OnPlane;
        }

        return (front, back) switch
        {
            (true, true) => Placing.Across,
            (true, false) => Placing.Front,
            (false, true) => Placing.Back,
            _ => Placing.On,
        };
    }

    /// <summary>Cuts a convex polygon in two by a plane.</summary>
    /// <param name="polygon">The polygon, its corners in order.</param>
    /// <param name="plane">The plane.</param>
    /// <returns>The part in front and the part behind, each in the polygon's own winding; either may have under three corners.</returns>
    public static (Vector3d[] Front, Vector3d[] Back) Split(IReadOnlyList<Vector3d> polygon, Plane3 plane)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        List<Vector3d> front = [], back = [];
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector3d a = polygon[i], b = polygon[(i + 1) % polygon.Count];
            double da = plane.Side(a), db = plane.Side(b);
            if (da >= -OnPlane)
            {
                front.Add(a);
            }

            if (da <= OnPlane)
            {
                back.Add(a);
            }

            if ((da > OnPlane && db < -OnPlane) || (da < -OnPlane && db > OnPlane))
            {
                Vector3d hit = a + ((b - a) * (da / (da - db)));
                front.Add(hit);
                back.Add(hit);
            }
        }

        return ([.. front], [.. back]);
    }

    /// <summary>Gets a polygon's normal, the length of twice its area.</summary>
    /// <param name="polygon">The polygon.</param>
    /// <returns>Its normal, along its counter-clockwise front.</returns>
    public static Vector3d Normal(IReadOnlyList<Vector3d> polygon)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        Vector3d sum = Vector3d.Zero;
        for (int i = 1; i + 1 < polygon.Count; i++)
        {
            sum += Vector3d.Cross(polygon[i] - polygon[0], polygon[i + 1] - polygon[0]);
        }

        return sum;
    }
}
