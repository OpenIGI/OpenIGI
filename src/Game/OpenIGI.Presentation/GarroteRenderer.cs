using OpenIGI.Core.Configuration;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation;

/// <summary>Draws the Blender prop on the two glove anchors, varying only the span between them.</summary>
public sealed class GarroteRenderer(IGraphicsDevice device) : IDisposable
{
    /// <summary>The stand-in for the garrote drawn taut, under the user's folder.</summary>
    public const string TautFile = "placeholders/garrote_taut.obj";

    /// <summary>The stand-in for the garrote coiled in the hand, under the user's folder.</summary>
    public const string HeldFile = "placeholders/garrote_held.obj";

    private static readonly Bgra32 ModelColour = Bgra32.FromRgb(70, 66, 60);

    private (MeshHandle Mesh, int Indices, float From, float To)? _taut;
    private (MeshHandle Mesh, int Indices, float From, float To)? _held;
    private MeshHandle _grip;
    private MeshHandle _wire;
    private TextureHandle _white;
    private int _gripCount;
    private int _arcCount;
    private float _arcHeight;
    private Vertex3D[] _wireRest = [];
    private Vertex3D[] _wirePose = [];
    private float[] _wireCentre = [];
    private float _bow = 1f;
    private bool _heldChecked;
    private bool _built;
    private bool _disposed;

    /// <summary>Gets or sets the sun the meshes are lit by, or <see langword="null"/> for none.</summary>
    public FixedFunctionSun? Sun { get; set; }

    /// <summary>Draws the garrote between two hands.</summary>
    /// <param name="leftHand">The left hand, in world units.</param>
    /// <param name="rightHand">The right hand, in world units.</param>
    /// <param name="camera">The eye, placed in metres.</param>
    /// <param name="projection">The projection.</param>
    /// <param name="viewUp">Up in the arms' frame for the view model, or world up for the full-body animation.</param>
    /// <param name="spread">Outward movement of each hand during an inspection, in metres.</param>
    public void Draw(Vector3d leftHand, Vector3d rightHand, in Camera3D camera, in Matrix4f projection, Vector3f? viewUp = null, float spread = 0f)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Build();
        Vector3d left = leftHand / WorldUnits.PerMetre;
        Vector3d right = rightHand / WorldUnits.PerMetre;
        Vector3f span = (right - left).ToVector3f();
        float length = span.Length;
        if (length < 1e-4f)
        {
            return;
        }

        Vector3f along = span / length;
        Matrix3f axes = Frame(along, viewUp ?? Vector3f.UnitZ);
        Vector3f up = axes.Row3;

        device.SetProjection(projection);
        device.SetCullMode(CullMode.None);
        device.SetDepthState(DepthState.TestAndWrite);
        device.SetMaterialOverride(SurfaceMaterial.Default);

        // The stand-in, its grips' span stretched to the hands', its middle between them.
        if (_taut is { } taut && taut.To > taut.From)
        {
            float stretch = length / (taut.To - taut.From);
            float middle = (taut.From + taut.To) * 0.5f * stretch;
            Vector3d centre = new(
                ((left.X + right.X) * 0.5) - (along.X * middle),
                ((left.Y + right.Y) * 0.5) - (along.Y * middle),
                ((left.Z + right.Z) * 0.5) - (along.Z * middle));
            DrawPart(taut.Mesh, taut.Indices, centre, Matrix3f.FromRows(along * stretch, axes.Row2, up), camera);
            device.SetVertexSun(Vector3f.Zero);
            return;
        }

