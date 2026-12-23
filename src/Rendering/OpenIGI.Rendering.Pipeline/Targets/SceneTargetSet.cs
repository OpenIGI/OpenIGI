using OpenIGI.Rendering.Rhi;

namespace OpenIGI.Rendering.Pipeline.Targets;

/// <summary>What one scene target is, whatever size the frame happens to be.</summary>
/// <param name="Id">Which target.</param>
/// <param name="Format">What one texel holds.</param>
/// <param name="Scale">How its size follows the frame's.</param>
/// <param name="Usage">What it may be used for.</param>
/// <param name="History">Whether it is one image or a pair swapped each frame.</param>
public readonly record struct SceneTargetSpec(
    SceneTargetId Id,
    RhiTextureFormat Format,
    SceneTargetScale Scale,
    RhiTextureUsage Usage,
    SceneTargetHistory History = SceneTargetHistory.None);

/// <summary>
/// The images a frame is built out of, allocated together and thrown away together.
/// </summary>
/// <remarks>
/// <para>
/// A table rather than a field each. What a target is — its format, its size rule and what it may be
/// used for — is a fact about the renderer, so it is written down once and the allocation, the resize
/// and the release all read it. A field, a property, an allocation and four scattered lines for every one
/// of forty images is how two of them end up at subtly different sizes.
/// </para>
/// <para>
/// There are no render passes or framebuffers here. The RHI states attachments when a pass begins, so a
/// target is a texture and nothing else, and adding one costs a row.
/// </para>
/// </remarks>
public sealed class SceneTargetSet : IDisposable
{
    /// <summary>What every target in a frame is.</summary>
    /// <remarks>
    /// The formats are the ones the renderer has always used: the albedo in sRGB because the textures
    /// are authored in it, the normal packed into ten bits a channel, the baked light in a float format
    /// because it is irradiance rather than a colour, and the lit scene in half floats because it is
    /// not yet tone-mapped.
    /// </remarks>
    public static IReadOnlyList<SceneTargetSpec> Layout { get; } =
    [
        new(SceneTargetId.BaseColour, RhiTextureFormat.Rgba8UnormSrgb, SceneTargetScale.Full, Attachment),
        new(SceneTargetId.Normal, RhiTextureFormat.Rgb10A2Unorm, SceneTargetScale.Full, Attachment),
        new(SceneTargetId.Material, RhiTextureFormat.Rgba8Unorm, SceneTargetScale.Full, Attachment),
        new(SceneTargetId.Baked, RhiTextureFormat.Rg11B10Ufloat, SceneTargetScale.Full, Attachment),
        new(SceneTargetId.Depth, RhiTextureFormat.Depth32Float, SceneTargetScale.Full, DepthAttachment),
        new(SceneTargetId.Lit, RhiTextureFormat.Rgba16Float, SceneTargetScale.Full, Attachment | RhiTextureUsage.Storage),
        // Its own previous frame, because the occlusion is filtered over time like everything else here.
        new(SceneTargetId.Occlusion, RhiTextureFormat.R8Unorm, SceneTargetScale.Half, Compute, SceneTargetHistory.PingPong),

        // A colour attachment as well as storage: the object-velocity pass rasterises each animated
        // mesh's own motion over the computed field.
        new(SceneTargetId.Velocity, RhiTextureFormat.Rg16Float, SceneTargetScale.Full, Compute | RhiTextureUsage.RenderTarget),
        new(SceneTargetId.DilatedVelocity, RhiTextureFormat.Rg16Float, SceneTargetScale.Full, Compute),
        new(SceneTargetId.ClosestDepth, RhiTextureFormat.R32Float, SceneTargetScale.Full, Compute),
        // At the presented size: the resolve reconstructs to it, and everything after reads it there.
        new(SceneTargetId.ResolveOutput, RhiTextureFormat.Rgba16Float, SceneTargetScale.Output, Compute),
        new(SceneTargetId.ResolveHistoryColour, RhiTextureFormat.Rgba16Float, SceneTargetScale.Double, Compute, SceneTargetHistory.PingPong),
        new(SceneTargetId.ResolveHistoryMetadata, RhiTextureFormat.R8Unorm, SceneTargetScale.Double, Compute, SceneTargetHistory.PingPong),

        new(SceneTargetId.HistoryRejection, RhiTextureFormat.R8Unorm, SceneTargetScale.Full, Compute),
        new(SceneTargetId.ShadingRejection, RhiTextureFormat.R8Unorm, SceneTargetScale.Full, Compute),
        new(SceneTargetId.RejectionBlend, RhiTextureFormat.R8Unorm, SceneTargetScale.Full, Compute),
        new(SceneTargetId.Guide, RhiTextureFormat.Rgba16Float, SceneTargetScale.Full, Compute, SceneTargetHistory.PingPong),
        new(SceneTargetId.ThinRelaxedRejection, RhiTextureFormat.Rg8Unorm, SceneTargetScale.Full, Compute),
        new(SceneTargetId.SpatialAntiAliasing, RhiTextureFormat.Rg16Float, SceneTargetScale.Full, Compute),
        new(SceneTargetId.PreviousDepth, RhiTextureFormat.R32Float, SceneTargetScale.Full, Compute, SceneTargetHistory.PingPong),

        // The glazing: the panes' front layer, drawn with a depth buffer of its own, and the reflection
        // the trace writes from it and the composite reads.
        new(SceneTargetId.GlassLayer, RhiTextureFormat.Rgba16Float, SceneTargetScale.Full, Attachment),
        new(SceneTargetId.GlassDepth, RhiTextureFormat.Depth32Float, SceneTargetScale.Full, DepthAttachment),
        new(SceneTargetId.Reflection, RhiTextureFormat.Rgba16Float, SceneTargetScale.Full, Compute),

        // The scene behind the rain, copied from the lit image for the drops to refract.
        new(SceneTargetId.RainBackdrop, RhiTextureFormat.Rgba16Float, SceneTargetScale.Full, RhiTextureUsage.Sampled | RhiTextureUsage.CopyDestination),

        // The depth before the bomb's blast, copied from the depth for its volume to stop its rays at.
        new(SceneTargetId.BlastDepth, RhiTextureFormat.Depth32Float, SceneTargetScale.Full, RhiTextureUsage.Sampled | RhiTextureUsage.CopyDestination),

        // What an NVIDIA reconstruction is told beside the colour: the exposure the tone mapper will apply,
        // and where the history is not to be trusted.
        new(SceneTargetId.Exposure, RhiTextureFormat.R32Float, SceneTargetScale.Unit, Compute),
        // A full float rather than eight bits: Streamline's Vulkan layer cannot describe an R8 unorm image (its
        // format table has the unsigned-integer R8 and not this one) and logs an error for every evaluation,
        // and a half float is not a storage format every backend of the RHI writes.
        new(SceneTargetId.ReactiveMask, RhiTextureFormat.R32Float, SceneTargetScale.Full, Compute),

        // How far each reflected ray went, which the traced reflection writes every frame. A full float for
        // the reason the mask above is one.
        new(SceneTargetId.SpecularHitDistance, RhiTextureFormat.R32Float, SceneTargetScale.Full, Compute),
        new(SceneTargetId.MeterDelta, RhiTextureFormat.R8Unorm, SceneTargetScale.Full, Attachment),
    ];

