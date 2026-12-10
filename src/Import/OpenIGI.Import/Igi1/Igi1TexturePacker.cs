using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Igi1;

/// <summary>A texture an import made, ready for the level's archive.</summary>
/// <param name="Name">Its name in the level's pack.</param>
/// <param name="Bytes">The file: a <see cref="PackPicture"/> container, which the game reads wherever it reads a <c>.tex</c>.</param>
public sealed record Igi1PackedTexture(string Name, byte[] Bytes);

/// <summary>Turns a scene's pictures into the level's textures, and says which texture each material draws.</summary>
/// <remarks>
/// <para>
/// A picture is written as a <see cref="PackPicture"/> PNG frame with its mip chain built at load, halved first until it is
/// no wider or taller than <see cref="Igi1ImportOptions.TextureLimit"/>. A picture with an authored normal map carries it as
/// the frame's surface map, packed as every derived map is (<see cref="MaterialMapGenerator.PackDetail"/>), so it lights the
/// same way; one without is given its surface by the renderer at load, as the game's own textures are.
/// </para>
/// <para>
/// A material whose picture the source files lacked draws <see cref="MissingName"/>, a grey grid that says so without
/// shouting; one with no picture at all draws <see cref="PlainName"/>, plain grey.
/// </para>
/// </remarks>
public static class Igi1TexturePacker
{
    /// <summary>The prefix of an imported texture's name.</summary>
    public const string Prefix = "cs_t";

    /// <summary>The texture a material whose picture is missing draws.</summary>
    public const string MissingName = "cs_tmissing";

    /// <summary>The texture an untextured material draws.</summary>
    public const string PlainName = "cs_tplain";

