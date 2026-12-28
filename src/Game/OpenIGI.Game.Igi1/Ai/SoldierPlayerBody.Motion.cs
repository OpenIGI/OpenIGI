using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Formats.World;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>Poses the player's rig on the fixed tick, including clips whose root motion drives gameplay.</summary>
internal sealed partial class SoldierPlayerBody(SoldierSimulation simulation, Func<int>? previewTick = null) : ILadderBody
{
    private readonly SoldierSimulation _sim = simulation;
    private readonly IOpenIgiLogger _logger = simulation.Logger;
    private Igi1HumanAi.GroundQuery? _ground;
    private float _facing;
    private int _poseTick = -1;
    private int PoseClock => previewTick?.Invoke() ?? _sim.TickCount;
    private bool _active;
    private RagdollBody? _ragdoll;

    internal LoadedMission? Mission { get; private set; }
    internal SoldierLoadedGroup? Loaded { get; private set; }
    internal Vector3d? FeetUnits { get; private set; }
    internal bool IsActive => _active;
    internal RagdollBody? Ragdoll => _ragdoll;

    // Observers update their own interpolation history. Neither a device nor a successful upload is needed to move.
    internal event Action<SoldierView, MefModel>? PoseChanged;
    internal event Action<bool>? Placed;
    internal event Action? TraversalReset;

    private void PublishPose(SoldierView view, MefModel model)
    {
        _poseTick = PoseClock;
        PoseChanged?.Invoke(view, model);
    }

    private void Place(bool snap) => Placed?.Invoke(snap);

    private void ResetTraversalHistory()
    {
        _poseTick = -1;
        TraversalReset?.Invoke();
    }

    internal void Release()
    {
        View = null;
        Model = null;
        Mission = null;
        Loaded = null;
        FeetUnits = null;
        _ragdoll = null;
        _ground = null;
        _active = false;
        Climbing = false;
        Shown = false;
        Following = false;
        UpperBodySequence = -1;
        RootHeightAtStart = 0.0;
        HandBackSeconds = 0f;
        SuppressRootHeight = false;
        _poseTick = -1;
    }

