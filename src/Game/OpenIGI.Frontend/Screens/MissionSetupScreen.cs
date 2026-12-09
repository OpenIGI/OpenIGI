using System.Globalization;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Graphics;
using OpenIGI.Frontend.Settings;
using OpenIGI.Game.Modifiers;
using OpenIGI.Input;
using OpenIGI.UI;
using OpenIGI.UI.Focus;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>
/// A mission's setup, opened from the campaign page: the modifiers its next run is played under -- a preset or a set of the
/// player's own, the seed the randomizers draw from, a code to share the set by -- and what they make the run worth.
/// </summary>
/// <remarks>
/// <para>
/// The choices are the modifier variables themselves (<see cref="ModifierCVars"/>), so they hold for every run until changed
/// again, the campaign page's Play starts under them as this page's does, and the command line sets the same ones. Nothing
/// here is saved: a launch begins with the missions as they ship.
/// </para>
/// <para>
/// A modifier the game being played does not read is not offered.
/// </para>
/// </remarks>
public sealed class MissionSetupScreen : ShellScreen
{
    private const string NoPreset = "None";
    private const string Custom = "Your own";

    private static readonly Dictionary<string, string> LoadoutCaptions = new(StringComparer.Ordinal)
    {
        ["off"] = "Mission's own",
        ["random"] = "Random",
        ["scavenger"] = "Scavenger",
    };

    private static readonly Dictionary<string, string> AmmoCaptions = new(StringComparer.Ordinal)
    {
        ["normal"] = "Normal",
        ["lean"] = "Lean",
        ["scarce"] = "Scarce",
        ["starved"] = "Starved",
    };

    private static readonly Dictionary<string, string> DropCaptions = new(StringComparer.Ordinal)
    {
        ["normal"] = "Normal",
        ["half"] = "Half",
        ["empty"] = "Empty",
        ["extra"] = "+25%",
        ["plenty"] = "+50%",
    };

    // A stepped modifier's steps by what each does: off, and its step's size once and twice.
    private static Dictionary<string, string> Steps(string one, string two) => new(StringComparer.Ordinal)
    {
        ["off"] = "Off",
        ["one"] = one,
        ["two"] = two,
    };

    private static readonly Dictionary<string, string> MinusFifteen = Steps("−15%", "−30%");
    private static readonly Dictionary<string, string> PlusFifteen = Steps("+15%", "+30%");
    private static readonly Dictionary<string, string> PlusTwenty = Steps("+20%", "+40%");
    private static readonly Dictionary<string, string> WaveCaptions = Steps("+1 guard", "+2 guards");
    private static readonly Dictionary<string, string> RegenCaptions = Steps("1%", "2%");

    private static readonly Dictionary<string, string> FailCaptions = new(StringComparer.Ordinal)
    {
        ["off"] = "Off",
        ["alarm"] = "On alarm",
        ["spotted"] = "When spotted",
    };

    private readonly MissionInfo _mission;
    private readonly int _difficulty;
    private readonly List<IDisposable> _bindings = [];
    private Label? _worth;
    private Label? _note;
    private TextBox? _seed;
    private TextBox? _code;
    private OptionCycler? _preset;
    private Button? _reroll;
    private Button? _clear;
    private Stat? _multiplier;
    private Eyebrow? _onHeading;
    private StackPanel? _chips;
    private bool _echo;

    /// <summary>Initializes a new instance of the <see cref="MissionSetupScreen"/> class.</summary>
    /// <param name="context">The shared shell context.</param>
    /// <param name="mission">The mission being set up.</param>
    /// <param name="difficulty">The difficulty the campaign page had chosen, which its Play starts at.</param>
    public MissionSetupScreen(ShellContext context, MissionInfo mission, int difficulty)
        : base(context)
    {
        _mission = mission ?? throw new ArgumentNullException(nameof(mission));
        _difficulty = difficulty;
    }

    /// <inheritdoc/>
    protected override ShellTab Tab => ShellTab.Campaign;

    /// <inheritdoc/>
    protected override IReadOnlyList<KeyHint> Hints => [new("Enter", "Choose"), new("R", "Reroll seed"), new("Esc", "Back")];

