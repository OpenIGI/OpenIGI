using OpenIGI.Core.Collections;
using OpenIGI.Core.Graphics;
using OpenIGI.Input;
using OpenIGI.UI.Drawing;
using OpenIGI.UI.Editor.Input;
using OpenIGI.UI.Editor.Theme;
using OpenIGI.UI.Layout;

namespace OpenIGI.UI.Editor.Widgets;

/// <summary>What a <see cref="PairGrid{T}"/> shows of each item: a thing and what stands in for it.</summary>
/// <typeparam name="T">The item type.</typeparam>
public sealed class PairSource<T>
    where T : class
{
    /// <summary>Gets the items, in order.</summary>
    public required Func<IReadOnlyList<T>> Items { get; init; }

    /// <summary>Gets an item's name.</summary>
    public required Func<T, string> Label { get; init; }

    /// <summary>Gets a short line under the name: why it is matched as it is, or <see langword="null"/>.</summary>
    public Func<T, string?>? Detail { get; init; }

    /// <summary>Gets the original's picture, or <see langword="null"/> while it has none (yet).</summary>
    public Func<T, (UiImage Image, int Width, int Height)?>? Left { get; init; }

    /// <summary>Gets the stand-in's picture, or <see langword="null"/> while it has none (yet).</summary>
    public Func<T, (UiImage Image, int Width, int Height)?>? Right { get; init; }

    /// <summary>Gets how much of the whole an item is, 0 to 1, drawn as a bar; <see langword="null"/> for none.</summary>
    public Func<T, double?>? Share { get; init; }

    /// <summary>Gets how sure the pairing is, 0 to 1, drawn as a dot; <see langword="null"/> for none.</summary>
    public Func<T, double?>? Confidence { get; init; }

    /// <summary>Gets whether the stand-in is used rather than the original.</summary>
    public required Func<T, bool> UsesRight { get; init; }

    /// <summary>Gets whether there is a stand-in to use at all.</summary>
    public Func<T, bool>? CanUseRight { get; init; }

    /// <summary>Gets the toggle's two words: the original's, then the stand-in's.</summary>
    public (string Left, string Right) Choices { get; init; } = ("Keep", "Swap");
}

