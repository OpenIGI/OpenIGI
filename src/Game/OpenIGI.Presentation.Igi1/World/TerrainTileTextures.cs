using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Threading;
using OpenIGI.Formats.Textures;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>The level's ground tiles on the device, with the surface-detail maps derived from them.</summary>
/// <remarks>
/// The chunk cache names tiles by index rather than by handle, so the whole set can be destroyed and put
/// back up from another atlas without the geometry noticing. See <see cref="Reload"/>.
/// </remarks>
internal sealed class TerrainTileTextures
{
    private const string LogCategory = "Terrain";

    private readonly IGraphicsDevice _device;
    private readonly IOpenIgiLogger _logger;
    private readonly MaterialDetailPack? _detailMaps;
    private readonly MaterialLibrary _materials;
    private readonly Engine.Resources.ResourceOverrides? _overrides;
    private readonly IWorkScheduler _work;
    private TerrainMaterial[] _profiles = [];
    private float[] _grassDensity = [];
    private float[]? _scanDensity;
    internal float[] GrassDensity => _scanDensity is not null && UsesGround(0) ? _scanDensity : _grassDensity;
    internal GrassProfile Grass { get; private set; } = GrassProfile.Default;
    private TextureHandle[] _corrected = [];
    private TextureHandle[] _authored = [];
    private GroundChoices?[] _ground = [];
    private TerrainScans? _scans;
    private TextureHandle[] _tiles = [];

    /// <summary>Initializes a new instance of the <see cref="TerrainTileTextures"/> class and uploads the tiles.</summary>
    /// <param name="device">The device to upload to.</param>
    /// <param name="logger">Where to report upload problems.</param>
    /// <param name="detailMaps">The derived surface-detail maps, or <see langword="null"/> for none.</param>
    /// <param name="tiles">The atlas to draw the ground from, or <see langword="null"/> for none.</param>
    /// <param name="derivedDetail">Detail maps already derived for the tiles, or <see langword="null"/>.</param>
    /// <param name="materials">Optional profiles for the decoded ground tiles.</param>
    /// <param name="tileOverride">Relative path of the resolved HD atlas if overridden.</param>
    /// <param name="overrides">Content layers for the HD material archives.</param>
    /// <param name="work">Optional scheduler for CPU preparation before upload.</param>
    /// <param name="deferAuthored">Show only colour until the preview becomes playable.</param>
    public TerrainTileTextures(
        IGraphicsDevice device,
        IOpenIgiLogger logger,
        MaterialDetailPack? detailMaps,
        TexAtlasFile? tiles,
        IReadOnlyList<Bgra32[]>? derivedDetail,
        MaterialLibrary? materials = null,
        string? tileOverride = null,
        Engine.Resources.ResourceOverrides? overrides = null,
        IWorkScheduler? work = null,
        bool deferAuthored = false)
    {
        _device = device;
        _logger = logger;
        _detailMaps = detailMaps;
        _materials = materials ?? MaterialLibrary.Empty;
        _overrides = overrides;
        _work = work ?? InlineWorkScheduler.Instance;
        UploadTiles(tiles, derivedDetail, tileOverride, deferAuthored);
    }

    /// <summary>Gets how many ground tiles were uploaded from the level's atlas.</summary>
    public int Count => _tiles.Length;

    /// <summary>Gets a tile's texture, or <see cref="TextureHandle.None"/> for an index outside the atlas.</summary>
    public TextureHandle this[int index]
    {
        get
        {
            if ((uint)index >= (uint)_tiles.Length)
            {
                return TextureHandle.None;
            }

            if (IsAuthored(index))
            {
                if (_scans is not null && MaterialCVars.GroundMode.Value != 0)
                {
                    return _scans[index].Handle;
                }

                return _ground[index]?.Select(_authored[index]) ?? _authored[index];
            }

            return Fallback(index);
        }
    }

    internal TextureHandle Fallback(int index) =>
        _corrected[index].IsValid && !GraphicsPresetRegistry.Default.IsVanillaLook
            ? _corrected[index] : _tiles[index];

    /// <summary>Returns the inspected name for an atlas layer.</summary>
    /// <param name="index">Tile number in the current atlas.</param>
    /// <returns>The name, if the pixels match a known tile.</returns>
    public string? LabelFor(int index) => IsAuthored(index) ? $"{_profiles[index].Label} • PBR{(UsesGround(index) ? " " + MaterialCVars.GroundLabel + " " + _scans?[index].Name : "")}"
        : (uint)index < (uint)_profiles.Length ? _profiles[index].Label : null;

