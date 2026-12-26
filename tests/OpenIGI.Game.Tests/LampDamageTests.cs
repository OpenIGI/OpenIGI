using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Bullet paths and the lifetime of a shot light.</summary>
public sealed class LampDamageTests
{
    private static readonly LightFixture Tube = new("tube", new(0, 0, 3), 9, Vector3f.One, 0.2f, 0.81f, 2,
        -Vector3f.UnitZ, Vector3f.UnitX, 0.8f, 0.06f);
    private static readonly Vector3d Above = new(0, 0, 5);

    [Fact]
    public void VanillaNeverDamagesOrDrawsRandomNumbers()
    {
        LampSwitchboard board = new([Tube]);
        IgiRandom random = new();
        Assert.False(board.TryShoot(GraphicsPreset.Vanilla, default, Above, random, out _));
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
            Assert.True(board.TryShoot(preset, default, Above, random, out LampHit hit));
            Assert.Equal(i == hits, hit.Destroyed);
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
        Assert.False(board.TryShoot(preset, default, Above, random, out _));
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
        Assert.Equal(1f, board.LevelOf(0));
    }

    [Fact]
    public void VendingMachineOnlyFlickersWhileNearbyTubeStillBreaks()
    {
        LightFixture advert = Tube with { Texture = "214_01_1" };
        LampSwitchboard board = new([advert, Tube with { Position = Tube.Position + Vector3d.UnitX }]);
        IgiRandom random = new(0, 0, 0);
        for (int i = 0; i < 5; i++)
        {
            Assert.True(board.TryShoot(GraphicsPreset.High, default, Above, random, out LampHit panel));
            Assert.True(panel.FlickerOnly);
            Assert.False(panel.Destroyed);
            Assert.Equal(LampMode.Broken, board.ModeOf(0));
            board.Update(0.05f);
        }

        Assert.True(board.LevelOf(0) < 1f);
        Assert.True(board.TryShoot(GraphicsPreset.High, Vector3d.UnitX, Above + Vector3d.UnitX, random, out LampHit hit));
        Assert.False(hit.FlickerOnly);
        Assert.Equal(1, hit.Index);
        Assert.True(board.IsDestroyed(1));
        Assert.True(board.IsFaulty(0));
        Assert.False(board.IsDestroyed(0));
    }

    [Fact]
    public void InterveningTerrainPreservesTheLamp()
    {
        LampSwitchboard board = new([Tube]);
        Assert.False(board.TryShoot(GraphicsPreset.Ultra, default, Above, new IgiRandom(), out _, Ground));
        Assert.True(board.IsUntouched);

        static bool Ground(Vector3d start, Vector3d end, out WorldRayHit hit)
        {
            Assert.Equal(2.955 * WorldScene.UnitsPerMetre, end.Z, precision: 4);
            hit = new WorldRayHit(Vector3d.UnitZ * WorldScene.UnitsPerMetre, -Vector3f.UnitZ, WorldScene.UnitsPerMetre);
            return start.Z < hit.Position.Z && end.Z > hit.Position.Z;
        }
    }

    [Fact]
    public void ActualFaceAndFirstObstructionLimitTheHit()
    {
        LampSwitchboard board = new([Tube with { Position = Above }, Tube]);
        IgiRandom random = new(3, 0, 0);
        Assert.False(board.TryShoot(GraphicsPreset.High, default, new(0, 0, 2.9), random, out _));
        Assert.False(board.TryShoot(GraphicsPreset.High, new(0, 0.1, 0), new(0, 0.1, 6), random, out _));
        board.SetSupplyImmediately(1, false);
        Assert.True(board.TryShoot(GraphicsPreset.High, new(0.75, 0, 0), new(0.75, 0, 6), random, out LampHit hit));
        Assert.Equal(1, hit.Index);
        Assert.True(board.IsFaulty(1));
        Assert.Equal(0f, board.LevelOf(1));
        Assert.Equal(LampMode.On, board.ModeOf(0));
    }

    [Fact]
    public void GunMarchHitsNonSolidFixtureWithoutChangingTheBulletsEndpoint()
    {
        LampSwitchboard board = new([Tube]);
        PlayerShotResolver resolver = new(new PlayerBody(), new IgiRandom(), new ShotTally());
        const double units = WorldScene.UnitsPerMetre;
        resolver.BulletPath = (a, b) => board.TryShoot(GraphicsPreset.High, a / units, b / units, new IgiRandom(0, 0, 0), out _);
        resolver.ResolveShot(new GunProjectile(default, Vector3f.UnitZ, (float)(5 * units)), 1, WeaponCategory.Gun, 1);
        Assert.True(board.IsDestroyed(0));
        Assert.Equal(Above * units, Assert.Single(resolver.Impacts).Position);
    }

    [RequiresGameDataFact]
    public void LevelOneCeilingLightsCanBeShotFromBelowWithLevelCollisionEnabled()
    {
        WorldScene scene = RetailLevelOneGround.Scene();
        var resources = RetailLevelOneGround.Resources();
        LampDetector.Lamps lamps = LampDetector.Detect(scene, resources);
        var fixtures = LightFixtureExtractor.ProposeFromScene(scene, lamps, LampDetector.Tint(resources));
        LampSwitchboard board = new(fixtures);
        PlayerShotResolver resolver = new(new PlayerBody(), new IgiRandom(), new ShotTally())
        {
            Walls = ObjectCollisionIndex.Build(scene.Placements),
        };
        const double units = WorldScene.UnitsPerMetre;
        resolver.BulletPath = (a, b) => board.TryShoot(GraphicsPreset.Enhanced, a / units, b / units, new IgiRandom(0, 0, 0), out _);
        int reached = 0;
        for (int i = 0; i < fixtures.Count; i++)
        {
            LightFixture fixture = fixtures[i];
            if (fixture.Direction.Z > -0.8f || !fixture.HasRect)
            {
                continue;
            }

            Vector3d start = (fixture.Position - Vector3d.UnitZ) * units;
            resolver.ResolveShot(new GunProjectile(start, Vector3f.UnitZ, (float)(2 * units)), 1, WeaponCategory.Gun, 1);
            if (board.IsDestroyed(i))
            {
                reached++;
            }
        }

        Assert.True(reached > 0);
    }
}
