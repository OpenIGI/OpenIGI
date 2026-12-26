using System.Text.Json;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Resources;
using OpenIGI.Formats.Textures;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>The world's diffuse textures: loaded by name the first time a draw asks, uploaded once and kept.</summary>
/// <remarks>
/// Takes a texture decoded ahead on a worker when <see cref="Decoded"/> holds one, and otherwise reads
/// and prepares it here; both paths upload through the same code and register the same detail maps.
/// </remarks>
internal sealed class WorldTextureCache
{
    private const string LogCategory = "World";

    private readonly IGraphicsDevice _device;
    private readonly ResourceRegistry _resources;
    private readonly IOpenIgiLogger _logger;
    private readonly Dictionary<string, TextureHandle> _textures = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _missingTextures = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, MaterialLabelGrid.Upload> _uploads = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<TextureHandle, MaterialLabelGrid.Upload> _scaledUploads = [];
    private readonly Dictionary<TextureHandle, ((int Lower, int Upper) Bounds, string? HousingOn)> _authored = [];
    private readonly Dictionary<TextureHandle, TextureHandle> _finishes = [];
    private readonly Dictionary<TextureHandle, GroundChoices> _ground = [];
    private readonly Dictionary<TextureHandle, VehicleFinish> _vehicles = [];
    private readonly Dictionary<TextureHandle, VehicleFinish> _models = [];
    private readonly Dictionary<string, WindowFrame> _windowFrames;
    private readonly HashSet<TextureHandle> _vary = [];
    private readonly Dictionary<TextureHandle, (int U, int V)> _detailRepeats = [];
    private int _groundMode = MaterialCVars.GroundMode.Value;
    private bool _useAuthored = AuthoredSurface.Supported;
    private bool _repairCutouts = GraphicsPresetRegistry.Default.Look != GraphicsPreset.Vanilla;
    private bool _showDetail = MaterialCVars.MaterialDetailEnabled.Value;

    internal bool LookChanged => _useAuthored != AuthoredSurface.Supported
        || _repairCutouts != (GraphicsPresetRegistry.Default.Look != GraphicsPreset.Vanilla);

    internal bool SwitchDetail()
    {
        bool show = MaterialCVars.MaterialDetailEnabled.Value;
        if (show == _showDetail && _groundMode == MaterialCVars.GroundMode.Value)
        {
            return false;
        }

        _showDetail = show;
        _groundMode = MaterialCVars.GroundMode.Value;
        return _finishes.Count != 0;
    }

    private TextureHandle Select(TextureHandle diffuse) =>
        _showDetail && _finishes.TryGetValue(diffuse, out var finish) ? finish : diffuse;

    internal TextureHandle GetSurfaceTexture(string name, string model, MeshGeometry geometry, MeshSubset subset)
    {
        var prior = GetModelTexture(name, model, subset.MaterialSlot);
        return _groundMode != 0 && _ground.TryGetValue(prior, out var choices) && choices.Matches(model, geometry, subset)
            ? choices.Select(prior) : prior;
    }

    internal TextureHandle GetModelTexture(string name, string model, int slot)
    {
        var prior = GetTexture(name);
        if (_models.TryGetValue(prior, out var finish) && finish.Matches(model, slot))
        {
            return finish.Handle;
        }

        return _vehicles.TryGetValue(prior, out var vehicle) && vehicle.Matches(model, slot) ? vehicle.Handle : prior;
    }

    internal SurfaceMaterial ForUpload(TextureHandle texture, SurfaceMaterial original) =>
        _authored.TryGetValue(texture, out var surface)
            ? original with
            {
                AuthoredDetail = true, Matte = false, PorousAlbedoScale = null,
                EmissionBounds = surface.Bounds.Upper > 0 ? surface.Bounds : original.EmissionBounds,
                GroundOrigin = _vary.Contains(texture) ? (0f, 0f) : null,
                MeshDetailRepeats = _detailRepeats.GetValueOrDefault(texture),
            }
            : original;

