namespace OpenIGI.Rendering;

/// <summary>Where the footprint map lies over the world this frame.</summary>
/// <param name="OriginX">The world cell at the window's west edge.</param>
/// <param name="OriginY">The world cell at its south edge.</param>
/// <param name="CellMetres">How wide a cell is, in metres.</param>
/// <param name="Size">How many cells across and down the window is; nought for no map.</param>
/// <param name="BaseZ">The world height the surfaces' heights are held against, in metres.</param>
public readonly record struct SnowPrintWindow(int OriginX, int OriginY, float CellMetres, int Size, float BaseZ)
{
    /// <summary>Gets a window that holds nothing.</summary>
    public static SnowPrintWindow None => default;

    /// <summary>Gets whether there is a map to read.</summary>
    public bool IsPresent => Size > 0 && CellMetres > 0f;
}

/// <summary>
/// The height of the tracks pressed into the lying snow, a square of the world around the eye, kept on the
/// processor and copied to the device a tile at a time as it changes.
/// </summary>
/// <remarks>
/// <para>
/// <b>Wrapped round, not slid.</b> A world cell is always held at the texel its coordinates fall on modulo the
/// map's size, so as the eye walks on only the strip it walks into is cleared and written: nothing already
/// held moves, and nothing has to be copied again.
/// </para>
/// <para>
/// <b>Each texel holds four halves:</b> the height of the snow there against the undisturbed cover, in metres
/// (below nought pressed in, above it pushed up into a rim); the height of the surface it was pressed into,
/// against the window's own base height and split in two so a half carries it exactly -- a level's heights
/// run to tens of thousands, where a half's step is several metres -- and the shading only lets a print onto a
/// surface at that height,
/// so the deck of a bridge does not show the prints on the ground under it; and one where anything has been
/// written.
/// </para>
/// <para>
/// <b>Read by the shading, wherever the cover lies.</b> Nothing is drawn: the tracks are part of the one
/// snow surface the level is shaded with, so there is no edge to them but the edge of the print.
/// </para>
/// </remarks>
public sealed class SnowPrintField
{
    /// <summary>How many cells across and down the map is.</summary>
    public const int Size = 2048;

    /// <summary>How wide a cell is, in metres: a boot is sixteen cells long and six across.</summary>
    public const float CellMetres = 0.02f;

    /// <summary>How many cells across and down a tile, the unit the map is copied to the device in.</summary>
    public const int TileCells = 32;

    /// <summary>How many tiles across and down.</summary>
    public const int Tiles = Size / TileCells;

    /// <summary>The halves a texel holds.</summary>
    public const int Channels = 4;

    /// <summary>How far apart the coarse steps of a surface's height are, in metres.</summary>
    /// <remarks>A half holds every whole number to two thousand exactly, so sixteen kilometres either way of the base.</remarks>
    public const float CoarseStepMetres = 8f;

    // The eye may wander this far from the middle of the window before it is moved under the eye again.
    private const int Slack = Size / 8;

    // A height closer to the cover than this is the cover.
    private const float Settled = 0.0015f;

    private readonly Half[] _texels = new Half[Size * Size * Channels];
    private readonly float[] _height = new float[Size * Size];
    private readonly bool[] _live = new bool[Tiles * Tiles];
    private readonly bool[] _dirty = new bool[Tiles * Tiles];
    private readonly List<int> _dirtyTiles = [];
    private readonly bool[] _changed = new bool[Tiles * Tiles];
    private readonly List<int> _changedTiles = [];
    private bool _placed;

    /// <summary>Gets the world cell at the window's west edge.</summary>
    public int OriginX { get; private set; }

    /// <summary>Gets the world cell at its south edge.</summary>
    public int OriginY { get; private set; }

    /// <summary>Gets the world height the surfaces' heights are held against, set where the window is put down.</summary>
    public double BaseZ { get; private set; }

    /// <summary>Gets or sets whether every track was wiped at once since the reader last looked.</summary>
    /// <remarks>Set here when the window is put down afresh; the reader clears it once it has redrawn everything.</remarks>
    public bool ClearedAll { get; set; }

    /// <summary>Gets whether the window has been put anywhere yet.</summary>
    public bool IsPlaced => _placed;

