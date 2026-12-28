using OpenIGI.Core.Graphics;

namespace OpenIGI.Rendering.Headless;

public sealed partial class RecordingGraphicsDevice
{
    /// <summary>The managed threads used for animated mesh creation and updates.</summary>
    public List<int> AnimatedMeshThreadIds { get; } = [];

    /// <summary>
    /// Reports an animated upload before any mesh state changes. The handle is empty for a new mesh.
    /// An observer may throw <see cref="GraphicsDeviceException"/> to simulate a rejected transfer.
    /// </summary>
    public event Action<MeshHandle>? UploadingAnimatedMesh;

    private uint _nextMesh = 1;
    private readonly Dictionary<uint, int> _vertexCapacities = [];
    private bool? _captureMeshData;

    /// <summary>Gets whether to keep vertex and index data for newly created meshes.</summary>
    /// <remarks>
    /// Defaults to <see cref="IsRecording"/> at creation. A test can keep geometry while
    /// suppressing draw history, or inspect draws without retaining an entire terrain.
    /// Toggling draw recording preserves the choice made for each live mesh.
    /// </remarks>
    public bool CaptureMeshData
    {
        get => _captureMeshData ?? IsRecording;
        init => _captureMeshData = value;
    }

    /// <summary>Gets the live meshes whose uploaded geometry was captured.</summary>
    public Dictionary<uint, (Vertex3D[] Vertices, ushort[] Indices)> Meshes { get; } = [];

    private MeshHandle AllocateMesh(int vertexCapacity)
    {
        MeshHandle handle = new(_nextMesh++);
        _vertexCapacities.Add(handle.Id, vertexCapacity);
        return handle;
    }

    /// <inheritdoc/>
    public MeshHandle CreateMesh(ReadOnlySpan<Vertex3D> vertices, ReadOnlySpan<ushort> indices)
    {
        MeshHandle handle = AllocateMesh(vertices.Length);
        if (CaptureMeshData)
        {
            Meshes[handle.Id] = (vertices.ToArray(), indices.ToArray());
        }

        return handle;
    }

    /// <summary>The storage meshes' capacities, by mesh id.</summary>
    public Dictionary<uint, (int VertexCapacity, int IndexCapacity)> MeshStorageCapacities { get; } = [];

    /// <summary>How many ranges each storage mesh received.</summary>
    public Dictionary<uint, int> MeshRangeUploads { get; } = [];

    /// <inheritdoc/>
    public MeshHandle CreateMeshStorage(int vertexCapacity, int indexCapacity)
    {
        if (vertexCapacity <= 0 || indexCapacity <= 0)
        {
            throw new ArgumentException(
                $"A storage mesh needs positive capacities, got {vertexCapacity} vertices and {indexCapacity} indices.",
                nameof(vertexCapacity));
        }

        if (vertexCapacity > ushort.MaxValue + 1)
        {
            throw new ArgumentException(
                $"A 16-bit index buffer addresses at most {ushort.MaxValue + 1} vertices, got {vertexCapacity}.",
                nameof(vertexCapacity));
        }

        MeshHandle handle = AllocateMesh(vertexCapacity);
        if (CaptureMeshData)
        {
            Meshes[handle.Id] = (new Vertex3D[vertexCapacity], new ushort[indexCapacity]);
        }

        MeshStorageCapacities[handle.Id] = (vertexCapacity, indexCapacity);
        MeshRangeUploads[handle.Id] = 0;
        return handle;
    }

