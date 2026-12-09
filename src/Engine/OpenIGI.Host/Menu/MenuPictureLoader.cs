using OpenIGI.Formats.Textures;
using OpenIGI.Frontend;
using OpenIGI.Rendering;
using OpenIGI.UI.Kit;
using OpenIGI.UI.Rhi;

namespace OpenIGI.Host.Menu;

/// <summary>Makes pictures the menu draws from JPEG and PNG files or from pixels, and lets them go: the missions' pictures, the player's avatar and the weapons'.</summary>
/// <param name="device">The device the textures are made on.</param>
internal sealed class MenuPictureLoader(IGraphicsDevice device)
{
    private readonly RhiImageFactory _images = new(device);

    /// <summary>Reads a JPEG or PNG file into a picture, told apart by its first bytes.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The picture, or <see langword="null"/> for a file that isn't there or isn't one.</returns>
    public UiPicture? Load(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            TextureImage image = PngImage.IsPng(bytes) ? PngImage.Read(bytes) : JpegImage.Read(bytes);
            return Make(image);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or TextureFormatException)
        {
            return null;
        }
    }

    /// <summary>Makes a picture from pixels.</summary>
    /// <param name="image">The pixels.</param>
    /// <returns>The picture.</returns>
    public UiPicture Make(TextureImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        return new UiPicture(_images.CreateImage(image.Width, image.Height, image.GetLevel(0)), image.Width, image.Height);
    }

    /// <summary>Lets a picture's texture go.</summary>
    /// <param name="picture">The picture.</param>
    public void Release(UiPicture picture) => _images.DestroyImage(picture.Image);
}