    /// <summary>Gets the modifiers the game being played offers, in the catalog's order.</summary>
    private IReadOnlyList<ModifierInfo> Offered =>
        [.. ModifierCatalog.All.Where(m => m.IsOfferedIn(Context.ActiveTitleId) && (m.InMultiplayer || !InSession))];

    private bool InSession => Context.Host.Coop?.Status is { Phase: CoopPhase.Playing };

    /// <inheritdoc/>
    protected override UiElement? BuildContent(LayoutContext context)
    {
        Release();
        UiTheme theme = Context.Theme;
        bool compact = Size == ShellSize.Compact;
        var column = new StackPanel { Orientation = Orientation.Vertical, Spacing = compact ? 10f : 18f };
        column.AddChild(new SectionTitle(theme, string.Create(CultureInfo.InvariantCulture, $"Mission {_mission.Number}"), "Setup")
        {
            TitleSize = compact ? 32f : 88f,
            EyebrowColor = theme.Accent,
            EyebrowIcon = "modifiers",
            Margin = new Thickness(0f, 0f, 0f, compact ? 4f : 10f),
        });
        column.AddChild(new Label(theme.Body, _mission.Name, compact ? 15f : 20f, theme.TextSecondary));

        column.AddChild(BuildHeader(theme, compact));
        foreach (ModifierCategory category in Enum.GetValues<ModifierCategory>())
        {
            if (BuildGroup(theme, category, compact) is { } group)
            {
                column.AddChild(group);
            }
        }

        _note = new Label(theme.Body, string.Empty, compact ? 13f : 16f, theme.TextMuted);
        column.AddChild(_note);

        var play = new PrimaryAction(theme, "Play") { Key = Context.Host.TouchScreen || compact ? string.Empty : "Enter" };
        play.Activated += _ => Context.Host.StartMission(_mission.Id, _difficulty);
        play.Subtitle = string.Create(CultureInfo.InvariantCulture, $"Mission {_mission.Number}");
        if (compact)
        {
            column.AddChild(play);
        }

        // Every change, from a control here or the console, is shown at once: what the run is worth, its code and its preset.
        foreach (ModifierInfo modifier in ModifierCatalog.All)
        {
            ICVar variable = modifier.Variable;
            void Changed(object? sender, CVarChangedEventArgs e) => Refresh();
            variable.Changed += Changed;
            _bindings.Add(new Unhook(() => variable.Changed -= Changed));
        }

        void SeedChanged(object? sender, CVarChangedEventArgs e) => Refresh();
        ModifierCVars.Seed.Changed += SeedChanged;
        _bindings.Add(new Unhook(() => ModifierCVars.Seed.Changed -= SeedChanged));
        Refresh();

        if (compact)
        {
            return ScrollPage(column);
        }

        // The list scrolls on the left; what the run is, and Play, stay in sight on the right.
        column.MaxWidth = 1040f;
        column.Margin = new Thickness(SideMargin, 40f, 24f, 24f);
        var scroll = new ScrollView(theme);
        scroll.SetContent(column);
        var page = new Grid { ColumnSpacing = 0f };
        page.RowDefinitions.Add(GridLength.Star);
        page.ColumnDefinitions.Add(GridLength.Star);
        page.ColumnDefinitions.Add(GridLength.Auto);
        page.Add(scroll, 0, 0);
        page.Add(BuildSummary(theme, play), 0, 1);
        Refresh();
        return page;
    }

