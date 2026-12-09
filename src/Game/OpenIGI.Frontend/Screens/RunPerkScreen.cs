using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Modifiers;
using OpenIGI.Input;
using OpenIGI.UI;
using OpenIGI.UI.Focus;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>
/// A roguelite run between its missions: the choice it offers before the next -- curses that make the run harder and its
/// points worth more, and a boon -- as cards, each saying what it does to the points; beside them the run so far, how far
/// along it is, its points and the rules it has picked. Once every mission is done, the run's end.
/// </summary>
public sealed class RunPerkScreen : ShellScreen
{
    private readonly RoguelikeRun _run;

    // The points tally up from nothing once the card is in; a pick holds a beat on the chosen card before the mission loads.
    private const float PickHold = 0.5f;
    private readonly OpenIGI.UI.Animation.Tween _tally = new(0f, 1.1f, OpenIGI.UI.Animation.Ease.OutCubic);
    private readonly List<PickCard> _cards = [];
    private Stat? _points;
    private bool _tallyStarted;
    private string? _choosing;
    private float _hold;

    /// <summary>Initializes a new instance of the <see cref="RunPerkScreen"/> class.</summary>
    /// <param name="context">The shared shell context.</param>
    /// <param name="run">The run, the mission just done counted.</param>
    public RunPerkScreen(ShellContext context, RoguelikeRun run)
        : base(context) => _run = run ?? throw new ArgumentNullException(nameof(run));

    /// <inheritdoc/>
    protected override ShellTab Tab => ShellTab.Campaign;

    /// <inheritdoc/>
    protected override IReadOnlyList<KeyHint> Hints => _run.IsFinished ? [new("Esc", "Campaign")] : [new("←→", "Choose"), new("Enter", "Pick"), new("Esc", "Later")];

    /// <inheritdoc/>
    protected override bool IsPopup => true;

    /// <inheritdoc/>
    protected override UiElement? BuildContent(LayoutContext context)
    {
        UiTheme theme = Context.Theme;
        bool compact = Size == ShellSize.Compact;
        var body = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(compact ? 18f : 36f) };

