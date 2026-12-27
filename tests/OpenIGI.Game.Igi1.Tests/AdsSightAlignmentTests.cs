using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Player;
using OpenIGI.Game.Player.Aim;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

/// <summary>Every aimable weapon of Project I.G.I.'s, at its own stand pose, brought onto the eye's line of sight.</summary>
public sealed class AdsSightAlignmentTests
{
    private static readonly Lazy<WeaponTypeRegistry> Roster = new(static () =>
    {
        VirtualFileSystem fileSystem = new();
        fileSystem.RegisterDevice(new LocalFileDevice(GameData.RequireRoot()));
        ResourceRegistry resources = new(fileSystem);
        GameLoop loop = new(new ManualTimeSource());
        OpenIGI.Game.Flow.Igi1LevelTaskTypes.Register(loop.Types);
        OpenIGI.Game.Igi1.Igi1TaskTypes.Register(loop.Types);
        WeaponTypeRegistry roster = new();
        roster.Register(loop.Natives);
        roster.Load(fileSystem, resources, loop.Natives);
        return roster;
    });

    private static IEnumerable<AdsProfile> SightProfiles()
    {
        foreach (AdsProfile profile in AdsProfileTable.Igi1.Profiles.Where(static p => p.Kind == AdsKind.Sights))
        {
            yield return profile;
            if (profile.Replacement is { } replacement)
            {
                yield return replacement;
            }
        }
    }

    [RequiresGameDataFact]
    public void EveryAimedGunFiresOnTheCurrentViewAxisOrKeepsItsPelletPattern()
    {
        Vector3f forward = new(0f, 0.8f, 0.6f);
        Vector3f up = new(0f, -0.6f, 0.8f);
        foreach (string id in AdsProfileTable.Igi1.Profiles.Select(static p => p.ScriptId).Append("WEAPON_ID_DRAGUNOV"))
        {
            WeaponType weapon = Assert.Single(Roster.Value.Weapons, w => w.ScriptId == id);
            HeldGun gun = new(weapon);
            gun.Tick(true);
            GunFireResult shot = gun.Fire(true, default, forward, Vector3f.UnitX, up, new IgiRandom(42), onSights: true);
            Assert.True(shot.Fired, id);
            Assert.Equal(weapon.BulletsPerRound, shot.Projectiles.Count);
            if (weapon.BulletsPerRound == 1)
            {
                Assert.Equal(forward, Assert.Single(shot.Projectiles).Direction);
            }
            else
            {
                Assert.Contains(shot.Projectiles, p => p.Direction != forward);
            }
        }
    }

    [RequiresGameDataFact]
    public void EveryAimableWeaponIsInTheRosterAndItsSightsLandOnTheLineOfSight()
    {
        BoneAnimationSet set = BoneAnimationSet.Read(File.ReadAllBytes(
            Path.Combine(GameData.RequireRoot(), "common", "anims", "005.iff")));
        float unitsPerMetre = (float)WorldScene.UnitsPerMetre;
        foreach (AdsProfile profile in SightProfiles())
        {
            WeaponType weapon = Assert.Single(Roster.Value.Weapons, w => w.ScriptId == profile.ScriptId);
            BoneObject bones = new(set);
            Assert.NotNull(bones.Play(0, weapon.StandAnimation, loops: true));
            BonePose pose = bones.Pose(Matrix3f.Identity);
            Vector3f hold = bones.SampleRootMotion();
            int index = profile.SlideSights ? HumanAttachPoints.FirstPersonTertiary : HumanAttachPoints.FirstPersonWeapon;
            Vector3f bone = hold + pose.Positions[index];
            Matrix3f rotation = pose.Rotations[index];

            RigOffset move = SightAlignment.Reference(profile, set, weapon.StandAnimation);
            Vector3f rear = move.Apply(bone + RigOffset.Multiply(rotation, profile.RearSight * unitsPerMetre)) / unitsPerMetre;
            Vector3f front = move.Apply(bone + RigOffset.Multiply(rotation, profile.FrontSight * unitsPerMetre)) / unitsPerMetre;

            // On the axis to a tenth of a millimetre, the rear sight at the relief and the front sight beyond it.
            Assert.True(MathF.Abs(rear.X) < 1e-4f && MathF.Abs(rear.Z) < 1e-4f, $"{profile.ScriptId}'s rear sight sits at {rear}.");
            Assert.True(MathF.Abs(front.X) < 1e-4f && MathF.Abs(front.Z) < 1e-4f, $"{profile.ScriptId}'s front sight sits at {front}.");
            Assert.Equal(profile.EyeReliefMetres, rear.Y, 3);
            Assert.True(front.Y > rear.Y + 0.1f, $"{profile.ScriptId}'s front sight should stand well ahead of its rear.");

            // A sight laid on the axis must still be beyond the view model's near plane, or it would be clipped away.
            Assert.True(rear.Y > 0.05f, $"{profile.ScriptId}'s rear sight is inside the near plane.");
        }
    }

