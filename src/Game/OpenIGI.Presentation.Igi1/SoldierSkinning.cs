using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Animation;
using OpenIGI.Formats.World;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using Member = OpenIGI.Presentation.Igi1.SoldierMember;

namespace OpenIGI.Presentation.Igi1;

/// <summary>Puts a body's pose on its own mesh: skinned into its scratch vertices, then uploaded over the mesh's current stream.</summary>
internal static class SoldierSkinning
{
    /// <summary>Notes how far a body turned over the tick just skinned, which decides how its frames are drawn until the next.</summary>
    /// <param name="member">The body, its <see cref="Member.SkinnedPose"/> and <see cref="Member.PreviousSkinnedPose"/> this tick's pair.</param>
    /// <param name="moved">Whether the tick gave the body a new pose at all; a body that held still has no arc to draw.</param>
    public static void NoteTick(Member member, bool moved) =>
        member.ArcTicks = PoseArc.Next(member.ArcTicks, member.PreviousSkinnedPose, member.SkinnedPose, moved);

    /// <summary>
    /// Draws a fast-moving body this frame in the pose between its last two ticks, turned joint by joint and skinned for the
    /// frame, in place of the streams' straight blend of the two.
    /// </summary>
    /// <param name="member">The body, its frame state resolved.</param>
    /// <param name="alpha">How far the frame sits between the two ticks.</param>
    /// <param name="smooth">Whether the frame is drawn between ticks at all.</param>
    /// <remarks>
    /// <para>
    /// Between ticks the mesh is drawn as a straight blend of the two ticks' skinned vertices. A body moving fast enough to show
    /// it (<see cref="PoseArc"/>) is instead posed between the two ticks by <see cref="BonePose.Blend"/> and skinned for the
    /// frame, so the limb sweeps its arc.
    /// </para>
    /// <para>
    /// The frame's pose takes the mesh's current stream and the last frame's moves to the previous one, so the picture is the
    /// current stream whole, and the last frame's vertex is the previous stream whole, which keeps the motion vectors exact.
    /// The pose is queued like a tick's, and skinned only if a pass draws the body.
    /// </para>
    /// </remarks>
    public static void ArcBetweenTicks(Member member, float alpha, bool smooth)
    {
        if (!smooth || member.ArcTicks <= 0 || member.PreviousSkinnedPose is not { } from || member.SkinnedPose is not { } to
            || from.BoneCount != to.BoneCount)
        {
            return;
        }

        // Only this frame's pose: whatever the tick queued is the far end of the same blend, and pushing it through the
        // streams first would leave the previous stream a tick's pose rather than the last frame's.
        member.DeferredPoses[0] = BonePose.Blend(from, to, alpha);
        member.DeferredPoses[1] = null;
        member.DeferredPoseCount = 1;
        member.PoseBlend = 0f;
        member.PreviousPoseBlend = 1f;
    }

    /// <summary>Drops whatever is still queued for a body's mesh: a body skinned on its own tick has outlived it.</summary>
    /// <param name="member">The body.</param>
    /// <remarks>
    /// A body skinned straight onto its mesh each tick (the player's own, a partner's, a ghost's) queues only the frame's pose
    /// between its last two ticks (<see cref="ArcBetweenTicks"/>), for the pass that draws it to put on. A frame nothing drew
    /// leaves that pose waiting, older than every tick since; put on at the next draw, over the tick's own, it stood a body that
    /// had been out of sight -- the copy at the guards' last known place -- in the pose of its last showing, while the gun in
    /// its hand followed the hand as it is now.
    /// </remarks>
    public static void ForgetQueued(Member member)
    {
        Array.Clear(member.DeferredPoses);
        member.DeferredPoseCount = 0;
    }

