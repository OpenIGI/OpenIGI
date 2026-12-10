using OpenIGI.Core.Titles;
using OpenIGI.UI.Kit.Servers;
using System.Globalization;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Multiplayer.Modes;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <content>
/// Hosting, in three panels. GAME: the mode first -- co-op against the mission's guards, or a versus mode on the mission's map
/// made an arena -- then the mission, how this player appears, where the game runs (in this game, which friends reach through
/// a room, or on a dedicated server started on this machine) and whether it is listed. The mode's rules: co-op's to set, a
/// versus mode's as they stand. And the game as it will be hosted, with HOST.
/// </content>
public sealed partial class MultiplayerScreen
{
    private static readonly string[] Difficulties = AiDifficultyNames.All;
    private static readonly string[] Listings = ["Public", "Private"];
    private static readonly string[] OffOn = ["Off", "On"];
    private static readonly string[] RunsOn = ["This game", "Dedicated"];
    private static readonly int[] ReviveChoices = [3, 5, 10];
    private static readonly int[] ToughnessChoices = [0, 50, 100, 150];

    // The modes a game is hosted in, co-op first.
    private static readonly string[] AllHostModes = [MatchModes.Coop, MatchModes.TeamDeathmatch, MatchModes.FreeForAll, MatchModes.Elimination, MatchModes.SearchAndDestroy];

    // I.G.I. 2 is hosted in co-op alone for now: its versus modes are not ready to be played.
    private static readonly string[] CoopOnly = [MatchModes.Coop];

    // The modes the game being played may be hosted in.
    private string[] HostModes => Context.ActiveTitleId == GameTitle.Igi2.Id ? CoopOnly : AllHostModes;

    private int _hostMode;
    private int _mission;
    private int _difficulty = -1;
    private int _listing;
    private int _runsOn;

    private string HostMode => HostModes[Math.Clamp(_hostMode, 0, HostModes.Length - 1)];

    // HOST's choices, kept so a page opened from it -- the modifiers' setup -- comes back to the game as it was being set up.
    private sealed record HostChoices(int Mode, int Mission, int Difficulty, int Listing, int RunsOn);

    // The page again on HOST, its choices as they are now.
    private MultiplayerScreen OnHostAsNow()
    {
        var choices = new HostChoices(_hostMode, _mission, _difficulty, _listing, _runsOn);
        return new MultiplayerScreen(Context) { StartOnHost = true, Choices = choices };
    }

    // Sets HOST's choices from a page coming back to it.
    private HostChoices Choices
    {
        init => (_hostMode, _mission, _difficulty, _listing, _runsOn) = (value.Mode, value.Mission, value.Difficulty, value.Listing, value.RunsOn);
    }

    private bool HostingCoop => HostMode == MatchModes.Coop;

    private Grid BuildHostTab(UiTheme theme, ICoopRooms coop)
    {
        var layout = new Grid { ColumnSpacing = PanelGap };
        layout.RowDefinitions.Add(GridLength.Star);
        layout.ColumnDefinitions.Add(GridLength.Star);
        layout.ColumnDefinitions.Add(GridLength.Star);
        layout.ColumnDefinitions.Add(GridLength.Absolute(SideWidth));
        layout.Add(BuildGameSettings(theme, coop), 0, 0);
        layout.Add(HostingCoop ? BuildCoopRules(theme, coop) : BuildMatchRules(theme), 0, 1);
        layout.Add(BuildHostSide(theme, coop), 0, 2);
        return layout;
    }

