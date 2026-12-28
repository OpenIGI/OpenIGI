using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.Sprites;

namespace OpenIGI.Game.Computer;

/// <summary>Reads the bitmap metrics used for computer hit testing without creating graphics resources.</summary>
public sealed class ComputerLayoutResources(
    VirtualFileSystem files,
    IOpenIgiLogger logger,
    IReadOnlyList<string> archives) : IComputerFonts
{
    private readonly Dictionary<string, IresArchive?> _archives = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SpriteAsset?> _assets = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the title's mapping from a text style to its bitmap resource.</summary>
    public Func<string, string>? FontResource { get; init; }

    /// <summary>Gets the title's fallback bitmap when a named font is unavailable.</summary>
    public string? FallbackFont { get; init; }

    /// <inheritdoc/>
    public int StringWidth(string font, string text) => Font(font) is { } bitmap
        ? (int)bitmap.MeasureText(text).Width
        : ComputerTextWrap.Estimated.StringWidth(font, text);

    /// <inheritdoc/>
    public int LineHeight(string font) => Font(font)?.DefaultHeight ?? ComputerTextWrap.Estimated.LineHeight(font);

    /// <summary>Returns the dimensions of the button's first frame, or zero when absent.</summary>
    public (int Width, int Height) SpriteSize(string name) =>
        Asset(name) is { Frames.Count: > 0 } sprite ? (sprite.Frames[0].Width, sprite.Frames[0].Height) : default;

    private SpriteAsset? Font(string name)
    {
        SpriteAsset? sprite = Asset(FontResource?.Invoke(name) ?? name);
        if (sprite is { IsFont: true })
        {
            return sprite;
        }

        return FallbackFont is { } fallback && Asset(fallback) is { IsFont: true } font ? font : null;
    }

    private SpriteAsset? Asset(string name)
    {
        if (_assets.TryGetValue(name, out SpriteAsset? cached))
        {
            return cached;
        }

        foreach (string path in archives)
        {
            try
            {
                if (!_archives.TryGetValue(path, out IresArchive? archive))
                {
                    _archives[path] = archive = files.Exists(path) ? files.ReadArchive(path) : null;
                }

                if (archive?.FindBody(name) is { } entry)
                {
                    return _assets[name] = SpriteLoader.Load(entry.Data, entry.Name);
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or NotSupportedException or EngineFatalException)
            {
                logger.Warning("Computer", $"Could not measure '{name}' from '{path}': {ex.Message}");
            }
        }

        return _assets[name] = null;
    }
}
