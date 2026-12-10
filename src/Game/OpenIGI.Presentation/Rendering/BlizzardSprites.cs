using OpenIGI.Core.Graphics;

namespace OpenIGI.Presentation.Rendering;

/// <summary>The flakes' sprite sheet, generated: four soft round flakes in a two-by-two grid.</summary>
/// <remarks>
/// <para>
/// A flake is a few pixels across, so what its sprite has to get right is its outline, not its detail: round,
/// with a rim that wobbles a little differently in each of the four. The alpha is the shape and the colour is
/// white; the flake's own colour and its light come from the vertex, worked out on the processor.
/// </para>
/// <para>
/// The alpha falls off smoothly from the middle to the rim: the flakes are blended over the frame, and a soft
/// edge is what keeps a flake a few pixels across from reading as a hard white dot.
/// </para>
/// </remarks>
internal static class BlizzardSprites
{
    /// <summary>The edge of one cell, in texels.</summary>
    internal const int CellTexels = 64;

    /// <summary>How many cells across, and down, the sheet is.</summary>
    internal const int Columns = 2;

    /// <summary>How many shapes the sheet holds.</summary>
    internal const int FlakeCells = Columns * Columns;

    /// <summary>Builds the sheet.</summary>
    /// <returns>Its pixels and size.</returns>
    internal static (Bgra32[] Pixels, int Width, int Height) Build() =>
        PrecipitationSpriteSheets.LoadSheet(
            string.Empty,
            logger: null,
            CellTexels,
            Columns,
            Columns,
            Shape);

    /// <summary>The texture rectangle of a cell.</summary>
    /// <param name="cell">The cell, 0 to <see cref="FlakeCells"/> less one.</param>
    /// <returns>Its left, top, right and bottom, in the sheet's 0-to-1 coordinates.</returns>
    internal static (float U0, float V0, float U1, float V1) Cell(int cell)
    {
        int c = Math.Clamp(cell, 0, FlakeCells - 1);
        float step = 1f / Columns;
        float u = (c % Columns) * step;
        float v = (c / Columns) * step;
        return (u, v, u + step, v + step);
    }

    /// <summary>The alpha of a cell at a point, from -1 to 1 on both axes.</summary>
    /// <remarks>
    /// Round: a snowflake tumbling in the air, seen a few pixels across and blurred by its own motion, is a soft
    /// round blot, never a sliver. Each cell's rim wobbles a little by its own amount, so no two flakes are the
    /// same perfect disc, and the alpha falls away smoothly from a bright heart.
    /// </remarks>
    internal static float Shape(float u, float v, int column, int row)
    {
        int cell = (row * Columns) + column;
        float distance = MathF.Sqrt((u * u) + (v * v));
        float angle = MathF.Atan2(v, u);

        // A gentle wobble of the rim: two or three bumps, a tenth of the radius at most.
        int bumps = 2 + (cell % 2);
        float wobble = 0.08f * PrecipitationNoise.Hash(cell, 1, 3f) * MathF.Sin((angle * bumps) + (cell * 1.37f));
        float radius = 0.9f * (1f + wobble);

        // A soft round falloff: full at the heart, gone at the rim.
        float t = Math.Clamp(1f - (distance / radius), 0f, 1f);
        return t * t * (3f - (2f * t));
    }
}
