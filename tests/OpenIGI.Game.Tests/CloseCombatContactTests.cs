using OpenIGI.Core.Numerics;
using OpenIGI.Formats;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Igi1;
using OpenIGI.TestSupport;
using Xunit;
using Xunit.Abstractions;

namespace OpenIGI.Game.Tests;

/// <summary>The moves' poses solved on the first game's human rig: the hands where the contacts put them.</summary>
public sealed class CloseCombatContactTests(ITestOutputHelper output)
{
    private const float Metre = 4096f;

    /// <summary>Nearby scenery redirects the collapse only after the two bodies have separated.</summary>
    [Fact]
    public void TheKnockOutFindsClearFloorWithoutMovingContact()
    {
        static bool Wall(Vector3d from, Vector3d to, out WorldRayHit hit)
        {
            hit = default;
            return to.Y > 0.8 * Metre;
        }

        Assert.Equal(0f, KnockOutFall.Turn(Vector3d.Zero, MathF.PI, Wall));
        float turn = KnockOutFall.Turn(Vector3d.Zero, 0f, Wall);
        Assert.True(Math.Abs(turn) > 0f);
        Vector3f end = CloseCombatFrame.ToWorld(turn, new Vector3f(0.45f, 1.72f, 0f));
        Assert.True(end.Y < 0.8f);
        float contact = CloseCombatTiming.Of(CloseCombatMove.KnockOut).NoiseFraction;
        Assert.Equal(0f, KnockOutFall.Progress(CloseCombatPhase.Hold, contact));
        Assert.Equal(KnockOutFall.Progress(CloseCombatPhase.Hold, 1f), KnockOutFall.Progress(CloseCombatPhase.Release, 0f), 5);
        Assert.Equal(1f, KnockOutFall.Progress(CloseCombatPhase.Release, 1f));
    }

    /// <summary>The human set read as a pack reads it carries every phase's attacker clip.</summary>
    [RequiresGameDataFact]
    public void TheHumanSetCarriesTheAttackerClips()
    {
        BoneAnimationSet set = HumanSet();

        foreach ((CloseCombatMove move, CloseCombatPhase phase) in CloseCombatChoreography.All())
        {
            Assert.True(set.TryGet(CloseCombatChoreography.ClipId(move, phase), out _), $"{move} {phase}");
            Assert.True(set.TryGet(CloseCombatChoreography.VictimClipId(move, phase), out _), $"victim {move} {phase}");
        }
    }

    /// <summary>The rig finder reads the first game's human rig as its hand-written map has it.</summary>
    [RequiresGameDataFact]
    public void TheRigFinderReadsTheHumanRig()
    {
        HumanRig? rig = HumanRigFinder.Find(HumanSet().Skeleton);

        Assert.NotNull(rig);
        Assert.Equal(
            new HumanRig(
                HumanRagdollProfile.Pelvis,
                HumanRagdollProfile.Spine,
                HumanRagdollProfile.UpperSpine,
                HumanRagdollProfile.Chest,
                HumanRagdollProfile.Head,
                new LimbChain(HumanRagdollProfile.LeftUpperArm, HumanRagdollProfile.LeftForearm, HumanRagdollProfile.LeftHand),
                new LimbChain(HumanRagdollProfile.RightUpperArm, HumanRagdollProfile.RightForearm, HumanRagdollProfile.RightHand),
                new LimbChain(HumanRagdollProfile.LeftThigh, HumanRagdollProfile.LeftShin, HumanRagdollProfile.LeftFoot),
                new LimbChain(HumanRagdollProfile.RightThigh, HumanRagdollProfile.RightShin, HumanRagdollProfile.RightFoot)),
            rig);
    }

    /// <summary>A pose taken back to local rotations evaluates to the same pose.</summary>
    [RequiresGameDataFact]
    public void LocalRotationsRoundTrip()
    {
        BoneAnimationSet set = HumanSet();
        set.TryGet(2, out BoneAnimation stand);
        BonePose pose = Pose(set, stand, 0f);
        BonePose again = BonePose.Evaluate(set.Skeleton, ContactClipBuilder.LocalRotations(pose), pose.Positions[0]);
        for (int bone = 0; bone < pose.BoneCount; bone++)
        {
            Assert.True((pose.Positions[bone] - again.Positions[bone]).Length < 2f, $"bone {bone}");
        }
    }

