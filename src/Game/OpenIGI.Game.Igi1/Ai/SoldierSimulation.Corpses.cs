using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Formats.World;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Physics;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

public sealed partial class SoldierSimulation
{
    internal event Action<SoldierAgent>? BodyWentLimp;

    private void OnBodyFell(SoldierFall fall)
    {
        if (_context.FindAgent(fall.View) is { } member)
        {
            // A body killed or put out in someone's hands is a body whatever the setting, let down rather than thrown: it goes on
            // from the hands' hold, its muscles holding that pose as their tone goes, and the drag that may follow pulls it.
            bool held = fall.Held != HeldFall.None;
            member.Ragdoll = SeedRagdoll(
                fall.View,
                fall.Origin,
                fall.Heading ?? fall.View.Orientation,
                fall.Bone,
                held ? Vector3d.Zero : fall.Travel,
                fall.Category,
                fall.Velocity,
                FindModel(fall.View),
                fall.Struck,
                always: held,
                livingPose: fall.LivingPose);
            member.Ragdoll?.RememberStandingFloor(RagdollWorldForCorpses(), fall.View.Position);
            if (held)
            {
                member.Ragdoll?.HoldOwnPose(fall.Held == HeldFall.KnockedOut ? RagdollBody.KnockedOutMuscle : 1.0);
            }
        }

        BodyFell?.Invoke(fall);
    }

    /// <summary>Steps every soldier's corpse one tick, dropping any whose solver has gone wrong.</summary>
    /// <remarks>
    /// With ragdoll deaths off, close combat, dragging, shots and blasts can still start physics.
    /// </remarks>
    private void StepRagdolls()
    {
        RagdollWorld corpses = RagdollWorldForCorpses();
        int substeps = Igi1GameplayCVars.RagdollSubsteps.Value;
        double fall = Igi1GameplayCVars.RagdollGravity.Value;
        double muscle = MuscleTicks();
        bool followClip = Igi1GameplayCVars.RagdollMuscleClip.Value;
        foreach (SoldierModelGroup group in Roster)
        {
            foreach (SoldierAgent member in group.Agents)
            {
                if (member.Ragdoll is not { } corpse)
                {
                    SoldierView view = member.View;
                    if (!view.IsDead || DragOf(view) is null || SeedLimp(member) is not { } gripped)
                    {
                        continue;
                    }

                    corpse = gripped;
                }

                // The death clip is still playing underneath, and the joints follow it when asked to.
                // Evaluating its pose costs a palette build, so only while it is wanted.
                BonePose? clip = followClip && !corpse.IsLimp && !corpse.HoldsOwnPose && corpse.Age < muscle
                    ? member.View.UnrotatedPose()
                    : null;
                HoldDragged(member.View, corpse);
                corpse.Step(corpses, substeps, fall, clip, muscle);
                ReportBodyPose(member.View, corpse);

                // A corpse whose solver has gone wrong is dropped rather than drawn: the retail
                // death clip has been running underneath the whole time, so what the player sees is
                // the original's own fall, not a body that vanished.
                if (!corpse.IsValid)
                {
                    member.Ragdoll = null;
                    _logger.Warning(LogCategory, "A ragdoll left its own level; falling back to the death clip.");
                }
            }
        }
    }

    // A first grip, shot or blast takes over the death clip where it lies, without replaying the kill.
    internal RagdollBody? SeedLimp(SoldierAgent member)
    {
        SoldierView view = member.View;
        (Vector3d where, Matrix3f orientation) = TickPlacementOf(member);
        MefModel? model = FindModel(view);
        RagdollBody? body = CreateLimp(view, where * WorldScene.UnitsPerMetre, orientation, model);
        if (body is null)
        {
            return null;
        }

        member.Ragdoll = body;

        BodyWentLimp?.Invoke(member);

        return body;
    }

