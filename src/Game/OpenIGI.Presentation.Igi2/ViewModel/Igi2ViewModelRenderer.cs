using System.Runtime.InteropServices;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Formats.Animation;
using OpenIGI.Formats.World;
using OpenIGI.Game.Igi2.Animation;
using OpenIGI.Game.Igi2.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Igi2.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi2.ViewModel;

/// <summary>Draws what the player's view holds: the skinned first-person model and the models its clip hangs on it.</summary>
/// <remarks>
/// <para>
/// The view is a boned object drawn after the world under its own projection (<c>HumanView_EnterHandler</c>,
/// <c>igi2 0x4D5DB0</c>, and <c>vObjectFOV</c>, <c>tan 30°</c>). Its model is skinned (<c>arms1_1</c> in the first
/// mission, a mesh of format 1), so its vertices are pushed through the posed bones whenever the pose moves, as the
/// sequel's renderer weighs them (<see cref="Igi2BoneSkin"/>); the skin is built in the model's own frame and the
/// model's position and orientation are applied in the draw.
/// </para>
/// <para>
/// The weapon in hand is not part of that model: each weapon's first-person clips carry an attach object named
/// <c>weapon</c> on the right hand, and the engine draws the held weapon's <c>Fixed Model</c> there
/// (<c>WeaponMagicObj_GetModelName</c>, <c>0x4733B0</c>). The player says which model each part is; this resolves
/// names to meshes and textures through the mission's pack table, as the placed world does.
/// </para>
/// <para>
/// None of the view's models has a bake, so each is lit as an unlightmapped object is: the level's fixed-function sun
/// and object ambient per vertex (<see cref="IGraphicsDevice.SetVertexSun"/>), the sun turned into the model's frame.
/// </para>
/// <para>
/// The same models drawn in the world are the weapons lying in the level (<see cref="DrawWorld"/>): rigid, unbaked, and
/// lit the same way, under the world's projection.
/// </para>
/// </remarks>
public sealed partial class Igi2ViewModelRenderer : ITitleViewModelPresenter, ITitleWorldModelPresenter
{
    private const string LogCategory = "igi2.viewmodel";

    private readonly IGraphicsDevice _device;
    private readonly ResourceRegistry _resources;
    private readonly IOpenIgiLogger _logger;
    private readonly List<MeshDrawRange> _outlineRanges = [];
    private readonly Dictionary<string, Part?> _parts = new(StringComparer.OrdinalIgnoreCase);
    // Each body at each level it has been drawn at keeps its own mesh.
    private readonly Dictionary<BodyKey, Part?> _bodies = [];

    // Each body model's levels: their names, the first's first, and their triangle counts.
    private readonly Dictionary<string, (string[] Names, int[] Triangles)> _bodyLevels = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Part> _skinBatch = [];
    // Each named model's last two tick poses; its serial names its draws to the velocity stamp, clear of the world's placements.
    private readonly TickPoseHistory<object> _tracks = new(firstSerial: TitleModelMotionIdentities);
    private long _worldFrame;
    // The most skinning jobs at once.
    private const int SkinWorkers = 4;

    // The first motion identity a named model is given: far above any the world's placements are named by (their scene index).
    private const long TitleModelMotionIdentities = 1L << 40;

    private readonly Core.Threading.IWorkScheduler? _work;
    private Igi2TextureLoader? _textures;
    private Igi2ModelTable? _table;
    private Func<string, MefModel?>? _models;

