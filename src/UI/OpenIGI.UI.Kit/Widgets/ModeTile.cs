using OpenIGI.Core.Graphics;
using OpenIGI.UI.Animation;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Text;
using OpenIGI.UI.Widgets;

namespace OpenIGI.UI.Kit.Widgets;

/// <summary>
/// A way to play a mission other than as it ships, as a tile one of a strip of them: its icon in a square on the left, its
/// title over a line saying what it holds now, and a chevron that brightens with focus. A tile whose <see cref="IsLit"/> is
/// set (modifiers in force, a run under way) carries an accent bar down its left edge, so a glance across the strip says
/// which of them is in play.
/// </summary>
public class ModeTile : Control
{
    /// <summary>Initializes a new instance of the <see cref="ModeTile"/> class.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="title">The tile's title, shown in capitals.</param>
    /// <param name="icon">The name of the kit icon drawn in its square.</param>
    public ModeTile(UiTheme theme, string title, string icon)
        : base(theme)
    {
        Title = title ?? string.Empty;
        Icon = icon ?? string.Empty;
    }

    /// <summary>Gets the tile's title.</summary>
    public string Title { get; }

    /// <summary>Gets the name of the kit icon drawn in its square.</summary>
    public string Icon { get; }

    /// <summary>Gets or sets the line under the title: what the tile holds now, cut to fit with an ellipsis.</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether what the tile stands for is in play now.</summary>
    public bool IsLit { get; set; }

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available) =>
        new(float.IsFinite(available.X) ? available.X : context.Px(240f), context.Px(Theme.Large ? 72f : 64f));

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        LayoutContext context = painter.Context;
        float appear = Visual.Appear;
        float hot = MathF.Max(Visual.Focus, IsPointerOver ? 1f : 0f);
        UiRect box = Bounds;
        float line = context.Px(1f);

        painter.FillRect(box, UiPalette.Fade(Interpolate.Lerp(UiPalette.InkAt(0.55f), UiPalette.AccentAt(0.1f), hot), appear));
        painter.StrokeRect(box, context.Px(hot > 0.5f ? 2f : 1f), UiPalette.Fade(Interpolate.Lerp(UiPalette.White(0.12f), Theme.Accent, hot), appear));
        if (IsLit)
        {
            painter.FillRect(new UiRect(box.X, box.Y, context.Px(3f), box.Height), UiPalette.Fade(Theme.Accent, appear));
        }

        // The icon in a square of its own, the height of the tile less its padding.
        float pad = context.Px(12f);
        float square = box.Height - (pad * 2f);
        var well = new UiRect(box.X + pad, box.Y + pad, square, square);
        painter.FillRect(well, UiPalette.Fade(IsLit ? UiPalette.AccentAt(0.14f) : UiPalette.White(0.04f), appear));
        painter.StrokeRect(well, line, UiPalette.Fade(IsLit ? UiPalette.AccentAt(0.4f) : UiPalette.White(0.08f), appear));
        Bgra32 iconInk = UiPalette.Fade(IsLit || hot > 0.5f ? Theme.Accent : Theme.TextLabel, appear);
        Theme.Icons?.TryDraw(painter, Icon, well.Center, square * 0.56f, iconInk);

        // The chevron, nudged right as focus arrives.
        float chevron = context.Px(12f);
        float chevronX = box.Right - pad - chevron + (context.Px(3f) * hot);
        KitIcons.Draw(painter, KitIcon.ChevronRight, new UiVec2(chevronX + (chevron * 0.5f), box.Center.Y), chevron, UiPalette.Fade(Interpolate.Lerp(Theme.TextMuted, Theme.Accent, hot), appear));

        float left = well.Right + context.Px(12f);
        float width = MathF.Max(0f, chevronX - context.Px(10f) - left);
        float titleSize = context.Px(Theme.Large ? 17f : 15f);
        float valueSize = context.Px(Theme.Large ? 14f : 13f);
        float titleHeight = titleSize * 0.74f;
        float gap = context.Px(8f);
        float valueHeight = Theme.Body.LineHeight(valueSize);
        float top = box.Center.Y - ((titleHeight + gap + valueHeight) * 0.5f);

        string title = TextFit.ToWidth(Theme.Heading, Title.ToUpperInvariant(), titleSize, width, 0.12f);
        var titleBox = new UiRect(left, top, width, titleHeight);
        painter.DrawLabel(Theme.Heading, title, new UiVec2(left, UiRowStyle.CapsCenterY(Theme.Heading, titleSize, titleBox)), titleSize, UiPalette.Fade(Interpolate.Lerp(Theme.Text, Theme.TextBright, hot), appear), 0.12f);

        string value = TextFit.ToWidth(Theme.Body, Value, valueSize, width);
        painter.DrawText(Theme.Body, value, new UiVec2(left, titleBox.Bottom + gap), valueSize, UiPalette.Fade(IsLit ? Theme.Accent : Theme.TextSecondary, appear));
    }
}
