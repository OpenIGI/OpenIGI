using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Formats.World;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Physics;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>
/// The ragdoll behaves like a body: hinges bend one way, nothing rolls past what a joint allows, the
/// muscles follow the death clip and then let go, and the real soldier rig is built the way a person is.
/// </summary>
public sealed class RagdollHumanTests
{
    [RequiresGameDataFact]
    public void ARunningGuardKeepsTheLivePoseAndStrideWhenTheDeathClipStarts()
    {
        BoneAnimationSet set = GuardAnimations();
        SoldierView view = new(new HumanSoldierTask { Model = "test", BoneHierarchy = set.Skeleton.Id }, set);
        view.PlaceAt(Vector3d.Zero, Matrix3f.RotationZ(MathF.PI / 2f));
        Assert.True(view.PlayStateAnimation(HumanSoldierClass.Soldier.RunAnimation, loops: true));
        for (int tick = 0; tick < 6; tick++)
        {
            view.Tick();
        }

        BonePose live = view.UnrotatedPose();
        float height = view.RootSample.Z;
        Vector3f stride = view.RootMotion();
        SoldierFall fall = SoldierFall.Capture(view, 100.0, droppedWeapon: true);
        view.Kill(SoldierDeath.ThrownBackwardsAnimation);

        Assert.Same(live, fall.LivingPose);
        Assert.NotSame(view.UnrotatedPose(), fall.LivingPose);
        Assert.Equal(height + 100.0, fall.Origin.Z);
        Assert.True(stride.Y > 100f);
        Assert.Equal(-stride.Y, fall.Velocity.X, 0.1);
        Assert.Equal(stride.X, fall.Velocity.Y, 0.1);
    }