    // The packs the models are read from: the level's, then any a co-op look the level lacks was borrowed from.
    private IReadOnlyList<LoadedPack> _packs = [];
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="Igi2ViewModelRenderer"/> class.</summary>
    /// <param name="device">The device to upload to and draw with.</param>
    /// <param name="resources">Where texture bytes are read from.</param>
    /// <param name="logger">Where to report problems.</param>
    /// <param name="work">Where the world models' skinning runs in parallel; none skins them in line.</param>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public Igi2ViewModelRenderer(
        IGraphicsDevice device, ResourceRegistry resources, IOpenIgiLogger? logger = null, Core.Threading.IWorkScheduler? work = null)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(resources);
        _device = device;
        _resources = resources;
        _logger = logger ?? NullLogger.Instance;
        _work = work;
    }

    /// <inheritdoc/>
    public ObjectShading Shading { get; set; } = ObjectShading.Default;

    /// <inheritdoc/>
    public bool Load(LoadedMission mission)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ObjectDisposedException.ThrowIf(_disposed, this);

        return Load(mission.PacksInLoadOrder);
    }

    /// <summary>Reads the models it draws from packs, in the order a match is looked for.</summary>
    /// <param name="packs">The packs, the first holding a name shadowing the rest.</param>
    /// <returns><see langword="false"/> when there are none.</returns>
    /// <remarks>For models of the game's own drawn in another game's level, whose packs are not that level's.</remarks>
    public bool Load(IReadOnlyList<LoadedPack> packs)
    {
        ArgumentNullException.ThrowIfNull(packs);
        ObjectDisposedException.ThrowIf(_disposed, this);

        Release();
        if (packs.Count == 0)
        {
            return false;
        }

        ReadModels(packs);
        _textures = new Igi2TextureLoader(_device, _resources, _logger);
        _spriteResources = new Igi2SpriteResources(_device, _resources.FileSystem, _logger);
        _spriteResources.Get("alarmlight.spr");
        return true;
    }

    // The models and their textures read from packs; a co-op look's body none of them holds is borrowed from the pack that
    // ships it (Igi2LookPacks), which is read beside them from then on.
    private void ReadModels(IReadOnlyList<LoadedPack> packs)
    {
        _packs = packs;
        _table = Igi2ModelTable.Create([.. packs.Select(static pack => pack.Pack)]);
        Func<string, MefModel?> held = Igi2DrawableScene.Models(_table, packs);
        _models = name => held(name) ?? Borrowed(name);
    }

    private MefModel? Borrowed(string name)
    {
        if (OpenIGI.Game.Igi2.Multiplayer.Igi2LookPacks.PackOf(name, _resources, _logger) is not { } pack || _packs.Contains(pack))
        {
            return null;
        }

        ReadModels([.. _packs, pack]);
        return _models!(name);
    }

    /// <inheritdoc/>
    public InspectionFrame? Inspection { get; set; }

    /// <inheritdoc/>
    public void Draw(TitleFirstPersonView view, in Camera3D camera, in Matrix4f projection)
    {
        ArgumentNullException.ThrowIfNull(view);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_models is null)
        {
            return;
        }

        _device.SetProjection(projection);
        _device.SetCullMode(CullMode.None);
        _device.SetDepthState(DepthState.TestAndWrite);
        _device.SetMaterialOverride(SurfaceMaterial.Default);

        Vector3d origin = view.Origin;
        Camera3D rigEye = Inspection?.Eye ?? camera;
        foreach (TitleViewModelPart wanted in view.Parts)
        {
            if (Resolve(wanted.Model, skinned: wanted.Pose is not null) is not { } part)
            {
                continue;
            }

            Matrix4f modelView;
            Matrix3f orientation;
            if (wanted.Pose is not null)
            {
                if (Inspection is { } inspection)
                {
                    BonePose pose = wanted.PreviousPose is { } prior ? BonePose.Blend(prior, wanted.Pose, view.PoseInterpolation) : wanted.Pose;
                    pose = InspectionArms.Solve(pose, camera, rigEye, origin, view.Orientation, 5, 6, hands: inspection.Hands, anchorTorso: true);
                    if (!Reskin(part, pose, wanted.Model))
                    {
                        continue;
                    }
                }
                else if (part.Tick != view.Tick)
                {
                    if (wanted.PreviousPose is { } previous && !SamePose(part.SkinnedPose, previous)
                        && !Reskin(part, previous, wanted.Model))
                    {
                        continue;
                    }

                    if (!Reskin(part, wanted.Pose, wanted.Model))
                    {
                        continue;
                    }
                }

                part.Tick = Inspection is null ? view.Tick : long.MinValue;
                float previousShare = Inspection is null ? 1f - view.PoseInterpolation : 0f;
                _device.SetPoseInterpolation(previousShare, previousShare);
                orientation = view.Orientation;
                modelView = rigEye.CreateModelView(WorldScene.ToMetres(origin), orientation);
            }
            else
            {
                _device.ClearPoseInterpolation();
                Vector3f local = view.Orientation.Transposed().Transform(wanted.Position);
                Vector3d at = new(origin.X + local.X, origin.Y + local.Y, origin.Z + local.Z);
                orientation = view.Orientation * wanted.Orientation;
                modelView = rigEye.CreateModelView(WorldScene.ToMetres(at), orientation);
                QueueFlashes(wanted.MuzzleFlashes, wanted.Model, at, orientation);
            }

            DrawPart(part, modelView, orientation);
        }

        DrawQueuedFlashes(camera, firstPerson: true);
        _device.SetVertexSun(Vector3f.Zero);
        _device.ClearPoseInterpolation();
        _device.SetMaterialOverride(SurfaceMaterial.Default);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// A body is skinned once a tick, so the animated mesh's previous stream is the tick before's pose: drawn between the two
    /// when the last two skins are a tick apart, and at the last alone when they are not -- a body that stood still, or was
    /// out of view, has nothing to come from.
    /// </remarks>
    public void DrawWorld(IReadOnlyList<TitleWorldModel> models, in Camera3D camera, in Matrix4f projection, float blend = 1f)
    {
        ArgumentNullException.ThrowIfNull(models);
        ObjectDisposedException.ThrowIf(_disposed, this);

        // The flashes' meshes are reused frame on frame from here, whether or not any world model stands this frame.
        _flashMeshCursor = 0;
        _pendingFlashes.Clear();
        if (_models is null || models.Count == 0)
        {
            return;
        }

        // Every model's flashes, seen or not: the pass that draws them is the forward pass's, after this one, and a shadow
        // map's drawing of the same models must leave the same flashes queued as the eye's.
        foreach (TitleWorldModel wanted in models)
        {
            if (wanted.MuzzleFlashes is { Count: > 0 })
            {
                (Vector3d flashAt, Matrix3f flashOrientation, _) = Placed(wanted, Math.Clamp(blend, 0f, 1f));
                QueueFlashes(wanted.MuzzleFlashes, wanted.Model, flashAt, flashOrientation);
            }
        }

        _device.SetProjection(projection);
        _device.SetCullMode(CullMode.None);
        _device.SetDepthState(DepthState.TestAndWrite);
        _device.SetMaterialOverride(SurfaceMaterial.Default);
        FrustumCulling.Frustum frustum = FrustumCulling.Frustum.FromProjection(projection);
        _worldFrame++;
        float between = Math.Clamp(blend, 0f, 1f);
        models = LevelsOf(models, camera, projection);
        bool retailFog = OpenIGI.Core.Configuration.Presets.GraphicsPresetRegistry.Default.IsVanillaLook;
        PrepareWorldSkins(models, camera, frustum);
        foreach (TitleWorldModel wanted in models)
        {
            (Vector3d at, Matrix3f orientation, long identity) = Placed(wanted, between);
            Matrix4f modelView = camera.CreateModelView(WorldScene.ToMetres(at), orientation);
            if (wanted.Scale != 1f)
            {
                modelView = modelView.WithAxesScaled(wanted.Scale);
            }

            if (_models(wanted.Model) is not { } model || !WorldModelVisible(wanted, model, modelView, frustum))
            {
                continue;
            }

            Part? part;
            if (wanted is { Pose: { } pose, Instance: { } instance })
            {
                part = PoseOwnBody(wanted, pose, instance, between);
                if (part is null)
                {
                    continue;
                }

                // A body is cloth and skin, which do not shine, and is left out of the ambient occlusion: the body material
                // Project I.G.I.'s soldiers are drawn with (SurfaceMaterial.Body).
                _device.SetMaterialOverride(SurfaceMaterial.Body);
            }
            else
            {
                part = Resolve(wanted.Model, skinned: false);
                _device.ClearPoseInterpolation();
                _device.SetMaterialOverride(SurfaceMaterial.Default);
            }

            if (part is not null)
            {
                // Direct3DRender_SetFogParameters: fogged along the model's render sphere, on the original's look.
                if (retailFog)
                {
                    Vector3f centre = model.RenderSphereCentre * (float)(1.0 / WorldScene.UnitsPerMetre);
                    float depth = modelView.TransformPoint(centre).Z;
                    float radius = (float)(model.RenderSphereRadius / WorldScene.UnitsPerMetre) * wanted.Scale;
                    _device.SetObjectFogRange(depth - radius, depth + radius);
                }

                // A named model moves on its own: a held gun, a grenade in flight, a casing, a body. Its draws pair with its own
                // from the frame before and stamp that motion, or the temporal passes take it for the wall behind and trail it.
                _device.SetObjectMotion(identity != 0, identity);
                DrawPart(part, modelView, orientation);
            }
        }

        _device.SetObjectMotion(false);
        if (retailFog)
        {
            _device.SetObjectFogRange(0f, 0f);
        }

        _device.ClearPoseInterpolation();
        ForgetUnseenTracks();
        _device.SetVertexSun(Vector3f.Zero);
        _device.SetMaterialOverride(SurfaceMaterial.Default);
    }

    // Where a model is drawn this frame: between where it was a tick ago and where it is, when the title names it; and the
    // identity its draws stamp their motion under, nought for one drawn only where the last tick left it.
    private (Vector3d At, Matrix3f Orientation, long Identity) Placed(TitleWorldModel wanted, float blend)
    {
        if (wanted.Instance is not { } instance)
        {
            return (wanted.Position, wanted.Orientation, 0);
        }

        TickPose pose = _tracks.Present(instance, wanted.Tick, wanted.Position, wanted.Orientation, blend, _worldFrame);
        return (pose.Position, pose.Orientation, pose.Serial);
    }

    // A body drawn between its last two skins when they are a tick apart; the blend last frame drew with is the frame's motion.
    // A body of its own posed for its tick: one model may stand many times over, each posed its own way, so each keeps its own
    // mesh; skinned again where the tick's pose differs, and the device's pose blend set between its last two. Null with no body.
    private Part? PoseOwnBody(TitleWorldModel wanted, BonePose pose, object instance, float between)
    {
        BodyKey key = new(instance, wanted.Model);
        if (!_bodies.TryGetValue(key, out Part? part))
        {
            part = Build(wanted.Model, skinned: true);
            _bodies[key] = part;
        }

        if (part is null || part.RejectedFrame == _worldFrame
            || (part.Tick != wanted.Tick && !(SamePose(part.SkinnedPose, pose) && SameMorph(part.SkinnedMorph, wanted.MorphWeights))
                && !Reskin(part, pose, wanted.Model, key, wanted.MorphWeights)))
        {
            return null;
        }

        part.Tick = wanted.Tick;
        if (!ArcBetween(part, wanted.Tick, between))
        {
            PoseBetween(part, wanted.Tick, between);
        }

        return part;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// <b>Not retail.</b> Each of the ghost's models posed as the world draw poses its own -- the body skinned for its tick, its gun
    /// placed in its hand -- and handed whole to the ghost pass, never drawn into the scene.
    /// </remarks>
    public void DrawWorldGhosts(IReadOnlyList<TitleWorldModel> models, in Camera3D camera, float blend, in GhostLook look)
    {
        ArgumentNullException.ThrowIfNull(models);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_models is null || models.Count == 0)
        {
            return;
        }

        float between = Math.Clamp(blend, 0f, 1f);
        foreach (TitleWorldModel wanted in models)
        {
            Part? part = wanted is { Pose: { } pose, Instance: { } instance }
                ? PoseOwnBody(wanted, pose, instance, between)
                : Resolve(wanted.Model, skinned: false);
            if (part is null || !PoseDrawnBody(part, wanted, between))
            {
                continue;
            }

            (Vector3d at, Matrix3f orientation, _) = Placed(wanted, between);
            _device.DrawGhost(
                part.Mesh,
                System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_outlineRanges),
                camera.CreateModelView(WorldScene.ToMetres(at), orientation),
                look);
        }

        _device.ClearPoseInterpolation();
    }

    private void PoseBetween(Part part, long tick, float blend)
    {
        bool between = blend < 1f && part.SkinTick == tick && part.PreviousSkinTick == tick - 1;
        float poseBlend = between ? 1f - blend : 0f;
        float previous = part.LastDrawnSkinTick == part.SkinTick ? part.LastPoseBlend : 1f;
        part.LastPoseBlend = poseBlend;
        part.LastDrawnSkinTick = part.SkinTick;
        _device.SetPoseInterpolation(poseBlend, between ? previous : 0f);
    }

    // A model no longer drawn for a while is forgotten, so the history holds only what the world still shows.
    private void ForgetUnseenTracks()
    {
        if (_worldFrame % 300 != 0)
        {
            return;
        }

        _tracks.Forget(_worldFrame - 300);
    }

    private static bool WorldModelVisible(TitleWorldModel wanted, MefModel model, in Matrix4f modelView, in FrustumCulling.Frustum frustum)
    {
        // pc_direct3drender.c Direct3DRender_DrawBoneMesh excludes before processing vertices;
        // bonedyncubeobj.c BoneDynCubeObj_Exclude moves the authored render sphere by root translation.
        // Keep models with missing bounds visible rather than inventing a bound that could clip them.
        if (!(model.RenderSphereRadius > 0f) || !float.IsFinite(model.RenderSphereRadius))
        {
            return true;
        }

        Vector3f centre = model.RenderSphereCentre;
        if (wanted.Pose is { BoneCount: > 0 } pose)
        {
            Vector3f root = pose.Positions[0];
            centre = new Vector3f(
                ((Fpu)centre.X + root.X).F,
                ((Fpu)centre.Y + root.Y).F,
                ((Fpu)centre.Z + root.Z).F);
        }

        const float scale = (float)(1.0 / WorldScene.UnitsPerMetre);
        return frustum.SphereVisible(modelView, new BoundingSphere(centre * scale, model.RenderSphereRadius * scale));
    }

    /// <summary>Draws one part, lit by the sun turned into its frame.</summary>
    /// <summary>
    /// Glows through walls the bodies of a world draw that stand for marked things, each in its own colour, where the last
    /// <see cref="DrawWorld"/> drew it and posed as it was posed then.
    /// </summary>
    /// <param name="models">The models the world draw drew.</param>
    /// <param name="marked">What was marked, by the instance its body is drawn for, and the class of contact each is.</param>
    /// <param name="camera">The eye.</param>
    /// <param name="radiusPixels">The glow's screen-space radius.</param>
    /// <param name="blend">Where between the last two ticks the world draw stood.</param>
    public void DrawWorldOutlines(
        IReadOnlyList<TitleWorldModel> models, IReadOnlyDictionary<object, OpenIGI.Game.Player.BinocularMarkerColor> marked, in Camera3D camera, float radiusPixels, float blend = 1f)
    {
        ArgumentNullException.ThrowIfNull(models);
        ArgumentNullException.ThrowIfNull(marked);
        ObjectDisposedException.ThrowIf(_disposed, this);
        float between = Math.Clamp(blend, 0f, 1f);
        foreach (TitleWorldModel wanted in models)
        {
            if (wanted.Instance is not { } instance || !marked.TryGetValue(instance, out OpenIGI.Game.Player.BinocularMarkerColor marker)
                || DrawnBody(wanted) is not { } part || !PoseDrawnBody(part, wanted, between))
            {
                continue;
            }

            (Vector3d at, Matrix3f orientation, _) = Placed(wanted, between);
            OpenIGI.Presentation.Rendering.BinocularMarking.Draw(
                _device,
                part.Mesh,
                System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_outlineRanges),
                camera.CreateModelView(WorldScene.ToMetres(at), orientation),
                marker,
                radiusPixels);
        }

        _device.ClearPoseInterpolation();
    }

    // The body a world draw drew this tick for a model the title names, or null where none was.
    private Part? DrawnBody(TitleWorldModel wanted) =>
        wanted.Instance is { } instance && _bodies.TryGetValue(new BodyKey(instance, wanted.Model), out Part? part)
        && part is not null && part.Tick == wanted.Tick
            ? part
            : null;

    // A drawn body's index ranges into the outline's list, and its pose set as the world draw posed it; false with nothing to draw.
    private bool PoseDrawnBody(Part part, TitleWorldModel wanted, float between)
    {
        _outlineRanges.Clear();
        foreach ((MeshSubset subset, _) in part.Subsets)
        {
            if (subset.IndexCount > 0)
            {
                _outlineRanges.Add(new MeshDrawRange(subset.IndexOffset, subset.IndexCount));
            }
        }

        if (_outlineRanges.Count == 0)
        {
            return false;
        }

        if (part.ArcFrame == _worldFrame)
        {
            // The world draw skinned this frame's own pose onto the current stream; the last frame's is the previous one.
            _device.SetPoseInterpolation(0f, 1f);
            return true;
        }

        bool poseBetween = between < 1f && part.SkinTick == wanted.Tick && part.PreviousSkinTick == wanted.Tick - 1;
        _device.SetPoseInterpolation(poseBetween ? 1f - between : 0f, poseBetween ? part.LastPoseBlend : 0f);
        return true;
    }

    private void DrawPart(Part part, in Matrix4f modelView, Matrix3f orientation)
    {
        // The sun in the model's own frame, as the world pass turns it for an unbaked placement: the orientation takes
        // the model to the world as M * v, so the transpose (the row-vector Transform) takes the world's sun back.
        _device.SetVertexSun(Shading.Sun is { } sun ? orientation.Transform(sun.Direction) : Vector3f.Zero);

        foreach ((MeshSubset subset, TextureHandle texture) in part.Subsets)
        {
            _device.DrawMesh(part.Mesh, subset.IndexOffset, subset.IndexCount, modelView, texture, TextureHandle.None, BlendMode.Opaque);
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
        Release();
    }

    private Part? Resolve(string name, bool skinned)
    {
        if (_parts.TryGetValue(name, out Part? cached))
        {
            return cached;
        }

        Part? part = Build(name, skinned);
        _parts[name] = part;
        return part;
    }

    private Part? Build(string name, bool skinned)
    {
        if (_models!(name) is not { } model)
        {
            _logger.Warning(LogCategory, $"The first-person view draws '{name}', which the mission does not hold.");
            return null;
        }

        Igi2BoneSkin? skin = null;
        if (skinned && (skin = Igi2BoneSkin.Create(model)) is null)
        {
            _logger.Warning(LogCategory, $"'{name}' is {model.Format}, not a boned model its hierarchy covers.");
            return null;
        }

        // A skinned model's positions are written by the skinner, already scaled; a rigid one is scaled here.
        MeshGeometry? geometry = MefMeshBuilder.Build(model, skinned ? 1f : (float)(1.0 / WorldScene.UnitsPerMetre));
        if (geometry is null)
        {
            _logger.Warning(LogCategory, $"'{name}' has nothing to draw.");
            return null;
        }

        List<(MeshSubset, TextureHandle)> subsets = [];
        foreach (MeshSubset subset in geometry.Subsets)
        {
            if (subset.IndexCount == 0)
            {
                continue;
            }

            TextureHandle texture = subset.HasMaterial && _table!.TryResolveTexture(name, subset.MaterialSlot, out string? texName)
                ? _textures!.Resolve(Igi2ModelTable.TextureResourceName(texName))
                : TextureHandle.None;
            subsets.Add((subset, texture));
        }

        Vertex3D[] vertices = [.. geometry.Vertices];
        MeshHandle mesh = skinned ? MeshHandle.None : _device.CreateMesh(vertices, geometry.Indices);
        _logger.Information(LogCategory, $"First-person part '{name}': {model.Format}, {subsets.Count} subset(s).");
        return new Part(skin, geometry, vertices, mesh, [.. subsets]);
    }

    private void PrepareWorldSkins(IReadOnlyList<TitleWorldModel> models, in Camera3D camera, in FrustumCulling.Frustum frustum)
    {
        _skinBatch.Clear();
        foreach (TitleWorldModel wanted in models)
        {
            if (wanted is not { Pose: { } pose, Instance: { } instance }
                || _models!(wanted.Model) is not { } model
                || !WorldModelVisible(wanted, model, camera.CreateModelView(WorldScene.ToMetres(wanted.Position), wanted.Orientation), frustum))
            {
                continue;
            }

            BodyKey key = new(instance, wanted.Model);
            if (!_bodies.TryGetValue(key, out Part? part))
            {
                part = Build(wanted.Model, skinned: true);
                _bodies[key] = part;
            }

            if (part is null || part.Tick == wanted.Tick || (SamePose(part.SkinnedPose, pose) && SameMorph(part.SkinnedMorph, wanted.MorphWeights))
                || _skinBatch.Contains(part))
            {
                continue;
            }

            part.PendingPose = pose;
            part.PendingMorph = wanted.MorphWeights;
            part.PendingBody = key;
            part.PendingTick = wanted.Tick;
            part.SkinError = null;
            _skinBatch.Add(part);
        }

        // pc_direct3drender.c Direct3DRender_ProcessVerticesBone: every model's vertex stream is independent.
        // Only the unchanged CPU calculations run on workers. Resource creation, uploads and draws stay here.
        if (_skinBatch.Count >= SkinWorkers && _work is { } work)
        {
            work.ForRange(0, _skinBatch.Count, SkinWorkers, SkinWorldPart);
        }
        else
        {
            for (int i = 0; i < _skinBatch.Count; i++) { SkinWorldPart(i); }
        }

        foreach (Part part in _skinBatch)
        {
            try
            {
                if (part.SkinError is { } error) { throw error; }
                UploadSkin(part, part.PendingPose!, part.PendingTick, part.PendingMorph);
                part.Tick = part.PendingTick;
            }
            catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
            {
                BodyKey body = part.PendingBody!.Value;
                RejectSkin(part, body.Model, body, ex);
            }
            finally
            {
                part.PendingPose = null;
                part.PendingMorph = null;
                part.PendingBody = null;
                part.SkinError = null;
            }
        }
        _skinBatch.Clear();
    }

    /// <summary>Gets or sets how a body gives up detail with distance, or <see langword="null"/> to draw each whole.</summary>
    public OpenIGI.Presentation.Rendering.ModelLodPolicy? Lod { get; set; }

    /// <summary>Gets or sets a value indicating whether a cutscene holds the model-detail bias off.</summary>
    public bool LodBiasHeld { get; set; }

    // Direct3DRender_DrawBoneMesh: each body at the level its distance picks from this view (Mesh3D_GetBoneMeshLOD), the bias having
    // its say; past its cutoff a body is not drawn. The models are the same but for the level a body wears.
    private readonly List<TitleWorldModel> _levelled = [];

    private IReadOnlyList<TitleWorldModel> LevelsOf(IReadOnlyList<TitleWorldModel> models, in Camera3D camera, in Matrix4f projection)
    {
        if (Lod is not { HasBoneSettings: true } lod || _models is null)
        {
            return models;
        }

        // The lens as authored, not as widened for the screen: a wide screen sees more, not coarser. See WidescreenLens.
        float fieldOfView = WidescreenLens.AuthoredTangent(projection);
        List<TitleWorldModel>? drawn = null;
        for (int i = 0; i < models.Count; i++)
        {
            TitleWorldModel wanted = models[i];
            TitleWorldModel? kept = wanted;
            if (wanted is { Pose: not null, Instance: not null } && _models(wanted.Model) is { } first)
            {
                (string[] names, int[] triangles) = LevelsOf(wanted.Model, first);
                int level = lod.SelectBone(wanted.Model, first, triangles, WorldScene.ToMetres(wanted.Position), camera, fieldOfView);
                level = lod.Rules.Biased(level, names.Length, LodBiasHeld);
                kept = level < 0 ? null : level == 0 ? wanted : wanted with { Model = names[level] };
            }

            if (drawn is null && !ReferenceEquals(kept, wanted))
            {
                // The frame's own list, kept between frames: the draw reads it before the next frame refills it.
                drawn = _levelled;
                drawn.Clear();
                for (int j = 0; j < i; j++)
                {
                    drawn.Add(models[j]);
                }
            }

            if (drawn is not null && kept is not null)
            {
                drawn.Add(kept);
            }
        }

        return drawn ?? models;
    }

    // A body model's levels: those named after it with the last character counted on, each a skinned model of its own.
    private (string[] Names, int[] Triangles) LevelsOf(string name, MefModel first)
    {
        if (_bodyLevels.TryGetValue(name, out (string[] Names, int[] Triangles) known))
        {
            return known;
        }

        List<string> names = [name];
        List<int> triangles = [first.TriangleCount];
        string next = name;
        while (names.Count < LodModelChain.MaxLevels && next.Length > 0)
        {
            next = next[..^1] + (char)(next[^1] + 1);
            if (_models!(next) is not { Format: MefMeshFormat.Skinned } lower)
            {
                break;
            }

            names.Add(next);
            triangles.Add(lower.TriangleCount);
        }

        known = ([.. names], [.. triangles]);
        _bodyLevels[name] = known;
        return known;
    }

    // A body and the model it wears at a level.
    private readonly record struct BodyKey(object Instance, string Model);

    private void SkinWorldPart(int index)
    {
        Part part = _skinBatch[index];
        try
        {
            part.Skin!.Skin(part.PendingPose!, (float)(1.0 / WorldScene.UnitsPerMetre), part.Vertices, part.PendingMorph);
        }
        catch (ArgumentException ex)
        {
            part.SkinError = ex;
        }
    }

    private void UploadSkin(Part part, BonePose pose, long tick, float[]? morph = null)
    {
        if (part.Mesh.IsValid) { _device.UpdateAnimatedMesh(part.Mesh, part.Vertices); }
        else { part.Mesh = _device.CreateAnimatedMesh(part.Vertices, part.Geometry.Indices); }
        part.SkinnedMorph = morph;
        part.ArcTicks = PoseArc.Next(part.ArcTicks, part.SkinnedPose, pose, moved: tick == part.SkinTick + 1);
        part.PreviousSkinnedPose = part.SkinnedPose;
        part.SkinnedPose = pose;
        part.PreviousSkinTick = part.SkinTick;
        part.SkinTick = tick;
    }

    private bool Reskin(Part part, BonePose pose, string model, BodyKey? body = null, float[]? morph = null)
    {
        try
        {
            part.Skin!.Skin(pose, (float)(1.0 / WorldScene.UnitsPerMetre), part.Vertices, morph);
            UploadSkin(part, pose, long.MinValue, morph);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
        {
            RejectSkin(part, model, body, ex);
            return false;
        }
    }

    private void RejectSkin(Part part, string model, BodyKey? body, Exception error)
    {
        _logger.Warning(LogCategory, $"'{model}' could not be posed: {error.Message}");
        if (error is GraphicsDeviceException)
        {
            // The previous mesh and pose are still paired. Retry on a subsequent draw,
            // skipping the inline fallback when the batch already failed this frame.
            part.RejectedFrame = _worldFrame;
            return;
        }

        // An incompatible pose invalidates this binding. Release its previous upload
        // before forgetting the part, so a failed update cannot leak a mesh.
        if (part.Mesh.IsValid)
        {
            _device.DestroyMesh(part.Mesh);
        }

        if (body is { } key) { _bodies[key] = null; }
        else { _parts[model] = null; }
    }

    private void Release()
    {
        foreach (MeshHandle mesh in _spriteMeshes) { _device.DestroyMesh(mesh); }
        _spriteMeshes.Clear();
        _spriteResources?.Dispose();
        _spriteResources = null;
        ReleaseParticles();
        ReleaseExplosions();
        ReleaseDecals();
        foreach (Part? part in _parts.Values.Concat(_bodies.Values))
        {
            if (part is { Mesh.IsValid: true })
            {
                _device.DestroyMesh(part.Mesh);
            }
        }

        _parts.Clear();
        _bodies.Clear();
        _cooling.Forget();
        _textures = null;
        _table = null;
        _models = null;
        _packs = [];
    }

    // Two faces moved alike: none moved, or the same weights.
    private static bool SameMorph(float[]? skinned, float[]? wanted) =>
        skinned is null ? wanted is null : wanted is not null && skinned.AsSpan().SequenceEqual(wanted);

    private static bool SamePose(BonePose? previous, BonePose current) => ReferenceEquals(previous, current)
        || (previous is not null
            && MemoryMarshal.AsBytes(previous.Positions).SequenceEqual(MemoryMarshal.AsBytes(current.Positions))
            && MemoryMarshal.AsBytes(previous.Rotations).SequenceEqual(MemoryMarshal.AsBytes(current.Rotations)));

    private sealed class Part(Igi2BoneSkin? skin, MeshGeometry geometry, Vertex3D[] vertices, MeshHandle mesh, (MeshSubset Subset, TextureHandle Texture)[] subsets)
    {
        public Igi2BoneSkin? Skin { get; } = skin;

        public MeshGeometry Geometry { get; } = geometry;

        public Vertex3D[] Vertices { get; } = vertices;

        public MeshHandle Mesh { get; set; } = mesh;

        public (MeshSubset Subset, TextureHandle Texture)[] Subsets { get; } = subsets;

        public long Tick { get; set; } = long.MinValue;

        public BonePose? SkinnedPose { get; set; }

        public BonePose? PendingPose { get; set; }

        public float[]? SkinnedMorph { get; set; }

        public float[]? PendingMorph { get; set; }

        public BodyKey? PendingBody { get; set; }

        public long RejectedFrame { get; set; } = long.MinValue;

        public long PendingTick { get; set; }

        public ArgumentException? SkinError { get; set; }

        // The ticks of the last two poses uploaded: the previous vertex stream is the earlier's.
        public long SkinTick { get; set; } = long.MinValue;

        public long PreviousSkinTick { get; set; } = long.MinValue;

        // The blend the last frame drew with, and the skin it drew, for the frame's pose motion.
        public float LastPoseBlend { get; set; }

        public long LastDrawnSkinTick { get; set; } = long.MinValue;

        // The pose of the skin before the last, and how the body's frames are drawn between the two: see ArcBetween.
        public BonePose? PreviousSkinnedPose { get; set; }

        public int ArcTicks { get; set; }

        // The world frame whose own pose the mesh last took, or none.
        public long ArcFrame { get; set; } = long.MinValue;
    }
}
