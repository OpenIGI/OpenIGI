using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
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
    private TerrainMaterial[] _profiles = [];
    private TextureHandle[] _corrected = [];
    private TextureHandle[] _authored = [];
    private GroundChoices?[] _ground = [];
    private TerrainScans? _scans;
    private TextureHandle[] _tiles;

    /// <summary>Initializes a new instance of the <see cref="TerrainTileTextures"/> class and uploads the tiles.</summary>
    /// <param name="device">The device to upload to.</param>
    /// <param name="logger">Where to report upload problems.</param>
    /// <param name="detailMaps">The derived surface-detail maps, or <see langword="null"/> for none.</param>
    /// <param name="tiles">The atlas to draw the ground from, or <see langword="null"/> for none.</param>
    /// <param name="derivedDetail">Detail maps already derived for the tiles, or <see langword="null"/>.</param>
    /// <param name="materials">Optional profiles for the decoded ground tiles.</param>
    /// <param name="tileOverride">Relative path of the resolved HD atlas if overridden.</param>
    /// <param name="overrides">Content layers for the HD material archives.</param>
    public TerrainTileTextures(
        IGraphicsDevice device,
        IOpenIgiLogger logger,
        MaterialDetailPack? detailMaps,
        TexAtlasFile? tiles,
        IReadOnlyList<Bgra32[]>? derivedDetail,
        MaterialLibrary? materials = null,
        string? tileOverride = null,
        Engine.Resources.ResourceOverrides? overrides = null)
    {
        _device = device;
        _logger = logger;
        _detailMaps = detailMaps;
        _materials = materials ?? MaterialLibrary.Empty;
        _overrides = overrides;
        _tiles = UploadTiles(tiles, derivedDetail, tileOverride);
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
    private TextureHandle[] UploadTiles(TexAtlasFile? tiles, IReadOnlyList<Bgra32[]>? derivedDetail, string? tileOverride)
    {
        if (tiles is not { } atlas || atlas.Tiles.Count == 0)
        {
            _logger.Warning(LogCategory, "The level ships no ground texture atlas; the terrain draws untextured.");
            return [];
        }

        TextureHandle[] handles = new TextureHandle[atlas.Tiles.Count];
        _profiles = new TerrainMaterial[handles.Length];
        _corrected = new TextureHandle[handles.Length];
        _authored = new TextureHandle[handles.Length];
        _ground = new GroundChoices?[handles.Length];
        AuthoredSurface?[] sources = new AuthoredSurface?[handles.Length];
        int uploadedWidth = atlas.TileWidth;
        int uploadedHeight = atlas.TileHeight;
        for (int i = 0; i < handles.Length; i++)
        {
            TextureImage tile = atlas.Tiles[i].WithMipChain();
            uploadedWidth = tile.Width;
            uploadedHeight = tile.Height;
            try
            {
                Upload(tile, ref handles[i], derivedDetail is not null && i < derivedDetail.Count ? derivedDetail[i] : null);
                _profiles[i] = _materials.TerrainFor(tile.GetLevel(0));
                if (tileOverride is not null && _detailMaps is not null)
                {
                    sources[i] = TryUploadAuthored(tileOverride, i, tile, _detailMaps);
                }

                if (_profiles[i].HighlightKnee != 0)
                {
                    // Keep the original available for live switches to Vanilla. Only the two HD cliff tiles
                    // need a second upload. Derive their detail from the corrected base level as well.
                    Bgra32[] pixels = tile.GetLevel(0).ToArray();
                    _profiles[i].Calibrate(pixels);
                    Upload(TextureImage.FromPixels(tile.Width, tile.Height, pixels).WithMipChain(), ref _corrected[i], null);
                }
            }
            catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
            {
                _logger.Warning(LogCategory, $"Ground tile {i} did not upload: {ex.Message}");
            }
        }

        if (_detailMaps is not null && tileOverride is not null)
        {
            if (sources.All(source => source is not null))
            {
                _scans = TerrainScans.TryLoad(atlas, _device, _detailMaps, _logger, _overrides);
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

        // The UPLOADED size, not the atlas's declared one. Those are the same number until the overrides
        // folder replaces the atlas, and then reporting the header's is actively misleading -- it would
        // say 128x128 for ground that went up at 1024.
        _logger.Information(
            LogCategory,
            $"Ground tiles: {handles.Length} of {uploadedWidth}x{uploadedHeight}"
                + (uploadedWidth != atlas.TileWidth ? $" (atlas declares {atlas.TileWidth}x{atlas.TileHeight})." : "."));
        return handles;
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
            TextureImage image = authored.Colour;
            TextureHandle handle = _device.CreateTexture(new TextureDescription(image.Width, image.Height,
                image.MipLevels, TextureFilter.Linear, TextureAddressMode.Clamp), image.Pixels);
            if (maps.TryAttachPacked(handle, authored.Detail, image.Width, image.Height, TextureAddressMode.Clamp))
            {
                _authored[index] = handle;
                _logger.Information(LogCategory, $"Authored terrain {archive} tile {index} ({image.Width}x{image.Height}).");
                return authored;
            }
            else if (handle.IsValid)
            {
                _device.DestroyTexture(handle);
                _logger.Warning(LogCategory, $"No authored terrain detail bound for tile {index}.");
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
            or ArgumentException or System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException
            or FormatException or GraphicsDeviceException or TextureFormatException or OverflowException)
        {
            _logger.Warning(LogCategory, $"Skipping authored terrain tile {index}: {ex.Message}");
        }

        return null;
    }

    private void Upload(TextureImage tile, ref TextureHandle handle, Bgra32[]? packed)
    {
        // Chunk UVs run to the edges. Repeating here bleeds the opposite edge into every border.
        handle = _device.CreateTexture(
            new TextureDescription(tile.Width, tile.Height, tile.MipLevels, TextureFilter.Linear, TextureAddressMode.Clamp),
            tile.Pixels);

        if (packed is { Length: > 0 })
        {
            _detailMaps?.AttachPacked(handle, packed, tile.Width, tile.Height);
        }
        else
        {
            _detailMaps?.AttachDerived(handle, tile.GetLevel(0), tile.Width, tile.Height);
        }
    }

    /// <summary>Destroys the tiles and uploads the new atlas's in their place.</summary>
    /// <param name="tiles">The atlas to draw the ground from, or <see langword="null"/> for none.</param>
    /// <param name="tileOverride">Relative path of the resolved HD atlas if overridden.</param>
    /// <remarks>See <see cref="TerrainRenderer.ReloadTiles"/> for why the detail maps are derived again.</remarks>
    public void Reload(TexAtlasFile? tiles, string? tileOverride = null)
    {
        Destroy();
        _tiles = UploadTiles(tiles, derivedDetail: null, tileOverride);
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