    [RequiresGameDataFact]
    public void AStandingGuardReleasesTheGripAndCollapsesWithoutSpringingBackUp()
    {
        BoneAnimationSet set = GuardAnimations();
        MefModel model = RetailLevelOneGround.Models().First(m =>
            m.SkinInfluences.Length > 0 && m.HighestSkinBone is >= 20 and <= 32);
        RagdollSkeleton rig = RagdollSkeleton.Build(set.Skeleton, RagdollLimits.Measure(set), model);
        BoneObject bones = new(set);
        bones.Play(0, HumanSoldierClass.Soldier.FallbackStandAnimation, loops: true);
        for (int tick = 0; tick < 6; tick++)
        {
            bones.Tick();
        }

        RagdollWorld ground = RagdollWorld.Plane(0.0);
        foreach (Vector3d direction in new[] { Vector3d.UnitY, -Vector3d.UnitY })
        {
            Vector3d origin = new(0, 0, bones.SampleRootMotion().Z);
            RagdollBody body = RagdollBody.Seed(rig, bones.Pose(), origin, Matrix3f.Identity);
            Quaternion32 grip = body.OrientationOf(HumanRagdollProfile.LeftHand);
            RagdollImpulse.Apply(body, HumanRagdollProfile.Chest, direction,
                RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 1.0));

            double lowest = body.Centre.Z;
            for (int tick = 1; tick <= 75 && !body.IsAtRest; tick++)
            {
                body.Step(ground, substeps: 8, muscleTicks: 15);
                if (tick == 1)
                {
                    Quaternion32 hand = body.OrientationOf(HumanRagdollProfile.LeftHand);
                    Assert.True(MathF.Abs(Quaternion32.Dot(grip, hand)) > 0.98f);
                }

                if (tick == 12)
                {
                    Assert.True(body.PositionOf(HumanRagdollProfile.Pelvis).Z < 0.7 * WorldUnits.PerMetre);
                }

                lowest = Math.Min(lowest, body.Centre.Z);
                Assert.True(body.Centre.Z - lowest < 0.10 * WorldUnits.PerMetre);
            }

            Assert.True(body.IsValid && body.IsAtRest);
            Assert.True(body.PositionOf(HumanRagdollProfile.Head).Z < 0.25 * WorldUnits.PerMetre);
        }
    }

    [RequiresGameDataFact]
    public void GuardLimbsStayOutsideTheTrunkThroughoutTheDrawnFall()
    {
        BoneAnimationSet set = GuardAnimations();
        MefModel model = RetailLevelOneGround.Models().First(m =>
            m.SkinInfluences.Length > 0 && m.HighestSkinBone is >= 20 and <= 32);
        RagdollSkeleton rig = RagdollSkeleton.Build(set.Skeleton, RagdollLimits.Measure(set), model);
        RagdollWorld floor = RagdollWorld.Plane(0.0);
        HumanSoldierClass soldier = HumanSoldierClass.Soldier;
        int kneeling = soldier.States.AnimationOf(HumanSoldierStates.KneelingState);
        foreach (int clip in new[] { soldier.FallbackStandAnimation, soldier.WalkAnimation, soldier.RunAnimation, kneeling })
        {
            BoneObject bones = new(set);
            bones.Play(0, clip, loops: true);
            for (int tick = 0; tick < 6; tick++)
            {
                bones.Tick();
            }

            foreach (Vector3d direction in new[] { Vector3d.UnitY, -Vector3d.UnitY })
            {
                Vector3d origin = new(0, 0, bones.SampleRootMotion().Z);
                RagdollBody body = RagdollBody.Seed(rig, bones.Pose(), origin, Matrix3f.Identity);
                RagdollImpulse.Apply(body, HumanRagdollProfile.Chest, direction,
                    RagdollImpulse.MomentumOf(rig, WeaponCategory.Gun, 1.0));

                // Allow the initial rifle grip to release, then check every frame including
                // impact. Use the same fixed bone lengths that the skinned mesh will see.
                for (int tick = 1; tick <= 120 && !body.IsAtRest; tick++)
                {
                    body.Step(floor, substeps: 8, muscleTicks: 15);
                    if (tick >= 8)
                    {
                        CheckClearance(rig, body.Pose(), clip, tick);
                    }
                }

                Assert.True(body.IsValid && body.IsAtRest);
            }
        }
    }

    [RequiresGameDataFact]
    public void GuardForearmCapsulesReachTheSkinAtBothEnds()
    {
        BoneAnimationSet set = GuardAnimations();
        MefModel model = RetailLevelOneGround.Models().First(m =>
            m.SkinInfluences.Length > 0 && m.HighestSkinBone is >= 20 and <= 32);
        RagdollSkeleton rig = RagdollSkeleton.Build(set.Skeleton, RagdollLimits.Measure(set), model);
        foreach (int bone in new[] { HumanRagdollProfile.LeftForearm, HumanRagdollProfile.RightForearm })
        {
            RagdollBone shape = rig.BodyAt(rig.BodyOf(bone));
            int measured = 0;
            int covered = 0;
            for (int i = 0; i < model.BaseVertexCount; i++)
            {
                if (model.SkinInfluences[i].BoneIndex != bone)
                {
                    continue;
                }

                Vector3f offset = model.Vertices[i].Position - shape.Centre;
                float along = Math.Clamp(Vector3f.Dot(offset, shape.Aim), -shape.HalfLength, shape.HalfLength);
                float distance = (offset - (shape.Aim * along)).Length;
                measured++;
                if (distance <= shape.Radius + (0.01 * WorldUnits.PerMetre))
                {
                    covered++;
                }
            }

            Assert.True(measured > 0 && covered >= 0.9 * measured, $"Bone {bone} covers {covered}/{measured} vertices.");
        }
    }

    private static void CheckClearance(RagdollSkeleton rig, BonePose pose, int clip, int tick)
    {
        Vector3d Endpoint(int body, float sign)
        {
            int bone = rig.BoneOf(body);
            RagdollBone shape = rig.BodyAt(body);
            Vector3f local = shape.Centre + (shape.Aim * (sign * shape.HalfLength));
            Vector3f point = pose.Positions[bone] + RagdollSolver.Rotate(pose.Rotations[bone], local);
            return new Vector3d(point.X, point.Y, point.Z);
        }

        foreach (RagdollPair pair in rig.SelfCollisionPairs)
        {
            int a = pair.First;
            int b = pair.Second;
            RagdollBody.ClosestPoints(Endpoint(a, -1), Endpoint(a, 1), Endpoint(b, -1), Endpoint(b, 1),
                out Vector3d first, out Vector3d second);
            double overlap = rig.BodyAt(a).Radius + rig.BodyAt(b).Radius - Vector3d.Distance(first, second);
            Assert.True(overlap < 0.02 * WorldUnits.PerMetre,
                $"Clip {clip}, tick {tick}, bones {rig.BoneOf(a)} and {rig.BoneOf(b)} overlap by {overlap:F1} units.");
        }
    }

    private static BoneAnimationSet GuardAnimations() =>
        BoneAnimationSet.Read(File.ReadAllBytes(GameData.Resolve("common/anims/001.iff")));

    /// <summary>A knee bends backwards and never forwards or sideways, however hard the shin is shoved.</summary>
    /// <remarks>
    /// <b>The single most impossible-looking thing a corpse did.</b> The old limit was one symmetric cone
    /// about the rest pose, so a shin pushed forwards bent the knee the wrong way as far as it would the
    /// right way.
    /// </remarks>
    [Theory]
    [InlineData(0.0, 4000.0, 0.0)]
    [InlineData(4000.0, 0.0, 0.0)]
    [InlineData(-3000.0, -3000.0, 1000.0)]
    public void AKneeIsAHinge(double x, double y, double z)
    {
        RagdollSkeleton rig = HingedRig();
        RagdollBody body = RagdollRig.Standing(rig, new Vector3d(0.0, 0.0, 30_000.0));
        body.AddImpulse(RagdollRig.LeftShin, new Vector3d(x, y, z));

        for (int tick = 0; tick < 60; tick++)
        {
            body.Step(RagdollWorld.Empty, substeps: 8, 0.0);
            AssertHinge(rig, body, RagdollRig.LeftShin);
        }
    }

    /// <summary>An elbow is a hinge too, bending forwards.</summary>
    [Theory]
    [InlineData(0.0, -3000.0, 0.0)]
    [InlineData(0.0, 0.0, 3000.0)]
    public void AnElbowIsAHinge(double x, double y, double z)
    {
        RagdollSkeleton rig = HingedRig();
        RagdollBody body = RagdollRig.Standing(rig, new Vector3d(0.0, 0.0, 30_000.0));
        body.AddImpulse(RagdollRig.LeftForearm, new Vector3d(x, y, z));

        for (int tick = 0; tick < 60; tick++)
        {
            body.Step(RagdollWorld.Empty, substeps: 8, 0.0);
            AssertHinge(rig, body, RagdollRig.LeftForearm);
        }
    }

    /// <summary>A limb spun hard about its own length stops rolling where the joint's twist range ends.</summary>
    /// <remarks>The roll the old limit left free, and the source of the sweet-wrapper pinch in the skin.</remarks>
    [Fact]
    public void ALimbCannotRollPastItsTwistRange()
    {
        RagdollSkeleton rig = HingedRig();
        RagdollBody body = RagdollRig.Standing(rig, new Vector3d(0.0, 0.0, 30_000.0));
        int arm = rig.BodyOf(RagdollRig.LeftUpperArm);
        RagdollJoint link = JointOf(rig, arm);

        // A couple about the arm's own length: two equal and opposite pushes either side of it.
        Vector3d side = new(0.0, 0.0, 300.0);
        body.AddBodyImpulse(arm, new Vector3d(0.0, 3000.0, 0.0), side);
        body.AddBodyImpulse(arm, new Vector3d(0.0, -3000.0, 0.0), -side);

        for (int tick = 0; tick < 60; tick++)
        {
            body.Step(RagdollWorld.Empty, substeps: 8, 0.0);
            Quaternion32 parent = body.OrientationOf(rig.BoneOf(link.Parent));
            Quaternion32 child = body.OrientationOf(RagdollRig.LeftUpperArm);
            (float twist, _) = RagdollLimits.Decompose((parent.Conjugate() * child).Normalized(), link.TwistAxis);
            Assert.InRange(twist, link.TwistLow - 0.1f, link.TwistHigh + 0.1f);
        }
    }

    /// <summary>The muscles pull a joint towards the death clip while they last, and a limp body ignores it.</summary>
    [Fact]
    public void TheMusclesFollowTheClipAndThenLetGo()
    {
        RagdollSkeleton rig = HingedRig();
        BoneSkeleton skeleton = rig.Skeleton;

        // The clip: the left elbow bent a right angle, the way it bends.
        RagdollJoint elbow = JointOf(rig, rig.BodyOf(RagdollRig.LeftForearm));
        Quaternion32[] locals = new Quaternion32[skeleton.BoneCount];
        Array.Fill(locals, Quaternion32.Identity);
        locals[RagdollRig.LeftForearm] = Quaternion32.FromAxisAngle(elbow.BendAxis, MathF.PI / 2f);
        BonePose clip = BonePose.Evaluate(skeleton, locals);

        float Bend(RagdollBody body)
        {
            Matrix3f parent = BonePose.ToMatrix(body.OrientationOf(RagdollRig.LeftUpperArm));
            Matrix3f child = BonePose.ToMatrix(body.OrientationOf(RagdollRig.LeftForearm));
            Vector3f rest = RagdollSolver.Rotate(parent, elbow.TwistAxis);
            Vector3f along = RagdollSolver.Rotate(child, elbow.TwistAxis);
            return MathF.Acos(Math.Clamp(Vector3f.Dot(rest, along), -1f, 1f));
        }

        RagdollBody driven = RagdollRig.Standing(rig, new Vector3d(0.0, 0.0, 30_000.0));
        RagdollBody limp = RagdollRig.Standing(rig, new Vector3d(0.0, 0.0, 30_000.0));
        for (int tick = 0; tick < 10; tick++)
        {
            driven.Step(RagdollWorld.Empty, substeps: 8, 0.0, clip, muscleTicks: 60.0);
            limp.Step(RagdollWorld.Empty, substeps: 8, 0.0, clip, muscleTicks: 0.0);
        }

        Assert.True(Bend(driven) > 1.0f, $"The driven elbow only bent {Bend(driven):F2} rad.");
        Assert.True(Bend(limp) < 0.2f, $"The limp elbow bent {Bend(limp):F2} rad on its own.");
    }

    /// <summary>Carried bones ride their body: a hand moves with its forearm and keeps its own turn.</summary>
    [Fact]
    public void ACarriedBoneRidesItsBody()
    {
        RagdollSkeleton rig = HingedRig();
        Assert.False(rig.IsSimulated(RagdollRig.LeftHand));
        Assert.Equal(rig.BodyOf(RagdollRig.LeftForearm), rig.BodyOf(RagdollRig.LeftHand));

        RagdollBody body = RagdollRig.Standing(rig, new Vector3d(0.0, 0.0, 30_000.0));
        body.AddImpulse(RagdollRig.LeftForearm, new Vector3d(0.0, 2000.0, 0.0));
        for (int tick = 0; tick < 20; tick++)
        {
            body.Step(RagdollWorld.Empty, substeps: 8, 0.0);
        }

        Quaternion32 forearm = body.OrientationOf(RagdollRig.LeftForearm);
        Quaternion32 hand = body.OrientationOf(RagdollRig.LeftHand);
        Assert.True(MathF.Abs(Quaternion32.Dot(forearm, hand)) > 0.9999f, "The hand turned against its forearm.");

        Vector3f reach = RagdollSolver.Rotate(BonePose.ToMatrix(forearm), rig.Skeleton.RestTranslations[RagdollRig.LeftHand]);
        Vector3d expected = body.PositionOf(RagdollRig.LeftForearm) + new Vector3d(reach.X, reach.Y, reach.Z);
        Assert.True(Vector3d.Distance(expected, body.PositionOf(RagdollRig.LeftHand)) < 1.0);
    }

    /// <summary>The real soldier rig is recognised and built as a body: sixteen parts weighing what a person's do.</summary>
    [RequiresGameDataFact]
    public void TheSoldierRigIsBuiltAsABody()
    {
        (BoneAnimationSet set, MefModel model) = Soldier();
        Assert.True(HumanRagdollProfile.Matches(set.Skeleton));

        RagdollSkeleton rig = RagdollSkeleton.Build(set.Skeleton, RagdollLimits.Measure(set), model);
        Assert.True(rig.Profile.IsHuman);
        Assert.Equal(16, rig.BodyCount);

        double total = 0.0;
        for (int part = 0; part < rig.BodyCount; part++)
        {
            total += 1.0 / rig.BodyAt(part).InverseMass;
        }

        Assert.Equal(RagdollSkeleton.BodyMassInKilograms, total, 1e-3);

        // A hand a fortieth of the chest, as a person's is -- not the quarter-for-quarter the old
        // conditioning squeezed every neighbour into.
        double chest = 1.0 / rig.BodyAt(rig.BodyOf(HumanRagdollProfile.Chest)).InverseMass;
        double hand = 1.0 / rig.BodyAt(rig.BodyOf(HumanRagdollProfile.LeftHand)).InverseMass;
        Assert.InRange(chest / hand, 30.0, 40.0);

        // The chest's capsule lies across the body and is a ribcage's depth, not a 4 cm stick.
        RagdollBone ribs = rig.BodyAt(rig.BodyOf(HumanRagdollProfile.Chest));
        Assert.Equal(Vector3f.UnitX, ribs.Aim);
        Assert.InRange(ribs.Radius / 4096.0, 0.08, 0.25);
        Assert.True(ribs.HalfLength > 0f);

        // A thigh is thicker than a forearm.
        float thigh = rig.BodyAt(rig.BodyOf(HumanRagdollProfile.LeftThigh)).Radius;
        float forearm = rig.BodyAt(rig.BodyOf(HumanRagdollProfile.LeftForearm)).Radius;
        Assert.True(thigh > forearm, $"thigh {thigh:F0}, forearm {forearm:F0}");

        // Both knees and both elbows are hinges.
        foreach (int bone in (int[])[HumanRagdollProfile.LeftShin, HumanRagdollProfile.RightShin, HumanRagdollProfile.LeftForearm, HumanRagdollProfile.RightForearm])
        {
            Assert.Equal(RagdollJointKind.Hinge, JointOf(rig, rig.BodyOf(bone)).Kind);
        }
    }

    /// <summary>A soldier dropped on his back stays on his back, rather than rolling like a log.</summary>
    [RequiresGameDataFact]
    public void ASoldierOnHisBackDoesNotRoll()
    {
        (BoneAnimationSet set, MefModel model) = Soldier();
        RagdollSkeleton rig = RagdollSkeleton.Build(set.Skeleton, RagdollLimits.Measure(set), model);

        // Face up: the model's forward (+Y) turned to the sky.
        Matrix3f onBack = BonePose.ToMatrix(Quaternion32.FromAxisAngle(Vector3f.UnitX, MathF.PI / 2f));
        RagdollBody body = RagdollBody.Seed(rig, Rest(set.Skeleton), new Vector3d(0.0, 0.0, 1_600.0), onBack);
        body.AddImpulse(HumanRagdollProfile.Chest, new Vector3d(600.0, 0.0, 0.0));

        RagdollWorld plane = RagdollWorld.Plane(0.0);
        for (int tick = 0; tick < 300 && !body.IsAtRest; tick++)
        {
            body.Step(plane, substeps: 8);
        }

        Vector3f facing = RagdollSolver.Rotate(BonePose.ToMatrix(body.OrientationOf(HumanRagdollProfile.Chest)), Vector3f.UnitY);
        Assert.True(facing.Z > 0.8f, $"The chest ended up facing {facing}.");
    }

    [RequiresGameDataFact]
    public void HittingTheOtherHandKeepsBothArmsMovingUntilTheySettle()
    {
        (BoneAnimationSet set, MefModel model) = Soldier();
        RagdollSkeleton rig = RagdollSkeleton.Build(set.Skeleton, RagdollLimits.Measure(set), model);
        Matrix3f onBack = BonePose.ToMatrix(Quaternion32.FromAxisAngle(Vector3f.UnitX, MathF.PI / 2f));
        RagdollBody body = RagdollBody.Seed(rig, Rest(set.Skeleton), new Vector3d(0, 0, 1_600), onBack);
        RagdollWorld plane = RagdollWorld.Plane(0);
        void Settle()
        {
            for (int tick = 0; tick < RagdollBody.MaximumActiveTicks && !body.IsAtRest; tick++)
            {
                body.Step(plane, substeps: 8);
            }

            Assert.True(body.IsValid && body.IsAtRest);
        }

        Settle();
        const int left = HumanRagdollProfile.LeftHand;
        const int right = HumanRagdollProfile.RightHand;
        Vector3d pelvis = body.PositionOf(HumanRagdollProfile.Pelvis);
        Vector3d rightStart = body.PositionOf(right);
        RagdollImpulse.HitCorpse(body, left, body.PositionOf(left), Vector3d.UnitZ, WeaponCategory.Gun, 1, 1);
        body.Step(plane, substeps: 8);
        Vector3d leftMoving = body.PositionOf(left);
        Assert.Equal(rightStart, body.PositionOf(right));
        RagdollImpulse.HitCorpse(body, right, rightStart, Vector3d.UnitZ, WeaponCategory.Gun, 1, 1);
        body.Step(plane, substeps: 8);

        Assert.True(Vector3d.Distance(leftMoving, body.PositionOf(left)) > 0.01 * RagdollImpulse.UnitsPerMetre);
        Assert.True(Vector3d.Distance(rightStart, body.PositionOf(right)) > 0.01 * RagdollImpulse.UnitsPerMetre);
        Settle();
        Assert.Equal(pelvis, body.PositionOf(HumanRagdollProfile.Pelvis));
    }

    /// <summary>A soldier's knees never bend forwards as he falls, whichever way he is pushed.</summary>
    [RequiresGameDataFact]
    public void ASoldiersKneesAreHinges()
    {
        (BoneAnimationSet set, MefModel model) = Soldier();
        RagdollSkeleton rig = RagdollSkeleton.Build(set.Skeleton, RagdollLimits.Measure(set), model);
        foreach (Vector3d push in (Vector3d[])[new(0.0, 900.0, 0.0), new(0.0, -900.0, 0.0), new(900.0, 0.0, 0.0)])
        {
            RagdollBody body = RagdollBody.Seed(rig, Rest(set.Skeleton), new Vector3d(0.0, 0.0, 4_000.0), Matrix3f.Identity);
            body.AddImpulse(HumanRagdollProfile.LeftShin, push);
            body.AddImpulse(HumanRagdollProfile.RightShin, push);

            RagdollWorld plane = RagdollWorld.Plane(0.0);
            for (int tick = 0; tick < 150 && !body.IsAtRest; tick++)
            {
                body.Step(plane, substeps: 8);
                AssertHinge(rig, body, HumanRagdollProfile.LeftShin);
                AssertHinge(rig, body, HumanRagdollProfile.RightShin);
            }
        }
    }

    // The test rig with a person's joints: hinged elbows and knees, everything else a ball.
    /// <summary>
    /// A body hung by one hand is held up by a grip that can lift it and slides down out of one that cannot, which pulls no
    /// harder upwards than its limit.
    /// </summary>
    [Theory]
    [InlineData(RagdollBody.LimbGripLift, -0.05, 0.05)]
    [InlineData(300.0, 1.0, double.PositiveInfinity)]
    public void AGripLiftsNoHarderThanItMay(double lift, double fewestMetres, double mostMetres)
    {
        RagdollSkeleton rig = HingedRig();
        RagdollBody body = RagdollRig.Standing(rig, new Vector3d(0.0, 0.0, 30_000.0));
        Vector3d hand = body.PositionOf(RagdollRig.LeftHand);

        for (int tick = 0; tick < 45; tick++)
        {
            body.Pin(RagdollRig.LeftHand, hand, lift);
            body.Step(RagdollWorld.Empty, substeps: 8);
        }

        double dropped = (hand.Z - body.PositionOf(RagdollRig.LeftHand).Z) / RagdollImpulse.UnitsPerMetre;
        Assert.InRange(dropped, fewestMetres, mostMetres);
    }

    /// <summary>
    /// An elbow bent past its stop is put back at once in a body lying free, and eased back on a spring in one being dragged,
    /// so a limb that snags gives rather than kicks.
    /// </summary>
    [Fact]
    public void AHeldBodysLimitsGiveAndComeBack()
    {
        RagdollSkeleton rig = HingedRig();
        RagdollBody free = BentElbow(rig, -0.6f);
        RagdollBody held = BentElbow(rig, -0.6f);
        Vector3d pelvis = held.PositionOf(RagdollRig.Pelvis);
        Assert.True(PastStop(rig, held, RagdollRig.LeftForearm) > 0.4, "The elbow was not seeded past its stop.");

        for (int tick = 0; tick < 30; tick++)
        {
            held.Pin(RagdollRig.Pelvis, pelvis, RagdollBody.HeadGripLift);
            free.Step(RagdollWorld.Empty, substeps: 8, 0.0);
            held.Step(RagdollWorld.Empty, substeps: 8, 0.0);
            if (tick == 0)
            {
                Assert.True(PastStop(rig, free, RagdollRig.LeftForearm) < 0.02, "A free body's elbow was not put back at once.");
                Assert.True(PastStop(rig, held, RagdollRig.LeftForearm) > 0.08, "A held body's elbow was put back as hard as a free one's.");
            }
        }

        Assert.True(PastStop(rig, held, RagdollRig.LeftForearm) < 0.02, "A held body's elbow did not come back inside its range.");
    }

    private static RagdollBody BentElbow(RagdollSkeleton rig, float angle)
    {
        RagdollJoint link = JointOf(rig, rig.BodyOf(RagdollRig.LeftForearm));
        Quaternion32[] locals = new Quaternion32[rig.Skeleton.BoneCount];
        Array.Fill(locals, Quaternion32.Identity);
        locals[RagdollRig.LeftForearm] = Quaternion32.FromAxisAngle(link.BendAxis, angle);
        return RagdollBody.Seed(rig, BonePose.Evaluate(rig.Skeleton, locals), new Vector3d(0.0, 0.0, 30_000.0), Matrix3f.Identity);
    }

    // How far a hinge is bent past either end of its range, in radians.
    private static double PastStop(RagdollSkeleton rig, RagdollBody body, int bone)
    {
        RagdollJoint link = JointOf(rig, rig.BodyOf(bone));
        int above = rig.Skeleton.Parents[bone];
        Matrix3f parent = BonePose.ToMatrix(body.OrientationOf(above));
        Matrix3f child = BonePose.ToMatrix(body.OrientationOf(bone));
        Vector3f hinge = RagdollSolver.Rotate(parent, link.BendAxis);
        Vector3f rest = RagdollSolver.Rotate(parent, link.TwistAxis);
        Vector3f along = RagdollSolver.Rotate(child, link.TwistAxis);
        float bend = MathF.Atan2(Vector3f.Dot(Vector3f.Cross(rest, along), hinge), Vector3f.Dot(rest, along));
        return Math.Max(0.0, Math.Max(link.BendLow - bend, bend - link.BendHigh));
    }

    private static RagdollSkeleton HingedRig()
    {
        static float Rad(float degrees) => degrees * MathF.PI / 180f;
        static RagdollJointSpec Ball(float swing, float twist) => new(RagdollJointKind.Ball, Rad(swing), -Rad(twist), Rad(twist));
        static RagdollJointSpec Hinge(float high, Vector3f toward) =>
            new(RagdollJointKind.Hinge, 0f, 0f, 0f, Rad(-3f), Rad(high), toward);

        Vector3f forwards = new(0f, 1f, 0f);
        Vector3f backwards = new(0f, -1f, 0f);
        (RagdollBodySpec, RagdollJointSpec)[] table =
        [
            (new(RagdollRig.Pelvis, "pelvis", 0.15, RagdollShapeAxis.AlongBone), Ball(0f, 0f)),
            (new(RagdollRig.Spine, "spine", 0.15, RagdollShapeAxis.AlongBone), Ball(25f, 15f)),
            (new(RagdollRig.Chest, "chest", 0.25, RagdollShapeAxis.AlongBone), Ball(25f, 20f)),
            (new(RagdollRig.LeftUpperArm, "L upper arm", 0.03, RagdollShapeAxis.AlongBone), Ball(85f, 60f)),
            (new(RagdollRig.LeftForearm, "L forearm", 0.025, RagdollShapeAxis.AlongBone), Hinge(145f, forwards)),
            (new(RagdollRig.RightUpperArm, "R upper arm", 0.03, RagdollShapeAxis.AlongBone), Ball(85f, 60f)),
            (new(RagdollRig.RightForearm, "R forearm", 0.025, RagdollShapeAxis.AlongBone), Hinge(145f, forwards)),
            (new(RagdollRig.LeftThigh, "L thigh", 0.1, RagdollShapeAxis.AlongBone), Ball(70f, 25f)),
            (new(RagdollRig.LeftShin, "L shin", 0.07, RagdollShapeAxis.AlongBone), Hinge(140f, backwards)),
            (new(RagdollRig.RightThigh, "R thigh", 0.1, RagdollShapeAxis.AlongBone), Ball(70f, 25f)),
            (new(RagdollRig.RightShin, "R shin", 0.07, RagdollShapeAxis.AlongBone), Hinge(140f, backwards)),
        ];

        BoneSkeleton skeleton = RagdollRig.Skeleton();
        string[] names = [.. Enumerable.Range(0, skeleton.BoneCount).Select(bone => $"{bone}")];
        RagdollProfile profile = new([.. table.Select(row => row.Item1)], [.. table.Select(row => row.Item2)], names, isHuman: false);
        return RagdollSkeleton.Build(skeleton, profile: profile);
    }

    private static RagdollJoint JointOf(RagdollSkeleton rig, int body) =>
        rig.Joints.Single(joint => joint.Child == body);

    // A hinge holds its axis to its parent's and bends only the one way, within a little give.
    private static void AssertHinge(RagdollSkeleton rig, RagdollBody body, int bone)
    {
        RagdollJoint link = JointOf(rig, rig.BodyOf(bone));
        Assert.Equal(RagdollJointKind.Hinge, link.Kind);

        int above = rig.Skeleton.Parents[bone];
        Matrix3f parent = BonePose.ToMatrix(body.OrientationOf(above));
        Matrix3f child = BonePose.ToMatrix(body.OrientationOf(bone));
        Vector3f hinge = RagdollSolver.Rotate(parent, link.BendAxis);
        Vector3f own = RagdollSolver.Rotate(child, link.BendAxis);
        Vector3f rest = RagdollSolver.Rotate(parent, link.TwistAxis);
        Vector3f along = RagdollSolver.Rotate(child, link.TwistAxis);

        float misaligned = MathF.Acos(Math.Clamp(Vector3f.Dot(hinge, own), -1f, 1f));
        float bend = MathF.Atan2(Vector3f.Dot(Vector3f.Cross(rest, along), hinge), Vector3f.Dot(rest, along));
        Assert.True(misaligned < 0.2f, $"Bone {bone}'s hinge came {misaligned:F2} rad out of line.");
        Assert.InRange(bend, link.BendLow - 0.15f, link.BendHigh + 0.15f);
    }

    private static BonePose Rest(BoneSkeleton skeleton)
    {
        Quaternion32[] locals = new Quaternion32[skeleton.BoneCount];
        Array.Fill(locals, Quaternion32.Identity);
        return BonePose.Evaluate(skeleton, locals);
    }

    /// <summary>A rig measured from no points is the rig guessed without a model; a point on a bone the skeleton lacks is skipped.</summary>
    [RequiresGameDataFact]
    public void AMeasuredRigSkipsPointsOnBonesItHasNot()
    {
        (BoneAnimationSet set, _) = Soldier();
        RagdollLimits limits = RagdollLimits.Measure(set);
        RagdollSkeleton guessed = RagdollSkeleton.Build(set.Skeleton, limits);

        RagdollSkeleton unmeasured = RagdollSkeleton.BuildMeasured(set.Skeleton, [], limits);
        RagdollSkeleton strays = RagdollSkeleton.BuildMeasured(
            set.Skeleton, [(-1, new Vector3f(1f, 2f, 3f)), (set.Skeleton.BoneCount, new Vector3f(4f, 5f, 6f))], limits);

        Assert.Equal(guessed.BodyCount, unmeasured.BodyCount);
        for (int body = 0; body < guessed.BodyCount; body++)
        {
            Assert.Equal(guessed.BodyAt(body).Radius, unmeasured.BodyAt(body).Radius);
            Assert.Equal(guessed.BodyAt(body).Radius, strays.BodyAt(body).Radius);
        }
    }

    private static (BoneAnimationSet Set, MefModel Model) Soldier()
    {
        BoneAnimationSet set = BoneAnimationSet.Read(File.ReadAllBytes(
            Path.Combine(GameData.RequireRoot(), "common", "anims", "000.iff")));
        MefModel model = RetailLevelOneGround.Models().First(m =>
            m.SkinInfluences.Length > 0 && m.HighestSkinBone is >= 20 and <= 32);
        return (set, model);
    }
}