    /// <summary>The drag's clips are in the set, and dragging crouches the body with the hands low and in front, where a collar is held.</summary>
    [RequiresGameDataFact]
    public void DraggingCrouchesWithTheHandsLowInFront()
    {
        BoneAnimationSet set = HumanSet();
        foreach (BodyDragStage stage in Enum.GetValues<BodyDragStage>())
        {
            Assert.True(set.TryGet(CloseCombatChoreography.Drag(stage).Id, out _), stage.ToString());
        }

        set.TryGet(CloseCombatChoreography.Drag(BodyDragStage.Dragging).Id, out BoneAnimation clip);
        BonePose pose = Pose(set, clip, 0f);
        Vector3f hand = pose.Positions[HumanRagdollProfile.RightHand] / Metre;
        output.WriteLine($"drag pelvis {pose.Positions[0] / Metre} right hand {hand}");

        Assert.InRange(pose.Positions[0].Z / Metre, 0.45f, 0.85f);
        Assert.InRange(hand.Z, 0.1f, 0.8f);
        Assert.True(hand.Y > 0.15f, "the hands are in front of the body");
    }

    /// <summary>In the choke's hold the attacker kneels, the victim sits on the ground, and the attacker's hands are at the victim's neck.</summary>
    [RequiresGameDataFact]
    public void TheChokeHoldsTheNeck()
    {
        BoneAnimationSet set = HumanSet();
        ContactClipBuilder builder = Igi1CloseCombatClips.BuilderFor(set)!;
        BoneAnimation clip = builder.AttackerClip(CloseCombatMove.Choke, CloseCombatPhase.Hold);
        BonePose attacker = Pose(set, clip, 0f);
        BonePose rooted = builder.VictimPose(CloseCombatMove.Choke, CloseCombatPhase.Hold, 0f, Vector3f.Zero, out Vector3f hips);
        BonePose victim = Moved(rooted, hips);

        Vector3f neck = victim.Positions[HumanRagdollProfile.Head];
        Vector3f left = attacker.Positions[HumanRagdollProfile.LeftHand];
        Vector3f right = attacker.Positions[HumanRagdollProfile.RightHand];
        output.WriteLine($"attacker pelvis {attacker.Positions[0] / Metre} hands {left / Metre} {right / Metre}");
        output.WriteLine($"victim pelvis {victim.Positions[0] / Metre} head {neck / Metre}");
        foreach (int bone in new[] { 1, 2, 3, 4, 8, 10, 14, 16, 23, 24, 25, 28, 29, 30 })
        {
            output.WriteLine($"victim {OpenIGI.Game.Igi1.Physics.HumanRagdollProfile.NameOf(bone)} {victim.Positions[bone] / Metre}");
        }

        set.TryGet(2, out BoneAnimation standClip);
        BonePose stand = Pose(set, standClip, 0f);
        foreach (int bone in new[] { 0, 1, 2, 3, 4, 8, 14 })
        {
            output.WriteLine($"stand {OpenIGI.Game.Igi1.Physics.HumanRagdollProfile.NameOf(bone)} {stand.Positions[bone] / Metre} rest {set.Skeleton.RestTranslations[bone] / Metre}");
        }

        ContactPose wanted = ContactSheet.Named("choke_loop").Pose(ContactActor.Victim, 0f);
        output.WriteLine($"wanted pelvis {wanted.Pelvis} chest {wanted.Chest} head {wanted.Head} hips {wanted.LeftHip} {wanted.RightHip} feet {wanted.LeftFoot} {wanted.RightFoot}");

        Assert.InRange(attacker.Positions[0].Z / Metre, 0.25f, 0.65f);
        Assert.InRange(victim.Positions[0].Z / Metre, -0.05f, 0.25f);
        Assert.True((left - neck).Length / Metre < 0.3f, $"left hand {(left - neck).Length / Metre:0.00} m from the neck");
        Assert.True((right - neck).Length / Metre < 0.3f, $"right hand {(right - neck).Length / Metre:0.00} m from the neck");
    }

