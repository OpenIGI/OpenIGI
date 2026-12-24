using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Engine.Resources;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>One repeating scan for each connected family of HD terrain pages.</summary>
internal sealed class TerrainScans
{
    internal readonly record struct Surface(string Name, TextureHandle Handle, int Repeats);

    private readonly Dictionary<string, Surface> _uploads = new(StringComparer.Ordinal);
    private readonly Surface[] _pages;

    private TerrainScans(int count) => _pages = new Surface[count];

    public Surface this[int index] => _pages[index];

    // Every pass over a pixel must agree on whether to accumulate its material.
    // Validate the entire atlas before switching from the legacy uploads.
    public static TerrainScans? TryLoad(TexAtlasFile atlas, IGraphicsDevice device, MaterialDetailPack maps, IOpenIgiLogger logger,
        ResourceOverrides? layers)
    {
        if (!AuthoredSurface.TryMaterialFile(layers, "Ground/Surfaces/library.json", out var manifest))
        {
            return null;
        }

        TerrainScans scans = new(atlas.Tiles.Count);
        try
        {
            using var json = JsonDocument.Parse(manifest);
            var pages = json.RootElement.GetProperty("Pages");
            var surfaces = json.RootElement.GetProperty("Surfaces");
            for (int i = 0; i < scans._pages.Length; i++)
            {
                string key = Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(atlas.Tiles[i].GetLevel(0))));
                string name = pages.GetProperty(key).GetString() ?? "";
                if (name.Length is < 1 or > 48 || !name.All(char.IsAsciiLetterOrDigit))
                {
                    throw new InvalidDataException("Invalid terrain surface name.");
                }

                if (!scans._uploads.TryGetValue(name, out Surface surface))
                {
                    surface = Upload(device, maps, layers, name, surfaces.GetProperty(name));
                    scans._uploads.Add(name, surface);
                }

                scans._pages[i] = surface;
            }

            logger.Information("Terrain", $"World-space scans: {scans._pages.Length} HD pages, {scans._uploads.Count} shared surfaces.");
            return scans;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
            or ArgumentException or JsonException or KeyNotFoundException or InvalidOperationException
            or FormatException or GraphicsDeviceException or TextureFormatException or OverflowException)
        {
            scans.Release(device, maps);
            logger.Warning("Terrain", $"Using page materials instead of world-space scans: {ex.Message}");
            return null;
        }
    }

    private static Surface Upload(IGraphicsDevice device, MaterialDetailPack maps, ResourceOverrides? layers, string name, JsonElement spec)
    {
        const int Size = 1024;
        int repeats = spec.GetProperty("Repeats").GetInt32();
        if (repeats is < 4 or > 512 || repeats % 4 != 0)
        {
            throw new InvalidDataException("Terrain scale must wrap at both frequencies.");
        }

        if (spec.TryGetProperty("Blocks", out var digest))
        {
            var scan = AuthoredSurface.ReadBlocks(layers, $"Ground/Surfaces/{name}.tex", digest.GetString(), Size, Size);
            var texture = scan.Upload(device, maps, TextureAddressMode.Repeat);
            return texture.IsValid ? new Surface(name, texture, repeats)
                : throw new InvalidDataException($"Could not upload {name}.");
        }

        TextureImage Read(string channel)
        {
            if (!AuthoredSurface.TryMaterialFile(layers, $"Ground/Surfaces/{name}-{channel}.jpg", out var data)
                || Convert.ToHexString(SHA256.HashData(data.Span)) != spec.GetProperty(channel).GetString())
            {
                throw new InvalidDataException($"Stale {name} {channel}.");
            }

            var image = JpegImage.Read(data.Span);
            return image.Width == Size && image.Height == Size ? image
                : throw new InvalidDataException($"Wrong {name} {channel} dimensions.");
        }

        // Build colour mips while opaque. Height is linear data and must
        // never weight the RGB filter or be treated as cutout coverage.
        var colour = Read("Base").WithMipChain();
        var pixels = colour.Pixels.ToArray();
        var (mask, _) = LinearMipChain.Build(Read("ARH").GetLevel(0), Size, Size);
        var normal = Read("Normal").GetLevel(0);
        Bgra32[] detail = new Bgra32[Size * Size];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = pixels[i].WithAlpha(mask[i].B);
        }

        // OpenGL to engine tangent Y, roughness, ambient visibility.
        for (int i = 0; i < detail.Length; i++)
        {
            detail[i] = new Bgra32(mask[i].G, (byte)(255 - normal[i].G), normal[i].R, mask[i].R);
        }

        var handle = device.CreateTexture(new TextureDescription(Size, Size, colour.MipLevels,
            TextureFilter.Linear, TextureAddressMode.Repeat), pixels);
        if (!handle.IsValid)
        {
            throw new InvalidDataException($"Could not upload {name}.");
        }

        if (!maps.TryAttachPacked(handle, detail, Size, Size, TextureAddressMode.Repeat))
        {
            device.DestroyTexture(handle);
            throw new InvalidDataException($"Could not attach {name} material.");
        }

        return new Surface(name, handle, repeats);
    }

    public void Release(IGraphicsDevice device, MaterialDetailPack maps)
    {
        foreach (var surface in _uploads.Values)
        {
            maps.Release(surface.Handle);
            device.DestroyTexture(surface.Handle);
        }
    }
}
