using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Presentation;
using OpenIGI.Presentation.Hud.Remastered;
using OpenIGI.Presentation.Igi1.Hud;
using OpenIGI.Presentation.Igi2.Hud;
using OpenIGI.Rendering;
using OpenIGI.Rendering.Headless;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Both titles tint the shaded action sheet with their own HUD palette.</summary>
public sealed class CombatPromptThemeTests
{
    /// <summary>Even during a timed response the artwork retains the title colour.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryCombatTileUsesTheActiveTheme(bool secondGame)
    {
        HudTheme theme = secondGame ? Igi2HudTheme.Theme : Igi1HudTheme.Theme;
        RecordingGraphicsDevice device = new();
        using RemasteredHudRenderer renderer = new(device, NullLogger.Instance, theme);
        Assert.True(renderer.Load());
        SpriteBatch batch = new(device);
        string[] actions = ["Fight", "Garrote", "Counter", "Finish off", "Choke out", "Snap neck",
            "Strike", "Knock out", "Drag body", "Drop body", "Heave over"];
        for (int i = 0; i < actions.Length; i++)
        {
            device.Draws.Clear();
            batch.Begin();
            CloseCombatPromptRowView row = new("W", actions[i], CloseCombatPress.Timed, .5f);
            renderer.DrawCloseCombatPrompt(batch, new CloseCombatPromptView(Vector3d.Zero, 1, 1, [row], 0),
                default, 1, 16f / 9f, 1280, 720);
            batch.End();

            int atlas = device.Textures.FindIndex(t => t.Width == 256 && t.Height == 192);
            Assert.True(atlas >= 0);
            var draw = Assert.Single(device.Draws, d => d.Texture.Id == atlas + 1);
            int tile = actions[i] == "Heave over" ? 11 : i;
            Assert.Equal((tile % 4) / 4f, draw.Vertices[0].U);
            Assert.Equal((tile / 4) / 3f, draw.Vertices[0].V);
            Assert.All(draw.Vertices, v => Assert.Equal(theme.Palette.Primary, v.Color));
        }

        Assert.Single(device.Textures, t => t.Width == 256 && t.Height == 192);
    }
}
