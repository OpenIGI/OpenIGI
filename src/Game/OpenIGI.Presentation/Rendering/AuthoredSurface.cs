using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Text.Json;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Resources;
using OpenIGI.Engine.Resources;
using OpenIGI.Formats.Textures;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>One opt-in set. Base colour is already calibrated. ORM red is reserved for separate AO.</summary>
public sealed record AuthoredSurface
{
    private readonly TextureImage? _colour;
    private readonly Bgra32[]? _detail;
    private readonly CompressedTextureImage? _picture;
    private readonly CompressedTextureImage? _data;

    /// <summary>Creates a surface from uncompressed authoring inputs or a legacy HD pack.</summary>
    public AuthoredSurface(TextureImage colour, Bgra32[] detail) => (_colour, _detail) = (colour, detail);

    private AuthoredSurface(CompressedTextureImage picture, CompressedTextureImage data) =>
        (_picture, _data) = (picture, data);

    /// <summary>Full colour pixels for CPU readers and devices without block support.</summary>
    public TextureImage Colour => _colour ?? _picture!.Decode();

    /// <summary>Linear detail pixels for CPU readers and devices without block support.</summary>
    public Bgra32[] Detail => _detail ?? _data!.Decode().GetLevel(0).ToArray();

    /// <summary>Width of the actual texture, independent of the small CPU proxy.</summary>
    public int Width => _picture?.Width ?? _colour!.Width;

    /// <summary>Height of the actual texture.</summary>
    public int Height => _picture?.Height ?? _colour!.Height;

    internal bool IsCompressed => _picture is not null;

    /// <summary>Read the hash-verified pair of full mip chains.</summary>
    public static AuthoredSurface ReadBlocks(ResourceOverrides? layers, string path, string? digest, int width, int height)
    {
        ReadOnlyMemory<byte> bytes = layers is null ? File.ReadAllBytes(path)
            : TryMaterialFile(layers, path, out var map) ? map
            : throw new InvalidDataException($"Missing material blocks {path}.");
        if (Convert.ToHexString(SHA256.HashData(bytes.Span)) != digest)
        {
            throw new InvalidDataException($"Stale material blocks {path}.");
        }

        var frame = PackPicture.ReadFirstFrame(bytes);
        if (frame.Compressed is not { } picture || frame.CompressedSurface is not { Format: BlockFormat.Bc7 } data
            || picture.Width != width || picture.Height != height || data.Width != width || data.Height != height
            || picture.MipLevels != MipChainBuilder.LevelCount(width, height) || data.MipLevels != picture.MipLevels)
        {
            throw new InvalidDataException($"Invalid material chains for {path}.");
        }

        return new(picture, data);
    }

    /// <summary>Upload the paired colour and data textures with the same addressing.</summary>
    public TextureHandle Upload(IGraphicsDevice device, MaterialDetailPack maps, TextureAddressMode address) =>
        Upload(device, maps, address, null);

    internal TextureHandle Upload(IGraphicsDevice device, MaterialDetailPack maps, TextureAddressMode address, WindowFrame? frame)
    {
        bool blocks = device.Capabilities.SupportsBlockCompression;
        TextureHandle handle;
        if (blocks && frame is null && _picture is { } picture)
        {
            var proxy = picture.Proxy;
            handle = device.CreateCompressedTexture(new TextureDescription(Width, Height, picture.MipLevels,
                TextureFilter.Linear, address), picture.Format, picture.Levels.Span,
                proxy is null ? default : proxy.GetLevel(0), proxy?.Width ?? 0, proxy?.Height ?? 0);
        }
        else
        {
            // A repaired cutout needs writable alpha. Its detail chain can still stay compressed.
            var image = frame?.Apply(Colour) ?? Colour;
            handle = device.CreateTexture(new TextureDescription(Width, Height, image.MipLevels,
                TextureFilter.Linear, address), image.Pixels);
        }

        if (!handle.IsValid)
        {
            return TextureHandle.None;
        }

        bool attached = false;
        try
        {
            attached = blocks && _data is { } data
                ? maps.TryAttachCompressed(handle, data.Format, Width, Height, data.MipLevels, data.Levels.Span, address)
                : maps.TryAttachPacked(handle, Detail, Width, Height, address);
            return attached ? handle : TextureHandle.None;
        }
        finally
        {
            if (!attached)
            {
                maps.Release(handle);
                device.DestroyTexture(handle);
            }
        }
    }

    internal ResourceOverrides? Layers { get; init; }

