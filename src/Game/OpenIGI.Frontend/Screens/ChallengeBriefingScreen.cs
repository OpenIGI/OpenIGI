using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Modifiers;
using OpenIGI.Input;
using OpenIGI.UI;
using OpenIGI.UI.Kit;
using OpenIGI.UI.Focus;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>What a challenge's briefing says and starts.</summary>
/// <param name="Eyebrow">The kind of challenge, over the title: <c>Daily challenge · 9 Dec 2026</c>.</param>
/// <param name="Icon">The kit icon beside the eyebrow.</param>
/// <param name="Title">The mission it is played on, by name.</param>
/// <param name="Lines">What there is to know about it before it starts, a line each.</param>
/// <param name="Modifiers">The modifiers it is played under.</param>
/// <param name="Play">What the play button says.</param>
/// <param name="PlaySubtitle">The line under it: the mission and the difficulty.</param>
/// <param name="Aside">A quieter action under Play: for a run under way, starting over; for one not yet begun, dealing again.</param>
/// <param name="Start">Puts the challenge in force and starts its mission.</param>
/// <param name="Panel">What is shown in place of the modifier list, for a challenge played under none: a hardcore run's kit.</param>
/// <param name="Headline">The stat over Play in place of the points multiplier, with what is said under it.</param>
/// <param name="Status">A line said under Play that may change while the page is open; null for nothing.</param>
public sealed record ChallengeBriefing(
    string Eyebrow,
    string Icon,
    string Title,
    IReadOnlyList<string> Lines,
    MissionModifiers Modifiers,
    string Play,
    string PlaySubtitle,
    Action Start,
    BriefingAside? Aside = null,
    Func<UiTheme, UiElement>? Panel = null,
    BriefingHeadline? Headline = null,
    Func<string?>? Status = null);

/// <summary>The stat a briefing shows over Play in place of the points multiplier.</summary>
/// <param name="Caption">What the stat is.</param>
/// <param name="Value">Its value.</param>
/// <param name="Note">What is said under it.</param>
public sealed record BriefingHeadline(string Caption, string Value, string Note);

/// <summary>A briefing's quieter action under Play.</summary>
/// <param name="Caption">What it says.</param>
/// <param name="Icon">The icon atlas glyph drawn before it.</param>
/// <param name="Tooltip">What it does, said in full.</param>
/// <param name="Confirm">What it says after a first press, when it throws something away and asks first; <see langword="null"/> acts at once.</param>
/// <param name="Pressed">What it does: the briefing to show in this one's place -- the page stays, only what it says changes -- or
/// <see langword="null"/> when there is none.</param>
public sealed record BriefingAside(string Caption, string Icon, string Tooltip, string? Confirm, Func<ChallengeBriefing?> Pressed);

/// <summary>
/// A campaign-wide challenge's briefing, opened from the top of the campaign page's mission list before anything starts: the
/// mission it is played on, every modifier in the set with what it does, what the set makes the run worth, and Play. Nothing is
/// put in force until Play, so backing out leaves the player's own modifiers as they were.
/// </summary>
public sealed class ChallengeBriefingScreen : ShellScreen
{
    private readonly int _returnTo;
    private ChallengeBriefing _briefing;

    // What a new deal changes in place, kept from the last build.
    private StackPanel? _column;
    private PrimaryAction? _play;
    private Button? _aside;
    private StartStatus? _status;
    private Stat? _worth;
    private bool _asked;

    /// <summary>Initializes a new instance of the <see cref="ChallengeBriefingScreen"/> class.</summary>
    /// <param name="context">The shared shell context.</param>
    /// <param name="briefing">What it says and starts.</param>
    /// <param name="returnTo">The mission the campaign page goes back to, by id.</param>
    public ChallengeBriefingScreen(ShellContext context, ChallengeBriefing briefing, int returnTo)
        : base(context)
    {
        _briefing = briefing ?? throw new ArgumentNullException(nameof(briefing));
        _returnTo = returnTo;
    }

    /// <inheritdoc/>
    protected override ShellTab Tab => ShellTab.Campaign;

    /// <inheritdoc/>
    protected override IReadOnlyList<KeyHint> Hints => [new("Enter", _briefing.Play), new("Esc", "Back")];

    private bool Compact => Size == ShellSize.Compact;

    /// <inheritdoc/>
    protected override void OnUpdate(float elapsedSeconds)
    {
        base.OnUpdate(elapsedSeconds);
        if (_status?.Update() == true)
        {
            RequestLayout();
        }
    }

    /// <inheritdoc/>
    protected override UiElement? BuildContent(LayoutContext context)
    {
        UiTheme theme = Context.Theme;
        bool compact = Compact;
        _column = new StackPanel { Orientation = Orientation.Vertical, Spacing = compact ? 10f : 18f };
        _play = new PrimaryAction(theme, _briefing.Play)
        {
            Key = Context.Host.TouchScreen || compact ? string.Empty : "Enter",
            Subtitle = _briefing.PlaySubtitle,
        };
        _play.Activated += _ => _briefing.Start();
        _aside = AsideButton(theme);
        _status = new StartStatus(theme, () => _briefing.Status?.Invoke());
        FillColumn(theme);
        if (compact)
        {
            return ScrollPage(_column);
        }

        // The briefing scrolls on the left; what the run is worth, and Play, stay in sight on the right.
        _column.MaxWidth = 1040f;
        _column.Margin = new Thickness(SideMargin, 40f, 24f, 24f);
        var scroll = new ScrollView(theme);
        scroll.SetContent(_column);
        var page = new Grid { ColumnSpacing = 0f };
        page.RowDefinitions.Add(GridLength.Star);
        page.ColumnDefinitions.Add(GridLength.Star);
        page.ColumnDefinitions.Add(GridLength.Auto);
        page.Add(scroll, 0, 0);
        page.Add(BuildSummary(theme), 0, 1);
        return page;
    }

