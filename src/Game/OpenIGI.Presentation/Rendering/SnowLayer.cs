using System.Diagnostics;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>
/// The lying snow as a surface of its own: a layer as deep as the snow over everything open to the sky, which a
/// leg sinks into, a boot leaves a hole in, a body a crater, and a walker a trench with the snow it pushed aside
/// banked along both sides.
/// </summary>
/// <remarks>
/// <para>
/// <b>Rings of tiles round the eye, finer near it.</b> The surface is cut into square tiles of
/// <see cref="SnowLayerTile.Cells"/> cells, and the tiles come in <see cref="Levels"/> sizes, each twice the last:
/// four-centimetre cells round the eye, out to more than a metre a cell a hundred metres off. Each size fills a
/// square ring round the one inside it, so the whole layer reaches past where the fog closes in and nowhere is
/// there an edge to it -- far off, a few centimetres of snow on a cell a metre wide is the same picture as the
/// ground's shaded cover it stands on.
/// </para>
/// <para>
/// <b>Kept where they are.</b> Tiles are laid on a grid fixed in the world, so as the eye walks on only the tiles
/// it walks towards are built, and a tile is built again only when what it was built from has changed: a print
/// pressed into it, the snow grown deeper, the fine map of the ground under it drawn again. Building is done a
/// few tiles a frame, nearest first, and a tile waiting to be built leaves its old shape -- or the coarser tile
/// it replaces -- drawn until it is ready, so no hole ever opens.
/// </para>
/// <para>
/// Drawn into the scene's geometry like the level itself, white and rough, and lit by the same lighting; the
/// shading's snow cover finishes it, so the layer and the cover on what it does not reach are one snow.
/// </para>
/// </remarks>
public sealed class SnowLayer : IDisposable
{
    /// <summary>How many sizes of tile there are.</summary>
    public const int Levels = 6;

    /// <summary>How wide a cell of the finest tiles is, in metres.</summary>
    public const double FinestCellMetres = 0.04;

    /// <summary>How many of its own tiles each size's square is across.</summary>
    public const int SquareTiles = 6;

    /// <summary>How many sizes of tile are pressed in by the prints.</summary>
    /// <remarks>
    /// Only a print deeper than the shading draws presses the surface, by what lies past that: a hole a leg went into,
    /// a trench. Those are wide enough for cells of up to a hand; past that the shading's share is all that shows.
    /// </remarks>
    public const int PrintLevels = 3;

    // The finest map of the ground reaches about this far; tiles out to here are built again when it is redrawn.
    private const int NearGroundLevels = 4;

    // Tiles a mesh holds, so a mesh's vertices stay within sixteen-bit indices.
    private const int SlotsPerMesh = (ushort.MaxValue + 1) / SnowLayerTile.MaximumVertices;

    // Frames a released slot waits before it is written again, so the device has finished drawing it.
    private const int SlotRestFrames = 4;

    // How long a frame may spend building, and how many tiles it builds however long they take.
    private const double BudgetMilliseconds = 1.5;
    private const int LeastTilesAFrame = 4;

    // How often the tiles a print pressed are built again for the falling snow filling the prints in, in seconds.
    private const double RefillEverySeconds = 2.0;

    // How finely the snow's depth is followed: deeper by this, every tile is built again.
    private const float DepthStepMetres = 0.01f;

    private static readonly SurfaceMaterial SnowMaterial = new(Roughness: 0.89f);

    private readonly IGraphicsDevice _device;
    private readonly IOpenIgiLogger? _logger;
    private readonly SnowLayerCaster _caster;
    private readonly Dictionary<TileKey, Tile> _tiles = [];
    private readonly List<MeshHandle> _meshes = [];
    private readonly Stack<int> _freeSlots = new();
    private readonly List<(int Slot, long Frame)> _resting = [];
    private readonly HashSet<TileKey> _wanted = [];
    private readonly List<TileKey> _queue = [];
    private readonly List<TileKey> _dropping = [];
    private readonly Vertex3D[] _vertices = new Vertex3D[SnowLayerTile.MaximumVertices];
    private readonly ushort[] _indices = new ushort[SnowLayerTile.MaximumIndices];
    private readonly List<MeshDrawRange> _ranges = [];
    private readonly Region[] _regions = new Region[Levels];
    private Vector3d _anchor;
    private bool _anchored;
    private long _frame;
    private long _refilled;
    private (double X, double Y, float Half) _whole;
    private (float X, float Y) _dunes;
    private bool _dunesSet;
    private int _depthStep = -1;
    private int _groundVersion;
    private int _nearVersion;
    private bool _reportedFailure;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="SnowLayer"/> class.</summary>
    /// <param name="device">The device the layer is drawn with.</param>
    /// <param name="logger">Where a failure to draw is reported, once.</param>
    public SnowLayer(IGraphicsDevice device, IOpenIgiLogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(device);
        _device = device;
        _logger = logger;
        _caster = new SnowLayerCaster(device, logger);
    }