    private const RhiTextureUsage Attachment =
        RhiTextureUsage.RenderTarget | RhiTextureUsage.Sampled | RhiTextureUsage.CopySource;

    // Copyable, for the bomb's blast, which reads a copy of the depth during the pass that holds the depth itself.
    private const RhiTextureUsage DepthAttachment =
        RhiTextureUsage.RenderTarget | RhiTextureUsage.Sampled | RhiTextureUsage.CopySource;

    private const RhiTextureUsage Compute =
        RhiTextureUsage.Storage | RhiTextureUsage.Sampled | RhiTextureUsage.CopyDestination;

    private readonly IRhiDevice _device;
    private readonly RetiredResources? _retired;
    private readonly Dictionary<SceneTargetId, IRhiTexture[]> _targets = [];
    private IRhiBuffer? _closestOccluder;
    private bool _disposed;

    /// <summary>Initialises a new instance of the <see cref="SceneTargetSet"/> class.</summary>
    /// <param name="device">The device the targets live on.</param>
    /// <param name="width">The frame's width in pixels.</param>
    /// <param name="height">Its height.</param>
    /// <param name="outputWidth">The width it is presented at, or nought for the frame's own.</param>
    /// <param name="outputHeight">The height it is presented at, or nought for the frame's own.</param>
    /// <param name="retired">
    /// Where a resize sends the targets it replaces, so they outlive the frames still in flight that read
    /// them; <see langword="null"/> frees them at once, which only a caller with nothing in flight may ask.
    /// </param>
    /// <param name="historyScale">How many history texels each rendered pixel has on each axis: one or two.</param>
    public SceneTargetSet(
        IRhiDevice device,
        int width,
        int height,
        int outputWidth = 0,
        int outputHeight = 0,
        RetiredResources? retired = null,
        int historyScale = 2)
    {
        ArgumentNullException.ThrowIfNull(device);

        _device = device;
        _retired = retired;
        Allocate(width, height, outputWidth, outputHeight, historyScale);
    }

