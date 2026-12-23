using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Simulates and draws the remastered blizzard: flakes and blown snow through the air.</summary>
/// <remarks>
/// <para>
/// The snow counterpart of <see cref="StormRenderer"/>, and the remastered counterpart of the original's own
/// weather (<see cref="RetailWeather"/>), which draws the snow on the original's look and wherever the blizzard is off.
/// </para>
/// <para>
/// <b>Everything in the air is drawn over the world</b>, in the translucent pass: the flakes as soft blots and
/// streaks, each carrying the sky's and the sun's light and fading into the haze, and a few soft sheets of blown
/// snow tens of metres across streaming past with the gale. Drawn into the scene's geometry as opaque cut-outs
/// the flakes read as grit; snow in the air is translucent, blurred by its own motion and by the lens.
/// </para>
/// <para>
/// Simulated on the processor like the storm: a few thousand particles is well under a millisecond.
/// </para>
/// </remarks>
public sealed class BlizzardRenderer : IDisposable
{
    private const string LogCategory = "Blizzard";

    /// <summary>The most close flakes ever in the air, whatever the settings ask for.</summary>
    /// <remarks>Four vertices each, in one sixteen-bit-indexed mesh.</remarks>
    public const int MaximumNearFlakes = 10000;

    /// <summary>The most far flakes ever in the air.</summary>
    /// <remarks>Four vertices each, in one sixteen-bit-indexed mesh.</remarks>
    public const int MaximumFarFlakes = 16000;

    /// <summary>The most sheets of blown snow ever streaming at once.</summary>
    public const int MaximumDrifts = 32;

    // Snow in the air carries its light in its colour, worked out on the processor, and keeps no history: a
    // translucent streak carried into the next frame's resolve would smear into a trail.
    private static readonly SurfaceMaterial AirMaterial = new(
        Roughness: 1f,
        Metallic: 0f,
        Emissive: 1f,
        CastsOcclusion: false,
        NoHistory: true);

    private readonly IGraphicsDevice _device;
    private readonly IOpenIgiLogger _logger;
    private readonly BlizzardSimulation _simulation = new();

    private readonly Vertex3D[] _nearVertices = new Vertex3D[MaximumNearFlakes * 4];
    private readonly Vertex3D[] _farVertices = new Vertex3D[MaximumFarFlakes * 4];
    private readonly Vertex3D[] _driftVertices = new Vertex3D[MaximumDrifts * 4];

    private MeshHandle _nearMesh = MeshHandle.None;
    private MeshHandle _farMesh = MeshHandle.None;
    private MeshHandle _driftMesh = MeshHandle.None;
    private TextureHandle _sheet = TextureHandle.None;
    private TextureHandle _cloud = TextureHandle.None;
    private bool _reportedFailure;
    private bool _disposed;

    private BlizzardSettings _settings = BlizzardSettings.Default;

    /// <summary>Initializes a new instance of the <see cref="BlizzardRenderer"/> class.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="logger">Optional logger for diagnostics.</param>
    public BlizzardRenderer(IGraphicsDevice device, IOpenIgiLogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(device);

        _device = device;
        _logger = logger ?? NullLogger.Instance;
    }

    /// <summary>Gets or sets whether the blizzard is the renderer in charge of the level's snow.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the height snow settles at where nothing better is known, in world metres.</summary>
    public double GroundHeightMetres { get; set; } = double.NegativeInfinity;

    /// <summary>Gets or sets the world trace the snow finds the ground with.</summary>
    public WorldRayCast? Ground { get; set; }

    /// <summary>Gets or sets how many world units make a metre, for <see cref="Ground"/>.</summary>
    public double UnitsPerMetre { get; set; } = WorldUnits.PerMetre;

    /// <summary>Gets the blizzard's tuning.</summary>
    public BlizzardSettings Settings => _settings;

    /// <summary>Gets whether anything would be drawn this frame.</summary>
    public bool IsActive => Enabled && _settings.Intensity > 0f;

    /// <summary>Gets how many close flakes are in the air.</summary>
    public int NearFlakes => _simulation.NearActive;

    /// <summary>Gets how many far flakes are in the air.</summary>
    public int FarFlakes => _simulation.FarActive;

    /// <summary>Gets how many sheets of blown snow are streaming.</summary>
    public int Drifts => _simulation.DriftsActive;

    /// <summary>Gets the wind the gale is blowing at now, in world metres per second.</summary>
    /// <remarks>What the fog's blowing snow and the lying snow's lean are taken from.</remarks>
    public Vector3f Wind
    {
        get
        {
            (float x, float y, float z) = _simulation.Wind;
            return new Vector3f(x, y, z);
        }
    }

    /// <summary>Replaces the tuning.</summary>
    /// <param name="settings">The new tuning.</param>
    public void Configure(BlizzardSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
    }

    /// <summary>Supplies the roofs a flake is considered sheltered underneath.</summary>
    /// <param name="shelter">The level's top-down map of what the solid world stands over.</param>
    public void SetShelter(ShelterHeightField shelter) => _simulation.SetShelter(shelter);

    /// <summary>Supplies the same local terrain and roof heights used to build the snow surface.</summary>
    /// <param name="ground">The fine ground raster around the camera, when available.</param>
    /// <param name="depthMetres">The nominal height of the raised surface, or zero for shaded cover.</param>
    public void SetSnowSurface(ShelterHeightField? ground, float depthMetres)
    {
        _simulation.NearGround = ground;
        _simulation.CoverDepth = Math.Max(0f, depthMetres);
    }

