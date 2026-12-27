using OpenIGI.Core.Graphics;

namespace OpenIGI.Presentation.Igi1;

// Straight-alpha colour for the forward effects pass.
// Leave a clear border for triangles whose projected UVs extend past the footprint.
internal static class BloodStains
{
    internal const int Size = 256;

    internal enum Layer { Drop, Soak, Tear }

    internal static Bgra32[] Make(Layer layer)
    {
        Bgra32[] pixels = new Bgra32[Size * Size];
        for (int j = 1; j < Size - 1; j++)
        {
            for (int i = 1; i < Size - 1; i++)
            {
                float x = ((i + 0.5f) * 2 / Size) - 1;
                float y = ((j + 0.5f) * 2 / Size) - 1;
                float r = MathF.Sqrt((x * x) + (y * y));
                if (r >= 0.98f)
                {
                    continue;
                }

                float grain = Noise(x * 148, y * 148);
                float fleck = Noise(x * 38, y * 38);
                float fold = Noise(x * 8, y * 8);
                if (layer == Layer.Tear)
                {
                    pixels[(j * Size) + i] = Puncture(x, y, grain, fleck, fold);
                    continue;
                }

                float warp = (Noise(x * 3, y * 3) * 0.32f) + (fold * 0.13f) + (fleck * 0.045f) + (grain * 0.014f);
                float d = r * (1 + warp);
                float edge = Fade(0.98f, 0.82f, r);
                if (layer == Layer.Drop)
                {
                    float wet = Fade(0.82f, 0.49f, d);
                    pixels[(j * Size) + i] = Pixel(53 - (wet * 20), 5, 8, edge * wet * 0.92f);
                }
                else
                {
                    // Wet cloth darkens unevenly. Capillary spread follows the weave,
                    // with a thin run below the entry rather than a circular halo.
                    float weave = Noise(x * 26, y * 98);
                    float u = x + (0.058f * fold) + (0.029f * fleck) + (y * 0.1f);
                    float v = y + (0.051f * weave) + (0.035f * fold);
                    float across = MathF.Abs(u) * (1.3f + (0.4f * warp));
                    float along = MathF.Abs(v) * (y > 0 ? 0.84f : 1.65f);
                    float distance = MathF.Sqrt((across * across) + (along * along)) + (warp * 0.37f);
                    float stain = Fade(0.61f, 0.095f, distance);
                    float fringe = Fade(0.78f, 0.21f, distance + (0.14f * weave));
                    float run = Fade(0.072f, 0.012f, Math.Abs(u + (0.05f * MathF.Sin(y * 10))))
                        * Fade(0.92f, 0.32f, y) * Fade(0.08f, 0.34f, y);
                    float spots = Fade(0.72f, 1.02f, fleck + (fold * 0.57f)) * Fade(0.87f, 0.28f, d);
                    float pigment = (stain * 0.52f) + (fringe * 0.36f) + (run * 0.55f) + (spots * 0.56f);
                    float red = 52 + (fold * 14) + (weave * 7) + (grain * 5);
                    pixels[(j * Size) + i] = Pixel(red, 5, 9, edge * Math.Min(0.94f, pigment));
                }
            }
        }

        return pixels;
    }

    // A small crushed opening with a split extending along the shot. Use broken
    // individual lips and loose threads so the whole outline never lights as a ring.
    private static Bgra32 Puncture(float x, float y, float grain, float fleck, float fold)
    {
        float fibre = Noise(x * 9, y * 112);
        float s = x + (fold * 0.051f) + (fibre * 0.026f);
        float t = y + (0.052f * MathF.Sin(11 * x)) + (fleck * 0.015f) + (fold * 0.037f);
        float taper = Fade(0.59f, 0.09f, Math.Abs(s + 0.046f));
        float half = (0.023f + (0.135f * taper)) * (1 + (0.28f * fleck) + (0.32f * fold));
        float slit = Math.Max(Math.Abs(t) - half, Math.Abs(s) - 0.53f);
        float core = MathF.Sqrt((s * s * 0.60f) + (t * t)) - (0.172f + (fleck * 0.026f));
        float cut = Math.Min(core, slit);
        float hole = Fade(0.009f, -0.02f, cut);
        float lip = Fade(0.092f, 0, cut) * Fade(-0.02f, 0.008f, cut);
        float loose = Fade(0.71f, 0.39f, Math.Abs(x)) * Fade(0.31f, 0.07f, Math.Abs(t))
            * Fade(0.35f, 0.87f, fibre + (0.38f * grain));
        float light = Math.Max(0, (0.4f * fleck) + fold + (t < 0 ? 0.42f : -0.3f));
        float threads = Math.Min(1, (loose * 0.93f) + (light * lip));
        float wet = Fade(0.34f, 0, cut);
        float red = 46 + (27 * wet) + (16 * grain) + (18 * fold);
        return Pixel(float.Lerp(red + (84 * threads), 5, hole),
            float.Lerp(6 + (94 * threads), 2, hole), float.Lerp(8 + (62 * threads), 2, hole),
            Math.Max(hole, Math.Max(threads, (0.82f * wet) + (0.16f * lip))));
    }

    internal static Bgra32 Film(float depth, float slope, int x, int y)
    {
        float grain = Hash(x, y);
        float roughness = Noise(x * 0.23f, y * 0.23f);
        float h = depth * (1 + (0.32f * grain) + (0.46f * roughness));
        float wet = Fade(0.06f, 0.8f, h);
        float thick = Fade(0.3f, 2.4f, h);
        // Only the wet, sloping rim catches a broken highlight.
        float rim = Fade(0.08f, 0.37f, slope) * Fade(0.72f, 0.18f, h);
        float glint = (rim * 31 + (wet * 8)) * Fade(0.05f, 0.84f, roughness + (grain * 0.31f));
        float red = 62 - (thick * 34) + (roughness * 6) + (grain * 4);
        return Pixel(red + glint, 5 + glint, 9 + glint, Fade(0.07f, 0.24f, h) * (0.55f + (0.32f * wet)));
    }

    private static Bgra32 Pixel(float r, float g, float b, float a) =>
        Bgra32.FromRgba(Byte(r), Byte(g), Byte(b), Byte(255 * a));

    private static byte Byte(float x) => (byte)Math.Clamp(x, 0, 255);

    private static float Fade(float start, float end, float value)
    {
        float t = Math.Clamp((value - start) / (end - start), 0, 1);
        return t * t * (3 - (2 * t));
    }

    internal static float Noise(float x, float y)
    {
        int i = (int)MathF.Floor(x);
        int j = (int)MathF.Floor(y);
        float u = Fade(0, 1, x - i);
        float v = Fade(0, 1, y - j);
        return float.Lerp(float.Lerp(Hash(i, j), Hash(i + 1, j), u),
            float.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), u), v);
    }

    private static float Hash(int x, int y)
    {
        uint h = unchecked(((uint)x * 0x9e3779b9u) ^ ((uint)y * 0x85ebca6bu));
        h = unchecked((h ^ (h >> 16)) * 0x7feb352du);
        return ((h ^ (h >> 15)) / 2147483648f) - 1;
    }
}
