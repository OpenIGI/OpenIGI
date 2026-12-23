using System.Text.Json;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Formats.Textures;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Two matched ground uploads. An incomplete pair always falls back to the existing finish.</summary>
public sealed class GroundChoices
{
    private readonly string[] _models;
    private readonly bool _flat;

    private GroundChoices(TextureHandle blend, TextureHandle scans, JsonElement policy)
    {
        Blend = blend;
        Scans = scans;
        _models = policy.GetProperty("Models").EnumerateArray().Select(e => e.GetString()!).ToArray();
        _flat = policy.GetProperty("Flat").GetBoolean();
        Vary = policy.GetProperty(nameof(Vary)).GetBoolean();
    }

    internal TextureHandle Blend { get; }
    internal TextureHandle Scans { get; }
    internal bool Vary { get; }

    /// <summary>Returns the active comparison handle or the original PBR upload.</summary>
    public TextureHandle Select(TextureHandle original) => MaterialCVars.GroundMode.Value switch
    {
        1 => Blend,
        2 => Scans,
        _ => original,
    };

    internal bool Matches(string model, MeshGeometry mesh, MeshSubset subset)
    {
        if (_models.Length > 0 && !_models.Any(id => model.StartsWith(id + "_", StringComparison.Ordinal)))
        {
            return false;
        }

        if (!_flat)
        {
            return true;
        }

        // Pages shared with props and walls are eligible only on predominantly horizontal draws.
        // IGI meshes use both windings. Compare the projected areas instead of counting faces.
        double projected = 0, total = 0;
        for (int j = subset.IndexOffset; j + 2 < subset.IndexOffset + subset.IndexCount; j += 3)
        {
            var a = mesh.Vertices[mesh.Indices[j]].Position;
            var u = mesh.Vertices[mesh.Indices[j + 1]].Position - a;
            var v = mesh.Vertices[mesh.Indices[j + 2]].Position - a;
            var x = (u.Y * v.Z) - (u.Z * v.Y);
            var y = (u.Z * v.X) - (u.X * v.Z);
            var z = (u.X * v.Y) - (u.Y * v.X);
            projected += Math.Abs(z);
            total += Math.Sqrt((x * x) + (y * y) + (z * z));
        }

        return projected > total * 0.75;
    }

    /// <summary>Release both colour textures and their paired detail maps.</summary>
    public void Release(IGraphicsDevice device, MaterialDetailPack maps)
    {
        maps.Release(Blend);
        maps.Release(Scans);
        device.DestroyTexture(Blend);
        device.DestroyTexture(Scans);
    }

    internal static AuthoredSurface ReadChoice(AuthoredSurface source, string directory, JsonElement entry, int mode,
        bool terrain = false)
    {
        if (source.Fingerprint is not { } fingerprint || source.HdDigest is null
            || entry.GetProperty("Source").GetString() != fingerprint
            || entry.GetProperty("Png").GetString() != source.HdDigest
            || !entry.GetProperty("PriorBases").EnumerateArray().Any(v => v.GetString() == source.BaseDigest)
            || entry.GetProperty("Width").GetInt32() != source.Colour.Width
            || entry.GetProperty("Height").GetInt32() != source.Colour.Height
            || entry.GetProperty("Revision").GetInt32() != mode || entry.TryGetProperty("MapScale", out _))
        {
            throw new InvalidDataException("Stale ground material.");
        }

        return AuthoredSurface.ReadMaps(directory, entry, fingerprint, source.Colour.Width, source.Colour.Height,
            terrainOcclusion: terrain && mode == 1, layers: source.Layers);
    }

    /// <summary>Attach optional ground layers only after the winning override and its prior PBR set validated.</summary>
    public static GroundChoices? TryUpload(AuthoredSurface source, IGraphicsDevice device, MaterialDetailPack maps,
        TextureAddressMode address, IOpenIgiLogger logger, string label, bool terrain = false)
    {
        if (source.Fingerprint is not { } fingerprint)
        {
            return null;
        }

        const string root = "Ground";
        if (!AuthoredSurface.TryMaterialFile(source.Layers, $"{root}/{fingerprint}/variants.json", out var manifest))
        {
            return null;
        }

        TextureHandle blend = TextureHandle.None, scans = TextureHandle.None;
        try
        {
            using var json = JsonDocument.Parse(manifest);
            var entries = json.RootElement;
            if (entries.GetArrayLength() != 2)
            {
                throw new InvalidDataException("Expected two ground choices.");
            }

            Upload(ReadChoice(source, root, entries[0], 1, terrain), ref blend);
            Upload(ReadChoice(source, root, entries[1], 2), ref scans);
            var choices = new GroundChoices(blend, scans, entries[0]);
            logger.Information("Materials", $"Ground choices {label} ({fingerprint[..8]}).");
            return choices;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
            or ArgumentException or JsonException or KeyNotFoundException or InvalidOperationException
            or FormatException or GraphicsDeviceException or TextureFormatException or OverflowException)
        {
            foreach (var handle in new[] { blend, scans })
            {
                if (handle.IsValid)
                {
                    maps.Release(handle);
                    device.DestroyTexture(handle);
                }
            }

            logger.Warning("Materials", $"Skipping ground {label}: {ex.Message}");
            return null;
        }

        void Upload(AuthoredSurface surface, ref TextureHandle handle)
        {
            var image = surface.Colour;
            handle = device.CreateTexture(new TextureDescription(image.Width, image.Height, image.MipLevels,
                TextureFilter.Linear, address), image.Pixels);
            if (!handle.IsValid || !maps.TryAttachPacked(handle, surface.Detail, image.Width, image.Height, address))
            {
                throw new InvalidDataException("Ground detail upload failed.");
            }
        }
    }
}