    // The run as set up, beside the list: what it is worth and where it is ranked, the modifiers on, and Play at its foot.
    // Each block keeps its own space above it, rather than one spacing for all, so a label sits with what it labels.
    private GlassPanel BuildSummary(UiTheme theme, PrimaryAction play)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(28f) };
        _multiplier = new Stat(theme, "Points multiplier") { ValueSize = 56f };
        stack.AddChild(_multiplier);

        var ranked = new Grid { ColumnSpacing = 10f, Margin = new Thickness(0f, 14f, 0f, 0f) };
        ranked.RowDefinitions.Add(GridLength.Auto);
        ranked.ColumnDefinitions.Add(GridLength.Auto);
        ranked.ColumnDefinitions.Add(GridLength.Star);
        ranked.Add(new KitGlyph(theme, "rules-custom", 18f) { IsLit = static () => MissionModifiers.Current.Any, VerticalAlignment = VerticalAlignment.Center }, 0, 0);
        _worth = new Label(theme.Body, string.Empty, 15f, theme.TextSecondary) { VerticalAlignment = VerticalAlignment.Center };
        ranked.Add(_worth, 0, 1);
        stack.AddChild(ranked);

        stack.AddChild(new Rule { Orientation = Orientation.Horizontal, Length = 0f, Margin = new Thickness(0f, 22f, 0f, 22f) });

        _onHeading = new Eyebrow(theme, string.Empty) { TextSize = 12f, Margin = new Thickness(0f, 0f, 0f, 14f) };
        stack.AddChild(_onHeading);
        _chips = new StackPanel { Orientation = Orientation.Vertical, Spacing = 12f };
        stack.AddChild(_chips);

        play.Width = float.NaN;
        play.Margin = new Thickness(0f, 28f, 0f, 0f);
        stack.AddChild(play);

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

    /// <inheritdoc/>
    protected override bool HandleInput(UiNavigation nav, InputState input)
    {
        ArgumentNullException.ThrowIfNull(nav);
        ArgumentNullException.ThrowIfNull(input);

        // Back is to the campaign page this was opened from, on its mission.
        if (nav.Back)
        {
            Context.Stack.Reset(new CampaignScreen(Context, _mission.Id));
            return false;
        }

        bool typing = Focus?.Focused is TextBox;
        if (!typing && input.Keyboard.WasPressed(KeyCode.R))
        {
            Reroll();
            return false;
        }

        if (typing && EnteredText(nav, input))
        {
            if (_code is not null && Focus?.Focused == _code)
            {
                ApplyCode(_code.Text);
            }
            else if (_seed is not null && Focus?.Focused == _seed)
            {
                ApplySeed(_seed.Text);
            }

            return false;
        }

        return base.HandleInput(nav, input);
    }

    /// <inheritdoc/>
    protected override void OnExit()
    {
        Release();
        base.OnExit();
    }

    // The preset, the seed and the code, across the top; stacked on a small screen.
    private StackPanel BuildHeader(UiTheme theme, bool compact)
    {
        _preset = new OptionCycler(theme, "Preset", [NoPreset, .. ModifierPresets.All.Select(p => p.Name), Custom], PresetIndex())
        {
            Width = compact ? float.NaN : 300f,
            Inline = compact,

            // A cell takes all the height it is offered, and a scroll page offers it no end.
            Height = compact ? float.NaN : 88f,
            VerticalAlignment = VerticalAlignment.Center,
            Tooltip = "A named set to start from. Change any modifier after and the set is your own.",
        };
        _preset.SelectionChanged += index =>
        {
            if (_echo)
            {
                return;
            }

            if (index == 0)
            {
                (MissionModifiers.None with { Seed = Seed() }).Apply();
            }
            else if (index <= ModifierPresets.All.Count)
            {
                (ModifierPresets.All[index - 1].Modifiers with { Seed = Seed() }).Apply();
            }
            else
            {
                // "Your own" is where a hand-made set shows; there is nothing to put in force by choosing it.
                Refresh();
            }
        };

        _seed = new TextBox(theme)
        {
            Placeholder = "SEED",
            MaxLength = 10,
            Width = compact ? float.NaN : 150f,
            Height = 44f,
            VerticalAlignment = VerticalAlignment.Center,
            Tooltip = "The number every randomizer draws from: the same seed lays the mission out the same way.",
            LeadingGlyph = Glyph(theme, "seed"),
        };
        _seed.Text = Seed().ToString(CultureInfo.InvariantCulture);
        _seed.TextChanged += text => ApplySeed(text);
        var reroll = new Button(theme, "REROLL") { LeadingGlyph = Glyph(theme, "Refresh"), Accent = ButtonAccent.Ghost, Padding = new Thickness(14f, 0f), Height = 44f, VerticalAlignment = VerticalAlignment.Center, Tooltip = "A new seed." };
        reroll.Activated += _ => Reroll();
        _reroll = reroll;

        _code = new TextBox(theme)
        {
            Placeholder = "SHARE CODE",
            MaxLength = 32,
            Width = compact ? float.NaN : 300f,
            Height = 44f,
            VerticalAlignment = VerticalAlignment.Center,
            Tooltip = "The whole set and its seed. Paste a friend's and press Enter to play theirs.",
            LeadingGlyph = Glyph(theme, "share"),
        };
        var clear = new Button(theme, "CLEAR ALL") { LeadingGlyph = Glyph(theme, "clear"), Accent = ButtonAccent.Ghost, Padding = new Thickness(14f, 0f), Height = 44f, VerticalAlignment = VerticalAlignment.Center, Tooltip = "Every modifier off." };
        clear.Activated += _ => (MissionModifiers.None with { Seed = Seed() }).Apply();
        _clear = clear;
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 8f };
        if (compact)
        {
            stack.AddChild(_preset);
            var seedRow = new Grid { ColumnSpacing = 8f };
            seedRow.RowDefinitions.Add(GridLength.Auto);
            seedRow.ColumnDefinitions.Add(GridLength.Star);
            seedRow.ColumnDefinitions.Add(GridLength.Auto);
            seedRow.Add(_seed, 0, 0);
            seedRow.Add(reroll, 0, 1);
            stack.AddChild(seedRow);
            var codeRow = new Grid { ColumnSpacing = 8f };
            codeRow.RowDefinitions.Add(GridLength.Auto);
            codeRow.ColumnDefinitions.Add(GridLength.Star);
            codeRow.ColumnDefinitions.Add(GridLength.Auto);
            codeRow.Add(_code, 0, 0);
            codeRow.Add(clear, 0, 1);
            stack.AddChild(codeRow);
        }
        else
        {
            var header = new Grid { ColumnSpacing = 12f };
            header.RowDefinitions.Add(GridLength.Auto);
            header.ColumnDefinitions.Add(GridLength.Auto);
            header.ColumnDefinitions.Add(GridLength.Auto);
            header.ColumnDefinitions.Add(GridLength.Auto);
            header.ColumnDefinitions.Add(GridLength.Star);
            header.ColumnDefinitions.Add(GridLength.Auto);
            _preset.Width = 260f;
            _code.Width = float.NaN;
            header.Add(_preset, 0, 0);
            header.Add(_seed, 0, 1);
            header.Add(reroll, 0, 2);
            header.Add(_code, 0, 3);
            header.Add(clear, 0, 4);
            stack.AddChild(header);
            return stack;
        }

        // On a phone the worth goes under the header; on a larger screen it is the summary's, beside the list.
        _worth = new Label(theme.Body, string.Empty, 15f, theme.Accent) { Wrap = true };
        var worth = new Grid { ColumnSpacing = 8f };
        worth.RowDefinitions.Add(GridLength.Auto);
        worth.ColumnDefinitions.Add(GridLength.Auto);
        worth.ColumnDefinitions.Add(GridLength.Star);
        worth.Add(new KitGlyph(theme, "points", 18f) { VerticalAlignment = VerticalAlignment.Center }, 0, 0);
        _worth.VerticalAlignment = VerticalAlignment.Center;
        worth.Add(_worth, 0, 1);
        stack.AddChild(worth);
        return stack;
    }

    // One group's controls, each bound to its variable; none when the game offers none of the group.
    private GlassPanel? BuildGroup(UiTheme theme, ModifierCategory category, bool compact)
    {
        ModifierInfo[] modifiers = [.. Offered.Where(m => m.Category == category)];
        if (modifiers.Length == 0)
        {
            return null;
        }

        var rows = new StackPanel { Orientation = Orientation.Vertical, Spacing = 6f, Margin = new Thickness(compact ? 10f : 18f) };
        var heading = new Grid { ColumnSpacing = 10f };
        heading.RowDefinitions.Add(GridLength.Auto);
        heading.ColumnDefinitions.Add(GridLength.Auto);
        heading.ColumnDefinitions.Add(GridLength.Star);
        heading.Add(new KitGlyph(theme, GroupIcon(category), compact ? 20f : 24f) { VerticalAlignment = VerticalAlignment.Center }, 0, 0);
        heading.Add(new Label(theme.Body, GroupName(category), compact ? 16f : 20f, theme.TextBright) { VerticalAlignment = VerticalAlignment.Center }, 0, 1);
        rows.AddChild(heading);
        foreach (ModifierInfo modifier in modifiers)
        {
            if (CVarBinding.CreateControl(theme, modifier.Variable, modifier.Name, _bindings, Captions(modifier), Step(modifier)) is not { } control)
            {
                continue;
            }

            control.Tooltip = modifier.Description;
            control.Hint = modifier.Description;

            // The modifier's icon before its control, lit while it is on.
            var row = new Grid { ColumnSpacing = compact ? 8f : 12f };
            row.RowDefinitions.Add(GridLength.Auto);
            row.ColumnDefinitions.Add(GridLength.Auto);
            row.ColumnDefinitions.Add(GridLength.Star);
            ModifierInfo shown = modifier;
            row.Add(new KitGlyph(theme, modifier.Icon, compact ? 22f : 28f) { IsLit = () => shown.IsOn(MissionModifiers.Current), VerticalAlignment = VerticalAlignment.Center }, 0, 0);
            row.Add(control, 0, 1);
            rows.AddChild(row);
        }

        var panel = new GlassPanel(theme) { Tint = Bgra32.FromRgba(12, 14, 15, 215), Border = UiPalette.White(0.10f) };
        panel.AddChild(rows);
        return panel;
    }

    private static string GroupIcon(ModifierCategory category) => category switch
    {
        ModifierCategory.Randomizer => "cat-randomizer",
        ModifierCategory.Challenge => "cat-challenge",
        _ => "cat-mutator",
    };

    // A kit icon by name, as a button's or a field's glyph.
    private static Action<UiPainter, UiVec2, float, Bgra32> Glyph(UiTheme theme, string name) =>
        (painter, centre, size, ink) => theme.Icons?.TryDraw(painter, name, centre, size, ink);

    private static string GroupName(ModifierCategory category) => category switch
    {
        ModifierCategory.Randomizer => "Randomizers",
        ModifierCategory.Challenge => "Challenges",
        _ => "Mutators",
    };

    private static Dictionary<string, string>? Captions(ModifierInfo modifier) =>
        modifier.Variable == ModifierCVars.Loadout ? LoadoutCaptions
        : modifier.Variable == ModifierCVars.Ammo ? AmmoCaptions
        : modifier.Variable == ModifierCVars.FailOn ? FailCaptions
        : modifier.Variable == ModifierCVars.Drops ? DropCaptions
        : modifier.Variable == ModifierCVars.Frailty || modifier.Variable == ModifierCVars.SteadyAim ? MinusFifteen
        : modifier.Variable == ModifierCVars.DamageTaken ? PlusFifteen
        : modifier.Variable == ModifierCVars.GuardHearing || modifier.Variable == ModifierCVars.Bounty ? PlusTwenty
        : modifier.Variable == ModifierCVars.Waves ? WaveCaptions
        : modifier.Variable == ModifierCVars.Regeneration ? RegenCaptions
        : null;

    // The steps a share code keeps (ModifierCode): a twentieth for the guards' toughness, a quarter for gravity, a tenth for speed.
    private static float? Step(ModifierInfo modifier) =>
        modifier.Variable == ModifierCVars.Speed ? 0.1f
        : modifier.Variable == ModifierCVars.GuardHealth ? 0.05f
        : modifier.Variable == ModifierCVars.Gravity ? 0.25f
        : null;

    private static int Seed() => ModifierCVars.Seed.Value;

    // None while nothing is on, a preset whose set is the one in force, or the player's own.
    private static int PresetIndex() =>
        !MissionModifiers.Current.Any ? 0
        : ModifierPresets.Matching(MissionModifiers.Current) is { } preset ? 1 + ModifierPresets.All.ToList().IndexOf(preset)
        : ModifierPresets.All.Count + 1;

    private static void Reroll() => ModifierCVars.Seed.Value = ModifierRandom.NewSeed();

    private static void ApplySeed(string text)
    {
        if (int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int seed) && seed != Seed())
        {
            ModifierCVars.Seed.Value = seed;
        }
    }

    private void ApplyCode(string text)
    {
        if (ModifierCode.TryDecode(text, out MissionModifiers modifiers))
        {
            modifiers.Apply();
            _note?.Text = "Code read: the set and its seed are in force.";
        }
        else
        {
            _note?.Text = "That code does not read. Check it for a mistyped character.";
        }
    }

    // What the set is worth, its code and its preset, kept in step with the variables.
    private void Refresh()
    {
        MissionModifiers modifiers = MissionModifiers.Current;
        float multiplier = ModifierCatalog.ScoreMultiplier(modifiers, Context.ActiveTitleId);
        ModifierInfo[] active = [.. ModifierCatalog.On(modifiers).Where(m => m.IsOfferedIn(Context.ActiveTitleId))];
        int on = active.Length;
        _worth?.Text = _multiplier is not null
            ? (on == 0 ? "Ranked on the usual boards" : "Ranked on a board of its own")
            : on == 0
                ? "No modifiers: the mission as it ships, ranked on its usual boards."
                : string.Create(CultureInfo.InvariantCulture, $"{on} modifier{(on == 1 ? string.Empty : "s")} on · points ×{multiplier:0.00} · ranked on a board of its own");
        if (_multiplier is not null)
        {
            _multiplier.Value = string.Create(CultureInfo.InvariantCulture, $"×{multiplier:0.00}");
            _multiplier.ValueColor = on == 0 ? Context.Theme.TextMuted : Context.Theme.Accent;
        }

        _onHeading?.Text = on == 0 ? "Modifiers on" : string.Create(CultureInfo.InvariantCulture, $"Modifiers on · {on}");

        _clear?.IsEnabled = on > 0;
        _seed?.IsEnabled = modifiers.Randomizes;
        _reroll?.IsEnabled = modifiers.Randomizes;
        RefreshChips(active);

        _echo = true;
        try
        {
            _preset?.SelectedIndex = PresetIndex();
            string seed = Seed().ToString(CultureInfo.InvariantCulture);
            if (_seed is not null && Focus?.Focused != _seed && _seed.Text != seed)
            {
                _seed.Text = seed;
            }

            if (_code is not null && Focus?.Focused != _code)
            {
                _code.Text = on == 0 ? string.Empty : ModifierCode.Encode(modifiers);
            }
        }
        finally
        {
            _echo = false;
        }
    }

    // The modifiers on, one under another by icon and name, in the summary beside the list.
    private void RefreshChips(ModifierInfo[] active)
    {
        if (_chips is not { } chips)
        {
            return;
        }

        UiTheme theme = Context.Theme;
        chips.ClearChildren();
        if (active.Length == 0)
        {
            chips.AddChild(new Label(theme.Body, "None yet. Pick a preset, or switch any modifier on.", 15f, theme.TextMuted) { Wrap = true });
            return;
        }

        foreach (ModifierInfo modifier in active)
        {
            var chip = new Grid { ColumnSpacing = 10f };
            chip.RowDefinitions.Add(GridLength.Auto);
            chip.ColumnDefinitions.Add(GridLength.Auto);
            chip.ColumnDefinitions.Add(GridLength.Star);
            chip.Add(new KitGlyph(theme, modifier.Icon, 20f) { IsLit = static () => true, VerticalAlignment = VerticalAlignment.Center }, 0, 0);
            chip.Add(new Label(theme.Body, ChipText(modifier), 15f, theme.Text) { VerticalAlignment = VerticalAlignment.Center }, 0, 1);
            chips.AddChild(chip);
        }
    }

    // A modifier as the summary names it: a switch by its name, a choice or an amount by its name and what it is set to.
    private static string ChipText(ModifierInfo modifier)
    {
        ICVar variable = modifier.Variable;
        string value = variable.ValueText;
        if (value is "1" or "true" or "True")
        {
            return modifier.Name;
        }

        if (Captions(modifier) is { } captions && captions.TryGetValue(value, out string? caption))
        {
            return $"{modifier.Name}: {caption}";
        }

        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float amount)
            ? string.Create(CultureInfo.InvariantCulture, $"{modifier.Name} ×{amount:0.##}")
            : $"{modifier.Name}: {value}";
    }

    private void Release()
    {
        foreach (IDisposable binding in _bindings)
        {
            binding.Dispose();
        }

        _bindings.Clear();
    }

    private sealed class Unhook(Action undo) : IDisposable
    {
        public void Dispose() => undo();
    }
}