    internal bool IsHousing(TextureHandle texture, string model) =>
        _authored.TryGetValue(texture, out var surface)
        && string.Equals(surface.HousingOn, model, StringComparison.OrdinalIgnoreCase);

    internal MaterialLabelGrid.Upload UploadFor(string? name, TextureHandle handle)
    {
        if (_showDetail && _scaledUploads.TryGetValue(handle, out var scaled))
        {
            return scaled;
        }

        var image = name is null ? default : _uploads.GetValueOrDefault(name);
        return _showDetail ? image : image with { PackedDetail = false };
    }

    internal string? InspectOverride(string name)
    {
        string id = LoadedPack.TextureResourceName(name);
        if (!_resources.IsOverridden(id) || !_resources.TryGetEntry(id, out var entry))
        {
            return null;
        }

        string? archive = _resources.Overrides?.ArchiveFor(
            OpenIGI.Core.Resources.OverridePath.For(entry.Parent, entry.Name), _resources.OverrideStamp(id));
        if (archive is null)
        {
            return null;
        }

        string digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(entry.Data.Span));
        return $"{archive} {entry.Name} {digest}";
    }

    private void RecordUpload(string name, int width, int height, bool packed) =>
        _uploads[name] = new(width, height, _resources.IsOverridden(LoadedPack.TextureResourceName(name)), packed);

    /// <summary>Initializes the cache over the device it uploads to and the registry it reads from.</summary>
    /// <param name="device">The device to upload to.</param>
    /// <param name="resources">Where texture bytes are read from.</param>
    /// <param name="logger">Where to report upload problems.</param>
    internal WorldTextureCache(IGraphicsDevice device, ResourceRegistry resources, IOpenIgiLogger logger)
    {
        _device = device;
        _resources = resources;
        _logger = logger;
        _windowFrames = WindowFrame.Load(logger);
    }

    /// <summary>Gets or sets the derived surface-detail maps, or <see langword="null"/> for none.</summary>
    internal MaterialDetailPack? DetailMaps { get; set; }

    /// <summary>Gets or sets the level's textures, decoded ahead on worker threads.</summary>
    internal TextureDecodeCache? Decoded { get; set; }

    /// <summary>Drops every uploaded diffuse texture and the decode cache, so the next draw loads them all again.</summary>
    internal void Reload()
    {
        Release();
        _useAuthored = AuthoredSurface.Supported;
        _repairCutouts = GraphicsPresetRegistry.Default.Look != GraphicsPreset.Vanilla;
        _showDetail = MaterialCVars.MaterialDetailEnabled.Value;

        // A name that had no texture before may well have one now, and the other way round.
        _missingTextures.Clear();

        Decoded = null;
    }

    /// <summary>Releases every uploaded texture and its detail maps, as disposing the renderer does.</summary>
    internal void Release()
    {
        foreach (TextureHandle texture in _textures.Values.Concat(_finishes.Values)
                     .Concat(_vehicles.Values.Select(v => v.Handle)).Concat(_models.Values.Select(v => v.Handle)))
        {
            if (!texture.IsValid)
            {
                continue;
            }

            DetailMaps?.Release(texture);
            _device.DestroyTexture(texture);
        }

        _textures.Clear();
        _vehicles.Clear();
        _models.Clear();
        foreach (var choice in _ground.Values)
        {
            choice.Release(_device, DetailMaps!);
        }

        _ground.Clear();
        _vary.Clear();
        _detailRepeats.Clear();
        _finishes.Clear();
        _uploads.Clear();
        _scaledUploads.Clear();
        _authored.Clear();
    }

    /// <summary>Gets a texture by name, loading and uploading it the first time it is asked for.</summary>
    /// <param name="name">The texture's name, as a pack's material slot gives it.</param>
    /// <returns>The texture, or none when it could not be loaded.</returns>
    internal TextureHandle GetTexture(string name)
    {
        if (_textures.TryGetValue(name, out TextureHandle cached))
        {
            return Select(cached);
        }

        // Decoded on a worker while the backdrop was being built, if one was offered. Everything from
        // the file down to the corrected mip chain has then already happened, and what is left here is
        // the upload -- which is the only part that had to be on this thread in the first place.
        if (Decoded is not null && Decoded.TryTakeSurface(name, out DecodedSurface? ready))
        {
            TextureHandle prepared = TextureHandle.None;
            if (ready is not null)
            {
                try
                {
                    prepared = ready.Compressed is { } blocks
                        ? CreateFromCompressed(name, blocks, ready.CompressedDetail)
                        : ready.Image is { } image
                            ? CreateFromDecoded(name, image, ready.Detail)
                            : TextureHandle.None;
                }
                catch (GraphicsDeviceException ex)
                {
                    _logger.Warning(LogCategory, $"Texture '{name}' did not load: {ex.Message}");
                }
            }

            _textures[name] = prepared;
            return Select(prepared);
        }

        TextureHandle handle = TextureHandle.None;
        string resource = LoadedPack.TextureResourceName(name);

        if (_resources.TryLoad(resource, out ReadOnlyMemory<byte> bytes))
        {
            try
            {
                // An upscaled replacement if the player built one, the game's own texture otherwise. Asked
                // only for names the registry HAS -- a name the level never declared is still one the level
                // never declared, and letting a stray PNG conjure one would let a pack add textures the game
                // does not ask for. Normally the decode cache has already done this on a worker; this is the
                // same substitution for whatever the cache never saw, so the two paths cannot disagree.
                SurfaceAsset asset = _device.Capabilities.SupportsBlockCompression
                    ? SurfaceAssetReader.ReadKeepingBlocks(bytes)
                    : SurfaceAssetReader.Read(bytes.Span);

                // A texture pack's stored chain: everything below was done to it when the pack was built.
                if (asset.CompressedDiffuse is { } blocks)
                {
                    handle = CreateFromCompressed(name, blocks, asset.CompressedDetail);
                    _textures[name] = handle;
                    return Select(handle);
                }

                TextureImage image = asset.Diffuse;

                // The wire of a fence, the slats of a grille, the leaves of a canopy: everything drawn as
                // a cut-out quad loses its coverage as the chain averages down, so it thins with distance
                // and flickers as the level crosses over. Restored before the chain is uploaded, against
                // the same cutoff the shaders test. Textures that are opaque, or that are entirely holes,
                // are left alone -- there is no coverage to preserve and scaling would corrupt a channel
                // nothing reads.
                // Most of this game's textures carry a single level, and this backend generates none --
                // so without this the whole world was sampled at full resolution however far away it was,
                // which sparkles on every surface and makes thin things crawl.
                // A cut-out's partly-covered edge texels would be discarded by the half-alpha test, which
                // thins barbed wire visibly against the sky (see AlphaCoverage.WidenCutout). Widened
                // first, so the chain below filters the alpha we actually intend to keep. Real
                // transparencies -- window glass above all -- are classified out and left alone.
                // Classified from level zero before the alpha is touched. A cut-out needs its chain rebuilt
                // even when it shipped with one: a chain imported by the original tool carries the black of
                // the transparent gaps in every level, so the wire goes dark at distance -- the far fences
                // that read pure black under a render scale. Rebuilding from level zero runs the alpha-
                // weighted filter that keeps the wire's colour; an opaque surface keeps whatever chain it
                // has and only generates one if it shipped without.
                bool cutout = AlphaCoverage.IsCutout(image.GetLevel(0));

                image.WidenCutoutAlpha(TextureDecodeCache.AlphaTestCutoff);

                image = cutout ? image.RebuildMipChain() : image.WithMipChain();
                image.PreserveAlphaCoverage(TextureDecodeCache.AlphaTestCutoff);

                handle = CreateFromDecoded(name, image, asset.Detail);
            }
            catch (Exception ex) when (ex is TextureFormatException or ArgumentException or GraphicsDeviceException)
            {
                _logger.Warning(LogCategory, $"Texture '{name}' did not load: {ex.Message}");
            }
        }
        else if (_missingTextures.Add(name))
        {
            _logger.Warning(LogCategory, $"Texture '{resource}' is not registered.");
        }

        _textures[name] = handle;
        return Select(handle);
    }

    private WindowFrame? FindFrame(string name, int width, int height)
    {
        if (!_windowFrames.TryGetValue(name, out var frame) || !(frame.IsCutout ? _repairCutouts : _useAuthored))
        {
            return null;
        }

        string id = LoadedPack.TextureResourceName(name);
        if (!_resources.IsOverridden(id) || !_resources.TryGetEntry(id, out var entry))
        {
            return null;
        }

        if (!frame.Matches(entry.Data.Span, width, height))
        {
            _logger.Warning(LogCategory, $"Skipping frame mask {name}: HD image changed.");
            return null;
        }

        _logger.Information(LogCategory, $"HD frame mask {name} ({width}x{height}).");
        return frame;
    }

    /// <summary>Uploads an already-decoded image and registers whatever derives from it.</summary>
    /// <param name="name">The texture's name, which the detail pack keys its maps by.</param>
    /// <param name="image">The decoded chain, from the cache or from this thread.</param>
    /// <param name="detail">
    /// The packed surface map the asset carried, or <see langword="null"/> when it carried none — which
    /// is every texture the game itself ships, and every replacement built without them.
    /// </param>
    /// <returns>The uploaded texture.</returns>
    /// <remarks>
    /// The half of <see cref="GetTexture"/> that has to be on the render thread, split out so the
    /// decoded-ahead path and the decode-here path upload through exactly the same code.
    /// </remarks>
    private TextureHandle CreateFromCompressed(string name, CompressedTextureImage image, CompressedTextureImage? detail)
    {
        if (FindFrame(name, image.Width, image.Height) is { } frame)
        {
            return CreateFromDecoded(name, image.Decode(), detail?.Decode(), frame);
        }

        TextureImage? proxy = image.Proxy;
        TextureHandle handle = _device.CreateCompressedTexture(
            new TextureDescription(image.Width, image.Height, image.MipLevels, TextureFilter.Linear, TextureAddressMode.Repeat),
            image.Format,
            image.Levels.Span,
            proxy is null ? default : proxy.GetLevel(0),
            proxy?.Width ?? 0,
            proxy?.Height ?? 0);
        if (handle.IsValid && TryAuthored(name, image.Width, image.Height, null, out var authored))
        {
            _finishes.Add(handle, authored);
            return handle;
        }

        RecordUpload(name, image.Width, image.Height, detail is not null);

        // The pack's own map when it carries one, compressed beside the picture; otherwise a map cached
        // by name. Nothing is derived from a compressed picture -- there are no full-size pixels to derive
        // from, and a pack that wants maps ships them.
        if (detail is not null)
        {
            DetailMaps?.AttachCompressed(
                handle, detail.Format, detail.Width, detail.Height, detail.MipLevels, detail.Levels.Span);
        }
        else
        {
            DetailMaps?.Attach(DetailKey(name), handle);
        }

        return handle;
    }

    // The detail pack keys a replaced texture apart from the shipped one, so neither is handed the
    // other's derived map.
    private string DetailKey(string name) =>
        MaterialDetailPack.KeyFor(name, _resources.OverrideStamp(LoadedPack.TextureResourceName(name)));

    private TextureHandle CreateFromDecoded(string name, TextureImage image, TextureImage? detail = null, WindowFrame? frame = null)
    {
        frame ??= FindFrame(name, image.Width, image.Height);
        image = frame?.Apply(image) ?? image;
        TextureHandle handle = _device.CreateTexture(
            new TextureDescription(image.Width, image.Height, image.MipLevels, TextureFilter.Linear, TextureAddressMode.Repeat),
            image.Pixels);
        if (handle.IsValid && TryAuthored(name, image.Width, image.Height, frame, out var authored))
        {
            _finishes.Add(handle, authored);
            return handle;
        }

        RecordUpload(name, image.Width, image.Height, detail is not null);

        // The derived normal, roughness and occlusion this game never shipped. Registered against the
        // texture rather than carried through the draw, so nothing below this line knows the maps exist.
        //
        // The asset's OWN map wins when it carries one: a replacement in the overrides folder holds the
        // map derived from the picture it replaces, at the same resolution and by a better estimator than
        // the one this process can run between frames. Without one, the top level goes to the pack so a
        // texture nothing has derived for can derive its own instead of staying flat forever.
        if (detail is not null)
        {
            DetailMaps?.AttachPacked(handle, detail.GetLevel(0), detail.Width, detail.Height);
        }
        else
        {
            DetailMaps?.Attach(DetailKey(name), handle, image.GetLevel(0), image.Width, image.Height);
        }

        return handle;
    }

    private bool TryAuthored(string name, int width, int height, WindowFrame? frame, out TextureHandle handle)
    {
        handle = TextureHandle.None;
        if (!_useAuthored || DetailMaps is not { } maps)
        {
            return false;
        }

        try
        {
            if (AuthoredSurface.Resolve(_resources, name, width, height) is not { } surface)
            {
                return false;
            }

            handle = surface.Upload(_device, maps, TextureAddressMode.Repeat, frame);
            if (handle.IsValid)
            {
                _authored.Add(handle, (surface.EmissionBounds, surface.HousingOn));
                // The selected archive can opt into a second set of model/slot bindings.
                // Match the resolved PBR dimensions, even for scaled sheets shared with buildings.
                if (surface.HasModelFinish && VehicleFinish.TryUpload("Model_" + name, surface, _device, maps, _logger) is { } model)
                {
                    _models.Add(handle, model);
                    _authored.Add(model.Handle, default);
                    _scaledUploads[model.Handle] = model.UploadInfo;
                }

                // Companions bind to the original HD dimensions, even with higher-resolution maps.
                // A scaled mission-specific binding owns its finish on shared keys.
                bool originalSize = surface.Width == width && surface.Height == height;
                if (originalSize && VehicleFinish.TryUpload(name, surface, _device, maps, _logger) is { } vehicle)
                {
                    _vehicles.Add(handle, vehicle);
                    _authored.Add(vehicle.Handle, default);
                    _scaledUploads[vehicle.Handle] = vehicle.UploadInfo;
                }

                if (originalSize
                    && GroundChoices.TryUpload(surface, _device, maps, TextureAddressMode.Repeat, _logger, name) is { } choices)
                {
                    _ground.Add(handle, choices);
                    _authored.Add(choices.Blend, default);
                    _authored.Add(choices.Scans, default);
                    _scaledUploads[choices.Blend] = _scaledUploads[choices.Scans] = choices.UploadInfo;
                    if (choices.DetailRepeats != default)
                    {
                        _detailRepeats.Add(choices.Blend, choices.DetailRepeats);
                        _detailRepeats.Add(choices.Scans, choices.DetailRepeats);
                    }
                    if (choices.Vary)
                    {
                        _vary.Add(choices.Blend);
                        _vary.Add(choices.Scans);
                    }
                }

                RecordUpload(name, width, height, true);
                if (surface.Width != width || surface.Height != height)
                {
                    _scaledUploads[handle] = new(surface.Width, surface.Height, true, true);
                }

                _logger.Information(LogCategory, $"Authored surface {name} ({surface.Width}x{surface.Height}){(surface.IsCompressed ? " BC" : "")}.");
                return true;
            }

            _logger.Warning(LogCategory, $"No authored detail bound for {name}. Using original surface.");
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
            or ArgumentException or JsonException or KeyNotFoundException or InvalidOperationException
            or FormatException or GraphicsDeviceException or TextureFormatException or OverflowException)
        {
            _logger.Warning(LogCategory, $"Skipping authored surface {name}: {ex.Message}");
        }

        return false;
    }
}