    private GlassPanel BuildGameSettings(UiTheme theme, ICoopRooms coop)
    {
        StackPanel column = FormColumn(theme, "Game");
        string modeHint = HostModes.Length == 1
            ? "Co-op plays the mission against its guards, together. This game's other modes are not ready yet."
            : "Co-op plays the mission against its guards, together. The others play its map as an arena, the guards gone, one side against the other or everyone for themselves.";
        _hostMode = Math.Clamp(_hostMode, 0, HostModes.Length - 1);
        OptionCycler mode = Row(theme, "Mode", [.. HostModes.Select(MatchModes.Title)], _hostMode, modeHint);
        mode.SelectionChanged += index =>
        {
            _hostMode = index;
            Invalidate();
        };
        column.AddChild(mode);

        List<MissionInfo> missions = HostMissions(coop);
        if (missions.Count > 0)
        {
            _mission = Math.Clamp(_mission, 0, missions.Count - 1);
            OptionCycler mission = Row(theme, HostingCoop ? "Mission" : "Map", [.. missions.Select(m => string.Create(CultureInfo.InvariantCulture, $"{m.Number:00} {m.Name}"))], _mission);
            mission.SelectionChanged += index =>
            {
                _mission = index;
                Invalidate();
            };
            column.AddChild(mission);
        }

        if (HostingCoop)
        {
            PlayerLooks catalogue = PlayerSkins.For(Context.ActiveTitleId);
            List<PlayerSkin> looks = [.. catalogue.All];
            int chosen = Math.Max(0, looks.FindIndex(s => s.Id == catalogue.Own.Id));
            OptionCycler operative = Row(theme, "Operative", [.. looks.Select(static s => s.Name)], chosen, "How you appear to the others.");
            operative.SelectionChanged += index =>
            {
                catalogue.Chosen.Value = looks[index].Id;
                Context.Host.SaveSettings();
            };
            column.AddChild(operative);
        }

        if (coop.CanHostServer)
        {
            _runsOn = Math.Clamp(_runsOn, 0, RunsOn.Length - 1);
            OptionCycler runs = Row(theme, "Runs on", RunsOn, _runsOn, "This game: you host, and friends reach you through a room, nothing to open. Dedicated: a server runs on this machine on its own, on UDP port 26001, and you join it like everyone else.");
            runs.SelectionChanged += index =>
            {
                _runsOn = index;
                Invalidate();
            };
            column.AddChild(runs);
        }

        OptionCycler listing = Row(theme, "Listing", Listings, _listing, "Public games show in everyone's server browser; a private one only lets in those you give the code to.");
        listing.SelectionChanged += index =>
        {
            _listing = index;
            Invalidate();
        };
        column.AddChild(listing);
        return FormPanel(theme, column);
    }

    // Co-op's own rules: the difficulty and how the squad plays.
    private GlassPanel BuildCoopRules(UiTheme theme, ICoopRooms coop)
    {
        StackPanel column = FormColumn(theme, "Co-op rules");
        if (_difficulty < 0)
        {
            _difficulty = Math.Clamp(Context.Config.Active?.Difficulty ?? 1, 0, Difficulties.Length - 1);
        }

        OptionCycler difficulty = Row(theme, "Difficulty", Difficulties, _difficulty);
        difficulty.SelectionChanged += index =>
        {
            _difficulty = index;
            Invalidate();
        };
        column.AddChild(difficulty);

        OptionCycler friendlyFire = Row(theme, "Friendly fire", OffOn, CoopCVars.FriendlyFire.Value ? 1 : 0, "Whether your rounds hurt your teammates, and theirs you.");
        friendlyFire.SelectionChanged += index =>
        {
            CoopCVars.FriendlyFire.Value = index == 1;
            Context.Host.SaveSettings();
            Invalidate();
        };
        column.AddChild(friendlyFire);

        OptionCycler reviveTime = Row(
            theme,
            "Revive time",
            [.. ReviveChoices.Select(static s => string.Create(CultureInfo.InvariantCulture, $"{s} s"))],
            Math.Max(0, Array.IndexOf(ReviveChoices, CoopCVars.ReviveSeconds.Value)),
            "How long a teammate stands beside a downed player to bring them back.");
        reviveTime.SelectionChanged += index =>
        {
            CoopCVars.ReviveSeconds.Value = ReviveChoices[index];
            Context.Host.SaveSettings();
        };
        column.AddChild(reviveTime);

        OptionCycler toughness = Row(
            theme,
            "Enemies",
            [.. ToughnessChoices.Select(static p => p == 0 ? "As alone" : string.Create(CultureInfo.InvariantCulture, $"+{p}%"))],
            Math.Max(0, Array.IndexOf(ToughnessChoices, CoopCVars.EnemyHealthPerPlayer.Value)),
            "How much more health the guards have for each player past the first.");
        toughness.SelectionChanged += index =>
        {
            CoopCVars.EnemyHealthPerPlayer.Value = ToughnessChoices[index];
            Context.Host.SaveSettings();
        };
        column.AddChild(toughness);

        // The mission modifiers the squad plays under: every player is handed them as they join, and as each map is gone to.
        // A preset with a fresh seed, or a set of the host's own made on the setup page SET YOUR OWN opens.
        OpenIGI.Game.Modifiers.MissionModifiers current = OpenIGI.Game.Modifiers.MissionModifiers.Current;
        bool own = current.Any && OpenIGI.Game.Modifiers.ModifierPresets.Matching(current) is null;
        string[] sets = [.. (string[])["Off"], .. OpenIGI.Game.Modifiers.ModifierPresets.All.Select(static p => p.Name), .. own ? (string[])["Your own"] : []];
        int at = !current.Any ? 0
            : OpenIGI.Game.Modifiers.ModifierPresets.Matching(current) is { } preset ? 1 + OpenIGI.Game.Modifiers.ModifierPresets.All.ToList().IndexOf(preset)
            : sets.Length - 1;
        OptionCycler modifiers = Row(theme, "Modifiers", sets, at, "Mission modifiers every player plays under: a preset, or your own set with SET YOUR OWN.");
        modifiers.SelectionChanged += index =>
        {
            if (index == 0)
            {
                OpenIGI.Game.Modifiers.MissionModifiers.None.Apply();
            }
            else if (index <= OpenIGI.Game.Modifiers.ModifierPresets.All.Count)
            {
                (OpenIGI.Game.Modifiers.ModifierPresets.All[index - 1].Modifiers with { Seed = OpenIGI.Game.Modifiers.ModifierRandom.NewSeed() }).Apply();
            }

            Invalidate();
        };
        modifiers.Icon = "modifiers";
        column.AddChild(modifiers);

        // Every modifier a squad can play under, one by one, with a seed and a share code: the campaign's setup page, for this game.
        if (HostMissions(coop) is { Count: > 0 } missions)
        {
            MissionInfo mission = missions[Math.Clamp(_mission, 0, missions.Count - 1)];
            bool compact = ShellSizes.IsCompact(theme);
            var custom = new Button(theme, "SET YOUR OWN")
            {
                Accent = ButtonAccent.Ghost,
                LeadingGlyph = (painter, centre, size, ink) => theme.Icons?.TryDraw(painter, "rules-custom", centre, size, ink),
                GlyphSize = 18f,
                TextSize = ButtonText,
                Tracking = ButtonTracking,
                Padding = new Thickness(14f, 0f),
                Height = 44f,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = compact ? new Thickness(16f, 4f, 16f, 8f) : new Thickness(28f, 8f, 28f, 0f),
                Tooltip = "Pick the modifiers one by one, with a seed and a share code.",
            };
            custom.Activated += _ => Context.Stack.Reset(new MissionSetupScreen(Context, mission, OnHostAsNow));
            column.AddChild(custom);
        }

        return FormPanel(theme, column);
    }

