using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Releases.Accounts;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.UI.Kit.Leaderboards;

/// <summary>
/// The hardcore boards, under the single-player boards' switch: each player's best run through the whole campaign on one life,
/// the furthest first and then the fastest, at a difficulty and under a preset's rules; the player's own row pinned under them
/// wherever it stands. A board is the campaign's, so there is no mission to pick.
/// </summary>
public sealed class HardcoreBoardView
{
    private static readonly string[] DifficultyNames = ["Easy", "Normal", "Hard"];
    private static readonly string[] PresetNames = ["Classic", "Modern"];
    private static readonly string?[] PresetIcons = ["rules-classic", "rules-modern"];

    private readonly UiTheme _theme;
    private readonly HardcoreBoardFeed _feed;
    private readonly BoardSize _size;
    private readonly TabStrip _difficulty;
    private readonly TabStrip _presets;
    private readonly StackPanel _list = new() { Orientation = Orientation.Vertical, Spacing = 6f, Margin = new Thickness(0f, 0f, 10f, 0f) };
    private readonly StackPanel _pinned = new() { Orientation = Orientation.Vertical };
    private readonly Grid _root;
    private int _seen = -1;

    /// <summary>Initializes a new instance of the <see cref="HardcoreBoardView"/> class.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="feed">The boards.</param>
    /// <param name="size">How much room the page has.</param>
    public HardcoreBoardView(UiTheme theme, HardcoreBoardFeed feed, BoardSize size)
    {
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));
        _feed = feed ?? throw new ArgumentNullException(nameof(feed));
        _size = size;
        bool compact = size == BoardSize.Compact;
        _difficulty = LeaderboardModes.Segmented(theme, DifficultyNames, compact);
        _difficulty.SelectionChanged += _feed.ShowDifficulty;
        _presets = LeaderboardModes.Segmented(theme, PresetNames, compact);
        _presets.Icons = PresetIcons;
        _presets.SelectionChanged += i => _feed.ShowPreset(HardcoreBoardFeed.Presets[i]);

        var filters = new FlexPanel { Orientation = Orientation.Horizontal, Gap = compact ? 10f : 26f };
        filters.Add(Labelled("Difficulty", _difficulty));
        filters.Add(Labelled("Rules", _presets));
        if (!compact)
        {
            filters.Add(new Panel(), grow: 1f);
            filters.Add(new Label(theme.Mono, "Most missions cleared, then fastest", 11f, theme.TextMuted) { VerticalAlignment = VerticalAlignment.Center });
        }

        var scroll = new ScrollView(theme);
        scroll.SetContent(_list);
        _root = new Grid { RowSpacing = compact ? 8f : 14f };
        _root.ColumnDefinitions.Add(GridLength.Star);
        _root.RowDefinitions.Add(GridLength.Auto);
        _root.RowDefinitions.Add(GridLength.Star);
        _root.RowDefinitions.Add(GridLength.Auto);
        _root.Add(filters, 0, 0);
        _root.Add(scroll, 1, 0);
        _root.Add(_pinned, 2, 0);
        Sync();
    }

    /// <summary>Gets the page.</summary>
    public UiElement Root => _root;

    /// <summary>Takes in what the master has sent, and asks for what is shown when it is missing or old.</summary>
    /// <param name="shown">Whether the page is the one up.</param>
    /// <returns><see langword="true"/> when the page changed and is to be laid out again.</returns>
    public bool Update(bool shown)
    {
        _feed.Update(shown);
        if (_feed.Revision == _seen)
        {
            return false;
        }

        Sync();
        return true;
    }

    /// <summary>Shows the next difficulty's board.</summary>
    public void StepDifficulty() => _feed.ShowDifficulty((_feed.Difficulty + 1) % DifficultyNames.Length);

    /// <summary>Shows the other rules' board.</summary>
    public void StepRules() => _feed.ShowPreset(HardcoreBoardFeed.Presets[(HardcoreBoardFeed.Presets.ToList().IndexOf(_feed.Preset) + 1) % HardcoreBoardFeed.Presets.Count]);

    /// <summary>Reads the board again now.</summary>
    public void Refresh() => _feed.Refresh();

    // Everything shown made to match the feed.
    private void Sync()
    {
        _seen = _feed.Revision;
        _difficulty.SelectedIndex = _feed.Difficulty;
        _presets.SelectedIndex = Math.Max(0, HardcoreBoardFeed.Presets.ToList().IndexOf(_feed.Preset));
        _list.ClearChildren();
        _pinned.ClearChildren();
        HardcoreBoard? board = _feed.Board;
        if (board is null)
        {
            _list.AddChild(_feed.BoardState == FeedState.Failed
                ? new BoardMessage(_theme, KitIcon.Globe, "Board not reached", "The OpenIGI servers could not be reached. Try again in a moment.", warn: true)
                : new BoardMessage(_theme, KitIcon.Refresh, "Reading the board", "The hardcore runs are on their way."));
            return;
        }

        if (board.Rows.Count == 0)
        {
            _list.AddChild(new BoardMessage(_theme, KitIcon.Leaderboard, "No runs yet", "Start a hardcore run from the campaign page: every mission you clear on one life counts here."));
        }

        foreach (HardcoreBoardRow row in board.Rows)
        {
            _list.AddChild(new HardcoreRow(_theme, row, board.Missions, row.Account == _feed.You, _size));
        }

        // The player's own row, wherever it stands, when it is not among those shown.
        if (board.You is { } you && board.Rows.All(r => r.Account != you.Account))
        {
            _pinned.AddChild(new HardcoreRow(_theme, you, board.Missions, true, _size) { Margin = new Thickness(0f, 8f, 10f, 0f) });
        }
    }

    // A switch with its caption before it.
    private FlexPanel Labelled(string caption, UiElement control)
    {
        var line = new FlexPanel { Orientation = Orientation.Horizontal, Gap = 10f };
        line.Add(new Label(_theme.Mono, caption.ToUpperInvariant(), 11f, _theme.TextMuted) { VerticalAlignment = VerticalAlignment.Center });
        line.Add(control);
        return line;
    }
}

