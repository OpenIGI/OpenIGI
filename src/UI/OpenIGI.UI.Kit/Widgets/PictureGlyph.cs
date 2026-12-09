using OpenIGI.Core.Graphics;
using OpenIGI.UI.Drawing;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.UI.Kit.Widgets;

/// <summary>
/// A picture drawn whole in a box of a set size, in one ink -- a weapon's silhouette in a carried kit; or, where there is no
/// picture, the kit's icon of that name in its place.
/// </summary>
public sealed class PictureGlyph : UiElement
{
    private readonly UiTheme _theme;

    /// <summary>Initializes a new instance of the <see cref="PictureGlyph"/> class.</summary>
    /// <param name="theme">The theme, whose icons stand in for a missing picture.</param>
    /// <param name="picture">The picture; null to draw <paramref name="fallback"/>.</param>
    /// <param name="fallback">The kit icon drawn without a picture.</param>
    /// <param name="width">The box's width, in layout units.</param>
    /// <param name="height">The box's height, in layout units.</param>
    public PictureGlyph(UiTheme theme, UiPicture? picture, string fallback, float width, float height)
    {
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));
        Picture = picture;
        Fallback = fallback ?? string.Empty;
        BoxWidth = width;
        BoxHeight = height;
    }

    /// <summary>Gets the picture.</summary>
    public UiPicture? Picture { get; }

    /// <summary>Gets the kit icon drawn without a picture.</summary>
    public string Fallback { get; }

    /// <summary>Gets the box's width, in layout units.</summary>
    public float BoxWidth { get; }

    /// <summary>Gets the box's height, in layout units.</summary>
    public float BoxHeight { get; }

    /// <summary>Gets or sets the ink it is drawn in.</summary>
    public Bgra32 Ink { get; set; } = UiPalette.White(0.85f);

    /// <summary>Gets or sets where the picture sits across its box: 0 left, 0.5 the middle, 1 right.</summary>
    public float AlignX { get; set; } = 0.5f;

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available) =>
        new(context.Px(BoxWidth), context.Px(BoxHeight));

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        if (Picture is { } picture)
        {
            picture.DrawFit(painter, Bounds, Ink, AlignX);
            return;
        }

        float side = MathF.Min(Bounds.Width, Bounds.Height);
        _ = _theme.Icons?.TryDraw(painter, Fallback, Bounds.Center, side, Ink);
    }
}
