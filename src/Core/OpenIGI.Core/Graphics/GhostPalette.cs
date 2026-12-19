namespace OpenIGI.Core.Graphics;

/// <summary>The colours a ghost is drawn in: its cloak, contour and marker, and the near-white its brightest edges burn at.</summary>
/// <param name="Tint">Its colour, in linear light.</param>
/// <param name="Hot">The near-white of its brightest edges, in linear light.</param>
/// <param name="Strength">How strong its light is, at the display's white before the exposure.</param>
/// <param name="Interface">Its colour as the interface draws it, in display (sRGB) bytes.</param>
public readonly record struct GhostColours(
    (float R, float G, float B) Tint, (float R, float G, float B) Hot, float Strength, Bgra32 Interface);

/// <summary>
/// The ghosts' colours. Every place that draws a ghost reads them from here: the ghost pass, its fallback and the HUD.
/// </summary>
public static class GhostPalette
{
    /// <summary>A race's ghost: a tactical green, burning near-white at its edges.</summary>
    public static readonly GhostColours Race = new((0.30f, 1f, 0.42f), (0.82f, 1f, 0.86f), 1.25f, Bgra32.FromRgb(110, 255, 140));

    /// <summary>
    /// Where the guards last knew the player to be: the player as they were then, a pale, cool grey-white, quieter than a race's
    /// ghost so it reads as a memory rather than a runner.
    /// </summary>
    public static readonly GhostColours LastKnown = new((0.60f, 0.70f, 0.82f), (0.94f, 0.97f, 1f), 0.9f, Bgra32.FromRgb(205, 222, 240));
}
