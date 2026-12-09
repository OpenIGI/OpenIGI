using OpenIGI.Input;
using OpenIGI.UI;
using OpenIGI.UI.Focus;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>
/// The pause menu: the shell's home page while a mission is running. The frozen level blurs behind it, and
/// the page offers the mission back — RESUME, large — or a restart, or a way out.
/// </summary>
public sealed class PauseScreen : ShellScreen
{
    /// <summary>Initializes a new instance of the <see cref="PauseScreen"/> class.</summary>
    /// <param name="context">The shared shell context.</param>
    public PauseScreen(ShellContext context)
        : base(context)
    {
    }

    /// <inheritdoc/>
    protected override ShellTab Tab => ShellTab.Home;

    /// <inheritdoc/>
    protected override IReadOnlyList<KeyHint> Hints => [new("Enter", "Select"), new("Q E", "Sections"), new("Esc", "Resume")];

    /// <inheritdoc/>
    /// <remarks>
    /// A title that keeps its own save games of the mission adds loading them, as I.G.I. 2's menu lists a mission's saves beside
    /// its restart. Saving is not here: a mission is saved from the player's computer, as I.G.I. 2 saves.
    /// </remarks>
    protected override UiElement? BuildContent(LayoutContext context)
    {
        List<(string Text, ButtonAccent Accent, Action Activated)> actions = [];

        // A co-op client's mission is its host's: the host restarts, saves and loads it, and this game follows.
        // On a touch screen, the way to its layout editor: the pause button is on the screen in play, so this is two taps away.
        if (Context.Host.TouchScreen)
        {
            actions.Add(("CUSTOMISE CONTROLS", ButtonAccent.Ghost, () => Context.Host.EditTouchLayout()));
        }

        if (Context.Host.Coop?.Status is { Phase: CoopPhase.Playing, Hosting: false })
        {
            actions.Add(("LEAVE ROOM", ButtonAccent.Destructive, () => Context.Host.AbandonMission()));
            return MissionActions.Build(
                Context.Theme, "Co-op", "Paused", Context.Theme.Accent, ("Resume", () => Context.Host.ResumeMission()), actions, aside: PlayedUnder());
        }

        if (Context.Host.MissionSaves is { } saves)
        {
            actions.Add(("LOAD GAME", ButtonAccent.Ghost, () => Context.Stack.Reset(new MissionSavesScreen(Context, saves))));
        }

        // A hardcore run's one life has no restart, and leaving its mission loses the run.
        if (HardcoreLine.InRun)
        {
            actions.Add(("ABANDON RUN", ButtonAccent.Destructive, () => Context.Host.AbandonMission()));
            return MissionActions.Build(
                Context.Theme, "Hardcore", "Paused", Context.Theme.Danger, ("Resume", () => Context.Host.ResumeMission()), actions, aside: HardcoreLine.Build(Context.Theme, Context));
        }

        actions.Add(("RESTART MISSION", ButtonAccent.Ghost, () => Context.Host.RestartMission()));
        actions.Add(("ABANDON MISSION", ButtonAccent.Destructive, () => Context.Host.AbandonMission()));
        return MissionActions.Build(
            Context.Theme, "Operation", "Paused", Context.Theme.Accent, ("Resume", () => Context.Host.ResumeMission()), actions, aside: PlayedUnder());
    }

    // The modifiers the mission is being played under, beside the actions; none while it is played as it ships.
    private GlassPanel? PlayedUnder() => ModifierList.Build(Context.Theme, "Playing under", Game.Modifiers.MissionModifiers.Current, Context.ActiveTitleId);

    /// <inheritdoc/>
    protected override bool HandleInput(UiNavigation nav, InputState input)
    {
        // ShellScreen answers Back first, because an open title list takes the press for itself; what it
        // hands back is a back press nothing wanted, and on this page that means Resume rather than a pop.
        if (base.HandleInput(nav, input))
        {
            Context.Host.ResumeMission();
        }

        return false;
    }
}

/// <summary>The block the pause and mission-failed pages share: a title over one primary action and a column of secondary ones.</summary>
internal static class MissionActions
{
    public static UiElement Build(
        UiTheme theme,
        string eyebrow,
        string title,
        Core.Graphics.Bgra32 eyebrowColor,
        (string Text, Action Activated) primary,
        IReadOnlyList<(string Text, ButtonAccent Accent, Action Activated)> secondary,
        string? eyebrowIcon = null,
        UiElement? aside = null)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(secondary);

        // The theme carries the page's measures: a compact page's column is narrower, its buttons a thumb tall and
        // no taller, and it scrolls if a short screen cannot hold them all.
        bool compact = ShellSizes.IsCompact(theme);
        var column = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = compact ? 8f : 12f,
            Width = compact ? 340f : 460f,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = compact ? VerticalAlignment.Top : VerticalAlignment.Center,
            Margin = compact ? new Thickness(16f, 16f, 16f, 16f) : new Thickness(80f, 0f, 0f, 0f),
        };

        column.AddChild(new SectionTitle(theme, eyebrow, title)
        {
            TitleSize = compact ? 40f : 112f,
            EyebrowColor = eyebrowColor,
            EyebrowIcon = eyebrowIcon,
            Margin = new Thickness(0f, 0f, 0f, compact ? 8f : 28f),
        });

        var main = new PrimaryAction(theme, primary.Text) { Margin = new Thickness(0f, 0f, 0f, compact ? 0f : 8f) };
        if (compact)
        {
            main.Height = 48f;
            main.TitleSize = 18f;
            main.CutCorner = 10f;
            main.SidePadding = 16f;
        }

        main.Activated += _ => primary.Activated();
        column.AddChild(main);

        foreach ((string text, ButtonAccent accent, Action activated) in secondary)
        {
            var button = new Button(theme, text)
            {
                Accent = accent,
                TextSize = compact ? 15f : 17f,
                Tracking = 0.12f,
                Height = compact ? 44f : 56f,
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            button.Activated += _ => activated();
            column.AddChild(button);
        }

        if (!compact)
        {
            if (aside is null)
            {
                return column;
            }

            // What the page has to say beside its actions -- the modifiers the run is played under -- held to the right of the
            // screen, clear of the page's title, which runs wider than the column of actions under it.
            aside.Width = 560f;
            aside.VerticalAlignment = VerticalAlignment.Center;
            aside.Margin = new Thickness(48f, 0f, 80f, 0f);
            var page = new Grid();
            page.RowDefinitions.Add(GridLength.Star);
            page.ColumnDefinitions.Add(GridLength.Auto);
            page.ColumnDefinitions.Add(GridLength.Star);
            page.ColumnDefinitions.Add(GridLength.Auto);
            page.Add(column, 0, 0);
            page.Add(aside, 0, 2);
            return page;
        }

        if (aside is not null)
        {
            aside.Margin = new Thickness(0f, 8f, 0f, 0f);
            column.AddChild(aside);
        }

        var scroll = new ScrollView(theme);
        scroll.SetContent(column);
        return scroll;
    }
}
