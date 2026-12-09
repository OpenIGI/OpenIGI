using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Modifiers;
using OpenIGI.UI;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>
/// The modifiers a run is played under, spelled out: a panel grouped into what works against the player, what works for it and
/// what reshuffles the level, each with its icon, its name and setting, what it is worth and what it does, and what the whole set
/// makes the run worth under them. A
/// challenge's briefing shows it before the run, and the pause and mission-failed pages during and after it, so a player is never
/// left to guess what a set holds.
/// </summary>
internal static class ModifierList
{
    /// <summary>Builds the panel for a set of modifiers.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="heading">What the panel says the set is, as <c>Modifiers on</c>.</param>
    /// <param name="modifiers">The set.</param>
    /// <param name="titleId">The game played, by title id: only what it reads is listed.</param>
    /// <param name="withPoints">Whether it ends with what the set makes the run worth; a page that shows that already leaves it out.</param>
    /// <returns>The panel, or <see langword="null"/> while the set holds nothing the game reads.</returns>
    public static GlassPanel? Build(UiTheme theme, string heading, MissionModifiers modifiers, string titleId, bool withPoints = true)
    {
        ArgumentNullException.ThrowIfNull(theme);
        IReadOnlyList<ModifierInForce> on = ModifierCaptions.InForce(modifiers, titleId);
        if (on.Count == 0)
        {
            return null;
        }

        bool compact = ShellSizes.IsCompact(theme);
        var rows = new StackPanel { Orientation = Orientation.Vertical, Spacing = compact ? 10f : 14f, Margin = new Thickness(compact ? 14f : 24f) };

        // The heading: what the set is, and how many it holds.
        var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10f };
        head.AddChild(new KitGlyph(theme, "modifiers", compact ? 18f : 20f) { IsLit = static () => true, VerticalAlignment = VerticalAlignment.Center });
        head.AddChild(new Eyebrow(theme, string.Create(CultureInfo.InvariantCulture, $"{heading} · {on.Count}")) { TextSize = 12f, VerticalAlignment = VerticalAlignment.Center });
        rows.AddChild(head);

        // Grouped by what each does to the run, each group under a heading in its colour: no tag to decode beside every line.
        foreach ((ModifierEffect effect, string title) in Groups)
        {
            ModifierInForce[] group = [.. on.Where(m => m.Effect == effect)];
            if (group.Length == 0)
            {
                continue;
            }

            rows.AddChild(new Eyebrow(theme, title)
            {
                TextSize = 11f,
                Color = Kind(theme, effect),
                Margin = new Thickness(0f, compact ? 4f : 8f, 0f, 0f),
            });
            foreach (ModifierInForce modifier in group)
            {
                rows.AddChild(Row(theme, modifier, compact));
            }
        }

        if (withPoints)
        {
            rows.AddChild(Points(theme, ModifierCatalog.ScoreMultiplier(modifiers, titleId), compact));
        }

        var panel = new GlassPanel(theme) { Tint = Bgra32.FromRgba(12, 14, 15, 225), Border = UiPalette.White(0.12f) };
        panel.AddChild(rows);
        return panel;
    }

    // The groups a set is listed in, in the order a player weighs them.
    private static readonly (ModifierEffect Effect, string Title)[] Groups =
    [
        (ModifierEffect.Harder, "Against you"),
        (ModifierEffect.Easier, "In your favour"),
        (ModifierEffect.Shuffle, "Level reshuffled"),
    ];

    // The colour a kind is shown in: harder in the danger's red, easier in the success green, a reshuffle quiet.
    private static Bgra32 Kind(UiTheme theme, ModifierEffect effect) => effect switch
    {
        ModifierEffect.Harder => theme.Danger,
        ModifierEffect.Easier => theme.Success,
        _ => theme.TextMuted,
    };

    // What the set makes the run worth, under a rule: the number large in the accent, and what it means beside it.
    private static Grid Points(UiTheme theme, float worth, bool compact)
    {
        var points = new Grid { ColumnSpacing = 16f, Margin = new Thickness(0f, compact ? 4f : 8f, 0f, 0f) };
        points.RowDefinitions.Add(GridLength.Auto);
        points.RowDefinitions.Add(GridLength.Auto);
        points.ColumnDefinitions.Add(GridLength.Star);
        points.ColumnDefinitions.Add(GridLength.Auto);
        var rule = new Rule { Orientation = Orientation.Horizontal, Length = 0f, Margin = new Thickness(0f, 0f, 0f, compact ? 8f : 12f) };
        points.Add(rule, 0, 0, columnSpan: 2);
        var words = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2f, VerticalAlignment = VerticalAlignment.Center };
        words.AddChild(new Eyebrow(theme, "Points multiplier") { TextSize = 11f });
        words.AddChild(new Label(theme.Body, worth > 1f ? "Every point you earn is worth more." : worth < 1f ? "Every point you earn is worth less." : "Points are as earned.", compact ? 13f : 14f, theme.TextSecondary));
        points.Add(words, 1, 0);
        points.Add(new Label(theme.MonoFigures, string.Create(CultureInfo.InvariantCulture, $"×{worth:0.00}"), compact ? 24f : 30f, worth == 1f ? theme.TextMuted : theme.Accent) { VerticalAlignment = VerticalAlignment.Center }, 1, 1);
        return points;
    }

    // One modifier: its icon in its kind's colour, its name with what it is worth just after it, and what it does under it.
    private static Grid Row(UiTheme theme, ModifierInForce modifier, bool compact)
    {
        Bgra32 kind = Kind(theme, modifier.Effect);
        var row = new Grid { ColumnSpacing = compact ? 10f : 14f };
        row.RowDefinitions.Add(GridLength.Auto);
        row.ColumnDefinitions.Add(GridLength.Auto);
        row.ColumnDefinitions.Add(GridLength.Star);
        row.Add(new KitGlyph(theme, modifier.Icon, compact ? 22f : 28f) { IsLit = static () => true, Ink = kind, VerticalAlignment = VerticalAlignment.Top }, 0, 0);
        var words = new StackPanel { Orientation = Orientation.Vertical, Spacing = 3f };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10f };
        head.AddChild(new Label(theme.BodyStrong, modifier.Label, compact ? 15f : 18f, theme.TextBright) { VerticalAlignment = VerticalAlignment.Center });
        if (modifier.Tag.Length > 0)
        {
            head.AddChild(new Label(theme.MonoFigures, modifier.Tag, compact ? 12f : 13f, kind) { VerticalAlignment = VerticalAlignment.Center });
        }

        words.AddChild(head);
        words.AddChild(new Label(theme.Body, modifier.Description, compact ? 13f : 15f, theme.TextSecondary) { Wrap = true });
        row.Add(words, 0, 1);
        return row;
    }
}
