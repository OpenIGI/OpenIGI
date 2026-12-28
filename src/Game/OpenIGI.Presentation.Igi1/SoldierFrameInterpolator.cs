using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Formats.World;
using OpenIGI.Game;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Physics;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Igi1;

/// <summary>
/// Places the soldiers between ticks: each body's placement captured on the simulation tick, and the
/// frame's drawn placement, pose blend and hand-held weapon resolved between the last two of those.
/// </summary>
/// <remarks>
/// <para>
/// The two records a tick captures are the whole interface between the 30 Hz simulation and however fast
/// the display runs. With smoothing off, the tick's own values pass through verbatim, so the vanilla
/// picture is identical rather than close.
/// </para>
/// </remarks>
/// <param name="groups">The groups the renderer draws; shared, not copied.</param>
/// <param name="sim">The soldiers' simulation.</param>
/// <param name="logger">Where cutscene diagnostics are reported.</param>
internal sealed class SoldierFrameInterpolator(List<SoldierGroup> groups, SoldierSimulation sim, IOpenIgiLogger logger)
{
    // The one staged actor whose placement is traced each second, named by soldier id in
    // OPENIGI_TRACE_CUTSCENE_ACTOR. Read once: the check runs for every soldier on every tick.
    private static readonly string? TracedCutsceneActor = Environment.GetEnvironmentVariable("OPENIGI_TRACE_CUTSCENE_ACTOR");

    private readonly List<SoldierGroup> _groups = groups;
    private readonly SoldierSimulation _sim = sim;
    private readonly IOpenIgiLogger _logger = logger;

    // The frame alpha BeginFrame resolved, kept for the player's body, which draws once per frame.
    private float _frameAlpha = 1f;
    private bool _frameSmooth;

    /// <summary>Gets how far this frame sits between the last two ticks, as <see cref="BeginFrame"/> resolved it.</summary>
    public float FrameAlpha => _frameAlpha;

    /// <summary>Gets whether this frame is drawn between ticks rather than at the last one.</summary>
    public bool FrameSmooth => _frameSmooth;

