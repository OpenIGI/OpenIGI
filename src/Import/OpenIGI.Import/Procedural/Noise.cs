namespace OpenIGI.Import.Procedural;

/// <summary>
/// Smooth, repeatable noise for shaping ground and scattering things: the same seed and point always give the same value,
/// on every machine, so a generated level is the same wherever it is made again.
/// </summary>
public static class Noise
{
    /// <summary>Value noise at a point: smoothly interpolated random heights on a unit lattice, in [-1, 1].</summary>
    /// <param name="x">X, in lattice cells.</param>
    /// <param name="y">Y, in lattice cells.</param>
    /// <param name="seed">The seed.</param>
    /// <returns>The value.</returns>
    public static double Value(double x, double y, int seed)
    {
        int x0 = (int)Math.Floor(x);
        int y0 = (int)Math.Floor(y);
        double fx = Fade(x - x0);
        double fy = Fade(y - y0);
        double a = Lerp(Lattice(x0, y0, seed), Lattice(x0 + 1, y0, seed), fx);
        double b = Lerp(Lattice(x0, y0 + 1, seed), Lattice(x0 + 1, y0 + 1, seed), fx);
        return Lerp(a, b, fy);
    }

    /// <summary>Fractal noise: octaves of value noise, each finer and fainter, in about [-1, 1].</summary>
    /// <param name="x">X, in metres.</param>
    /// <param name="y">Y, in metres.</param>
    /// <param name="scaleMetres">The size of the largest features.</param>
    /// <param name="octaves">How many layers of detail.</param>
    /// <param name="seed">The seed.</param>
    /// <param name="ridged">Sharp ridges (mountain crests) rather than rounded hills.</param>
    /// <returns>The value.</returns>
    public static double Fractal(double x, double y, double scaleMetres, int octaves, int seed, bool ridged = false)
    {
        double sum = 0.0;
        double amplitude = 1.0;
        double total = 0.0;
        double frequency = 1.0 / Math.Max(scaleMetres, 1e-6);
        for (int i = 0; i < Math.Clamp(octaves, 1, 10); i++)
        {
            double v = Value(x * frequency, y * frequency, seed + (i * 1013));
            sum += amplitude * (ridged ? 1.0 - (2.0 * Math.Abs(v)) : v);
            total += amplitude;
            amplitude *= 0.5;
            frequency *= 2.0;
        }

        return sum / total;
    }

    /// <summary>A repeatable random number in [0, 1) from integers.</summary>
    /// <param name="a">The first integer.</param>
    /// <param name="b">The second integer.</param>
    /// <param name="seed">The seed.</param>
    /// <returns>The number.</returns>
    public static double Hash01(int a, int b, int seed) => (Hash(a, b, seed) & 0xFFFFFF) / (double)0x1000000;

    /// <summary>A smooth fall from 1 at the centre to 0 at the edge: how much of a shape reaches a point.</summary>
    /// <param name="distance">The distance from the centre.</param>
    /// <param name="radius">The full-strength radius.</param>
    /// <param name="falloff">How far beyond it the shape fades out.</param>
    /// <returns>The weight.</returns>
    public static double Falloff(double distance, double radius, double falloff)
    {
        if (distance <= radius)
        {
            return 1.0;
        }

        if (falloff <= 0.0 || distance >= radius + falloff)
        {
            return 0.0;
        }

        double t = 1.0 - ((distance - radius) / falloff);
        return t * t * (3.0 - (2.0 * t));
    }

    private static double Lattice(int x, int y, int seed) => (Hash01(x, y, seed) * 2.0) - 1.0;

    private static uint Hash(int a, int b, int seed)
    {
        unchecked
        {
            uint h = (uint)seed * 0x9E3779B1u;
            h ^= (uint)a * 0x85EBCA6Bu;
            h = (h << 13) | (h >> 19);
            h ^= (uint)b * 0xC2B2AE35u;
            h ^= h >> 16;
            h *= 0x7FEB352Du;
            h ^= h >> 15;
            h *= 0x846CA68Bu;
            h ^= h >> 16;
            return h;
        }
    }

    private static double Fade(double t) => t * t * t * ((t * ((t * 6.0) - 15.0)) + 10.0);

    private static double Lerp(double a, double b, double t) => a + ((b - a) * t);
}
