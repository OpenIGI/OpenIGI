using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.Weapons;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.Replays;
using OpenIGI.Game.Saves;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Net;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Bullet contacts and the lifetime of a shot light.</summary>
[Collection(ExperienceSettings.Name)]
public sealed class LampDamageTests : IDisposable
{
    private static readonly WorldPlacement Lamp = new(new(0, 0, 3), Matrix3f.Identity,
        new("207_01_1", default, default), null!, null!, "building", null!);
    private static readonly LightFixture Tube = new("tube", new(0, 0, 3), 9, Vector3f.One, 0.2f, 0.81f, 2,
        -Vector3f.UnitZ, Vector3f.UnitX, 0.8f, 0.06f) { SourceKey = LightFixture.KeyOf(Lamp) };
    private static readonly WorldRayHit Glass = new(Tube.Position * WorldScene.UnitsPerMetre, -Vector3f.UnitZ, 0);

    /// <summary>Pin the gameplay rule without consulting or changing the renderer.</summary>
    public LampDamageTests() => GameplayCVars.LampDamage.Override(true);

    /// <inheritdoc/>
    public void Dispose() => GameplayCVars.LampDamage.ClearOverride();

    [Fact]
    public void VanillaNeverDamagesOrDrawsRandomNumbers()
    {
        GameplayCVars.LampDamage.Override(false);
        LampSwitchboard board = new([Tube]);
        IgiRandom random = new();
        Igi1LampDamage damage = new([Tube], random);
        Assert.False(damage.TryShoot(Lamp, Glass, out _));
        Assert.Equal(new IgiRandom().NextRaw(), random.NextRaw());
        Assert.True(board.IsUntouched);
        Assert.Equal(0, board.Revision);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void FirstHitSetsDurabilityAndOnlyResetCanRestoreShatteredGlass(int hits)
    {
        LampSwitchboard board = new([Tube]);
        Igi1LampDamage damage = new([Tube], new IgiRandom((uint)(hits - 1), 0, 0));
        for (int i = 1; i <= hits; i++)
        {
            Assert.True(damage.TryShoot(Lamp, Glass, out LampHit hit));
            board.Synchronize(damage.Conditions);
            Assert.Equal(i == hits, hit.Destroyed);
            Assert.Equal(hit.Destroyed, damage.IsFrameRemoved(Lamp));
            if (!hit.Destroyed)
            {
                Assert.Equal(LampMode.Broken, board.ModeOf(0));
                Assert.True(board.IsFaulty(0));
                board.Update(0.05f);
                Assert.True(board.LevelOf(0) < 1f);
            }
        }

        Assert.True(board.IsDestroyed(0));
        Assert.Equal(0f, board.LevelOf(0));
        Assert.False(damage.TryShoot(Lamp, Glass, out _));
        board.SetSupply(0, false);
        board.SetSupply(0, true);
        board.SetSupplyImmediately(0, true);
        Assert.Equal(LampMode.Off, board.Switch(0));
        Assert.Equal(LampMode.Off, board.Break(0));
        board.Update(0.05f);
        Assert.Equal(0f, board.LevelOf(0));
        damage.ResetToLevelStart(null);
        board.Reset();
        Assert.True(board.IsUntouched);
        Assert.False(board.IsDestroyed(0));
        Assert.False(damage.IsFrameRemoved(Lamp));
        Assert.Equal(1f, board.LevelOf(0));
    }

    [Fact]
    public void EmbeddedLightLeavesTheSurroundingModelInPlace()
    {
        WorldPlacement garage = Lamp with { Instance = new("410_02_1", default, default) };
        Igi1LampDamage damage = new([Tube with { SourceKey = LightFixture.KeyOf(garage) }], new IgiRandom(0, 0, 0));
        Assert.True(damage.TryShoot(garage, Glass, out LampHit hit));
        Assert.True(hit.Destroyed);
        Assert.False(damage.IsFrameRemoved(garage));
    }

    [Fact]
    public void VendingMachineOnlyFlickersWhileNearbyTubeStillBreaks()
    {
        WorldPlacement machine = Lamp with { Instance = new("214_01_1", default, default) };
        LightFixture advert = Tube with { Texture = "214_01_1", SourceKey = LightFixture.KeyOf(machine) };
        LampSwitchboard board = new([advert, Tube]);
        Igi1LampDamage damage = new([advert, Tube], new IgiRandom(0, 0, 0));
        for (int i = 0; i < 5; i++)
        {
            Assert.True(damage.TryShoot(machine, Glass, out LampHit panel));
            board.Synchronize(damage.Conditions);
            Assert.True(panel.FlickerOnly);
            Assert.False(panel.Destroyed);
            Assert.Equal(LampMode.Broken, board.ModeOf(0));
            board.Update(0.05f);
        }

        Assert.True(board.LevelOf(0) < 1f);
        Assert.True(damage.TryShoot(Lamp, Glass, out LampHit hit));
        board.Synchronize(damage.Conditions);
        Assert.False(hit.FlickerOnly);
        Assert.Equal(1, hit.Index);
        Assert.True(board.IsDestroyed(1));
        Assert.True(board.IsFaulty(0));
        Assert.False(board.IsDestroyed(0));
    }

    [Fact]
    public void UnrelatedGlassExitsAndTerrainCannotDamageALampAtTheSamePoint()
    {
        LampSwitchboard board = new([Tube]);
        IgiRandom random = new();
        Igi1LampDamage damage = new([Tube], random);
        WorldPlacement window = Lamp with { Instance = new("window", default, default) };
        Assert.False(damage.TryShoot(window, Glass, out _));
        Assert.False(damage.TryShoot(Lamp, Glass with { IsExit = true }, out _));
        Assert.False(damage.TryShoot(Lamp, Glass with { OnTerrain = true }, out _));
        Assert.True(board.IsUntouched);
        Assert.Equal(new IgiRandom().NextRaw(), random.NextRaw());
    }

    [Fact]
    public void OverlappingLampsOnlyDamageThePlacementHitEvenAfterItShatters()
    {
        WorldPlacement other = Lamp with { Position = Lamp.Position + (Vector3d.UnitX * 0.1) };
        LightFixture neighbour = Tube with { Position = other.Position, SourceKey = LightFixture.KeyOf(other) };
        LampSwitchboard board = new([neighbour, Tube]);
        WorldRayHit contact = Glass with { Position = other.Position * WorldScene.UnitsPerMetre };
        Igi1LampDamage damage = new([neighbour, Tube], new IgiRandom(0, 0, 0));
        Assert.True(damage.TryShoot(Lamp, contact, out LampHit hit));
        board.Synchronize(damage.Conditions);
        Assert.Equal(1, hit.Index);
        Assert.Equal(other.Position, hit.Point);
        Assert.Equal(-Vector3d.UnitZ, hit.Normal);
        Assert.True(hit.Destroyed);
        Assert.True(damage.IsFrameRemoved(Lamp));
        Assert.False(damage.IsFrameRemoved(other));
        Assert.False(damage.TryShoot(Lamp, contact, out _));
        Assert.Equal(LampMode.On, board.ModeOf(0));
        Assert.Equal(1f, board.LevelOf(0));
    }

    [Fact]
    public void Saving_and_replication_preserve_partial_durability_and_the_next_glass_draw()
    {
        WorldPlacement other = Lamp with { Position = Lamp.Position + Vector3d.UnitX };
        LightFixture neighbour = Tube with { Position = other.Position, SourceKey = LightFixture.KeyOf(other) };
        WorldPlacement[] placements = [Lamp, other];
        Igi1LampDamage source = new([Tube, neighbour], 1, placements);
        Igi1LampDamage loaded = new([neighbour, Tube], 2, placements);
        Igi1LampDamage mirrored = new([neighbour, Tube], 3, placements);
        SaveContext original = new() { Version = 1, Sections = [source.SaveSection] };
        SaveContext restored = new() { Version = 1, Sections = [loaded.SaveSection] };
        GameTask root = new TaskTree(new TaskTypeRegistry()).Root;
        string intact = SaveScript.Create(root, original.Info(1, 0), original)!;
        Assert.Equal("SaveGameInfo(1, 1, 0);\r\nBreakScript();\r\n", intact);

        Assert.True(source.TryShoot(Lamp, Glass, out LampHit first));
        Assert.False(first.Destroyed);
        string partial = SaveScript.Create(root, original.Info(1, 0), original)!;
        Assert.True(SaveScript.Load(partial, root, restored).IsValid);
        Assert.Equal(1, Assert.Single(loaded.Conditions).Index);

        BitWriter packet = new(32);
        source.WriteLevel(packet);
        BitReader reader = new(packet.AsSpan());
        mirrored.ReadLevel(ref reader);
        Assert.Equal(loaded.Conditions, mirrored.Conditions);
        foreach (WorldPlacement placement in placements)
        {
            for (int i = 0; i < 4 && !source.IsFrameRemoved(placement); i++)
            {
                Assert.True(source.TryShoot(placement, Glass, out LampHit expected));
                Assert.True(loaded.TryShoot(placement, Glass, out LampHit saved));
                Assert.True(mirrored.TryShoot(placement, Glass, out LampHit sent));
                Assert.Equal(expected.Destroyed, saved.Destroyed);
                Assert.Equal(expected.Destroyed, sent.Destroyed);
            }

            Assert.True(loaded.IsFrameRemoved(placement));
            Assert.True(mirrored.IsFrameRemoved(placement));
        }

        // A truncated update is not a request to bring the glass back.
        BitReader truncated = new(packet.AsSpan()[..^1]);
        mirrored.ReadLevel(ref truncated);
        Assert.True(mirrored.IsFrameRemoved(Lamp));
        Assert.True(SaveScript.Load(intact, root, restored).IsValid);
        Assert.Empty(loaded.Conditions);
        Assert.False(loaded.IsFrameRemoved(Lamp));
        Assert.Equal(intact, SaveScript.Create(root, restored.Info(1, 0), restored));
    }

    [Fact]
    public void Replay_digest_tracks_damage_and_keeps_untouched_level_checksums()
    {
        Igi1LampDamage damage = new([Tube], 1, [Lamp]);
        SimulationHash intact = new();
        damage.Fold(ref intact);
        Assert.Equal(new SimulationHash().Value, intact.Value);
        Assert.True(damage.TryShoot(Lamp, Glass, out _));
        SimulationHash broken = new();
        damage.Fold(ref broken);
        Assert.NotEqual(intact.Value, broken.Value);
        damage.ResetToLevelStart(null);
        SimulationHash reset = new();
        damage.Fold(ref reset);
        Assert.Equal(intact.Value, reset.Value);
    }

    [Fact]
    public void HeadlessDamageAndRoundResetMatchPlaybackWithLighting()
    {
        Igi1LampDamage headless = new([Tube], missionId: 7, [Lamp]);
        MissionWorld drawn = new() { LampDamage = new Igi1LampDamage([Tube], missionId: 7, [Lamp]) };
        LampSwitchboard board = new([Tube]);
        drawn.MarkLevelStart();

        List<LampHit> expected = [];
        while (headless.TryShoot(Lamp, Glass, out LampHit hit))
        {
            expected.Add(hit);
            Assert.InRange(expected.Count, 1, 4);
        }

        Assert.True(headless.IsFrameRemoved(Lamp));
        for (int round = 0; round < 2; round++)
        {
            Assert.False(drawn.Placements.IsLightGone(Lamp));
            foreach (LampHit expectedHit in expected)
            {
                Assert.True(drawn.LampDamage.TryShoot(Lamp, Glass, out LampHit shown));
                Assert.Equal(expectedHit, shown);
                board.Synchronize(drawn.Placements.DamagedLamps);
                board.Update(0.05f);
            }

            Assert.True(board.IsDestroyed(0));
            board.Reset(restoreDestroyed: false);
            Assert.True(board.IsDestroyed(0));
            Assert.Equal(0f, board.LevelOf(0));
            Assert.True(drawn.Placements.IsLightGone(Lamp));
            Assert.False(drawn.LampDamage.TryShoot(Lamp, Glass, out _));
            drawn.ResetToLevelStart();
            board.Synchronize(drawn.Placements.DamagedLamps);
            Assert.False(board.IsDestroyed(0));
            Assert.Equal(1f, board.LevelOf(0));
        }
    }

    [RequiresGameDataFact]
    public void LevelOneAdjacentLightsKeepSeparateSwitchesAndUseTheGunImpact()
    {
        WorldScene scene = RetailLevelOneGround.Scene();
        var resources = RetailLevelOneGround.Resources();
        LampDetector.Lamps lamps = LampDetector.Detect(scene, resources,
            [new("207_01_1", ["316_04_1"], 3, true, "ceiling"), new("318_01_1", ["316_04_1"], 4, true, "flood")]);
        var fixtures = LightFixtureExtractor.ProposeFromScene(scene, lamps, LampDetector.Tint(resources));
        LampSwitchboard board = new(fixtures);
        Igi1LampDamage damage = new(fixtures, new IgiRandom(0, 0, 0));
        var materials = RetailBulletImpactMaterialTests.LevelOneMaterials();
        ObjectCollisionIndex walls = ObjectCollisionIndex.Build(scene.Placements);
        walls.PlacementDestroyed = damage.IsFrameRemoved;
        PlayerShotResolver resolver = new(new PlayerBody(), new IgiRandom(), new ShotTally())
        {
            Walls = walls,
            Materials = materials,
        };

        // These fittings share a building, a texture and the old 1.5 m clustering radius.
        var pairs = from ceiling in scene.Placements
                    where ceiling.Instance.Name == "207_01_1"
                    from flood in scene.Placements
                    where flood.Instance.Name == "318_01_1" && ReferenceEquals(ceiling.Owner, flood.Owner)
                    where (ceiling.Position - flood.Position).Length < LightFixtureExtractor.DefaultClusterDistance
                    select (ceiling, flood);
        const double units = WorldScene.UnitsPerMetre;
        int reached = 0;
        foreach (var (ceiling, flood) in pairs)
        {
            int target = board.FixtureFor(ceiling);
            int neighbour = board.FixtureFor(flood);
            Assert.True(target >= 0 && neighbour >= 0 && target != neighbour);
            Vector3d start = (fixtures[target].Position - Vector3d.UnitZ) * units;
            GunProjectile shot = new(start, Vector3f.UnitZ, (float)(2 * units));
            resolver.ClearImpacts();
            resolver.ResolveShot(shot, 1, WeaponCategory.Gun, 1);
            GunImpact impact = resolver.Impacts[0];
            if (!ReferenceEquals(impact.Placement, ceiling))
            {
                continue;
            }

            Assert.True(materials.TryGet(impact.Wall.Material, out GameMaterial material));
            Assert.Equal("Glass", material.Name);
            Assert.True(damage.TryShoot(impact.Placement, impact.Wall, out LampHit hit));
            board.Synchronize(damage.Conditions);
            Assert.Equal(target, hit.Index);
            Assert.Equal(impact.Position / units, hit.Point);
            Assert.True(board.IsDestroyed(target));
            Assert.True(damage.IsFrameRemoved(ceiling));
            Assert.False(damage.IsFrameRemoved(flood));
            Assert.Equal(LampMode.On, board.ModeOf(neighbour));

            // The same shot must pass the old glass without reporting an impact for its sound.
            resolver.ClearImpacts();
            resolver.ResolveShot(shot, 1, WeaponCategory.Gun, 1);
            Assert.DoesNotContain(resolver.Impacts, next => ReferenceEquals(next.Placement, ceiling));
            Assert.True(resolver.Impacts[0].Position.Z > impact.Position.Z);

            damage.ResetToLevelStart(null);
            board.Reset();
            resolver.ClearImpacts();
            resolver.ResolveShot(shot, 1, WeaponCategory.Gun, 1);
            Assert.Same(ceiling, resolver.Impacts[0].Placement);
            Assert.Equal(impact.Wall, resolver.Impacts[0].Wall);
            reached++;
        }

        Assert.True(reached > 0);
    }
}
