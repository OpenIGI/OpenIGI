using System.Runtime.InteropServices;
using OpenIGI.Rendering.Rhi;

namespace OpenIGI.Rendering.Pipeline;

/// <summary>The tracks in the lying snow: the device's copy of the map, kept a tile at a time.</summary>
public sealed partial class GraphicsDevice
{
    private IRhiTexture? _snowPrints;
    private IRhiTextureView? _snowPrintsView;
    private SnowPrintWindow _snowPrintWindow = SnowPrintWindow.None;
    private readonly Half[] _snowPrintTile = new Half[SnowPrintField.TileCells * SnowPrintField.TileCells * SnowPrintField.Channels];

    /// <inheritdoc/>
    /// <remarks>
    /// The image is made the first time there is a map and kept for the run: four halves a texel, which every
    /// backend filters and binds as an ordinary sampled texture. Only the tiles written since the last frame
    /// are copied, so a frame of someone walking costs a few eight-kilobyte writes.
    /// </remarks>
    public void SetSnowPrints(SnowPrintField? prints)
    {
        ThrowIfDisposed();

        if (prints is null || !prints.Window.IsPresent)
        {
            _snowPrintWindow = SnowPrintWindow.None;
            return;
        }

        if (_snowPrints is null)
        {
            _snowPrints = _device.CreateTexture(new RhiTextureDescriptor(
                SnowPrintField.Size,
                SnowPrintField.Size,
                RhiTextureFormat.Rgba16Float,
                RhiTextureUsage.Sampled | RhiTextureUsage.CopyDestination,
                Label: "snow prints"));
            _snowPrintsView = _snowPrints.CreateView(new RhiTextureViewDescriptor(Label: "snow prints"));
            prints.MarkAllDirty();
        }

        const int Cells = SnowPrintField.TileCells;
        const int RowBytes = Cells * SnowPrintField.Channels * 2;
        foreach (int tile in prints.DirtyTiles)
        {
            prints.CopyTile(tile, _snowPrintTile);
            _device.WriteTexture(
                new RhiTextureRegion(
                    _snowPrints,
                    0,
                    new RhiOrigin3D((tile % SnowPrintField.Tiles) * Cells, (tile / SnowPrintField.Tiles) * Cells, 0)),
                MemoryMarshal.AsBytes(_snowPrintTile.AsSpan()),
                RowBytes,
                new RhiExtent3D(Cells, Cells));
        }

        prints.ClearDirty();
        _snowPrintWindow = prints.Window;
    }

    /// <summary>Points the shading at the tracks, or at a stand-in where there are none.</summary>
    private void BindSnowPrints() =>
        _shading?.BindSnowPrints(_snowPrintWindow.IsPresent ? _snowPrintsView : null);

    private void DisposeSnowPrints()
    {
        _snowPrintsView?.Dispose();
        _snowPrints?.Dispose();
        _snowPrintsView = null;
        _snowPrints = null;
        _snowPrintWindow = SnowPrintWindow.None;
    }
}