        device.SetMaterialOverride(new SurfaceMaterial(Roughness: 0.38f, Metallic: 0.32f, Emissive: 0.09f));
        DrawPart(_grip, _gripCount, left, axes, camera);
        DrawPart(_grip, _gripCount, right, Matrix3f.FromRows(-along, -axes.Row2, up), camera);
        Vector3d middlePoint = Vector3d.Lerp(left, right, 0.5);
        // Keep a subtle bow in the ready pose. Flatten it in the wider body shot.
        float bow = viewUp.HasValue ? Math.Clamp(1f - (spread * (spread < 0 ? 70f : 40f)), .06f, 5f) : .65f;
        Vector3d offset = new Vector3d(up.X, up.Y, up.Z) * _arcHeight;
        BendWire(bow);
        DrawPart(_wire, _arcCount, middlePoint + offset, Matrix3f.FromRows(along * length, axes.Row2, up), camera);
        device.SetMaterialOverride(SurfaceMaterial.Default);
        device.SetVertexSun(Vector3f.Zero);
    }

    /// <summary>Draws the garrote coiled in a hand, when its stand-in is there to draw.</summary>
    /// <param name="hand">The hand, in world units, and how it is turned.</param>
    /// <param name="camera">The eye, placed in metres.</param>
    /// <param name="projection">The projection.</param>
    public void DrawHeld(BoneAttachment hand, in Camera3D camera, in Matrix4f projection)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Build();
        if (!_heldChecked)
        {
            _held = StandIn(HeldFile);
            _heldChecked = true;
        }

        if (_held is not { } held)
        {
            return;
        }

        device.SetProjection(projection);
        device.SetCullMode(CullMode.None);
        device.SetDepthState(DepthState.TestAndWrite);
        device.SetMaterialOverride(SurfaceMaterial.Default);
        device.SetVertexSun(Sun is { } sun ? hand.Rotation.Transform(sun.Direction) : Vector3f.Zero);
        device.DrawMesh(held.Mesh, 0, held.Indices, camera.CreateModelView(hand.Position / WorldUnits.PerMetre, hand.Rotation), _white, TextureHandle.None, BlendMode.Opaque);
        device.SetVertexSun(Vector3f.Zero);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_built)
        {
            device.DestroyMesh(_grip);
            device.DestroyMesh(_wire);
            device.DestroyTexture(_white);
            foreach ((MeshHandle Mesh, int, float, float)? model in (ReadOnlySpan<(MeshHandle, int, float, float)?>)[_taut, _held])
            {
                if (model is { } loaded)
                {
                    device.DestroyMesh(loaded.Mesh);
                }
            }
        }
    }

    internal static Matrix3f Frame(Vector3f along, Vector3f up)
    {
        Vector3f side = Vector3f.Cross(up, along);
        if (side.Length < 1e-4f)
        {
            side = Vector3f.Cross(MathF.Abs(along.X) < 0.9f ? Vector3f.UnitX : Vector3f.UnitY, along);
        }

        side = side.Normalized();
        return Matrix3f.FromRows(along, side, Vector3f.Cross(along, side));
    }

    private void DrawPart(MeshHandle mesh, int indexCount, Vector3d at, Matrix3f axes, in Camera3D camera)
    {
        Matrix3f shape = axes.Transposed();
        device.SetVertexSun(Sun is { } sun ? shape.Transform(sun.Direction).NormalizedOrSelf() : Vector3f.Zero);
        device.DrawMesh(mesh, 0, indexCount, camera.CreateModelView(at, shape), _white, TextureHandle.None, BlendMode.Opaque);
    }

    private void BendWire(float bow)
    {
        if (_bow == bow)
        {
            return;
        }

        for (int i = 0; i < _wireRest.Length; i++)
        {
            Vertex3D v = _wireRest[i];
            Vector3f at = v.Position + (Vector3f.UnitZ * (_wireCentre[i] * (bow - 1f)));
            _wirePose[i] = new Vertex3D(at, v.Normal, 0f, 0f, colour: v.Colour);
        }

        device.UpdateAnimatedMesh(_wire, _wirePose);
        _bow = bow;
    }

    private void Build()
    {
        if (_built)
        {
            return;
        }

        GarroteModel art = GarroteModel.Read();
        _arcHeight = art.ArcHeight;
        _grip = device.CreateMesh(art.Grip.Vertices, art.Grip.Indices);
        _wireRest = art.Arc.Vertices;
        _wirePose = new Vertex3D[_wireRest.Length];
        // The exporter duplicates corners for normals and colours. Use the extrema of each
        // cross-section to keep the cable round even when it is pulled completely straight.
        var centres = _wireRest.GroupBy(v => v.Position.X)
            .ToDictionary(g => g.Key, g => (g.Min(v => v.Position.Z) + g.Max(v => v.Position.Z)) * .5f);
        _wireCentre = Array.ConvertAll(_wireRest, v => centres[v.Position.X]);
        _wire = device.CreateAnimatedMesh(_wireRest, art.Arc.Indices);
        _gripCount = art.Grip.Indices.Length;
        _arcCount = art.Arc.Indices.Length;
        _taut = GameplayCVars.GarrotePlaceholder.Value ? StandIn(TautFile) : null;
        _white = device.CreateTexture(new TextureDescription(1, 1, 1, TextureFilter.Point, TextureAddressMode.Clamp), [Bgra32.White]);
        _built = true;
    }

    // A stand-in from the user's folder, uploaded, with how far along x it runs; none when the file is not there or will not read.
    private (MeshHandle Mesh, int Indices, float From, float To)? StandIn(string file)
    {
        string path = Path.Combine(SettingsPaths.GetUserDirectory(), file);
        try
        {
            if (!File.Exists(path) || ObjMeshReader.Read(path, ModelColour) is not { } read)
            {
                return null;
            }

            float from = read.Vertices.Min(static v => v.Position.X), to = read.Vertices.Max(static v => v.Position.X);
            return (device.CreateMesh(read.Vertices, read.Indices), read.Indices.Length, from, to);
        }
        catch (Exception error) when (error is IOException or FormatException or UnauthorizedAccessException or OverflowException)
        {
            return null;
        }
    }
}
