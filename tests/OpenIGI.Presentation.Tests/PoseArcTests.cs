using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Presentation.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>
/// A body is drawn between its ticks joint by joint (<see cref="PoseArc"/>) once a bone turns fast enough over a tick for the
/// straight blend of its two meshes to show, for a while after, and never where it held still.
/// </summary>
public sealed class PoseArcTests
{
    private static readonly BoneSkeleton Arm = BoneSkeleton.Create([BoneSkeleton.NoParent, 0, 1], [default, new Vector3f(10f, 0f, 0f), new Vector3f(10f, 0f, 0f)]);

    [Fact]
    public void ABlowIsDrawnByArcsForAWhile()
    {
        int ticks = PoseArc.Next(0, Swung(0f), Swung(1f), moved: true);

        Assert.Equal(PoseArc.TicksAfter, ticks);
        Assert.Equal(PoseArc.TicksAfter - 1, PoseArc.Next(ticks, Swung(0f), Swung(0.01f), moved: true));
    }

    [Fact]
    public void ASlowTurnIsDrawnByTheStraightBlend() =>
        Assert.Equal(0, PoseArc.Next(0, Swung(0f), Swung(PoseArc.StraightBlendTurn * 0.5f), moved: true));

    [Fact]
    public void ABodyThatHeldStillHasNoArc() =>
        Assert.Equal(0, PoseArc.Next(PoseArc.TicksAfter, Swung(0f), Swung(1f), moved: false));

    [Fact]
    public void TheTurnIsTheGreatestOfAnyBone() =>
        Assert.Equal(1f, PoseArc.MostTurn(Swung(0f), Swung(1f)), 3);

    // The arm turned at the shoulder by an angle about the vertical.
    private static BonePose Swung(float radians) => BonePose.Evaluate(
        Arm,
        [new Quaternion32(0f, 0f, MathF.Sin(radians * 0.5f), MathF.Cos(radians * 0.5f)), Quaternion32.Identity, Quaternion32.Identity]);
}
