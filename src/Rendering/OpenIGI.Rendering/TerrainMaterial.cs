using OpenIGI.Core.Graphics;

namespace OpenIGI.Rendering;

/// <summary>Profile for one decoded ground image.</summary>
/// <param name="Label">Inspector name.</param>
/// <param name="HighlightKnee">Encoded channel value above which to compress baked highlights. Zero disables it.</param>
public readonly record struct TerrainMaterial(string? Label, byte HighlightKnee)
{
    /// <summary>Roll off highlights in a copy of the albedo before mip generation, leaving alpha intact.</summary>
    /// <param name="pixels">Decoded base level to calibrate in place.</param>
    public void Calibrate(Span<Bgra32> pixels)
    {
        if (HighlightKnee == 0)
        {
            return;
        }

        Span<byte> curve = stackalloc byte[256];
        for (int i = 0; i < curve.Length; i++)
        {
            int excess = Math.Max(0, i - HighlightKnee);
            curve[i] = (byte)(i - (excess * excess / (excess + 64)));
        }

        foreach (ref Bgra32 pixel in pixels)
        {
            pixel = new Bgra32(curve[pixel.B], curve[pixel.G], curve[pixel.R], pixel.A);
        }
    }
}
