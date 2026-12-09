using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Modifiers;
using OpenIGI.Presentation.Hud.Remastered.Widgets;
using OpenIGI.Rendering;
using OpenIGI.UI;
using OpenIGI.UI.Layout;

namespace OpenIGI.Presentation.Hud.Remastered;

/// <content>
/// The mission modifiers' strip, in the played title's look: a column of small icon chips down the left edge, a third of the way
/// down -- clear of the health at the foot, the clock and messages at the top and the weapon at the right -- and the key's cap
/// under them. Held open, the column eases apart to make room and a sheet slides out behind it, each chip's name, setting and
/// what it does fading in beside it one after another. Not retail.
/// </content>
public sealed partial class RemasteredHudRenderer
{
    // The strip's measures, in layout pixels.
    private const float StripChip = 34f;
    private const float StripGap = 6f;
    private const float StripInset = 24f;
    private const float StripTextGap = 14f;
    private const float StripTextWidth = 440f;
    private const float StripLabel = 16f;

    // How far down the screen the strip starts, as a share of the safe area's height.
    private const float StripTop = 0.27f;

    // How much later each line comes in than the one above it, as a share of the opening.
    private const float StripStagger = 0.07f;

    /// <inheritdoc/>
    public void DrawModifierStrip(SpriteBatch batch, ModifierStrip strip, int screenWidth, int screenHeight)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(strip);
        if (strip.Modifiers.Count > 0 && (strip.ShowsClosed || strip.Open > 0f) && Overlay(batch, screenWidth, screenHeight) is { } o)
        {
            DrawModifierStrip(o, strip);
        }
    }

    /// <summary>Draws the mission modifiers' strip onto an overlay already begun: what the frame's call and a picture of it share.</summary>
    /// <param name="o">The overlay.</param>
    /// <param name="strip">What to show, and how far it has opened.</param>
    internal static void DrawModifierStrip(HudOverlay o, ModifierStrip strip)
    {
        ArgumentNullException.ThrowIfNull(o);
        ArgumentNullException.ThrowIfNull(strip);
        float open = Math.Clamp(strip.Open, 0f, 1f);
        float shown = strip.ShowsClosed ? 1f : open;
        if (strip.Modifiers.Count == 0 || shown <= 0f)
        {
            return;
        }

        float chip = o.Px(StripChip);
        float gap = o.Px(StripGap);
        float x = o.Safe.X + o.Px(StripInset);
        float top = o.Safe.Y + (o.Safe.Height * StripTop);
        float textX = x + chip + o.Px(StripTextGap);
        float textWidth = MathF.Min(o.Px(StripTextWidth), (o.Safe.Right - textX) * 0.5f);
        float label = o.Px(StripLabel);
        float small = o.Px(HudOverlay.Small);
        float labelLine = o.Text.LineHeightAt(label);
        float proseLine = o.Text.LineHeightAt(small);

        // Each line's height opened out: its name over what it does, wrapped, never less than its chip; eased from the chip's.
        var lines = new (string Label, List<string> Prose, float Height)[strip.Modifiers.Count];
        float total = 0f;
        for (int i = 0; i < lines.Length; i++)
        {
            float tagRoom = o.Text.MeasureAt(strip.Modifiers[i].Tag, small) + o.Px(12f);
            string name = o.Text.ClipAt(OverlayText.Capitals(strip.Modifiers[i].Label), label, textWidth - tagRoom);
            List<string> prose = o.Text.WrapAt(strip.Modifiers[i].Description, small, textWidth, textWidth);
            float full = MathF.Max(chip, labelLine + o.Px(2f) + (prose.Count * proseLine));
            float height = chip + ((full - chip) * open);
            lines[i] = (name, prose, height);
            total += height + (i > 0 ? gap + (o.Px(4f) * open) : 0f);
        }

        // The sheet behind it all, sliding out from the chips' width to the text's, under a header that says what this is.
        float header = proseLine + o.Px(12f);
        if (open > 0f)
        {
            float closedWidth = chip + o.Px(20f);
            float fullWidth = chip + o.Px(StripTextGap) + textWidth + o.Px(20f);
            var sheet = new UiRect(x - o.Px(10f), top - (header * open) - o.Px(10f), closedWidth + ((fullWidth - closedWidth) * MathF.Min(1f, open * 1.6f)), total + (header * open) + o.Px(20f));
            o.Sheet(sheet, open);
            float headY = top - (header * open);
            o.Text.DrawAt(
                string.Create(CultureInfo.InvariantCulture, $"MODIFIERS · {strip.Modifiers.Count}"),
                x,
                headY,
                small,
                HudOverlay.Fade(o.Quiet, open));
            if (strip.Multiplier != 1f)
            {
                o.Text.DrawRightAt(
                    string.Create(CultureInfo.InvariantCulture, $"POINTS ×{strip.Multiplier:0.00}"),
                    sheet.Right - o.Px(10f),
                    headY,
                    small,
                    HudOverlay.Fade(o.Ink.Accent, open * open));
            }
        }

        float y = top;
        for (int i = 0; i < lines.Length; i++)
        {
            (string name, List<string> prose, float height) = lines[i];
            ModifierInForce modifier = strip.Modifiers[i];
            Bgra32 kind = EffectInk(o, modifier.Effect);
            DrawStripChip(o, modifier.Icon, kind, modifier.Effect != ModifierEffect.Shuffle, new UiRect(x, y, chip, chip), shown);

            // The line fades in and slides out from under its chip, a beat after the one above it.
            float lead = MathF.Min(0.5f, lines.Length * StripStagger);
            float lineIn = Math.Clamp((open - (i * StripStagger)) / (1f - lead), 0f, 1f);
            if (lineIn > 0f)
            {
                float slide = o.Px(10f) * (1f - lineIn);
                float textY = y + MathF.Max(0f, (chip - labelLine - (prose.Count > 0 ? proseLine : 0f)) * 0.5f);
                o.Text.DrawAt(name, textX - slide, textY, label, HudOverlay.Fade(o.Ink.Highlight, lineIn));

                // What kind it is at the right of its name, in its kind's ink: harder, easier, or only a shuffle.
                o.Text.DrawRightAt(modifier.Tag, textX + textWidth - slide, textY + ((labelLine - proseLine) * 0.5f), small, HudOverlay.Fade(kind, lineIn));
                float proseY = textY + labelLine + o.Px(2f);
                foreach (string row in prose)
                {
                    o.Text.DrawProseAt(row, textX - slide, proseY, small, HudOverlay.Fade(o.Ink.Plain, lineIn * 0.8f));
                    proseY += proseLine;
                }
            }

            y += height + gap + (o.Px(4f) * open);
        }

        // The key that opens it, under the chips, quiet, and gone once it is open.
        float capIn = shown * (1f - open) * 0.6f;
        if (strip.HoldKey.Length > 0 && capIn > 0f)
        {
            o.Painter.PushOpacity(capIn);
            float capX = x + ((chip - o.KeyCapWidth(strip.HoldKey)) * 0.5f);
            o.KeyCap(strip.HoldKey, capX, y + o.Px(2f));
            o.Painter.PopOpacity();
        }
    }

    // The ink a modifier's kind is shown in: the danger's red for what works against the player, its own side's for what works
    // for it, and a quiet pale for a shuffle of the level.
    private static Bgra32 EffectInk(HudOverlay o, ModifierEffect effect) => effect switch
    {
        ModifierEffect.Harder => o.Ink.Danger,
        ModifierEffect.Easier => o.Ink.Ally,
        _ => HudOverlay.Fade(o.Ink.Plain, 0.7f),
    };

    // One modifier's chip: its icon in its kind's ink on dark glass, rimmed in the same ink -- and, for what is for or against
    // the player, washed with it -- so a glance down the closed strip tells curses from boons; the diamond where icons are missing.
    private static void DrawStripChip(HudOverlay o, string icon, Bgra32 ink, bool wash, UiRect rect, float opacity)
    {
        o.Plate(rect, Bgra32.FromRgba(0, 0, 0, (byte)(160 * opacity)));
        if (wash)
        {
            o.Plate(rect, HudOverlay.Fade(ink, 0.16f * opacity));
        }

        o.Painter.StrokeRect(rect, o.Px(1f), HudOverlay.Fade(ink, (wash ? 0.7f : 0.35f) * opacity));
        float side = rect.Height * 0.62f;
        if (!Icon(o, icon, rect.Center.X, rect.Center.Y, side, HudOverlay.Fade(ink, opacity)))
        {
            o.Diamond(rect.Center, o.Px(5f), HudOverlay.Fade(ink, opacity));
        }
    }
}
