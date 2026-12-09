using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Hardcore;
using OpenIGI.Input;
using OpenIGI.UI;
using OpenIGI.UI.Focus;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>
/// A hardcore run between its missions: the mission just cleared, the run's track and time so far, and what is carried into the
/// next -- the health left and every gun and round -- with Continue to go straight on and Later to keep the run for the campaign
/// page. Once every mission is cleared, the run's end.
/// </summary>
public sealed class HardcoreRunScreen : ShellScreen
{
    private readonly HardcoreRun _run;
    private StartStatus? _status;

    /// <summary>Initializes a new instance of the <see cref="HardcoreRunScreen"/> class.</summary>
    /// <param name="context">The shared shell context.</param>
    /// <param name="run">The run, the mission just cleared counted.</param>
    public HardcoreRunScreen(ShellContext context, HardcoreRun run)
        : base(context) => _run = run ?? throw new ArgumentNullException(nameof(run));

    /// <inheritdoc/>
    protected override ShellTab Tab => ShellTab.Campaign;

    /// <inheritdoc/>
    protected override IReadOnlyList<KeyHint> Hints => _run.IsFinished ? [new("Esc", "Campaign")] : [new("Enter", "Continue"), new("Esc", "Later")];

    /// <inheritdoc/>
    protected override bool IsPopup => true;

    /// <inheritdoc/>
    protected override void OnUpdate(float elapsedSeconds)
    {
        base.OnUpdate(elapsedSeconds);
        if (_status?.Update() == true)
        {
            RequestLayout();
        }
    }

    /// <summary>The run's time as hours, minutes and seconds, from its played ticks.</summary>
    /// <param name="ticks">The played ticks.</param>
    /// <returns>The time.</returns>
    internal static string Time(long ticks)
    {
        TimeSpan time = TimeSpan.FromSeconds(ticks / (double)Game.Scoring.MissionScore.TicksPerSecond);
        return time.TotalHours >= 1d
            ? time.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
            : time.ToString(@"m\:ss", CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    protected override UiElement? BuildContent(LayoutContext context)
    {
        UiTheme theme = Context.Theme;
        bool compact = Size == ShellSize.Compact;
        var body = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(compact ? 18f : 36f) };

        string eyebrow = string.Create(CultureInfo.InvariantCulture, $"Hardcore run · {_run.Index} of {_run.Missions.Count} cleared");
        var heading = new StackPanel { Orientation = Orientation.Vertical };
        heading.AddChild(new SectionTitle(theme, eyebrow, _run.IsFinished ? "Campaign survived" : "Mission cleared")
        {
            TitleSize = compact ? 28f : 56f,
            EyebrowColor = theme.Danger,
            EyebrowIcon = "mod-one-hit",
        });
        string lead = _run.IsFinished
            ? "Every mission on one life. The run is on the hardcore board once its missions are verified."
            : "What you finished with is all you start the next mission with: no new guns, no new rounds, no health back. The mission only hands over the tools it needs that you lack.";
        heading.AddChild(new Label(theme.Body, lead, compact ? 14f : 16f, theme.TextSecondary)
        {
            Wrap = true,
            MaxWidth = 620f,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0f, compact ? 6f : 14f, 0f, 0f),
        });
        heading.AddChild(Progress(theme, compact));

        GlassPanel kit = CarriedKitList.Build(theme, _run.IsFinished ? "Finished with" : "Carrying in", _run.Kit, Context.Host.Kit);
        if (compact)
        {
            body.AddChild(heading);
            kit.Margin = new Thickness(0f, 16f, 0f, 0f);
            body.AddChild(kit);
        }
        else
        {
            var top = new Grid { ColumnSpacing = 40f };
            top.RowDefinitions.Add(GridLength.Auto);
            top.ColumnDefinitions.Add(GridLength.Star);
            top.ColumnDefinitions.Add(GridLength.Auto);
            top.Add(heading, 0, 0);
            kit.Width = 420f;
            top.Add(kit, 0, 1);
            body.AddChild(top);
        }

        body.AddChild(Foot(theme, compact));
        var card = new GlassPanel(theme) { Tint = Bgra32.FromRgba(12, 14, 15, 240), Border = UiPalette.White(0.14f) };
        card.AddChild(body);
        if (compact)
        {
            return ScrollPage(card);
        }

        card.Width = Size == ShellSize.Wide ? 1180f : 1040f;
        card.HorizontalAlignment = HorizontalAlignment.Center;
        card.VerticalAlignment = VerticalAlignment.Center;
        return card;
    }