    /// <summary>Reads a named BODY from the optional HD overlay, respecting the content profile and F8.</summary>
    public static bool TryMaterialFile(ResourceOverrides? layers, string name, out ReadOnlyMemory<byte> data)
    {
        data = default;
        // An IRES override is keyed by its archive directory and the basename of its entry.
        string key = name.Replace('\\', '~').Replace('/', '~');
        return layers is not null && layers.TryRead("openigi/materials/" + key, out data);
    }

    internal (int Lower, int Upper) EmissionBounds { get; init; }
    internal string? HousingOn { get; init; }
    internal string? Fingerprint { get; init; }
    internal string? BaseDigest { get; init; }
    internal string? HdDigest { get; init; }
    internal bool HasModelFinish { get; init; }

    /// <summary>Only the deferred HD look can consume the complete authored map set.</summary>
    public static bool Enabled => Supported && MaterialCVars.MaterialDetailEnabled.Value;

    // Keep both colour variants resident across a live comparison. Only a change of
    // rendering path or quality should invalidate the underlying uploads.
    internal static bool Supported => SupportsMaps(GraphicsPresetRegistry.Default.Look,
        FrameCVars.OffscreenScene.Value, LightingCVars.Deferred.Value);

    // Enhanced and Ultra disable generated relief. Authored maps have their
    // own calibrated strength and remain available when that slider is zero.
    internal static bool SupportsMaps(GraphicsPreset look, bool offscreen, bool deferred) =>
        look != GraphicsPreset.Vanilla && offscreen && deferred;

    /// <summary>Validates an overridden atlas layer by its resolved path, index and raw BGRA digest.</summary>
    public static AuthoredSurface? ReadTile(string archive, int index, TextureImage tile, ResourceOverrides? layers)
    {
        const string directory = "Pbr/Terrain";
        if (!TryMaterialFile(layers, directory + "/variants.json", out var manifest))
        {
            return null;
        }

        using var variants = JsonDocument.Parse(manifest);
        foreach (var variant in variants.RootElement.EnumerateArray())
        {
            if (archive.Equals(variant.GetProperty("Archive").GetString(), StringComparison.OrdinalIgnoreCase)
                && variant.GetProperty("Entry").GetInt32() == index)
            {
                return Read(directory, variant, MemoryMarshal.AsBytes(tile.GetLevel(0)), tile.Width, tile.Height, layers);
            }
        }

        return null;
    }

    internal static AuthoredSurface? Resolve(ResourceRegistry resources, string name, int width, int height)
    {
        string resource = LoadedPack.TextureResourceName(name);
        if (!resources.IsOverridden(resource) || !resources.TryGetEntry(resource, out var entry)
            || name.Length == 0 || name.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '_' and not '-'))
        {
            return null;
        }

        string directory = "Pbr/" + name;
        if (!TryMaterialFile(resources.Overrides, directory + "/variants.json", out var manifest))
        {
            return null;
        }

        string? archive = resources.Overrides?.ArchiveFor(
            OverridePath.For(entry.Parent, entry.Name), resources.OverrideStamp(resource));
        if (archive is null)
        {
            return null;
        }

        using var variants = JsonDocument.Parse(manifest);
        foreach (var variant in variants.RootElement.EnumerateArray())
        {
            if (archive.Equals(variant.GetProperty("Archive").GetString(), StringComparison.OrdinalIgnoreCase)
                && entry.Name.Equals(variant.GetProperty("Entry").GetString(), StringComparison.OrdinalIgnoreCase))
            {
                return Read(directory, variant, entry.Data.Span, width, height, resources.Overrides);
            }
        }