    /// <summary>Gets where the window lies, for the shading.</summary>
    public SnowPrintWindow Window => _placed
        ? new SnowPrintWindow(OriginX, OriginY, CellMetres, Size, (float)BaseZ)
        : SnowPrintWindow.None;

    /// <summary>Gets the tiles written since they were last taken, in the order they were first written.</summary>
    public IReadOnlyList<int> DirtyTiles => _dirtyTiles;

    /// <summary>Gets the tiles pressed or wiped since <see cref="TakeChanged"/> was last called.</summary>
    /// <remarks>
    /// Kept apart from <see cref="DirtyTiles"/>, which the device empties every frame: a second reader -- the
    /// snow's own surface, which is reshaped wherever a print is pressed -- takes these at its own pace. The slow
    /// filling-in of every print by the falling snow is not counted; that reader catches up with it now and then.
    /// </remarks>
    public IReadOnlyList<int> ChangedTiles => _changedTiles;

    /// <summary>Forgets which tiles changed, once the reader of <see cref="ChangedTiles"/> has them.</summary>
    public void TakeChanged()
    {
        foreach (int tile in _changedTiles)
        {
            _changed[tile] = false;
        }

        _changedTiles.Clear();
    }

    /// <summary>The world cells a tile holds in the window as it lies now.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The world cell at the tile's west and south corner.</returns>
    public (int CellX, int CellY) WorldCellOfTile(int tile)
    {
        int slotX = (tile % Tiles) * TileCells;
        int slotY = (tile / Tiles) * TileCells;
        return (OriginX + ((((slotX - Wrap(OriginX)) % Size) + Size) % Size), OriginY + ((((slotY - Wrap(OriginY)) % Size) + Size) % Size));
    }

    /// <summary>The height of the snow at a world point against the cover, blended from the four cells round it.</summary>
    /// <param name="x">The point's world X, in metres.</param>
    /// <param name="y">Its world Y.</param>
    /// <param name="groundZ">The height of the ground there: a cell pressed into a surface far from it does not count.</param>
    /// <returns>In metres; nought where nothing was pressed.</returns>
    public float Sample(double x, double y, double groundZ)
    {
        double gx = (x / CellMetres) - 0.5;
        double gy = (y / CellMetres) - 0.5;
        int cx = (int)Math.Floor(gx);
        int cy = (int)Math.Floor(gy);
        float fx = (float)(gx - cx);
        float fy = (float)(gy - cy);
        float a = Pressed(cx, cy, groundZ);
        float b = Pressed(cx + 1, cy, groundZ);
        float c = Pressed(cx, cy + 1, groundZ);
        float d = Pressed(cx + 1, cy + 1, groundZ);
        return (((a * (1f - fx)) + (b * fx)) * (1f - fy)) + (((c * (1f - fx)) + (d * fx)) * fy);
    }

    // A cell's height, if it was pressed into a surface within half a metre of the ground asked about.
    private float Pressed(int cellX, int cellY, double groundZ)
    {
        if (!Holds(cellX, cellY))
        {
            return 0f;
        }

        int slot = Slot(cellX, cellY);
        int t = slot * Channels;
        if (_texels[t + 3] == Half.Zero)
        {
            return 0f;
        }

        double surface = BaseZ + ((float)_texels[t + 1] * CoarseStepMetres) + (float)_texels[t + 2];
        return Math.Abs(surface - groundZ) < 0.5 ? _height[slot] : 0f;
    }

    /// <summary>The world cell a point falls in.</summary>
    /// <param name="metres">A world coordinate, in metres.</param>
    /// <returns>The cell.</returns>
    public static int CellOf(double metres) => (int)Math.Floor(metres / CellMetres);

