using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Soldiers;
using OpenIGI.Game.Igi2.Weapons;
using Xunit;
using static OpenIGI.Game.Igi2.Tests.Igi2PlayerFakes;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>Four ticks of light from a shot, regardless of which views sample the weapon.</summary>
public sealed class Igi2MuzzleFlashTests
{
    [Fact]
    public void A_flash_is_full_on_the_firing_tick_and_grows_as_it_fades()
    {
        Igi2MuzzleFlashes flashes = new();
        flashes.Add(new Igi2MuzzleFlash(0, "flash_smg.tex", "flash_side2.tex", 0.2f));
        for (int tick = 0; tick < 4; tick++)
        {
            var drawn = Assert.Single(flashes.Present(0)!);
            Assert.Equal("LOCAL:common/textures/flash_smg.tex", drawn.FrontTexture);
            Assert.Equal("LOCAL:common/textures/flash_side2.tex", drawn.SideTexture);
            Assert.Equal(1f - (tick * 0.3f), drawn.Intensity, 5);
            Assert.Equal(0.2f + (tick * 0.02f), drawn.Size, 5);
            Assert.Equal(drawn, Assert.Single(flashes.Present(0)!));
            flashes.Run();
        }

        Assert.Empty(flashes.Active);
        Assert.Null(flashes.Present(0));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(3, 0)]
    public void A_returning_view_never_finds_stale_flashes(int views, int weaponObject)
    {
        Igi2PlayerWeapons weapon = new(new Igi2Inventory(new Igi2WeaponTables()), default, null);
        Igi2MuzzleFlashes flashes = weapon.Firing.Flashes;
        for (int tick = 0; tick < 60; tick++)
        {
            weapon.RunGunShot();
            flashes.Add(new Igi2MuzzleFlash(0, "flash_smg.tex", null, 0.2f));
            for (int view = 0; view < views; view++)
            {
                _ = flashes.Present(weaponObject);
            }

            Assert.Equal(Math.Min(tick + 1, 4), flashes.Active.Count);
        }

        for (int tick = 0; tick < 4; tick++)
        {
            weapon.RunGunShot();
        }

        Assert.Empty(flashes.Active);
        Assert.Null(flashes.Present(0));
    }

    [Fact]
    public void A_soldier_tracing_a_shot_on_the_firing_tick_keeps_its_new_flash_at_full_strength()
    {
        Igi2PlayerWeapons weapon = new(new Igi2Inventory(new Igi2WeaponTables()), default, null);
        Igi2HumanSoldier soldier = new(weapon, new FakeAnimation(), new FakeSurroundings());
        soldier.Create();
        soldier.Mind = new FiringMind();
        soldier.RunDelayed();
        Assert.Equal(1f, Assert.Single(weapon.Firing.Flashes.Active).Intensity);

        soldier.Mind = null;
        soldier.RunDelayed();
        Assert.Equal(0.7f, Assert.Single(weapon.Firing.Flashes.Active).Intensity, 5);
    }

    [Fact]
    public void A_flash_without_a_front_sprite_draws_nothing_and_still_expires()
    {
        Igi2MuzzleFlashes flashes = new();
        flashes.Add(new Igi2MuzzleFlash(0, null, "flash_side.tex", 0.2f));
        Assert.Null(flashes.Present(0));
        for (int tick = 0; tick < 4; tick++)
        {
            flashes.Run();
        }

        Assert.Empty(flashes.Active);
    }

    private sealed class FiringMind : IIgi2SoldierMind
    {
        public bool HasStarted => true;

        public void Run(Igi2HumanSoldier soldier) =>
            soldier.Weapon.Firing!.Flashes.Add(new Igi2MuzzleFlash(0, "flash_smg.tex", null, 0.2f));
    }
}

/// <summary><c>GunCasing_RunHandler</c>: a casing flies nineteen ticks, falling, then goes.</summary>
public sealed class Igi2GunCasingTests
{
    [Fact]
    public void A_casing_falls_for_nineteen_ticks()
    {
        Igi2GunCasings casings = new(static _ => null);
        casings.Eject(new Igi2CasingEjection(0, "1123_01_1", 0f, true, (0, 0, 0)), "gun", default, Core.Numerics.Matrix3f.Identity, default);
        Igi2GunCasing casing = Assert.Single(casings.Flying);
        Assert.Equal(Igi2GunCasings.EjectionSpeed, casing.Speed.X, 3);
        Assert.Equal(Igi2GunCasings.EjectionSpeed, casing.Speed.Y, 3);

        int ticks = 0;
        while (casings.Flying.Count > 0)
        {
            casings.Run();
            ticks++;
        }

        Assert.Equal(Igi2GunCasing.Lifetime + 1, ticks);
    }
}
