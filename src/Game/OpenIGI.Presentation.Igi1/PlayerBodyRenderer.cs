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

/// <summary>The player's own third-person body: Jones, the rig the first-person view never shows.</summary>
/// <remarks>
/// <para>
/// It is NOT a guard: it has no AI, is in none of the renderer's groups, and the soldier tick and draw loops never touch it.
/// It loads with the level (<see cref="Load"/>), stands invisibly until the player dies, then poses the death clip
/// (<see cref="Kill"/>) and is drawn (<see cref="Draw"/>) once the death camera has pulled back off the eye; the ladder,
/// the wires and the third-person camera draw it as well.
/// </para>
/// <para>
/// Its simulation -- the pose, the clip, where it stands -- is <see cref="SoldierSimulation"/>'s; this keeps what is drawn
/// of it, through the same group, re-skin and draw machinery a soldier's body uses on its owning <see cref="SoldierRenderer"/>.
/// </para>
/// </remarks>
/// <param name="owner">The renderer whose machinery the body is drawn with.</param>
/// <param name="device">The device the body is uploaded to and drawn with.</param>
/// <param name="sim">The soldiers' simulation, which holds the body's pose and placement.</param>
/// <param name="logger">Where load problems are reported.</param>
/// <param name="state">What the body is doing: <see langword="null"/> for the player's own, which the soldiers' code shares; a co-op partner's its own.</param>
internal sealed partial class PlayerBodyRenderer(
    SoldierRenderer owner, IGraphicsDevice device, SoldierSimulation sim, IOpenIgiLogger logger, SoldierPlayerBody? state = null)
{
    private readonly SoldierRenderer _owner = owner;
    private readonly IGraphicsDevice _device = device;
    private readonly SoldierSimulation _sim = sim;

    // What this body is doing: the simulation's own for the player, which the soldiers' code reads too; a co-op partner's its own.
    private readonly SoldierPlayerBody _state = state ?? sim.PlayerBodyState;
    private readonly IOpenIgiLogger _logger = logger;

    // The player's own third-person body -- Jones, the rig the first-person view never shows. It is NOT a
    // guard: it has no AI, is not in _groups, and the soldier tick and draw loops never touch it. It loads
    // with the level (LoadPlayerBody), stands invisibly until the player dies, then poses the death clip
    // (KillPlayerBody) and is drawn (DrawPlayerBody) once the death camera has pulled back off the eye.
    // Reuses the same BuildGroup / re-skin / draw machinery a soldier's body does. See HumanPlayerBody.
    // The player's own corpse, from death or a later blast. As with a soldier, the retail death
    // clip keeps running underneath and keeps moving the authoritative body, and this replaces only the
    // pose and the placement that are drawn.
    private RagdollBody? _ragdoll;
    private Group? _group;
    private Member? _member;
    private bool _active;

    private float _facing;

    /// <summary>Gets where the player's feet were last placed, in world units; none before the body is first placed.</summary>
    public Vector3d? FeetUnits { get; private set; }
    private Igi1HumanAi.GroundQuery? _ground;

    // The player body's own tick-state pair and frame bookkeeping -- the same smoothing a soldier's
    // Member carries, kept as fields because there is only ever one of it.
    private Vector3d _tickWhere;
    private Vector3d _prevTickWhere;
    private bool _hasTickState;
    private int _captureTick = -1;
    private int _skinTick = -1;

    /// <inheritdoc cref="ISoldierBodies.PlayerBodyFollowVisible"/>
    public bool FollowVisible { get; set; } = true;

    /// <inheritdoc cref="ISoldierPresenter.IsPlayerBodyActive"/>
    public bool IsActive => _active;

    /// <inheritdoc cref="ISoldierBodies.LoadPlayerBody"/>
    public bool Load(
        LoadedMission mission, string model, BoneAnimationSet animations, Vector3d position, float gamma)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(animations);
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);

        Release();

        HumanSoldierTask task = new()
        {
            Model = model,
            BoneHierarchy = animations.Skeleton.Id,
            StandAnimation = HumanPlayerBody.StandAnimation,
            Position = position,
            Gamma = gamma,
        };

        SoldierView view;
        try
        {
            view = new SoldierView(task, animations);
        }
        catch (ArgumentException ex)
        {
            _logger.Warning(SoldierRenderer.LogCategory, $"The player body could not be posed on skeleton {animations.Skeleton.Id}: {ex.Message}");
            return false;
        }

        if (!SoldierBodyModel.TryPose(mission, model, view, _logger, out SoldierBodyModel? body, out MeshGeometry? geometry, out Vertex3D[]? skin))
        {
            return false;
        }

        PlayerSkin? detail = _owner.LoadPlayerSkin(model, geometry);
        MeshGeometry drawing = detail?.Geometry ?? geometry;
        Vertex3D[] stand = detail?.Apply(skin) ?? skin;
        if (_owner.Meshes.BuildGroup(mission, new SoldierLoadedGroup(new SoldierModelGroup(body), model, view, drawing, stand)) is not { } group)
        {
            return false;
        }

        // The player's body is also a hit-test candidate for incoming AI rounds. Prime the same immutable
        // data as the mission soldiers so the first hostile hit cannot trigger a synchronous parse/build.
        try
        {
            _ = group.Body.CollisionMesh;
        }
        catch (PackFormatException ex)
        {
            _logger.Warning(SoldierRenderer.LogCategory, $"The player collision mesh was not usable: {ex.Message}");
        }

        if (GameplayCVars.Ragdoll.Value && group.Body.Model is not null)
        {
            _ = _sim.RagdollRigFor(animations, group.Body.Model);
        }

        MeshHandle own;
        try
        {
            own = _device.CreateAnimatedMesh(group.Geometry.Vertices, group.Geometry.Indices);
        }
        catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException or InvalidOperationException)
        {
            _logger.Warning(SoldierRenderer.LogCategory, $"The player body '{model}' did not upload: {ex.Message}");
            return false;
        }

        _state.View = view;
        _state.Model = group.Body;
        _group = group;
        _member = new Member(new SoldierAgent(view, default), own) { Detail = detail, SkinScratch = skin };
        _ground = _sim.MakeGroundQuery();
        _active = false;
        _hasTickState = false;
        _captureTick = -1;
        _skinTick = -1;
        _logger.Information(SoldierRenderer.LogCategory, $"Loaded the player's third-person body '{model}' on skeleton {animations.Skeleton.Id}.");
        return true;
    }

    /// <inheritdoc cref="ISoldierPresenter.KillPlayerBody"/>
    public void Kill(
        int deathAnimation,
        Vector3d feet,
        float gamma,
        int bone = -1,
        Vector3d travel = default,
        WeaponCategory category = WeaponCategory.Gun,
        Vector3d velocity = default)
    {
        if (_state.View is null)
        {
            return;
        }

        _facing = gamma;
        _state.SuppressRootHeight = false;
        _state.View.PlaceAt(feet, Matrix3f.FromEngineEulerAngles(0f, 0f, gamma));
        _active = true;

        // Seeded before the tick state is captured, so the very first capture is already the corpse's
        // own placement rather than the clip's -- a death is a cut and there is nothing to blend from.
        _ragdoll = _owner.SeedRagdoll(
            _state.View,
            new Vector3d(feet.X, feet.Y, feet.Z + _state.View.RootSample.Z),
            _state.View.Orientation,
            bone,
            travel,
            category,
            velocity,
            _group?.Body.Model,
            weapon: null);
        _state.View.Kill(deathAnimation);

        // A death is a cut, not a movement: the body appears where the player fell, and nothing on
        // screen is its history. Snap the interpolation pair and start the frame bookkeeping over.
        CaptureTickState(snap: true);
        if (_member is { } fresh)
        {
            fresh.HasFrameState = false;
            fresh.HasTickState = false;
        }

        // The fall clip has to resolve in the player's set, or Kill silently keeps the idle and the body
        // never falls; reported once so a wrong id is visible rather than a body that just stands there.
        if (_state.View.CurrentAnimation != deathAnimation)
        {
            _logger.Warning(
                SoldierRenderer.LogCategory,
                $"The player's death clip {deathAnimation} is not in its set; the body keeps clip "
                    + $"{_state.View.CurrentAnimation} and will not fall.");
        }
    }

    internal void Blast(Vector3d source, double reach, double force)
    {
        if (!_active || _state.View is not { IsDead: true } view || _group?.Body.Model is not { } model)
        {
            return;
        }

        Vector3d centre = _ragdoll?.Centre ?? Placement().Where * WorldScene.UnitsPerMetre;
        Vector3d impulse = RagdollImpulse.BlastMomentum(centre - source, reach, force);
        if (impulse == Vector3d.Zero)
        {
            return;
        }

        if (_ragdoll is null)
        {
            _ragdoll = _owner.CreateLimp(view, centre, view.Orientation, model);
            if (_ragdoll is null)
            {
                return;
            }

            // Start the next tick's blend in the rig's frame, with the heading baked in.
            Reskin(view, model);
            CaptureTickState(snap: true);
        }

        _ragdoll.AddWholeBodyImpulse(impulse);
    }

    /// <summary>Stands the fallen body up again, as a co-op player is brought back: no corpse, no ragdoll.</summary>
    public void Revive()
    {
        if (_state.View is not { } view)
        {
            return;
        }

        _ragdoll = null;
        _active = false;
        view.Respawn();
        CaptureTickState(snap: true);
    }

    /// <inheritdoc cref="ISoldierPresenter.TickPlayerBody"/>
    public void Tick()
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        if (!_active
            || _state.View is null
            || _member is null
            || _group?.Body.Model is not { } model)
        {
            return;
        }

        _state.View.Tick();

        // The knock-back. A dying body is thrown -- the fall clip's own root-motion track carries it back
        // and down, and the retail mover consumes exactly that (0x4109A0 samples the body clip's root delta
        // through sub_4D2FB0 and moves the human by it, until 0x40E620 sees the body grounded and stops it).
        // Advancing the clip WITHOUT moving the body left it crumpling on the spot instead of being thrown,
        // which is the missing "knocked to the ground" feel. This is the corpse move a soldier already gets
        // (Igi1HumanAi.TickDeadBody): the horizontal root motion, rotated by the facing, plus a ground snap.
        Vector3f rootMotion = _state.View.RootMotion();
        Vector3d world = SoldierDeathFall.RotateAboutZ(
            new Vector3d(rootMotion.X, rootMotion.Y, rootMotion.Z), _facing);

        double px = _state.View.Position.X + world.X;
        double py = _state.View.Position.Y + world.Y;
        double pz = SoldierDeathFall.SettleOnGround(
            _ground, px, py, _state.View.Position.Z + world.Z, _state.View.Position.Z, SoldierSimulation.ProbeAboveInUnits);

        _state.View.PlaceAt(new Vector3d(px, py, pz), _state.View.Orientation);

        // The corpse, when there is one. It is stepped after the retail move above rather than instead
        // of it: that move is what the rest of the game believes, and only the drawing changes here.
        if (_ragdoll is { } playerCorpse)
        {
            double muscle = SoldierFrameInterpolator.MuscleTicks();
            playerCorpse.Step(
                _sim.RagdollWorldForCorpses(),
                GameplayCVars.RagdollSubsteps.Value,
                GameplayCVars.RagdollGravity.Value,
                GameplayCVars.RagdollMuscleClip.Value && playerCorpse.Age < muscle && _state.View is { } dying
                    ? dying.UnrotatedPose()
                    : null,
                muscle);
            if (!playerCorpse.IsValid)
            {
                _ragdoll = null;
                _logger.Warning(SoldierRenderer.LogCategory, "The player's ragdoll left the level; falling back to the death clip.");
            }
        }

        Reskin(_state.View, model);
        CaptureTickState(snap: false);
    }

    /// <inheritdoc cref="ISoldierBodies.StandPlayerBodyAt"/>
    public void StandAt(Vector3d feetUnits, float facing)
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        FeetUnits = feetUnits;
        if (_state.View is not { } view)
        {
            return;
        }

        bool appearing = !_state.Shown;
        _facing = facing;
        _state.SuppressRootHeight = false;
        view.PlaceAt(feetUnits, Matrix3f.FromEngineEulerAngles(0f, 0f, facing));

        // Its own stand clip, advanced so the body breathes rather than being a statue -- and re-skinned
        // at most once per simulation tick, which is the same rate the climbing path uploads at and the
        // rate the previous-pose stream expects.
        //
        // ON THE FRAME IT APPEARS THE SKIN IS NOT OPTIONAL. The mesh was uploaded from the model's REST
        // geometry and holds no pose until something puts one in it, so if the per-tick guard happened to
        // skip that first frame the body was drawn once from its rest pose -- which is a rig splayed
        // across the world and, from the camera, a flash over the whole screen. The visibility flag is
        // therefore only raised AFTER a successful skin: until the body has a pose it is not drawn.
        bool posed = !appearing;
        if ((appearing || _skinTick != _sim.TickCount) && _group?.Body.Model is { } model)
        {
            _sim.TickBody(view, standing: true, feetUnits);
            Reskin(view, model);
            posed = true;
        }

        if (!posed)
        {
            return;
        }

        _state.Shown = true;

        // Appearing is a cut: nothing on screen is this body's history, so neither the interpolation pair
        // nor the temporal history may bridge from wherever it last stood.
        CaptureTickState(snap: appearing);
        if (appearing && _member is { } fresh)
        {
            fresh.HasFrameState = false;
        }
    }

    /// <inheritdoc cref="ISoldierPresenter.FollowPlayerBody"/>
    public void Follow(Vector3d feetUnits, float facing, int animation, bool loops, in PlayerBodyPose pose)
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        FeetUnits = feetUnits;
        if (_state.View is not { } view)
        {
            return;
        }

        // Taken back from a clip it was posed in a tick ago, it eases into walking from there rather than appearing afresh.
        float handBack = _state.TakeHandBack();
        bool easedBack = handBack > 0f && !_state.Following && _skinTick >= _sim.TickCount - 1;
        bool appearing = !_state.Following && !easedBack;
        _facing = facing;
        _state.SuppressRootHeight = false;

        if (animation != HumanLocomotionStates.NoAnimation)
        {
            // A no-op when the state has not changed, so holding a direction does not restart the walk
            // every tick — the same contract the player's own animator keeps.
            view.PlayStateAnimation(animation, loops, easedBack ? handBack : 0f);
        }

        // The torso, on bone 1. A new request is a new clip even when it names the one already playing,
        // because a second shot has to restart the fire animation -- so the SEQUENCE decides, not the id.
        if (pose.UpperBodySequence != _state.UpperBodySequence)
        {
            _state.UpperBodySequence = pose.UpperBodySequence;
            if (pose.UpperBodyAnimation < 0)
            {
                view.StopUpperBodyAnimation();
            }
            else
            {
                view.PlayUpperBodyAnimation(
                    pose.UpperBodyAnimation, pose.UpperBodyLoops, pose.UpperBodyBlendSeconds, restart: true);
            }
        }

        view.LookAlong(pose.AimPitch);
        view.LeanAlong(pose.LeanRoll, pose.Aim);
        view.PlaceAt(feetUnits, Matrix3f.FromEngineEulerAngles(0f, 0f, facing));

        // The mesh is uploaded from the model's REST geometry and holds no pose until something puts one
        // in it, so the first skin is not optional: without it the body's very first drawn frame is a rig
        // splayed across the world. Once per simulation tick after that.
        bool posed = !appearing;
        if ((appearing || _skinTick != _sim.TickCount) && _group?.Body.Model is { } model)
        {
            _sim.TickBody(view, pose.Grounded, feetUnits);
            Reskin(view, model);
            posed = true;
        }

        if (!posed)
        {
            return;
        }

        _state.Following = true;
        CaptureTickState(snap: appearing);
        if (appearing && _member is { } fresh)
        {
            fresh.HasFrameState = false;
        }
    }

    /// <inheritdoc cref="ISoldierBodies.PlayerBodyHandAttachment"/>
    public BoneAttachment? HandAttachment()
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        // A fallen body holds nothing. Its hand is the corpse's from then on, and the clip's hand asked for here is
        // not where that is drawn: a gun hung off it stayed in the air over the body until it was stood up again.
        if (_active || !_state.Following || _state.View is not { } view || _member is not { } member)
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
    public int CurrentAnimation => _state.Climbing ? _state.View?.CurrentAnimation ?? -1 : -1;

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
        if (_state.View is not { } view || (!_state.Following && !_state.Climbing))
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
        if (_state.View is not { } view || (!_state.Following && !_state.Climbing))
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

    /// <inheritdoc cref="ISoldierPresenter.AdvancePlayerLadderAnimation"/>
    public void AdvanceLadderAnimation(
        float facing,
        out Vector3d rootDelta,
        out float? rungEventTime,
        out bool ended)
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        rootDelta = default;
        rungEventTime = null;
        ended = false;
        if (_state.View is not { } view || _group?.Body.Model is not { } model)
        {
            return;
        }

        _state.Climbing = true;
        _facing = facing;
        view.Tick();

        Vector3f rm = view.RootMotion();
        rootDelta = SoldierDeathFall.RotateAboutZ(new Vector3d(rm.X, rm.Y, rm.Z), facing);
        rungEventTime = view.LadderBoundaryTime;
        ended = view.ClipEndedThisTick;
        Reskin(view, model);

        // The caller places the body with the delta straight after; the placement call captures the
        // tick state, so nothing is recorded here off a stale position.
    }

    /// <summary>
    /// Poses a co-op partner exactly where the server's body is in a whole-body clip -- a ladder's, a computer's, a lock's,
    /// a vault's -- its clip held at a time.
    /// </summary>
    /// <param name="animation">The clip.</param>
    /// <param name="time">Where it is in the clip.</param>
    /// <param name="feet">The partner's feet, in world units.</param>
    /// <param name="facing">The clip's facing.</param>
    /// <remarks>
    /// Started as the player's own body starts the same clip: a ladder's with its root height in the feet, an interaction's
    /// with the root height the clip's kind keeps (<see cref="PlayerCamera.KeepsRootHeight"/>). Posed through the ladder's
    /// path, a computer or lock clip lost its root height and knelt a metre under the floor. And no gun is drawn in the hand,
    /// as none is in the player's own.
    /// </remarks>
    public void PoseClip(int animation, float time, Vector3d feet, float facing)
    {
        if (_state.View is not { } view)
        {
            return;
        }

        _state.HideFollowing();
        if (!_state.Climbing || view.CurrentAnimation != animation)
        {
            if (PlayerCamera.IsLadderAnimation(animation))
            {
                StartLadderAnimation(animation, loops: animation != PlayerCamera.LadderTopAnimation);
            }
            else
            {
                StartInteractionAnimation(animation, loops: false);
            }
        }

        view.HoldLadderClip(time);
        AdvanceLadderAnimation(facing, out _, out _, out _);
        PlaceClimbing(feet, facing);
    }

    /// <summary>Lets go of a climb, as a co-op partner steps off its ladder.</summary>
    public void StopClimbing()
    {
        if (_state.Climbing)
        {
            _state.HideClimbing();
        }
    }

    /// <inheritdoc cref="ISoldierPresenter.PlacePlayerBodyClimbing"/>
    public void PlaceClimbing(Vector3d taskPosition, float facing)
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        if (_state.View is not { } view)
        {
            return;
        }

        _state.Climbing = true;
        _facing = facing;
        view.PlaceAt(taskPosition, Matrix3f.FromEngineEulerAngles(0f, 0f, facing));

        // A newly paused rung must upload its held pose into both interpolation streams. Reskin's
        // pose latch permits that one duplicate upload, then suppresses further skinning until the pose moves.
        // AdvanceLadderAnimation already uploads each genuinely moving tick.
        if (_skinTick != _sim.TickCount && _group?.Body.Model is { } model)
        {
            Reskin(view, model);
        }

        CaptureTickState(snap: false);
    }

    // Re-poses the player body's animated mesh in place. Shared by the death fall and the ladder climb.
    private void Reskin(SoldierView view, MefModel model)
    {
        if (_member is not { } member || _group is null || !member.Mesh.IsValid)
        {
            return;
        }

        // A tick's pose is put straight on the mesh, so a frame's pose still queued from before it is stale.
        SoldierSkinning.ForgetQueued(member);
        BonePose pose = _ragdoll is { } corpse ? corpse.Pose() : view.UnrotatedPose();
        member.DrawnPose = pose;
        if (!member.PoseUploads.ShouldUpload(pose))
        {
            SoldierSkinning.NoteTick(member, moved: false);
            _skinTick = _sim.TickCount;
            return;
        }

        if (!SoldierSkinning.Upload(_device, member, _group.Geometry, model, pose))
        {
            return;
        }

        member.PreviousSkinnedPose = member.SkinnedPose ?? pose;
        member.SkinnedPose = pose;
        SoldierSkinning.NoteTick(member, moved: true);
        _skinTick = _sim.TickCount;
    }

    /// <summary>Where the player's body is drawn, in metres, and which way it is turned.</summary>
    /// <remarks>
    /// <para>
    /// A body is normally shifted by its clip's root height (<c>Human+1300</c>), which for a fall, stand
    /// or wire interaction is part of the authored placement. A ladder position is different: IGI1 writes
    /// the human task root itself (bottom + 3915.776 vertically), and clip 168's lowest foot is authored
    /// at −4128.768. Those values put the foot at ground height already, so adding a pose-derived pelvis
    /// lift there duplicates the mount offset and starts Jones a body-height above the first rung.
    /// </para>
    /// <para>
    /// A simulated corpse answers with its own frozen origin and no turn at all: its pose is already in
    /// world space relative to that origin, with the heading folded into the root bone's rotation.
    /// </para>
    /// </remarks>
    /// <summary>Where the player's body model is drawn, in engine units: retail's <c>Human+32</c>, for scenario runs.</summary>
    internal Vector3d DrawnOriginForTesting => Placement().Where * WorldScene.UnitsPerMetre;

    private (Vector3d Where, Matrix3f Orientation) Placement()
    {
        if (_ragdoll is { } corpse)
        {
            return (corpse.Origin / WorldScene.UnitsPerMetre, Matrix3f.Identity);
        }

        if (_state.View is not { } view)
        {
            return (default, Matrix3f.Identity);
        }

        double lift = _state.SuppressRootHeight ? 0.0 : view.RootSample.Z;
        return (
            new Vector3d(
                view.Position.X / WorldScene.UnitsPerMetre,
                view.Position.Y / WorldScene.UnitsPerMetre,
                (view.Position.Z + lift) / WorldScene.UnitsPerMetre),
            view.Orientation);
    }

    /// <summary>Records where the player's body stands this tick, keeping the tick before.</summary>
    /// <param name="snap">
    /// Whether this placement is a discontinuity — a death, a ladder mount — after which the pair
    /// must not be interpolated across.
    /// </param>
    private void CaptureTickState(bool snap)
    {
        if (_state.View is not { } view)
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
        if (_state.Following
            && _member is { } member
            && HumanAttachPoints.ThirdPersonWeapon < view.UnrotatedPose().BoneCount)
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
    private bool Smoothed => _owner.FrameSmooth && !HoldsStill && _ragdoll is not { IsLimp: true, Age: 0 };

    internal void ResolveFrameState()
    {
        if (_state.View is null || _member is not { } member)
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

        bool visible = _active
            || _state.Climbing
            || _state.Shown
            || (_state.Following && FollowVisible);

        // Drawn for nobody, but THERE for a ray. In first person the body is not drawn -- the camera
        // would be inside its head -- and until a reflection could shade a hit from the hit's own
        // material, that also meant it could never appear in a window, because the only geometry a ray
        // can strike is geometry something submitted. It can be shaded now, so it is submitted now: the
        // player gets a reflection of themselves, and a shadow, without their own legs in shot.
        bool tracedOnly = !visible && _state.Following;

        if ((!visible && !tracedOnly)
            || _state.View is null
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

        _state.View = null;
        _state.Model = null;
        _group = null;
        _member = null;
        _ragdoll = null;
        _active = false;
        _state.Climbing = false;
        _state.Shown = false;
        _state.Following = false;
        _state.UpperBodySequence = -1;
        _state.RootHeightAtStart = 0.0;
        _hasTickState = false;
        _captureTick = -1;
        _skinTick = -1;
    }
}
