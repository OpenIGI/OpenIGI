using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Igi1;

public sealed partial class SoldierRenderer
{
    private readonly List<BloodPool> _pools = [];
    private readonly BloodDrops _drops = new();
    private BloodMarkBatch? _bloodMarks;

    /// <inheritdoc/>
    public bool MarkWound(SoldierView view, Vector3d position, Vector3f direction)
    {
        if (GraphicsPresetRegistry.Default.IsVanillaLook || direction.LengthSquared < 1e-8f || _sim.Rewound)
        {
            return false;
        }

        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                if (!ReferenceEquals(member.Agent.View, view) || member.Styled is not null)
                {
                    continue;
                }

                bool displayed = member.HasFrameState && member.SkinScratch is not null && member.DeferredPoseCount == 0;
                (Vector3d where, Matrix3f turn) = displayed
                    ? (member.DrawnWhere, member.DrawnOrientation) : _frames.TickPlacementOf(member);
                Vector3d contact = turn.Transform((position / WorldScene.UnitsPerMetre) - where);
                BonePose pose = member.DrawnPose ?? SoldierFrameInterpolator.PoseToDraw(member);
                BodyWounds wounds = member.Wounds ??= new();
                float blend = displayed ? member.PoseBlend : 0;
                Vertex3D[] vertices = displayed ? member.SkinScratch! : group.Geometry.Vertices;
                if (group.Body.Model is { } model && MefSkinner.IsSkinned(model))
                {
                    const float scale = (float)(1 / WorldScene.UnitsPerMetre);
                    if (!displayed)
                    {
                        vertices = [.. vertices];
                        MefSkinner.Skin(model, pose, scale, vertices);
                    }
                    else if (wounds.Marks.Count == 0 && blend > 0 && member.PreviousSkinnedPose is { } previous)
                    {
                        Vertex3D[] prior = [.. vertices];
                        MefSkinner.Skin(model, previous, scale, prior);
                        wounds.RememberStream(prior);
                    }
                }

                wounds.Project(vertices, group.Geometry.Indices, blend, contact,
                    turn.Transform(direction).ToVector3d().Normalized(), _shadowTick, turn.Transform(-Vector3d.UnitZ), _sim.HealthOf(view).IsDead);
                _drops.Spray(position / WorldScene.UnitsPerMetre, direction.ToVector3d().Normalized(), wounds.PostDeathFeeds, _shadowTick);
                return true;
            }
        }

        return false;
    }

    internal IReadOnlyList<BloodPool> Pools => _pools;

    private void FollowBleeding(SoldierGroup group, SoldierMember member, BodyWounds wounds, BonePose pose)
    {
        const double units = WorldScene.UnitsPerMetre;
        (Vector3d where, Matrix3f turn) = _frames.TickPlacementOf(member);
        Vector3d source = member.Ragdoll is { } corpse ? corpse.Centre / units : where;
        wounds.DeadTicks++;
        wounds.StillTicks = (source - wounds.LastPosition).LengthSquared < 0.000144 ? wounds.StillTicks + 1 : 0;
        wounds.LastPosition = source;
        if (wounds.DeadTicks < 24 || wounds.StillTicks < 9 || wounds.DeadTicks % 5 != 0)
        {
            return;
        }

        Vector3d? support = member.Ragdoll?.MissingFloor;
        if (member.Ragdoll is null)
        {
            Vector3d feet = member.Agent.View.Position;
            if (!_sim.RagdollWorldForCorpses().TryGround(feet, out _))
            {
                support = feet;
            }
        }

        // A body may be off screen while it falls. Resolve the settled skin once
        // per batch of fresh wounds, independently of the last GPU upload.
        Vertex3D[] vertices = group.Geometry.Vertices;
        if (group.Body.Model is { } model && MefSkinner.IsSkinned(model))
        {
            vertices = [.. vertices];
            MefSkinner.Skin(model, pose, (float)(1 / units), vertices);
        }

        for (int i = 0; i < wounds.PendingFeeds.Count;)
        {
            var (entry, amount) = wounds.PendingFeeds[i];
            Vector3d at = where + turn.Transposed().Transform(entry.On(vertices));
            if (Floor(at) is not { } floor || floor.Z > at.Z + 0.06 || at.Z - floor.Z > 0.55)
            {
                // A raised limb may settle later. Never emit in midair.
                if (wounds.DeadTicks < 180)
                {
                    i++;
                }
                else
                {
                    wounds.PendingFeeds.RemoveAt(i);
                }

                continue;
            }

            wounds.PendingFeeds.RemoveAt(i);
            BloodPool? nearby = null;
            double distance = 0.18;
            foreach (BloodPool existing in _pools)
            {
                if (existing.Owner == wounds.PoolOwner && Math.Abs(existing.Origin.Z - floor.Z) < 0.045
                    && (existing.Origin - floor).Length < distance)
                {
                    nearby = existing;
                    distance = (existing.Origin - floor).Length;
                }
            }

            if (nearby is not null && nearby.Feed(floor, amount, at.Z - floor.Z, _shadowTick))
            {
                continue;
            }

            if (BloodPool.Place(at, _shadowTick, amount, Floor, wounds.PoolOwner) is { } pool)
            {
                if (_pools.Count == 24)
                {
                    _pools.RemoveAt(0);
                }

                _pools.Add(pool);
            }
        }

        Vector3d? Floor(Vector3d point)
        {
            Vector3d at = point * units;
            var ground = SoldierContext.Probe(_sim.Cast, _sim.Terrain, at.X, at.Y, at.Z + (0.13 * units), at.Z - (0.56 * units));
            if (ground is { } hit)
            {
                return Math.Abs(hit.Normal.Z) > 0.8f ? new Vector3d(point.X, point.Y, hit.Height / units) : null;
            }

            return RagdollBody.OnMissingFloor(support, at, out double z)
                ? new Vector3d(point.X, point.Y, z / units) : null;
        }
    }

    internal void DrawBloodMarks(in Camera3D eye, in Matrix4f projection)
    {
        if (GraphicsPresetRegistry.Default.IsVanillaLook)
        {
            return;
        }

        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                if (member.Wounds is { Drawn: true } wounds && member.SkinScratch is { } vertices
                    && (member.BoundsWhere - eye.Position).LengthSquared < 45 * 45)
                {
                    (_bloodMarks ??= new(_device)).Body(wounds, vertices, member, eye.Position, _shadowTick);
                }
            }
        }

        if (_pools.Count > 0 || _drops.Flying.Count > 0 || _bloodMarks is not null)
        {
            (_bloodMarks ??= new(_device)).Draw(_pools, _drops, eye, projection, _shadowTick);
        }
    }
}