    // A versus mode's rules, as the mode plays them.
    private GlassPanel BuildMatchRules(UiTheme theme)
    {
        StackPanel column = FormColumn(theme, "Match rules");
        var deathmatch = new DeathmatchSettings();
        var rounds = new RoundSettings();
        (string Label, string Value)[] rules = HostMode switch
        {
            MatchModes.TeamDeathmatch or MatchModes.FreeForAll =>
            [
                ("Score limit", string.Create(CultureInfo.InvariantCulture, $"{deathmatch.ScoreLimit} kills")),
                ("Time limit", string.Create(CultureInfo.InvariantCulture, $"{deathmatch.TimeLimitMinutes:0} min")),
                ("Respawn", string.Create(CultureInfo.InvariantCulture, $"{deathmatch.RespawnSeconds:0} s")),
            ],
            _ =>
            [
                ("Rounds to win", rounds.RoundsToWin.ToString(CultureInfo.InvariantCulture)),
                ("Round time", string.Create(CultureInfo.InvariantCulture, $"{rounds.RoundSeconds / 60:0} min")),
                ("Buy time", string.Create(CultureInfo.InvariantCulture, $"{Game.Multiplayer.NetCVars.BuyTime.Value:0} s")),
                ("Sides swap", rounds.SwapSides ? "At half" : "Never"),
            ],
        };
        foreach ((string label, string value) in rules)
        {
            var line = new Grid { Margin = new Thickness(ShellSizes.IsCompact(theme) ? 16f : 28f, 0f), Height = ShellSizes.IsCompact(theme) ? 48f : 64f };
            line.RowDefinitions.Add(GridLength.Star);
            line.ColumnDefinitions.Add(GridLength.Star);
            line.ColumnDefinitions.Add(GridLength.Auto);
            line.Add(new Label(theme.Body, label, theme.BodyTextSize, theme.TextLabel) { VerticalAlignment = VerticalAlignment.Center }, 0, 0);
            line.Add(new Label(theme.Heading, value.ToUpperInvariant(), 18f, theme.Text) { VerticalAlignment = VerticalAlignment.Center }, 0, 1);
            column.AddChild(line);
        }

        column.AddChild(new Label(theme.Body, "The mode's rules as it plays them; a dedicated server's own cfg can change them.", 15f, theme.TextSecondary) { Wrap = true, Margin = new Thickness(ShellSizes.IsCompact(theme) ? 16f : 28f, 8f, 28f, 0f) });
        return FormPanel(theme, column);
    }