    // The track a mission a segment, the time so far, and what comes next.
    private StackPanel Progress(UiTheme theme, bool compact)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0f, compact ? 14f : 28f, 0f, 0f) };
        stack.AddChild(new Stat(theme, "Run time") { Value = Time(_run.Ticks), ValueSize = compact ? 28f : 40f, ValueColor = theme.Accent });
        stack.AddChild(new RunTrack(theme) { Total = _run.Missions.Count, Done = _run.Index, FillLatest = _run.Index > 0, Margin = new Thickness(0f, 16f, 0f, 0f) });
        string where = _run.IsFinished
            ? string.Create(CultureInfo.InvariantCulture, $"All {_run.Missions.Count} missions cleared")
            : Context.Missions.FirstOrDefault(m => m.Id == _run.Current) is { } next
                ? string.Create(CultureInfo.InvariantCulture, $"Next: mission {next.Number}, {next.Name}")
                : string.Create(CultureInfo.InvariantCulture, $"Mission {_run.Index + 1} of {_run.Missions.Count} next");
        stack.AddChild(new Label(theme.Body, where, 14f, theme.TextSecondary) { Margin = new Thickness(0f, 10f, 0f, 0f) });
        return stack;
    }

    // Along the foot: going on, or keeping the run for later; once done, back to the campaign.
    private Grid Foot(UiTheme theme, bool compact)
    {
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12f };
        if (_run.IsFinished)
        {
            buttons.AddChild(FootButton(theme, "BACK TO THE CAMPAIGN", "ArrowLeft", ButtonAccent.Solid, Later));
        }
        else
        {
            buttons.AddChild(FootButton(theme, "CONTINUE", "Play", ButtonAccent.Solid, Continue));
            buttons.AddChild(FootButton(theme, "LATER", "Flag", ButtonAccent.Ghost, Later));
        }

        var foot = new Grid { ColumnSpacing = 16f, Margin = new Thickness(0f, compact ? 16f : 28f, 0f, 0f) };
        foot.RowDefinitions.Add(GridLength.Auto);
        foot.ColumnDefinitions.Add(GridLength.Auto);
        foot.ColumnDefinitions.Add(GridLength.Star);
        _status = new StartStatus(theme, () => HardcoreBriefing.OffBoardsNote(Context.Host, _run));
        var left = new StackPanel { Orientation = Orientation.Vertical };
        left.AddChild(buttons);
        left.AddChild(_status.Line);
        foot.Add(left, 0, 0);
        if (!compact)
        {
            KeyHintBar keys = PopupHints();
            keys.VerticalAlignment = VerticalAlignment.Center;
            foot.Add(keys, 0, 1);
        }

        return foot;
    }

    private static Button FootButton(UiTheme theme, string text, string glyph, ButtonAccent accent, Action pressed)
    {
        var button = new Button(theme, text)
        {
            LeadingGlyph = (painter, centre, size, ink) => theme.Icons?.TryDraw(painter, glyph, centre, size, ink),
            Accent = accent,
            Height = 44f,
            Padding = new Thickness(18f, 0f),
            VerticalAlignment = VerticalAlignment.Center,
        };
        button.Activated += _ => pressed();
        return button;
    }

    // The next mission, started as the run's.
    private void Continue() => Context.Host.StartHardcore(_run);

    // Out to the campaign page, the run kept: its Hardcore run tile resumes it.
    private void Later() => Context.Host.AbandonMission();

    /// <inheritdoc/>
    protected override bool HandleInput(UiNavigation nav, InputState input)
    {
        if (nav.Back)
        {
            Later();
            return false;
        }

        return base.HandleInput(nav, input);
    }
}