    /// <inheritdoc/>
    public void UploadMeshRange(
        MeshHandle mesh,
        int vertexOffset,
        ReadOnlySpan<Vertex3D> vertices,
        int indexOffset,
        ReadOnlySpan<ushort> indices)
    {
        if (!_vertexCapacities.ContainsKey(mesh.Id))
        {
            throw new ArgumentException($"{mesh} does not belong to this device.", nameof(mesh));
        }

        if (!MeshStorageCapacities.TryGetValue(mesh.Id, out (int VertexCapacity, int IndexCapacity) capacity))
        {
            throw new ArgumentException($"{mesh} was not created with {nameof(CreateMeshStorage)}.", nameof(mesh));
        }

        if (vertexOffset < 0 || vertexOffset > capacity.VertexCapacity - vertices.Length)
        {
            throw new ArgumentException(
                $"Vertices {vertexOffset}..{vertexOffset + vertices.Length} lie outside the mesh's capacity of {capacity.VertexCapacity}.",
                nameof(vertices));
        }

        if (indexOffset < 0 || indexOffset > capacity.IndexCapacity - indices.Length)
        {
            throw new ArgumentException(
                $"Indices {indexOffset}..{indexOffset + indices.Length} lie outside the mesh's capacity of {capacity.IndexCapacity}.",
                nameof(indices));
        }

        if (Meshes.TryGetValue(mesh.Id, out var entry))
        {
            vertices.CopyTo(entry.Vertices.AsSpan(vertexOffset));
            indices.CopyTo(entry.Indices.AsSpan(indexOffset));
        }

        MeshRangeUploads[mesh.Id]++;
    }

    /// <summary>The captured animated meshes with each one's previous-pose vertices.</summary>
    public Dictionary<uint, Vertex3D[]> PreviousPoseStreams { get; } = [];

    /// <summary>How many times each animated mesh was given a new pose.</summary>
    public Dictionary<uint, int> AnimatedMeshUpdates { get; } = [];

    /// <inheritdoc/>
    public MeshHandle CreateAnimatedMesh(ReadOnlySpan<Vertex3D> vertices, ReadOnlySpan<ushort> indices)
    {
        UploadingAnimatedMesh?.Invoke(MeshHandle.None);
        Record(AnimatedMeshThreadIds, Environment.CurrentManagedThreadId);
        MeshHandle handle = CreateMesh(vertices, indices);
        if (Meshes.ContainsKey(handle.Id))
        {
            PreviousPoseStreams[handle.Id] = vertices.ToArray();
        }

        AnimatedMeshUpdates[handle.Id] = 0;
        return handle;
    }

    /// <inheritdoc/>
    public void UpdateAnimatedMesh(MeshHandle mesh, ReadOnlySpan<Vertex3D> vertices)
    {
        UploadingAnimatedMesh?.Invoke(mesh);
        Record(AnimatedMeshThreadIds, Environment.CurrentManagedThreadId);
        if (!_vertexCapacities.TryGetValue(mesh.Id, out int capacity))
        {
            throw new ArgumentException($"{mesh} does not belong to this device.", nameof(mesh));
        }

        if (!AnimatedMeshUpdates.TryGetValue(mesh.Id, out int updates))
        {
            throw new ArgumentException($"{mesh} was not created with {nameof(CreateAnimatedMesh)}.", nameof(mesh));
        }

        if (vertices.Length > capacity)
        {
            throw new ArgumentException(
                $"An animated mesh holds {capacity} vertices, got {vertices.Length}.",
                nameof(vertices));
        }

        if (Meshes.TryGetValue(mesh.Id, out var entry))
        {
            // A capture owns its snapshot. A shorter upload replaces only its prefix.
            Vertex3D[] pose = (Vertex3D[])entry.Vertices.Clone();
            vertices.CopyTo(pose);
            PreviousPoseStreams[mesh.Id] = entry.Vertices;
            Meshes[mesh.Id] = (pose, entry.Indices);
        }

        AnimatedMeshUpdates[mesh.Id] = updates + 1;
    }

    /// <inheritdoc/>
    public void DestroyMesh(MeshHandle mesh)
    {
        _vertexCapacities.Remove(mesh.Id);
        Meshes.Remove(mesh.Id);
        PreviousPoseStreams.Remove(mesh.Id);
        AnimatedMeshUpdates.Remove(mesh.Id);
        MeshStorageCapacities.Remove(mesh.Id);
        MeshRangeUploads.Remove(mesh.Id);
    }
}
