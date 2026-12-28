using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Formats.World;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Rendering;
using Group = OpenIGI.Presentation.Igi1.SoldierGroup;
using Member = OpenIGI.Presentation.Igi1.SoldierMember;

namespace OpenIGI.Presentation.Igi1;

/// <summary>Uploads the rig's poses and interpolates its transforms for drawing.</summary>
/// <param name="owner">The renderer whose machinery the body is drawn with.</param>
/// <param name="device">The device the body is uploaded to and drawn with.</param>
/// <param name="sim">The soldiers' simulation, which holds the body's pose and placement.</param>
/// <param name="logger">Where load problems are reported.</param>
/// <param name="state">What the body is doing: <see langword="null"/> for the player's own, which the soldiers' code shares; a co-op partner's its own.</param>
internal sealed class PlayerBodyRenderer(
    SoldierRenderer owner, IGraphicsDevice device, SoldierSimulation sim, IOpenIgiLogger logger, SoldierPlayerBody? state = null)
{
    private readonly SoldierRenderer _owner = owner;
    private readonly IGraphicsDevice _device = device;
    private readonly SoldierSimulation _sim = sim;

    // What this body is doing: the simulation's own for the player, which the soldiers' code reads too; a co-op partner's its own.
    private readonly SoldierPlayerBody _state = state ?? sim.PlayerBodyState;
    private SoldierPlayerBody? _entry;
    private SoldierPlayerBody ShownRig => _entry ?? _state;
    private readonly IOpenIgiLogger _logger = logger;

    private Group? _group;
    private Member? _member;

    internal SoldierPlayerBody State => _state;
    public Vector3d? FeetUnits => ShownRig.FeetUnits;


    // The player body's own tick-state pair and frame bookkeeping -- the same smoothing a soldier's
    // Member carries, kept as fields because there is only ever one of it.
    private Vector3d _tickWhere;
    private Vector3d _prevTickWhere;
    private bool _hasTickState;
    private int _captureTick = -1;

    /// <inheritdoc cref="ISoldierBodies.PlayerBodyFollowVisible"/>
    public bool FollowVisible { get; set; } = true;

    /// <inheritdoc cref="SoldierRenderer.IsPlayerBodyActive"/>
    public bool IsActive => _state.IsActive;

    // Detached models for the menu and replay ghosts have a rig of their own.
    internal bool Load(LoadedMission mission, string model, BoneAnimationSet animations, Vector3d position, float gamma) =>
        _state.Load(mission, model, animations, position, gamma) && Present();

    internal bool Present()
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        Release();
        if (_state.Loaded is not { } loaded || _state.Mission is not { } mission)
        {
            return false;
        }

        string model = loaded.Model;
        SoldierView view = loaded.Posed;
        MeshGeometry geometry = loaded.Geometry;
        Vertex3D[] skin = loaded.StandSkin;
        PlayerSkin? detail = _owner.LoadPlayerSkin(model, geometry);
        MeshGeometry drawing = detail?.Geometry ?? geometry;
        Vertex3D[] stand = detail?.Apply(skin) ?? skin;
        if (_owner.Meshes.BuildGroup(mission, loaded with { Geometry = drawing, StandSkin = stand }) is not { } group)
        {
            return false;
        }

        MeshHandle own;
        try
        {
            own = _device.CreateAnimatedMesh(group.Geometry.Vertices, group.Geometry.Indices);
        }
        catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException or InvalidOperationException)
        {
            _logger.Warning(SoldierRenderer.LogCategory, $"The player body '{model}' did not upload: {ex.Message}");
            if (group.Mesh.IsValid)
            {
                _device.DestroyMesh(group.Mesh);
            }

            return false;
        }

        _group = group;
        _member = new Member(new SoldierAgent(view, default), own) { Detail = detail, SkinScratch = skin };
        Observe(_state);
        return true;
    }

    private void Observe(SoldierPlayerBody rig)
    {
        rig.PoseChanged += Reskin;
        rig.Placed += OnPlaced;
        rig.TraversalReset += ResetTraversalHistory;
        if ((rig.Following || rig.Climbing || rig.Shown || rig.IsActive)
            && rig.View is { } view && rig.Model?.Model is { } posed)
        {
            Reskin(view, posed);
            OnPlaced(snap: true);
        }
    }

    private void StopObserving(SoldierPlayerBody rig)
    {
        rig.PoseChanged -= Reskin;
        rig.Placed -= OnPlaced;
        rig.TraversalReset -= ResetTraversalHistory;
    }

    // The fly-in is sampled per frame. Share the uploaded mesh with an isolated stand-in so it can
    // breathe without advancing or moving the mission player's collision rig.
    internal void ShowEntry(Vector3d feet, float facing)
    {
        if (_member is null || _state.View is not { } player)
        {
            return;
        }

        if (_entry is null)
        {
            HumanSoldierTask task = new()
            {
                BoneHierarchy = player.Bones.Set.Skeleton.Id,
                StandAnimation = HumanPlayerBody.StandAnimation,
            };
            _entry = new SoldierPlayerBody(_sim)
            {
                View = new SoldierView(task, player.Bones.Set),
                Model = _state.Model,
            };
            StopObserving(_state);
            ResetTraversalHistory();
            Observe(_entry);
        }

        _entry.StandAt(feet, facing);
    }

    internal void HideEntry()
    {
        if (_entry is null)
        {
            return;
        }

        StopObserving(_entry);
        _entry = null;
        ResetTraversalHistory();
        Observe(_state);
    }

    private void OnPlaced(bool snap)
    {
        CaptureTickState(snap);
        if (snap && _member is { } member)
        {
            member.HasFrameState = false;
            if (ShownRig.IsActive)
            {
                member.HasTickState = false;
            }
        }
    }

    private void ResetTraversalHistory()
    {
        // Mounting is a cut: the body appears on the rungs, so neither the interpolation pair nor the
        // temporal history may bridge from wherever it stood before.
        _hasTickState = false;
        if (_member is { } member)
        {
            member.HasFrameState = false;

            // Nor may the joints be swept across the cut: the next tick's pose starts the pair afresh.
            member.SkinnedPose = null;
            member.ArcTicks = 0;
        }
    }

    /// <inheritdoc cref="ISoldierBodies.PlayerBodyHandAttachment"/>
    public BoneAttachment? HandAttachment()
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        // A fallen body holds nothing. Its hand is the corpse's from then on, and the clip's hand asked for here is
        // not where that is drawn: a gun hung off it stayed in the air over the body until it was stood up again.
        if (ShownRig.IsActive || !ShownRig.Following || ShownRig.View is not { } view || _member is not { } member)
        {
            return null;
        }

        BonePose pose = view.UnrotatedPose();
        if (HumanAttachPoints.ThirdPersonWeapon >= pose.BoneCount)
        {
            return null;
        }

        Vector3f hand = pose.Positions[HumanAttachPoints.ThirdPersonWeapon];
        Matrix3f handRotation = pose.Rotations[HumanAttachPoints.ThirdPersonWeapon];
        if (Smoothed && member.HasHandState)
        {
            hand = member.PrevTickHandPosition + ((member.TickHandPosition - member.PrevTickHandPosition) * _owner.FrameAlpha);
            handRotation = Interpolation.InterpolateRotation(
                member.PrevTickHandRotation, member.TickHandRotation, _owner.FrameAlpha);
        }

        (Vector3d where, Matrix3f orientation) = Placement();
        if (Smoothed && _hasTickState && !PlacedEveryFrame)
        {
            where = Vector3d.Lerp(_prevTickWhere, _tickWhere, _owner.FrameAlpha);
        }

        // M . v — the palette's own convention — is the transpose of the row-vector Transform, the same
        // turn DrawWeapon applies to a soldier's hand.
        Vector3f turned = orientation.Transposed().Transform(hand);
        return new BoneAttachment(
            new Vector3d(
                (where.X * WorldScene.UnitsPerMetre) + turned.X,
                (where.Y * WorldScene.UnitsPerMetre) + turned.Y,
                (where.Z * WorldScene.UnitsPerMetre) + turned.Z),
            orientation * handRotation);
    }

    /// <summary>Gets the whole-body clip the body plays in a move or an interaction, or -1 while it plays none: walking, or hidden.</summary>
    public int CurrentAnimation => ShownRig.Climbing ? ShownRig.View?.CurrentAnimation ?? -1 : -1;

    /// <summary>Gets this body as it is drawn this frame: its pose in its own frame, and where that frame stands.</summary>
    /// <param name="pose">Receives the pose, unturned.</param>
    /// <param name="whereUnits">Receives where the body's frame stands, in world units.</param>
    /// <param name="orientation">Receives how it is turned: a point of the pose stands at <c>where + orientation^T . p</c>.</param>
    /// <returns>Whether the body is posed.</returns>
    public bool TryGetPosedFrame(out BonePose pose, out Vector3d whereUnits, out Matrix3f orientation)
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        pose = null!;
        whereUnits = default;
        orientation = Matrix3f.Identity;
        if (ShownRig.View is not { } view || (!ShownRig.Following && !ShownRig.Climbing))
        {
            return false;
        }

        pose = view.UnrotatedPose();
        (Vector3d where, Matrix3f turned) = Placement();
        if (Smoothed && _hasTickState && !PlacedEveryFrame)
        {
            where = Vector3d.Lerp(_prevTickWhere, _tickWhere, _owner.FrameAlpha);
        }

        whereUnits = where * WorldScene.UnitsPerMetre;
        orientation = turned;
        return true;
    }

    /// <summary>Gets a bone of this body as it is drawn this frame: where it is, in world units, and how it is turned.</summary>
    /// <param name="bone">The bone, in the human rig.</param>
    /// <returns>The bone, or <see langword="null"/> when the body is not posed or has no such bone.</returns>
    public BoneAttachment? BoneAttachmentOf(int bone) =>
        TryGetPosedFrame(out BonePose pose, out Vector3d where, out Matrix3f orientation) && bone >= 0 && bone < pose.BoneCount
            ? InFrame(where, orientation, pose.Positions[bone], pose.Rotations[bone])
            : null;

    /// <summary>Stands a point of a posed body's own frame in the world.</summary>
    /// <param name="whereUnits">Where the frame stands, from <see cref="TryGetPosedFrame"/>.</param>
    /// <param name="orientation">How it is turned.</param>
    /// <param name="position">The point, in the frame.</param>
    /// <param name="rotation">Its turn, in the frame.</param>
    /// <returns>It in the world.</returns>
    public static BoneAttachment InFrame(Vector3d whereUnits, Matrix3f orientation, Vector3f position, Matrix3f rotation)
    {
        Vector3f turned = orientation.Transposed().Transform(position);
        return new BoneAttachment(new Vector3d(whereUnits.X + turned.X, whereUnits.Y + turned.Y, whereUnits.Z + turned.Z), orientation * rotation);
    }

    /// <summary>Gets where a name stands over this body's head as it is drawn this frame, in metres, or <see langword="null"/>.</summary>
    /// <remarks>The head is the eye bone of the posed body, so a crouch or a climb carries the name with it.</remarks>
    public Vector3d? HeadAnchorMetres()
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        if (ShownRig.View is not { } view || (!ShownRig.Following && !ShownRig.Climbing))
        {
            return null;
        }

        BonePose pose = view.UnrotatedPose();
        Vector3f head = HumanAttachPoints.AiEye < pose.BoneCount ? pose.Positions[HumanAttachPoints.AiEye] : new Vector3f(0f, 0f, 1.7f * (float)WorldScene.UnitsPerMetre);
        (Vector3d where, Matrix3f orientation) = Placement();
        if (Smoothed && _hasTickState)
        {
            where = Vector3d.Lerp(_prevTickWhere, _tickWhere, _owner.FrameAlpha);
        }

        Vector3f turned = orientation.Transposed().Transform(head);
        return new Vector3d(
            where.X + (turned.X / WorldScene.UnitsPerMetre),
            where.Y + (turned.Y / WorldScene.UnitsPerMetre),
            where.Z + (turned.Z / WorldScene.UnitsPerMetre) + HeadTagLiftMetres);
    }

    // How far over the eye a name stands: clear of the head.
    private const double HeadTagLiftMetres = 0.42;

    // Re-poses the player body's animated mesh in place. Shared by the death fall and the ladder climb.
    private void Reskin(SoldierView view, MefModel model)
    {
        if (_member is not { } member || _group is null || !member.Mesh.IsValid)
        {
            return;
        }

        // A tick's pose is put straight on the mesh, so a frame's pose still queued from before it is stale.
        SoldierSkinning.ForgetQueued(member);
        BonePose pose = ShownRig.Ragdoll is { } corpse ? corpse.Pose() : view.UnrotatedPose();
        member.DrawnPose = pose;
        if (!member.PoseUploads.ShouldUpload(pose))
        {
            SoldierSkinning.NoteTick(member, moved: false);
            return;
        }

        if (!SoldierSkinning.Upload(_device, member, _group.Geometry, model, pose))
        {
            return;
        }

        member.PreviousSkinnedPose = member.SkinnedPose ?? pose;
        member.SkinnedPose = pose;
        SoldierSkinning.NoteTick(member, moved: true);
    }

    /// <summary>Where the player's body model is drawn, in engine units: retail's <c>Human+32</c>, for scenario runs.</summary>
    internal Vector3d DrawnOriginForTesting => Placement().Where * WorldScene.UnitsPerMetre;

    private (Vector3d Where, Matrix3f Orientation) Placement() => ShownRig.Placement();

    /// <summary>Records where the player's body stands this tick, keeping the tick before.</summary>
    /// <param name="snap">
    /// Whether this placement is a discontinuity — a death, a ladder mount — after which the pair
    /// must not be interpolated across.
    /// </param>
    private void CaptureTickState(bool snap)
    {
        if (ShownRig.View is not { } view)
        {
            return;
        }

        (Vector3d where, Matrix3f orientation) = Placement();

        if (snap || !_hasTickState)
        {
            _prevTickWhere = where;
        }
        else if (_captureTick != _sim.TickCount)
        {
            _prevTickWhere = _tickWhere;
        }

        // A second capture in the same tick only refines the current state; the previous one stands.
        _tickWhere = where;

        // The hand the third-person weapon rides, captured in the same pair and by the same rules a
        // soldier's is (ResolveTickState). Only the followed body needs it: the death and ladder paths
        // draw no weapon, and asking a posed rig for a bone it has costs one array read.
        if (ShownRig.Following
            && _member is { } member
            && HumanAttachPoints.ThirdPersonWeapon < view.BoneCount)
        {
            BonePose pose = view.UnrotatedPose();
            Vector3f hand = pose.Positions[HumanAttachPoints.ThirdPersonWeapon];
            Matrix3f rotation = pose.Rotations[HumanAttachPoints.ThirdPersonWeapon];
            bool fresh = snap || !member.HasHandState;
            member.PrevTickHandPosition = fresh
                ? hand
                : _captureTick != _sim.TickCount ? member.TickHandPosition : member.PrevTickHandPosition;
            member.PrevTickHandRotation = fresh
                ? rotation
                : _captureTick != _sim.TickCount ? member.TickHandRotation : member.PrevTickHandRotation;
            member.TickHandPosition = hand;
            member.TickHandRotation = rotation;
            member.HasHandState = true;
        }

        _captureTick = _sim.TickCount;
        _hasTickState = true;
    }

    /// <summary>Settles where the player's own body is drawn this frame, and what it moved from.</summary>
    /// <remarks>
    /// <para>
    /// The <see cref="ResolveFrameState"/> a soldier gets, for the one body that is not in a group. Its
    /// placement is a ladder position or a fall or a walk — <see cref="Placement"/> knows which
    /// — interpolated between the last two tick captures exactly as a guard's is.
    /// </para>
    /// <para>
    /// A body normally sits at its clip's own root height (<c>Human+1300</c>), which for a fall, a stand
    /// or a wire interaction is part of the authored placement. A ladder position is not: IGI1 writes the
    /// human task root itself (bottom + 3915.776 vertically) and clip 168's lowest foot is authored at
    /// −4128.768, which put the foot at ground height already, so adding a pose-derived pelvis lift there
    /// duplicates the mount offset and starts Jones a body-height above the first rung. That case clears
    /// the lift rather than being special-cased here.
    /// </para>
    /// </remarks>
    /// <summary>Resolves where the body is drawn this frame, between its last two ticks.</summary>
    /// <summary>
    /// Gets or sets whether the body is put where it stands every frame, not every tick: the co-op look held in front of
    /// the menu's moving camera. Drawn between its last two ticks' places, it lagged the camera and caught up each tick.
    /// </summary>
    internal bool PlacedEveryFrame { get; set; }

    /// <summary>Gets or sets whether the body is drawn as its last tick left it, not between its last two: an echo held still.</summary>
    internal bool HoldsStill { get; set; }

    // Whether the body is drawn between its last two ticks this frame.
    private bool Smoothed => _owner.FrameSmooth && !HoldsStill && ShownRig.Ragdoll is not { IsLimp: true, Age: 0 };

    internal void ResolveFrameState()
    {
        if (ShownRig.View is null || _member is not { } member)
        {
            return;
        }

        (Vector3d where, Matrix3f orientation) = Placement();
        if (Smoothed && _hasTickState && !PlacedEveryFrame)
        {
            where = Vector3d.Lerp(_prevTickWhere, _tickWhere, _owner.FrameAlpha);
        }

        member.PreviousDrawn = member.HasFrameState ? (member.DrawnWhere, member.DrawnOrientation) : null;
        member.DrawnWhere = where;
        member.DrawnOrientation = orientation;
        member.PreviousPoseBlend = HoldsStill ? 0f : member.PoseFlippedSinceFrame ? 1f : member.PoseBlend;
        member.PoseBlend = Smoothed ? 1f - _owner.FrameAlpha : 0f;
        member.PoseFlippedSinceFrame = false;
        SoldierSkinning.ArcBetweenTicks(member, _owner.FrameAlpha, Smoothed && _hasTickState && !PlacedEveryFrame);
        member.NoHistoryThisFrame = !member.HasFrameState;
        member.HasFrameState = true;
    }

    /// <inheritdoc cref="ISoldierBodies.DrawPlayerBody"/>
    public void Draw(in Camera3D camera, in Matrix4f projection)
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);

        bool visible = ShownRig.IsActive
            || ShownRig.Climbing
            || ShownRig.Shown
            || (ShownRig.Following && FollowVisible);

        // Drawn for nobody, but THERE for a ray. In first person the body is not drawn -- the camera
        // would be inside its head -- and until a reflection could shade a hit from the hit's own
        // material, that also meant it could never appear in a window, because the only geometry a ray
        // can strike is geometry something submitted. It can be shaded now, so it is submitted now: the
        // player gets a reflection of themselves, and a shadow, without their own legs in shot.
        bool tracedOnly = !visible && ShownRig.Following;

        if ((!visible && !tracedOnly)
            || ShownRig.View is null
            || _member is not { } member
            || _group is not { } group)
        {
            return;
        }

        if (tracedOnly)
        {
            SubmitToTracedWorld(camera, member, group);
            return;
        }

        _device.SetProjection(projection);
        _device.SetCullMode(CullMode.None);
        _device.SetDepthState(DepthState.TestAndWrite);

        Matrix4f modelView = camera.CreateModelView(member.DrawnWhere, member.DrawnOrientation);

        _device.SetPoseInterpolation(member.PoseBlend, member.PreviousPoseBlend);

        // Matte, like every other body: cloth and skin do not shine. It keeps its ambient occlusion,
        // which is the one way it differs from a guard's.
        _device.SetMaterialOverride(new SurfaceMaterial(NoHistory: member.NoHistoryThisFrame, Matte: true));

        _owner.DrawSubsets(group, member, modelView);

        _device.SetMaterialOverride(SurfaceMaterial.Default);

        _device.ClearPoseInterpolation();
    }

    /// <summary>Draws the body, as it was posed this frame, into the silhouette highlight as one of a group.</summary>
    /// <param name="camera">The eye.</param>
    /// <param name="highlight">The group it is highlighted as.</param>
    /// <param name="ranges">A list to gather the body's index ranges in, reused.</param>
    public void DrawSilhouette(in Camera3D camera, SilhouetteGroup highlight, List<MeshDrawRange> ranges)
    {
        if (PoseForOverlay(camera, ranges, out SoldierMember? member, out Matrix4f modelView))
        {
            _device.DrawSilhouette(member.Mesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(ranges), modelView, highlight);
            _device.ClearPoseInterpolation();
        }
    }

    /// <summary>Hands the body, as it was posed this frame, to the picture as a race's ghost.</summary>
    /// <param name="camera">The eye.</param>
    /// <param name="look">How the ghost looks this frame.</param>
    /// <param name="ranges">A list to gather the body's index ranges in, reused.</param>
    public void DrawGhost(in Camera3D camera, in GhostLook look, List<MeshDrawRange> ranges)
    {
        if (PoseForOverlay(camera, ranges, out SoldierMember? member, out Matrix4f modelView))
        {
            _device.DrawGhost(member.Mesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(ranges), modelView, look);
            _device.ClearPoseInterpolation();
        }
    }

    // The body as it was posed this frame, for a pass laid over the picture: its index ranges gathered, its skin flushed, its
    // pose blend set on the device (the caller clears it after drawing) and its transform into view space. False with no body.
    private bool PoseForOverlay(in Camera3D camera, List<MeshDrawRange> ranges, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out SoldierMember? posed, out Matrix4f modelView)
    {
        ArgumentNullException.ThrowIfNull(ranges);
        posed = null;
        modelView = default;
        if (_member is not { HasFrameState: true } member || _group is not { } group)
        {
            return false;
        }

        ranges.Clear();
        foreach (MeshSubset subset in group.Geometry.Subsets)
        {
            if (subset.IndexCount > 0)
            {
                ranges.Add(new MeshDrawRange(subset.IndexOffset, subset.IndexCount));
            }
        }

        if (ranges.Count == 0)
        {
            return false;
        }

        SoldierSkinning.Flush(_device, member, group.Geometry, group.Body.Model);
        _device.SetPoseInterpolation(member.PoseBlend, member.PreviousPoseBlend);
        posed = member;
        modelView = camera.CreateModelView(member.DrawnWhere, member.DrawnOrientation);
        return true;
    }

    /// <summary>Puts the body into the traced world without drawing any of it.</summary>
    /// <param name="camera">The eye, for the same model-view the drawn path composes.</param>
    /// <param name="member">The body's frame state, which carries its posed mesh.</param>
    /// <param name="group">The body's geometry and the pack its textures come from.</param>
    /// <remarks>
    /// No device state is touched — no projection, no cull mode, no depth state, no pose interpolation —
    /// because none of it reaches a ray and every one of them would leak into whatever draws next. The
    /// pose does not need setting either: the vertex buffer this admits already holds the skinned result,
    /// written by <see cref="Reskin"/> on the animation tick rather than at the draw.
    /// </remarks>
    private void SubmitToTracedWorld(in Camera3D camera, Member member, Group group)
    {
        Matrix4f modelView = camera.CreateModelView(member.DrawnWhere, member.DrawnOrientation);

        int subsets = 0;
        int textured = 0;
        string first = "none";

        foreach (MeshSubset subset in group.Geometry.Subsets)
        {
            if (subset.IndexCount == 0)
            {
                continue;
            }

            TextureHandle diffuse = TextureHandle.None;
            if (subset.HasMaterial
                && group.Instance is { } instance
                && group.Pack is { } pack
                && pack.TryGetTextureName(instance, subset.MaterialSlot, out string texture))
            {
                diffuse = _owner.Textures.Get(texture);
                if (diffuse != TextureHandle.None)
                {
                    textured++;
                    if (first == "none")
                    {
                        first = texture;
                    }
                }
            }

            subsets++;
            // Reflections only: the camera stands inside this body, so to every other ray -- the GI's and
            // the shadows' -- it is an occluder wrapped around the eye, which darkened whatever wall the
            // player faced into a cloud that followed the view. A primitive hidden in game should not
            // affect indirect lighting unless it asks to.
            _device.SubmitTracedMesh(
                member.Mesh, subset.IndexOffset, subset.IndexCount, modelView, diffuse, firstPersonOnly: true);
        }

        // Once, and only for what a reflection needs to know. A body that reflects as a flat silhouette
        // has run out of texture somewhere along a chain that crosses three files, and this says whether
        // it got out of THIS one: no texture here and the ray has nothing to shade from whatever the
        // renderer does later. Named rather than counted, so the name can be checked against the pack.
        if (!_tracedReported)
        {
            _tracedReported = true;
            _logger.Information(
                SoldierRenderer.LogCategory,
                $"Player body in the traced world: {subsets} subset(s), {textured} with a texture "
                    + $"(first '{first}'); instance {(group.Instance is null ? "absent" : "present")}, "
                    + $"pack {(group.Pack is null ? "absent" : "present")}.");
        }
    }

    private bool _tracedReported;

    /// <summary>Frees the body's mesh and forgets it, as the level goes.</summary>
    internal void Release()
    {
        if (_group is { } group && group.Mesh.IsValid)
        {
            _device.DestroyMesh(group.Mesh);
        }

        if (_member is { } member && member.Mesh.IsValid)
        {
            _device.DestroyMesh(member.Mesh);
        }

        StopObserving(ShownRig);
        _entry = null;
        _group = null;
        _member = null;
        _hasTickState = false;
        _captureTick = -1;
    }
}