    /// <summary>Advances the blizzard by one simulation tick.</summary>
    /// <param name="eyeMetres">Where the eye is now, in world metres; the snow travels with it.</param>
    public void Tick(Vector3d eyeMetres)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!IsActive)
        {
            _simulation.Halt();
            return;
        }

        _simulation.Tick(eyeMetres, _settings, GroundHeightMetres, Ground, UnitsPerMetre);
    }

    /// <summary>Draws the snow in the air over the lit frame, in the translucent pass.</summary>
    /// <param name="camera">The eye to draw from; everything is built in its local frame.</param>
    /// <param name="projection">The view projection.</param>
    /// <param name="interpolation">How far between the last two ticks the frame sits, from 0 to 1.</param>
    /// <param name="sunDirection">The direction towards the sun.</param>
    /// <param name="sunColour">The sun's light, in the scene's units.</param>
    /// <param name="ambientColour">The sky's fill, in the scene's units.</param>
    /// <param name="exposure">The frame's exposure, which carries the scene's light to the display's.</param>
    /// <param name="hazePerMetre">The fog's extinction near the eye, per metre.</param>
    public void Draw(
        in Camera3D camera,
        in Matrix4f projection,
        float interpolation,
        in Vector3f sunDirection,
        in Vector3f sunColour,
        in Vector3f ambientColour,
        float exposure,
        float hazePerMetre)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!IsActive)
        {
            return;
        }

        BlizzardLight light = new(sunDirection, sunColour, ambientColour, MathF.Max(exposure, 0f), MathF.Max(hazePerMetre, 0f));
        Vector3d eye = camera.Position;
        int near = _simulation.NearActive;
        int far = _simulation.FarActive;
        BlizzardGeometry.BuildNear(_nearVertices, _simulation.Near, near, _settings, eye, interpolation, light);
        BlizzardGeometry.BuildFar(_farVertices, _simulation.Far, far, _settings, eye, interpolation, light);
        int drifts = BlizzardGeometry.BuildDrifts(
            _driftVertices,
            _simulation.Drifts,
            _simulation.DriftsActive,
            _settings,
            eye,
            interpolation,
            light);

        _device.SetProjection(projection);
        _device.SetCullMode(CullMode.None);
        _device.SetDepthState(DepthState.TestOnly);
        _device.SetMaterialOverride(AirMaterial);
        _device.ClearPoseInterpolation();
        Matrix4f modelView = camera.CreateModelView(eye);

        try
        {
            if (!_nearMesh.IsValid)
            {
                _nearMesh = _device.CreateAnimatedMesh(_nearVertices, QuadIndices.Build(MaximumNearFlakes));
                _farMesh = _device.CreateAnimatedMesh(_farVertices, QuadIndices.Build(MaximumFarFlakes));
                _driftMesh = _device.CreateAnimatedMesh(_driftVertices, QuadIndices.Build(MaximumDrifts));
            }

            // Far to near: the sheets of blown snow are tens of metres off, then the far flakes, then the close.
            Submit(_driftMesh, _driftVertices, drifts, modelView, Cloud());
            Submit(_farMesh, _farVertices, far, modelView, Sheet());
            Submit(_nearMesh, _nearVertices, near, modelView, Sheet());
        }
        catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
        {
            // A frame that cannot upload is simply not drawn; the blizzard is presentation only.
            ReportFailure(ex);
        }
        finally
        {
            _device.SetDepthState(DepthState.TestAndWrite);
            _device.SetMaterialOverride(SurfaceMaterial.Default);
        }
    }

    private void Submit(MeshHandle mesh, Vertex3D[] vertices, int quads, in Matrix4f modelView, TextureHandle texture)
    {
        if (quads <= 0)
        {
            return;
        }

        _device.UpdateAnimatedMesh(mesh, vertices.AsSpan(0, quads * 4));
        _device.DrawMesh(mesh, 0, quads * 6, modelView, texture, TextureHandle.None, BlendMode.AlphaBlend);
    }

    /// <summary>Takes every flake and sheet out of the air, as changing level does.</summary>
    public void Clear() => _simulation.Clear();

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        foreach (MeshHandle mesh in (ReadOnlySpan<MeshHandle>)[_nearMesh, _farMesh, _driftMesh])
        {
            if (mesh.IsValid)
            {
                _device.DestroyMesh(mesh);
            }
        }

        foreach (TextureHandle texture in (ReadOnlySpan<TextureHandle>)[_sheet, _cloud])
        {
            if (texture.IsValid)
            {
                _device.DestroyTexture(texture);
            }
        }

        _nearMesh = _farMesh = _driftMesh = MeshHandle.None;
        _sheet = _cloud = TextureHandle.None;
    }

    private void ReportFailure(Exception ex)
    {
        if (_reportedFailure)
        {
            return;
        }

        _reportedFailure = true;
        _logger.Warning(
            LogCategory,
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"The blizzard could not be drawn ({ex.Message})."));
    }

    private TextureHandle Sheet()
    {
        if (_sheet.IsValid)
        {
            return _sheet;
        }

        (Bgra32[] pixels, int width, int height) = BlizzardSprites.Build();
        _sheet = PrecipitationSpriteSheets.UploadSheet(_device, pixels, width, height, BlizzardSprites.CellTexels);
        return _sheet;
    }

    // The blown snow shares the storm's soft cloud: the same mask, lit as snow.
    private TextureHandle Cloud()
    {
        if (_cloud.IsValid)
        {
            return _cloud;
        }

        (Bgra32[] pixels, int width, int height) = BlizzardSprites.BuildSpindrift();
        _cloud = PrecipitationSpriteSheets.UploadSheet(_device, pixels, width, height, width / BlizzardSprites.Columns);
        return _cloud;
    }
}