    /// <inheritdoc/>
    protected override bool HandleInput(UiNavigation nav, InputState input)
    {
        ArgumentNullException.ThrowIfNull(nav);

        // Back is to the campaign page, on the mission it had shown.
        if (nav.Back)
        {
            Context.Stack.Reset(new CampaignScreen(Context, _returnTo));
            return false;
        }

        return base.HandleInput(nav, input);
    }

    // The briefing's words: its title, its lines and its modifiers -- and, on a narrow screen, Play and the aside under them.
    private void FillColumn(UiTheme theme)
    {
        if (_column is null)
        {
            return;
        }

        bool compact = Compact;
        _column.ClearChildren();
        _column.AddChild(new SectionTitle(theme, _briefing.Eyebrow, _briefing.Title)
        {
            TitleSize = compact ? 32f : 88f,
            EyebrowColor = theme.Accent,
            EyebrowIcon = _briefing.Icon,
            Margin = new Thickness(0f, 0f, 0f, compact ? 4f : 10f),
        });

        foreach (string line in _briefing.Lines)
        {
            _column.AddChild(new Label(theme.Body, line, compact ? 15f : 20f, theme.TextSecondary) { Wrap = true });
        }

        if ((_briefing.Panel?.Invoke(theme) ?? ModifierList.Build(theme, "Played under", _briefing.Modifiers, Context.ActiveTitleId, withPoints: compact)) is { } list)
        {
            list.Margin = new Thickness(0f, compact ? 4f : 12f, 0f, 0f);
            _column.AddChild(list);
        }

        if (compact && _play is not null)
        {
            _column.AddChild(_play);
            if (_aside is not null)
            {
                _column.AddChild(_aside);
            }

            if (_status is not null)
            {
                _column.AddChild(_status.Line);
            }
        }
    }

    // Another briefing in this one's place, the page kept: only the words, the modifiers, the worth and the buttons' captions change.
    private void Show(ChallengeBriefing next)
    {
        UiTheme theme = Context.Theme;
        _briefing = next;
        FillColumn(theme);
        if (_play is not null)
        {
            _play.Title = next.Play;
            _play.Subtitle = next.PlaySubtitle;
        }

        if (_aside is not null && next.Aside is { } aside)
        {
            _aside.Text = aside.Caption;
            _aside.Tooltip = aside.Tooltip;
            _asked = aside.Confirm is null;
        }

        if (_worth is not null)
        {
            SetWorth(theme, _worth);
        }

        RefreshHints();
        RequestLayout();
    }

    // The briefing's quieter action under Play. One that throws something away asks first: the first press says so, the second does it.
    private Button? AsideButton(UiTheme theme)
    {
        if (_briefing.Aside is not { } first)
        {
            return null;
        }

        var button = new Button(theme, first.Caption)
        {
            Accent = ButtonAccent.Ghost,
            LeadingGlyph = (painter, centre, size, ink) => _ = theme.Icons?.TryDraw(painter, first.Icon, centre, size, ink),
            GlyphSize = 20f,
            TextSize = 16f,
            Tracking = 0.12f,
            Padding = new Thickness(20f, 0f),
            Height = 44f,
            Margin = new Thickness(0f, 12f, 0f, 0f),
            Tooltip = first.Tooltip,
        };
        _asked = first.Confirm is null;
        button.Activated += _ =>
        {
            if (_briefing.Aside is not { } aside)
            {
                return;
            }

            if (!_asked)
            {
                _asked = true;
                button.Text = aside.Confirm!;
                return;
            }

            if (aside.Pressed() is { } next)
            {
                Show(next);
            }
        };
        return button;
    }

    // What the set makes the run worth, in the stat over Play.
    private void SetWorth(UiTheme theme, Stat stat)
    {
        if (_briefing.Headline is { } headline)
        {
            stat.Value = headline.Value;
            stat.ValueColor = theme.Accent;
            return;
        }

        float multiplier = ModifierCatalog.ScoreMultiplier(_briefing.Modifiers, Context.ActiveTitleId);
        stat.Value = string.Create(CultureInfo.InvariantCulture, $"×{multiplier:0.00}");
        stat.ValueColor = multiplier == 1f ? theme.TextMuted : theme.Accent;
    }

    // What the set makes the run worth and where it is ranked, over Play.
    private GlassPanel BuildSummary(UiTheme theme)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(28f) };
        _worth = new Stat(theme, _briefing.Headline?.Caption ?? "Points multiplier") { ValueSize = 56f };
        SetWorth(theme, _worth);
        stack.AddChild(_worth);
        stack.AddChild(new Label(theme.Body, _briefing.Headline?.Note ?? "Ranked on a board of its own", 15f, theme.TextSecondary) { Wrap = true, Margin = new Thickness(0f, 14f, 0f, 0f) });
        if (_play is not null)
        {
            _play.Width = float.NaN;
            _play.Margin = new Thickness(0f, 28f, 0f, 0f);
            stack.AddChild(_play);
        }

        if (_aside is not null)
        {
            stack.AddChild(_aside);
        }

        if (_status is not null)
        {
            stack.AddChild(_status.Line);
        }

        var panel = new GlassPanel(theme)
        {
            Tint = Bgra32.FromRgba(12, 14, 15, 225),
            Border = UiPalette.White(0.12f),
            Width = Size == ShellSize.Wide ? 400f : 340f,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(24f, 40f, SideMargin, 24f),
        };
        panel.AddChild(stack);
        return panel;
    }
}
