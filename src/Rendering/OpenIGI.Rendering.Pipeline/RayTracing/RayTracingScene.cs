using OpenIGI.Rendering.Rhi;

namespace OpenIGI.Rendering.Pipeline.RayTracing;

/// <summary>
/// The scene as the ray tracer sees it: a structure per mesh, one structure over all their placements,
/// and the machinery that keeps both built.
/// </summary>
/// <remarks>
/// <para>
/// Everything that traces — indirect diffuse, reflections, shadows — traces against the one top-level
/// structure this owns. Meshes register once and are built in the frames that follow; placements are
/// handed over each frame and the scene is rebuilt over them. Nothing here waits on the GPU: builds are
/// recorded into whatever encoder the frame is using, and what they replace is freed off the
/// <see cref="SubmissionClock"/>.
/// </para>
/// <para>
/// The ordering within a frame is fixed and matters. Pending bottom-level builds go first, then the
/// top-level build that reads them, and nothing traces until both are done. The encoder's
/// <see cref="IRhiCommandEncoder.BuildAccelerationStructures"/> owns the barriers between them, for every
/// backend.
/// </para>
/// </remarks>
internal sealed class RayTracingScene : IDisposable
{
    // Frames beyond the retiring one to hold a replaced structure before freeing it: the frame-in-flight
    // depth (two) plus a frame of slack, so no frame still tracing it reads freed memory.
    private const ulong RetireSafetyFrames = 3;

    private readonly IRhiAccelerationStructures _structures;
    private readonly ScratchBuffer _scratch;
    private readonly TopLevelStructure _topLevel;
    private readonly List<BottomLevelStructure> _geometries = [];
    private readonly List<BottomLevelStructure> _pendingBuilds = [];
    private readonly List<(ulong RetireAfter, IDisposable Resource)> _retiring = [];
    private readonly List<BottomLevelStructure> _pendingRetire = [];
    private readonly List<RhiBottomLevelBuild> _builds = [];
    private bool _disposed;

    /// <summary>Initialises a new instance of the <see cref="RayTracingScene"/> class.</summary>
    /// <param name="device">The device to build on.</param>
    /// <param name="structures">Its acceleration structures.</param>
    /// <param name="instanceCapacity">The most placements the scene will ever hold.</param>
    public RayTracingScene(IRhiDevice device, IRhiAccelerationStructures structures, int instanceCapacity)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(structures);

