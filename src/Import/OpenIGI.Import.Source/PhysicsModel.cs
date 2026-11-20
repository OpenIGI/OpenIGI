using OpenIGI.Core.Numerics;
using static OpenIGI.Import.Source.LittleEndian;

namespace OpenIGI.Import.Source;

/// <summary>The solid a Source model collides with: its <c>.phy</c>'s convex pieces, as triangles in metres in the model's frame.</summary>
/// <remarks>
/// <para>
/// A <c>.phy</c> is a header, then each solid (one for a prop) as its size and a compact surface: a list of convex pieces
/// ("ledges"), each a run of triangles over a shared table of points, then a tree over them. Newer files put a
/// <c>VPHY</c> header before the surface. Points are in metres with the physics engine's axes, Y down where Source's Z is
/// up: Source's (x, y, z) is the physics (x, z, −y).
/// </para>
/// <para>Each piece's triangles are turned to face away from its middle, so every one faces out.</para>
/// </remarks>
internal static class PhysicsModel
{
    private const int VphyHeader = 28;
    private const int SurfaceHeader = 48;
    private const int LedgeHeader = 16;
    private const int TriangleSize = 16;

    /// <summary>Reads a model's solid.</summary>
    /// <param name="phy">The <c>.phy</c>.</param>
    /// <returns>Its triangles, or <see langword="null"/> when the file is not one this reads.</returns>
    public static List<(Vector3d A, Vector3d B, Vector3d C)>? Read(ReadOnlySpan<byte> phy)
    {
        if (phy.Length < 16)
        {
            return null;
        }

        int headerSize = I(phy), solids = I(phy[8..]);
        List<(Vector3d, Vector3d, Vector3d)> triangles = [];
        int at = headerSize;
        for (int s = 0; s < Math.Clamp(solids, 0, 128) && Holds(phy, at, 4); s++)
        {
            int size = I(phy[at..]);
            int start = at + 4;
            if (size <= 0 || !Holds(phy, start, size))
            {
                return null;
            }

            ReadOnlySpan<byte> solid = phy.Slice(start, size);
            int surface = solid.Length >= 4 && I(solid) == 0x59485056 ? VphyHeader : 0;
            if (solid.Length >= VphyHeader && surface > 0 && S(solid[6..]) != 0)
            {
                // Not a compact surface (a MOPP); nothing this reads.
                at = start + size;
                continue;
            }

            if (!ReadSurface(solid, surface, triangles))
            {
                return null;
            }

            at = start + size;
        }

        return triangles;
    }

    private static bool ReadSurface(ReadOnlySpan<byte> solid, int surface, List<(Vector3d, Vector3d, Vector3d)> triangles)
    {
        if (!Holds(solid, surface, SurfaceHeader))
        {
            return false;
        }

        int treeAt = surface + I(solid[(surface + 32)..]);
        int ledge = surface + SurfaceHeader;
        int pointsAt = treeAt > ledge && treeAt <= solid.Length ? treeAt : solid.Length;
        while (ledge + LedgeHeader <= pointsAt)
        {
            int points = ledge + I(solid[ledge..]);
            int count = S(solid[(ledge + 12)..]);
            if (count <= 0 || !Holds(solid, ledge + LedgeHeader, count * (long)TriangleSize) || points <= ledge)
            {
                return count == 0 && triangles.Count > 0;
            }

            pointsAt = Math.Min(pointsAt, points);
            List<(Vector3d, Vector3d, Vector3d)> piece = new(count);
            for (int t = 0; t < count; t++)
            {
                int tri = ledge + LedgeHeader + (t * TriangleSize);
                Vector3d? a = Point(solid, points, I(solid[(tri + 4)..]) & 0xFFFF);
                Vector3d? b = Point(solid, points, I(solid[(tri + 8)..]) & 0xFFFF);
                Vector3d? c = Point(solid, points, I(solid[(tri + 12)..]) & 0xFFFF);
                if (a is null || b is null || c is null)
                {
                    return false;
                }

                piece.Add((a.Value, b.Value, c.Value));
            }

            AddOutwards(piece, triangles);
            ledge += LedgeHeader + (count * TriangleSize);
        }

        return true;
    }

    private static Vector3d? Point(ReadOnlySpan<byte> solid, int points, int index)
    {
        long at = points + (index * 16L);
        if (!Holds(solid, at, 12))
        {
            return null;
        }

        ReadOnlySpan<byte> p = solid[(int)at..];
        return new Vector3d(F(p), F(p[8..]), -F(p[4..]));
    }

    private static void AddOutwards(List<(Vector3d A, Vector3d B, Vector3d C)> piece, List<(Vector3d, Vector3d, Vector3d)> into)
    {
        Vector3d middle = Vector3d.Zero;
        foreach ((Vector3d a, Vector3d b, Vector3d c) in piece)
        {
            middle += a + b + c;
        }

        middle /= Math.Max(1, piece.Count * 3);
        foreach ((Vector3d a, Vector3d b, Vector3d c) in piece)
        {
            Vector3d n = Vector3d.Cross(b - a, c - a);
            into.Add(Vector3d.Dot(n, ((a + b + c) / 3) - middle) >= 0 ? (a, b, c) : (a, c, b));
        }
    }
}
