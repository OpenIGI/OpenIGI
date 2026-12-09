using OpenIGI.Input;
using OpenIGI.UI;
using OpenIGI.UI.Focus;
using OpenIGI.UI.Kit;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>Which top-level section of the shell a screen is.</summary>
public enum ShellTab
{
    /// <summary>The landing page — the bar over the showcase, nothing selected.</summary>
    Home,

    /// <summary>The campaign / mission select.</summary>
    Campaign,

    /// <summary>Community maps: published, installed, played.</summary>
    Maps,

    /// <summary>Multiplayer: the server browser, joining by code, parties and hosting every mode.</summary>
    Coop,

    /// <summary>The official servers' leaderboards and players' records.</summary>
    Leaderboard,

    /// <summary>The settings.</summary>
    Settings,

    /// <summary>Profiles and saves.</summary>
    Profile,

    /// <summary>The extras.</summary>
    Extras,
}

/// <summary>
/// The common frame every shell page shares: a header across the top — the game switcher, the section tabs
/// between their Q and E keys, the operative and Quit — a footer of key hints across the bottom, and the
/// page's own content between them.
/// </summary>
/// <remarks>
/// <para>
/// That is the frame on a monitor and a laptop. On a phone held sideways, or a small window, height is what there is
/// least of and there are no keys to hint at: the sections become a rail down the left edge, the header and footer go,
/// and the page has the rest (<see cref="ShellSize.Compact"/>). A page asks <see cref="Size"/> which it is building for.
/// </para>
/// <para>
/// Navigation is by <em>replacement</em>, not a stack: selecting a tab resets the shell to that section,
/// so there is only ever one page on screen. The header and footer are the page's chrome: drawn outside the
/// page's fade, so they hold still while one page gives way to the next. Back returns to the home page.
/// </para>
/// <para>
/// The title doubles as the game selector, opening a list of the titles the shell knows about: the name at
/// the top left <em>is</em> the statement of which game is running.
/// </para>
/// <para>
/// Behind it all is the level, blurred (<see cref="BackdropBlur"/>) and vignetted by
/// <see cref="Shell.DrawBackdrop"/>; the home page leaves it sharp, because there the level is the point.
/// </para>
/// </remarks>
public abstract class ShellScreen : Screen
{
    /// <summary>The header's height, in design units.</summary>
    protected const float HeaderHeight = 72f;

    /// <summary>The footer's height, in design units.</summary>
    protected const float FooterHeight = 56f;

    /// <summary>The width of the rail of sections a compact page has down its left edge, in design units.</summary>
    protected const float RailWidth = 80f;

    /// <summary>Gets the arrangement the page was last built for.</summary>
    protected ShellSize Size { get; private set; }

    /// <summary>Gets the margin either side of the header, footer and pages, in design units.</summary>
    protected float SideMargin => ShellSizes.SideMargin(Size);

    // Maps is left out for now; its screen is kept for when it returns.
    private static readonly ShellTab[] Order = [ShellTab.Campaign, ShellTab.Coop, ShellTab.Leaderboard, ShellTab.Settings, ShellTab.Profile, ShellTab.Extras];

    private Canvas? _chrome;
    private GameSwitcher? _title;
    private KeyHintBar? _hints;

