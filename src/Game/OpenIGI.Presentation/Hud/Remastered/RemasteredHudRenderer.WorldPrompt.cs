using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Sprites;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Presentation.Hud.Remastered.Widgets;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using OpenIGI.UI.Layout;

namespace OpenIGI.Presentation.Hud.Remastered;

/// <content>Interaction strips use the same glass, type and corner treatment as the title's readouts.</content>
public sealed partial class RemasteredHudRenderer
{
    /// <inheritdoc/>
    public void DrawInteractionPrompt(
        SpriteBatch batch,
        in InteractionPromptView view,
        in Camera3D eye,
        float horizontalTangent,
        float aspectRatio,
        int screenWidth,
        int screenHeight)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (screenWidth <= 0 || screenHeight <= 0 || view.Opacity <= 0f || Overlay(batch, screenWidth, screenHeight) is not { } o)
        {
            return;
        }

        CloseCombatPromptRowView action = new(view.KeyLabel, view.Title, CloseCombatPress.Press, view.Progress);
        DrawActionStrip(batch, o, [action], view.Detail, view.Opacity, view.Pop, o.Seconds, view.Icon);
    }

    private void DrawActionStrip(
        SpriteBatch batch, HudOverlay o, IReadOnlyList<CloseCombatPromptRowView> rows, string detail,
        float opacity, float pop, float seconds, SpriteResource? icon = null)
    {
        UiRect safe = o.Safe;
        if (rows.Count == 0 || safe.Width < 80f || safe.Height < 60f)
        {
            return;
        }

        // Measure the whole stack before placing it, including rebound keys and the
        // longest alternative. Meter changes never move the text or resize the panel.
        float unit = MathF.Min(safe.Height / HudTheme.DesignHeight, safe.Width / 650f);
        float pad = 12f * unit;
        float gap = 10f * unit;
        float size = 19f * unit;
        float small = 14f * unit;
        float keySize = 17f * unit;
        float rowHeight = 48f * unit;
        float keyWidth = 34f * unit;
        float titleWidth = 0f;
        float cueWidth = 0f;
        for (int i = 0; i < rows.Count; i++)
        {
            CloseCombatPromptRowView row = rows[i];
            keyWidth = MathF.Max(keyWidth, o.Text.MeasureAt(row.KeyLabel, keySize) + (14f * unit));
            titleWidth = MathF.Max(titleWidth, o.Text.MeasureAt(OverlayText.Capitals(row.Verb), size));
            cueWidth = MathF.Max(cueWidth, o.Text.MeasureAt(ActionCue(row.Press), small));
        }

        bool hasDetail = !string.IsNullOrEmpty(detail);
        float textWidth = MathF.Max(titleWidth, o.Text.MeasureProseAt(detail, small));
        bool combatArt = CombatActionArt.Tile(rows[0].Verb) >= 0;
        SpriteFrame? frame = !combatArt && icon is { Asset.Frames.Count: > 0 } ? icon.Asset.Frames[0] : null;
        float iconSize = combatArt ? 36f * unit : frame is { Width: > 0, Height: > 0 } ? 31f * unit : 0f;
        float iconSpace = iconSize > 0 ? iconSize + gap : 0f;
        float fixedWidth = iconSpace + (2 * pad) + keyWidth + gap + (cueWidth > 0 ? gap + cueWidth : 0);
        float width = Math.Clamp(fixedWidth + MathF.Ceiling(textWidth) + 1f, 148f * unit, MathF.Min(380f * unit, safe.Width - (2 * pad)));
        float height = (rowHeight * rows.Count) + (hasDetail ? 18f * unit : 0f);
        float centre = safe.X + (safe.Width * .5f);
        float slide = 5f * unit * (1f - Math.Clamp(pop, 0f, 1f));
        // Grow the strip upward from the same safe-area baseline for every target.
        float left = centre - (width * .5f);
        float top = safe.Bottom - (32f * unit) - height + slide;
        UiRect panel = new(MathF.Round(left), MathF.Round(top), width, height);
        float alpha = Math.Clamp(opacity, 0f, 1f);
        HudPanel.Draw(o.Painter, o.Theme, unit, seconds, panel, alpha, shade: .74f);

        float iconLeft = panel.X + pad + keyWidth + gap;
        float textX = iconLeft + iconSpace;
        if (iconSize > 0 && frame is { } art)
        {
            float scale = iconSize / Math.Max(art.Width, art.Height);
            float iconX = iconLeft + ((iconSize - (art.Width * scale)) * .5f);
            float iconY = panel.Y + ((height - (art.Height * scale)) * .5f) - (rows[0].Progress.HasValue ? 3f * unit : 0f);
            icon!.DrawFrame(batch, art, iconX, iconY, scale, scale, HudOverlay.Fade(Bgra32.White, alpha));
        }

        for (int i = 0; i < rows.Count; i++)
        {
            CloseCombatPromptRowView row = rows[i];
            float rowY = panel.Y + (i * rowHeight);
            float bottom = i == rows.Count - 1 ? panel.Bottom : rowY + rowHeight;
            float mid = ((rowY + bottom) * .5f) - (row.Progress.HasValue ? 3f * unit : 0f);
            int tile = CombatActionArt.Tile(row.Verb);
            if (tile >= 0)
            {
                _combatArt.Draw(batch, tile, iconLeft, mid, iconSize, HudOverlay.Fade(o.Ink.Primary, alpha));
            }

            bool timed = row.Press == CloseCombatPress.Timed;
            Bgra32 ink = timed ? o.Ink.Accent : o.Ink.Primary;
            if (i > 0)
            {
                o.Rule(panel.X + pad, rowY, width - (2 * pad), HudOverlay.Fade(o.Ink.Primary, .26f * alpha));
            }

            // Only the intensity changes for repeat and timed inputs. Keeping the
            // cap still makes short windows legible while the camera turns.
            float pulse = row.Press == CloseCombatPress.Press ? 1f : .89f + (.11f * MathF.Cos(seconds * MathF.Tau * 3f));
            UiRect cap = new(panel.X + pad, mid - (14 * unit), keyWidth, 28 * unit);
            o.Plate(cap, HudOverlay.Fade(ink, alpha * pulse), 2f);
            o.Text.DrawCentredAt(row.KeyLabel, cap.X + (cap.Width * .5f), mid - (o.Text.LineHeightAt(keySize) * .5f),
                keySize, HudOverlay.Fade(o.Ink.Glass.WithAlpha(255), alpha));
            float titleY = mid - (o.Text.LineHeightAt(size) * .5f) - (hasDetail ? 8f * unit : 0f);
            string title = o.Text.ClipAt(OverlayText.Capitals(row.Verb), size, width - fixedWidth);
            o.Text.DrawAt(title, textX, titleY, size, HudOverlay.Fade(o.Ink.Highlight, alpha));
            if (hasDetail)
            {
                o.Text.DrawProseAt(detail, textX, mid, small, HudOverlay.Fade(o.Ink.Highlight, .84f * alpha));
            }

            string cue = ActionCue(row.Press);
            if (cue.Length > 0)
            {
                o.Text.DrawRightAt(cue, panel.Right - pad, mid - (o.Text.LineHeightAt(small) * .5f), small, HudOverlay.Fade(ink, alpha));
            }

            if (row.Progress is { } progress)
            {
                DrawActionMeter(o, textX, bottom - (10f * unit), panel.Right - pad - textX, unit, ink, progress, alpha);
            }
        }
    }

    private static string ActionCue(CloseCombatPress press) => press switch
    {
        CloseCombatPress.Mash => "REPEAT",
        CloseCombatPress.Timed => "NOW",
        _ => string.Empty,
    };

    private static void DrawActionMeter(HudOverlay o, float x, float y, float width, float unit, Bgra32 ink, float progress, float alpha)
    {
        const int Segments = 16;
        float step = width / Segments;
        float fill = Math.Clamp(progress, 0f, 1f) * Segments;
        float thickness = MathF.Max(2f, 3f * unit);
        for (int i = 0; i < Segments; i++)
        {
            UiRect cell = new(x + (i * step), y, step - unit, thickness);
            o.Painter.FillRect(cell, HudOverlay.Fade(ink, .23f * alpha));
            if (fill > i)
            {
                o.Painter.FillRect(new UiRect(cell.X, cell.Y, cell.Width * MathF.Min(fill - i, 1f), thickness), HudOverlay.Fade(ink, alpha));
            }
        }
    }
}
