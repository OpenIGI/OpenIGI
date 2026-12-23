using System.Text.Json;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Formats.Textures;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>One vehicle-specific finish, selected by exact instance name and draw slot at every LOD.</summary>
internal sealed class VehicleFinish
{
    private readonly Dictionary<string, HashSet<int>> _slots = new(StringComparer.OrdinalIgnoreCase);

    internal VehicleFinish(TextureHandle handle, JsonElement bindings)
    {
        Handle = handle;
        foreach (var model in bindings.EnumerateObject())
        {
            _slots.Add(model.Name, model.Value.EnumerateArray().Select(v => v.GetInt32()).ToHashSet());
        }
    }

    internal TextureHandle Handle { get; }

    internal bool Matches(string model, int slot) => _slots.TryGetValue(model, out var ids) && ids.Contains(slot);

    internal static VehicleFinish? TryUpload(string name, AuthoredSurface source, IGraphicsDevice device,
        MaterialDetailPack maps, IOpenIgiLogger logger)
    {
        // Resolve has already checked the resource name, winning archive, dimensions and source digest.
        string root = "Vehicles/" + name;
        if (!AuthoredSurface.TryMaterialFile(source.Layers, root + "/finish.json", out var file))
        {
            return null;
        }

        var handle = TextureHandle.None;
        try
        {
            using var manifest = JsonDocument.Parse(file);
            var entry = manifest.RootElement;
            var finish = source.ReadVehicle(root, entry);
            var image = finish.Colour;
            handle = device.CreateTexture(new TextureDescription(image.Width, image.Height, image.MipLevels,
                TextureFilter.Linear, TextureAddressMode.Repeat), image.Pixels);
            if (!handle.IsValid || !maps.TryAttachPacked(handle, finish.Detail, image.Width, image.Height))
            {
                throw new InvalidDataException("Cannot attach vehicle detail.");
            }

            var result = new VehicleFinish(handle, entry.GetProperty("Bindings"));
            logger.Information("Materials", $"Vehicle finish {name} ({image.Width}x{image.Height}).");
            return result;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
            or ArgumentException or JsonException or KeyNotFoundException or InvalidOperationException
            or FormatException or GraphicsDeviceException or TextureFormatException or OverflowException)
        {
            if (handle.IsValid)
            {
                maps.Release(handle);
                device.DestroyTexture(handle);
            }

            logger.Warning("Materials", $"Skipping vehicle finish {name}: {ex.Message}");
            return null;
        }
    }
}
