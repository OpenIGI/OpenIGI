using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;

namespace OpenIGI.Presentation.Igi1;

/// <summary>
/// The garrote's picture for the weapon wheel, the weapon panel and the status screen: two grips joined by a slack wire, drawn here
/// rather than read from the game, which has no garrote.
/// </summary>
internal static class GarroteIcon
{
    /// <summary>The name the picture is asked for by.</summary>
    public const string Name = RetailUiResources.BuiltInPrefix + "garrote.spr";

    private const int Width = 128;
    private const int Height = 40;

    private static readonly Lazy<byte[]> Packed = new(Build);

    /// <summary>Gets the picture as a pack container.</summary>
    public static byte[] Bytes => Packed.Value;

    private static byte[] Build()
    {
        Bgra32[] pixels = new Bgra32[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;

                // Each grip a rounded bar across the picture's ends, the wire hanging between them.
                float grip = MathF.Min(Capsule(px, py, 12f, 7f, 12f, 33f) - 5f, Capsule(px, py, 116f, 7f, 116f, 33f) - 5f);
                float wire = Wire(px, py) - 1.3f;
                float coverage = Math.Clamp(0.5f - MathF.Min(grip, wire), 0f, 1f);
                byte shade = grip < wire ? (byte)205 : (byte)235;
                pixels[(y * Width) + x] = Bgra32.FromRgba(shade, shade, shade, (byte)(coverage * 255f));
            }
        }

        TextureImage image = TextureImage.FromPixels(Width, Height, pixels);
        PackPicture.Content content = new([new PackPicture.Frame(image, Width, Height)], Width, Height, 0, 0, ReadOnlyMemory<byte>.Empty);
        return PackPicture.Write(content);
    }

    // The distance from a point to a segment.
    private static float Capsule(float px, float py, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay;
        float t = Math.Clamp((((px - ax) * dx) + ((py - ay) * dy)) / ((dx * dx) + (dy * dy)), 0f, 1f);
        float cx = ax + (dx * t) - px, cy = ay + (dy * t) - py;
        return MathF.Sqrt((cx * cx) + (cy * cy));
    }

    // The distance from a point to the wire: a sag from the middle of one grip to the other, as a run of short segments.
    private static float Wire(float px, float py)
    {
        const int Steps = 24;
        float best = float.MaxValue;
        (float X, float Y) previous = At(0f);
        for (int i = 1; i <= Steps; i++)
        {
            (float X, float Y) next = At(i / (float)Steps);
            best = MathF.Min(best, Capsule(px, py, previous.X, previous.Y, next.X, next.Y));
            previous = next;
        }

        return best;

        static (float X, float Y) At(float t) => (12f + (104f * t), 20f + (12f * MathF.Sin(MathF.PI * t)));
    }
}
