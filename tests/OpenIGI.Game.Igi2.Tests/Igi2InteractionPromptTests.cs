using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi2.Soldiers;
using OpenIGI.Game.Igi2.Player;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>Action text and artwork from the second game's action menu.</summary>
public sealed class Igi2InteractionPromptTests
{
    /// <summary>A front fight uses the shared soldier art but identifies the actual action.</summary>
    [Fact]
    public void FrontFightKeepsSoldierArtAndRespectsMenuVisibility()
    {
        var (player, animation, surroundings) = Igi2PlayerFakes.Player();
        Igi2HumanSoldier soldier = new(new Igi2NoWeaponControl(), animation, surroundings);
        soldier.Create();
        for (int tick = 0; tick < 2; tick++)
        {
            player.ActionMenu.Register(soldier, null);
            player.ActionMenu.Update();
        }

        var prompt = player.InteractionPromptNow(Vector3d.Zero);
        Assert.Equal("Fight", prompt?.Title);
        Assert.Equal("a_silent.spr", prompt?.ActionSprite);
        player.ActionMenu.SetNoDrawTimeout(5);
        Assert.Null(player.InteractionPromptNow(Vector3d.Zero));
    }
}
