using OpenIGI.Core.Numerics;

namespace OpenIGI.Rendering.Mesh3D;

/// <summary>The 128 bytes a card capture pushes: where the model is, and what it is made of.</summary>
/// <remarks>
/// <para>
/// A card is a flat window onto part of a model, drawn through an orthographic camera sitting on the
/// card's own plane, so the only transform there is is the one that puts the model in that window.
/// </para>
/// <para>
/// The normal transform is unused in model space. The first row's W component marks
/// authored detail. Clear every spare slot to prevent data leaking between draws.
/// </para>
/// </remarks>
public static class CardPushBlock
{
    /// <summary>How many floats the block holds.</summary>
    public const int Floats = 32;

    /// <summary>Where the material's four values start.</summary>
    public const int MaterialOffset = 28;

    /// <summary>One when the card should sample the authored tangent normal and absolute finish.</summary>
    public const int AuthoredOffset = 19;

    /// <summary>Writes the block for one card draw.</summary>
    /// <param name="block">Room for <see cref="Floats"/> floats.</param>
    /// <param name="modelViewProjection">The transform into the card's own window.</param>
    /// <param name="material">What the surface is made of.</param>
    /// <exception cref="ArgumentException">The block is the wrong length.</exception>
    public static void Write(
        Span<float> block,
        in Matrix4f modelViewProjection,
        in SurfaceMaterial material)
    {
        if (block.Length != Floats)
        {
            throw new ArgumentException($"The card block is {Floats} floats, not {block.Length}.", nameof(block));
        }

        modelViewProjection.CopyColumnMajorTo(block[..16]);
        block[16..MaterialOffset].Clear();
        if (material.AuthoredDetail && material.Emissive > 0f)
        {
            // Card normals are model-space. The unused normal matrix lanes
            // can hold the two exact 24-bit values used by the visible pass.
            block[16] = material.EmissionBounds.Lower;
            block[17] = material.EmissionBounds.Upper;
        }

        block[AuthoredOffset] = material.AuthoredDetail ? 1f : 0f;

        block[MaterialOffset] = material.Roughness;
        block[MaterialOffset + 1] = material.Metallic;
        block[MaterialOffset + 2] = material.Emissive;
        block[MaterialOffset + 3] = 1f - (material.PorousAlbedoScale ?? 1f);
    }
}
