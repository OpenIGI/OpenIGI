using OpenIGI.Input;
using OpenIGI.UI.Editor.Input;
using OpenIGI.UI.Editor.Theme;
using OpenIGI.UI.Layout;

namespace OpenIGI.UI.Editor.Widgets;

/// <summary>An element that may be taller than the room it is given, as a <see cref="ScrollPane"/> asks it.</summary>
public interface IScrollContent
{
    /// <summary>Gets how tall the element is at a width.</summary>
    /// <param name="width">The width it is laid out at.</param>
    /// <returns>Its height, in pixels.</returns>
    float HeightAt(float width);
}

/// <summary>
/// A room that scrolls one element up and down when it is taller than the room: the wheel, the bar's thumb dragged, or a
/// child revealed. The element is clipped to the room, so nothing it holds is drawn over what is beside it.
/// </summary>
public sealed class ScrollPane : EditorElement
{
    private readonly EditorElement _content;
    private readonly ScrollModel _scroll = new();

    /// <summary>Initializes a new instance of the <see cref="ScrollPane"/> class.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="content">What it scrolls; it says how tall it is through <see cref="IScrollContent"/>, else it is as tall as the room.</param>
    public ScrollPane(EditorTheme theme, EditorElement content)
        : base(theme)
    {
        _content = content ?? throw new ArgumentNullException(nameof(content));
        AddChild(content);
    }

    /// <summary>Gets or sets how far it is scrolled, in pixels.</summary>
    public float Offset
    {
        get => _scroll.Offset;
        set => _scroll.Offset = value;
    }

    /// <inheritdoc/>
    protected override bool ClipsChildren => true;

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available) => available;

    /// <inheritdoc/>
    protected override void ArrangeContent(LayoutContext context, UiRect contentRect)
    {
        float bar = Theme.Px(10f);
        float height = _content is IScrollContent tall ? tall.HeightAt(contentRect.Width - bar) : contentRect.Height;
        _scroll.Measure(height, contentRect.Height);
        _content.Place(context, new UiRect(contentRect.X, contentRect.Y - _scroll.Offset, contentRect.Width - bar, MathF.Max(height, contentRect.Height)));
    }

    /// <inheritdoc/>
    protected internal override bool OnWheel(UiVec2 position, float notches, KeyModifiers modifiers) => _scroll.Wheel(notches, Theme.RowHeight * 3f);

    /// <inheritdoc/>
    protected internal override bool OnPointerDown(in PointerEvent e) => e.Button == MouseButton.Left && _scroll.TryGrab(Theme, Bounds, e.Position);

    /// <inheritdoc/>
    protected internal override void OnPointerMove(in PointerEvent e) => _scroll.FollowGrab(Theme, Bounds, e.Position);

    /// <inheritdoc/>
    protected internal override void OnPointerUp(in PointerEvent e) => _scroll.ReleaseGrab();

    /// <inheritdoc/>
    protected override void OnDrawOverlay(UiPainter painter) =>
        _scroll.DrawVertical(painter, Theme, Bounds, IsPointerOver ? Root?.PointerPosition : null);
}