    /// <summary>What one texel of a target holds, whatever size the frame happens to be.</summary>
    /// <param name="id">Which target.</param>
    /// <returns>Its format.</returns>
    /// <exception cref="ArgumentException">Nothing in the table is that target.</exception>
    /// <remarks>
    /// Asked of the table rather than of an allocated set, because a pipeline drawing into a target has
    /// to be built for its format and is built before any frame exists.
    /// </remarks>
    public static RhiTextureFormat FormatOf(SceneTargetId id)
    {
        foreach (SceneTargetSpec spec in Layout)
        {
            if (spec.Id == id)
            {
                return spec.Format;
            }
        }

        throw new ArgumentException($"No scene target is {id}.", nameof(id));
    }

    /// <summary>Gets the frame's width in pixels.</summary>
    public int Width { get; private set; }

    /// <summary>Gets its height.</summary>
    public int Height { get; private set; }

    /// <summary>Gets the width the frame is presented at: its own, unless a render scale is in force.</summary>
    public int OutputWidth { get; private set; }

    /// <summary>Gets the height the frame is presented at.</summary>
    public int OutputHeight { get; private set; }

    /// <summary>Gets the closest-occluder scatter: one word per pixel of the frame, row by row.</summary>
    /// <remarks>
    /// A buffer rather than an image because the temporal resolve builds it with an atomic, and WGSL has
    /// atomics on storage buffers and never on textures. The words are the complement of a view depth's
    /// float bits, so nought is "nothing reprojected here" and a clear empties it.
    /// </remarks>
    public IRhiBuffer ClosestOccluder => _closestOccluder
        ?? throw new ObjectDisposedException(nameof(SceneTargetSet));

    /// <summary>Gets one target, or the one a history pair is writing this frame.</summary>
    /// <param name="id">Which one.</param>
    /// <returns>The texture.</returns>
    public IRhiTexture this[SceneTargetId id] => Current(id);

    /// <summary>Gets how many frames have been advanced, which is what decides a pair's parity.</summary>
    public long Frame { get; private set; }

    /// <summary>Gets the target a frame writes.</summary>
    /// <param name="id">Which one.</param>
    /// <returns>The texture.</returns>
    public IRhiTexture Current(SceneTargetId id) => _targets[id][Parity(id)];

    /// <summary>Gets the target the frame before this one wrote.</summary>
    /// <param name="id">Which one.</param>
    /// <returns>The texture, which is the same one for a target with no history.</returns>
    public IRhiTexture Previous(SceneTargetId id)
    {
        IRhiTexture[] pair = _targets[id];
        return pair[pair.Length == 1 ? 0 : 1 - Parity(id)];
    }

    /// <summary>Gets the whole view of one target, which is what a pass attaches or binds.</summary>
    /// <param name="id">Which one.</param>
    /// <returns>The view.</returns>
    public IRhiTextureView View(SceneTargetId id) => Current(id).View;

    /// <summary>Gets the view of what the frame before this one wrote.</summary>
    /// <param name="id">Which one.</param>
    /// <returns>The view.</returns>
    public IRhiTextureView PreviousView(SceneTargetId id) => Previous(id).View;

    /// <summary>Moves every history pair on, so this frame's output becomes the next frame's history.</summary>
    /// <remarks>
    /// Once when a frame ends, not per target: they all have to turn over together, or a pass reading
    /// two of them sees one frame's output beside another frame's.
    /// </remarks>
    public void AdvanceFrame() => Frame++;

    /// <summary>Gets how many history texels each rendered pixel has on each axis: one or two.</summary>
    public int HistoryScale { get; private set; } = 2;

    /// <summary>The size one target has, for a frame of a given size.</summary>
    /// <param name="scale">How the target's size follows the frame's.</param>
    /// <param name="width">The frame's width.</param>
    /// <param name="height">Its height.</param>
    /// <param name="outputWidth">The width it is presented at, or nought for the frame's own.</param>
    /// <param name="outputHeight">The height it is presented at, or nought for the frame's own.</param>
    /// <param name="historyScale">What <see cref="SceneTargetScale.Double"/> multiplies by: one or two.</param>
    /// <returns>The target's size, never smaller than one texel.</returns>
    /// <remarks>
    /// Half rounds <b>up</b>, so an odd frame's half-size target still covers every pixel of it. Rounding
    /// down leaves the last row and column reading a texel that was never written, which at half
    /// resolution is a two-pixel band down two edges of the picture.
    /// </remarks>
    public static (int Width, int Height) SizeOf(
        SceneTargetScale scale,
        int width,
        int height,
        int outputWidth = 0,
        int outputHeight = 0,
        int historyScale = 2) => scale switch
    {
        SceneTargetScale.Half => (Math.Max(1, (width + 1) / 2), Math.Max(1, (height + 1) / 2)),
        SceneTargetScale.Double => (
            Math.Max(1, width * Math.Clamp(historyScale, 1, 2)),
            Math.Max(1, height * Math.Clamp(historyScale, 1, 2))),
        SceneTargetScale.Output => (
            Math.Max(1, outputWidth > 0 ? outputWidth : width),
            Math.Max(1, outputHeight > 0 ? outputHeight : height)),
        SceneTargetScale.Unit => (1, 1),
        _ => (Math.Max(1, width), Math.Max(1, height)),
    };