        _structures = structures;
        _scratch = new ScratchBuffer(device, structures.ScratchAlignment);
        _topLevel = new TopLevelStructure(device, structures, instanceCapacity);
    }

    /// <summary>Gets the scene structure, or <see langword="null"/> before the first build.</summary>
    public IRhiAccelerationStructure? TopLevel => _topLevel.Structure;

    /// <summary>Gets a value indicating whether the scene has been built and can be traced against.</summary>
    public bool IsReady => _topLevel.Structure is not null && _topLevel.InstanceCount > 0;

    /// <summary>Gets how many meshes the scene holds structures for.</summary>
    public int GeometryCount => _geometries.Count;

    /// <summary>Gets the bytes the scene's acceleration structures and scratch occupy.</summary>
    /// <remarks>
    /// Said out loud so that compaction, or anything else that changes what the structures cost, is measured
    /// rather than assumed.
    /// </remarks>
    public (ulong BottomLevel, ulong TopLevel, ulong Scratch) Memory
    {
        get
        {
            ulong bottom = 0;
            foreach (BottomLevelStructure structure in _geometries)
            {
                bottom += structure.StructureSize;
            }

            // The whole scratch pool rather than the buffer in use: that alternates between the pool's
            // buffers frame to frame, and a figure that flips every frame is a status line logged every frame.
            return (bottom, _topLevel.PooledBytes, _scratch.PooledBytes);
        }
    }

    /// <summary>Gets how many placements the last build covered.</summary>
    public int InstanceCount => _topLevel.InstanceCount;

    /// <summary>Gets or sets what to run once the geometry is described, before the scene is.</summary>
    /// <remarks>
    /// The window a caller needs if its instances name geometry: every placement is checked against its
    /// mesh's current structure here, immediately before the scene is built over them.
    /// </remarks>
    public Action? BeforeTopLevelBuild { get; set; }

    /// <summary>Adds a mesh to the scene, to be built in a following frame.</summary>
    /// <param name="geometries">The triangle runs the mesh is made of.</param>
    /// <param name="allowUpdate">Whether the mesh's vertices will move.</param>
    /// <returns>The structure, which instances refer to.</returns>
    public BottomLevelStructure AddGeometry(IReadOnlyList<RhiTriangleGeometry> geometries, bool allowUpdate = false)
    {
        BottomLevelStructure structure = new(_structures, geometries, allowUpdate);
        _geometries.Add(structure);
        _pendingBuilds.Add(structure);
        return structure;
    }

    /// <summary>Rebuilds a terrain page in place if its backing storage still fits.</summary>
    public BottomLevelStructure BuildPage(BottomLevelStructure? previous, in RhiTriangleGeometry page)
    {
        ulong reserve = 0;
        if (previous is not null)
        {
            // The terrain ring protects the inputs. The build barrier orders the write after
            // earlier traces. A changed index stream always needs a full build, never a refit.
            if (previous.TryResizePage(_structures, page))
            {
                Invalidate(previous);
                return previous;
            }

            // A sequence of small LOD changes can grow the same page on consecutive
            // visits. Reserve headroom only on growth. Scratch and build inputs remain exact.
            reserve = previous.StructureSize + (previous.StructureSize / 4);
        }

        BottomLevelStructure replacement = new(_structures, [page], minimumBytes: reserve, fastBuild: true);
        if (previous is not null)
        {
            RetireStructure(previous);
        }

        _geometries.Add(replacement);
        _pendingBuilds.Add(replacement);
        return replacement;
    }

    /// <summary>Marks a mesh as needing to be rebuilt or refitted.</summary>
    /// <param name="structure">The structure to rebuild.</param>
    public void Invalidate(BottomLevelStructure structure)
    {
        ArgumentNullException.ThrowIfNull(structure);
        if (!_pendingBuilds.Contains(structure))
        {
            _pendingBuilds.Add(structure);
        }
    }

    /// <summary>Retires a structure a rebuild has replaced.</summary>
    /// <param name="structure">The structure no new build will name any more.</param>
    /// <remarks>
    /// <para>
    /// It is dropped from the live set at once -- nothing built after this frame refers to it -- but its
    /// memory is only freed once the GPU has passed this frame, because the scenes already in flight are
    /// still tracing rays against it. The freeing is dated in <see cref="RecordUpdate"/>, where the frame
    /// is known.
    /// </para>
    /// <para>
    /// Out of the pending builds as well as the live set, and that is the whole of what makes the freeing
    /// safe: a pending build records a write INTO it, and nothing looks at it again once it has been retired,
    /// so the build would be recorded against memory this frame has just dated for release. That is the
    /// invalid read a device fault reports, and it is what a menu backdrop swap produced: a level's worth of
    /// meshes destroyed a few frames after the last of them was built.
    /// </para>
    /// </remarks>
    public void RetireStructure(BottomLevelStructure structure)
    {
        ArgumentNullException.ThrowIfNull(structure);
        _geometries.Remove(structure);
        _pendingBuilds.Remove(structure);
        _pendingRetire.Add(structure);
    }

    /// <summary>Sets where every mesh sits this frame.</summary>
    /// <param name="instances">The placements.</param>
    public void SetInstances(ReadOnlySpan<RhiAccelerationInstance> instances) =>
        _topLevel.SetInstances(instances);

    /// <summary>
    /// Records everything the scene needs this frame: outstanding mesh builds and the scene build over the
    /// current placements.
    /// </summary>
    /// <param name="encoder">The frame's encoder, outside any pass.</param>
    /// <param name="clock">The frame clock, already advanced to this frame.</param>
    /// <param name="timestamps">Where to record when the builds began and ended, or <see langword="null"/>.</param>
    /// <remarks>Leaves the scene ready to trace against by the end of what was recorded.</remarks>
    public void RecordUpdate(IRhiCommandEncoder encoder, SubmissionClock clock, RhiTimestampWrites? timestamps = null)
    {
        ArgumentNullException.ThrowIfNull(encoder);
        ArgumentNullException.ThrowIfNull(clock);

        ulong frame = clock.Frame;
        ulong completed = clock.CompletedFrame;
        RetireCompleted(completed);

        // A structure a build replaced is freed only after this many frames beyond the one retiring it. The
        // tight bound is the frame that retires it, but a structure can still be named by the instances of
        // a frame already in flight. Freeing it on the retiring frame raced that trace and read freed
        // acceleration-structure memory, which the device-fault report caught as an invalid read under a
        // fast-moving camera. Holding it past the frames-in-flight depth (with a frame of slack) closes the
        // window.
        ulong retireAfter = frame + RetireSafetyFrames;
        foreach (BottomLevelStructure retired in _pendingRetire)
        {
            _retiring.Add((retireAfter, retired));
        }

        _pendingRetire.Clear();

        // The scratch is carved up afresh every frame, so the batch is opened exactly once here -- sized for
        // the mesh builds and the scene build together -- and every range below comes out of it.
        ulong alignment = _structures.ScratchAlignment;
        ulong total = ScratchBuffer.Align(_topLevel.BuildScratchSize, alignment);
        foreach (BottomLevelStructure structure in _pendingBuilds)
        {
            total += ScratchBuffer.Align(structure.ScratchSize, alignment);
        }

        // The scratch handed back is one no build still in flight is using: a batch recorded now must not
        // write memory the previous frame is still building out of.
        _scratch.BeginBatch(total, frame, completed);

        _builds.Clear();
        foreach (BottomLevelStructure structure in _pendingBuilds)
        {
            _builds.Add(structure.DescribeBuild(_scratch.Allocate(structure.ScratchSize)));
        }

        _pendingBuilds.Clear();

        // Only now is every placement final: repointed at its mesh's current structure, forgotten meshes
        // swept out.
        BeforeTopLevelBuild?.Invoke();

        // Built even with nothing in it. An empty structure is legal and every ray against it simply
        // misses, which is what a shader binding needs: a descriptor that is always valid to name, rather
        // than one that is only written once the world has been seen.
        RhiTopLevelBuild top = _topLevel.DescribeBuild(_scratch.Allocate(_topLevel.BuildScratchSize), frame, completed);

        encoder.BuildAccelerationStructures(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_builds), top, timestamps);
        _builds.Clear();
    }

    /// <summary>Frees every structure and empties the scene, for a level change.</summary>
    /// <remarks>
    /// <para>
    /// The whole of what the scene has built, dropped at once. Everything here would otherwise be freed
    /// on the schedule the frames in flight dictate, and that schedule has no step that means "all of it".
    /// Its precondition is the one a level change already satisfies: <b>the device must be idle</b>.
    /// Nothing is in flight, so nothing is still tracing what this frees.
    /// </para>
    /// <para>
    /// The top-level structure survives, emptied. It is what every trace binds, and a descriptor naming
    /// nothing is not something a shader can be given -- so the scene keeps an empty one to build over
    /// rather than a null.
    /// </para>
    /// </remarks>
    public void Clear()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        DisposeAll();

        // An instance list naming freed structures is the read the next trace would fault on. Emptied
        // here rather than left for the caller: the scene is not traced while it holds nothing, because
        // IsReady counts the instances.
        _topLevel.SetInstances([]);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        DisposeAll();
        _topLevel.Dispose();
        _scratch.Dispose();
    }

    private void DisposeAll()
    {
        foreach ((_, IDisposable resource) in _retiring)
        {
            resource.Dispose();
        }

        _retiring.Clear();

        foreach (BottomLevelStructure structure in _pendingRetire)
        {
            structure.Dispose();
        }

        _pendingRetire.Clear();

        foreach (BottomLevelStructure structure in _geometries)
        {
            structure.Dispose();
        }

        _geometries.Clear();
        _pendingBuilds.Clear();
    }

    private void RetireCompleted(ulong completedFrame)
    {
        for (int i = _retiring.Count - 1; i >= 0; i--)
        {
            (ulong retireAfter, IDisposable resource) = _retiring[i];
            if (retireAfter > completedFrame)
            {
                continue;
            }

            resource.Dispose();
            _retiring.RemoveAt(i);
        }
    }
}
