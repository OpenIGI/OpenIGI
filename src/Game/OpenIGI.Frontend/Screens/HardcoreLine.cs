using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Hardcore;
using OpenIGI.UI;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>
/// A hardcore run's mission, said on the pages over it: which of the run's missions it is, the time so far, and the rules --
/// one life, no saves, no restarts -- in place of the modifier panel those pages show otherwise.
/// </summary>
internal static class HardcoreLine
{
    /// <summary>Gets whether the mission up is a hardcore run's.</summary>
    public static bool InRun => HardcoreCVars.IsOn;

    /// <summary>Builds the panel.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="context">The shell context, whose host's run store says where the run is.</param>
    /// <returns>The panel.</returns>
    public static GlassPanel Build(UiTheme theme, ShellContext context)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(context);
        bool compact = ShellSizes.IsCompact(theme);
        var rows = new StackPanel { Orientation = Orientation.Vertical, Spacing = compact ? 8f : 12f, Margin = new Thickness(compact ? 14f : 24f) };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10f };
        head.AddChild(new KitGlyph(theme, "mod-one-hit", compact ? 18f : 20f) { IsLit = static () => true, Ink = theme.Danger, VerticalAlignment = VerticalAlignment.Center });
        HardcoreRun? run = context.Host.HardcoreRuns?.Load(context.ActiveTitleId);
        string where = run is null
            ? "Hardcore run"
            : string.Create(CultureInfo.InvariantCulture, $"Hardcore · mission {run.Index + 1} of {run.Missions.Count}");
        head.AddChild(new Eyebrow(theme, where) { TextSize = 12f, Color = theme.Danger, VerticalAlignment = VerticalAlignment.Center });
        rows.AddChild(head);
        if (run is not null)
        {
            rows.AddChild(new RunTrack(theme) { Total = run.Missions.Count, Done = run.Index });
            rows.AddChild(new Label(theme.Body, string.Create(CultureInfo.InvariantCulture, $"Run time before this mission: {HardcoreRunScreen.Time(run.Ticks)}"), compact ? 13f : 15f, theme.TextSecondary));
        }

        rows.AddChild(new Label(theme.Body, "One life. No saves, no restarts. Leaving the mission ends the run.", compact ? 13f : 15f, theme.TextSecondary) { Wrap = true });
        var panel = new GlassPanel(theme) { Tint = Bgra32.FromRgba(12, 14, 15, 225), Border = UiPalette.White(0.12f) };
        panel.AddChild(rows);
        return panel;
    }
}