    internal RagdollBody? CreateLimp(SoldierView view, Vector3d origin, Matrix3f orientation, MefModel? model)
    {
        RagdollBody? body = CreateRagdoll(view, origin, orientation, model);
        body?.RememberStandingFloor(RagdollWorldForCorpses(), view.Position);
        body?.GoLimp();
        return body;
    }

    // A body someone drags is pulled by the bone in their hands: a wrist, an ankle, or the head.
    private void HoldDragged(SoldierView view, RagdollBody corpse)
    {
        if (corpse.BoneCount != HumanRagdollProfile.BoneCount)
        {
            return;
        }

        if (DragOf(view) is not { } drag)
        {
            if (corpse.IsPinned)
            {
                corpse.Unpin();
            }

            return;
        }

        // A body taken hold of has no muscle left: it hangs from the grip, which lifts a head held in both hands far harder
        // than a wrist or an ankle.
        corpse.GoLimp();
        corpse.Pin(
            drag.Bone,
            drag.Anchor,
            drag.Bone == HumanRagdollProfile.Head ? RagdollBody.HeadGripLift : RagdollBody.LimbGripLift);
    }

    // Where the body's head, hips, wrists and ankles lie, for a dragger to find and take it by.
    private void ReportBodyPose(SoldierView view, RagdollBody corpse)
    {
        // A body at rest lies where it was last reported, as it was settling.
        if (corpse.BoneCount != HumanRagdollProfile.BoneCount || (corpse.IsAtRest && !corpse.IsPinned))
        {
            return;
        }

        ReportBodyPose(view, BodyLimbs.From(corpse.PositionOf));
    }

    /// <summary>How many ticks a corpse's joints follow its death clip for — <c>g_ragdoll_muscle</c> in ticks.</summary>
    internal static double MuscleTicks() =>
        Igi1GameplayCVars.RagdollMuscle.Value * RagdollImpulse.TicksPerSecond;

    /// <summary>
    /// Starts a simulated corpse from the pose a body was last drawn in, and pushes it with the round.
    /// </summary>
    /// <returns>
    /// The body, or <see langword="null"/> when ragdolls are off and <paramref name="always"/> is not set, or the rig cannot drive one.
    /// </returns>
    /// <remarks>
    /// The origin has to be the placement the body was being drawn at — position, ground snap and the
    /// clip's own root height — or the corpse jumps at the instant the physics takes over. That is the
    /// same triple <see cref="TickPlacementOf"/> builds, in units rather than metres.
    /// </remarks>
    internal RagdollBody? SeedRagdoll(
        SoldierView view,
        Vector3d originInUnits,
        Matrix3f orientation,
        int bone,
        Vector3d travel,
        WeaponCategory category,
        Vector3d carriedVelocity,
        MefModel? model,
        Vector3d? struck = null,
        bool always = false,
        BonePose? livingPose = null)
    {
        if ((!Igi1GameplayCVars.Ragdoll.Value && !always)
            || CreateRagdoll(view, originInUnits, orientation, model, livingPose) is not { } body)
        {
            return null;
        }

        body.AddVelocity(carriedVelocity);
        bool blast = category is WeaponCategory.Grenade or WeaponCategory.ProximityMine;
        RagdollImpulse.Apply(
            body,
            bone,
            travel,
            RagdollImpulse.MomentumOf(body.Rig, category, Igi1GameplayCVars.RagdollForce.Value),
            blast,
            blast ? null : struck);
        return body;
    }

    private RagdollBody? CreateRagdoll(SoldierView view, Vector3d originInUnits, Matrix3f orientation,
        MefModel? model, BonePose? livingPose = null)
    {
        if (RagdollRigFor(view.Bones.Set, model) is not { } rig)
        {
            return null;
        }

        try
        {
            return RagdollBody.Seed(
                rig,
                livingPose ?? view.UnrotatedPose(),
                originInUnits,
                orientation,
                null,
                HumanAttachPoints.ThirdPersonWeapon);
        }
        catch (ArgumentException ex)
        {
            _logger.Warning(LogCategory, $"Could not seed a ragdoll: {ex.Message}");
            return null;
        }
    }

}
