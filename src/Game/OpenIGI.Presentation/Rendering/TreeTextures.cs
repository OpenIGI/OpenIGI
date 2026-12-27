using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Shared source for the HD pack's tree maps and the runtime fallback for older packs.</summary>
internal static class TreeTextures
{
    internal static (TextureImage Colour, Bgra32[] Detail) Bark()
    {
        const int size = 512;
        var pixels = new Bgra32[size * size];
        var height = new float[pixels.Length];
        var detail = new Bgra32[pixels.Length];
        Random rng = new(571);
        var noise = new float[256 * 256];
        for (int i = 0; i < noise.Length; ++i)
        {
            noise[i] = (2 * rng.NextSingle()) - 1;
        }

        // Wrap each octave independently so that fissures cross both tile edges.
        float Grain(float u, float v, int width, int height)
        {
            float x = u * width;
            float y = v * height;
            int ix = (int)MathF.Floor(x);
            int iy = (int)MathF.Floor(y);
            float tx = x - ix;
            float ty = y - iy;
            tx *= tx * (3 - (2 * tx));
            ty *= ty * (3 - (2 * ty));
            int left = ix & (width - 1);
            int right = (ix + 1) & (width - 1);
            int top = (iy & (height - 1)) * 256;
            int bottom = ((iy + 1) & (height - 1)) * 256;
            return float.Lerp(float.Lerp(noise[top + left], noise[top + right], tx),
                float.Lerp(noise[bottom + left], noise[bottom + right], tx), ty);
        }

        for (int y = 0; y < size; ++y)
        {
            for (int x = 0; x < size; ++x)
            {
                float v = (float)y / size;
                float u = (float)x / size;
                float warp = (0.019f * Grain(u, v, 8, 4)) + (0.006f * Grain(u, v, 32, 16))
                    + (0.0025f * Grain(u, v, 128, 64));
                u += warp;
                float plate = Grain(u, v, 32, 8);
                float fibre = Grain(u, v, 128, 32);
                float split = MathF.Abs(plate + (0.27f * fibre) + (0.08f * Grain(u, v, 256, 128)));
                float fissure = MathF.Max(0, 1 - (split * 6));
                float mottling = Grain(u, v, 16, 16);
                float grain = Grain(u, v, 256, 64);
                float tone = 73 + (14 * plate) + (11 * fibre) + (10 * mottling)
                    + (11 * grain) - (33 * fissure) + rng.Next(-10, 11);
                tone = Math.Clamp(tone, 18, 150);
                int index = (y * size) + x;
                pixels[index] = new Bgra32((byte)(tone * (0.76f + (0.07f * mottling))),
                    (byte)(tone * 0.89f), (byte)tone, 255);
                // Raised plates and recessed, rough cracks. Keep colour mottling out
                // of the height field so that the normal follows the wood grain.
                height[index] = (0.48f * plate) + (0.16f * fibre) + (0.075f * grain) - (0.52f * fissure);
            }
        }

        float At(int x, int y) => height[((y & (size - 1)) * size) + (x & (size - 1))];
        for (int y = 0; y < size; ++y)
        {
            for (int x = 0; x < size; ++x)
            {
                float dx = (At(x - 1, y) - At(x + 1, y)) * 0.46f;
                float dy = (At(x, y - 1) - At(x, y + 1)) * 0.46f;
                float scale = 127 / MathF.Sqrt(1 + (dx * dx) + (dy * dy));
                byte roughness = (byte)Math.Clamp(211 - (43 * At(x, y)), 184, 246);
                detail[(y * size) + x] = new Bgra32(roughness, (byte)(128 + (dy * scale)), (byte)(128 + (dx * scale)), 0);
            }
        }

        return (TextureImage.FromPixels(size, size, pixels).WithMipChain(), detail);
    }

