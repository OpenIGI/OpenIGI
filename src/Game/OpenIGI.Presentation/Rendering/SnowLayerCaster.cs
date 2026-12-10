using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>
/// The lying snow near the eye as the ray-traced sun should see it: the finest tiles' surfaces, copied into meshes of
/// their own and offered as a shadow caster.
/// </summary>
/// <remarks>
/// <para>
/// The layer's own meshes are storage meshes whose slots are rewritten tile by tile, and the traced world builds
/// nothing over storage: without this the snow cast no shadow at all, and a trench in it -- shaded only by the slope
/// of its sides -- all but vanished into the white round it. Its walls must throw the sun's shadow across its floor
/// to read as a trench.
/// </para>
/// <para>
/// Each tile's surface is kept as it is built, without the skirt that hangs under its edges. When any of them changes
/// the whole is packed again into the next of a small ring of meshes -- one written now was last offered frames ago,
/// past the frames the device keeps in flight -- no oftener than every few frames, since the traced world builds its
/// structure afresh over a caster whose contents changed.
/// </para>
/// </remarks>
internal sealed class SnowLayerCaster : IDisposable
{
    /// <summary>How many meshes take turns; one more than the frames the device keeps in flight.</summary>
    private const int Slots = 3;

    /// <summary>The fewest frames between two packings, so a trench being dug does not rebuild the structure every frame.</summary>
    private const int FramesBetweenPackings = 6;

    /// <summary>How many tiles one mesh holds: as many as 16-bit indices reach.</summary>
    private const int TilesPerMesh = (ushort.MaxValue + 1) / SnowLayerTile.MaximumVertices;

    // The corners and their carried copies; the skirt's feet lie between them and are left out.
    private const int FirstFoot = SnowLayerTile.Corners * SnowLayerTile.Corners;
    private const int LastFoot = FirstFoot + (4 * SnowLayerTile.Corners);

    private readonly IGraphicsDevice _device;
    private readonly IOpenIgiLogger? _logger;
    private readonly Dictionary<(int Level, int X, int Y), Kept> _kept = [];
    private readonly Stack<Kept> _spare = new();
    private readonly Slot[] _slots = [new(), new(), new()];
    private readonly ushort[] _packed = new ushort[TilesPerMesh * SnowLayerTile.Cells * SnowLayerTile.Cells * 6];
    private int _current = -1;
    private bool _changed;
    private long _packedFrame = long.MinValue;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="SnowLayerCaster"/> class.</summary>
    /// <param name="device">The device the meshes are made on.</param>
    /// <param name="logger">Where a failed upload is reported.</param>
    public SnowLayerCaster(IGraphicsDevice device, IOpenIgiLogger? logger = null)
    {
        _device = device;
        _logger = logger;
    }

    /// <summary>Keeps a tile's surface as it was just built.</summary>
    /// <param name="key">The tile: its size and place.</param>
    /// <param name="vertices">Its vertices, from the first.</param>
    /// <param name="indices">Its indices, as written into its slot.</param>
    /// <param name="baseVertex">Where its first vertex lies in its slot's mesh.</param>
    public void Keep((int Level, int X, int Y) key, ReadOnlySpan<Vertex3D> vertices, ReadOnlySpan<ushort> indices, int baseVertex)
    {
        if (!_kept.TryGetValue(key, out Kept? kept))
        {
            kept = _spare.Count > 0 ? _spare.Pop() : new Kept();
            _kept[key] = kept;
        }

        vertices[..SnowLayerTile.MaximumVertices].CopyTo(kept.Vertices);
        int count = 0;
        for (int i = 0; i + 2 < indices.Length; i += 3)
        {
            int a = indices[i] - baseVertex;
            int b = indices[i + 1] - baseVertex;
            int c = indices[i + 2] - baseVertex;
            if (Foot(a) || Foot(b) || Foot(c))
            {
                continue;
            }

            kept.Indices[count] = (ushort)a;
            kept.Indices[count + 1] = (ushort)b;
            kept.Indices[count + 2] = (ushort)c;
            count += 3;
        }

        kept.Count = count;
        _changed = true;

        static bool Foot(int v) => v is >= FirstFoot and < LastFoot;
    }