    // The game as it will be hosted: its mission, a line saying it, the party coming, and HOST. While a dedicated server started
    // here runs, what it says and STOP SERVER instead.
    private GlassPanel BuildHostSide(UiTheme theme, ICoopRooms coop)
    {
        var body = new Grid();
        body.ColumnDefinitions.Add(GridLength.Star);
        body.RowDefinitions.Add(GridLength.Auto);
        body.RowDefinitions.Add(GridLength.Star);
        body.RowDefinitions.Add(GridLength.Auto);

        List<MissionInfo> missions = HostMissions(coop);
        MissionInfo? mission = missions.Count > 0 ? missions[Math.Clamp(_mission, 0, missions.Count - 1)] : null;
        string name = mission?.Name ?? "No missions";
        var top = new StackPanel { Orientation = Orientation.Vertical };
        top.AddChild(new ColourEdge { Colour = ModeLook.Colour(HostMode) });
        top.AddChild(new MissionPlate(theme, mission?.Number.ToString("00", CultureInfo.InvariantCulture) ?? string.Empty, HostingCoop && mission is not null ? string.Create(CultureInfo.InvariantCulture, $"Mission {mission.Number:00}") : HostingCoop ? "Mission" : "Map", name, Size == ShellSize.Compact ? 110f : 260f)
        {
            Mode = HostMode,
            Picture = mission is null ? null : Context.Host.MissionPicture(mission.Id),
        });

        if (coop.ServerStatus is { } running)
        {
            top.AddChild(new Eyebrow(theme, "Dedicated server") { Margin = new Thickness(24f, 22f, 24f, 8f) });
            top.AddChild(Body(theme, running, theme.TextLabel, 16f));
            top.Children[^1].Margin = new Thickness(24f, 0f);
            body.Add(top, 0, 0);
            var stop = new PrimaryAction(theme, "Stop") { Subtitle = "STOPS THE SERVER STARTED HERE", Margin = new Thickness(20f, 0f, 20f, 20f) };
            stop.Activated += _ =>
            {
                coop.StopServer();
                Invalidate();
            };
            body.Add(stop, 2, 0);
            return Panel(theme, body, side: true);
        }

        var about = new StackPanel { Orientation = Orientation.Vertical, Spacing = 10f, Margin = new Thickness(20f, 20f, 20f, 0f) };
        about.AddChild(new Eyebrow(theme, "Your game") { TextSize = 14f, Color = theme.TextMuted });
        about.AddChild(Body(theme, HostSummary(), theme.Text, 17f));
        top.AddChild(about);

        {
            int going = Parties?.Party is { Code: not null } party ? party.Members.Count : 1;
            int most = HostingCoop ? 4 : Coop?.CanHostServer == true && _runsOn == 1 ? 32 : 16;
            var coming = new Grid { Margin = new Thickness(20f, 14f, 20f, 0f) };
            coming.RowDefinitions.Add(GridLength.Auto);
            coming.ColumnDefinitions.Add(GridLength.Star);
            coming.ColumnDefinitions.Add(GridLength.Auto);
            coming.Add(new Label(theme.Body, "Your party joins automatically", 15f, theme.TextSecondary), 0, 0);
            coming.Add(new Label(theme.Mono, string.Create(CultureInfo.InvariantCulture, $"{going} / {most}"), 15f, theme.Text), 0, 1);
            top.AddChild(new Rule { Orientation = Orientation.Horizontal, Length = 0f, Color = UiPalette.White(0.12f), Margin = new Thickness(20f, 16f, 20f, 0f) });
            top.AddChild(coming);
        }

        body.Add(top, 0, 0);

        // The modifiers the squad will play under, each by its icon, name and what it does, as the briefing and pause pages show
        // them; between the summary and HOST, scrolling when the set is long rather than pushing HOST off the panel.
        if (HostingCoop && ModifierList.Build(theme, "Playing under", OpenIGI.Game.Modifiers.MissionModifiers.Current, Context.ActiveTitleId) is { } under)
        {
            under.Margin = new Thickness(0f);
            var scroll = new ScrollView(theme) { Margin = new Thickness(20f, 16f, 20f, 16f) };
            scroll.SetContent(under);
            body.Add(scroll, 1, 0);
        }

        bool dedicated = coop.CanHostServer && _runsOn == 1;
        var host = new PrimaryAction(theme, "Host")
        {
            Subtitle = $"{(dedicated ? "DEDICATED" : "THIS GAME")} · {Listings[_listing].ToUpperInvariant()}",
            IsEnabled = mission is not null,
            Margin = new Thickness(20f, 0f, 20f, 20f),
        };
        host.Activated += _ => Host(coop);
        body.Add(host, 2, 0);
        return Panel(theme, body, side: true);
    }

