using OpenIGI.Core.Titles;
using OpenIGI.Game.Config;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Weapons;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Input;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Parity.Tests;

/// <summary>Mission 25's scripted transition from the intro to the helicopter's door gun.</summary>
[Collection(ParityGroup.Name)]
public sealed class Igi2DoorGunTests
{
    [RequiresTitleDataFact("igi2")]
    public void The_helicopter_gun_takes_over_the_view_and_sight()
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        GameHost host = ParityHost.Create(GameDataSource.Igi2, GameTitle.Igi2, 25, device, 100000, arguments: ["-nosave", "-cutscene"]);
        try
        {
            PlayerCheatCVars.CheatsEnabled.Override(true);
            PlayerCheatCVars.InfiniteHealth.Override(true);
            host.Start();
            InputState input = new();
            host.ScriptedViewInput = input;
            for (int i = 0; i < 20000 && host.TitlePlayerForTesting is not Igi2TitlePlayer { Level: not null }; i++)
            {
                Assert.True(host.Step());
            }

            Igi2TitlePlayer player = Assert.IsType<Igi2TitlePlayer>(host.TitlePlayerForTesting);
            Igi2StationaryGunTask gun = Assert.Single(player.StationaryGuns, g => g.Id == 4021);
            bool sawIntro = false;
            for (int i = 0; i < 2000; i++)
            {
                Assert.True(host.Step());
                sawIntro |= player.IsCutscenePlaying;
                if (sawIntro && !player.IsCutscenePlaying && player.Human.View.IsOverride)
                {
                    break;
                }
            }

            Assert.True(sawIntro);
            Assert.False(player.IsCutscenePlaying);
            Assert.Same(player.Human, gun.Operator);
            Assert.Same(gun, player.Human.AttachParent);
            Assert.True(player.Human.IsActivateLocked);
            Assert.True(player.Human.View.IsOverride);
            Assert.Null(player.FirstPerson);
            Assert.Equal("WEAPON_ID_M2HB", player.PlayerWeapon);
            Assert.Equal(CrosshairShape.MachineGun, player.AimFeedback().Shape);

            int personalShots = player.Inventory!.TotalBulletsFired;
            int mountedShots = gun.Firing!.Inventory.TotalBulletsFired;
            input.Mouse.SetButton(MouseButton.Left, true);
            for (int i = 0; i < 45; i++)
            {
                Assert.True(host.Step());
                Assert.Null(player.FirstPerson);
            }

            Assert.True(gun.Firing.Inventory.TotalBulletsFired > mountedShots);
            Assert.Equal(personalShots, player.Inventory.TotalBulletsFired);
            Assert.Equal(gun.Precision * (MathF.PI / 180f), player.AimFeedback().SpreadRadians, 6);

            input.Mouse.SetButton(MouseButton.Left, false);
            for (int i = 0; i < 7000 && player.Human.IsActivateLocked; i++)
            {
                Assert.True(host.Step());
            }

            Assert.False(player.Human.IsActivateLocked, $"Location {player.Human.Position} time {player.Human.Ticks}");
            Assert.Same(gun, player.MountedGun);
            input.Keyboard.SetKey(DefaultControls.Use, down: true);
            Assert.True(host.Step());
            input.Keyboard.SetKey(DefaultControls.Use, down: false);
            for (int i = 0; i < 30; i++)
            {
                Assert.True(host.Step());
            }

            Assert.Null(player.MountedGun);
            Assert.False(player.Human.View.IsOverride);
            Assert.NotNull(player.FirstPerson);
            Assert.Same(player.Inventory, player.DisplayInventory);
        }
        finally
        {
            host.Stop();
            Core.Configuration.CVarRegistry.Default.ResetAll();
        }
    }
}
