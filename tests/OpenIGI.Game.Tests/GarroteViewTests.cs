using OpenIGI.Core.Numerics;
using OpenIGI.Formats;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Tests;

public sealed class GarroteViewTests
{
    [RequiresGameDataTheory]
    [InlineData(Igi1GarroteViewClips.Stand)]
    [InlineData(Igi1GarroteViewClips.Move)]
    public void BothAnchorsFollowTheGlovesAcrossTheLoop(int animation)
    {
        Igi1CloseCombatClips.Register();
        BoneAnimationSet set = AnimationSetExtensions.Read(AssetFormatProfile.Igi1, File.ReadAllBytes(GameData.Resolve("common/anims/005.iff")));
        Assert.True(set.TryGet(animation, out BoneAnimation clip));
        BoneObject body = new(set);
        var channel = body.Play(0, clip.Id);
        Assert.NotNull(channel);
        for (int i = 0; i <= 64; i++)
        {
            channel.SetTime(clip.Duration * i / 64f);
            BonePose pose = body.Pose(null, Vector3f.Zero);
            (Vector3f left, Vector3f right) = PlayerViewInterpolator.Palms(pose);
            Assert.InRange(left.X, pose.Positions[30].X, pose.Positions[48].X);
            Assert.InRange(right.X, pose.Positions[25].X, pose.Positions[15].X);
            Assert.InRange(left.Z, pose.Positions[38].Z, pose.Positions[42].Z);
            Assert.InRange(right.Z, pose.Positions[11].Z, pose.Positions[19].Z);
        }
    }
}