    // The game in a sentence, as it will be hosted.
    private string HostSummary()
    {
        string listed = _listing == 0 ? "Public listing" : "Private: only those with the code";
        if (HostingCoop)
        {
            int difficulty = Math.Clamp(_difficulty < 0 ? Context.Config.Active?.Difficulty ?? 1 : _difficulty, 0, Difficulties.Length - 1);
            // The modifiers are listed under it, by icon; the sentence only says the run is the mission as it ships when none are on.
            string under = OpenIGI.Game.Modifiers.MissionModifiers.Current.Any ? string.Empty : " No modifiers.";
            return $"Co-op, {Difficulties[difficulty].ToLowerInvariant()} difficulty, friendly fire {(CoopCVars.FriendlyFire.Value ? "on" : "off")}.{under} {listed}, up to 4 players.";
        }

        int most = Coop?.CanHostServer == true && _runsOn == 1 ? 32 : 16;
        return HostMode switch
        {
            MatchModes.TeamDeathmatch => $"Team deathmatch to {new DeathmatchSettings().ScoreLimit} kills or {new DeathmatchSettings().TimeLimitMinutes:0} minutes. {listed}, up to {most} players.",
            MatchModes.FreeForAll => $"Everyone for themselves to {new DeathmatchSettings().ScoreLimit} kills or {new DeathmatchSettings().TimeLimitMinutes:0} minutes. {listed}, up to {most} players.",
            _ => $"{MatchModes.Title(HostMode)}, first to {new RoundSettings().RoundsToWin} rounds, one life a round. {listed}, up to {most} players.",
        };
    }

    // The missions the chosen mode can be hosted on: every one for co-op, only those laid out for multiplayer for the others.
    private List<MissionInfo> HostMissions(ICoopRooms coop) =>
        HostingCoop ? [.. Context.Missions] : [.. Context.Missions.Where(m => coop.HasArena(m.Id))];

    // HOST: the mode, mission and listing chosen, in this game or on a dedicated server.
    private void Host(ICoopRooms coop)
    {
        List<MissionInfo> missions = HostMissions(coop);
        if (missions.Count == 0)
        {
            return;
        }

        int missionId = missions[Math.Clamp(_mission, 0, missions.Count - 1)].Id;
        bool listed = _listing == 0;
        if (coop.CanHostServer && _runsOn == 1)
        {
            coop.HostServer(missionId, HostMode, listed);
            Invalidate();
            return;
        }

        int difficulty = Math.Clamp(_difficulty < 0 ? Context.Config.Active?.Difficulty ?? 1 : _difficulty, 0, Difficulties.Length - 1);
        if (Context.Config.Active is { } profile)
        {
            profile.Difficulty = difficulty;
        }

        coop.Host(missionId, difficulty, listed, HostMode);
    }

    // A form panel's column, its group's name at the top.
    private static StackPanel FormColumn(UiTheme theme, string title)
    {
        bool compact = ShellSizes.IsCompact(theme);
        var column = new StackPanel { Orientation = Orientation.Vertical, Margin = compact ? new Thickness(0f, 0f, 0f, 4f) : new Thickness(8f, 0f, 8f, 16f) };
        column.AddChild(GroupTitle(theme, title, compact ? new Thickness(16f, 12f, 16f, 4f) : new Thickness(20f, 28f, 20f, 14f)));
        return column;
    }

    // A form panel: as tall as its rows, at the top of its column.
    private static GlassPanel FormPanel(UiTheme theme, StackPanel column)
    {
        GlassPanel panel = Panel(theme, column);
        panel.VerticalAlignment = VerticalAlignment.Top;
        return panel;
    }

    // A form's line: its label on the left, its value between arrows on the right.
    private static OptionCycler Row(UiTheme theme, string label, IEnumerable<string> options, int selected, string tooltip = "") =>
        new(theme, label, options, selected) { Inline = true, ContentWidth = 260f, Tooltip = tooltip };
}
