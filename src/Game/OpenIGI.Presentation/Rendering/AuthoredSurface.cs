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
public sealed record AuthoredSurface(TextureImage Colour, Bgra32[] Detail)
{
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

    /// <summary>Only the deferred HD look can consume the complete authored map set.</summary>
    public static bool Enabled => Supported && MaterialCVars.MaterialDetailEnabled.Value;

    // Keep both colour variants resident across a live comparison. Only a change of
    // rendering path or quality should invalidate the underlying uploads.
    internal static bool Supported => SupportsMaps(GraphicsPresetRegistry.Default.Look,
        FrameCVars.OffscreenScene.Value, LightingCVars.Deferred.Value);

    // Ultra deliberately suppresses generated relief. Authored maps have their
    // own calibrated strength and remain available when that slider is zero.
    internal static bool SupportsMaps(GraphicsPreset look, bool offscreen, bool deferred) =>
        look is not (GraphicsPreset.Vanilla or GraphicsPreset.Enhanced) && offscreen && deferred;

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
            || width != variant.GetProperty("Width").GetInt32() || height != variant.GetProperty("Height").GetInt32())
        {
            throw new InvalidDataException("HD entry or dimensions changed.");
        }

        return ReadMaps(directory, variant, fingerprint, width, height, layers: layers) with
        {
            Layers = layers,
            Fingerprint = fingerprint,
            BaseDigest = variant.GetProperty("Base").GetString(),
            HdDigest = variant.TryGetProperty("Png", out var png) ? png.GetString() : null,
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
            || entry.GetProperty("Width").GetInt32() != Colour.Width
            || entry.GetProperty("Height").GetInt32() != Colour.Height
            || entry.TryGetProperty("MapScale", out _))
        {
            throw new InvalidDataException("Stale vehicle finish.");
        }

        return ReadMaps(directory, entry, fingerprint, Colour.Width, Colour.Height, layers: Layers);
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

        TextureImage colour = TextureImage.FromPixels(width, height, Map("Base"));
        Bgra32[] packed = new Bgra32[width * height];
        // OpenGL (+Y) in Blender. The existing glTF packer performs the only Y inversion.
        Bgra32[] orm = Map("ORM");
        MaterialMapGenerator.PackAuthoredDetail(new(Map("Normal"), width), new(orm, width),
            1f, 1f, packed, width, height);
        // Blended terrain is dielectric. Use its spare metal channel for
        // measured ambient visibility before constructing the linear mips.
        if (terrainOcclusion)
        {
            for (int i = 0; i < packed.Length; i++)
            {
                packed[i] = packed[i].WithAlpha(orm[i].R);
            }
        }

        colour.WidenCutoutAlpha(TextureDecodeCache.AlphaTestCutoff);
        colour = colour.WithMipChain();
        colour.PreserveAlphaCoverage(TextureDecodeCache.AlphaTestCutoff);
        (int Lower, int Upper) bounds = default;
        if (variant.TryGetProperty(nameof(EmissionBounds), out var region))
        {
            // One U interval and two V intervals in UNORM8. A single insert repeats its V interval.
            if (region.GetArrayLength() != 6)
            {
                throw new InvalidDataException("Expected six lamp bounds.");
            }

            var b = region.EnumerateArray().Select(v => v.GetByte()).ToArray();
            if (b[0] >= b[1] || b[2] >= b[3] || b[4] >= b[5])
            {
                throw new InvalidDataException("Empty lamp bounds.");
            }

            bounds = (b[0] | (b[2] << 8) | (b[4] << 16), b[1] | (b[3] << 8) | (b[5] << 16));
        }

        // A fitting may use several pages. Only suppress lamp detection on the
        // named housing. Another model may use this very same page for a light.
        string? housing = variant.TryGetProperty(nameof(HousingOn), out var model) ? model.GetString() : null;
        return new(colour, packed) { EmissionBounds = bounds, HousingOn = housing };
    }
}
