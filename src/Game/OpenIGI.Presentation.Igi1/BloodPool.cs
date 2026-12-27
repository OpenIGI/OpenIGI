using OpenIGI.Core.Numerics;

namespace OpenIGI.Presentation.Igi1;

// Sample the collision floor once and subdivide its triangles for the flow solver.
internal sealed class BloodPool
{
    internal readonly record struct Sample(Vector3d Point, float U, float V);
    internal readonly List<Sample> Corners = [];
    internal Vector3d Origin { get; private init; }
    internal long Born { get; private init; }

    internal object? Owner { get; private init; }
    internal BloodFilm Film { get; } = new();
    internal readonly record struct Stream(Vector3d Source, double Height, float Amount, long Start);
    internal List<Stream> Streams { get; } = [];
    private Vector3d _major;
    private Vector3d _minor;

    internal bool Feed(Vector3d point, float amount, double height = 0, long tick = 0)
    {
        Vector3d offset = point - Origin;
        int x = (int)Math.Round(Vector3d.Dot(offset, _major) / BloodFilm.Spacing);
        int y = (int)Math.Round(Vector3d.Dot(offset, _minor) / BloodFilm.Spacing);
        // A raised wound drains through the body before falling from its underside.
        // Leave the same flight time in the source queue as the falling beads show.
        double fall = Math.Clamp(height - 0.1, 0, 0.55);
        int delay = (int)Math.Ceiling(30 * Math.Sqrt(2 * fall / 9.81));
        float before = Film.SuppliedMl;
        if (Math.Abs(x) > BloodFilm.Side / 2 || Math.Abs(y) > BloodFilm.Side / 2
            || !Film.Feed(BloodFilm.Centre + x + (BloodFilm.Side * y), amount * 450, delay))
        {
            return false;
        }

        if (fall > 0.035 && Film.SuppliedMl > before)
        {
            Streams.Add(new(point + (Vector3d.UnitZ * fall), fall, Film.SuppliedMl - before, tick));
        }

        return true;
    }

    internal static BloodPool? Place(Vector3d source, long tick, float amount, Func<Vector3d, Vector3d?> floor, object? owner = null)
    {
        if (floor(source) is not { } centre || centre.Z > source.Z + 0.06 || source.Z - centre.Z > 0.55)
        {
            return null;
        }

        const int half = 6;
        const int side = (2 * half) + 1;
        double angle = ((centre.X * 13) + (centre.Y * 7)) % Math.Tau;
        Vector3d major = new(Math.Cos(angle), Math.Sin(angle), 0);
        Vector3d minor = Vector3d.Cross(Vector3d.UnitZ, major);
        const double radius = 0.6;
        BloodPool pool = new()
        {
            Origin = centre, Born = tick, Owner = owner,
            _major = major, _minor = minor,
        };
        Sample?[] grid = new Sample?[side * side];
        // Expand in rings. A tile beyond a stair or a void must not reappear on the other side.
        for (int ring = 0; ring <= half; ring++)
        {
            for (int y = -ring; y <= ring; y++)
            {
                for (int x = -ring; x <= ring; x++)
                {
                    if (Math.Max(Math.Abs(x), Math.Abs(y)) != ring)
                    {
                        continue;
                    }

                    int i = ((y + half) * side) + x + half;
                    int parent = i - Math.Sign(x) - (Math.Sign(y) * side);
                    if (ring > 0 && !grid[parent].HasValue)
                    {
                        continue;
                    }

                    float u = (float)x / half;
                    float v = (float)y / half;
                    Vector3d probe = centre + (major * (radius * u)) + (minor * (radius * v));
                    Vector3d? sample = ring == 0 ? centre : floor(probe);
                    if (sample is not { } p || (ring > 0 && Math.Abs(p.Z - grid[parent]!.Value.Point.Z) > 0.043))
                    {
                        continue;
                    }

                    grid[i] = new(p, (u + 1) * 0.5f, (v + 1) * 0.5f);
                }
            }
        }

        for (int y = 0; y + 1 < side; y++)
        {
            for (int x = 0; x + 1 < side; x++)
            {
                int i = (y * side) + x;
                Add(i, i + 1, i + side);
                Add(i + 1, i + side + 1, i + side);
            }
        }

        return pool.Corners.Count > 0 && pool.Feed(centre, amount, source.Z - centre.Z, tick) ? pool : null;

        void Add(int i, int j, int k)
        {
            if (grid[i] is { } a && grid[j] is { } b && grid[k] is { } c
                && Math.Abs(a.Point.Z - b.Point.Z) < 0.047 && Math.Abs(b.Point.Z - c.Point.Z) < 0.047
                && Math.Abs(c.Point.Z - a.Point.Z) < 0.047)
            {
                pool.Corners.Add(a);
                pool.Corners.Add(b);
                pool.Corners.Add(c);

                const int subdivisions = (BloodFilm.Side - 1) / (side - 1);
                for (int u = 0; u <= subdivisions; u++)
                {
                    for (int v = 0; v <= subdivisions - u; v++)
                    {
                        int w = subdivisions - u - v;
                        int x = ((i % side) * w) + ((j % side) * u) + ((k % side) * v);
                        int y = ((i / side) * w) + ((j / side) * u) + ((k / side) * v);
                        double z = (((a.Point.Z - centre.Z) * w) + ((b.Point.Z - centre.Z) * u)
                            + ((c.Point.Z - centre.Z) * v)) / subdivisions;
                        float relief = BloodStains.Noise(x * 0.71f, y * 0.71f) * 0.00065f;
                        pool.Film.SetFloor((y * BloodFilm.Side) + x, (float)z + relief);
                    }
                }
            }
        }
    }
}