        return null;
    }

    internal static AuthoredSurface Read(
        string directory, JsonElement variant, ReadOnlySpan<byte> source, int width, int height, ResourceOverrides? layers = null)
    {
        // Hash the winning container entry, before decompression, alpha widening or mip generation.
        string fingerprint = Convert.ToHexString(SHA256.HashData(source));
        if (fingerprint != variant.GetProperty("Source").GetString()
            || width != variant.GetProperty(nameof(Width)).GetInt32() || height != variant.GetProperty(nameof(Height)).GetInt32())
        {
            throw new InvalidDataException("HD entry or dimensions changed.");
        }

        return ReadMaps(directory, variant, fingerprint, width, height, layers: layers) with
        {
            Layers = layers,
            Fingerprint = fingerprint,
            BaseDigest = variant.GetProperty("Base").GetString(),
            HdDigest = variant.TryGetProperty("Png", out var png) ? png.GetString() : null,
            HasModelFinish = variant.TryGetProperty("ModelFinish", out var scoped) && scoped.ValueKind == JsonValueKind.True,
        };
    }

    // The same wheel, glass or dashboard page may also be used on a building or an
    // aircraft. Vehicle finishes are subordinate to the validated HD and PBR sets.
    internal AuthoredSurface ReadVehicle(string directory, JsonElement entry)
    {
        if (Fingerprint is not { } fingerprint || HdDigest is null || BaseDigest is null
            || entry.GetProperty("Source").GetString() != fingerprint
            || entry.GetProperty("Png").GetString() != HdDigest
            || entry.GetProperty("PriorBase").GetString() != BaseDigest
            || entry.GetProperty(nameof(Width)).GetInt32() != Width
            || entry.GetProperty(nameof(Height)).GetInt32() != Height
            || entry.TryGetProperty("DetailRepeats", out _))
        {
            throw new InvalidDataException("Stale vehicle finish.");
        }

        return ReadMaps(directory, entry, fingerprint, Width, Height, layers: Layers);
    }

    internal static AuthoredSurface ReadMaps(string directory, JsonElement variant, string fingerprint, int width, int height,
        bool terrainOcclusion = false, ResourceOverrides? layers = null)
    {
        // The archive dimensions belong to the fingerprint above. A larger authored set
        // shares one explicit, bounded resolution across colour, normal and ORM.
        if (variant.TryGetProperty("MapScale", out var scale))
        {
            if (scale.ValueKind != JsonValueKind.Number || !scale.TryGetInt32(out int factor)
                || factor is not (2 or 4) || width <= 0 || height <= 0 || width > 4096 / factor || height > 4096 / factor)
            {
                throw new InvalidDataException("Invalid authored map scale.");
            }

            width *= factor;
            height *= factor;
        }

        // Identical HD art can be used on different meshes. Keep the chosen finish local to
        // its manifest entry, using a numeric revision so no paths come from the manifest.
        string folder = Path.Combine(directory, fingerprint);
        if (variant.TryGetProperty("Revision", out var revision))
        {
            if (revision.ValueKind != JsonValueKind.Number || !revision.TryGetInt32(out int number) || number < 1)
            {
                throw new InvalidDataException("Invalid material revision.");
            }

            folder = Path.Combine(folder, FormattableString.Invariant($"v{number}"));
        }

        Bgra32[] Map(string channel)
        {
            string path = Path.Combine(folder, channel + ".png");
            ReadOnlySpan<byte> data = layers is null ? File.ReadAllBytes(path)
                : TryMaterialFile(layers, path, out var map) ? map.Span
                : throw new InvalidDataException($"Missing material map {path}.");
            if (Convert.ToHexString(SHA256.HashData(data)) != variant.GetProperty(channel).GetString())
            {
                throw new InvalidDataException($"Stale {channel} map.");
            }

            var (pixels, w, h) = PngReader.Read(data);
            if (w != width || h != height)
            {
                throw new InvalidDataException($"Wrong {channel} dimensions.");
            }

            return pixels;
        }

        (int Lower, int Upper) bounds = default;
        if (variant.TryGetProperty(nameof(EmissionBounds), out var region)
            && !MaterialLibrary.TryReadEmissionBounds(region, out bounds))
        {
            throw new InvalidDataException("Invalid lamp emission bounds.");
        }

        // A fitting may use several pages. Only suppress lamp detection on the
        // named housing. Another model may use this very same page for a light.
        string? housing = variant.TryGetProperty(nameof(HousingOn), out var model) ? model.GetString() : null;

        if (variant.TryGetProperty("Blocks", out var digest))
        {
            return ReadBlocks(layers, Path.Combine(folder, "surface.tex"), digest.GetString(), width, height)
                with { EmissionBounds = bounds, HousingOn = housing };
        }

        TextureImage colour = TextureImage.FromPixels(width, height, Map("Base"));
        Bgra32[] packed = new Bgra32[width * height];
        // OpenGL (+Y) in Blender. The existing glTF packer performs the only Y inversion.
        Bgra32[] orm = Map("ORM");
        Bgra32[] normal = Map("Normal");
        MaterialMapGenerator.PackAuthoredDetail(new(normal, width), new(orm, width),
            1f, 1f, packed, width, height);
        // Blended terrain is dielectric. Use its spare metal channel for
        // measured ambient visibility before constructing the linear mips.
        // Independently tiled dielectric detail carries neutral-centred grain in normal alpha.
        bool grain = GroundChoices.ReadRepeats(variant) != default;
        if (terrainOcclusion || grain)
        {
            for (int i = 0; i < packed.Length; i++)
            {
                packed[i] = packed[i].WithAlpha(grain ? normal[i].A : orm[i].R);
            }
        }

        colour.WidenCutoutAlpha(TextureDecodeCache.AlphaTestCutoff);
        colour = colour.WithMipChain();
        colour.PreserveAlphaCoverage(TextureDecodeCache.AlphaTestCutoff);
        return new(colour, packed) { EmissionBounds = bounds, HousingOn = housing };
    }
}
