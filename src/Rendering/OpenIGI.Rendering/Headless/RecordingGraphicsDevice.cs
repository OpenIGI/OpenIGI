namespace OpenIGI.Rendering.Headless;

/// <summary>
/// An <see cref="IGraphicsDevice"/> that records what it is asked to draw instead of drawing it.
/// </summary>
/// <remarks>
/// <para>
/// Everything above the backend — batching, sprite placement, text layout — is testable without a GL
/// context, and testing it here means those tests run in CI where no GPU exists.
/// </para>
/// <para>
/// A client can exercise presentation with <see cref="IsRecording"/> off to avoid retaining every
/// draw and mesh. <see cref="CaptureMeshData"/> controls mesh inspection independently.
/// Dedicated simulation does not create a graphics device.
/// </para>
/// </remarks>
public sealed partial class RecordingGraphicsDevice : IGraphicsDevice
{
    /// <summary>Gets or sets a value indicating whether what the device is asked for is kept in its lists; on by default.</summary>
    public bool IsRecording { get; set; } = true;

    /// <inheritdoc/>
    public void Dispose()
    {
        UploadingAnimatedMesh = null;
        _vertexCapacities.Clear();
        Meshes.Clear();
        PreviousPoseStreams.Clear();
        AnimatedMeshUpdates.Clear();
        MeshStorageCapacities.Clear();
        MeshRangeUploads.Clear();
    }

    private void Record<T>(List<T> list, T item)
    {
        if (IsRecording)
        {
            list.Add(item);
        }
    }
}