    internal bool UsesGround(int index) => IsAuthored(index) && (_scans is not null || _ground[index] is not null) && MaterialCVars.GroundMode.Value != 0;

    internal int ScanRepeats(int index) => UsesGround(index) && _scans is not null ? _scans[index].Repeats : 0;

    // The blend retains the HD terrain's own UV layout in the spare lightmap
    // slot. Use the same calibrated cliff colours seen with PBR switched off.
    internal TextureHandle Landscape(int index) =>
        MaterialCVars.GroundMode.Value == 1 && UsesGround(index) ? Fallback(index) : TextureHandle.None;

    internal bool IsAuthored(int index) => (uint)index < (uint)_authored.Length && _authored[index].IsValid
        && _detailMaps is not null && AuthoredSurface.Enabled;

    /// <summary>Uploads the level's ground tiles once.</summary>
    /// <remarks>
    /// Eighteen 128×128 tiles is a third of a megabyte, and a chunk can name any of them, so there is
    /// nothing to gain from doing this on demand. Each chunk draws inside one tile, hence the clamping.
    /// </remarks>
    private void UploadTiles(TexAtlasFile? tiles, IReadOnlyList<Bgra32[]>? derivedDetail, string? tileOverride,
        bool deferAuthored = false)
    {
        if (tiles is not { } atlas || atlas.Tiles.Count == 0)
        {
            _logger.Warning(LogCategory, "The level ships no ground texture atlas; the terrain draws untextured.");
            return;
        }

        TextureHandle[] handles = new TextureHandle[atlas.Tiles.Count];
        _profiles = new TerrainMaterial[handles.Length];
        _grassDensity = new float[handles.Length];
        _corrected = new TextureHandle[handles.Length];
        _authored = new TextureHandle[handles.Length];
        _ground = new GroundChoices?[handles.Length];
        _tiles = handles;
        int uploadedWidth = atlas.TileWidth;
        int uploadedHeight = atlas.TileHeight;
        for (int i = 0; i < handles.Length; i++)
        {
            TextureImage tile = atlas.Tiles[i].WithMipChain();
            uploadedWidth = tile.Width;
            uploadedHeight = tile.Height;
            try
            {
                handles[i] = UploadColour(tile);
            }
            catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
            {
                _logger.Warning(LogCategory, $"Ground tile {i} did not upload: {ex.Message}");
            }
        }

        if (!deferAuthored)
        {
            PrepareMaterials(atlas, tileOverride, derivedDetail);
        }

        // The UPLOADED size, not the atlas's declared one. Those are the same number until the overrides
        // folder replaces the atlas, and then reporting the header's is actively misleading -- it would
        // say 128x128 for ground that went up at 1024.
        _logger.Information(
            LogCategory,
            $"Ground tiles: {handles.Length} of {uploadedWidth}x{uploadedHeight}"
                + (uploadedWidth != atlas.TileWidth ? $" (atlas declares {atlas.TileWidth}x{atlas.TileHeight})." : "."));
    }

    internal void PrepareMaterials(TexAtlasFile atlas, string? tileOverride, IReadOnlyList<Bgra32[]>? derivedDetail = null)
    {
        if (atlas.Tiles.Count != _tiles.Length)
        {
            return;
        }

        // Cold starts bypass the preview loader. Keep the equivalent CPU work off
        // the serial upload path, with the same single-thread fallback as previews.
        if (derivedDetail is not { Count: > 0 } && _detailMaps is { DeriveMissing: true })
        {
            var prepared = new Bgra32[_tiles.Length][];
            _work.ForRange(0, _tiles.Length, Math.Min(8, Environment.ProcessorCount), i =>
            {
                var image = atlas.Tiles[i];
                prepared[i] = MaterialDetailPack.Derive(image.GetLevel(0), image.Width, image.Height);
            });
            derivedDetail = prepared;
        }

        Grass = GrassProfile.Default;
        if (AuthoredSurface.TryMaterialFile(_overrides, GrassProfile.Path, out var bytes))
        {
            try
            {
                Grass = GrassProfile.Read(bytes);
                _logger.Information(LogCategory, "Packed vegetation: grass.");
            }
            catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidDataException)
            {
                _logger.Warning(LogCategory, $"Using default grass: {ex.Message}");
            }
        }