    /// <summary>Gets the surfaces the snow lies on.</summary>
    public SnowGround Ground { get; } = new();

    /// <summary>Gets how many tiles are built.</summary>
    public int Tiles => _tiles.Count;

    /// <summary>Whether any tile has geometry to draw, excluding queued tiles and empty ground.</summary>
    public bool HasSurface
    {
        get
        {
            foreach (Tile tile in _tiles.Values)
            {
                if (tile.Slot >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Gets how many tiles are waiting to be built.</summary>
    public int Waiting => _queue.Count;

    /// <summary>How far the wind must turn from the one the dunes were laid under before they are laid anew, in degrees.</summary>
    public const float DunesTurnDegrees = 45f;

    /// <summary>How many sizes of tile, finest first, cast the sun's shadow.</summary>
    public const int CasterLevels = PrintLevels;

    /// <summary>How many sizes of tile, finest first, lie in the square where the surface takes the whole print.</summary>
    /// <remarks>
    /// Every size a print reaches, so the edge where the shading takes a share over lies as far out as prints are drawn
    /// at all, and the square moves in its coarsest tiles' steps: a trench near the eye is the surface's alone wherever
    /// the eye stands, and a step or two does not hand it to the shading and back.
    /// </remarks>
    public const int WholePrintLevels = PrintLevels;

    /// <summary>Gets the square round the eye where the surface takes the whole print: its middle and half its side, in metres.</summary>
    public (double X, double Y, float Half) Whole
    {
        get
        {
            Region region = _regions[WholePrintLevels - 1];
            double tile = TileOf(WholePrintLevels - 1);
            double x = (region.LowX + region.HighX + 1) * 0.5 * tile;
            double y = (region.LowY + region.HighY + 1) * 0.5 * tile;
            return (x, y, (float)((region.HighX - region.LowX + 1) * 0.5 * tile));
        }
    }

    /// <summary>The built tiles, for tests: each one's size, place, the mesh it is in and where in it.</summary>
    /// <returns>The tiles.</returns>
    internal IEnumerable<(int Level, int X, int Y, MeshHandle Mesh, int FirstIndex, int IndexCount)> BuiltTiles()
    {
        foreach ((TileKey key, Tile tile) in _tiles)
        {
            if (tile.Slot >= 0)
            {
                yield return (key.Level, key.X, key.Y, _meshes[tile.Slot / SlotsPerMesh], (tile.Slot % SlotsPerMesh) * SnowLayerTile.MaximumIndices, tile.IndexCount);
            }
        }
    }

    /// <summary>Tells the layer the fine map of the ground round the eye was drawn again.</summary>
    public void NearGroundChanged() => _nearVersion++;

    /// <summary>Tells the layer one of the level's own maps changed.</summary>
    public void GroundChanged() => _groundVersion++;

    /// <summary>Keeps the tiles round the eye built for the snow lying now.</summary>
    /// <param name="eyeMetres">The eye, in world metres.</param>
    /// <param name="depthMetres">How deep the snow lies on level ground.</param>
    /// <param name="windX">The direction the wind blows towards, X, as long as the wind is strong, up to one.</param>
    /// <param name="windY">Its Y.</param>
    /// <param name="prints">The tracks pressed into it, or <see langword="null"/>.</param>
    public void Update(Vector3d eyeMetres, float depthMetres, float windX, float windY, SnowPrintField? prints)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _frame++;
        ReturnRestedSlots();

        // Vertices are held against an anchor near the eye; one walked far from it puts the anchor down again.
        if (!_anchored || Far(eyeMetres, _anchor, 1500.0))
        {
            Clear();
            _anchor = new Vector3d(Math.Round(eyeMetres.X), Math.Round(eyeMetres.Y), Math.Round(eyeMetres.Z));
            _anchored = true;
        }

        int depthStep = (int)MathF.Round(depthMetres / DepthStepMetres);
        if (depthStep != _depthStep)
        {
            _depthStep = depthStep;
            foreach (Tile tile in _tiles.Values)
            {
                tile.Stale = true;
            }
        }

        // The dunes were laid over minutes: they keep the wind they were first built under, and are only laid anew
        // when the wind has turned or dropped for good, never tile by tile with each gust, which left every tile
        // built at another moment a step out of the ones round it.
        if (!_dunesSet || DunesTurned(_dunes, (windX, windY)))
        {
            _dunes = (windX, windY);
            _dunesSet = true;
            foreach (Tile tile in _tiles.Values)
            {
                tile.Stale = true;
            }
        }

        if (prints is not null)
        {
            MarkPrinted(prints);
            if (Stopwatch.GetElapsedTime(_refilled).TotalSeconds >= RefillEverySeconds)
            {
                _refilled = Stopwatch.GetTimestamp();
                foreach (Tile tile in _tiles.Values)
                {
                    tile.Stale |= tile.Pressed;
                }
            }
        }
        else
        {
            // Disabling deformation also removes hollows already baked into the geometry.
            foreach (Tile tile in _tiles.Values)
            {
                tile.Stale |= tile.Pressed;
            }
        }

        PlaceRegions(eyeMetres);

        // The square where the surface takes the whole print has moved: the pressed tiles along its edge, old or new,
        // share their prints anew. Those well inside both take the whole print either way and are left as they are.
        (double X, double Y, float Half) whole = Whole;
        if (whole != _whole)
        {
            (double X, double Y, float Half) was = _whole;
            _whole = whole;
            foreach ((TileKey key, Tile tile) in _tiles)
            {
                tile.Stale |= tile.Pressed && (AlongWholeEdge(key, was) || AlongWholeEdge(key, whole));
            }
        }

        Want();
        Retire();
        Build(eyeMetres, depthStep * DepthStepMetres, _dunes.X, _dunes.Y, prints);
        _caster.Commit(_frame, _anchor);
    }

    /// <summary>Whether the wind has changed enough from the one the dunes were laid under to lay them anew.</summary>
    /// <param name="laid">The wind they were laid under: where it blows towards, as long as it is strong.</param>
    /// <param name="now">The wind now.</param>
    /// <returns>Whether it has turned by more than <see cref="DunesTurnDegrees"/> or its strength moved by more than a quarter.</returns>
    internal static bool DunesTurned((float X, float Y) laid, (float X, float Y) now)
    {
        float a = MathF.Sqrt((laid.X * laid.X) + (laid.Y * laid.Y));
        float b = MathF.Sqrt((now.X * now.X) + (now.Y * now.Y));
        if (MathF.Abs(a - b) > 0.25f)
        {
            return true;
        }

        if (a < 0.1f || b < 0.1f)
        {
            return false;
        }

        float cos = ((laid.X * now.X) + (laid.Y * now.Y)) / (a * b);
        return cos < MathF.Cos(DunesTurnDegrees * MathF.PI / 180f);
    }

    /// <summary>Draws the layer into the scene's geometry.</summary>
    /// <param name="camera">The eye.</param>
    public void Draw(in Camera3D camera)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_tiles.Count == 0)
        {
            return;
        }

        // Its own depth state, not whatever the draw before it left: the ground's detail pages are drawn testing
        // depth without writing it, and the snow drawn after one wrote no depth of its own -- its trenches' walls
        // and banks were then laid in the order they were sent rather than nearest first, and everything that
        // reads the depth (the shading's position, the traced sun) found the ground under the snow instead.
        _device.SetDepthState(DepthState.TestAndWrite);
        _device.SetCullMode(CullMode.None);
        _device.SetMaterialOverride(SnowMaterial);
        Matrix4f modelView = camera.CreateModelView(_anchor);
        try
        {
            for (int mesh = 0; mesh < _meshes.Count; mesh++)
            {
                _ranges.Clear();
                foreach (Tile tile in _tiles.Values)
                {
                    if (tile.Slot >= 0 && tile.Slot / SlotsPerMesh == mesh)
                    {
                        _ranges.Add(new MeshDrawRange((tile.Slot % SlotsPerMesh) * SnowLayerTile.MaximumIndices, tile.IndexCount));
                    }
                }

                if (_ranges.Count > 0)
                {
                    _device.DrawMeshRanges(_meshes[mesh], System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_ranges), modelView, TextureHandle.None, TextureHandle.None, BlendMode.Opaque);
                }
            }
        }
        catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
        {
            ReportFailure(ex);
        }
        finally
        {
            _device.SetMaterialOverride(SurfaceMaterial.Default);
        }

        _caster.Submit(camera);
    }

