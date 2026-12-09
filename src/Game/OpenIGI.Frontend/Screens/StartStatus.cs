using OpenIGI.UI;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>
/// A line under a page's Play saying something of what it starts that may change while the page is open -- a hardcore run gone
/// off the boards as a mission's start failed to reach the servers; out of the page while there is nothing to say.
/// </summary>
internal sealed class StartStatus
{
    private readonly Func<string?> _read;
    private string? _shown;

    /// <summary>Initializes a new instance of the <see cref="StartStatus"/> class.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="read">What there is to say now, or null for nothing.</param>
    public StartStatus(UiTheme theme, Func<string?> read)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _read = read ?? throw new ArgumentNullException(nameof(read));
        Line = new Label(theme.Body, string.Empty, 14f, theme.TextSecondary)
        {
            Wrap = true,
            Margin = new Thickness(0f, 10f, 0f, 0f),
            Visibility = Visibility.Collapsed,
        };
    }

    /// <summary>Gets the line.</summary>
    public Label Line { get; }

    /// <summary>Follows what there is to say.</summary>
    /// <returns>Whether the line changed, and the page is to be laid out again.</returns>
    public bool Update()
    {
        string? now = _read();
        if (now == _shown)
        {
            return false;
        }

        _shown = now;
        Line.Text = now ?? string.Empty;
        Line.Visibility = now is null ? Visibility.Collapsed : Visibility.Visible;
        return true;
    }
}
