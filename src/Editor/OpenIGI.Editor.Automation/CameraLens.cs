namespace OpenIGI.Editor.Automation;

/// <summary>A camera's lens as the game writes it (the tangent of half the horizontal view on 4:3) and as people speak of it (degrees).</summary>
public static class CameraLens
{
    /// <summary>The game's lens for a horizontal field of view.</summary>
    /// <param name="horizontalDegrees">The field of view, in degrees, clamped to 5..170.</param>
    /// <returns>The tangent.</returns>
    public static double TangentOf(double horizontalDegrees) => Math.Tan(Math.Clamp(horizontalDegrees, 5, 170) * Math.PI / 360.0);

    /// <summary>The horizontal field of view of the game's lens.</summary>
    /// <param name="tangent">The tangent.</param>
    /// <returns>Degrees.</returns>
    public static double DegreesOf(double tangent) => Math.Atan(Math.Max(tangent, 1e-6)) * 360.0 / Math.PI;
}
