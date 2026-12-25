using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Core.Threading;
using OpenIGI.Game.World;
using OpenIGI.Rendering;
using OpenIGI.Game.Igi1.World;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>
/// The terrain as the ray-traced world should see it this frame: the chunks that were drawn, at the
/// positions the vertex stage drew them, in a mesh of their own.
/// </summary>
/// <remarks>
/// <para>
/// The batch pages the terrain is rasterised from are the wrong thing to trace. A page keeps every
/// chunk ever streamed into it at its level of detail for as long as the cache retains it, the same
/// ground is held again by the pages of the neighbouring levels, and the vertex stage slides each
/// vertex towards where it sits at the next level by an amount that depends on the camera. A structure
/// built over the pages therefore held two or three copies of every hill, none of them where the hill
/// was on screen, and the sun's shadow rays hit the copies: the ground shadowed itself in sharp,
/// chunk-shaped patches wherever a copy stood above the drawn surface.
/// </para>
/// <para>
/// So the caster is rebuilt from the descent. Every chunk it emits contributes its base layer, each vertex
/// moved by the same morph the shader applies — the ramp on the target position, the Chebyshev distance
/// from the camera, the offset and slope the terrain's fade window gives — so where it is on screen the
/// caster is the drawn surface to the precision of a float. The descent is run without the frustum (see
/// <c>TerrainView.Panoramic</c>): built from what was drawn, a hill behind the camera cast no shadow on
/// the valley in front of it, and the valley went in and out of shadow as the player turned.
/// </para>
/// <para>
/// The mesh is a storage mesh whose buffers are written directly by the host, so it cannot be rewritten
/// while a frame in flight is still building a structure over it. A small ring of meshes takes turns:
/// a slot written now was last used <see cref="Slots"/> frames ago, which is past the frames the device
/// keeps in flight. Once the loading views have warmed the ring, a frame with the same drawn set,
/// camera and material layers reuses its previous slot without an upload or a rebuild.
/// </para>
/// </remarks>
internal sealed class TerrainShadowCaster : IDisposable
{
    /// <summary>How many meshes take turns; one more than the frames the device keeps in flight.</summary>
    private const int Slots = 3;

    /// <summary>Page size balances rebuild cost against the number of ray tracing instances.</summary>
    private const int VertexCapacity = 16384;

    /// <summary>Indices per mesh; a base layer carries about three indices per vertex.</summary>
    private const int IndexCapacity = VertexCapacity * 4;

    /// <summary>Below this many chunks the fill runs on the calling thread; the hand-off costs more than it saves.</summary>
    private const int ParallelThreshold = 256;

    /// <summary>How many parts a parallel fill is cut into; the calling thread fills one of them itself.</summary>
    private const int ParallelParts = 8;

    private readonly IGraphicsDevice _device;
    private readonly IWorkScheduler? _work;
    private readonly Task[] _parts = new Task[ParallelParts - 1];
    private readonly List<Page> _pages = [];
    private int _pageCount;
    private bool _committed;
    private FillContext? _fill;
    private bool _needsUpload;
    private int _warmFrames;

    // The frame being assembled: one record per chunk saying where its vertices and indices land, and where
    // each mesh's run of both starts. Workers can read this list from Prepare until Commit.
    private readonly List<Pending> _pending = [];
    private Vertex3D[] _vertices = [];
    private ushort[] _indices = [];
    private int _vertexCount;
    private int _indexCount;

    private bool _disposed;

    private Vector3d _camera;
    private Vector3d _origin;
    private float _offset;
    private float _slope;
    private int[] _layers = [];
    private long _layerVersion;

    // Let the loading views initialise a slot per frame, including its ray tracing
    // structure. Otherwise the first movement allocates a whole landscape at once.
    internal void WarmForPlay() => _warmFrames = Slots;

    // Snapshot on the render thread before dispatching the parallel mesh fill.
    // The PBR and ground switches can change the selected tiles at a fixed camera.
    internal bool UpdateLayers(TerrainTileTextures tiles)
    {
        JoinFill();
        bool changed = _layers.Length != tiles.Count;
        if (changed)
        {
            _layers = new int[tiles.Count];
        }

        for (int i = 0; i < _layers.Length; i++)
        {
            // Reflections have one albedo layer per corner. Use the same
            // landscape as the main view, omitting the fine scan grain.
            TextureHandle landscape = tiles.Landscape(i);
            int layer = _device.TracedAlbedoLayer(landscape.IsValid ? landscape : tiles[i]);
            changed |= layer != _layers[i];
            _layers[i] = layer;
        }

        if (changed)
        {
            _layerVersion++;
        }

        return changed;
    }