    /// <summary>Forgets a tile no longer drawn, or drawn bare.</summary>
    /// <param name="key">The tile.</param>
    public void Forget((int Level, int X, int Y) key)
    {
        if (_kept.Remove(key, out Kept? kept))
        {
            _spare.Push(kept);
            _changed = true;
        }
    }

    /// <summary>Forgets every tile, as the layer does when it is cleared or put down at a new anchor.</summary>
    public void Clear()
    {
        foreach (Kept kept in _kept.Values)
        {
            _spare.Push(kept);
        }

        _kept.Clear();
        _changed = true;
    }

    /// <summary>Packs the tiles kept into the next mesh of the ring, if they changed and it has been long enough.</summary>
    /// <param name="frame">The layer's frame.</param>
    /// <param name="origin">The point the tiles' vertices are held relative to.</param>
    public void Commit(long frame, Vector3d origin)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_changed || frame - _packedFrame < FramesBetweenPackings)
        {
            return;
        }

        _changed = false;
        _packedFrame = frame;
        _current = (_current + 1) % Slots;
        Slot slot = _slots[_current];
        slot.Origin = origin;
        slot.IndexCounts.Clear();

        try
        {
            int mesh = 0;
            int inMesh = 0;
            int indexCount = 0;
            foreach (Kept kept in _kept.Values)
            {
                if (kept.Count == 0)
                {
                    continue;
                }

                if (inMesh == TilesPerMesh)
                {
                    slot.IndexCounts.Add(indexCount);
                    Upload(slot, mesh, indexCount);
                    mesh++;
                    inMesh = 0;
                    indexCount = 0;
                }

                MeshHandle handle = MeshOf(slot, mesh);
                int baseVertex = inMesh * SnowLayerTile.MaximumVertices;
                _device.UploadMeshRange(handle, baseVertex, kept.Vertices, 0, []);
                for (int i = 0; i < kept.Count; i++)
                {
                    _packed[indexCount + i] = (ushort)(kept.Indices[i] + baseVertex);
                }

                indexCount += kept.Count;
                inMesh++;
            }

            if (indexCount > 0)
            {
                slot.IndexCounts.Add(indexCount);
                Upload(slot, mesh, indexCount);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
        {
            slot.IndexCounts.Clear();
            _logger?.Warning("Snow", $"The snow's shadow caster could not be written: {ex.Message}");
        }
    }

    /// <summary>Offers the packed caster to the traced world; only from the geometry pass.</summary>
    /// <param name="camera">The eye the scene is drawn from.</param>
    public void Submit(in Camera3D camera)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_current < 0 || !_device.AcceptsShadowCasters)
        {
            return;
        }

        Slot slot = _slots[_current];
        Matrix4f modelView = camera.CreateModelView(slot.Origin);
        for (int i = 0; i < slot.IndexCounts.Count; i++)
        {
            if (slot.IndexCounts[i] >= 3)
            {
                _device.SubmitShadowCaster(slot.Meshes[i], modelView, slot.IndexCounts[i]);
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (Slot slot in _slots)
        {
            foreach (MeshHandle mesh in slot.Meshes)
            {
                _device.DestroyMesh(mesh);
            }

            slot.Meshes.Clear();
        }
    }

    private MeshHandle MeshOf(Slot slot, int mesh)
    {
        while (slot.Meshes.Count <= mesh)
        {
            slot.Meshes.Add(_device.CreateMeshStorage(TilesPerMesh * SnowLayerTile.MaximumVertices, _packed.Length));
        }

        return slot.Meshes[mesh];
    }

    private void Upload(Slot slot, int mesh, int indexCount) =>
        _device.UploadMeshRange(MeshOf(slot, mesh), 0, [], 0, _packed.AsSpan(0, indexCount));

    /// <summary>One tile's surface: its vertices as built, and its triangles less the skirt, from its first vertex.</summary>
    private sealed class Kept
    {
        public Vertex3D[] Vertices { get; } = new Vertex3D[SnowLayerTile.MaximumVertices];

        public ushort[] Indices { get; } = new ushort[SnowLayerTile.MaximumIndices];

        public int Count { get; set; }
    }

    /// <summary>One turn of the ring: its meshes, how many indices of each are the caster, and where it is held from.</summary>
    private sealed class Slot
    {
        public List<MeshHandle> Meshes { get; } = [];

        public List<int> IndexCounts { get; } = [];

        public Vector3d Origin { get; set; }
    }
}
