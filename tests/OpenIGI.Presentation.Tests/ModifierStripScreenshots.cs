using OpenIGI.Game.Modifiers;
using OpenIGI.Presentation.Hud;
using OpenIGI.Presentation.Hud.Remastered;
using OpenIGI.Presentation.Hud.Remastered.Widgets;
using OpenIGI.Presentation.Igi1.Hud;
using OpenIGI.UI;
using OpenIGI.UI.Kit;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Skia;
using OpenIGI.UI.Text;
using SkiaSharp;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>
/// Draws the mission modifiers' strip to a picture without starting the game: closed, half open and open, side by side, over a
/// stand-in for the level. Not a test of anything: it runs only when <c>OPENIGI_SHELL_SHOTS</c> names a folder, and writes
/// <c>modifier-strip.png</c> there.
/// </summary>
public sealed class ModifierStripScreenshots
{
    private const int CellWidth = 1280;
    private const int CellHeight = 720;

    [Fact]
    public void Draw_the_modifier_strip()
    {
        string? folder = Environment.GetEnvironmentVariable("OPENIGI_SHELL_SHOTS");
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        Directory.CreateDirectory(folder);
        MissionModifiers set = MissionModifiers.None with
        {
            Seed = 4821,
            GuardPosts = true,
            Ammo = AmmoSupply.Scarce,
            FailOn = FailRule.Alarm,
            SharpGuards = true,
            Regeneration = RuleStep.One,
        };
        IReadOnlyList<ModifierInForce> on = ModifierCaptions.InForce(set, "igi1");
        float[] opens = [0f, 0.5f, 1f];

        using IgiTypography typography = IgiTypography.Load(LoadFont);
        using SkiaImageStore images = new();
        using OpenIGI.UI.Drawing.IconAtlas? icons = KitIconAtlas.Load(images);
        using SkiaFontCache cache = new();
        using SKSurface sheet = SKSurface.Create(new SKImageInfo(CellWidth * opens.Length, CellHeight, SKColorType.Rgba8888, SKAlphaType.Premul));
        for (int i = 0; i < opens.Length; i++)
        {
            using SKSurface surface = SKSurface.Create(new SKImageInfo(CellWidth, CellHeight, SKColorType.Rgba8888, SKAlphaType.Premul));
            using var ground = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(CellWidth * 0.6f, CellHeight), [new SKColor(168, 150, 118), new SKColor(70, 78, 64), new SKColor(28, 30, 26)], SKShaderTileMode.Clamp) };
            surface.Canvas.DrawRect(0, 0, CellWidth, CellHeight, ground);
            using (SkiaUiRenderer renderer = new(surface.Canvas, images, cache))
            {
                var context = new LayoutContext(CellWidth, CellHeight);
                var painter = new UiPainter(renderer, context);
                var text = new OverlayText(typography.Heading, typography.Body);
                text.Begin(painter);
                var o = new HudOverlay(painter, context, Igi1HudTheme.Theme, text, 0f) { Icons = icons };
                RemasteredHudRenderer.DrawModifierStrip(o, new ModifierStrip(on, ModifierCatalog.ScoreMultiplier(set, "igi1"), "TAB", opens[i], ShowsClosed: true));
                renderer.Flush();
            }

            using SKImage cell = surface.Snapshot();
            sheet.Canvas.DrawImage(cell, i * CellWidth, 0);
        }

        using SKImage image = sheet.Snapshot();
        using SKData png = image.Encode(SKEncodedImageFormat.Png, 90);
        using FileStream file = File.Create(Path.Combine(folder, "modifier-strip.png"));
        png.SaveTo(file);
    }

    private static UiFont LoadFont(IgiFontRequest request)
    {
        byte[] data = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Assets", "fonts", request.FileName));
        return UiFont.ForMeasurement(FontAtlasBuilder.Build(data, request.PixelHeight), data);
    }
}
