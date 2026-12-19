using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>The game's own motion: read from the assembly, and taking the place of a player's takes of the same name.</summary>
public sealed class BuiltInMotionTests
{
    /// <summary>The knockout's take carries both bodies, marks its blow, and has the striking hand on the back of the head there.</summary>
    [Fact]
    public void TheKnockOutTakeStrikesTheBackOfTheHead()
    {
        MotionTake take = KnockOut();
        MotionEvent hit = Assert.NotNull(take.First(MotionEventKind.Hit));
        MotionFrame attacker = take.Sample(ContactActor.Attacker, hit.At)!;
        MotionFrame victim = take.Sample(ContactActor.Victim, hit.At)!;

        Vector3f hand = attacker.Position(MotionBone.RightHand);
        Vector3f head = victim.Position(MotionBone.Head);
        Assert.True((hand - head).Length < 0.2f, $"the hand is {(hand - head).Length:0.00} m from the head");
        Assert.True(hand.Y < head.Y, "the hand is behind the head");

        // Every phase plays inside the take, the blow inside the hold.
        ContactSegment hold = CloseCombatChoreography.Segment(CloseCombatMove.KnockOut, CloseCombatPhase.Hold);
        Assert.InRange(hit.At, hold.From, hold.To);
    }

    /// <summary>The blow is a blow: the gun comes down onto the head fast, not laid on it.</summary>
    [Fact]
    public void TheKnockOutBlowComesDownFast()
    {
        MotionTake take = KnockOut();
        int hit = HitFrame(take);
        Vector3f before = take.Attacker[hit - 1].Position(MotionBone.RightHand);
        Vector3f at = take.Attacker[hit].Position(MotionBone.RightHand);
        float speed = (at - before).Length * FramesPerSecond(take);

        Assert.True(speed > 4f, $"the hand comes into the blow at {speed:0.0} m/s");
        Assert.True(at.Z < before.Z, "the hand comes down onto the head");
    }

    /// <summary>Nothing is given away before the blow: the victim stands at full height until it lands, and its knees go soon after.</summary>
    [Fact]
    public void TheKnockOutsVictimStandsUntilTheBlowThenDrops()
    {
        MotionTake take = KnockOut();
        int hit = HitFrame(take);
        float standing = take.Victim![0].Position(MotionBone.Pelvis).Z;

        Assert.True(take.Victim[hit].Position(MotionBone.Pelvis).Z > standing - 0.03f, "the victim still stands as the blow lands");
        int down = Array.FindIndex(take.Victim, hit, frame => frame.Position(MotionBone.Pelvis).Z < 0.6f);
        Assert.InRange((down - hit) / FramesPerSecond(take), 0.2f, 0.8f);
    }

    /// <summary>The victim stands where a move from behind stages it, and ends lying on the ground.</summary>
    [Fact]
    public void TheKnockOutsVictimStartsAheadAndEndsOnTheGround()
    {
        MotionTake take = KnockOut();
        ContactSegment align = CloseCombatChoreography.Segment(CloseCombatMove.KnockOut, CloseCombatPhase.Align);
        Vector3f gap = take.Sample(ContactActor.Victim, align.From)!.Position(MotionBone.Pelvis)
            - take.Sample(ContactActor.Attacker, align.From)!.Position(MotionBone.Pelvis);
        Assert.InRange(gap.Y, 0.55f, 1.0f);

        MotionFrame end = take.Sample(ContactActor.Victim, 1f)!;
        Assert.InRange(end.Position(MotionBone.Pelvis).Z, 0f, 0.3f);
        Assert.InRange(end.Position(MotionBone.Head).Z, 0f, 0.3f);
    }

    /// <summary>A take of the second set takes the place of the first's of the same name, and the first's others stay.</summary>
    [Fact]
    public void TheSecondSetsTakesWin()
    {
        MotionLibrary builtIn = BuiltIn();
        MotionTake own = KnockOut();
        MotionLibrary merged = MotionLibrary.Merge(OneTake("knockout", "elsewhere"), builtIn)!;

        Assert.True(merged.TryGet("knockout", out MotionTake? knockout));
        Assert.Equal(own.Attacker.Length, knockout.Attacker.Length);
        Assert.True(merged.TryGet("elsewhere", out _));
    }

    private static int HitFrame(MotionTake take) =>
        (int)MathF.Round(take.First(MotionEventKind.Hit)!.Value.At * (take.Attacker.Length - 1));

    private static float FramesPerSecond(MotionTake take) => (take.Attacker.Length - 1) / take.Duration;

    private static MotionTake KnockOut()
    {
        Assert.True(BuiltIn().TryGet(CloseCombatChoreography.KnockOutTake, out MotionTake? take));
        Assert.NotNull(take.Victim);
        return take;
    }

    private static MotionLibrary BuiltIn() =>
        Assert.IsType<MotionLibrary>(MotionLibrary.Read(typeof(MotionLibrary).Assembly.GetManifestResourceStream(MotionLibrary.BuiltInResource)));

    // A set of one-frame takes under the given names.
    private static MotionLibrary OneTake(params string[] names)
    {
        string[] bones =
        [
            "Pelvis", "Spine", "Spine1", "Spine2", "Neck", "Head",
            "L_Clavicle", "L_UpperArm", "L_Forearm", "L_Hand", "R_Clavicle", "R_UpperArm", "R_Forearm", "R_Hand",
            "L_Thigh", "L_Calf", "L_Foot", "L_Toe0", "R_Thigh", "R_Calf", "R_Foot", "R_Toe0",
            "Neck1", "HeadNub", "L_Finger2", "L_Finger21", "L_Finger22", "L_Finger2Nub", "R_Finger2", "R_Finger21", "R_Finger22",
            "R_Finger2Nub", "L_Toe0Nub", "R_Toe0Nub",
        ];
        string frame = "{" + string.Join(",", bones.Select(bone => $"\"{bone}\":[0,0,0,0,0,0,1]")) + "}";
        string takes = string.Join(",", names.Select(name => $"\"{name}\":{{\"duration\":1,\"attacker\":[{frame}]}}"));
        using MemoryStream stream = new(System.Text.Encoding.UTF8.GetBytes("{\"stand\":" + frame + ",\"takes\":{" + takes + "}}"));
        return Assert.IsType<MotionLibrary>(MotionLibrary.Read(stream));
    }
}
