using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.CloseCombat.Animation;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>The fade a body is eased into and out of a move by: no jump as it starts, the new pose once it ends.</summary>
public sealed class PoseFadeTests
{
    private static readonly int[] Parents = [BoneSkeleton.NoParent, 0];

    /// <summary>The first pose drawn is the one the fade started from, so taking the body is not a jump.</summary>
    [Fact]
    public void TheFirstPoseIsTheOneItStartsFrom()
    {
        PoseFade fade = new();
        fade.Start(Pose(0f), CloseCombatBlends.VictimIn);

        Assert.Equal(Pose(0f).Positions[1], fade.Next(Pose(1f)).Positions[1]);
        Assert.True(fade.IsActive);
    }

    /// <summary>It eases over its length, then draws the new pose and ends of itself.</summary>
    [Fact]
    public void ItEasesIntoTheNewPoseAndEnds()
    {
        PoseFade fade = new();
        fade.Start(Pose(0f), 0.2f);
        Vector3f target = Pose(1f).Positions[1];
        float last = float.MaxValue;
        for (int tick = 0; tick < 6; tick++)
        {
            Vector3f at = fade.Next(Pose(1f)).Positions[1];
            float gap = (at - target).Length;
            Assert.True(gap < last || tick == 0, "it closes on the new pose every tick");
            last = gap;
        }

        Assert.Equal(Pose(1f).Positions[1], fade.Next(Pose(1f)).Positions[1]);
        Assert.False(fade.IsActive);
    }

    /// <summary>A fade shorter than a tick is a cut.</summary>
    [Fact]
    public void UnderATickIsACut()
    {
        PoseFade fade = new();
        fade.Start(Pose(0f), 0.01f);

        Assert.False(fade.IsActive);
        Assert.Equal(Pose(1f).Positions[1], fade.Next(Pose(1f)).Positions[1]);
    }

    // Two bones: a root and a child a metre along x, turned about z by a fraction of a quarter turn.
    private static BonePose Pose(float turn)
    {
        Matrix3f rotation = Matrix3f.RotationZ(turn * MathF.PI * 0.5f);
        Vector3f child = Matrix3f.RotationZ(turn * MathF.PI * 0.5f).Transposed().Transform(new Vector3f(4096f, 0f, 0f));
        return BonePose.FromBones([Matrix3f.Identity, rotation], [Vector3f.Zero, child], Parents);
    }
}