        for (int i = 0; i < _tiles.Length; i++)
        {
            TextureImage tile = atlas.Tiles[i];
            var packed = derivedDetail is not null && i < derivedDetail.Count ? derivedDetail[i] : null;
            if (packed is { Length: > 0 })
            {
                _detailMaps?.TryAttachPacked(_tiles[i], packed, tile.Width, tile.Height, TextureAddressMode.Clamp);
            }
            else
            {
                _detailMaps?.AttachDerived(_tiles[i], tile.GetLevel(0), tile.Width, tile.Height);
            }

            _profiles[i] = _materials.TerrainFor(tile.GetLevel(0));
            _grassDensity[i] = Grass.Weight(_profiles[i].Label);
            if (_profiles[i].HighlightKnee != 0)
            {
                // Keep the original available for live switches to Vanilla.
                Bgra32[] pixels = tile.GetLevel(0).ToArray();
                _profiles[i].Calibrate(pixels);
                try
                {
                    _corrected[i] = UploadColour(TextureImage.FromPixels(tile.Width, tile.Height, pixels).WithMipChain());
                    _detailMaps?.AttachDerived(_corrected[i], pixels, tile.Width, tile.Height);
                }
                catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
                {
                    _logger.Warning(LogCategory, $"Corrected ground tile {i} did not upload: {ex.Message}");
                }
            }
        }

        if (_detailMaps is null || _overrides is null || tileOverride is null)
        {
            return;
        }

        AuthoredSurface?[] sources = new AuthoredSurface?[_authored.Length];
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i] = TryUploadAuthored(tileOverride, i, atlas.Tiles[i], _detailMaps);
        }

        if (sources.All(source => source is not null))
        {
            _scans = TerrainScans.TryLoad(atlas, _device, _detailMaps, _logger, _overrides);
            if (_scans is not null)
            {
                _scanDensity = new float[_profiles.Length];
                for (int i = 0; i < _profiles.Length; ++i)
                {
                    _scanDensity[i] = Grass.ScanWeight(_profiles[i].Label, _scans[i].Name);
                }
            }
        }

        if (_scans is null)
        {
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i] is { } source)
                {
                    _ground[i] = GroundChoices.TryUpload(source, _device, _detailMaps, TextureAddressMode.Repeat,
                        _logger, $"{tileOverride} tile {i}", terrain: true);
                }
            }
        }
    }

    private AuthoredSurface? TryUploadAuthored(string archive, int index, TextureImage tile, MaterialDetailPack maps)
    {
        try
        {
            if (AuthoredSurface.ReadTile(archive, index, tile, _overrides) is not { } authored)
            {
                return null;
            }

            // Read the original BGRA above, never the calibrated fallback. Keep both for look switches.
            TextureHandle handle = authored.Upload(_device, maps, TextureAddressMode.Clamp);
            if (handle.IsValid)
            {
                _authored[index] = handle;
                _logger.Information(LogCategory, $"Authored terrain {archive} tile {index} ({authored.Width}x{authored.Height}).");
                return authored;
            }

            _logger.Warning(LogCategory, $"No authored terrain detail bound for tile {index}.");
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
            or ArgumentException or System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException
            or FormatException or GraphicsDeviceException or TextureFormatException or OverflowException)
        {
            _logger.Warning(LogCategory, $"Skipping authored terrain tile {index}: {ex.Message}");
        }

        return null;
    }

    // Chunk UVs run to the edges. Repeating here bleeds the opposite edge into every border.
    private TextureHandle UploadColour(TextureImage tile) => _device.CreateTexture(
        new TextureDescription(tile.Width, tile.Height, tile.MipLevels, TextureFilter.Linear, TextureAddressMode.Clamp),
        tile.Pixels);

    /// <summary>Destroys the tiles and uploads the new atlas's in their place.</summary>
    /// <param name="tiles">The atlas to draw the ground from, or <see langword="null"/> for none.</param>
    /// <param name="tileOverride">Relative path of the resolved HD atlas if overridden.</param>
    /// <remarks>See <see cref="TerrainRenderer.ReloadTiles"/> for why the detail maps are derived again.</remarks>
    public void Reload(TexAtlasFile? tiles, string? tileOverride = null)
    {
        Destroy();
        UploadTiles(tiles, derivedDetail: null, tileOverride);
    }

    /// <summary>Gives every tile and its detail maps back.</summary>
    public void Destroy()
    {
        foreach (TextureHandle tile in _tiles.Concat(_corrected).Concat(_authored))
        {
            if (tile.IsValid)
            {
                _detailMaps?.Release(tile);
                _device.DestroyTexture(tile);
            }
        }

        _tiles = [];
        _profiles = [];
        _grassDensity = [];
        _scanDensity = null;
        _corrected = [];
        _authored = [];
        foreach (var choice in _ground)
        {
            choice?.Release(_device, _detailMaps!);
        }

        _ground = [];
        _scans?.Release(_device, _detailMaps!);
        _scans = null;
    }
}
