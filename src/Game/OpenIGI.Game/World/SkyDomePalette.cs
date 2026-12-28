using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;

namespace OpenIGI.Game.World;

/// <summary>The five authored dome colours after applying the sky's snap setting.</summary>
/// <param name="Top">Zenith colour.</param>
/// <param name="Middle1">First colour on the middle ring.</param>
/// <param name="Middle2">Second colour on the middle ring.</param>
/// <param name="Bottom1">First horizon colour.</param>
/// <param name="Bottom2">Second horizon colour.</param>
public readonly record struct SkyDomePalette(
    Vector3f Top, Vector3f Middle1, Vector3f Middle2, Vector3f Bottom1, Vector3f Bottom2)
{
    /// <summary>The script type of a sky record in either game.</summary>
    public const string SkyType = "FlatSky";

    /// <summary>Reads the same five colours for visibility, mission time and drawing.</summary>
    /// <param name="sky">The sky record for the level.</param>
    /// <returns>The resolved palette. Snapped pairs take their second colour on both sides.</returns>
    public static SkyDomePalette Read(GameTask sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        bool snap = sky.GetScriptValueOrDefault("SkyDome Snap Colours", false);
        Vector3f middle2 = sky.GetScriptValueOrDefault("SkyDome Middle Colour 2", Vector3f.Zero);
        Vector3f bottom2 = sky.GetScriptValueOrDefault("SkyDome Bottom Colour 2", Vector3f.Zero);
        return new SkyDomePalette(
            sky.GetScriptValueOrDefault("SkyDome Top Colour", Vector3f.Zero),
            snap ? middle2 : sky.GetScriptValueOrDefault("SkyDome Middle Colour 1", Vector3f.Zero),
            middle2,
            snap ? bottom2 : sky.GetScriptValueOrDefault("SkyDome Bottom Colour 1", Vector3f.Zero),
            bottom2);
    }

    /// <summary>Builds the zenith, middle and horizon pairs in dome vertex order.</summary>
    /// <returns>A six-element colour table.</returns>
    public Vector3f[] ColourTable() => [Top, Top, Middle2, Middle1, Bottom2, Bottom1];
}
