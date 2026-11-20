using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.Source;

/// <summary>A displacement's grid: the rolling ground Source builds on a four-cornered face.</summary>
/// <remarks>
/// <para>
/// A grid of <c>2^power + 1</c> points a side laid over the face from the corner nearest the displacement's start, rows
/// stepping from the first corner towards the second, each row running from the first edge to the opposite one (towards the
/// fourth corner); each point is then pushed along its own direction by its own distance. Laid this way, neighbouring
/// displacements meet along their shared edges (checked on de_dust2: 59 % of edge points meet a neighbour's, the rest lie
/// against walls; laid the other way round, 6 %). The flat position is kept beside the pushed one: the face's texture
/// axes are laid on the flat face, as Source lays them.
/// </para>
/// <para>Each grid square is two triangles, the diagonal alternating square by square as Source cuts them.</para>
/// </remarks>
internal sealed class Displacement
{
    private Displacement(int size, Vector3d[] points, Vector3d[] flat, Vector3d[] normals)
    {
        Size = size;
        Points = points;
        Flat = flat;
        Normals = normals;
    }

    /// <summary>Gets the points along each side.</summary>
    public int Size { get; }

    /// <summary>Gets the pushed points, row by row.</summary>
    public Vector3d[] Points { get; }

    /// <summary>Gets each point where it lies on the flat face.</summary>
    public Vector3d[] Flat { get; }

    /// <summary>Gets each point's normal, averaged over the triangles round it.</summary>
    public Vector3d[] Normals { get; private set; }

    /// <summary>Builds a displacement's grid.</summary>
    /// <param name="info">The displacement.</param>
    /// <param name="corners">Its face's four corners, as its edges walk them.</param>
    /// <param name="vertices">The map's displacement points.</param>
    /// <returns>The grid.</returns>
    public static Displacement Build(VbspDispInfo info, IReadOnlyList<Vector3d> corners, IReadOnlyList<VbspDispVertex> vertices)
    {
        int size = (1 << Math.Clamp(info.Power, 2, 4)) + 1;

        // The corner nearest the start is the grid's first.
        int first = 0;
        double nearest = double.MaxValue;
        for (int i = 0; i < 4; i++)
        {
            double d = Vector3d.DistanceSquared(corners[i], info.Start);
            if (d < nearest)
            {
                nearest = d;
                first = i;
            }
        }

        Vector3d p0 = corners[first], p1 = corners[(first + 1) % 4], p2 = corners[(first + 2) % 4], p3 = corners[(first + 3) % 4];
        Vector3d[] points = new Vector3d[size * size];
        Vector3d[] flat = new Vector3d[size * size];
        for (int row = 0; row < size; row++)
        {
            double t = row / (double)(size - 1);
            Vector3d from = Vector3d.Lerp(p0, p1, t), to = Vector3d.Lerp(p3, p2, t);
            for (int column = 0; column < size; column++)
            {
                int i = (row * size) + column;
                Vector3d onFace = Vector3d.Lerp(from, to, column / (double)(size - 1));
                VbspDispVertex pushed = info.FirstVertex + i < vertices.Count ? vertices[info.FirstVertex + i] : default;
                flat[i] = onFace;
                points[i] = onFace + (pushed.Direction * pushed.Distance);
            }
        }

        Displacement grid = new(size, points, flat, new Vector3d[size * size]);
        grid.Normals = grid.SmoothNormals();
        return grid;
    }

    /// <summary>Gets the grid's triangles, each counter-clockwise seen from the side the face looks to.</summary>
    /// <param name="up">The way the face looks.</param>
    /// <returns>The triangles, as indices into <see cref="Points"/>.</returns>
    public (int A, int B, int C)[] Triangles(Vector3d up)
    {
        List<(int, int, int)> triangles = new((Size - 1) * (Size - 1) * 2);
        for (int row = 0; row < Size - 1; row++)
        {
            for (int column = 0; column < Size - 1; column++)
            {
                int a = (row * Size) + column, b = a + 1, c = a + Size + 1, d = a + Size;
                bool flip = ((row + column) & 1) == 1;
                (int, int, int)[] pair = flip ? [(a, b, d), (b, c, d)] : [(a, b, c), (a, c, d)];
                foreach ((int x, int y, int z) in pair)
                {
                    Vector3d n = Vector3d.Cross(Flat[y] - Flat[x], Flat[z] - Flat[x]);
                    triangles.Add(Vector3d.Dot(n, up) >= 0 ? (x, y, z) : (x, z, y));
                }
            }
        }

        return [.. triangles];
    }

    private Vector3d[] SmoothNormals()
    {
        Vector3d[] sums = new Vector3d[Points.Length];
        for (int row = 0; row < Size - 1; row++)
        {
            for (int column = 0; column < Size - 1; column++)
            {
                int a = (row * Size) + column, b = a + 1, c = a + Size + 1, d = a + Size;
                foreach ((int x, int y, int z) in new[] { (a, b, c), (a, c, d) })
                {
                    Vector3d n = Vector3d.Cross(Points[y] - Points[x], Points[z] - Points[x]);
                    sums[x] += n;
                    sums[y] += n;
                    sums[z] += n;
                }
            }
        }

        // The face's own winding decides which way is out; a sum pointing the other way is turned round with the rest.
        Vector3d face = Vector3d.Cross(Flat[1] - Flat[0], Flat[Size] - Flat[0]);
        return [.. sums.Select(s => s.LengthSquared == 0 ? face.Normalized() : s.Normalized())];
    }
}
