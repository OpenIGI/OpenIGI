using OpenIGI.Core.Graphics;
using OpenIGI.UI.Drawing;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.UI.Kit.Widgets;

/// <summary>
/// One of the kit's baked icons by its atlas name (<c>assets/ui-icons/manifest.txt</c>), in a square: a mission modifier's beside
/// its row, lit in the accent while what it stands for is on. Nothing is drawn where the theme has no icons or no such name.
/// </summary>
public sealed class KitGlyph : UiElement
{
    private readonly UiTheme _theme;

    /// <summary>Initializes a new instance of the <see cref="KitGlyph"/> class.</summary>
    /// <param name="theme">The theme, whose icons it is drawn from.</param>
    /// <param name="name">The icon's name in the atlas.</param>
    /// <param name="size">The square's side, in design units.</param>
    public KitGlyph(UiTheme theme, string name, float size = 28f)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(name);
        _theme = theme;
        Name = name;
        Size = size;
    }

    /// <summary>Gets the icon's name in the atlas.</summary>
    public string Name { get; }

    /// <summary>Gets the square's side, in design units.</summary>
    public float Size { get; }

    /// <summary>Gets or sets whether it is lit, read each frame: lit in the accent, otherwise in the muted text's colour. None is always lit.</summary>
    public Func<bool>? IsLit { get; set; }

    /// <summary>Gets or sets the ink it is drawn in while lit, in place of the accent: a colour that says something of its own.</summary>
    public Bgra32? Ink { get; set; }

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available)
    {
        float side = context.Px(Size);
        return new UiVec2(side, side);
    }

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        float side = MathF.Min(Bounds.Width, Bounds.Height);
        Bgra32 ink = IsLit?.Invoke() is false ? _theme.TextMuted : Ink ?? UiPalette.Accent;
        _ = _theme.Icons?.TryDraw(painter, Name, Bounds.Center, side, ink);
    }
}
