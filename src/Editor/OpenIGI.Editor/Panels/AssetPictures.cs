using OpenIGI.Formats.Textures;
using OpenIGI.UI.Drawing;
using OpenIGI.UI.Rhi;

namespace OpenIGI.Editor.Panels;

/// <summary>Pictures shown small in the Assets panel, made a few a frame (so scrolling stays smooth) and kept by name.</summary>
/// <param name="images">What makes them drawable.</param>
internal sealed class AssetPictures(RhiImageFactory images)
{
    private const int Edge = 96;
    private const int PerFrame = 4;
    private readonly Dictionary<string, (UiImage Image, int Width, int Height)?> _made = new(StringComparer.Ordinal);
    private int _madeThisFrame;

    /// <summary>Gets a picture, making it when there is room this frame.</summary>
    /// <param name="key">Its name.</param>
    /// <param name="make">Gets its pixels.</param>
    /// <returns>The picture, or <see langword="null"/> while it is not made yet or has none.</returns>
    public (UiImage Image, int Width, int Height)? Get(string key, Func<TextureImage?> make)
    {
        if (_made.TryGetValue(key, out var made))
        {
            return made;
        }

        if (_madeThisFrame >= PerFrame)
        {
            return null;
        }

        _madeThisFrame++;
        (UiImage, int, int)? picture = null;
        if (make() is { } image)
        {
            TextureImage small = Small(image);
            picture = (images.CreateImage(small.Width, small.Height, small.Pixels), small.Width, small.Height);
        }

        _made[key] = picture;
        return picture;
    }

    /// <summary>Starts a frame's budget. Called once a frame.</summary>
    public void Pump() => _madeThisFrame = 0;

    /// <summary>Frees every picture.</summary>
    public void Release()
    {
        foreach ((UiImage Image, int, int)? made in _made.Values)
        {
            if (made is { } picture)
            {
                images.DestroyImage(picture.Image);
            }
        }

        _made.Clear();
    }

    // The smallest level of its chain that still fills a thumbnail.
    private static TextureImage Small(TextureImage image)
    {
        if (image.Width <= Edge && image.Height <= Edge)
        {
            return image;
        }

        TextureImage chain = image.MipLevels > 1 ? image : image.WithMipChain();
        for (int level = 1; level < chain.MipLevels; level++)
        {
            (int w, int h) = chain.GetLevelSize(level);
            if (w <= Edge && h <= Edge)
            {
                return TextureImage.FromPixels(w, h, chain.GetLevel(level).ToArray());
            }
        }

        return image;
    }
}
