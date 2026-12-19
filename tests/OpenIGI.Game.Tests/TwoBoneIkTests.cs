using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation.Ik;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>
/// The two-bone solve every limb is bent with: a mark within reach is reached with both bones their own length, a mark out of reach
/// is reached for, never with the limb locked straight, and the middle joint bends the way it is told.
/// </summary>
public sealed class TwoBoneIkTests
{
    // A leg, a metre long, its knee bent a little forward.
    private static readonly Vector3f Hip = new(0f, 0f, 0f);
    private static readonly Vector3f Knee = new(0f, 0.1f, -0.5f);
    private static readonly Vector3f Ankle = new(0f, 0f, -1f);
    private static readonly Vector3f Forward = new(0f, 1f, 0f);

    /// <summary>A mark within reach is reached, both bones keep their length, and the turns given move the limb there.</summary>
    [Fact]
    public void A_mark_within_reach_is_reached()
    {
        Vector3f mark = new(0.2f, 0.1f, -0.75f);

        TwoBoneSolution solved = TwoBoneIk.Solve(Hip, Knee, Ankle, mark, Forward);

        Assert.True(solved.Reached);
        Assert.True((solved.End - mark).Length < 1e-4f, $"the end is {(solved.End - mark).Length} from the mark");
        Assert.Equal((Knee - Hip).Length, (solved.Middle - Hip).Length, 1e-4f);
        Assert.Equal((Ankle - Knee).Length, (solved.End - solved.Middle).Length, 1e-4f);

        // The turns, laid on as a pose lays them: the upper on the whole limb, then the lower on what hangs from the middle.
        Vector3f knee = Hip + solved.Upper.Rotate(Knee - Hip);
        Vector3f ankle = knee + solved.Lower.Rotate(solved.Upper.Rotate(Ankle - Knee));
        Assert.True((knee - solved.Middle).Length < 1e-4f, "the upper turn puts the middle where it was solved");
        Assert.True((ankle - mark).Length < 1e-4f, "the lower turn puts the end on the mark");
    }

    /// <summary>A mark out of reach is reached for as far as the limb's share of its length, not locked straight.</summary>
    [Fact]
    public void Out_of_reach_the_limb_stops_short_of_straight()
    {
        float length = (Knee - Hip).Length + (Ankle - Knee).Length;

        TwoBoneSolution solved = TwoBoneIk.Solve(Hip, Knee, Ankle, new Vector3f(0f, 0f, -3f), Forward);

        Assert.False(solved.Reached);
        Assert.Equal(IkTuning.ReachShare * length, (solved.End - Hip).Length, 1e-3f);
        Assert.True(solved.Middle.Y > 0f, "still bent, the way it was");
    }

    /// <summary>A limb the clip already holds straighter than the share is let reach as far as the clip holds it.</summary>
    [Fact]
    public void A_limb_held_straighter_keeps_the_clips_own_reach()
    {
        Vector3f knee = new(0f, 0.01f, -0.5f);
        float clipReach = (Ankle - Hip).Length;
        float length = (knee - Hip).Length + (Ankle - knee).Length;
        Assert.True(clipReach > IkTuning.ReachShare * length);

        TwoBoneSolution solved = TwoBoneIk.Solve(Hip, knee, Ankle, new Vector3f(0f, 0f, -3f), Forward);

        Assert.Equal(clipReach, (solved.End - Hip).Length, 1e-3f);
    }

    /// <summary>Softened, the reach eases toward the end of its length rather than snapping straight; well within it, it is exact.</summary>
    [Fact]
    public void Softened_the_reach_eases_out()
    {
        float length = (Knee - Hip).Length + (Ankle - Knee).Length;
        Vector3f near = new(0f, 0f, -0.6f);

        TwoBoneSolution within = TwoBoneIk.Solve(Hip, Knee, Ankle, near, Forward, soften: 0.9f);
        TwoBoneSolution edge = TwoBoneIk.Solve(Hip, Knee, Ankle, new Vector3f(0f, 0f, -IkTuning.ReachShare * length), Forward, soften: 0.9f);

        Assert.True((within.End - near).Length < 1e-4f, "well within its reach, softening changes nothing");
        float reach = (edge.End - Hip).Length;
        Assert.InRange(reach, 0.9f * IkTuning.ReachShare * length, (IkTuning.ReachShare * length) - 1e-3f);
    }

    /// <summary>The middle joint bends toward the pole, whichever side it is on.</summary>
    /// <param name="way">The pole's side along Y.</param>
    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void The_middle_bends_toward_the_pole(float way)
    {
        TwoBoneSolution solved = TwoBoneIk.Solve(Hip, Knee, Ankle, new Vector3f(0f, 0f, -0.7f), new Vector3f(0f, way, 0f));

        Assert.True(solved.Middle.Y * way > 0.1f, $"the middle is at {solved.Middle.Y:0.000} along Y");
    }
}