/// <summary>
/// Pairs as cards, one under another: a thing, an arrow, what stands in for it, its name and why, how much of the whole it is,
/// how sure the pairing is, and a two-way toggle on the card itself to use the one or the other.
/// </summary>
/// <remarks>
/// Click selects (Ctrl adds, Shift takes a run, as everywhere); the toggle flips without selecting; hovering a card says so,
/// for whatever shows the thing elsewhere; double-click or Enter activates. Keys: Up and Down move, Space flips the selected.
/// </remarks>
/// <typeparam name="T">The item type.</typeparam>
public sealed class PairGrid<T> : EditorElement
    where T : class
{
    private readonly PairSource<T> _source;
    private readonly ScrollModel _scroll = new();
    private IReadOnlyList<T> _items = [];
    private int _anchor = -1;
    private T? _hovered;

    /// <summary>Initializes a new instance of the <see cref="PairGrid{T}"/> class.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="source">What to show.</param>
    /// <param name="selection">The selection it shows and changes.</param>
    public PairGrid(EditorTheme theme, PairSource<T> source, Selection<T> selection)
        : base(theme)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        Selection = selection ?? throw new ArgumentNullException(nameof(selection));
    }

    /// <inheritdoc/>
    public override bool Focusable => true;

    /// <summary>Raised when a card's toggle is flipped, with the items flipped and whether they now use the stand-in.</summary>
    public event Action<IReadOnlyList<T>, bool>? Toggled;

    /// <summary>Raised when an item is double-clicked or Enter is pressed on it.</summary>
    public event Action<T>? ItemActivated;

    /// <summary>Raised when the pointer comes onto a card or leaves every card (with <see langword="null"/>).</summary>
    public event Action<T?>? HoverChanged;

    /// <summary>Raised on a right-click, with the item under the pointer (or none) and the point.</summary>
    public event Action<T?, UiVec2>? ContextRequested;

    /// <summary>Gets the selection.</summary>
    public Selection<T> Selection { get; }

    /// <summary>Gets or sets the text shown when there are no items.</summary>
    public string EmptyText { get; set; } = "Nothing here";

    private float CardHeight => Theme.Px(64f);

    private float Gap => Theme.Px(4f);

    private float Picture => CardHeight - Theme.Px(12f);

    /// <summary>Scrolls an item into view.</summary>
    /// <param name="item">The item.</param>
    public void Reveal(T item)
    {
        int index = IndexOf(item);
        if (index >= 0)
        {
            _scroll.Reveal(index * (CardHeight + Gap), CardHeight + Gap);
        }
    }

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available) =>
        new(float.IsFinite(available.X) ? available.X : Theme.Px(420f), float.IsFinite(available.Y) ? available.Y : Theme.Px(300f));

    /// <inheritdoc/>
    protected override void ArrangeContent(LayoutContext context, UiRect contentRect)
    {
        _items = _source.Items();
        _scroll.Measure((_items.Count * (CardHeight + Gap)) + Gap, contentRect.Height);
    }

    /// <inheritdoc/>
    protected internal override bool OnPointerDown(in PointerEvent e)
    {
        if (e.Button == MouseButton.Left && _scroll.TryGrab(Theme, Bounds, e.Position))
        {
            return true;
        }

        int index = IndexAt(e.Position);
        T? item = index >= 0 ? _items[index] : null;
        if (e.Button == MouseButton.Right)
        {
            if (item is not null && !Selection.Contains(item))
            {
                Selection.Set(item);
            }

            ContextRequested?.Invoke(item, e.Position);
            return false;
        }

        if (e.Button != MouseButton.Left)
        {
            return false;
        }

        if (item is null)
        {
            if (!e.Control && !e.Shift)
            {
                Selection.Clear();
            }

            return true;
        }

        // The toggle flips the card it is on, or every selected card when it is among them, and selects nothing.
        if (ToggleRect(index) is var (left, right) && (left.Contains(e.Position) || right.Contains(e.Position)))
        {
            bool useRight = right.Contains(e.Position);
            if (useRight && _source.CanUseRight?.Invoke(item) == false)
            {
                return true;
            }

            IReadOnlyList<T> flipped = Selection.Contains(item) ? [.. Selection.Items] : [item];
            Toggled?.Invoke(flipped, useRight);
            return true;
        }

        if (e.ClickCount == 2)
        {
            ItemActivated?.Invoke(item);
            return true;
        }

        if (e.Shift && _anchor >= 0 && _anchor < _items.Count)
        {
            (int from, int to) = _anchor < index ? (_anchor, index) : (index, _anchor);
            Selection.Set(_items.Skip(from).Take(to - from + 1));
        }
        else if (e.Control)
        {
            Selection.Toggle(item);
            _anchor = index;
        }
        else
        {
            Selection.Set(item);
            _anchor = index;
        }

        return true;
    }

    /// <inheritdoc/>
    protected internal override void OnPointerMove(in PointerEvent e)
    {
        if (_scroll.FollowGrab(Theme, Bounds, e.Position))
        {
            return;
        }

        int index = IndexAt(e.Position);
        T? over = index >= 0 ? _items[index] : null;
        if (!ReferenceEquals(over, _hovered))
        {
            _hovered = over;
            HoverChanged?.Invoke(over);
        }
    }

    /// <inheritdoc/>
    protected internal override void OnPointerUp(in PointerEvent e) => _scroll.ReleaseGrab();

    /// <inheritdoc/>
    protected internal override bool OnWheel(UiVec2 position, float notches, KeyModifiers modifiers) => _scroll.Wheel(notches, CardHeight);

    /// <inheritdoc/>
    protected internal override bool OnKeyDown(in KeyEvent e)
    {
        if (_items.Count == 0)
        {
            return false;
        }

        int current = Selection.Primary is { } primary ? IndexOf(primary) : -1;
        if (e.Key is KeyCode.Return or KeyCode.NumpadEnter && current >= 0)
        {
            ItemActivated?.Invoke(_items[current]);
            return true;
        }

        if (e.Key == KeyCode.Space && current >= 0)
        {
            T item = _items[current];
            bool useRight = !_source.UsesRight(item);
            if (!useRight || _source.CanUseRight?.Invoke(item) != false)
            {
                Toggled?.Invoke([.. Selection.Items], useRight);
            }

            return true;
        }

        int next = e.Key switch
        {
            KeyCode.Up => current - 1,
            KeyCode.Down => current + 1,
            KeyCode.Home => 0,
            KeyCode.End => _items.Count - 1,
            KeyCode.PageUp => current - Math.Max(1, (int)(Bounds.Height / (CardHeight + Gap))),
            KeyCode.PageDown => current + Math.Max(1, (int)(Bounds.Height / (CardHeight + Gap))),
            _ => int.MinValue,
        };
        if (next == int.MinValue)
        {
            return false;
        }

        next = Math.Clamp(next, 0, _items.Count - 1);
        Selection.Set(_items[next]);
        _anchor = next;
        Reveal(_items[next]);
        return true;
    }

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        painter.FillRect(Bounds, Theme.Panel);
        if (_items.Count == 0)
        {
            float width = Theme.Font.MeasureWidth(EmptyText, Theme.TextSize);
            EditorDraw.Label(painter, Theme, EmptyText, new UiRect(Bounds.Center.X - (width * 0.5f), Bounds.Y + Theme.Px(24f), width + 1f, Theme.RowHeight), Theme.TextDisabled);
            return;
        }

        painter.PushClip(Bounds);
        float step = CardHeight + Gap;
        int first = Math.Max(0, (int)(_scroll.Offset / step));
        int last = Math.Min(_items.Count - 1, (int)((_scroll.Offset + Bounds.Height) / step));
        bool active = IsFocusWithin;
        for (int index = first; index <= last; index++)
        {
            DrawCard(painter, index, ReferenceEquals(_items[index], _hovered) && IsPointerOver, active);
        }

        painter.PopClip();
    }

    /// <inheritdoc/>
    protected override void OnDrawOverlay(UiPainter painter) =>
        _scroll.DrawVertical(painter, Theme, Bounds, IsPointerOver ? Root?.PointerPosition : null);

    private UiRect CardRect(int index) =>
        new(Bounds.X + Gap, Bounds.Y + Gap + (index * (CardHeight + Gap)) - _scroll.Offset, Bounds.Width - (Gap * 2f) - Theme.Px(8f), CardHeight);

    // Narrow, as a panel docked at the side is: the toggle goes under the text rather than beside it.
    private bool Narrow => Bounds.Width < Theme.Px(460f);

    // The toggle's two halves: at the card's right end, or its bottom right corner when narrow.
    private (UiRect Left, UiRect Right) ToggleRect(int index)
    {
        UiRect card = CardRect(index);
        float half = Theme.Px(Narrow ? 44f : 52f), height = Narrow ? Theme.Px(20f) : Theme.ControlHeight;
        float y = Narrow ? card.Bottom - Theme.Px(6f) - height : card.Y + ((card.Height - height) * 0.5f);
        float x = card.Right - Theme.Px(Narrow ? 6f : 8f) - (half * 2f);
        return (new UiRect(x, y, half, height), new UiRect(x + half, y, half, height));
    }

    private int IndexAt(UiVec2 point)
    {
        if (!Bounds.Contains(point))
        {
            return -1;
        }

        int index = (int)((point.Y - Bounds.Y - Gap + _scroll.Offset) / (CardHeight + Gap));
        return index >= 0 && index < _items.Count && CardRect(index).Contains(point) ? index : -1;
    }

    private int IndexOf(T item)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (ReferenceEquals(_items[i], item))
            {
                return i;
            }
        }

        return -1;
    }

    private void DrawCard(UiPainter painter, int index, bool hovered, bool active)
    {
        T item = _items[index];
        UiRect card = CardRect(index);
        bool selected = Selection.Contains(item);
        bool right = _source.UsesRight(item);
        EditorDraw.Frame(painter, Theme, card, selected ? (active ? Theme.Selection : Theme.SelectionInactive) : hovered ? Theme.Hover : Theme.Input, selected ? Theme.Accent : Theme.Border);

        // Original, arrow, stand-in: the one in use bright, the other dimmed.
        float pad = Theme.Px(6f);
        UiRect leftPicture = new(card.X + pad, card.Y + pad, Picture, Picture);
        UiRect arrow = new(leftPicture.Right, card.Y, Theme.Px(22f), card.Height);
        UiRect rightPicture = new(arrow.Right, card.Y + pad, Picture, Picture);
        DrawPicture(painter, _source.Left?.Invoke(item), leftPicture, dim: right);
        EditorDraw.Icon(painter, Theme, Kit.KitIcon.ArrowRight, arrow, Theme.TextMuted, Theme.Px(12f));
        DrawPicture(painter, _source.CanUseRight?.Invoke(item) == false ? null : _source.Right?.Invoke(item), rightPicture, dim: !right);

        // Name and why, over the share bar.
        (UiRect toggleLeft, UiRect toggleRight) = ToggleRect(index);
        float textX = rightPicture.Right + Theme.Px(10f);
        float textWidth = MathF.Max(0f, (Narrow ? card.Right - Theme.Px(8f) : toggleLeft.X - Theme.Px(24f)) - textX);
        float barWidth = MathF.Max(0f, toggleLeft.X - textX - Theme.Px(24f));
        string label = Theme.Font.Fit(_source.Label(item), Theme.TextSize, textWidth);
        painter.DrawText(Theme.Font, label, new UiVec2(textX, card.Y + Theme.Px(8f)), Theme.TextSize, Theme.Text);
        if (_source.Detail?.Invoke(item) is { Length: > 0 } detail)
        {
            string shown = Theme.SmallFont.Fit(detail, Theme.SmallTextSize, textWidth);
            painter.DrawText(Theme.SmallFont, shown, new UiVec2(textX, card.Y + Theme.Px(28f)), Theme.SmallTextSize, Theme.TextMuted);
        }

        if (_source.Share?.Invoke(item) is { } share)
        {
            UiRect bar = new(textX, Narrow ? toggleLeft.Center.Y - Theme.Px(2f) : card.Bottom - Theme.Px(12f), barWidth, Theme.Px(4f));
            EditorDraw.Fill(painter, Theme, bar, Theme.Border, Theme.Px(2f));
            EditorDraw.Fill(painter, Theme, bar with { Width = MathF.Max(Theme.Px(2f), bar.Width * (float)Math.Clamp(share, 0, 1)) }, Theme.Accent, Theme.Px(2f));
        }

        if (_source.Confidence?.Invoke(item) is { } sure && right)
        {
            Bgra32 colour = sure >= 0.75 ? Theme.Success : sure >= 0.55 ? Theme.Warning : Theme.Error;
            float dot = Theme.Px(8f);
            EditorDraw.Fill(painter, Theme, new UiRect(toggleLeft.X - Theme.Px(16f), toggleLeft.Center.Y - (dot * 0.5f), dot, dot), colour, dot * 0.5f);
        }

        // The toggle: the half in use filled with the accent.
        bool canRight = _source.CanUseRight?.Invoke(item) != false;
        DrawHalf(painter, toggleLeft, _source.Choices.Left, !right, enabled: true);
        DrawHalf(painter, toggleRight, _source.Choices.Right, right, canRight);
    }

    private void DrawPicture(UiPainter painter, (UiImage Image, int Width, int Height)? picture, UiRect box, bool dim)
    {
        EditorDraw.Fill(painter, Theme, box, Theme.Background);
        if (picture is not { } shown)
        {
            return;
        }

        float scale = MathF.Min(box.Width / shown.Width, box.Height / shown.Height);
        float w = MathF.Round(shown.Width * scale), h = MathF.Round(shown.Height * scale);
        Bgra32 tint = dim ? new Bgra32(255, 255, 255, 110) : Bgra32.White;
        painter.DrawSprite(shown.Image, new UiRect(MathF.Round(box.Center.X - (w * 0.5f)), MathF.Round(box.Center.Y - (h * 0.5f)), w, h), new UiRect(0f, 0f, 1f, 1f), tint);
    }

    private void DrawHalf(UiPainter painter, UiRect half, string text, bool on, bool enabled)
    {
        EditorDraw.Frame(painter, Theme, half, on ? Theme.Accent : Theme.Button, on ? Theme.Accent : Theme.Border);
        float width = Theme.SmallFont.MeasureWidth(text, Theme.SmallTextSize);
        Bgra32 colour = !enabled ? Theme.TextDisabled : on ? Theme.OnAccent : Theme.Text;
        painter.DrawText(Theme.SmallFont, text, new UiVec2(MathF.Round(half.Center.X - (width * 0.5f)), MathF.Round(half.Center.Y - (Theme.SmallFont.LineHeight(Theme.SmallTextSize) * 0.5f))), Theme.SmallTextSize, colour);
    }
}