    public bool Load(
        LoadedMission mission, string model, BoneAnimationSet animations, Vector3d position, float gamma)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(animations);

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
            _logger.Warning(SoldierContext.LogCategory, $"The player body could not be posed on skeleton {animations.Skeleton.Id}: {ex.Message}");
            return false;
        }

        if (!SoldierBodyModel.TryPose(mission, model, view, _logger, out SoldierBodyModel? body, out MeshGeometry? geometry, out Vertex3D[]? skin))
        {
            return false;
        }

        // Warm the collision mesh here so the first hostile round does not have to parse it.
        try
        {
            _ = body.CollisionMesh;
        }
        catch (PackFormatException ex)
        {
            _logger.Warning(SoldierContext.LogCategory, $"The player collision mesh was not usable: {ex.Message}");
        }

        if (Igi1GameplayCVars.Ragdoll.Value && body.Model is not null)
        {
            _ = _sim.RagdollRigFor(animations, body.Model);
        }

        View = view;
        Model = body;
        Mission = mission;
        Loaded = new SoldierLoadedGroup(new SoldierModelGroup(body), model, view, geometry, skin);
        _ground = _sim.MakeGroundQuery();
        return true;
    }

    public void Kill(
        int deathAnimation,
        Vector3d feet,
        float gamma,
        int bone = -1,
        Vector3d travel = default,
        WeaponCategory category = WeaponCategory.Gun,
        Vector3d velocity = default)
    {
        if (View is null)
        {
            return;
        }

        _facing = gamma;
        SuppressRootHeight = false;
        View.PlaceAt(feet, Matrix3f.FromEngineEulerAngles(0f, 0f, gamma));
        _active = true;

        // Seeded before the tick state is captured, so the very first capture is already the corpse's
        // own placement rather than the clip's -- a death is a cut and there is nothing to blend from.
        _ragdoll = _sim.SeedRagdoll(
            View,
            new Vector3d(feet.X, feet.Y, feet.Z + View.RootSample.Z),
            View.Orientation,
            bone,
            travel,
            category,
            velocity,
            Model?.Model);
        View.Kill(deathAnimation);

        // A death is a cut, not a movement: the body appears where the player fell, and nothing on
        // screen is its history. Snap the interpolation pair and start the frame bookkeeping over.
        Place(snap: true);

        // The fall clip has to resolve in the player's set, or Kill silently keeps the idle and the body
        // never falls; reported once so a wrong id is visible rather than a body that just stands there.
        if (View.CurrentAnimation != deathAnimation)
        {
            _logger.Warning(
                SoldierContext.LogCategory,
                $"The player's death clip {deathAnimation} is not in its set; the body keeps clip "
                    + $"{View.CurrentAnimation} and will not fall.");
        }
    }

    internal void Blast(Vector3d source, double reach, double force)
    {
        if (!_active || View is not { IsDead: true } view || Model?.Model is not { } model)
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
            _ragdoll = _sim.CreateLimp(view, centre, view.Orientation, model);
            if (_ragdoll is null)
            {
                return;
            }

            // Start the next tick's blend in the rig's frame, with the heading baked in.
            PublishPose(view, model);
            Place(snap: true);
        }

        _ragdoll.AddWholeBodyImpulse(impulse);
    }

    /// <summary>Stands the fallen body up again, as a co-op player is brought back: no corpse, no ragdoll.</summary>
    public void Revive()
    {
        if (View is not { } view)
        {
            return;
        }

        _ragdoll = null;
        _active = false;
        view.Respawn();
        Place(snap: true);
    }

    public void Tick()
    {
        if (!_active
            || View is null
            || Model?.Model is not { } model)
        {
            return;
        }

        View.Tick();

        // The knock-back. A dying body is thrown -- the fall clip's own root-motion track carries it back
        // and down, and the retail mover consumes exactly that (0x4109A0 samples the body clip's root delta
        // through sub_4D2FB0 and moves the human by it, until 0x40E620 sees the body grounded and stops it).
        // Advancing the clip WITHOUT moving the body left it crumpling on the spot instead of being thrown,
        // which is the missing "knocked to the ground" feel. This is the corpse move a soldier already gets
        // (Igi1HumanAi.TickDeadBody): the horizontal root motion, rotated by the facing, plus a ground snap.
        Vector3f rootMotion = View.RootMotion();
        Vector3d world = SoldierDeathFall.RotateAboutZ(
            new Vector3d(rootMotion.X, rootMotion.Y, rootMotion.Z), _facing);

        double px = View.Position.X + world.X;
        double py = View.Position.Y + world.Y;
        double pz = SoldierDeathFall.SettleOnGround(
            _ground, px, py, View.Position.Z + world.Z, View.Position.Z, SoldierSimulation.ProbeAboveInUnits);

        View.PlaceAt(new Vector3d(px, py, pz), View.Orientation);

        // The corpse, when there is one. It is stepped after the retail move above rather than instead
        // of it: that move is what the rest of the game believes, and only the drawing changes here.
        if (_ragdoll is { } playerCorpse)
        {
            double muscle = SoldierSimulation.MuscleTicks();
            playerCorpse.Step(
                _sim.RagdollWorldForCorpses(),
                Igi1GameplayCVars.RagdollSubsteps.Value,
                Igi1GameplayCVars.RagdollGravity.Value,
                Igi1GameplayCVars.RagdollMuscleClip.Value && playerCorpse.Age < muscle && View is { } dying
                    ? dying.UnrotatedPose()
                    : null,
                muscle);
            if (!playerCorpse.IsValid)
            {
                _ragdoll = null;
                _logger.Warning(SoldierContext.LogCategory, "The player's ragdoll left the level; falling back to the death clip.");
            }
        }

        PublishPose(View, model);
        Place(snap: false);
    }

    public void StandAt(Vector3d feetUnits, float facing)
    {
        FeetUnits = feetUnits;
        if (View is not { } view)
        {
            return;
        }

        bool appearing = !Shown;
        _facing = facing;
        SuppressRootHeight = false;
        view.PlaceAt(feetUnits, Matrix3f.FromEngineEulerAngles(0f, 0f, facing));

        if (!PoseStanding(view, true, feetUnits, appearing))
        {
            return;
        }

        Shown = true;
        Place(snap: appearing);
    }

    public void Follow(Vector3d feetUnits, float facing, int animation, bool loops, in PlayerBodyPose pose)
    {
        FeetUnits = feetUnits;
        if (View is not { } view)
        {
            return;
        }

        // Taken back from a clip it was posed in a tick ago, it eases into walking from there rather than appearing afresh.
        float handBack = TakeHandBack();
        bool easedBack = handBack > 0f && !Following && _poseTick >= PoseClock - 1;
        bool appearing = !Following && !easedBack;
        _facing = facing;
        SuppressRootHeight = false;

        if (animation != HumanLocomotionStates.NoAnimation)
        {
            // A no-op when the state has not changed, so holding a direction does not restart the walk
            // every tick — the same contract the player's own animator keeps.
            view.PlayStateAnimation(animation, loops, easedBack ? handBack : 0f);
        }

        // The torso, on bone 1. A new request is a new clip even when it names the one already playing,
        // because a second shot has to restart the fire animation -- so the SEQUENCE decides, not the id.
        if (pose.UpperBodySequence != UpperBodySequence)
        {
            UpperBodySequence = pose.UpperBodySequence;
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

        if (!PoseStanding(view, pose.Grounded, feetUnits, appearing))
        {
            return;
        }

        Following = true;
        Place(snap: appearing);
    }

    private bool PoseStanding(SoldierView view, bool grounded, Vector3d feet, bool appearing)
    {
        if (Model?.Model is not { } model)
        {
            return false;
        }

        if (appearing || _poseTick != PoseClock)
        {
            _sim.TickBody(view, grounded, feet);
            PublishPose(view, model);
        }

        return true;
    }

    public void StartLadderAnimation(
        int animation,
        bool loops,
        bool backwards = false,
        bool paused = false)
    {
        if (View is not { } view)
        {
            return;
        }

        StartTraversalAnimation(
            view, animation, loops, backwards, paused, suppressRootHeight: true);

        // Mounting is a cut: the body appears on the rungs, so neither the interpolation pair nor the
        // temporal history may bridge from wherever it stood before.
        ResetTraversalHistory();
    }

    /// <remarks>
    /// <para>
    /// The exact-motion clips -- the fence's 171 and the wires' 172 and 173 -- are drawn like a ladder's: their task
    /// position IS the Human's origin, which the root motion carries step by step (Z included), so the root height is
    /// already in the position. Drawing it again put the vault 0.96 m in the air, and hung a level wire's rider with
    /// both wrists a metre over the cable. Without it, the posed wrists of 172 under the 2150.4 hang and of 173 under
    /// the 3686.4 one both sit within 0.08 m of the cable.
    /// </para>
    /// <para>
    /// The computer, cabinet, door and charge clips are the walk's kind: the task position is the feet, and the root
    /// height lifts the body onto them.
    /// </para>
    /// </remarks>
    public void StartInteractionAnimation(int animation, bool loops, float blendSeconds = 0f)
    {
        if (View is not { } view)
        {
            return;
        }

        // Eased in only from a body on screen and posed this tick or the last: one that was not has nothing true to ease from.
        bool eased = blendSeconds > 0f && (Following || Climbing) && _poseTick >= PoseClock - 1;
        // A continuous take changes clip IDs at the phase boundaries. Keep the two
        // interpolation samples even though no cross-fade is needed there.
        bool continuous = Climbing && (CloseCombatChoreography.ContinuesTake(view.CurrentAnimation, animation)
            || InteractionClips.ContinuesSearch(view.CurrentAnimation, animation));
        StartTraversalAnimation(
            view,
            animation,
            loops,
            backwards: false,
            paused: false,
            suppressRootHeight: !PlayerCamera.KeepsRootHeight(animation),
            blendSeconds: eased ? blendSeconds : 0f);
        if (!eased && !continuous)
        {
            ResetTraversalHistory();
        }
    }

    void ILadderBody.StartLadderClip(int animation, bool loops, bool backwards) =>
        StartLadderAnimation(animation, loops, backwards);

    void ILadderBody.StartInteractionClip(int animation, bool loops, float blendSeconds) =>
        StartInteractionAnimation(animation, loops, blendSeconds);

    void ILadderBody.SetInteractionProgress(float progress) => View?.SetInteractionProgress(progress);

    void ILadderBody.SetLadderPlaybackDirection(int direction) => View?.SetLadderPlaybackDirection(direction);

    bool ILadderBody.CrossedEvent(int eventId) => View?.CrossedEvent(eventId) == true;

    void ILadderBody.AdvanceLadderClip(float facing, out Vector3d rootDelta, out float? eventTime, out bool ended) =>
        AdvanceLadderAnimation(facing, out rootDelta, out eventTime, out ended);

    public void AdvanceLadderAnimation(
        float facing,
        out Vector3d rootDelta,
        out float? rungEventTime,
        out bool ended)
    {
        rootDelta = default;
        rungEventTime = null;
        ended = false;
        if (View is not { } view || Model?.Model is not { } model)
        {
            return;
        }

        Climbing = true;
        _facing = facing;
        view.AdvanceLadderClip(facing, out rootDelta, out rungEventTime, out ended);
        PublishPose(view, model);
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
        if (View is not { } view)
        {
            return;
        }

        HideFollowing();
        if (!Climbing || view.CurrentAnimation != animation)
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
        if (Climbing)
        {
            HideClimbing();
        }
    }

    public void PlaceClimbing(Vector3d taskPosition, float facing)
    {
        if (View is not { } view)
        {
            return;
        }

        Climbing = true;
        _facing = facing;
        view.PlaceAt(taskPosition, Matrix3f.FromEngineEulerAngles(0f, 0f, facing));

        if (_poseTick != PoseClock && Model?.Model is { } model)
        {
            PublishPose(view, model);
        }

        Place(snap: false);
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
    internal (Vector3d Where, Matrix3f Orientation) Placement()
    {
        if (_ragdoll is { } corpse)
        {
            return (corpse.Origin / WorldScene.UnitsPerMetre, Matrix3f.Identity);
        }

        if (View is not { } view)
        {
            return (default, Matrix3f.Identity);
        }

        double lift = SuppressRootHeight ? 0.0 : view.RootSample.Z;
        return (
            new Vector3d(
                view.Position.X / WorldScene.UnitsPerMetre,
                view.Position.Y / WorldScene.UnitsPerMetre,
                (view.Position.Z + lift) / WorldScene.UnitsPerMetre),
            view.Orientation);
    }
}
