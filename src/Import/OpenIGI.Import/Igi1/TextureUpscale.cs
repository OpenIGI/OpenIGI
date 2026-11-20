using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;

namespace OpenIGI.Import.Igi1;

/// <summary>Enlarges a small picture smoothly: what a 2000 game's 128-texel wall is given before the remastered look draws it.</summary>
/// <remarks>
/// <para>
/// The remastered look draws the game's own textures from an upscaled pack and derives each surface's relief from the picture.
/// A source map's pictures are as small as their game made them (Half-Life's are 64 to 256 texels), so drawn as they are the
/// relief is derived texel by texel and every texel stands out as a block. Enlarged here first -- Catmull-Rom, the picture
/// wrapping round its edges as it repeats on a wall -- the relief follows the picture's shapes instead.
/// </para>
/// <para>A cut-out's alpha is enlarged the same way and cut again at half, so a fence stays a fence with clean edges.</para>
/// </remarks>
public static class TextureUpscale
{
    /// <summary>Gets how many times larger a picture is made: to reach a size, by doubling, no more than four times.</summary>
    /// <param name="width">Its width.</param>
    /// <param name="height">Its height.</param>
    /// <param name="reach">The side it should reach; nought or less for none.</param>
    /// <returns>1, 2 or 4.</returns>
    public static int FactorFor(int width, int height, int reach)
    {
        int factor = 1;
        while (factor < 4 && Math.Max(width, height) * factor < reach)
        {
            factor *= 2;
        }

        return factor;
    }

    /// <summary>Enlarges a picture.</summary>
    /// <param name="image">The picture.</param>
    /// <param name="factor">How many times larger.</param>
    /// <returns>The enlarged picture; the same one for a factor of 1.</returns>
    public static TextureImage Enlarge(TextureImage image, int factor)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (factor <= 1)
        {
            return image;
        }

        int w = image.Width, h = image.Height, ow = w * factor, oh = h * factor;
        ReadOnlySpan<Bgra32> source = image.Pixels;
        bool cutOut = false;
        foreach (Bgra32 p in source)
        {
            if (p.A < 255)
            {
                cutOut = true;
                break;
            }
        }

        Bgra32[] output = new Bgra32[ow * oh];
        Span<float> wx = stackalloc float[4];
        Span<float> wy = stackalloc float[4];
        for (int y = 0; y < oh; y++)
        {
            float sy = ((y + 0.5f) / factor) - 0.5f;
            int y0 = (int)MathF.Floor(sy);
            Weights(sy - y0, wy);
            for (int x = 0; x < ow; x++)
            {
                float sx = ((x + 0.5f) / factor) - 0.5f;
                int x0 = (int)MathF.Floor(sx);
                Weights(sx - x0, wx);
                float b = 0, g = 0, r = 0, a = 0;
                for (int j = 0; j < 4; j++)
                {
                    int row = Wrap(y0 - 1 + j, h) * w;
                    for (int i = 0; i < 4; i++)
                    {
                        Bgra32 p = source[row + Wrap(x0 - 1 + i, w)];
                        float k = wx[i] * wy[j];
                        b += p.B * k;
                        g += p.G * k;
                        r += p.R * k;
                        a += p.A * k;
                    }
                }

                byte alpha = cutOut ? (a >= 127.5f ? (byte)255 : (byte)0) : Clamp(a);
                output[(y * ow) + x] = new Bgra32(Clamp(b), Clamp(g), Clamp(r), alpha);
            }
        }

        return TextureImage.FromPixels(ow, oh, output);
    }

    // Catmull-Rom's four weights at a fraction between the second and third sample.
    private static void Weights(float t, Span<float> w)
    {
        float t2 = t * t, t3 = t2 * t;
        w[0] = 0.5f * (-t3 + (2 * t2) - t);
        w[1] = 0.5f * ((3 * t3) - (5 * t2) + 2);
        w[2] = 0.5f * ((-3 * t3) + (4 * t2) + t);
        w[3] = 0.5f * (t3 - t2);
    }

    private static int Wrap(int i, int n) => ((i % n) + n) % n;

    private static byte Clamp(float v) => (byte)Math.Clamp((int)MathF.Round(v), 0, 255);
}