    /// <summary>Rebuilds every target for a new frame size.</summary>
    /// <param name="width">The new width in pixels.</param>
    /// <param name="height">The new height.</param>
    /// <param name="outputWidth">The width it is presented at, or nought for the frame's own.</param>
    /// <param name="outputHeight">The height it is presented at, or nought for the frame's own.</param>
    /// <param name="historyScale">How many history texels each rendered pixel has on each axis.</param>
    /// <remarks>
    /// Everything goes and is remade rather than only what changed size, because every target's size
    /// follows the frame's: there is no such thing here as one that survives a resize.
    /// </remarks>
    public void Resize(int width, int height, int outputWidth = 0, int outputHeight = 0, int historyScale = 2)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (Matches(width, height, outputWidth, outputHeight, historyScale))
        {
            return;
        }

        // Retired rather than freed: the frame before this one may still be running on the GPU, reading
        // every one of them. Freed here, a change of render scale lost the device on the next dispatch.
        Release(_retired);
        Allocate(width, height, outputWidth, outputHeight, historyScale);
    }

    /// <summary>Whether the set is already built for a frame and output of these sizes.</summary>
    /// <param name="width">The frame's width.</param>
    /// <param name="height">Its height.</param>
    /// <param name="outputWidth">The width it is presented at, or nought for the frame's own.</param>
    /// <param name="outputHeight">The height it is presented at, or nought for the frame's own.</param>
    /// <param name="historyScale">How many history texels each rendered pixel has on each axis.</param>
    /// <returns><see langword="true"/> when nothing would change.</returns>
    public bool Matches(int width, int height, int outputWidth = 0, int outputHeight = 0, int historyScale = 2) =>
        Math.Clamp(historyScale, 1, 2) == HistoryScale
        && width == Width
        && height == Height
        && (outputWidth > 0 ? outputWidth : width) == OutputWidth
        && (outputHeight > 0 ? outputHeight : height) == OutputHeight;

    /// <summary>Which half of a pair this frame writes; always the only one for a target with no pair.</summary>
    private int Parity(SceneTargetId id) => _targets[id].Length == 1 ? 0 : (int)(Frame & 1);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Release(null);
    }

    private void Allocate(int width, int height, int outputWidth, int outputHeight, int historyScale)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        HistoryScale = Math.Clamp(historyScale, 1, 2);

        Width = width;
        Height = height;
        OutputWidth = outputWidth > 0 ? outputWidth : width;
        OutputHeight = outputHeight > 0 ? outputHeight : height;

        foreach (SceneTargetSpec spec in Layout)
        {
            (int targetWidth, int targetHeight) = SizeOf(spec.Scale, width, height, OutputWidth, OutputHeight, HistoryScale);
            int count = spec.History is SceneTargetHistory.PingPong ? 2 : 1;

            IRhiTexture[] pair = new IRhiTexture[count];

            for (int i = 0; i < count; i++)
            {
                pair[i] = _device.CreateTexture(new RhiTextureDescriptor(
                    targetWidth,
                    targetHeight,
                    spec.Format,
                    spec.Usage,
                    Label: count == 1 ? spec.Id.ToString() : $"{spec.Id}-{i}"));
            }

            _targets[spec.Id] = pair;
        }

        _closestOccluder = _device.CreateBuffer(new RhiBufferDescriptor(
            (ulong)width * (ulong)height * sizeof(uint),
            RhiBufferUsage.Storage | RhiBufferUsage.CopyDestination,
            "ClosestOccluder"));
    }

    private void Release(RetiredResources? retired)
    {
        foreach (IRhiTexture[] pair in _targets.Values)
        {
            foreach (IRhiTexture target in pair)
            {
                Free(target);
            }
        }

        _targets.Clear();

        if (_closestOccluder is { } occluder)
        {
            Free(occluder);
        }

        _closestOccluder = null;

        void Free(IDisposable resource)
        {
            if (retired is not null)
            {
                retired.Retire(resource);
            }
            else
            {
                resource.Dispose();
            }
        }
    }
}
