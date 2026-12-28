namespace OpenIGI.Game.Computer;

/// <summary>How the computer measures text for layout and pointer hit testing.</summary>
public interface IComputerFonts
{
    /// <summary>The width of a string in a font, in the screen's pixels: each character's advance added up.</summary>
    /// <param name="font">The font's file name.</param>
    /// <param name="text">The string.</param>
    /// <returns>Its width.</returns>
    int StringWidth(string font, string text);

    /// <summary>The height of a line of a font.</summary>
    /// <param name="font">The font's file name.</param>
    /// <returns>Its height.</returns>
    int LineHeight(string font);
}

/// <summary>The fallback for missing fonts, eight pixels a letter and sixteen a line.</summary>
public sealed class EstimatedComputerFonts : IComputerFonts
{
    /// <inheritdoc/>
    public int StringWidth(string font, string text) => (text ?? string.Empty).Length * 8;

    /// <inheritdoc/>
    public int LineHeight(string font) => 16;
}
