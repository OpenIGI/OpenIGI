using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Igi1;

/// <summary>Rounds move the struck limb and leave a wound. Blasts lift and push nearby bodies.</summary>
/// <remarks>
/// <para>
/// <b>Presentation, like the ragdoll it hits.</b> The original never offers a round to the dead — the shot
/// path asks only the living — so a corpse cannot stop a round, take damage, or change what a round behind
/// it meets. Only the displayed pose and blood effects change.
/// </para>
/// <para>
/// A simulated corpse is met on its capsules. When <c>g_ragdoll</c> is off, the first follow-up shot
/// meets the death clip's skinned collision mesh and starts physics from that pose.
/// </para>
/// </remarks>
public sealed partial class SoldierRenderer
{
    private float CorpseImpactForce => !_sim.Rewound && GameplayCVars.Preset.Value != ExperiencePreset.Vanilla
        && !GraphicsPresetRegistry.Default.IsVanillaLook ? GameplayCVars.RagdollForce.Value : 0f;

    private void BlastCorpses(Vector3d source, double reach, float strength)
    {
        float force = CorpseImpactForce * strength;
        if (force <= 0f)
        {
            return;
        }

        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                SoldierView view = member.Agent.View;
                if (!view.IsDead || !ConditionalContainerGate.IsTaskActive(view.Soldier))
                {
                    continue;
                }

                // A dragged body can be far from the feet the AI remembers. A clip still has its
                // own moving pelvis until the first impact takes over.
                Vector3d centre = member.Ragdoll?.Centre ?? _frames.TickPlacementOf(member).Where * WorldScene.UnitsPerMetre;
                Vector3d impulse = RagdollImpulse.BlastMomentum(centre - source, reach, force);
                if (impulse != Vector3d.Zero && (member.Ragdoll ?? _frames.SeedLimp(member)) is { } body)
                {
                    body.AddWholeBodyImpulse(impulse);
                }
            }
        }

        _playerBody.Blast(source, reach, force);
        foreach (PlayerBodyRenderer partner in _partners.Values)
        {
            partner.Blast(source, reach, force);
        }
    }

    /// <inheritdoc/>
    public void RoundTravelled(Vector3d origin, Vector3d target, double stopDistance, GameTask? shooter) =>
        RoundTravelled(origin, target, stopDistance, shooter, WeaponCategory.Gun, 1);

    /// <inheritdoc/>
    public void RoundTravelled(Vector3d origin, Vector3d target, double stopDistance, GameTask? shooter,
        WeaponCategory category, int bulletsPerRound)
    {
        if (ReferenceEquals(shooter, _sim.PlayerTask) && !GraphicsPresetRegistry.Default.IsVanillaLook)
        {
            HitCorpse(origin, target, stopDistance, category, bulletsPerRound);
        }
    }

    /// <inheritdoc/>
    public bool TryCorpseCentre(SoldierView view, out Vector3d centre)
    {
        centre = default;
        if (FindMember(view)?.Ragdoll is not { } corpse)
        {
            return false;
        }

        centre = corpse.Centre;
        return true;
    }

    // Choose one entry before applying either effect. A ray can cross several limbs and bodies.
    private void HitCorpse(Vector3d origin, Vector3d rayEnd, double stop, WeaponCategory category, int bulletsPerRound)
    {
        float force = CorpseImpactForce;
        Vector3d line = rayEnd - origin;
        double length = line.Length;
        if (length <= 0.0 || stop <= 0.0 || (force == 0f && _sim.BloodSpray is null))
        {
            return;
        }

        Vector3d along = line / length;
        double reach = Math.Min(stop, length);
        Vector3d end = origin + (along * reach);

        double nearest = reach;
        Vector3d wound = default;
        SoldierMember? struck = null;
        int bone = -1;
        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                SoldierView view = member.Agent.View;
                if (!view.IsDead || !ConditionalContainerGate.IsTaskActive(view.Soldier))
                {
                    continue;
                }

                // Cull around the pelvis as drawn, which may have fallen or been dragged far from
                // the soldier's original position. Only nearby corpses need a mesh or capsule cast.
                Vector3d root = member.Ragdoll?.PositionOf(0) ?? _frames.TickPlacementOf(member).Where * WorldScene.UnitsPerMetre;
                const double range = SoldierSimulation.PickCullRadiusUnits;
                if (Vector3d.DistanceSquared(root, Vector3d.ClosestOnSegment(origin, end, root)) > range * range)
                {
                    continue;
                }

                if (member.Ragdoll is { } corpse)
                {
                    for (int body = 0; body < corpse.BodyCount; body++)
                    {
                        corpse.CapsuleOf(body, out Vector3d from, out Vector3d to, out double radius);
                        if (EntersCapsule(origin, along, nearest, from, to, radius, out double at))
                        {
                            nearest = at;
                            wound = origin + (along * at);
                            struck = member;
                            bone = corpse.Rig.BoneOf(body);
                        }
                    }
                }
                else if (group.Body.CollisionMesh is { } mesh)
                {
                    Matrix3f m = view.Orientation;
                    if (HumanHitTest.TryCastMesh(
                            origin, end, root, new Vector3f(m.M12, m.M22, m.M32), mesh, view.Pose(), rootHeight: 0, out HumanHit hit)
                        && hit.Distance < nearest)
                    {
                        nearest = hit.Distance;
                        wound = hit.Position;
                        struck = member;
                        bone = hit.Bone;
                    }
                }
            }
        }

        if (struck is null)
        {
            return;
        }

        // Project the mark while the mesh is still in the coordinate system the round hit.
        _sim.BloodSpray?.Invoke(struck.Agent.View, wound, new Vector3f((float)along.X, (float)along.Y, (float)along.Z));
        bool settledClip = struck.Ragdoll is null && struck.Agent.View.Bones.SourceOf(0)?.Ended == true;
        if (force > 0 && (struck.Ragdoll ?? _frames.SeedLimp(struck)) is { } ragdoll)
        {
            RagdollImpulse.HitCorpse(ragdoll, bone, wound, along, category, bulletsPerRound, force,
                _sim.RagdollWorldForCorpses(), settledClip);
        }
    }

    // At a shallow angle the closest approach can be well past the first limb the ray enters.
    // Use the surface entry for both the impulse and the wound, including sphere-shaped bones.
    private static bool EntersCapsule(
        Vector3d origin, Vector3d along, double limit, Vector3d from, Vector3d to, double radius, out double at)
    {
        if (Vector3d.DistanceSquared(origin, Vector3d.ClosestOnSegment(from, to, origin)) < radius * radius)
        {
            at = 0;
            return limit > 0;
        }

        if (from == to)
        {
            return SoldierSimulation.RaySphere(origin, along, from, radius, limit, out at) && at < limit;
        }

        bool hit = RayCapsule.Intersect(origin, along * limit, from, to, radius, out double fraction, out _);
        at = fraction * limit;
        return hit;
    }
}
