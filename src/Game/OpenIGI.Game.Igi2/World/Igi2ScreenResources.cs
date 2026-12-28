using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Computer;
using OpenIGI.Game.Igi2.Computer;

namespace OpenIGI.Game.Igi2.World;

/// <summary>Archive order and bitmap selection shared by screen layout and sprite drawing.</summary>
public static class Igi2ScreenResources
{
    /// <summary>Gets the archives in first-match order for bare sprite names.</summary>
    public static IReadOnlyList<string> Archives { get; } = Array.AsReadOnly<string>(
    [
        "LOCAL:screens/game/status/status.res",
        "LOCAL:common/sprites/sprites.res",
        "LOCAL:common/fonts/fonts_med.res",
        "LOCAL:weapons/weapons.res",
        "LOCAL:computer/computer.res",
        "LOCAL:common/textures/textures.res",
    ]);

    /// <summary>Uses the status font for labels and the log, and the separate text font for descriptions.</summary>
    public static string ComputerFont(string style) =>
        string.Equals(style, Igi2ComputerDisplay.TextFont, StringComparison.OrdinalIgnoreCase)
            ? Igi2ComputerDisplay.TextFont
            : Igi2ComputerDisplay.LogFont;

    /// <summary>Creates a graphics-free set of measurements for the current mission's computer.</summary>
    public static ComputerLayoutResources ComputerLayout(VirtualFileSystem files, IOpenIgiLogger logger) =>
        new(files, logger, Archives) { FontResource = ComputerFont, FallbackFont = Igi2ComputerDisplay.LogFont };
}