    /// <summary>
    /// The knockout solved on the rig: at the blow the attacker's right hand is on the back of the victim's head, and as the move lets
    /// go the victim lies on the ground in front of the attacker.
    /// </summary>
    [RequiresGameDataFact]
    public void TheKnockOutLandsOnTheBackOfTheHeadAndLaysTheBodyDown()
    {
        BoneAnimationSet set = HumanSet();
        ContactClipBuilder builder = Igi1CloseCombatClips.BuilderFor(set)!;
        ContactSegment hold = CloseCombatChoreography.Segment(CloseCombatMove.KnockOut, CloseCombatPhase.Hold);
        MotionTake take = Assert.IsType<MotionTake>(MotionLibrary.Current?.TryGet(hold.Sheet, out MotionTake? t) == true ? t : null);
        float blow = (take.First(MotionEventKind.Hit)!.Value.At - hold.From) / (hold.To - hold.From);

        BonePose attacker = Moved(builder.AttackerPose(CloseCombatMove.KnockOut, CloseCombatPhase.Hold, blow, out Vector3f root), root);
        BonePose victim = Moved(builder.VictimPose(CloseCombatMove.KnockOut, CloseCombatPhase.Hold, blow, Vector3f.Zero, out Vector3f hips), hips);
        Vector3f hand = attacker.Positions[HumanRagdollProfile.RightHand];
        Vector3f head = victim.Positions[HumanRagdollProfile.Head];
        output.WriteLine($"blow at {blow:0.00}: right hand {hand / Metre} head {head / Metre}");

        Vector3f gap = (head - hand) / Metre;
        const int RightFingertip = 19;
        Assert.True((attacker.Positions[RightFingertip] - hand).Length / Metre < 0.18f, "the glove stays closed");
        Assert.InRange(gap.Y, 0.08f, 0.16f);
        Assert.InRange(Math.Abs(gap.X), 0f, 0.05f);
        Assert.InRange(Math.Abs(gap.Z), 0f, 0.07f);

        BonePose reacting = builder.VictimPose(CloseCombatMove.KnockOut, CloseCombatPhase.Hold, 8f / 14f, Vector3f.Zero, out Vector3f reactingHips);
        Vector3f movedHead = reacting.Positions[HumanRagdollProfile.Head] + reactingHips;
        Assert.True(movedHead.Y > head.Y + (0.10f * Metre), "the head moves forward in the first three ticks after contact");

        BonePose laid = Moved(builder.VictimPose(CloseCombatMove.KnockOut, CloseCombatPhase.Release, 1f, Vector3f.Zero, out Vector3f rest), rest);
        output.WriteLine($"laid down: pelvis {laid.Positions[0] / Metre} head {laid.Positions[HumanRagdollProfile.Head] / Metre}");
        Assert.InRange(laid.Positions[0].Z / Metre, -0.05f, 0.35f);
        Assert.InRange(laid.Positions[HumanRagdollProfile.Head].Z / Metre, -0.05f, 0.35f);
        Assert.True(laid.Positions[0].Y > 0f, "the body lies in front of the attacker");
    }

    /// <summary>The actual player clip tracks the victim clock across phase changes and a mid-move restore.</summary>
    [RequiresGameDataFact]
    public void BothActorsSampleTheSameTakeOnEveryTick()
    {
        BoneAnimationSet set = HumanSet();
        foreach (CloseCombatMove move in new[] { CloseCombatMove.KnockOut, CloseCombatMove.Garrote, CloseCombatMove.GarroteLunge })
        {
            CheckClock(set, move);
        }
    }

    /// <summary>The shared frame turns through a wrap without an extra revolution.</summary>
    [Fact]
    public void PairedHeadingInterpolatesAcrossTheWrap()
    {
        float from = MathF.PI - .2f;
        float to = -MathF.PI + .2f;
        Matrix3f turn = SoldierFrameInterpolator.FrameTurn(Matrix3f.RotationZ(to), from, to, .5f);
        Assert.Equal(-1f, turn.M11, 5);
        Assert.Equal(0f, turn.M21, 5);
    }

    private static void CheckClock(BoneAnimationSet set, CloseCombatMove move)
    {
        SimulatedLadderBody body = new(set);
        CloseCombatBodyClip clip = new();
        PlayerCamera player = new();
        player.BeginCloseCombat(new CloseCombatOffer(new StandingTarget(), move, move), lethal: false);
        CloseCombatClock clock = Assert.IsType<CloseCombatClock>(player.CloseCombat.Clock);
        int hits = 0;
        for (int tick = 0; tick < 120 && player.CloseCombat.Busy; tick++)
        {
            Assert.True(clip.Tick(player, body));
            Assert.True(set.TryGet(body.Animation, out BoneAnimation animation));
            Assert.Equal(clock.Progress * animation.Duration, body.ClipTime, 4);
            CloseCombatMoments moments = player.CloseCombat.Tick(1f / 30f, Vector3d.Zero, 0f);
            if (moments.HasFlag(CloseCombatMoments.Noise))
            {
                hits++;
                ContactSegment segment = CloseCombatChoreography.Segment(move, clock.Phase);
                Assert.Equal(segment.ContactAt, segment.At(clock.Progress), 4);
            }
        }

        Assert.Equal(1, hits);
        Assert.Null(player.CloseCombat.Clock);
        player.CloseCombat.Restore(new StandingTarget(), move, CloseCombatPhase.Hold, 0.63f);
        Assert.True(clip.Tick(player, body));
        Assert.True(set.TryGet(body.Animation, out BoneAnimation restored));
        Assert.Equal(0.63f * restored.Duration, body.ClipTime, 4);
    }

