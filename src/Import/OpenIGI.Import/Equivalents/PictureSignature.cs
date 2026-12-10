using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;

namespace OpenIGI.Import.Equivalents;

/// <summary>
/// What a picture looks like, in a handful of numbers: its colour, how much it varies, which hues it is made of, how busy it
/// is, and whether it has holes. What two pictures are compared by when one is to stand in for the other.
/// </summary>
/// <param name="L">Mean lightness, CIE L* (0 to 100).</param>
/// <param name="A">Mean green-red, CIE a*.</param>
/// <param name="B">Mean blue-yellow, CIE b*.</param>
/// <param name="Spread">How much the lightness varies: its standard deviation.</param>
/// <param name="Hues">The share of the picture's colour in each of eight hue sectors, red first; grey adds to none.</param>
/// <param name="Grey">The share of the picture that is nearly grey.</param>
/// <param name="Detail">How busy it is: the mean lightness step between neighbouring texels, sampled at 64 x 64.</param>
/// <param name="Holes">The share of texels cut out (alpha under half).</param>
public sealed record PictureSignature(double L, double A, double B, double Spread, double[] Hues, double Grey, double Detail, double Holes)
{
    private const int Sample = 64;
    private const double GreyChroma = 8;

    /// <summary>Gets whether the picture has holes enough to be a cut-out (a fence, a grate, leaves).</summary>
    public bool IsCutOut => Holes > 0.02;

    /// <summary>Measures a picture.</summary>
    /// <param name="image">The picture.</param>
    /// <returns>Its signature.</returns>
    public static PictureSignature Of(TextureImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        ReadOnlySpan<Bgra32> pixels = image.Pixels;
        int w = image.Width, h = image.Height;

        // Sampled to a fixed grid, nearest texel, so a picture's size never changes what it is measured as.
        double[] lightness = new double[Sample * Sample];
        double sumL = 0, sumA = 0, sumB = 0, grey = 0, holes = 0, chromaTotal = 0;
        double[] hues = new double[8];
        for (int y = 0; y < Sample; y++)
        {
            for (int x = 0; x < Sample; x++)
            {
                Bgra32 p = pixels[(Math.Min(h - 1, y * h / Sample) * w) + Math.Min(w - 1, x * w / Sample)];
                if (p.A < 128)
                {
                    holes++;
                }

                (double l, double a, double b) = Lab(p);
                lightness[(y * Sample) + x] = l;
                sumL += l;
                sumA += a;
                sumB += b;
                double chroma = Math.Sqrt((a * a) + (b * b));
                if (chroma < GreyChroma)
                {
                    grey++;
                }
                else
                {
                    double hue = Math.Atan2(b, a);
                    int sector = (int)Math.Floor(((hue < 0 ? hue + (2 * Math.PI) : hue) / (2 * Math.PI)) * 8) % 8;
                    hues[sector] += chroma;
                    chromaTotal += chroma;
                }
            }
        }

        const double count = Sample * Sample;
        double meanL = sumL / count;
        double spread = Math.Sqrt(lightness.Sum(v => (v - meanL) * (v - meanL)) / count);
        double detail = 0;
        for (int y = 0; y < Sample; y++)
        {
            for (int x = 0; x < Sample; x++)
            {
                double here = lightness[(y * Sample) + x];
                detail += Math.Abs(here - lightness[(y * Sample) + ((x + 1) % Sample)]) + Math.Abs(here - lightness[(((y + 1) % Sample) * Sample) + x]);
            }
        }

        return new PictureSignature(
            meanL,
            sumA / count,
            sumB / count,
            spread,
            [.. hues.Select(v => chromaTotal > 0 ? v / chromaTotal : 0)],
            grey / count,
            detail / (2 * count),
            holes / count);
    }

    /// <summary>Gets how unlike another picture this one is: nought for the same, larger the further apart.</summary>
    /// <param name="other">The other picture.</param>
    /// <returns>The distance, in roughly colour-difference units.</returns>
    /// <remarks>
    /// The mean colour's difference (CIE76) weighs most; then the hue mix, the variation and the busyness, each scaled so that
    /// an unmistakable difference in it counts about as much as an unmistakable difference in colour.
    /// </remarks>
    public double DistanceTo(PictureSignature other)
    {
        ArgumentNullException.ThrowIfNull(other);
        double colour = Math.Sqrt(Math.Pow(L - other.L, 2) + Math.Pow(A - other.A, 2) + Math.Pow(B - other.B, 2));
        double hueMix = 0;
        for (int i = 0; i < Hues.Length; i++)
        {
            hueMix += Math.Abs(Hues[i] - other.Hues[i]);
        }

        hueMix = (hueMix * (1 - Math.Max(Grey, other.Grey))) + Math.Abs(Grey - other.Grey);
        return colour + (12 * hueMix) + (0.6 * Math.Abs(Spread - other.Spread)) + (1.2 * Math.Abs(Detail - other.Detail)) + (40 * Math.Abs(Holes - other.Holes));
    }

    // sRGB to CIE L*a*b*, D65.
    private static (double L, double A, double B) Lab(Bgra32 p)
    {
        double r = Linear(p.R), g = Linear(p.G), b = Linear(p.B);
        double x = ((0.4124 * r) + (0.3576 * g) + (0.1805 * b)) / 0.95047;
        double y = (0.2126 * r) + (0.7152 * g) + (0.0722 * b);
        double z = ((0.0193 * r) + (0.1192 * g) + (0.9505 * b)) / 1.08883;
        double fx = F(x), fy = F(y), fz = F(z);
        return ((116 * fy) - 16, 500 * (fx - fy), 200 * (fy - fz));

        static double Linear(byte c)
        {
            double v = c / 255.0;
            return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }

        static double F(double t) => t > 0.008856 ? Math.Cbrt(t) : (7.787 * t) + (16.0 / 116);
    }
}
