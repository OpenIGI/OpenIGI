using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.Weapons;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Bullet contacts and the lifetime of a shot light.</summary>
public sealed class LampDamageTests
{
    private static readonly WorldPlacement Lamp = new(new(0, 0, 3), Matrix3f.Identity,
        new("207_01_1", default, default), null!, null!, "building", null!);
    private static readonly LightFixture Tube = new("tube", new(0, 0, 3), 9, Vector3f.One, 0.2f, 0.81f, 2,
        -Vector3f.UnitZ, Vector3f.UnitX, 0.8f, 0.06f) { SourceKey = LightFixture.KeyOf(Lamp) };
    private static readonly WorldRayHit Glass = new(Tube.Position * WorldScene.UnitsPerMetre, -Vector3f.UnitZ, 0);

    [Fact]
    public void VanillaNeverDamagesOrDrawsRandomNumbers()
    {
        LampSwitchboard board = new([Tube]);
        IgiRandom random = new();
        Assert.False(board.TryShoot(GraphicsPreset.Vanilla, Lamp, Glass, random, out _));
        Assert.Equal(new IgiRandom().NextRaw(), random.NextRaw());
        Assert.True(board.IsUntouched);
        Assert.Equal(0, board.Revision);
    }

    [Theory]
    [InlineData(GraphicsPreset.Enhanced, 1)]
    [InlineData(GraphicsPreset.High, 2)]
    [InlineData(GraphicsPreset.Ultra, 3)]
    [InlineData(GraphicsPreset.Custom, 4)]
    public void FirstHitSetsDurabilityAndOnlyResetCanRestoreShatteredGlass(GraphicsPreset preset, int hits)
    {
        LampSwitchboard board = new([Tube]);
        IgiRandom random = new((uint)(hits - 1), 0, 0);
        for (int i = 1; i <= hits; i++)
        {
            Assert.True(board.TryShoot(preset, Lamp, Glass, random, out LampHit hit));
            Assert.Equal(i == hits, hit.Destroyed);
            Assert.Equal(hit.Destroyed, board.IsFrameRemoved(Lamp));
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
        Assert.False(board.TryShoot(preset, Lamp, Glass, random, out _));
        board.SetSupply(0, false);
        board.SetSupply(0, true);
        board.SetSupplyImmediately(0, true);
        Assert.Equal(LampMode.Off, board.Switch(0));
        Assert.Equal(LampMode.Off, board.Break(0));
        board.Update(0.05f);
        Assert.Equal(0f, board.LevelOf(0));
        board.Reset();
        Assert.True(board.IsUntouched);
        Assert.False(board.IsDestroyed(0));
        Assert.False(board.IsFrameRemoved(Lamp));
        Assert.Equal(1f, board.LevelOf(0));
    }

    [Fact]
    public void EmbeddedLightLeavesTheSurroundingModelInPlace()
    {
        WorldPlacement garage = Lamp with { Instance = new("410_02_1", default, default) };
        LampSwitchboard board = new([Tube with { SourceKey = LightFixture.KeyOf(garage) }]);
        Assert.True(board.TryShoot(GraphicsPreset.High, garage, Glass, new IgiRandom(0, 0, 0), out LampHit hit));
        Assert.True(hit.Destroyed);
        Assert.False(board.IsFrameRemoved(garage));
    }

    [Fact]
    public void VendingMachineOnlyFlickersWhileNearbyTubeStillBreaks()
    {
        WorldPlacement machine = Lamp with { Instance = new("214_01_1", default, default) };
        LightFixture advert = Tube with { Texture = "214_01_1", SourceKey = LightFixture.KeyOf(machine) };
        LampSwitchboard board = new([advert, Tube]);
        IgiRandom random = new(0, 0, 0);
        for (int i = 0; i < 5; i++)
        {
            Assert.True(board.TryShoot(GraphicsPreset.High, machine, Glass, random, out LampHit panel));
            Assert.True(panel.FlickerOnly);
            Assert.False(panel.Destroyed);
            Assert.Equal(LampMode.Broken, board.ModeOf(0));
            board.Update(0.05f);
        }

        Assert.True(board.LevelOf(0) < 1f);
        Assert.True(board.TryShoot(GraphicsPreset.High, Lamp, Glass, random, out LampHit hit));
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
        WorldPlacement window = Lamp with { Instance = new("window", default, default) };
        Assert.False(board.TryShoot(GraphicsPreset.High, window, Glass, random, out _));
        Assert.False(board.TryShoot(GraphicsPreset.High, Lamp, Glass with { IsExit = true }, random, out _));
        Assert.False(board.TryShoot(GraphicsPreset.High, Lamp, Glass with { OnTerrain = true }, random, out _));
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
        IgiRandom random = new(0, 0, 0);
        Assert.True(board.TryShoot(GraphicsPreset.High, Lamp, contact, random, out LampHit hit));
        Assert.Equal(1, hit.Index);
        Assert.Equal(other.Position, hit.Point);
        Assert.Equal(-Vector3d.UnitZ, hit.Normal);
        Assert.True(hit.Destroyed);
        Assert.True(board.IsFrameRemoved(Lamp));
        Assert.False(board.IsFrameRemoved(other));
        Assert.False(board.TryShoot(GraphicsPreset.High, Lamp, contact, random, out _));
        Assert.Equal(LampMode.On, board.ModeOf(0));
        Assert.Equal(1f, board.LevelOf(0));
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
        var materials = RetailBulletImpactMaterialTests.LevelOneMaterials();
        ObjectCollisionIndex walls = ObjectCollisionIndex.Build(scene.Placements);
        walls.PlacementDestroyed = board.IsFrameRemoved;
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
            Assert.True(board.TryShoot(GraphicsPreset.Enhanced, impact.Placement, impact.Wall, new IgiRandom(0, 0, 0), out LampHit hit));
            Assert.Equal(target, hit.Index);
            Assert.Equal(impact.Position / units, hit.Point);
            Assert.True(board.IsDestroyed(target));
            Assert.True(board.IsFrameRemoved(ceiling));
            Assert.False(board.IsFrameRemoved(flood));
            Assert.Equal(LampMode.On, board.ModeOf(neighbour));

            // The same shot must pass the old glass without reporting an impact for its sound.
            resolver.ClearImpacts();
            resolver.ResolveShot(shot, 1, WeaponCategory.Gun, 1);
            Assert.DoesNotContain(resolver.Impacts, next => ReferenceEquals(next.Placement, ceiling));
            Assert.True(resolver.Impacts[0].Position.Z > impact.Position.Z);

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