/// <summary>A hardcore board's row: the place, the player, how far through the campaign the run got as a bar and a count, and its time.</summary>
/// <param name="theme">The theme.</param>
/// <param name="row">The row.</param>
/// <param name="missions">How many missions a run has to clear.</param>
/// <param name="yours">Whether it is the asking player's own.</param>
/// <param name="size">How much room the page has.</param>
public sealed class HardcoreRow(UiTheme theme, HardcoreBoardRow row, int missions, bool yours, BoardSize size) : UiElement
{
    /// <summary>Gets the row.</summary>
    public HardcoreBoardRow Row => row;

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available) =>
        new(available.X, context.Px(size == BoardSize.Compact ? 52f : 56f));

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        LayoutContext context = painter.Context;
        UiRect box = Bounds;
        BoardLook.Tile(painter, box);
        if (yours)
        {
            painter.FillRect(new UiRect(box.X, box.Y, context.Px(3f), box.Height), theme.Accent);
        }

        bool compact = size == BoardSize.Compact;
        float middle = box.Center.Y;
        float px = context.Px(compact ? 15f : 17f);
        float left = box.X + context.Px(18f);
        Bgra32 placeInk = row.Place switch { 1 => theme.Accent, <= 3 => theme.TextBright, _ => theme.TextMuted };
        string place = row.Place.ToString(CultureInfo.InvariantCulture);
        painter.DrawLabel(theme.MonoFigures, place, new UiVec2(left, middle - (px * 0.6f)), px, placeInk, 0f);
        left += context.Px(compact ? 36f : 48f);

        // The time at the right, the count of missions before it, and a bar of the campaign between them and the name.
        float right = box.Right - context.Px(18f);
        // Fixed columns, so every row's bar and figures line up whatever their widths.
        _ = BoardLook.Right(painter, theme.MonoFigures, MissionRow.Time(row.Ticks), right, middle - (px * 0.6f), px, theme.TextBright);
        float countRight = right - context.Px(compact ? 118f : 130f);
        string count = string.Create(CultureInfo.InvariantCulture, $"{row.Cleared}/{Math.Max(missions, row.Cleared)}");
        _ = BoardLook.Right(painter, theme.MonoFigures, count, countRight, middle - (px * 0.6f), px, row.Cleared >= missions && missions > 0 ? theme.Success : theme.Accent);
        float barWidth = context.Px(compact ? 70f : 220f);
        var bar = new UiRect(countRight - context.Px(compact ? 60f : 76f) - barWidth, middle - context.Px(3f), barWidth, context.Px(6f));
        BoardLook.Bar(painter, bar, missions > 0 ? row.Cleared / (double)missions : 0d, row.Cleared >= missions && missions > 0 ? theme.Success : theme.Accent);

        float nameRoom = Math.Max(0f, bar.X - context.Px(16f) - left);
        string name = theme.BodyStrong.Fit(yours ? $"{row.Name} (you)" : row.Name, px, nameRoom);
        painter.DrawLabel(theme.BodyStrong, name, new UiVec2(left, middle - (px * 0.6f)), px, theme.TextBright, 0f);
    }
}