        // The heading and what the choice is, at the left; the run so far at the right, or under it on a phone.
        string eyebrow = _run.IsFinished
            ? "Roguelite run"
            : string.Create(CultureInfo.InvariantCulture, $"Roguelite run · mission {_run.Index} of {_run.Missions.Count} cleared");
        var heading = new StackPanel { Orientation = Orientation.Vertical };
        heading.AddChild(new SectionTitle(theme, eyebrow, _run.IsFinished ? "Run complete" : "Pick a rule")
        {
            TitleSize = compact ? 28f : 56f,
            EyebrowColor = theme.Accent,
            EyebrowIcon = "roguelite",
        });
        string lead = _run.IsFinished
            ? "Every mission cleared. Start a new run from the campaign page; each one is shuffled afresh."
            : "Each mission you clear adds one rule for the rest of the run. A curse makes the run harder and raises your points; a boon makes it easier. Fail a mission and the run is over.";
        heading.AddChild(new Label(theme.Body, lead, compact ? 14f : 16f, theme.TextSecondary)
        {
            Wrap = true,
            MaxWidth = 640f,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0f, compact ? 6f : 14f, 0f, 0f),
        });

        StackPanel run = RunSummary(theme, compact);
        if (compact)
        {
            body.AddChild(heading);
            run.Margin = new Thickness(0f, 16f, 0f, 0f);
            body.AddChild(run);
        }
        else
        {
            var top = new Grid { ColumnSpacing = 48f };
            top.RowDefinitions.Add(GridLength.Auto);
            top.ColumnDefinitions.Add(GridLength.Star);
            top.ColumnDefinitions.Add(GridLength.Auto);
            top.Add(heading, 0, 0);
            run.Width = 300f;
            run.VerticalAlignment = VerticalAlignment.Bottom;
            top.Add(run, 0, 1);
            body.AddChild(top);
        }

        if (!_run.IsFinished)
        {
            Grid offer = BuildOffer(theme, compact);
            offer.Margin = new Thickness(0f, compact ? 16f : 32f, 0f, 0f);
            body.AddChild(offer);
        }

        body.AddChild(new Rule { Orientation = Orientation.Horizontal, Length = 0f, Margin = new Thickness(0f, compact ? 16f : 28f, 0f, compact ? 14f : 22f) });
        body.AddChild(InForce(theme, compact));

        // Along the foot: giving the run up, or (once it is done) going back; and the keys.
        Button leave = _run.IsFinished
            ? new Button(theme, "BACK TO THE CAMPAIGN") { LeadingGlyph = Glyph(theme, "ArrowLeft") }
            : new Button(theme, "ABANDON RUN") { LeadingGlyph = Glyph(theme, "Flag"), Accent = ButtonAccent.Ghost, Tooltip = "The run ends here, and it cannot be taken up again." };
        leave.Height = 40f;
        leave.Padding = new Thickness(14f, 0f);
        leave.VerticalAlignment = VerticalAlignment.Center;
        leave.Activated += _ =>
        {
            Context.Host.RoguelikeRuns?.Clear();
            Context.Host.AbandonMission();
        };
        var foot = new Grid { ColumnSpacing = 16f, Margin = new Thickness(0f, compact ? 16f : 24f, 0f, 0f) };
        foot.RowDefinitions.Add(GridLength.Auto);
        foot.ColumnDefinitions.Add(GridLength.Auto);
        foot.ColumnDefinitions.Add(GridLength.Star);
        foot.Add(leave, 0, 0);
        if (!compact)
        {
            KeyHintBar keys = PopupHints();
            keys.VerticalAlignment = VerticalAlignment.Center;
            foot.Add(keys, 0, 1);
        }

        body.AddChild(foot);

        var card = new GlassPanel(theme)
        {
            Tint = Bgra32.FromRgba(12, 14, 15, 240),
            Border = UiPalette.White(0.14f),
        };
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

    // The run so far, compact: its points, a segment a mission, and what comes next.
    private StackPanel RunSummary(UiTheme theme, bool compact)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical };
        _points = new Stat(theme, _run.IsFinished ? "Final points" : "Points so far")
        {
            Value = Tallied(),
            ValueSize = compact ? 28f : 40f,
            ValueColor = theme.Accent,
        };
        stack.AddChild(_points);
        stack.AddChild(new RunTrack(theme) { Total = _run.Missions.Count, Done = _run.Index, FillLatest = _run.Index > 0, Margin = new Thickness(0f, 16f, 0f, 0f) });
        string where = _run.IsFinished
            ? string.Create(CultureInfo.InvariantCulture, $"All {_run.Missions.Count} missions cleared")
            : Context.Missions.FirstOrDefault(m => m.Id == _run.Current) is { } next
                ? string.Create(CultureInfo.InvariantCulture, $"Next: mission {next.Number}, {next.Name}")
                : string.Create(CultureInfo.InvariantCulture, $"Mission {_run.Index + 1} of {_run.Missions.Count} next");
        stack.AddChild(new Label(theme.Body, where, 14f, theme.TextSecondary) { Margin = new Thickness(0f, 10f, 0f, 0f) });
        return stack;
    }

    // The choices as cards, side by side, curses first: each tagged, with what it does and what it does to the points.
    private Grid BuildOffer(UiTheme theme, bool compact)
    {
        RunPick[] offer = [.. _run.Offer().OrderByDescending(static p => p.Curse)];
        float now = ModifierCatalog.ScoreMultiplier(_run.ModifiersFor(), Context.ActiveTitleId);
        var cards = new Grid { ColumnSpacing = 16f, RowSpacing = 12f };
        _cards.Clear();
        for (int i = 0; i < offer.Length; i++)
        {
            RunPick pick = offer[i];
            float then = ModifierCatalog.ScoreMultiplier(_run.Pick(pick.Id).ModifiersFor(), Context.ActiveTitleId);
            int percent = now <= 0f ? 0 : (int)MathF.Round(((then / now) - 1f) * 100f);
            var card = new PickCard(theme, pick.Title, pick.Icon)
            {
                Tag = pick.IsPass ? "Pass" : pick.Curse ? "Curse" : "Boon",
                Harmful = pick.Curse,
                Description = pick.Description,
                Effect = percent switch
                {
                    > 0 => string.Create(CultureInfo.InvariantCulture, $"+{percent}% points"),
                    < 0 => string.Create(CultureInfo.InvariantCulture, $"-{-percent}% points"),
                    _ => "Points unchanged",
                },
                EffectIsGain = percent > 0,
                Low = compact,

                // Dealt one after another once the popup has risen.
                DealDelay = 0.28f + (i * 0.09f),
            };
            string id = pick.Id;
            card.Activated += _ => Choose(card, id);
            _cards.Add(card);
            if (compact)
            {
                cards.RowDefinitions.Add(GridLength.Auto);
                cards.Add(card, i, 0);
            }
            else
            {
                cards.ColumnDefinitions.Add(GridLength.Star);
                cards.Add(card, 0, i);
            }
        }

        if (compact)
        {
            cards.ColumnDefinitions.Add(GridLength.Star);
        }
        else
        {
            cards.RowDefinitions.Add(GridLength.Auto);
        }

        return cards;
    }

    /// <inheritdoc/>
    protected override bool HandleInput(UiNavigation nav, InputState input)
    {
        ArgumentNullException.ThrowIfNull(nav);

        // A card picked holds the page still until the next mission loads.
        if (_choosing is not null)
        {
            return false;
        }

        // Back leaves the mission for the campaign page and keeps the run: the page's Roguelite run tile resumes it.
        if (nav.Back)
        {
            Context.Host.AbandonMission();
            return false;
        }

        return base.HandleInput(nav, input);
    }

    // A kit icon by name, as a button's glyph.
    private static Action<UiPainter, UiVec2, float, Bgra32> Glyph(UiTheme theme, string name) =>
        (painter, centre, size, ink) => theme.Icons?.TryDraw(painter, name, centre, size, ink);

    // The rules the run has picked, along a line under a caption: each by its icon and name, a curse's name in the danger colour.
    private Grid InForce(UiTheme theme, bool compact)
    {
        IReadOnlyList<RunPick> held = _run.InForce();
        var line = new Grid { ColumnSpacing = 20f };
        line.RowDefinitions.Add(GridLength.Auto);
        line.ColumnDefinitions.Add(GridLength.Auto);
        line.ColumnDefinitions.Add(GridLength.Star);
        line.Add(new Eyebrow(theme, string.Create(CultureInfo.InvariantCulture, $"Rules in force · {held.Count}")) { TextSize = 12f, VerticalAlignment = VerticalAlignment.Center }, 0, 0);
        if (held.Count == 0)
        {
            line.Add(new Label(theme.Body, "None yet: this is the run's first pick.", 15f, theme.TextMuted) { VerticalAlignment = VerticalAlignment.Center }, 0, 1);
            return line;
        }

        var chips = new StackPanel { Orientation = compact ? Orientation.Vertical : Orientation.Horizontal, Spacing = compact ? 8f : 22f };
        foreach (RunPick pick in held)
        {
            var chip = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8f };
            chip.AddChild(new KitGlyph(theme, pick.Icon, 18f) { IsLit = static () => true, VerticalAlignment = VerticalAlignment.Center });
            chip.AddChild(new Label(theme.Body, pick.Title, 15f, pick.Curse ? theme.Danger : theme.Success) { VerticalAlignment = VerticalAlignment.Center });
            chips.AddChild(chip);
        }

        line.Add(chips, 0, 1);
        return line;
    }

    /// <inheritdoc/>
    protected override void OnUpdate(float elapsedSeconds)
    {
        base.OnUpdate(elapsedSeconds);
        if (!_tallyStarted)
        {
            _tallyStarted = true;
            _tally.Retarget(1f, delay: 0.3f);
        }

        _tally.Update(elapsedSeconds);
        if (_points is not null)
        {
            _points.Value = Tallied();
        }

        if (_choosing is not null)
        {
            _hold += elapsedSeconds;
            if (_hold >= PickHold)
            {
                string id = _choosing;
                _choosing = null;
                Commit(id);
            }
        }
    }

    // The points as far as the tally has counted them.
    private string Tallied() =>
        ((int)MathF.Round(_run.Points * Math.Clamp(_tally.Value, 0f, 1f))).ToString("N0", CultureInfo.InvariantCulture);

    // A card picked: it flashes and the others fall back, and a beat later the next mission starts under it.
    private void Choose(PickCard chosen, string id)
    {
        if (_choosing is not null)
        {
            return;
        }

        _choosing = id;
        _hold = 0f;
        foreach (PickCard card in _cards)
        {
            if (ReferenceEquals(card, chosen))
            {
                card.MarkChosen();
            }
            else
            {
                card.MarkPassedOver();
            }
        }
    }

    // The choice kept with the run, and the next mission started under it.
    private void Commit(string id)
    {
        RoguelikeRun run = _run.Pick(id);
        Context.Host.RoguelikeRuns?.Save(run);
        run.ModifiersFor().Apply();
        if (run.Current is { } mission)
        {
            Context.Host.StartMission(mission, run.Difficulty);
        }
    }
}