    /// <summary>Initialises a new instance of the <see cref="TerrainShadowCaster"/> class.</summary>
    /// <param name="device">The device the meshes live on.</param>
    /// <param name="work">Where the fill's parallel parts run, or null to fill on the calling thread.</param>
    public TerrainShadowCaster(IGraphicsDevice device, IWorkScheduler? work = null)
    {
        ArgumentNullException.ThrowIfNull(device);
        _device = device;
        _work = work;
    }

    /// <summary>Gets how many triangles the last submitted caster held.</summary>
    public int LastTriangleCount { get; private set; }

    /// <summary>Starts assembling a frame's caster.</summary>
    /// <param name="cameraMetres">The camera the terrain was drawn from, in metres.</param>
    /// <param name="fadeOffset">The fade window's offset, as the renderer hands the shader.</param>
    /// <param name="fadeSlope">The fade window's slope.</param>
    public void Begin(in Vector3d cameraMetres, float fadeOffset, float fadeSlope)
    {
        JoinFill();
        _needsUpload = false;
        _committed = false;
        _pending.Clear();
        _pageCount = 0;
        _vertexCount = 0;
        _indexCount = 0;
        _camera = cameraMetres;
        _offset = fadeOffset;
        _slope = fadeSlope;

        // Positions are stored relative to a point near the camera so they fit a float; the mesh is
        // placed by the same offset. A kilometre grid keeps the origin still while the camera walks.
        _origin = new Vector3d(
            Math.Floor(cameraMetres.X / 1024.0) * 1024.0,
            Math.Floor(cameraMetres.Y / 1024.0) * 1024.0,
            Math.Floor(cameraMetres.Z / 1024.0) * 1024.0);
    }

    /// <summary>Adds one drawn chunk's base layer, to be morphed as the shader morphs it.</summary>
    /// <param name="chunk">The chunk.</param>
    /// <param name="geometry">Its geometry, whose first layer is the base pass.</param>
    /// <param name="coarse">
    /// Whether a chunk refined onto the smooth ground may cast with its original triangles instead.
    /// The renderer asks for that for chunks out of sight: what matters there is the shape of the
    /// shadow they throw, which a few centimetres of smoothing does not change, and the caster is
    /// rebuilt every frame the camera moves, so the refined triangles would cost on every one of them.
    /// A chunk in sight casts refined, or the drawn ground would sit under its own caster in every
    /// hollow and shadow itself.
    /// </param>
    /// <remarks>
    /// Commit only fills changed pages. Reserving the larger of each chunk's two LODs keeps
    /// unaffected pages stable when a turn swaps in a few refined chunks.
    /// </remarks>
    public void Add(in TerrainChunk chunk, TerrainChunkGeometry geometry, bool coarse = false)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        if (geometry.Layers.Length == 0)
        {
            return;
        }

        TerrainChunkLayer layer = geometry.Layers[0];
        ushort[]? coarseIndices = coarse ? geometry.Coarse : null;
        int indexCount = coarseIndices?.Length ?? layer.IndexCount;

        // The original triangles reach only the chunk's own vertices, which come first.
        int vertexCount = coarseIndices is not null ? geometry.CoarseVertexCount : geometry.VerticesPerPass;
        if (vertexCount == 0 || indexCount < 3)
        {
            return;
        }

        // Partition by the maximum size, independent of which chunks are visible. Otherwise
        // refining one chunk as the player turns shifts every page after it and invalidates them all.
        int maxVertices = Math.Max(geometry.CoarseVertexCount, geometry.VerticesPerPass);
        int maxIndices = Math.Max(geometry.Coarse?.Length ?? 0, layer.IndexCount);
        if (_pageCount == 0 || _pages[_pageCount - 1].ReservedVertices + maxVertices > VertexCapacity
            || _pages[_pageCount - 1].ReservedIndices + maxIndices > IndexCapacity)
        {
            if (_pageCount == _pages.Count)
            {
                _pages.Add(new Page());
            }

            _pages[_pageCount++].Begin(_vertexCount, _indexCount, _layerVersion);
        }