    /// <summary>Moves the window under the eye if it has wandered from the middle.</summary>
    /// <param name="eyeX">The eye's world X, in metres.</param>
    /// <param name="eyeY">Its world Y.</param>
    /// <param name="eyeZ">Its height, which a window put down afresh holds its surfaces' heights against.</param>
    /// <param name="exposed">Filled with the blocks of world cells that came into the window, which are now clear.</param>
    /// <returns>Whether the window moved.</returns>
    public bool Centre(double eyeX, double eyeY, double eyeZ, List<(int LowX, int LowY, int HighX, int HighY)> exposed)
    {
        ArgumentNullException.ThrowIfNull(exposed);
        exposed.Clear();

        int cx = CellOf(eyeX);
        int cy = CellOf(eyeY);
        int wantX = cx - (Size / 2);
        int wantY = cy - (Size / 2);

        if (!_placed)
        {
            OriginX = wantX;
            OriginY = wantY;
            BaseZ = Math.Round(eyeZ);
            _placed = true;
            ClearAll();
            exposed.Add((OriginX, OriginY, OriginX + Size - 1, OriginY + Size - 1));
            return true;
        }

        bool moveX = Math.Abs(wantX - OriginX) > Slack;
        bool moveY = Math.Abs(wantY - OriginY) > Slack;
        if (!moveX && !moveY)
        {
            return false;
        }

        int newX = moveX ? wantX : OriginX;
        int newY = moveY ? wantY : OriginY;
        if (Math.Abs(newX - OriginX) >= Size || Math.Abs(newY - OriginY) >= Size)
        {
            // Placed, not walked: nothing of the old window is in the new one.
            OriginX = newX;
            OriginY = newY;
            BaseZ = Math.Round(eyeZ);
            ClearAll();
            exposed.Add((OriginX, OriginY, OriginX + Size - 1, OriginY + Size - 1));
            return true;
        }

        // The columns that came in, over the new window's full height; then the rows that came in, over the
        // columns that were already there.
        int keptLowX = Math.Max(OriginX, newX);
        int keptHighX = Math.Min(OriginX, newX) + Size - 1;
        if (newX != OriginX)
        {
            int lowX = newX < OriginX ? newX : OriginX + Size;
            int highX = newX < OriginX ? OriginX - 1 : newX + Size - 1;
            exposed.Add((lowX, newY, highX, newY + Size - 1));
        }

        if (newY != OriginY)
        {
            int lowY = newY < OriginY ? newY : OriginY + Size;
            int highY = newY < OriginY ? OriginY - 1 : newY + Size - 1;
            exposed.Add((keptLowX, lowY, keptHighX, highY));
        }

        OriginX = newX;
        OriginY = newY;
        foreach ((int lowX, int lowY, int highX, int highY) in exposed)
        {
            ClearBlock(lowX, lowY, highX, highY);
        }

        return true;
    }

    /// <summary>Whether a world cell is inside the window.</summary>
    /// <param name="cellX">The cell's X.</param>
    /// <param name="cellY">Its Y.</param>
    /// <returns><see langword="true"/> when it is held.</returns>
    public bool Holds(int cellX, int cellY) =>
        _placed
        && cellX >= OriginX && cellX < OriginX + Size
        && cellY >= OriginY && cellY < OriginY + Size;

    /// <summary>The height of the snow at a world cell against the undisturbed cover.</summary>
    /// <param name="cellX">The cell's X.</param>
    /// <param name="cellY">Its Y.</param>
    /// <returns>In metres; nought outside the window.</returns>
    public float HeightAt(int cellX, int cellY) => Holds(cellX, cellY) ? _height[Slot(cellX, cellY)] : 0f;

    /// <summary>Sets the height of the snow at a world cell.</summary>
    /// <param name="cellX">The cell's X.</param>
    /// <param name="cellY">Its Y.</param>
    /// <param name="height">In metres against the undisturbed cover.</param>
    /// <param name="surfaceZ">The height of the surface the snow lies on, in world metres.</param>
    public void Write(int cellX, int cellY, float height, double surfaceZ)
    {
        if (!Holds(cellX, cellY))
        {
            return;
        }

        int slot = Slot(cellX, cellY);
        _height[slot] = height;

        double above = surfaceZ - BaseZ;
        double coarse = Math.Round(above / CoarseStepMetres);
        int t = slot * Channels;
        _texels[t] = (Half)height;
        _texels[t + 1] = (Half)(float)coarse;
        _texels[t + 2] = (Half)(float)(above - (coarse * CoarseStepMetres));
        _texels[t + 3] = Half.One;

        int tile = TileOf(slot);
        _live[tile] = true;
        MarkDirty(tile);
    }