    /// <summary>The approach moves the player, and one pose continues across both phase boundaries on either rig source.</summary>
    [RequiresGameDataFact]
    public void TheGarroteApproachesAStationaryGuardAndKeepsBothBodiesTogether()
    {
        BoneAnimationSet set = HumanSet();
        Assert.True(set.TryGet(2, out BoneAnimation stand));
        BonePose basePose = Pose(set, stand, 0f);
        ContactClipBuilder sheets = new(set.Skeleton, HumanRigFinder.Find(set.Skeleton)!,
            ContactClipBuilder.LocalRotations(basePose), basePose.Positions[0].Z, motion: null);
        foreach (ContactClipBuilder builder in new[] { Igi1CloseCombatClips.BuilderFor(set)!, sheets })
        {
            foreach (CloseCombatMove move in new[] { CloseCombatMove.Garrote, CloseCombatMove.GarroteLunge })
            {
                Vector3f start = builder.VictimStart(move);
                for (int tick = 0; tick <= 24; tick++)
                {
                    float t = tick / 24f;
                    builder.VictimPose(move, CloseCombatPhase.Align, t, Vector3f.Zero, out Vector3f hips);
                    Vector3f world = hips + builder.AttackerTravel(move, CloseCombatPhase.Align, t);
                    Assert.InRange((new Vector3f(world.X, world.Y, 0f) - start).Length, 0f, 1f);
                }

                float travel = builder.AttackerTravel(move, CloseCombatPhase.Align, 1f).Y / Metre;
                float largest = 0f;
                foreach (CloseCombatPhase phase in new[] { CloseCombatPhase.Hold, CloseCombatPhase.Release })
                {
                    CloseCombatPhase previous = phase - 1;
                    Assert.True(CloseCombatChoreography.ContinuesTake(
                        CloseCombatChoreography.ClipId(move, previous), CloseCombatChoreography.ClipId(move, phase)));
                    Vector3f end = builder.AttackerTravel(move, previous, 1f);
                    Assert.InRange((end - builder.AttackerTravel(move, phase, 0f)).Length, 0f, 1f);
                    for (int tick = 0; tick <= 72; tick++)
                    {
                        float t = tick / 72f;
                        BonePose actor = builder.AttackerPose(move, phase, t, out Vector3f root);
                        BonePose other = builder.VictimPose(move, phase, t, Vector3f.Zero, out Vector3f hips);
                        Vector3f hands = root + ((actor.Positions[HumanRagdollProfile.LeftHand] + actor.Positions[HumanRagdollProfile.RightHand]) * 0.5f);
                        Vector3f head = hips + other.Positions[HumanRagdollProfile.Head];
                        largest = Math.Max(largest, (hands - head).Length / Metre);
                    }
                }

                output.WriteLine($"{move} sheets={builder == sheets} travel={travel} max gap={largest}");
                Assert.True(travel > (move == CloseCombatMove.Garrote ? 0.35f : 1.4f));
                Assert.InRange(largest, 0f, 0.16f);
            }
        }
    }

    private sealed class StandingTarget : ICloseCombatTarget
    {
        public int Id => 1;
        public Vector3d Position => new(0, Metre, 0);
        public float Facing => 0f;
        public bool IsDown => false;
        public bool IsExempt => false;
        public bool PoseAllows => true;
        public void Seize(CloseCombatMove move) { }
        public void Hold(in CloseCombatHold hold) { }
        public void Finish(CloseCombatOutcome outcome, CloseCombatMove move, Vector3d attacker) { }
        public void Free() { }
    }

    private static BonePose Moved(BonePose pose, Vector3f by)
    {
        Vector3f[] positions = [.. pose.Positions.ToArray().Select(p => p + by)];
        return BonePose.FromBones(pose.Rotations, positions, pose.Parents);
    }

    private static BoneAnimationSet HumanSet()
    {
        Igi1CloseCombatClips.Register();
        return AnimationSetExtensions.Read(
            AssetFormatProfile.Igi1,
            File.ReadAllBytes(Path.Combine(GameData.RequireRoot(), "common", "anims", "000.iff")));
    }

    private static BonePose Pose(BoneAnimationSet set, BoneAnimation clip, float time)
    {
        BoneObject body = new(set);
        body.Play(0, clip.Id)?.SetTime(time);
        return body.Pose(null, body.SampleRootMotion());
    }
}