    /// <summary>Packs the pictures the given materials draw.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="materials">The materials drawn.</param>
    /// <param name="limit">The widest or tallest a texture is kept, in pixels.</param>
    /// <param name="standIns">The game's textures standing in for scene textures, by scene texture; none to draw every one as it is.</param>
    /// <param name="upscaleTo">The side a smaller picture is enlarged towards (<see cref="TextureUpscale"/>); nought for none.</param>
    /// <param name="prefix">What the textures' names start with, so textures added to a pack later never take an earlier one's name.</param>
    /// <returns>The textures, each material's texture name, and the names of the pictures that were missing (and not stood in for).</returns>
    public static (IReadOnlyList<Igi1PackedTexture> Textures, IReadOnlyDictionary<int, string> ByMaterial, IReadOnlyList<string> Missing) Pack(
        ImportedScene scene,
        IEnumerable<int> materials,
        int limit,
        IReadOnlyDictionary<int, Igi1StandIn>? standIns = null,
        int upscaleTo = 0,
        string prefix = Prefix)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(materials);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);

        List<Igi1PackedTexture> textures = [];
        Dictionary<int, string> byTexture = [];
        Dictionary<int, string> byMaterial = [];
        SortedSet<string> missing = new(StringComparer.Ordinal);
        foreach (int index in materials.Distinct().Order())
        {
            ImportedMaterial material = scene.Materials[index];
            if (material.Texture < 0)
            {
                byMaterial[index] = Placeholder(textures, PlainName, Plain);
                continue;
            }

            if (standIns is not null && standIns.TryGetValue(material.Texture, out Igi1StandIn? standIn))
            {
                if (!textures.Any(t => t.Name == standIn.Name))
                {
                    textures.Add(new Igi1PackedTexture(standIn.Name, standIn.Bytes.ToArray()));
                }

                byMaterial[index] = standIn.Name;
                continue;
            }

            ImportedTexture texture = scene.Textures[material.Texture];
            if (texture.Image is null)
            {
                missing.Add(texture.Name);
                byMaterial[index] = Placeholder(textures, MissingName, Missing);
                continue;
            }

            if (!byTexture.TryGetValue(material.Texture, out string? name))
            {
                name = $"{prefix}{byTexture.Count + 1:0000}";
                byTexture.Add(material.Texture, name);
                textures.Add(new Igi1PackedTexture(name, Encode(texture, limit, upscaleTo)));
            }

            byMaterial[index] = name;
        }

        return (textures, byMaterial, [.. missing]);
    }

    /// <summary>Encodes one picture.</summary>
    /// <param name="texture">The picture.</param>
    /// <param name="limit">The widest or tallest it is kept, in pixels.</param>
    /// <param name="upscaleTo">The side a smaller picture is enlarged towards; nought for none.</param>
    /// <returns>The file bytes.</returns>
    public static byte[] Encode(ImportedTexture texture, int limit, int upscaleTo = 0)
    {
        ArgumentNullException.ThrowIfNull(texture);
        TextureImage source = texture.Image ?? throw new ArgumentException("The picture is missing.", nameof(texture));
        TextureImage image = Fit(TextureUpscale.Enlarge(source, TextureUpscale.FactorFor(source.Width, source.Height, Math.Min(upscaleTo, limit))), limit);
        TextureImage? surface = texture.Normal is { } normal ? Surface(normal, image.Width, image.Height) : null;
        PackPicture.Frame frame = new(image, image.Width, image.Height, Surface: surface);
        return PackPicture.Write(new PackPicture.Content([frame], image.Width, image.Height, 0, 0, ReadOnlyMemory<byte>.Empty));
    }

    // Halved until it fits, from the mip chain's own levels so it is filtered rather than dropped texels.
    private static TextureImage Fit(TextureImage image, int limit)
    {
        if (image.Width <= limit && image.Height <= limit)
        {
            return image;
        }

        TextureImage chain = image.MipLevels > 1 ? image : image.WithMipChain();
        for (int level = 1; level < chain.MipLevels; level++)
        {
            (int width, int height) = chain.GetLevelSize(level);
            if (width <= limit && height <= limit)
            {
                return TextureImage.FromPixels(width, height, chain.GetLevel(level).ToArray());
            }
        }

        (int lastWidth, int lastHeight) = chain.GetLevelSize(chain.MipLevels - 1);
        return TextureImage.FromPixels(lastWidth, lastHeight, chain.GetLevel(chain.MipLevels - 1).ToArray());
    }

    // An authored normal map in the derived maps' layout, sampled to the picture's size: flat roughness, fully open.
    private static TextureImage Surface(TextureImage normal, int width, int height)
    {
        int count = width * height;
        float[] x = new float[count], y = new float[count], ones = new float[count], half = new float[count];
        ReadOnlySpan<Bgra32> source = normal.Pixels;
        for (int row = 0; row < height; row++)
        {
            int sourceRow = Math.Min(normal.Height - 1, row * normal.Height / height);
            for (int column = 0; column < width; column++)
            {
                Bgra32 texel = source[(sourceRow * normal.Width) + Math.Min(normal.Width - 1, column * normal.Width / width)];
                int i = (row * width) + column;
                x[i] = (texel.R / 127.5f) - 1f;
                y[i] = (texel.G / 127.5f) - 1f;
                ones[i] = 1f;
                half[i] = 0.5f;
            }
        }

        Bgra32[] packed = new Bgra32[count];
        MaterialMapGenerator.PackDetail(new MaterialMapGenerator.Maps(width, height, half, x, y, ones, ones), packed);
        return TextureImage.FromPixels(width, height, packed);
    }

    private static string Placeholder(List<Igi1PackedTexture> textures, string name, Func<TextureImage> make)
    {
        if (!textures.Any(t => t.Name == name))
        {
            textures.Add(new Igi1PackedTexture(name, Encode(new ImportedTexture(name, make()), int.MaxValue)));
        }

        return name;
    }

    // Mid grey with a darker line every sixteen texels: plainly a stand-in, quiet enough to play on.
    private static TextureImage Missing()
    {
        const int Size = 64;
        Bgra32[] pixels = new Bgra32[Size * Size];
        for (int i = 0; i < pixels.Length; i++)
        {
            bool line = (i % Size) % 16 == 0 || (i / Size) % 16 == 0;
            byte grey = line ? (byte)0x5C : (byte)0x84;
            pixels[i] = new Bgra32(grey, grey, grey, 255);
        }

        return TextureImage.FromPixels(Size, Size, pixels);
    }

    private static TextureImage Plain()
    {
        Bgra32[] pixels = new Bgra32[16];
        Array.Fill(pixels, new Bgra32(0x9C, 0x9C, 0x9C, 255));
        return TextureImage.FromPixels(4, 4, pixels);
    }
}
