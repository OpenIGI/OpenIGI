using OpenIGI.Core.Graphics;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.UI.Kit.Widgets;

/// <summary>A page's heading: an accent eyebrow in monospace over a large condensed title.</summary>
/// <remarks>
/// <c>OPERATIONS</c> over <c>CAMPAIGN</c>, <c>CONFIGURATION</c> over <c>SETTINGS</c>: every page in the
/// design opens with one, so where a player is reads the same everywhere.
/// </remarks>
public class SectionTitle : UiElement
{
    private string _eyebrow;
    private string _title;

    /// <summary>Initializes a new instance of the <see cref="SectionTitle"/> class.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="eyebrow">The small caption above, shown in capitals.</param>
    /// <param name="title">The title, shown in capitals.</param>
    /// <exception cref="ArgumentNullException"><paramref name="theme"/> is <see langword="null"/>.</exception>
    public SectionTitle(UiTheme theme, string eyebrow, string title)
    {
        ArgumentNullException.ThrowIfNull(theme);
        Theme = theme;
        _eyebrow = (eyebrow ?? string.Empty).ToUpperInvariant();
        _title = (title ?? string.Empty).ToUpperInvariant();
    }

    /// <summary>Gets the theme.</summary>
    public UiTheme Theme { get; }

    /// <summary>Gets or sets the small caption above the title.</summary>
    public string Eyebrow
    {
        get => _eyebrow;
        set => _eyebrow = (value ?? string.Empty).ToUpperInvariant();
    }

    /// <summary>Gets or sets the title.</summary>
    public string Title
    {
        get => _title;
        set => _title = (value ?? string.Empty).ToUpperInvariant();
    }

    /// <summary>Gets or sets the title's size, in design units.</summary>
    public float TitleSize { get; set; } = 44f;

    /// <summary>Gets or sets the eyebrow's colour, or <see langword="null"/> for the accent.</summary>
    public Bgra32? EyebrowColor { get; set; }

    /// <summary>Gets or sets the title's colour, or <see langword="null"/> for the theme's text colour.</summary>
    public Bgra32? TitleColor { get; set; }

    /// <summary>Gets or sets the name of a kit icon (<see cref="UiTheme.Icons"/>) drawn before the eyebrow, in its colour; none for none.</summary>
    public string? EyebrowIcon { get; set; }

    // The eyebrow's icon, a little taller than its capitals, at the line's left; the room it takes, or none.
    private float IconRoom(float eyebrowPx) => EyebrowIcon is not null && Theme.Icons is not null ? (eyebrowPx * 1.5f) + (eyebrowPx * 0.6f) : 0f;

    private float DrawIcon(UiPainter painter, float eyebrowPx, UiRect line, Bgra32 ink)
    {
        if (EyebrowIcon is not { } name || Theme.Icons is not { } icons)
        {
            return 0f;
        }

        float side = eyebrowPx * 1.5f;
        return icons.TryDraw(painter, name, new UiVec2(line.X + (side * 0.5f), line.Center.Y), side, ink) ? IconRoom(eyebrowPx) : 0f;
    }

    // The large look: the line over the title in the label face at 14, the title at 56 unless the page set its own.
    private float LargeTitle => TitleSize == 44f ? 56f : TitleSize;

    private const float LargeEyebrow = 14f;

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available)
    {
        if (Theme.Large)
        {
            float size = context.Px(LargeTitle);
            float wide = MathF.Max(
                UiPainter.MeasureLabel(Theme.Heading, _eyebrow, context.Px(LargeEyebrow), 0.14f) + IconRoom(context.Px(LargeEyebrow)),
                UiPainter.MeasureLabel(Theme.Display, _title, size, 0.03f));
            float over = _eyebrow.Length > 0 ? context.Px(LargeEyebrow * 1.2f) + context.Px(8f) : 0f;
            return new UiVec2(wide, over + (size * 0.74f));
        }

        float title = context.Px(TitleSize);
        float width = MathF.Max(
            UiPainter.MeasureLabel(Theme.Mono, _eyebrow, context.Px(12f), 0.3f) + IconRoom(context.Px(12f)),
            UiPainter.MeasureLabel(Theme.Display, _title, title, 0.06f));
        return new UiVec2(width, Theme.Mono.LineHeight(context.Px(12f)) + context.Px(6f) + title);
    }

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        LayoutContext context = painter.Context;
        if (Theme.Large)
        {
            float y = Bounds.Y;
            if (_eyebrow.Length > 0)
            {
                float small = context.Px(LargeEyebrow);
                var line = new UiRect(Bounds.X, y, Bounds.Width, small * 1.2f);
                float indent = DrawIcon(painter, small, line, EyebrowColor ?? Theme.TextSecondary);
                painter.DrawLabel(Theme.Heading, _eyebrow, new UiVec2(Bounds.X + indent, UiRowStyle.CapsCenterY(Theme.Heading, small, line)), small, EyebrowColor ?? Theme.TextSecondary, 0.14f);
                y = line.Bottom + context.Px(8f);
            }

            float large = context.Px(LargeTitle);
            var titleBox = new UiRect(Bounds.X, y, Bounds.Width, large * 0.74f);
            painter.DrawLabel(Theme.Display, _title, new UiVec2(Bounds.X, UiRowStyle.CapsCenterY(Theme.Display, large, titleBox)), large, TitleColor ?? Theme.Text, 0.03f);
            return;
        }

        float eyebrow = Theme.Mono.LineHeight(context.Px(12f));
        float shift = _eyebrow.Length > 0 ? DrawIcon(painter, context.Px(12f), new UiRect(Bounds.X, Bounds.Y, Bounds.Width, eyebrow), EyebrowColor ?? Theme.Accent) : 0f;
        KitDraw.Eyebrow(painter, Theme, _eyebrow, new UiVec2(Bounds.X + shift, Bounds.Y), color: EyebrowColor);

        // line-height 1: the title's box is exactly its size, and the capitals sit in it the way CSS sets them.
        float size = context.Px(TitleSize);
        var box = new UiRect(Bounds.X, Bounds.Y + eyebrow + context.Px(6f), Bounds.Width, size);
        painter.DrawLabel(Theme.Display, _title, new UiVec2(Bounds.X, UiRowStyle.CapsCenterY(Theme.Display, size, box)), size, TitleColor ?? Theme.Text, 0.06f);
    }
}