    /// <summary>Skins a pose into a body's scratch vertices and uploads them to its mesh.</summary>
    /// <param name="device">The device the mesh lives on.</param>
    /// <param name="member">The body.</param>
    /// <param name="geometry">The body's group geometry, which the scratch starts as.</param>
    /// <param name="model">The model the pose is skinned through.</param>
    /// <param name="pose">The pose.</param>
    /// <returns><see langword="false"/> when the body has no mesh, or the pose does not skin or upload.</returns>
    /// <remarks>
    /// The upload moves the mesh's current stream into its previous one before writing this pose, which is the pair the
    /// motion vectors and the between-tick blending read.
    /// </remarks>
    public static bool Upload(IGraphicsDevice device, Member member, MeshGeometry geometry, MefModel model, BonePose pose)
    {
        if (!member.Mesh.IsValid)
        {
            return false;
        }

        Vertex3D[]? skinned = member.SkinScratch;
        if (skinned is null)
        {
            skinned = new Vertex3D[geometry.Vertices.Length];
            geometry.Vertices.CopyTo(skinned, 0);
            member.SkinScratch = skinned;
        }

        try
        {
            member.Wounds?.RememberStream(skinned);
            MefSkinner.Skin(model, pose, (float)(1.0 / WorldScene.UnitsPerMetre), skinned);
            device.UpdateAnimatedMesh(member.Mesh, member.Detail?.Apply(skinned) ?? skinned);
        }
        catch (ArgumentException)
        {
            return false;
        }

        member.PoseFlippedSinceFrame = true;
        return true;
    }

    /// <summary>Takes a tick's pose for the body's mesh without skinning it yet.</summary>
    /// <param name="member">The body.</param>
    /// <param name="model">The model the pose will be skinned through.</param>
    /// <param name="pose">The pose.</param>
    /// <returns><see langword="false"/> when the body has no mesh or the model cannot be skinned, as <see cref="Upload"/> would have.</returns>
    /// <remarks>
    /// <para>
    /// Every soldier in the level was skinned and uploaded on every tick, whether or not anything drew
    /// it. Skinning is the whole rig through every vertex, and in a level of forty guards only a handful
    /// are ever on screen: on the web that was a tenth of the frame. The pose is now queued here and put
    /// on the mesh by <see cref="Flush"/> the first time a pass is about to draw the body.
    /// </para>
    /// <para>
    /// What is drawn is unchanged. The mesh holds two streams and each upload pushes the current one
    /// into the previous one, so only the last two poses a tick gave it can ever be on it when it is
    /// drawn -- exactly the two kept here, uploaded in the order they came. The bookkeeping around them
    /// (the pose pair hit tests read, the stream flip the interpolation reads) stays on the tick.
    /// </para>
    /// </remarks>
    public static bool Defer(Member member, MefModel model, BonePose pose)
    {
        if (!member.Mesh.IsValid || !MefSkinner.IsSkinned(model))
        {
            return false;
        }

        BonePose?[] queue = member.DeferredPoses;
        if (member.DeferredPoseCount == queue.Length)
        {
            queue[0] = queue[1];
            queue[1] = pose;
        }
        else
        {
            queue[member.DeferredPoseCount++] = pose;
        }

        member.PoseFlippedSinceFrame = true;
        return true;
    }

    /// <summary>Puts the poses <see cref="Defer"/> queued on the body's mesh, oldest first.</summary>
    /// <param name="device">The device the mesh lives on.</param>
    /// <param name="member">The body.</param>
    /// <param name="geometry">The body's group geometry.</param>
    /// <param name="model">The model the poses are skinned through.</param>
    /// <remarks>Called before any pass draws the body's own mesh; nothing waiting costs nothing.</remarks>
    public static void Flush(IGraphicsDevice device, Member member, MeshGeometry geometry, MefModel? model)
    {
        int waiting = member.DeferredPoseCount;
        if (waiting == 0)
        {
            return;
        }

        member.DeferredPoseCount = 0;
        bool flipped = member.PoseFlippedSinceFrame;
        for (int i = 0; i < waiting; i++)
        {
            BonePose pose = member.DeferredPoses[i]!;
            member.DeferredPoses[i] = null;
            if (model is not null)
            {
                Upload(device, member, geometry, model, pose);
            }
        }

        // The flip belongs to the tick that queued the pose and has already been read or cleared by the
        // frame's own bookkeeping; uploading late must not report it a second time.
        member.PoseFlippedSinceFrame = flipped;
    }
}
