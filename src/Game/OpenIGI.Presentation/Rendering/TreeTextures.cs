using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Small tileable bark and cutout branchlets built once per level, independent of the installed pack.</summary>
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
        void Stroke(float x, float y, float dx, float dy, float width, Bgra32 colour)
        {
            float length = MathF.Sqrt((dx * dx) + (dy * dy));
            float inverse = 1 / length;
            for (float t = 0; t < length; t += 0.64f)
            {
                float f = t * inverse;
                float breadth = width * MathF.Sqrt(4 * f * (1 - f));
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

        Stroke(256, 530, 0, -510, 5, twig);
        int sprays = pine ? 23 : 14;
        for (int k = 0; k < sprays; ++k)
        {
            float t = (k + rng.NextSingle()) / sprays;
            float y = 470 - (400 * t);
            float reach = pine ? 1 - (0.74f * t) : MathF.Sqrt(1 - MathF.Pow((t * 1.65f) - 0.74f, 2));
            float side = (k % 2 == 0 ? 1 : -1) * reach * rng.Next(143, 207);
            float rise = -rng.Next(32, 95) * (1 - (t * 0.7f));
            Stroke(256, y, side, rise, 2.4f, twig);
            int shoots = rng.Next(9, 15);
            for (int j = 0; j < shoots; ++j)
            {
                float along = (j + rng.NextSingle()) / shoots;
                float x0 = 256 + (along * side);
                float y0 = y + (along * rise);
                float dx = (side * 0.17f) + rng.Next(-21, 21);
                float dy = (j % 2 == 0 ? -1 : 1) * rng.Next(19, 57) * (1 - (0.32f * t));
                Stroke(x0, y0, dx, dy, 1.3f, twig);
                int blades = pine ? 18 : rng.Next(4, 8);
                float direction = MathF.Atan2(dy, dx);
                int cluster = rng.Next(-14, 14) + (int)(along * 13);
                for (int b = 0; b < blades; ++b)
                {
                    // Alternate leaves along the shoot and narrow the angle
                    // towards the tip, with a terminal leaf along the midrib.
                    float f = (b + rng.NextSingle()) / blades;
                    float angle = direction + ((b % 2 == 0 ? 1 : -1) * (1 - f) * (0.87f + rng.NextSingle()));
                    float length = pine ? rng.Next(10, 25) : rng.Next(17, 34);
                    int green = (pine ? 110 : 83) + cluster + rng.Next(-12, 20);
                    var colour = pine
                        ? new Bgra32((byte)(green * 0.84f), (byte)green, (byte)(green * 0.78f), 255)
                        : new Bgra32((byte)(green * 0.55f), (byte)green, (byte)(green * (0.74f + (0.12f * t))), 255);
                    float x = x0 + (f * dx);
                    float y1 = y0 + (f * dy);
                    float vx = MathF.Cos(angle) * length;
                    float vy = MathF.Sin(angle) * length;
                    Stroke(x, y1, vx, vy, pine ? 1.65f : length * 0.28f, colour);
                    if (!pine)
                    {
                        Stroke(x, y1, vx * 0.82f, vy * 0.82f, 0.68f,
                            new Bgra32(colour.B, (byte)(green + 12), (byte)(colour.R + 14), 255));
                    }
                }
            }
        }

        return TextureImage.FromPixels(size, size, pixels).WithMipChain();
    }
}