    /// <summary>Drops every tile, as leaving a level or taking the snow away does.</summary>
    public void Clear()
    {
        foreach (Tile tile in _tiles.Values)
        {
            Rest(tile.Slot);
        }

        _tiles.Clear();
        _queue.Clear();
        _caster.Clear();
        _depthStep = -1;
        _dunesSet = false;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _caster.Dispose();
        foreach (MeshHandle mesh in _meshes)
        {
            _device.DestroyMesh(mesh);
        }

        _meshes.Clear();
        _tiles.Clear();
    }

    private static bool Far(Vector3d a, Vector3d b, double metres)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return (dx * dx) + (dy * dy) > metres * metres;
    }

    private static double CellOf(int level) => FinestCellMetres * (1 << level);

    private static double TileOf(int level) => CellOf(level) * SnowLayerTile.Cells;

    // Whether any of a tile lies where the surface takes less than the whole print: within the fade inside the
    // square's edge, or past it -- reach of a print's spread round its corners included.
    private static bool AlongWholeEdge(TileKey key, (double X, double Y, float Half) whole)
    {
        double tile = TileOf(key.Level);
        double margin = CellOf(key.Level) + SnowLayerTile.PrintReachMetres;
        double inner = whole.Half - SnowLayerTile.WholePrintFadeMetres - margin;
        double far = Math.Max(
            Math.Max(Math.Abs((key.X * tile) - whole.X), Math.Abs(((key.X + 1) * tile) - whole.X)),
            Math.Max(Math.Abs((key.Y * tile) - whole.Y), Math.Abs(((key.Y + 1) * tile) - whole.Y)));
        return far > inner;
    }

    // Each size's square of tiles round the eye, starting on an even tile so the next size's tiles cover it exactly:
    // the eye is two to four tiles in from every edge.
    private void PlaceRegions(Vector3d eye)
    {
        for (int level = 0; level < Levels; level++)
        {
            double tile = TileOf(level);
            int lowX = EvenDown((int)Math.Floor(eye.X / tile) - 2);
            int lowY = EvenDown((int)Math.Floor(eye.Y / tile) - 2);
            _regions[level] = new Region(lowX, lowY, lowX + SquareTiles - 1, lowY + SquareTiles - 1);
        }

        static int EvenDown(int n) => n - (((n % 2) + 2) % 2);
    }

    // The tiles each size draws: its square, less what the size inside it covers.
    private void Want()
    {
        _wanted.Clear();
        for (int level = 0; level < Levels; level++)
        {
            Region region = _regions[level];
            for (int y = region.LowY; y <= region.HighY; y++)
            {
                for (int x = region.LowX; x <= region.HighX; x++)
                {
                    if (level > 0 && _regions[level - 1].Holds(x * 2, y * 2))
                    {
                        continue;
                    }

                    TileKey key = new(level, x, y);
                    _wanted.Add(key);
                    if (!_tiles.ContainsKey(key))
                    {
                        _tiles[key] = new Tile { Slot = -1 };
                    }
                }
            }
        }
    }

    // Drops the tiles no longer wanted, once what takes their place is built.
    private void Retire()
    {
        _dropping.Clear();
        foreach ((TileKey key, Tile tile) in _tiles)
        {
            if (_wanted.Contains(key))
            {
                continue;
            }

            if (!tile.Built || Covered(key))
            {
                _dropping.Add(key);
            }
        }

        foreach (TileKey key in _dropping)
        {
            Rest(_tiles[key].Slot);
            _tiles.Remove(key);
            _caster.Forget((key.Level, key.X, key.Y));
        }
    }

    // Whether a tile's ground is drawn by wanted tiles that are built: finer ones all over it, or a coarser one over it.
    private bool Covered(TileKey key)
    {
        if (key.Level > 0 && ChildrenDrawn(key))
        {
            return true;
        }

        TileKey up = key;
        while (up.Level < Levels - 1)
        {
            up = new TileKey(up.Level + 1, up.X >> 1, up.Y >> 1);
            if (_wanted.Contains(up) && _tiles.TryGetValue(up, out Tile? over) && over.Built)
            {
                return true;
            }
        }

        // Past every size's reach: nothing will take its place, and it is not seen.
        int shift = Levels - 1 - key.Level;
        return !_regions[Levels - 1].Holds(key.X >> shift, key.Y >> shift);
    }

    // Whether a tile's four finer ones are each drawn, by themselves or by finer ones again.
    private bool ChildrenDrawn(TileKey key)
    {
        for (int k = 0; k < 4; k++)
        {
            TileKey child = new(key.Level - 1, (key.X * 2) + (k & 1), (key.Y * 2) + (k >> 1));
            bool drawn = _wanted.Contains(child)
                ? _tiles.TryGetValue(child, out Tile? built) && built.Built
                : child.Level > 0 && ChildrenDrawn(child);
            if (!drawn)
            {
                return false;
            }
        }

        return true;
    }

    // Marks the tiles fine enough to show prints wherever the prints changed.
    private void MarkPrinted(SnowPrintField prints)
    {
        if (prints.ClearedAll)
        {
            prints.ClearedAll = false;
            prints.TakeChanged();
            MarkLevels(PrintLevels);
            return;
        }

        if (prints.ChangedTiles.Count == 0)
        {
            return;
        }

        double cell = SnowPrintField.CellMetres;
        double span = SnowPrintField.TileCells * cell;
        foreach (int changed in prints.ChangedTiles)
        {
            (int cellX, int cellY) = prints.WorldCellOfTile(changed);
            MarkArea(cellX * cell, cellY * cell, span);
        }

        prints.TakeChanged();
    }

    private void MarkLevels(int levels)
    {
        foreach ((TileKey key, Tile tile) in _tiles)
        {
            if (key.Level < levels)
            {
                tile.Stale = true;
            }
        }
    }

    private void MarkArea(double westX, double southY, double span)
    {
        // A tile reads the prints a cell past its edge for its normals, spread by a hand's width; the margin catches it.
        for (int level = 0; level < PrintLevels; level++)
        {
            double tile = TileOf(level);
            double margin = (CellOf(level) * 2.5) + SnowLayerTile.PrintReachMetres;
            int lowX = (int)Math.Floor((westX - margin) / tile);
            int highX = (int)Math.Floor((westX + span + margin) / tile);
            int lowY = (int)Math.Floor((southY - margin) / tile);
            int highY = (int)Math.Floor((southY + span + margin) / tile);
            for (int y = lowY; y <= highY; y++)
            {
                for (int x = lowX; x <= highX; x++)
                {
                    if (_tiles.TryGetValue(new TileKey(level, x, y), out Tile? tile2))
                    {
                        tile2.Stale = true;
                    }
                }
            }
        }
    }

    // Builds the tiles that need it, nearest and finest first, as many as the frame's budget allows.
    private void Build(Vector3d eye, float depthMetres, float windX, float windY, SnowPrintField? prints)
    {
        _queue.Clear();
        foreach ((TileKey key, Tile tile) in _tiles)
        {
            bool groundMoved = tile.GroundVersion != _groundVersion
                || (key.Level < NearGroundLevels && tile.NearVersion != _nearVersion);
            if ((tile.Stale || groundMoved || !tile.Built) && _wanted.Contains(key))
            {
                _queue.Add(key);
            }
        }

        if (_queue.Count == 0)
        {
            return;
        }

        _queue.Sort((a, b) =>
        {
            int unbuilt = _tiles[a].Built.CompareTo(_tiles[b].Built);
            return unbuilt != 0 ? unbuilt : TileCentreDistanceSquared(a, eye).CompareTo(TileCentreDistanceSquared(b, eye));
        });

        long started = Stopwatch.GetTimestamp();
        int built = 0;
        foreach (TileKey key in _queue)
        {
            if (built >= LeastTilesAFrame && Stopwatch.GetElapsedTime(started).TotalMilliseconds > BudgetMilliseconds)
            {
                break;
            }

            BuildTile(key, _tiles[key], depthMetres, windX, windY, key.Level < PrintLevels ? prints : null);
            built++;
        }

        _queue.RemoveRange(0, built);
    }

    private static double TileCentreDistanceSquared(TileKey key, Vector3d eye)
    {
        double tile = TileOf(key.Level);
        double dx = ((key.X + 0.5) * tile) - eye.X;
        double dy = ((key.Y + 0.5) * tile) - eye.Y;
        return (dx * dx) + (dy * dy);
    }

    private void BuildTile(TileKey key, Tile tile, float depthMetres, float windX, float windY, SnowPrintField? prints)
    {
        tile.Stale = false;
        tile.GroundVersion = _groundVersion;
        tile.NearVersion = _nearVersion;
        int slot = TakeSlot();
        if (slot < 0)
        {
            tile.Stale = true;
            return;
        }

        int baseVertex = (slot % SlotsPerMesh) * SnowLayerTile.MaximumVertices;
        (double wx, double wy, float wh) = Whole;
        SnowLayerSource source = new(Ground, prints, depthMetres, windX, windY, _anchor, (wx, wy, wh));
        int count = SnowLayerTile.Build(source, CellOf(key.Level), key.X, key.Y, baseVertex, _vertices, _indices, out bool pressed);
        tile.Pressed = pressed;

        try
        {
            if (count > 0)
            {
                _device.UploadMeshRange(
                    _meshes[slot / SlotsPerMesh],
                    baseVertex,
                    _vertices,
                    (slot % SlotsPerMesh) * SnowLayerTile.MaximumIndices,
                    _indices.AsSpan(0, count));
            }
        }
        catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
        {
            ReportFailure(ex);
            Rest(slot);
            tile.Stale = true;
            return;
        }

        tile.Built = true;

        // The old shape stays drawn until now, and its slot rests before it is written again. A tile with no snow on
        // it holds no slot at all.
        Rest(tile.Slot);
        if (count == 0)
        {
            Rest(slot);
            slot = -1;
        }

        tile.Slot = slot;
        tile.IndexCount = count;

        // The finest sizes cast the sun's shadow: a trench's walls across its floor, a drift's lee.
        if (key.Level < CasterLevels && count > 0)
        {
            _caster.Keep((key.Level, key.X, key.Y), _vertices, _indices.AsSpan(0, count), baseVertex);
        }
        else
        {
            _caster.Forget((key.Level, key.X, key.Y));
        }
    }

    private int TakeSlot()
    {
        if (_freeSlots.Count == 0)
        {
            try
            {
                MeshHandle mesh = _device.CreateMeshStorage(
                    SlotsPerMesh * SnowLayerTile.MaximumVertices,
                    SlotsPerMesh * SnowLayerTile.MaximumIndices);
                int first = _meshes.Count * SlotsPerMesh;
                _meshes.Add(mesh);
                for (int s = SlotsPerMesh - 1; s >= 0; s--)
                {
                    _freeSlots.Push(first + s);
                }
            }
            catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
            {
                ReportFailure(ex);
                return -1;
            }
        }

        return _freeSlots.Pop();
    }

    private void Rest(int slot)
    {
        if (slot >= 0)
        {
            _resting.Add((slot, _frame));
        }
    }

    private void ReturnRestedSlots()
    {
        for (int i = _resting.Count - 1; i >= 0; i--)
        {
            if (_frame - _resting[i].Frame >= SlotRestFrames)
            {
                _freeSlots.Push(_resting[i].Slot);
                _resting.RemoveAt(i);
            }
        }
    }

    private void ReportFailure(Exception ex)
    {
        if (_reportedFailure)
        {
            return;
        }

        _reportedFailure = true;
        _logger?.Warning(
            "Snow",
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"The snow's surface could not be drawn ({ex.Message})."));
    }

    private readonly record struct TileKey(int Level, int X, int Y);

    private readonly record struct Region(int LowX, int LowY, int HighX, int HighY)
    {
        public bool Holds(int x, int y) => x >= LowX && x <= HighX && y >= LowY && y <= HighY;
    }

    private sealed class Tile
    {
        public int Slot { get; set; }

        public int IndexCount { get; set; }

        public bool Stale { get; set; }

        public bool Built { get; set; }

        public bool Pressed { get; set; }

        public int GroundVersion { get; set; } = -1;

        public int NearVersion { get; set; } = -1;
    }
}