    /// <summary>Initializes a new instance of the <see cref="ShellScreen"/> class.</summary>
    /// <param name="context">The shared shell context.</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    protected ShellScreen(ShellContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Context = context;
        Name = GetType().Name;
    }

    /// <summary>Gets how blurred the level behind the page is, in design units; zero leaves it sharp.</summary>
    public virtual float BackdropBlur => 4f;

    /// <summary>Gets the scale the level behind the page is drawn at, for a page that animates it.</summary>
    public virtual float BackdropScale => 1f;

    /// <summary>Gets the shared shell context.</summary>
    protected ShellContext Context { get; }

    /// <summary>Gets which section this page is, for the selected tab.</summary>
    protected abstract ShellTab Tab { get; }

    /// <summary>Gets the key hints the footer shows on this page.</summary>
    protected virtual IReadOnlyList<KeyHint> Hints => [new("Esc", "Back")];

    /// <summary>Gets a quiet line set at the footer's left, or empty for none: the landing page's says which build this is.</summary>
    protected virtual string FooterNote => string.Empty;

    /// <inheritdoc/>
    protected override UiElement? Chrome => _chrome;

    /// <summary>
    /// Gets a value indicating whether the page is a popup over a paused mission rather than a page of the menu: no tabs and
    /// no footer, the game darkened behind it, and its content laid over the whole screen to centre itself. Its key hints are
    /// its own to show (<see cref="PopupHints"/>).
    /// </summary>
    protected virtual bool IsPopup => false;

    /// <summary>Builds the page's content, laid out between the header and the footer, or <see langword="null"/> for none.</summary>
    /// <param name="context">The layout context.</param>
    /// <returns>The content element, or <see langword="null"/>.</returns>
    protected abstract UiElement? BuildContent(LayoutContext context);

    /// <summary>Replaces the footer's hints, for a page whose keys change as it is used.</summary>
    protected void RefreshHints() => _hints?.SetHints(Hints);

    /// <inheritdoc/>
    protected override UiElement BuildRoot(LayoutContext context)
    {
        Size = ShellSizes.Of(context);
        ShellSizes.Apply(Context.Theme, Size);
        var canvas = new Canvas();
        bool compact = Size == ShellSize.Compact;
        if (IsPopup)
        {
            // The mission frozen under it, darkened so the choice is what the eye falls on; nothing of the menu around it.
            canvas.Add(new Scrim(), new Anchor(UiVec2.Zero, UiVec2.One, default));
            if (BuildContent(context) is { } popup)
            {
                // The card comes up into place a beat after the dark falls, everything in it with it.
                var frame = new PopupFrame { Delay = 0.08f };
                frame.AddChild(popup);
                canvas.Add(frame, new Anchor(UiVec2.Zero, UiVec2.One, default));
            }

            _hints = null;
            _title = null;
            _chrome = new Canvas { IsHitTestTransparent = true };
            canvas.Add(_chrome);
            return canvas;
        }

        // Content first in tree order so focus starts on it rather than on a tab.
        if (BuildContent(context) is { } content)
        {
            canvas.Add(content, new Anchor(UiVec2.Zero, UiVec2.One, compact
                ? new Thickness(RailWidth, 0f, 0f, 0f)
                : new Thickness(0f, HeaderHeight, 0f, FooterHeight)));
        }

        // The chrome spans the screen but only draws at its edges, so it lets the pointer through to the
        // page between them.
        _chrome = new Canvas { IsHitTestTransparent = true };
        if (compact)
        {
            _hints = null;
            _title = null;
            _chrome.Add(BuildRail(), new Anchor(UiVec2.Zero, new UiVec2(0f, 1f), new Thickness(0f, 0f, -RailWidth, 0f)));
        }
        else
        {
            _chrome.Add(BuildFooter(), new Anchor(new UiVec2(0f, 1f), UiVec2.One, new Thickness(0f, -FooterHeight, 0f, 0f)));
            _chrome.Add(BuildHeader(context), new Anchor(UiVec2.Zero, new UiVec2(1f, 0f), new Thickness(0f, 0f, 0f, -HeaderHeight)));
        }

        canvas.Add(_chrome);
        return canvas;
    }

    /// <summary>A popup's key hints, as a bar it lays inside itself where a page has the footer's.</summary>
    /// <returns>The bar.</returns>
    protected KeyHintBar PopupHints()
    {
        var bar = new KeyHintBar(Context.Theme) { HorizontalAlignment = HorizontalAlignment.Right };
        bar.SetHints(Hints);
        return bar;
    }

    /// <summary>Puts a compact page's content in a viewport that scrolls, inside the page's margins.</summary>
    /// <param name="content">The content, as tall as it measures.</param>
    /// <returns>The viewport.</returns>
    /// <remarks>A phone on its side shows some 390 units of height: a compact page is a column the finger drags.</remarks>
    protected ScrollView ScrollPage(UiElement content)
    {
        ArgumentNullException.ThrowIfNull(content);
        content.Margin = new Thickness(SideMargin, 10f, SideMargin, 24f);
        var scroll = new ScrollView(Context.Theme);
        scroll.SetContent(content);
        return scroll;
    }

    /// <summary>Gets how far the active profile is through the game's campaign.</summary>
    /// <returns>The missions done, and how many there are.</returns>
    protected (int Done, int Total) CampaignProgress()
    {
        List<MissionInfo> missions = [.. Context.Missions.Where(static mission => mission.Campaign is null)];
        return (MissionsDone(missions), missions.Count);
    }

    /// <summary>Gets how many of the game's own campaign the active profile has completed.</summary>
    /// <param name="missions">The game's own campaign, in the order it is played.</param>
    /// <returns>
    /// Those before the mission reached; all of them up to and including it once its completion finished the campaign, which
    /// retail never records by moving the mission reached on (see <see cref="OpenIGI.Game.Config.PlayerProfile.FinaleOf"/>).
    /// </returns>
    protected int MissionsDone(IReadOnlyList<MissionInfo> missions)
    {
        ArgumentNullException.ThrowIfNull(missions);
        if (Context.Config.Active is not { } profile)
        {
            return 0;
        }

        int reached = MissionReached(profile);
        for (int i = 0; i < missions.Count; i++)
        {
            if (missions[i].Id == reached)
            {
                return profile.FinaleOf(Context.ActiveTitleId) == reached ? i + 1 : i;
            }
        }

        return 0;
    }

    /// <summary>Gets the name the player is shown by: their Discord name once signed in, the profile's own until then.</summary>
    /// <remarks>The profile's name stays what its saves are filed under; signed in, it is only never shown.</remarks>
    protected string PlayerName => SignedInAccount?.Name ?? (Context.Config.Active?.Name is { Length: > 0 } name ? name : "No profile");

    /// <summary>Gets the account the player is signed in with (or was, while the servers can't be reached), or <see langword="null"/>.</summary>
    protected AccountSummary? SignedInAccount =>
        Context.Host.Account is { Status: AccountStatus.SignedIn or AccountStatus.Offline, Account: { } account } ? account : null;

    /// <summary>Gets the mission a profile has reached in the game being played.</summary>
    /// <param name="profile">The profile.</param>
    /// <returns>The mission's id; the campaign's first for a game not yet played.</returns>
    protected int MissionReached(OpenIGI.Game.Config.PlayerProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        int reached = profile.MissionOf(Context.ActiveTitleId);
        return reached > 0 || Context.Missions.Count == 0 ? reached : Context.Missions[0].Id;
    }

    /// <summary>Gets the active profile's difficulty, by name.</summary>
    /// <returns>The name, or an empty string with no profile.</returns>
    protected string DifficultyName()
    {
        string[] names = OpenIGI.Game.Ai.AiDifficultyNames.All;
        return Context.Config.Active is { } profile ? names[Math.Clamp(profile.Difficulty, 0, names.Length - 1)] : string.Empty;
    }

    /// <inheritdoc/>
    protected override bool HandleInput(UiNavigation nav, InputState input)
    {
        ArgumentNullException.ThrowIfNull(nav);
        ArgumentNullException.ThrowIfNull(input);

        // An open menu takes back for itself: shutting it is what the player meant, not leaving the page.
        if (nav.Back && _title is { IsOpen: true } openTitle)
        {
            openTitle.Close();
            return false;
        }

        if (nav.Back && Tab != ShellTab.Home)
        {
            Leave(ShellTab.Home);
            return false;
        }

        // Q and E step through the sections, as the keys either side of the tabs say. Not while a text
        // field has focus: there the letters are being typed.
        if (Focus?.Focused is not TextBox)
        {
            if (input.Keyboard.WasPressed(KeyCode.Q))
            {
                StepTab(-1);
                return false;
            }

            if (input.Keyboard.WasPressed(KeyCode.E))
            {
                StepTab(1);
                return false;
            }
        }

        return base.HandleInput(nav, input);
    }

    /// <summary>Gets a value indicating whether a text box was entered this frame: accept, but not the space bar, which in a box is a character.</summary>
    /// <param name="nav">The frame's navigation.</param>
    /// <param name="input">The frame's input.</param>
    /// <returns><see langword="true"/> when what the box holds is to be acted on.</returns>
    protected static bool EnteredText(UiNavigation nav, InputState input)
    {
        ArgumentNullException.ThrowIfNull(nav);
        ArgumentNullException.ThrowIfNull(input);
        return nav.Accept && !input.Keyboard.IsDown(KeyCode.Space) && !input.Keyboard.WasPressed(KeyCode.Space);
    }

    /// <summary>Switches to another section.</summary>
    /// <param name="tab">The section.</param>
    protected void GoTo(ShellTab tab)
    {
        if (tab == Tab)
        {
            return;
        }

        Leave(tab);
    }

    /// <summary>Lets the page hold the player on it before they leave for another section.</summary>
    /// <param name="leave">Leaves, as asked; the page calls it later if it holds the player now.</param>
    /// <returns>
    /// <see langword="true"/> when the page has taken the departure over -- to ask about changes it has not
    /// applied -- and <paramref name="leave"/> has not run; <see langword="false"/> to leave straight away.
    /// </returns>
    protected virtual bool HoldDeparture(Action leave) => false;

    private void Leave(ShellTab tab)
    {
        void Go() => Context.Stack.Reset(CreateScreen(tab, Context));
        if (!HoldDeparture(Go))
        {
            Go();
        }
    }

    private void StepTab(int direction)
    {
        int index = Array.IndexOf(Order, Tab);
        int next = index < 0
            ? (direction > 0 ? 0 : Order.Length - 1)
            : (index + direction + Order.Length) % Order.Length;
        GoTo(Order[next]);
    }

    /// <summary>The canvas width, in design units, under which the header draws its parts closer together.</summary>
    /// <remarks>
    /// The title, the six sections between their keys, the operative and Quit are some 1,700 units across at their full
    /// spacing. A 16:10 screen is 1,728, a 4:3 one 1,440 and a 5:4 one 1,350: under the line the two key caps go and the gaps
    /// close up.
    /// </remarks>
    private const float RoomyHeaderWidth = 1720f;

    private static string TabName(ShellTab tab) => tab == ShellTab.Coop ? "Multiplayer" : tab.ToString();

    private EdgePanel BuildHeader(LayoutContext context)
    {
        UiTheme theme = Context.Theme;
        var bar = new EdgePanel(lineAtBottom: true);

        bool roomy = ShellSizes.Canvas(context).X >= RoomyHeaderWidth;
        var row = new FlexPanel
        {
            Orientation = Orientation.Horizontal,
            Gap = roomy ? 28f : 16f,
            Padding = new Thickness(roomy ? SideMargin : 40f, 0f),
        };

        row.Add(BuildTitle(theme));

        var nav = new SectionTabs(theme, Context.SectionUnderline)
        {
            Orientation = Orientation.Horizontal,
            Gap = 4f,
            Margin = new Thickness(roomy ? 24f : 0f, 0f, 0f, 0f),
        };
        if (roomy)
        {
            nav.Add(new KeyCapLabel(theme, "Q") { VerticalAlignment = VerticalAlignment.Center });
        }

        foreach (ShellTab tab in Order)
        {
            var button = new HeaderTab(theme, TabName(tab));
            if (!roomy)
            {
                button.Padding = new Thickness(11f, 0f);
            }

            ShellTab target = tab;
            button.Activated += _ => GoTo(target);
            nav.AddTab(button, current: tab == Tab);
        }

        if (roomy)
        {
            nav.Add(new KeyCapLabel(theme, "E") { VerticalAlignment = VerticalAlignment.Center });
        }

        row.Add(nav);
        row.Add(new Panel(), grow: 1f); // pushes what follows to the right edge

        var right = new FlexPanel { Orientation = Orientation.Horizontal, Gap = roomy ? 28f : 16f };
        (int done, int total) = CampaignProgress();
        var operative = new OperativeBadge(theme, PlayerName)
        {
            // The account answers after the menu is up: the badge follows it, the Discord name and avatar in as they come.
            NameSource = () => PlayerName,
            Avatar = () => SignedInAccount is not null ? Context.Host.Account?.Avatar : null,
            Caption = Context.Config.Active is null || total == 0
                ? string.Empty
                : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{DifficultyName().ToUpperInvariant()} · {done}/{total}"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        operative.Activated += _ => GoTo(ShellTab.Profile);
        right.Add(operative);
        right.Add(new Rule { VerticalAlignment = VerticalAlignment.Center });

        // Back to the mission from any section. A keyboard has Escape for it; a touch screen has nothing else, and a
        // player who opened the settings from the pause menu was otherwise stuck in the menu.
        if (Context.InGame && Context.Host.TouchScreen && Tab != ShellTab.Home)
        {
            Button resume = HeaderButton(theme, "Resume");
            resume.Activated += _ => Resume();
            right.Add(resume);
        }

        Button quit = HeaderButton(theme, "Quit");
        quit.LeadingGlyph = KitIcons.Glyph(KitIcon.Power);
        quit.GlyphSize = 18f;
        quit.Activated += _ => Context.Host.Quit();
        right.Add(quit);
        row.Add(right);

        bar.AddChild(row);
        return bar;
    }

    private static Button HeaderButton(UiTheme theme, string text) => new(theme, text)
    {
        Accent = ButtonAccent.Text,
        TextSize = 17f,
        Tracking = 0.12f,
        Padding = new Thickness(0f, 12f),
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>Goes back to the mission behind the menu, unless the page holds the player first.</summary>
    protected void Resume()
    {
        void Go() => Context.Host.ResumeMission();
        if (!HoldDeparture(Go))
        {
            Go();
        }
    }

    private EdgePanel BuildFooter()
    {
        var bar = new EdgePanel(lineAtBottom: false);
        _hints = new KeyHintBar(Context.Theme)
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(SideMargin, 0f),
        };
        _hints.SetHints(Hints);
        if (FooterNote.Length > 0)
        {
            bar.AddChild(new Label(Context.Theme.Mono, FooterNote, 13f, Context.Theme.TextMuted)
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(SideMargin, 0f),
            });
        }

        bar.AddChild(_hints);
        return bar;
    }

    // The compact page's sections: Home and the six, an icon over a word each, down the left edge.
    private SectionRail BuildRail()
    {
        var rail = new SectionRail(Context.Theme);
        rail.Add(KitIcon.None, "Home", Tab == ShellTab.Home, () => GoTo(ShellTab.Home));
        rail.Add(KitIcon.Target, "Campaign", Tab == ShellTab.Campaign, () => GoTo(ShellTab.Campaign));
        rail.Add(KitIcon.Globe, "Online", Tab == ShellTab.Coop, () => GoTo(ShellTab.Coop));
        rail.Add(KitIcon.Leaderboard, "Ranks", Tab == ShellTab.Leaderboard, () => GoTo(ShellTab.Leaderboard));
        rail.Add(KitIcon.Sliders, "Settings", Tab == ShellTab.Settings, () => GoTo(ShellTab.Settings));
        rail.Add(KitIcon.Person, "Profile", Tab == ShellTab.Profile, () => GoTo(ShellTab.Profile));
        rail.Add(KitIcon.Archive, "Extras", Tab == ShellTab.Extras, () => GoTo(ShellTab.Extras));
        return rail;
    }

    /// <summary>Builds the selector of which game is running, for a page that shows it itself.</summary>
    /// <returns>The selector.</returns>
    /// <remarks>The header holds it on a monitor; a compact page has no header, and its landing page carries it.</remarks>
    protected GameSwitcher BuildGameSwitcher() => BuildTitle(Context.Theme);

    private GameSwitcher BuildTitle(UiTheme theme)
    {
        // The editor is the list's last entry, after the games: from the front end only, where opening it releases whatever
        // the menu is drawing over.
        bool editor = Context.Host.CanOpenEditor && !Context.InGame && !Context.Host.TouchScreen;
        int count = Context.Games.Count;
        string[] games = new string[count + (editor ? 1 : 0)];
        int current = 0;
        if (editor)
        {
            games[count] = "Editor";
        }

        for (int i = 0; i < count; i++)
        {
            games[i] = OpenIGI.Core.Titles.GameTitle.ShortNameOf(Context.Games[i].DisplayName);
            if (Context.Games[i].Id == Context.ActiveTitleId)
            {
                current = i;
            }
        }

        var title = new GameSwitcher(theme, count > 0 ? games[current] : string.Empty, games)
        {
            VerticalAlignment = VerticalAlignment.Center,
            TitleSize = 22f,

            // The one running, not the first listed: opening the list after a switch must show the switch.
            CurrentIndex = current,
            ItemDetail = index => index >= 0 && index < Context.Games.Count
                ? Tagline(Context.Games[index].Id, Context.Games[index].DisplayName)
                : index == count && editor ? "MISSIONS AND MODS" : null,

            // A title is takeable when this build supports it AND the player has it installed. An entry
            // greyed out for the second reason is worth showing rather than hiding.
            ItemEnabled = index => (index >= 0 && index < Context.Games.Count && Context.Games[index].IsPlayable) || (editor && index == count),
        };

        title.ItemSelected += index =>
        {
            if (editor && index == count)
            {
                // Not a game: the selector stays on the one running.
                title.CurrentIndex = current;
                Context.Host.OpenEditor();
                return;
            }

            if (index < 0 || index >= Context.Games.Count)
            {
                return;
            }

            // Picking the game already running is a way back to the landing page rather than a reload.
            if (Context.Games[index].Id == Context.ActiveTitleId)
            {
                GoTo(ShellTab.Home);
                return;
            }

            // The app takes the swap up at a frame boundary and rebuilds this shell around the new game;
            // false means it will not happen, and the selector goes back to what is actually running.
            if (!Context.Host.SwitchTitle(Context.Games[index].Id))
            {
                title.CurrentIndex = current;
            }
        };

        _title = title;
        return title;
    }

    /// <summary>A game's tagline, set under its name in the switcher.</summary>
    private static string Tagline(string id, string displayName)
    {
        int colon = displayName.IndexOf(':', StringComparison.Ordinal);
        if (colon >= 0)
        {
            return displayName[(colon + 1)..].Trim().ToUpperInvariant();
        }

        return id switch
        {
            "igi1" => "I'M GOING IN",
            "igi2" => "COVERT STRIKE",
            _ => string.Empty,
        };
    }

    // Home is the landing page out of game and the pause menu in it: the tabs, the title and Back all lead
    // to "the page this section hangs off", and inside a mission that page is the one holding Resume.
    private static Screen CreateScreen(ShellTab tab, ShellContext context) => tab switch
    {
        ShellTab.Campaign => new CampaignScreen(context),
        ShellTab.Maps => new MapsScreen(context),
        ShellTab.Coop => new MultiplayerScreen(context),
        ShellTab.Leaderboard => new LeaderboardScreen(context),
        ShellTab.Settings => new SettingsScreen(context),
        ShellTab.Profile => new ProfilesScreen(context),
        ShellTab.Extras => new ExtrasScreen(context),
        _ => context.InGame ? new PauseScreen(context) : new MainMenuScreen(context),
    };

    /// <summary>A bar that darkens toward the screen's edge, with a hairline along its inner one: the header's bottom, the footer's top.</summary>
    /// <remarks>Dark enough to read the sections over a level in daylight, without a hard-edged slab across it.</remarks>
    private sealed class EdgePanel(bool lineAtBottom) : Panel
    {
        protected override void OnDraw(UiPainter painter)
        {
            Span<OpenIGI.UI.Drawing.UiGradientStop> stops = lineAtBottom
                ? [new(0f, UiPalette.InkAt(0.94f)), new(1f, UiPalette.InkAt(0.78f))]
                : [new(0f, UiPalette.InkAt(0.55f)), new(1f, UiPalette.InkAt(0.9f))];
            painter.FillGradient(Bounds, stops, OpenIGI.UI.Drawing.UiGradientDirection.Vertical);
            float t = painter.Context.Px(1f);
            painter.FillRect(
                new UiRect(Bounds.X, lineAtBottom ? Bounds.Bottom - t : Bounds.Y, Bounds.Width, t),
                UiPalette.White(lineAtBottom ? 0.12f : 0.07f));
        }
    }

    // The darkening under a popup: the paused mission still there, but well behind the choice. It falls over a third of a
    // second, deeper at the top and the foot of the screen than across its middle, where the card sits.
    private sealed class Scrim : UiElement
    {
        private readonly OpenIGI.UI.Animation.Tween _fall = new(0f, 0.34f, OpenIGI.UI.Animation.Ease.OutCubic);
        private bool _started;

        protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available) => UiVec2.Zero;

        protected override void OnUpdate(float elapsedSeconds)
        {
            if (!_started)
            {
                _started = true;
                _fall.Retarget(1f);
            }

            _fall.Update(elapsedSeconds);
        }

        protected override void OnDraw(UiPainter painter)
        {
            float dark = _fall.Value;
            painter.FillRect(Bounds, UiPalette.InkAt(0.66f * dark));
            float band = Bounds.Height * 0.28f;
            Span<OpenIGI.UI.Drawing.UiGradientStop> down = [new(0f, UiPalette.InkAt(0.5f * dark)), new(1f, UiPalette.InkAt(0f))];
            painter.FillGradient(new UiRect(Bounds.X, Bounds.Y, Bounds.Width, band), down, OpenIGI.UI.Drawing.UiGradientDirection.Vertical);
            Span<OpenIGI.UI.Drawing.UiGradientStop> up = [new(0f, UiPalette.InkAt(0f)), new(1f, UiPalette.InkAt(0.5f * dark))];
            painter.FillGradient(new UiRect(Bounds.X, Bounds.Bottom - band, Bounds.Width, band), up, OpenIGI.UI.Drawing.UiGradientDirection.Vertical);
        }
    }
}