    internal static TextureImage Spray(bool pine)
    {
        const int size = 512;
        var pixels = new Bgra32[size * size];
        var rng = new Random(pine ? 874 : 327);
        var twig = new Bgra32(48, 62, 69, 255);

        // Tapered, two-tone leaves with a lighter edge on one side of the midrib.
        void Stroke(float x, float y, float dx, float dy, float width, Bgra32 colour, bool leaf = false)
        {
            float length = MathF.Sqrt((dx * dx) + (dy * dy));
            float inverse = 1 / length;
            for (float t = 0; t < length; t += 0.64f)
            {
                float f = t * inverse;
                float breadth = width * MathF.Sqrt(4 * f * (1 - f));
                if (leaf)
                {
                    // A broad base, serrated margin and pointed tip.
                    breadth *= (1.32f - (0.72f * f)) * (0.94f + (0.06f * MathF.Cos(t * 2.4f)));
                }

                for (float s = -breadth; s <= breadth; s += 0.75f)
                {
                    int px = (int)(x + (dx * f) - (dy * inverse * s));
                    int py = (int)(y + (dy * f) + (dx * inverse * s));
                    if (px > 1 && px < size - 2 && py > 1 && py < size - 2)
                    {
                        pixels[(py * size) + px] = s < 0 ? colour :
                            new Bgra32((byte)(colour.B * 0.81f), (byte)(colour.G * 0.85f), (byte)(colour.R * 0.83f), 255);
                    }
                }
            }
        }

        // The centre twig meanders inside the spray, with a straight attachment
        // at the root and a finer tip. All side branches start on this centreline.
        static float Spine(float y) => 256 + (MathF.Sin((512 - y) * 0.023f) * 7);
        for (int y = 520; y > 24; y -= 16)
        {
            Stroke(Spine(y), y + 3, Spine(y - 16) - Spine(y), -22, 1.4f + (y * 0.008f), twig);
        }
        int sprays = pine ? 23 : 14;
        for (int k = 0; k < sprays; ++k)
        {
            float t = (k + rng.NextSingle()) / sprays;
            float y = 470 - (400 * t);
            float reach = pine ? 1 - (0.74f * t) : MathF.Sqrt(1 - MathF.Pow((t * 1.65f) - 0.74f, 2));
            float side = (k % 2 == 0 ? 1 : -1) * reach * rng.Next(143, 207);
            float rise = -rng.Next(32, 95) * (1 - (t * 0.7f));
            Stroke(Spine(y), y, side, rise, 2.4f, twig);
            int shoots = rng.Next(9, 15);
            for (int j = 0; j < shoots; ++j)
            {
                float along = (j + rng.NextSingle()) / shoots;
                float x0 = Spine(y) + (along * side);
                float y0 = y + (along * rise);
                float dx = (side * 0.17f) + rng.Next(-21, 21);
                float dy = (j % 2 == 0 ? -1 : 1) * rng.Next(19, 57) * (1 - (0.32f * t));
                Stroke(x0, y0, dx, dy, 1.3f, twig);
                int blades = pine ? 22 : rng.Next(4, 8);
                float direction = MathF.Atan2(dy, dx);
                int cluster = rng.Next(-14, 14) + (int)(along * 13);
                for (int b = 0; b < blades; ++b)
                {
                    // Alternate leaves along the shoot and narrow the angle
                    // towards the tip, with a terminal leaf along the midrib.
                    float f = pine ? ((b / 2) * 2f + 0.5f) / blades : (b + rng.NextSingle()) / blades;
                    float sign = b % 2 == 0 ? 1 : -1;
                    // Needles start in pairs, sweeping inwards at the bud. Broad
                    // leaves alternate with space for a short stalk and a midrib.
                    float sweep = pine ? (1.26f - (0.91f * f)) : (1 - f) * 1.48f;
                    float angle = direction + (sign * sweep * (0.74f + (rng.NextSingle() * 0.56f)));
                    float length = pine ? rng.Next(12, 26) : rng.Next(20, 36);
                    int green = (pine ? 93 : 81) + cluster + (int)(f * 21) + rng.Next(-10, 15);
                    var colour = pine
                        ? new Bgra32((byte)(green * 0.77f), (byte)green, (byte)(green * (0.71f + (0.13f * f))), 255)
                        : new Bgra32((byte)(green * 0.52f), (byte)green, (byte)(green * (0.71f + (0.16f * t))), 255);
                    float x = x0 + (f * dx);
                    float y1 = y0 + (f * dy);
                    float vx = MathF.Cos(angle) * length;
                    float vy = MathF.Sin(angle) * length;
                    if (pine)
                    {
                        Stroke(x, y1, vx, vy, 1.36f, colour);
                    }
                    else
                    {
                        Stroke(x, y1, vx * 0.15f, vy * 0.15f, 0.9f, twig);
                        x += vx * 0.12f;
                        y1 += vy * 0.12f;
                        Stroke(x, y1, vx, vy, length * 0.26f, colour, leaf: true);
                        Stroke(x, y1, vx * 0.82f, vy * 0.82f, 0.68f,
                            new Bgra32(colour.B, (byte)(green + 12), (byte)(colour.R + 14), 255));
                    }
                }
            }
        }

        return TextureImage.FromPixels(size, size, pixels).WithMipChain();
    }
}
