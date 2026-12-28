using OpenIGI.Core.Graphics;
using OpenIGI.Editor.Automation.Director;
using OpenIGI.Input;
using OpenIGI.UI;
using OpenIGI.UI.Editor.Input;
using OpenIGI.UI.Editor.Theme;
using OpenIGI.UI.Editor.Widgets;
using OpenIGI.UI.Kit;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Text;

namespace OpenIGI.Editor.Panels;

/// <summary>
/// The Director: a chat in which an assistant builds the open mission with the editor's own tools. Each tool it runs is one
/// step of the History, so anything it does undoes like any other edit.
/// </summary>
internal sealed class DirectorPanel : EditorElement
{
    private readonly Func<DirectorSession?> _session;
    private readonly Func<bool> _hasKey;
    private readonly Action<string> _setKey;
    private readonly TextField _input;
    private readonly TextField _key;
    private readonly Button _send;
    private readonly Button _stop;
    private readonly Button _clear;
    private readonly ScrollModel _scroll = new();
    private readonly List<(string Text, Bgra32 Ink, bool Strong, bool Gap)> _lines = [];
    private int _seen = -1;
    private float _wrappedAt = -1;
    private volatile bool _dirty = true;
    private DirectorSession? _watched;

    /// <summary>Initializes a new instance of the <see cref="DirectorPanel"/> class.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="session">Gets the Director (made once there is a key), or none.</param>
    /// <param name="hasKey">Whether a key is kept.</param>
    /// <param name="setKey">Keeps a key, sealed for this user.</param>
    public DirectorPanel(EditorTheme theme, Func<DirectorSession?> session, Func<bool> hasKey, Action<string> setKey)
        : base(theme)
    {
        _session = session;
        _hasKey = hasKey;
        _setKey = setKey;
        _input = new TextField(theme) { Placeholder = "Ask the Director: \"Build a radar outpost with three guard towers and an intro cutscene\"", SelectAllOnFocus = false };
        _input.Committed += _ => Send();
        _key = new TextField(theme) { Placeholder = "Paste an access key for the assistant service, then press Enter", SelectAllOnFocus = false };
        _key.Committed += text =>
        {
            if (text.Trim().Length > 0)
            {
                _setKey(text.Trim());
                _key.Accept(string.Empty);
                _dirty = true;
            }
        };
        _send = new Button(theme, "Send", KitIcon.Play) { Style = ButtonStyle.Primary };
        _send.Clicked += Send;
        _stop = new Button(theme, "Stop");
        _stop.Clicked += () => _session()?.Stop();
        _clear = new Button(theme, "New chat");
        _clear.Clicked += () => _session()?.Clear();
        AddChild(_key);
        AddChild(_input);
        AddChild(_send);
        AddChild(_stop);
        AddChild(_clear);
    }

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available) => available;

    /// <inheritdoc/>
    protected override void ArrangeContent(LayoutContext context, UiRect contentRect)
    {
        float pad = Theme.Px(6f);
        float h = Theme.ControlHeight;
        float button = Theme.Px(84f);
        bool keyed = _hasKey();
        UiRect bottom = new(contentRect.X + pad, contentRect.Bottom - pad - h, contentRect.Width - (pad * 2f), h);
        _clear.Place(context, new UiRect(bottom.Right - button, bottom.Y, button, h));
        _stop.Place(context, new UiRect(bottom.Right - (button * 2f) - pad, bottom.Y, button, h));
        _send.Place(context, new UiRect(bottom.Right - (button * 3f) - (pad * 2f), bottom.Y, button, h));
        UiRect field = new(bottom.X, bottom.Y, bottom.Width - (button * 3f) - (pad * 3f), h);
        _input.Place(context, keyed ? field : default);
        _key.Place(context, keyed ? default : field);
        _scroll.Measure(_lines.Count * Line, TranscriptRect.Height);
    }

    /// <inheritdoc/>
    protected override bool OnWheel(UiVec2 position, float notches, KeyModifiers modifiers) => _scroll.Wheel(notches, Line * 3f);

    /// <inheritdoc/>
    protected override bool OnPointerDown(in PointerEvent e) => e.Button == MouseButton.Left && _scroll.TryGrab(Theme, TranscriptRect, e.Position);

    /// <inheritdoc/>
    protected override void OnPointerMove(in PointerEvent e) => _scroll.FollowGrab(Theme, TranscriptRect, e.Position);

    /// <inheritdoc/>
    protected override void OnPointerUp(in PointerEvent e) => _scroll.ReleaseGrab();

    /// <summary>Stops listening for replies before the session is replaced or closed.</summary>
    public void Release()
    {
        if (_watched is not null)
        {
            _watched.Changed -= MarkDirty;
            _watched = null;
        }
    }

    /// <inheritdoc/>
    protected override void OnUpdate(float elapsedSeconds)
    {
        DirectorSession? session = _session();
        if (!ReferenceEquals(session, _watched))
        {
            Release();
            _watched = session;
            if (session is not null)
            {
                session.Changed += MarkDirty;
            }

            _dirty = true;
        }

        bool busy = session?.IsBusy ?? false;
        _send.IsEnabled = session is not null && !busy;
        _stop.IsEnabled = busy;
        _clear.IsEnabled = session is not null && !busy;
        _input.IsEnabled = session is not null;
    }

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        painter.FillRect(Bounds, Theme.Panel);
        UiRect transcript = TranscriptRect;
        Rewrap(transcript.Width - Theme.Px(16f));
        painter.PushClip(transcript);
        UiFont font = Theme.Font;
        UiFont strong = Theme.StrongFont;
        float size = Theme.TextSize;
        for (int i = 0; i < _lines.Count; i++)
        {
            float y = transcript.Y + (i * Line) - _scroll.Offset;
            if (y + Line < transcript.Y || y > transcript.Bottom)
            {
                continue;
            }

            (string text, Bgra32 ink, bool bold, _) = _lines[i];
            painter.DrawText(bold ? strong : font, text, new UiVec2(transcript.X + Theme.Px(8f), MathF.Round(y)), size, ink);
        }

        painter.PopClip();
        _scroll.DrawVertical(painter, Theme, transcript, IsPointerOver ? Root?.PointerPosition : null);
        if (_lines.Count == 0)
        {
            string hint = _hasKey()
                ? "Describe a mission, a map, a building or a cutscene. Everything the Director does is in the History, one step a tool."
                : "The Director needs an access key for the assistant service. It is kept sealed for your user on this machine.";
            EditorDraw.Label(painter, Theme, hint, new UiRect(transcript.X + Theme.Px(8f), transcript.Y + Theme.Px(8f), transcript.Width - Theme.Px(16f), Theme.RowHeight), Theme.TextMuted);
        }
    }

    private float Line => Theme.Font.LineHeight(Theme.TextSize) + Theme.Px(2f);

    private UiRect TranscriptRect =>
        UiRect.FromEdges(Bounds.X, Bounds.Y + Theme.Px(4f), Bounds.Right, Bounds.Bottom - Theme.ControlHeight - Theme.Px(14f));

    private void MarkDirty() => _dirty = true;

    private void Send()
    {
        if (_session() is { IsBusy: false } session && session.Ask(_input.Text))
        {
            _input.Accept(string.Empty);
        }
    }

    // The transcript laid out in lines of the panel's width, kept at the bottom while it grows.
    private void Rewrap(float width)
    {
        IReadOnlyList<DirectorEntry> entries = _watched?.Entries ?? [];
        if (!_dirty && _seen == entries.Count && Math.Abs(_wrappedAt - width) < 0.5f)
        {
            return;
        }

        bool atBottom = _scroll.Offset >= (_lines.Count * Line) - TranscriptRect.Height - Line;
        _dirty = false;
        _seen = entries.Count;
        _wrappedAt = width;
        _lines.Clear();
        foreach (DirectorEntry entry in entries)
        {
            (string who, Bgra32 ink, Bgra32 body) = entry.Role switch
            {
                DirectorRole.User => ("You", Theme.Accent, Theme.Text),
                DirectorRole.Assistant => ("Director", Theme.Success, Theme.Text),
                DirectorRole.Tool => (entry.Failed ? "Tool (failed)" : "Tool", entry.Failed ? Theme.Error : Theme.Info, Theme.TextMuted),
                _ => ("Note", Theme.Warning, Theme.Warning),
            };
            _lines.Add((who, ink, true, true));
            foreach (string paragraph in entry.Text.Split('\n'))
            {
                foreach (string line in Wrap(paragraph, width))
                {
                    _lines.Add((line, body, false, false));
                }
            }

            _lines.Add((string.Empty, body, false, true));
        }

        _scroll.Measure(_lines.Count * Line, TranscriptRect.Height);
        if (atBottom)
        {
            _scroll.Offset = _scroll.MaxOffset;
        }
    }

    private List<string> Wrap(string text, float room)
    {
        UiFont font = Theme.Font;
        float size = Theme.TextSize;
        List<string> lines = [];
        string line = string.Empty;
        foreach (string word in text.Split(' '))
        {
            string tried = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && font.MeasureWidth(tried, size) > room)
            {
                lines.Add(line);
                line = word;
            }
            else
            {
                line = tried;
            }
        }

        lines.Add(line);
        return lines;
    }
}