    /// <summary>Resolves every soldier's drawn state for the frame about to be drawn.</summary>
    /// <param name="tickFraction">How far the frame sits between the last two ticks.</param>
    /// <param name="smooth">Whether the frame is drawn between ticks rather than at the last one.</param>
    public void BeginFrame(float tickFraction, bool smooth)
    {
        float alpha = Math.Clamp(tickFraction, 0f, 1f);
        _frameAlpha = alpha;
        _frameSmooth = smooth;

        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                ResolveFrameState(member, alpha, smooth);
            }
        }
    }

    /// <summary>Computes one soldier's drawn placement, pose blend and motion for this frame.</summary>
    internal void ResolveFrameState(SoldierMember member, float alpha, bool smooth)
    {
        // A hit can arrive between ticks. The old stream still expects the clip's heading,
        // which the newly seeded pose already includes. Blend again after the first step.
        smooth = smooth && member.Ragdoll is not { IsLimp: true, Age: 0 };
        if (!member.HasTickState)
        {
            // Drawn before its first tick: stand exactly where the level put it.
            CaptureTickState(member);
        }

        (Vector3d where, Matrix3f orientation) = Displayed(member, alpha, smooth);
        member.PreviousDrawn = member.HasFrameState ? (member.DrawnWhere, member.DrawnOrientation) : null;
        member.DrawnWhere = where;
        member.DrawnOrientation = orientation;

        // A corpse is drawn about where it died, its pose carrying it from there; it is found by the culls where its root has gone.
        member.BoundsWhere = member.Ragdoll is { } corpse
            ? where + ((corpse.PositionOf(0) - corpse.Origin - corpse.RootAtSeed) / WorldScene.UnitsPerMetre)
            : where;

        // The pose half. Smoothing draws 1-alpha of the previous tick's skin; the blend that described
        // LAST frame's pose is kept so the geometry pass can reconstruct last frame's vertex from the
        // same two streams. When the streams flipped since the last frame the old blend no longer names
        // the right pair, and the previous stream itself — the whole of last tick's pose — is the
        // closest expressible stand-in; by then last frame's blend was nearly there anyway.
        member.PreviousPoseBlend = member.PoseFlippedSinceFrame ? 1f : member.PoseBlend;
        member.PoseBlend = smooth ? 1f - alpha : 0f;
        member.PoseFlippedSinceFrame = false;
        SoldierSkinning.ArcBetweenTicks(member, alpha, smooth);

        // A body's very first frame has no history anywhere on screen; say so rather than let the
        // resolve reproject into whatever stood there before.
        member.NoHistoryThisFrame = !member.HasFrameState;
        member.HasFrameState = true;

        // The held weapon rides the hand bone, interpolated the same way — rigid, so its previous
        // transform alone reprojects it exactly.
        if (member.Weapon is not null && member.HasHandState)
        {
            Vector3f hand;
            Matrix3f handRotation;
            if (smooth)
            {
                hand = member.PrevTickHandPosition + ((member.TickHandPosition - member.PrevTickHandPosition) * alpha);
                handRotation = Interpolation.InterpolateRotation(member.PrevTickHandRotation, member.TickHandRotation, alpha);
            }
            else
            {
                hand = member.TickHandPosition;
                handRotation = member.TickHandRotation;
            }

            // M . v, so the transpose of the row-vector Transform (see DrawWeapon's remarks).
            Vector3f turned = orientation.Transposed().Transform(hand);
            member.PreviousWeapon = member.HasWeaponFrameState
                ? (member.DrawnWeaponOrigin, member.DrawnWeaponRotation)
                : null;
            member.DrawnWeaponOrigin = new Vector3d(
                where.X + (turned.X / WorldScene.UnitsPerMetre),
                where.Y + (turned.Y / WorldScene.UnitsPerMetre),
                where.Z + (turned.Z / WorldScene.UnitsPerMetre));
            member.DrawnWeaponRotation = orientation * handRotation;
            member.HasWeaponFrameState = true;
        }
    }

    /// <summary>Records a soldier's drawn placement for this tick, keeping the tick before.</summary>
    internal void CaptureTickState(SoldierMember member)
    {
        SoldierPoseHistory history = member.Agent.History;
        (Vector3d where, Matrix3f orientation) = history.HasTick && member.Ragdoll is not { IsLimp: true, Age: 0 }
            ? (history.Position, history.Orientation)
            : TickPlacementOf(member);
        if (TracedCutsceneActor is { } traceActor
            && traceActor == member.Agent.View.Soldier.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)
            && _sim.TickCount % 30 == 0)
        {
            BoneClip? clip = member.Agent.View.Bones.SourceOf(0);
            _logger.Warning(SoldierRenderer.LogCategory + ".CutsceneActor",
                $"tick={_sim.TickCount} actor={traceActor} active={ConditionalContainerGate.IsTaskActive(member.Agent.View.Soldier)} "
                + $"scene={_sim.Cutscenes?.ActiveScene?.Id} staged={member.Agent.IsCutsceneActor} where={where} "
                + $"view={member.Agent.View.Position} clip={member.Agent.View.CurrentAnimation} time={clip?.Time} "
                + $"root={member.Agent.View.RootSample} delta={member.Agent.View.RootMotion()}");
        }
        float facing = SoldierSimulation.FacingOf(orientation);

        member.PrevTickWhere = member.HasTickState ? member.TickWhere : where;
        member.PrevTickFacing = member.HasTickState ? member.TickFacing : facing;
        member.TickWhere = where;
        member.TickFacing = facing;
        member.TickOrientation = orientation;

        // A gun let go of while alive -- a guard taken from behind -- lies on the floor as a pickup: his hand is drawn empty.
        if (member.Weapon is not null && _sim.HasLetGoOfGun(member.Agent.View))
        {
            member.Weapon = null;
        }

        if (member.Weapon is not null)
        {
            // The pose the BODY was drawn from, which for a corpse is the ragdoll's rather than the
            // rig's -- otherwise the weapon rides a hand that is no longer where the hand is drawn, and
            // hangs in the air over the body.
            BonePose pose = member.DrawnPose ?? member.Agent.View.UnrotatedPose();
            if (HumanAttachPoints.ThirdPersonWeapon < pose.BoneCount)
            {
                Vector3f hand = pose.Positions[HumanAttachPoints.ThirdPersonWeapon];
                Matrix3f rotation = pose.Rotations[HumanAttachPoints.ThirdPersonWeapon];

                // Once the weapon is a body of its own it stops riding the hand and starts being placed
                // by the solver, which is what lets it come to rest on the floor rather than through it.
                // It is written into the same pair the hand fills, so the draw path, the interpolation
                // and the motion vectors all carry on unchanged.
                if (member.Ragdoll is { HasAttachment: true } armed)
                {
                    hand = armed.AttachmentPosition;
                    rotation = armed.AttachmentRotation;
                }
                else if (member.Styled is { } styled
                    && SoldierRenderer.RunStyled(
                        _logger,
                        member,
                        "A mod's soldier body's TryGetHeldWeapon",
                        styled,
                        static body => (Held: body.TryGetHeldWeapon(out Vector3f at, out Matrix3f turn), at, turn),
                        out (bool Held, Vector3f Hand, Matrix3f Rotation) styledHeld)
                    && styledHeld.Held)
                {
                    // A mod's body holds the gun where its own hand is, and the muzzle flash and the rounds go from there. One
                    // that throws leaves the hand where the game's own model has it.
                    hand = styledHeld.Hand;
                    rotation = styledHeld.Rotation;
                }
                member.PrevTickHandPosition = member.HasHandState ? member.TickHandPosition : hand;
                member.PrevTickHandRotation = member.HasHandState ? member.TickHandRotation : rotation;
                member.TickHandPosition = hand;
                member.TickHandRotation = rotation;
                member.HasHandState = true;
            }
        }

        member.HasTickState = true;
    }

    internal (Vector3d Where, Matrix3f Orientation) TickPlacementOf(SoldierMember member) =>
        _sim.TickPlacementOf(member.Agent);

    /// <summary>Where a soldier is drawn between its last two ticks, and how it faces there.</summary>
    /// <param name="member">The soldier, its last two ticks recorded.</param>
    /// <param name="alpha">How far between them, 0 to 1.</param>
    /// <param name="smooth">Whether the picture blends the ticks at all; off, the tick's own values pass through.</param>
    /// <returns>The placement, in metres, and the orientation.</returns>
    /// <remarks>
    /// The rigid half of a frame: when nothing moved -- or smoothing is off -- the tick's own values pass through verbatim, so
    /// the vanilla picture is not merely close but identical. The player's rounds meet a body by the same formula, at the blend
    /// the tick's input says the player saw (<see cref="SoldierSimulation.ShotViewBlend"/>).
    /// </remarks>
    internal static (Vector3d Where, Matrix3f Orientation) Displayed(SoldierMember member, float alpha, bool smooth)
    {
        Vector3d where = smooth && member.PrevTickWhere != member.TickWhere
            ? Vector3d.Lerp(member.PrevTickWhere, member.TickWhere, alpha)
            : member.TickWhere;

        Matrix3f orientation = smooth
            ? FrameTurn(member.TickOrientation, member.PrevTickFacing, member.TickFacing, alpha)
            : member.TickOrientation;
        return (where, orientation);
    }

    internal static Matrix3f FrameTurn(Matrix3f current, float from, float to, float alpha) =>
        SoldierPoseHistory.Turn(current, from, to, alpha);

    /// <summary>The pose a body is skinned from this tick — its rig's, or its corpse's.</summary>
    /// <remarks>
    /// The single branch the whole feature costs the render path. A ragdoll's pose comes back out of
    /// <c>BonePose.Evaluate</c> like any other, so the skinner, the shaders and the previous-pose stream
    /// that feeds the temporal resolve are all untouched by it.
    /// </remarks>
    internal static BonePose PoseToDraw(SoldierMember member) =>
        member.Ragdoll?.Pose() ?? member.Agent.View.UnrotatedPose();

    /// <summary>Records where each body stands and faces this tick, once the poses are settled.</summary>
    public void CaptureTickStates()
    {
        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                CaptureTickState(member);
            }
        }
    }

}
