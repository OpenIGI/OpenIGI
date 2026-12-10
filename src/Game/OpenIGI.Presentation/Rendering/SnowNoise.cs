namespace OpenIGI.Presentation.Rendering;

/// <summary>
/// Smooth value noise over the world, the one the snow's dunes and the ragged edges of its tracks are drawn from:
/// the same everywhere it is asked, so a tile built twice or a print laid again comes out the same.
/// </summary>
public static class SnowNoise
{
    /// <summary>Noise at a point on a unit lattice, nought to one, smooth between the lattice points.</summary>
    /// <param name="x">The point's X, in lattice cells.</param>
    /// <param name="y">Its Y.</param>
    /// <returns>Nought to one.</returns>
    public static double At(double x, double y)
    {
        double fx = Math.Floor(x);
        double fy = Math.Floor(y);
        double tx = x - fx;
        double ty = y - fy;
        tx = tx * tx * (3.0 - (2.0 * tx));
        ty = ty * ty * (3.0 - (2.0 * ty));
        int ix = (int)fx;
        int iy = (int)fy;
        double a = Hash(ix, iy);
        double b = Hash(ix + 1, iy);
        double c = Hash(ix, iy + 1);
        double d = Hash(ix + 1, iy + 1);
        return (((a * (1.0 - tx)) + (b * tx)) * (1.0 - ty)) + (((c * (1.0 - tx)) + (d * tx)) * ty);
    }

    /// <summary>Three octaves of <see cref="At"/>, each half the size and half the weight of the last.</summary>
    /// <param name="x">The point's X, in cells of the broadest octave.</param>
    /// <param name="y">Its Y.</param>
    /// <returns>Nought to one, about a half.</returns>
    public static double Layered(double x, double y) =>
        (At(x, y) * 0.5714) + (At((x * 2.03) + 11.7, (y * 2.03) - 3.1) * 0.2857) + (At((x * 4.07) - 7.3, (y * 4.07) + 5.9) * 0.1429);

    private static double Hash(int x, int y)
    {
        uint h = unchecked(((uint)x * 0x8DA6B343u) ^ ((uint)y * 0xD8163841u));
        h ^= h >> 13;
        h = unchecked(h * 0x5BD1E995u);
        h ^= h >> 15;
        return (h & 0xFFFFFF) / (double)0xFFFFFF;
    }
}
