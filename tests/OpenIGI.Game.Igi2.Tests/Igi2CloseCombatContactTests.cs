using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.Igi2.Animation;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;
using Xunit.Abstractions;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>The moves' poses solved on the sequel's human rig, read by its shape.</summary>
public sealed class Igi2CloseCombatContactTests(ITestOutputHelper output)
{
    private const float Metre = 4096f;

    private static readonly Lazy<(Igi2AnimationLibrary Library, Igi2BoneHierarchy Rig)> Mission1 = new(static () =>
    {
        Igi2Level level = Igi2Level.Find("location1", "level1");
        (List<LoadedPack> packs, ResourceRegistry resources) = Igi2LevelScene.Packs(level);
        Assert.True(PlayerSpawn.TryFindGameplay(level.Root, out PlayerSpawnPoint spawn));
        return (Igi2AnimationLibrary.Load(packs, resources), level.ModelFor(spawn.Model)!.BoneHierarchy!);
    });

    /// <summary>The sequel's rig is read as a person, and a choke solved on it holds the neck with the victim on the ground.</summary>
    [RequiresTitleDataFact("igi2")]
    public void TheChokeHoldsTheNeckOnTheSequelsRig()
    {
        (Igi2AnimationLibrary library, Igi2BoneHierarchy hierarchy) = Mission1.Value;
        BoneSkeleton skeleton = hierarchy.CreateSkeleton();
        HumanRig? rig = HumanRigFinder.Find(skeleton);
        output.WriteLine($"rig {rig}");
        Assert.NotNull(rig);
        Assert.Equal(new LimbChain(16, 21, 23), rig!.LeftArm);
        Assert.Equal(new LimbChain(17, 22, 24), rig.RightArm);
        Assert.Equal(15, rig.Head);

        Igi2AnimationClip stand = library.Find(hierarchy, "stand")!;
        Quaternion32[] standing = new Quaternion32[skeleton.BoneCount];
        Vector3f root = Igi2ClipSampler.Sample(stand, 0, squad: true, standing);
        output.WriteLine($"stand root {root / Metre}");
        ContactClipBuilder builder = new(skeleton, rig!, standing, Math.Max(root.Z, 1024f));

        BonePose attacker = builder.AttackerPose(CloseCombatMove.Choke, CloseCombatPhase.Hold, 0f, out Vector3f attackerHips);
        BonePose victim = builder.VictimPose(CloseCombatMove.Choke, CloseCombatPhase.Hold, 0f, Vector3f.Zero, out Vector3f victimHips);
        Vector3f neck = victim.Positions[rig!.Head] + victimHips;
        Vector3f left = attacker.Positions[rig.LeftArm.End] + attackerHips;
        Vector3f right = attacker.Positions[rig.RightArm.End] + attackerHips;
        output.WriteLine($"attacker hips {attackerHips / Metre} hands {left / Metre} {right / Metre}; victim hips {victimHips / Metre} head {neck / Metre}");

        Assert.InRange(attackerHips.Z / Metre, 0.25f, 0.65f);
        Assert.InRange(victimHips.Z / Metre, -0.05f, 0.25f);
        Assert.True((left - neck).Length / Metre < 0.35f, $"left hand {(left - neck).Length / Metre:0.00} m from the neck");
        Assert.True((right - neck).Length / Metre < 0.35f, $"right hand {(right - neck).Length / Metre:0.00} m from the neck");
    }

    /// <summary>The hand target follows the sequel's head height at the gameplay contact moment.</summary>
    [RequiresTitleDataFact("igi2")]
    public void TheKnockOutMeetsTheSequelsRig()
    {
        (Igi2AnimationLibrary library, Igi2BoneHierarchy hierarchy) = Mission1.Value;
        BoneSkeleton skeleton = hierarchy.CreateSkeleton();
        HumanRig rig = HumanRigFinder.Find(skeleton)!;
        Quaternion32[] standing = new Quaternion32[skeleton.BoneCount];
        Vector3f root = Igi2ClipSampler.Sample(library.Find(hierarchy, "stand")!, 0, squad: true, standing);
        ContactClipBuilder builder = new(skeleton, rig, standing, Math.Max(root.Z, 1024f));
        const CloseCombatMove Move = CloseCombatMove.KnockOut;
        float at = CloseCombatTiming.Of(Move).NoiseFraction;
        BonePose attacker = builder.AttackerPose(Move, CloseCombatPhase.Hold, at, out Vector3f player);
        BonePose victim = builder.VictimPose(Move, CloseCombatPhase.Hold, at, Vector3f.Zero, out Vector3f guard);
        Vector3f gap = (guard + victim.Positions[rig.Head] - player - attacker.Positions[rig.RightArm.End]) / Metre;
        output.WriteLine($"head relative to hand {gap}");
        Assert.InRange(gap.Y, 0.06f, 0.18f);
        Assert.InRange(Math.Abs(gap.Z), 0f, 0.08f);
        Assert.InRange(Math.Abs(gap.X), 0f, 0.06f);
    }

    /// <summary>The peek from cover, built in code, poses the sequel's rig as the first game's: leaned, the head goes out to the side; crouched, it comes down; the feet stay.</summary>
    [RequiresTitleDataFact("igi2")]
    public void ThePeekFromCoverPosesTheSequelsRig()
    {
        (Igi2AnimationLibrary library, Igi2BoneHierarchy hierarchy) = Mission1.Value;
        BoneSkeleton skeleton = hierarchy.CreateSkeleton();
        HumanRig rig = HumanRigFinder.Find(skeleton)!;
        Quaternion32[] standing = new Quaternion32[skeleton.BoneCount];
        Vector3f root = Igi2ClipSampler.Sample(library.Find(hierarchy, "stand")!, 0, squad: true, standing);
        BonePose stood = BonePose.Evaluate(skeleton, standing, root);
        BodyFrame frame = new(new Vector3f(1f, 0f, 0f), new Vector3f(0f, 1f, 0f), new Vector3f(0f, 0f, 1f), Metre);

        BonePose leaned = PeekPose.Apply(stood, rig, new BodyPeek(PeekKind.Right, 1f), frame);
        BonePose crouched = PeekPose.Apply(stood, rig, new BodyPeek(PeekKind.Over, 0f), frame);

        float side = (leaned.Positions[rig.Head].X - stood.Positions[rig.Head].X) / Metre;
        float down = (stood.Positions[rig.Head].Z - crouched.Positions[rig.Head].Z) / Metre;
        output.WriteLine($"head out {side:0.00} m leaned; down {down:0.00} m crouched");
        Assert.InRange(side, 0.4f, 0.7f);
        Assert.True(down > PeekPose.DuckDrop, $"crouched, the head came down {down:0.00} m");
        foreach (int foot in (ReadOnlySpan<int>)[rig.LeftLeg.End, rig.RightLeg.End])
        {
            Assert.True((crouched.Positions[foot] - stood.Positions[foot]).Length < 0.01f * Metre, $"foot {foot} moved crouched");
            Assert.True((leaned.Positions[foot] - stood.Positions[foot]).Length < 0.01f * Metre, $"foot {foot} moved leaned");
        }
    }
}
