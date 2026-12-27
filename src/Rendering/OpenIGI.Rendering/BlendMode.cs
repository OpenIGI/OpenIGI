namespace OpenIGI.Rendering;

/// <summary>How a draw call's fragments combine with what is already in the render target.</summary>
public enum BlendMode
{
    /// <summary>Source replaces destination; alpha is ignored.</summary>
    Opaque,

    /// <summary>Standard source-alpha blending: <c>src * srcA + dst * (1 - srcA)</c>.</summary>
    AlphaBlend,

    /// <summary>Additive blending: <c>src * srcA + dst</c>. Used by glows and lens effects.</summary>
    Additive,

    /// <summary>Doubled modulation: <c>src * dst + dst * src</c>, which is <c>2 * src * dst</c>.</summary>
    /// <remarks>
    /// I.G.I. 2's terrain lightmap pass. <c>TerrainRender_SetBlendMode</c> (<c>igi2ed 0x666B90</c>)
    /// case 3 sets <c>SRCBLEND = D3DBLEND_DESTCOLOR</c> with <c>DESTBLEND = D3DBLEND_SRCCOLOR</c>, which
    /// the blender evaluates as the sum of the two products — a MODULATE2X. It is why a terrain
    /// lightmap's neutral is a half rather than white: the doubling is in the blend, not in the texels.
    /// </remarks>
    Modulate2X,

    /// <summary>The source added in whole over the destination kept at the source's alpha: <c>src + dst * srcA</c>.</summary>
    /// <remarks>
    /// I.G.I. 2's water above quality nought. <c>WaterRender_SetBlendState</c> sets <c>SRCBLEND = D3DBLEND_ONE</c> with
    /// <c>DESTBLEND = D3DBLEND_SRCALPHA</c>, so a sheet's <c>Alpha</c> is how much of what lies under it shows through and
    /// its own colour is laid on top undimmed: a sea of alpha 0.13 is a dark, nearly opaque surface, not a faint one.
    /// </remarks>
    SourcePlusAttenuatedDestination,

    /// <summary>Plain modulation: <c>dst * src</c>, the frame multiplied by what is drawn.</summary>
    /// <remarks>
    /// Project I.G.I.'s terrain lightmap pass: <c>sub_5144E0</c> mode 2 sets <c>SRCBLEND = ZERO</c> and
    /// <c>DESTBLEND = SRCCOLOR</c> over a <c>SELECTARG1(TEXTURE)</c> stage, so the page's colour multiplies
    /// the ground the material passes left, once -- white leaves it as it was.
    /// </remarks>
    Modulate,

    /// <summary>Darkening: <c>dst * (1 - src)</c>, the frame dimmed by the brightness of what is drawn.</summary>
    /// <remarks>
    /// Project I.G.I.'s sprites flagged <c>0x10</c> (<c>D3DQVertex_SetBlendStates</c>, <c>0x50E000</c>: <c>ZERO, INVSRCCOLOR</c>): an
    /// explosion's black smoke, whose faint colour takes a little of the light behind it rather than painting it out.
    /// </remarks>
    Darken,

    /// <summary>Additive at full strength: <c>src + dst</c>, whatever the source's alpha.</summary>
    /// <remarks>
    /// Project I.G.I.'s additive face groups (<c>0x49EC70</c>'s <c>set_alpha_states</c>: <c>ONE, ONE</c>, unlit and unfogged), its
    /// explosions' fireballs among them. <see cref="Additive"/> weighs the source by its alpha, as I.G.I. 2's additive groups
    /// (<c>Direct3DRender_SetBlendStateAdditive</c>: <c>SRCALPHA, ONE</c>) and both games' sprites do; a fireball drawn that way
    /// burns at a fraction of its brightness.
    /// </remarks>
    AddColour,

    /// <summary>Full additive colour with the gun flame's texture alpha test (greater than 1/255).</summary>
    AddColourCutout,
}