    /// <summary>Lets every track settle back towards the cover by a share of its height.</summary>
    /// <param name="keep">How much of each height is left, nought to one.</param>
    /// <returns>Whether anything changed.</returns>
    /// <remarks>Over the tiles that hold anything only, so a level with a short trail in it costs next to nothing.</remarks>
    public bool Settle(float keep)
    {
        keep = Math.Clamp(keep, 0f, 1f);
        if (keep >= 1f)
        {
            return false;
        }

        bool changed = false;
        for (int tile = 0; tile < _live.Length; tile++)
        {
            if (!_live[tile])
            {
                continue;
            }

            bool any = false;
            int baseX = (tile % Tiles) * TileCells;
            int baseY = (tile / Tiles) * TileCells;
            for (int y = 0; y < TileCells; y++)
            {
                int row = ((baseY + y) * Size) + baseX;
                for (int x = 0; x < TileCells; x++)
                {
                    int slot = row + x;
                    float h = _height[slot];
                    if (h == 0f)
                    {
                        continue;
                    }

                    h *= keep;
                    if (MathF.Abs(h) < Settled)
                    {
                        h = 0f;
                    }
                    else
                    {
                        any = true;
                    }

                    _height[slot] = h;
                    _texels[slot * Channels] = (Half)h;
                }
            }

            _live[tile] = any;

            // Filling in is slow and everywhere at once: a reader of the changed tiles catches up with it at its own pace.
            MarkDirty(tile, changedHeights: false);
            changed = true;
        }

        return changed;
    }

    /// <summary>Copies one tile's texels out, rows packed, for the device.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="destination">Room for <see cref="TileCells"/> squared texels of <see cref="Channels"/> halves.</param>
    public void CopyTile(int tile, Span<Half> destination)
    {
        int rowHalves = TileCells * Channels;
        if (destination.Length < rowHalves * TileCells)
        {
            throw new ArgumentException("The destination cannot hold a tile.", nameof(destination));
        }

        int baseX = (tile % Tiles) * TileCells;
        int baseY = (tile / Tiles) * TileCells;
        for (int y = 0; y < TileCells; y++)
        {
            _texels.AsSpan((((baseY + y) * Size) + baseX) * Channels, rowHalves)
                .CopyTo(destination.Slice(y * rowHalves, rowHalves));
        }
    }

    /// <summary>Forgets which tiles were written, once the device has them.</summary>
    public void ClearDirty()
    {
        foreach (int tile in _dirtyTiles)
        {
            _dirty[tile] = false;
        }

        _dirtyTiles.Clear();
    }

    /// <summary>Marks every tile written, for a device that has just made its copy and holds nothing.</summary>
    public void MarkAllDirty()
    {
        for (int tile = 0; tile < _dirty.Length; tile++)
        {
            MarkDirty(tile, changedHeights: false);
        }
    }

    /// <summary>Forgets every track and where the window was, as changing level does.</summary>
    public void Clear()
    {
        ClearAll();
        _placed = false;
    }

    // Where a world cell is held: its coordinates modulo the size, so a cell never moves while it is held.
    private static int Slot(int cellX, int cellY) =>
        (Wrap(cellY) * Size) + Wrap(cellX);

    private static int Wrap(int cell) => ((cell % Size) + Size) % Size;

    private static int TileOf(int slot) => ((slot / Size / TileCells) * Tiles) + ((slot % Size) / TileCells);

    private void MarkDirty(int tile, bool changedHeights = true)
    {
        if (!_dirty[tile])
        {
            _dirty[tile] = true;
            _dirtyTiles.Add(tile);
        }

        if (changedHeights && !_changed[tile])
        {
            _changed[tile] = true;
            _changedTiles.Add(tile);
        }
    }

    private void ClearAll()
    {
        Array.Clear(_texels);
        Array.Clear(_height);
        Array.Clear(_live);
        MarkAllDirty();
        Array.Clear(_changed);
        _changedTiles.Clear();
        ClearedAll = true;
    }

    private void ClearBlock(int lowX, int lowY, int highX, int highY)
    {
        for (int cy = lowY; cy <= highY; cy++)
        {
            for (int cx = lowX; cx <= highX; cx++)
            {
                int slot = Slot(cx, cy);
                if (_texels[(slot * Channels) + 3] == Half.Zero)
                {
                    continue;
                }

                _height[slot] = 0f;
                _texels.AsSpan(slot * Channels, Channels).Clear();
                MarkDirty(TileOf(slot));
            }
        }
    }
}
