using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.World;

/// <summary>
/// The level's solid triangles as the world lays them, sorted into squares of ground, so that a roof map of
/// one small piece of the level can be drawn again at a finer grain without walking every placement.
/// </summary>
/// <remarks>
/// <para>
/// The level's own roof map is half a metre a cell, which is as fine as a whole level fits in one texture;
/// it is right for rain, but snow lying white against dark ground shows every cell where a roof edge, a
/// ladder or a ledge clips one. A finer map of the ground round the eye is drawn from these.
/// </para>
/// <para>
/// Corners are held as offsets from one origin in single precision: a level's coordinates run to tens of
/// thousands of metres, where a float's step is millimetres, which is far finer than any cell drawn from them.
/// Read-only once made, so one may be read on another thread; a query keeps its own scratch.
/// </para>
/// </remarks>
public sealed class ShelterTriangles
{
    /// <summary>How wide one square of ground in the index is, in metres.</summary>
    public const double BucketMetres = 16.0;

    private readonly float[] _corners;
    private readonly Dictionary<long, int[]> _buckets;
    private readonly double _originX;
    private readonly double _originY;
    private readonly double _originZ;

    private ShelterTriangles(float[] corners, Dictionary<long, int[]> buckets, double originX, double originY, double originZ)
    {
        _corners = corners;
        _buckets = buckets;
        _originX = originX;
        _originY = originY;
        _originZ = originZ;
    }

    /// <summary>Gets a set that holds nothing.</summary>
    public static ShelterTriangles Empty { get; } = new([], [], 0.0, 0.0, 0.0);

    /// <summary>Gets how many triangles are held.</summary>
    public int Count => _corners.Length / 9;

    /// <summary>Gathers triangles, in world metres, into a set.</summary>
    /// <param name="triangles">Each triangle's three corners.</param>
    /// <returns>The set, indexed.</returns>
    public static ShelterTriangles From(IReadOnlyList<(Vector3d A, Vector3d B, Vector3d C)> triangles)
    {
        ArgumentNullException.ThrowIfNull(triangles);
        if (triangles.Count == 0)
        {
            return Empty;
        }

        Vector3d origin = triangles[0].A;
        float[] corners = new float[triangles.Count * 9];
        Dictionary<long, List<int>> buckets = [];
        for (int t = 0; t < triangles.Count; t++)
        {
            (Vector3d a, Vector3d b, Vector3d c) = triangles[t];
            Put(corners, (t * 9) + 0, a, origin);
            Put(corners, (t * 9) + 3, b, origin);
            Put(corners, (t * 9) + 6, c, origin);

            int lowX = BucketOf(Math.Min(a.X, Math.Min(b.X, c.X)));
            int highX = BucketOf(Math.Max(a.X, Math.Max(b.X, c.X)));
            int lowY = BucketOf(Math.Min(a.Y, Math.Min(b.Y, c.Y)));
            int highY = BucketOf(Math.Max(a.Y, Math.Max(b.Y, c.Y)));
            for (int y = lowY; y <= highY; y++)
            {
                for (int x = lowX; x <= highX; x++)
                {
                    long key = Key(x, y);
                    if (!buckets.TryGetValue(key, out List<int>? list))
                    {
                        list = [];
                        buckets[key] = list;
                    }

                    list.Add(t);
                }
            }
        }

        Dictionary<long, int[]> frozen = new(buckets.Count);
        foreach ((long key, List<int> list) in buckets)
        {
            frozen[key] = [.. list];
        }

        return new ShelterTriangles(corners, frozen, origin.X, origin.Y, origin.Z);

        static void Put(float[] into, int at, Vector3d corner, Vector3d origin)
        {
            into[at] = (float)(corner.X - origin.X);
            into[at + 1] = (float)(corner.Y - origin.Y);
            into[at + 2] = (float)(corner.Z - origin.Z);
        }
    }

    /// <summary>Lists, once each, every triangle that may reach over a rectangle of ground.</summary>
    /// <param name="minX">The rectangle's west edge, in world metres.</param>
    /// <param name="minY">Its south edge.</param>
    /// <param name="maxX">Its east edge.</param>
    /// <param name="maxY">Its north edge.</param>
    /// <param name="into">Cleared, then filled with the triangles' numbers.</param>
    public void Query(double minX, double minY, double maxX, double maxY, List<int> into)
    {
        ArgumentNullException.ThrowIfNull(into);
        into.Clear();
        if (_buckets.Count == 0)
        {
            return;
        }

        HashSet<int> seen = [];
        for (int y = BucketOf(minY); y <= BucketOf(maxY); y++)
        {
            for (int x = BucketOf(minX); x <= BucketOf(maxX); x++)
            {
                if (!_buckets.TryGetValue(Key(x, y), out int[]? list))
                {
                    continue;
                }

                foreach (int t in list)
                {
                    if (seen.Add(t))
                    {
                        into.Add(t);
                    }
                }
            }
        }
    }

    /// <summary>One corner of a triangle, in world metres.</summary>
    /// <param name="triangle">The triangle's number.</param>
    /// <param name="corner">Which corner, nought to two.</param>
    /// <returns>The corner.</returns>
    public Vector3d Corner(int triangle, int corner)
    {
        int at = (triangle * 9) + (corner * 3);
        return new Vector3d(_corners[at] + _originX, _corners[at + 1] + _originY, _corners[at + 2] + _originZ);
    }

    private static int BucketOf(double metres) => (int)Math.Floor(metres / BucketMetres);

    private static long Key(int x, int y) => ((long)x << 32) | (uint)y;
}
