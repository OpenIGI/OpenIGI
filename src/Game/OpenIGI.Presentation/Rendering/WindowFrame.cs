using System.Security.Cryptography;
using System.Text.Json;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Formats.Textures;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Opaque bars on HD glass or a cutout frame. Both sides of the PBR switch need the same silhouette.</summary>
internal sealed class WindowFrame
{
    private readonly string _source;
    private readonly byte[] _alpha;
    private readonly int _width;
    private readonly int _height;

    internal bool IsCutout { get; }

    internal WindowFrame(JsonElement entry)
    {
        _source = entry.GetProperty("Source").GetString() ?? throw new InvalidDataException();
        _width = entry.GetProperty("Width").GetInt32();
        _height = entry.GetProperty("Height").GetInt32();
        IsCutout = entry.TryGetProperty("Cutout", out var mode) && mode.GetBoolean();
        byte pane = IsCutout ? (byte)0 : entry.GetProperty("PaneAlpha").GetByte();
        if (_width is < 1 or > 4096 || _height is < 1 or > 4096 ||
            (!IsCutout && (pane < 6 || pane >= WorldRenderer.GlassFrameAlphaReference)))
        {
            throw new InvalidDataException("Invalid window dimensions or pane coverage.");
        }

        _alpha = new byte[_width * _height];
        Array.Fill(_alpha, pane);
        foreach (var bar in entry.GetProperty("BarsXYWH").EnumerateArray())
        {
            if (bar.GetArrayLength() != 4)
            {
                throw new InvalidDataException("Expected a window bar rectangle.");
            }

            int x = bar[0].GetInt32(), y = bar[1].GetInt32(), w = bar[2].GetInt32(), h = bar[3].GetInt32();
            if (w < 1 || h < 1 || x < 0 || y < 0 || x > _width - w || y > _height - h)
            {
                throw new InvalidDataException("Window bar outside the HD sheet.");
            }

            for (int row = y; row < y + h; row++)
            {
                _alpha.AsSpan(row * _width + x, w).Fill(255);
            }
        }
    }

    internal static Dictionary<string, WindowFrame> Load(IOpenIgiLogger logger)
    {
        var result = new Dictionary<string, WindowFrame>(StringComparer.OrdinalIgnoreCase);
        string file = Path.Combine(AppContext.BaseDirectory, "Assets", "WindowFrames.json");
        if (File.Exists(file))
        {
            try
            {
                using var document = JsonDocument.Parse(File.ReadAllBytes(file));
                foreach (var item in document.RootElement.EnumerateObject())
                {
                    result.Add(item.Name, new WindowFrame(item.Value));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException
                or ArgumentException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
            {
                logger.Warning("World", $"Skipping window frame data: {ex.Message}");
                result.Clear();
            }
        }

        return result;
    }

    internal bool Matches(ReadOnlySpan<byte> source, int width, int height) =>
        width == _width && height == _height && Convert.ToHexString(SHA256.HashData(source)) == _source;

    internal TextureImage Apply(TextureImage image)
    {
        if (image.Width != _width || image.Height != _height)
        {
            return image;
        }

        // Rebuild from level zero. Glass bars must pass the 250 frame test. For the
        // lamp's parallel rods, coverage rescaling drives even solid mip interiors
        // down to the alpha cutoff. Keep ordinary area filtering on these masks.
        var pixels = image.GetLevel(0).ToArray();
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = pixels[i].WithAlpha(_alpha[i]);
        }

        return TextureImage.FromPixels(_width, _height, pixels).WithMipChain();
    }
}