        Page page = _pages[_pageCount - 1];
        page.ReservedVertices += maxVertices;
        page.ReservedIndices += maxIndices;
        page.Observe(chunk.Position, chunk.LodExponent, geometry, coarseIndices is not null);
        _pending.Add(new Pending(
            page,
            chunk.Position,
            chunk.LodExponent,
            geometry,
            coarseIndices,
            vertexCount,
            indexCount,
            _vertexCount,
            _indexCount,
            _vertexCount - page.VertexStart));
        _vertexCount += vertexCount;
        _indexCount += indexCount;
    }

    /// <summary>Starts morphing changed pages while the host records independent scene draws.</summary>
    public void Prepare()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if ((_committed && _warmFrames == 0) || _needsUpload)
        {
            return;
        }

        int dirty = 0;
        for (int i = 0; i < _pageCount; i++)
        {
            Page page = _pages[i];
            page.Finish();
            page.Dirty |= _warmFrames > 0 && !page.Meshes[(page.Current + 1) % Slots].IsValid;
            page.Dirty |= page.Camera != _camera || page.Offset != _offset || page.Slope != _slope;
            if (page.Dirty)
            {
                dirty++;
            }
        }

        if (dirty != 0)
        {
            Fill();
            _needsUpload = true;
        }
    }

    /// <summary>Joins the workers and uploads changed pages on the render thread.</summary>
    public void Commit()
    {
        Prepare();
        if (_needsUpload)
        {
            JoinFill();
            Upload();
            _needsUpload = false;
        }

        LastTriangleCount = _indexCount / 3;
        _committed = true;
        if (_pageCount != 0 && _warmFrames > 0)
        {
            _warmFrames--;
        }
    }

    /// <summary>Offers the committed caster to the traced world.</summary>
    /// <param name="camera">The camera the terrain is drawn with, in metres, to place the mesh.</param>
    public void Submit(in Camera3D camera)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_committed)
        {
            return;
        }

        Matrix4f modelView = camera.CreateModelView(_origin);
        for (int i = 0; i < _pageCount; i++)
        {
            Page page = _pages[i];
            _device.SubmitShadowCaster(page.Mesh, modelView, page.IndexCount);
        }
    }

    /// <summary>Draws the same morphed pages into the sun's cascade.</summary>
    /// <param name="lightCamera">The light's camera, at the eye and looking along the sun.</param>
    public void DrawCascade(in Camera3D lightCamera)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_committed)
        {
            return;
        }

        Matrix4f modelView = lightCamera.CreateModelView(_origin);
        for (int i = 0; i < _pageCount; i++)
        {
            Page page = _pages[i];
            _device.DrawMesh(page.Mesh, 0, page.IndexCount, modelView, TextureHandle.None, TextureHandle.None, BlendMode.Opaque);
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
        JoinFill();
        foreach (Page page in _pages)
        {
            foreach (MeshHandle mesh in page.Meshes)
            {
                if (mesh.IsValid)
                {
                    _device.DestroyMesh(mesh);
                }
            }
        }
    }

    // Every chunk's vertices morphed into place and its indices rebased, each chunk into the range Add gave
    // it, so the chunks are independent of one another and go in parallel.
    private void Fill()
    {
        // The first moving view often adds just a handful of vertices to a very large
        // stationary view. Leave room for that growth before play. Dirty pages write
        // their entire range before upload, and clean pages keep their GPU buffers.
        if (_vertices.Length < _vertexCount)
        {
            _vertices = GC.AllocateUninitializedArray<Vertex3D>(_vertexCount + (_vertexCount / 4));
        }

        if (_indices.Length < _indexCount)
        {
            _indices = GC.AllocateUninitializedArray<ushort>(_indexCount + (_indexCount / 4));
        }

        // The outstanding jobs join before Begin can clear the pending list.
        FillContext context = new(_pending, _vertices, _indices, _camera, _origin, _offset, _slope, _layers);
        int count = _pending.Count;
        if (count < ParallelThreshold || _work is not { IsConcurrent: true } work)
        {
            context.FillRange(0, count);
            return;
        }

        // A refined patch can cost many coarse patches. Let each worker take another short
        // contiguous run when it finishes so one dense part cannot stall the render thread.
        Action fill = context.TakeRuns;
        int part = 0;
        try
        {
            for (; part < _parts.Length; part++)
            {
                _parts[part] = work.Run(fill);
            }
        }
        catch
        {
            // A scheduler shutting down partway through submission must not leave
            // readers behind when the renderer releases the chunk cache.
            Task.WaitAll(_parts.AsSpan(0, part));
            throw;
        }

        _fill = context;
    }

    private void JoinFill()
    {
        if (_fill is not { } context)
        {
            return;
        }

        _fill = null;
        try
        {
            context.TakeRuns();
        }
        finally
        {
            Task.WaitAll(_parts);
        }
    }

    private void Upload()
    {
        for (int i = 0; i < _pageCount; i++)
        {
            Page page = _pages[i];
            if (!page.Dirty)
            {
                continue;
            }

            int vertexEnd = i + 1 < _pageCount ? _pages[i + 1].VertexStart : _vertexCount;
            int indexEnd = i + 1 < _pageCount ? _pages[i + 1].IndexStart : _indexCount;
            page.Current = (page.Current + 1) % Slots;
            ref var capacity = ref page.Capacities[page.Current];
            if (capacity.Vertices < page.ReservedVertices || capacity.Indices < page.ReservedIndices)
            {
                int vertices = Math.Max(VertexCapacity, page.ReservedVertices);
                int indices = Math.Max(IndexCapacity, page.ReservedIndices);
                MeshHandle mesh = _device.CreateMeshStorage(vertices, indices);
                if (page.Mesh.IsValid)
                {
                    _device.DestroyMesh(page.Mesh);
                }

                page.Meshes[page.Current] = mesh;
                capacity = (vertices, indices);
            }

            page.IndexCount = indexEnd - page.IndexStart;
            _device.UploadMeshRange(
                page.Mesh, 0, _vertices.AsSpan(page.VertexStart, vertexEnd - page.VertexStart),
                0, _indices.AsSpan(page.IndexStart, page.IndexCount));
            page.Camera = _camera;
            page.Offset = _offset;
            page.Slope = _slope;
            page.Dirty = false;
        }
    }

    /// <summary>One chunk's place in the frame's caster: what to write, and where.</summary>
    private readonly record struct Pending(
        Page Page,
        Vector3d Position,
        int LodExponent,
        TerrainChunkGeometry Geometry,
        ushort[]? CoarseIndices,
        int VertexCount,
        int IndexCount,
        int VertexAt,
        int IndexAt,
        int BaseVertex);

    /// <summary>What every chunk's fill shares, so the parallel loop captures one object.</summary>
    private sealed class FillContext(
        List<Pending> pending,
        Vertex3D[] vertices,
        ushort[] indices,
        Vector3d camera,
        Vector3d origin,
        float offset,
        float slope,
        int[] layers)
    {
        private int _next;

        public void TakeRuns()
        {
            const int batch = 32;
            int first;
            while ((first = Interlocked.Add(ref _next, batch) - batch) < pending.Count)
            {
                FillRange(first, Math.Min(first + batch, pending.Count));
            }
        }

        public void FillRange(int from, int to)
        {
            ReadOnlySpan<Pending> items = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(pending);
            for (int i = from; i < to; i++)
            {
                if (items[i].Page.Dirty)
                {
                    FillOne(in items[i]);
                }
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        private void FillOne(in Pending item)
        {
            TerrainChunkGeometry geometry = item.Geometry;

            double chunkX = item.Position.X / WorldScene.UnitsPerMetre;
            double chunkY = item.Position.Y / WorldScene.UnitsPerMetre;
            double chunkZ = item.Position.Z / WorldScene.UnitsPerMetre;

            // The shader's ramp, in the metres it works in.
            double scale = 0.375 * WorldScene.UnitsPerMetre / (1 << (25 - item.LodExponent));

            Span<Vertex3D> into = vertices.AsSpan(item.VertexAt, item.VertexCount);
            ReadOnlySpan<Vertex3D> source = geometry.Vertices.AsSpan(0, item.VertexCount);
            int stride = geometry.VerticesPerPass;
            // Resolve the texture table once per patch, outside the vertex loop.
            Span<(int Start, int Layer, bool Detail)> passes = geometry.Layers.Length <= 32
                ? stackalloc (int, int, bool)[geometry.Layers.Length]
                : new (int, int, bool)[geometry.Layers.Length];
            int passCount = 0;
            for (int pass = 0; pass < geometry.Layers.Length; pass++)
            {
                ref readonly TerrainChunkLayer part = ref geometry.Layers[pass];
                if ((uint)part.TileIndex < (uint)layers.Length && layers[part.TileIndex] >= 0)
                {
                    passes[passCount++] = (pass * stride, layers[part.TileIndex], part.IsDetail);
                }
            }

            passes = passes[..passCount];
            for (int i = 0; i < source.Length; i++)
            {
                ref readonly Vertex3D v = ref source[i];
                double worldX = chunkX + v.Position.X;
                double worldY = chunkY + v.Position.Y;
                double worldZ = chunkZ + v.Position.Z;

                // Measured on the target, so that two chunks meeting at a shared vertex agree — exactly as
                // the vertex stage does it.
                double targetX = worldX + v.Normal.X - camera.X;
                double targetY = worldY + v.Normal.Y - camera.Y;
                double targetZ = worldZ + v.Normal.Z - camera.Z;
                double reach = Math.Max(Math.Abs(targetX), Math.Max(Math.Abs(targetY), Math.Abs(targetZ)));
                double morph = Math.Clamp(((reach * scale) - offset) * slope, 0.0, 1.0);

                // TerrainPassWeight in Common/TerrainWeight.slang. Retain the
                // dominant projected tile at each corner of the single caster
                // triangle. The raster pass draws all projections additively.
                int selected = i;
                int layer = -1;
                float fade = (float)morph;
                float best = 0f;
                foreach (var part in passes)
                {
                    float blend = part.Detail ? 1f - fade : fade;
                    if (blend == 0f)
                    {
                        continue;
                    }

                    int at = part.Start + i;
                    float weight = PassWeight(geometry.Vertices[at].Colour, fade) * blend;
                    if (weight > best)
                    {
                        selected = at;
                        layer = part.Layer;
                        best = weight;
                    }
                }

                ref readonly Vertex3D tile = ref geometry.Vertices[selected];
                into[i] = new Vertex3D(
                    new Vector3f(
                        (float)(worldX + (v.Normal.X * morph) - origin.X),
                        (float)(worldY + (v.Normal.Y * morph) - origin.Y),
                        (float)(worldZ + (v.Normal.Z * morph) - origin.Z)),
                    v.Normal,
                    tile.DiffuseU + (tile.LightmapU * fade),
                    tile.DiffuseV + (tile.LightmapV * fade),
                    v.LightmapU,
                    v.LightmapV,
                    // Opaque alpha and an 'L' tag distinguish textured terrain from
                    // ordinary snow casters. See Common/TracedMaterial.slang.
                    Bgra32.FromPacked(0xFF4C0000u | (uint)(layer + 1)),
                    v.SurfaceNormal);
            }

            Span<ushort> target = indices.AsSpan(item.IndexAt, item.IndexCount);
            ReadOnlySpan<ushort> triangles = item.CoarseIndices is { } coarse
                ? coarse
                : geometry.Indices.AsSpan(geometry.Layers[0].IndexOffset, item.IndexCount);
            for (int i = 0; i < triangles.Length; i++)
            {
                target[i] = (ushort)(triangles[i] + item.BaseVertex);
            }
        }
    }

    internal static float PassWeight(Bgra32 colour, float fade) =>
        colour.R == 255 && colour.G == 255 && colour.B == 255
            ? colour.A switch { 255 => 1f, 170 => 1f - fade, 85 => fade, _ => 0f }
            : (colour.R + ((colour.G - colour.B) * fade)) / 255f;

    private sealed class Page
    {
        public readonly MeshHandle[] Meshes = new MeshHandle[Slots];
        public int Current = -1;
        public MeshHandle Mesh => Meshes[Current];
        public int VertexStart;
        public int IndexStart;
        public int IndexCount;
        public int ReservedVertices;
        public int ReservedIndices;
        public readonly (int Vertices, int Indices)[] Capacities = new (int, int)[Slots];
        private readonly List<(Vector3d Position, int Lod, TerrainChunkGeometry Geometry, bool Coarse)> _chunks = [];
        private int _count;
        private long _version;
        public bool Dirty;
        public Vector3d Camera;
        public float Offset;
        public float Slope;

        public void Begin(int vertexStart, int indexStart, long layerVersion)
        {
            VertexStart = vertexStart;
            IndexStart = indexStart;
            ReservedVertices = 0;
            ReservedIndices = 0;
            _count = 0;
            Dirty |= Current < 0 || _version != layerVersion;
            _version = layerVersion;
        }

        public void Observe(Vector3d position, int lod, TerrainChunkGeometry geometry, bool coarse)
        {
            if (_count == _chunks.Count)
            {
                _chunks.Add((position, lod, geometry, coarse));
                Dirty = true;
            }
            else
            {
                var old = _chunks[_count];
                if (old.Position != position || old.Lod != lod || old.Coarse != coarse
                    || !ReferenceEquals(old.Geometry, geometry))
                {
                    _chunks[_count] = (position, lod, geometry, coarse);
                    Dirty = true;
                }
            }

            _count++;
        }

        public void Finish()
        {
            if (_count < _chunks.Count)
            {
                _chunks.RemoveRange(_count, _chunks.Count - _count);
                Dirty = true;
            }
        }
    }
}
