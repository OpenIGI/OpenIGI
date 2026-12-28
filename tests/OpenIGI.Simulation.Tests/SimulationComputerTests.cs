using OpenIGI.Game.Computer;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Igi2.Computer;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Player;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Simulation.Tests;

/// <summary>Computer commands executed before any window, presentation provider or renderer exists.</summary>
public sealed class SimulationComputerTests
{
    private static readonly TitlePlayerInput Idle = new(0, 0, default, default, 0.4f, false, BreakCutscene: true,
        Computer: new TitleComputerInput(false, default, default, 1920, 1080));

    [RequiresTitleDataFact("igi1")]
    public void The_first_game_distinguishes_a_recorded_overlay_hold_from_the_handheld()
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        game.StartMission(1);
        Igi1Gameplay gameplay = Assert.IsType<Igi1Gameplay>(game.Gameplay);
        var computer = Assert.IsType<OpenIGI.Game.Igi1.Computer.Igi1Computer>(gameplay.World.Computer);
        var actor = Assert.IsType<OpenIGI.Game.Igi1.Player.PlayerCamera>(gameplay.World.Player);
        Assert.IsType<ComputerLayoutResources>(gameplay.ComputerWorld.Fonts);
        Assert.True(gameplay.ComputerWorld.SpriteSize("arrow1_1.spr").Width > 0);
        Settle(game);

        TitlePlayerInput overlay = Idle with { Computer = Idle.Computer with { Open = true } };
        game.Step(overlay);
        Assert.True(actor.IsMapComputerOpen);
        Assert.False(computer.IsOpen);
        game.Step(Idle);
        Assert.False(actor.IsMapComputerOpen);

        game.Step(Press(PlayerAction.MapComputer));
        for (int tick = 0; tick < 45 && !computer.IsOpen; tick++)
        {
            game.Step(Idle);
        }

        Assert.True(computer.IsOpen);
        Assert.True(actor.IsMapComputerOpen);
        Assert.Equal(1920f, computer.Width);
        game.Step(overlay with { Computer = overlay.Computer with { Pointer = new ComputerPointerInput(0, 0, 0, true) } });
        Assert.False(computer.IsOpen);
        Assert.False(actor.IsMapComputerOpen);
        Assert.Equal(0, game.Loop.Clock.FrameCount);
    }

    [RequiresTitleDataFact("igi2")]
    public void The_second_game_opens_and_clicks_a_widescreen_menu_before_its_first_draw()
    {
        using SimulationSession game = new(SimulationCatalog.Igi2, GameDataSource.Igi2.RequireRoot());
        game.StartMission(11);
        Igi2TitlePlayer player = Assert.IsType<Igi2TitlePlayer>(game.Player);
        Settle(game);
        game.Step(Press(PlayerAction.ComputerObjectives));
        for (int tick = 0; tick < 45 && !player.IsComputerShown; tick++)
        {
            game.Step(Idle);
        }

        Igi2ComputerDisplay display = Assert.IsType<Igi2ComputerDisplay>(player.ComputerDisplay);
        Assert.True(display.IsOpen);
        Assert.Equal(Igi2ComputerMenu.Objectives, display.Screen);
        Assert.Equal(1920f / (1080f / 480f), display.Width);
        Assert.Equal(display.Width / 2f, display.PointerX, 2);
        ComputerLayoutResources fonts = Assert.IsType<ComputerLayoutResources>(display.Fonts);
        Igi2ComputerMenuItem log = Assert.IsType<Igi2ComputerMenuItem>(display.Items.Find(3));
        Assert.Equal(fonts.StringWidth(log.Font, log.Text), log.Width);
        Assert.NotEqual(log.Text.Length * 8f, log.Width);

        // The handheld reads each channel as a fraction of the display on a 255-count mouse axis.
        game.Step(Idle with
        {
            MouseX = (log.X + 3f - display.PointerX) * 255f / (Idle.MouseSensitivity * display.Width),
            MouseY = (log.Y + 3f - display.PointerY) * 255f / (Idle.MouseSensitivity * display.Height),
        });
        Assert.InRange(display.PointerX, log.X, log.X + log.Width);
        Assert.InRange(display.PointerY, log.Y, log.Y + log.Height);
        game.Step(Idle with { Raw = TitleRawKeys.MouseLeft });
        game.Step(Idle);
        Assert.Equal(Igi2ComputerMenu.Log, display.Screen);
        Assert.Equal(0, game.Loop.Clock.FrameCount);
    }

    private static void Settle(SimulationSession game)
    {
        for (int tick = 0; tick < 90; tick++)
        {
            game.Step(Idle);
        }
    }

    private static TitlePlayerInput Press(PlayerAction action) =>
        Idle with { Held = action, Pressed = action, Computer = Idle.Computer with { Held = action } };
}
