using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Presentation.Igi1;
using OpenIGI.Rendering;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>What is waiting to go on a body's own mesh, and what may never go on it over a newer pose.</summary>
public sealed class SoldierSkinningTests
{
    /// <summary>
    /// A body skinned straight onto its mesh on its tick keeps nothing queued from a frame before: the pose between its ticks
    /// that a frame nobody drew left waiting is older than the tick's own, and put on at the next draw it stood the body in a
    /// pose the gun in its hand had long left.
    /// </summary>
    [Fact]
    public void A_frame_pose_left_waiting_by_a_frame_nothing_drew_does_not_outlive_the_next_tick()
    {
        SoldierMember member = Member();
        member.PreviousSkinnedPose = Pose(0f);
        member.SkinnedPose = Pose(1f);
        member.ArcTicks = 1;

        // A frame between ticks that queued its pose, and then drew nothing.
        SoldierSkinning.ArcBetweenTicks(member, alpha: 0.5f, smooth: true);
        Assert.Equal(1, member.DeferredPoseCount);

        // The next tick's pose goes straight on the mesh.
        SoldierSkinning.ForgetQueued(member);

        Assert.Equal(0, member.DeferredPoseCount);
        Assert.All(member.DeferredPoses, Assert.Null);
    }

    private static SoldierMember Member()
    {
        BoneSkeleton skeleton = BoneSkeleton.Create([BoneSkeleton.NoParent], [default]);
        Quaternion32 identity = new(0f, 0f, 0f, 1f);
        BoneAnimationSet set = BoneAnimationSet.Create(
            skeleton,
            BoneAnimation.Create(0, duration: 320f, [[new BoneRotationKey(identity, 0f, identity, identity)]]));
        SoldierView view = new(new HumanSoldierTask { Model = "test", BoneHierarchy = skeleton.Id }, set);
        return new SoldierMember(new SoldierAgent(view, default), MeshHandle.None);
    }

    private static BonePose Pose(float x) =>
        BonePose.FromBones([Matrix3f.Identity], [new Vector3f(x, 0f, 0f)], [BoneSkeleton.NoParent]);
}