    [RequiresGameDataFact]
    public void ThroughTheSightsEveryFrameOfAShotKeepsBothSightsWhereTheRoundGoes()
    {
        BoneAnimationSet set = BoneAnimationSet.Read(File.ReadAllBytes(
            Path.Combine(GameData.RequireRoot(), "common", "anims", "005.iff")));
        float unitsPerMetre = (float)WorldScene.UnitsPerMetre;
        float thrownMost = 0f;
        foreach (AdsProfile profile in SightProfiles())
        {
            WeaponType weapon = Assert.Single(Roster.Value.Weapons, w => w.ScriptId == profile.ScriptId);
            RigOffset reference = SightAlignment.Reference(profile, set, weapon.StandAnimation);
            BoneObject bones = new(set);
            if (bones.Play(0, weapon.FireAnimation1) is null)
            {
                continue;
            }

            for (int tick = 0; tick < 12; tick++)
            {
                BonePose pose = bones.Pose(Matrix3f.Identity);
                Vector3f hold = bones.SampleRootMotion();
                int index = profile.SlideSights ? HumanAttachPoints.FirstPersonTertiary : HumanAttachPoints.FirstPersonWeapon;
                Vector3f bone = hold + pose.Positions[index];
                Matrix3f rotation = pose.Rotations[index];
                Vector3f rearSight = bone + RigOffset.Multiply(rotation, profile.RearSight * unitsPerMetre);
                Vector3f frontSight = bone + RigOffset.Multiply(rotation, profile.FrontSight * unitsPerMetre);

                // How far the clip throws the front sight off the line when the stand pose's move is kept.
                Vector3f thrown = reference.Apply(frontSight) / unitsPerMetre;
                thrownMost = MathF.Max(thrownMost, MathF.Max(MathF.Abs(thrown.X), MathF.Abs(thrown.Z)));

                RigOffset held = SightAlignment.Hold(profile, reference, hold, bone - hold, rotation);
                Vector3f rear = held.Apply(rearSight) / unitsPerMetre;
                Vector3f front = held.Apply(frontSight) / unitsPerMetre;
                string at = $"{profile.ScriptId} on tick {tick} of its shot";
                Assert.True(MathF.Abs(rear.X) < 1e-4f && MathF.Abs(rear.Z) < 1e-4f, $"{at}: the rear sight sits at {rear}.");
                Assert.True(MathF.Abs(front.X) < 1e-4f && MathF.Abs(front.Z) < 1e-4f, $"{at}: the front sight sits at {front}.");
                Assert.True(rear.Y > 0.05f, $"{at}: the rear sight is inside the near plane.");
                bones.Tick();
            }
        }

        // The shots must throw the weapon about, or there was nothing to hold.
        Assert.True(thrownMost > 0.002f, $"The fire clips threw a front sight at most {thrownMost} m off the line.");
    }
}
