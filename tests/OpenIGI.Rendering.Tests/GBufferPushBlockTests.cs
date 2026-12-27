using OpenIGI.Core.Numerics;
using OpenIGI.Rendering.Mesh3D;
using Xunit;

namespace OpenIGI.Rendering.Tests;

/// <summary>That the G-buffer push block's mode slot says what the draw is.</summary>
public sealed class GBufferPushBlockTests
{
    [Fact]
    public void MeshGrainUsesTheAuthoredMetallicSlotOnly()
    {
        var material = SurfaceMaterial.Default with { MeshDetailRepeats = (20, 18), AuthoredDetail = true };
        var state = new GBufferDrawState(Matrix4f.Identity, Matrix3f.Identity, material);
        Span<float> block = stackalloc float[GBufferPushBlock.Floats];
        GBufferPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque);
        Assert.Equal(GBufferPushBlock.AuthoredDetailMode, block[19]);
        Assert.Equal(-1298f, block[29]);
        state = state with { Material = material with { AuthoredDetail = false } };
        GBufferPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque);
        Assert.Equal(material.Metallic, block[29]);
    }

    /// <summary>Grass translates feet into patch space without borrowing the terrain or skinning modes.</summary>
    [Fact]
    public void GrassCarriesLocalContactInRotationColumns()
    {
        var trail = new GrassMotion(new(8, 3, 1), new(7, 3, 1), new(6, 2, 1), 0.75f);
        var material = new SurfaceMaterial(Roughness: 0.96f, Matte: true) { Grass = trail };
        var state = new GBufferDrawState(Matrix4f.Identity, Matrix3f.Identity, material, TerrainCameraOffset: new(6, 3, 2));
        Span<float> block = stackalloc float[GBufferPushBlock.Floats];
        GBufferPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque);
        Assert.Equal(new float[] { 2, 0, -1, -1.375f, 1, 0, -1, 0.75f, 0, -1, -1, 0 }, block[16..28].ToArray());
        Assert.Equal(0.96f, block[28]);
        Assert.Equal(GBufferPushBlock.GroundBakeMode, Mode(state, BlendMode.Modulate2X));
    }

    /// <summary>Two-sided leaf lighting must not apply to ordinary matte materials.</summary>
    [Fact]
    public void FoliageUsesItsOwnMode()
    {
        var state = new GBufferDrawState(Matrix4f.Identity, Matrix3f.Identity, SurfaceMaterial.Body);
        Assert.Equal(GBufferPushBlock.MatteMode, Mode(state, BlendMode.Opaque));
        var leaves = state with { Material = state.Material with { Foliage = true } };
        Assert.Equal(-1.25f, Mode(leaves, BlendMode.Opaque));
        Assert.Equal(GBufferPushBlock.GroundDetailMode, Mode(leaves with { GroundDetail = true }, BlendMode.Opaque));
        Assert.Equal(GBufferPushBlock.GroundBakeMode, Mode(leaves, BlendMode.Modulate2X));
    }

    /// <summary>An authored material is pushed as its own mode, and the ground's modes still win over it.</summary>
    [Fact]
    public void An_authored_material_is_its_own_mode_below_the_grounds()
    {
        SurfaceMaterial authored = SurfaceMaterial.Default with { AuthoredDetail = true };
        GBufferDrawState state = new(Matrix4f.Identity, Matrix3f.Identity, authored);

        Assert.Equal(GBufferPushBlock.AuthoredDetailMode, Mode(state, BlendMode.Opaque));
        Assert.Equal(GBufferPushBlock.GroundDetailMode, Mode(state with { GroundDetail = true }, BlendMode.Opaque));
        Assert.Equal(GBufferPushBlock.GroundBakeMode, Mode(state, BlendMode.Modulate2X));
    }

    [Fact]
    public void MappedLeavesRetainTransmissionAndUseAuthoredDetail()
    {
        var leaf = SurfaceMaterial.Default with { Foliage = true, Matte = true };
        var state = new GBufferDrawState(Matrix4f.Identity, Matrix3f.Identity, leaf);
        Assert.Equal(GBufferPushBlock.FoliageMode, Mode(state, BlendMode.Opaque));
        var mapped = state with { Material = leaf with { AuthoredDetail = true } };
        Assert.Equal(GBufferPushBlock.AuthoredFoliageMode, Mode(mapped, BlendMode.Opaque));
    }

    [Fact]
    public void AuthoredBodyKeepsMatteResponseAndUsesAuthoredNormals()
    {
        var body = new GBufferDrawState(Matrix4f.Identity, Matrix3f.Identity, SurfaceMaterial.Body);
        Assert.Equal(GBufferPushBlock.MatteMode, Mode(body, BlendMode.Opaque));
        var mapped = body with { Material = SurfaceMaterial.Body with { AuthoredDetail = true, NoHistory = true } };
        Assert.Equal(GBufferPushBlock.AuthoredMatteMode, Mode(mapped, BlendMode.Opaque));
        Assert.Equal(GBufferPushBlock.GroundDetailMode, Mode(mapped with { GroundDetail = true }, BlendMode.Opaque));
        Assert.Equal(GBufferPushBlock.GroundBakeMode, Mode(mapped, BlendMode.Modulate2X));
        var gun = mapped with { Material = SurfaceMaterial.Default with { AuthoredDetail = true } };
        Assert.Equal(GBufferPushBlock.AuthoredDetailMode, Mode(gun, BlendMode.Opaque));
    }

    [Fact]
    public void CardSamplesTheAuthoredMapOnlyForTheCurrentDraw()
    {
        Span<float> card = stackalloc float[CardPushBlock.Floats];
        var material = SurfaceMaterial.Default with { AuthoredDetail = true, Metallic = .17f };
        CardPushBlock.Write(card, Matrix4f.Identity, material);
        Assert.Equal(1f, card[19]);
        Assert.Equal(.17f, card[CardPushBlock.MaterialOffset + 1]);
        CardPushBlock.Write(card, Matrix4f.Identity, SurfaceMaterial.Default);
        Assert.Equal(0f, card[19]);
    }

    [Fact]
    public void PorousMaterialCorrectsVisibleAndBouncedColourTogether()
    {
        var material = SurfaceMaterial.Default with { PorousAlbedoScale = 0.45f };
        GBufferDrawState state = new(Matrix4f.Identity, Matrix3f.Identity, material);
        Span<float> card = stackalloc float[CardPushBlock.Floats];
        CardPushBlock.Write(card, Matrix4f.Identity, material);
        Assert.Equal(1f - card[CardPushBlock.MaterialOffset + 3], -3f - Mode(state, BlendMode.Opaque), 5);
        Assert.Equal(GBufferPushBlock.GroundDetailMode, Mode(state with { GroundDetail = true }, BlendMode.Opaque));
    }

    [Fact]
    public void OnlyTerrainPassesWriteTheGroundMarker()
    {
        GBufferDrawState state = new(Matrix4f.Identity, Matrix3f.Identity, default);
        Assert.True(Mode(state, BlendMode.Opaque) <= 0.5f);
        Assert.True(Mode(state with { Material = SurfaceMaterial.Body }, BlendMode.Opaque) <= 0.5f);
        foreach (float layer in new[] { 1f, 2f })
        {
            DetailFade ramp = new(1f, 0f, 1f, layer);
            Assert.Equal(layer, Mode(state with { DetailFade = ramp }, BlendMode.Opaque));
        }

        Assert.InRange(Mode(state with { GroundDetail = true }, BlendMode.Opaque), 0.51f, 3.5f);
        Assert.True(Mode(state, BlendMode.Modulate2X) > 3.5f);
        Assert.True(DebugView.TerrainDaylight.IsMask());
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void AuthoredTerrainKeepsMorphModeAndUsesTheUnusedRoughnessSlot(float mode)
    {
        var state = new GBufferDrawState(Matrix4f.Identity, Matrix3f.Identity, SurfaceMaterial.Default,
            DetailFade: new DetailFade(1f, 0f, 1f, mode));
        Span<float> block = stackalloc float[GBufferPushBlock.Floats];
        GBufferPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque);
        Assert.Equal(SurfaceMaterial.Default.Roughness, block[28]);
        var mapped = state with { Material = SurfaceMaterial.Default with { AuthoredDetail = true } };
        GBufferPushBlock.Write(block, mapped, Matrix4f.Identity, BlendMode.Opaque);
        Assert.Equal(mode, block[19]);
        Assert.Equal(-1f, block[28]);
        var blend = mapped with { Material = mapped.Material with { GroundOrigin = (-17.25f, 35.5f) } };
        GBufferPushBlock.Write(block, blend, Matrix4f.Identity, BlendMode.Opaque);
        Assert.Equal(mode, block[19]);
        Assert.Equal(-17.25f, block[24]);
        Assert.Equal(35.5f, block[25]);
        Assert.Equal(1f, block[26]);
        Assert.Equal(-2f, block[28]);
        Assert.Equal(MaterialCVars.GroundNormalStrength.Value, block[29]);
        var scanned = blend with { Material = blend.Material with { GroundRepeats = 92 } };
        GBufferPushBlock.Write(block, scanned, Matrix4f.Identity, BlendMode.Additive);
        Assert.Equal(mode, block[19]);
        Assert.Equal(-17.25f, block[24]);
        Assert.Equal(35.5f, block[25]);
        Assert.Equal(92f, block[26]);
        Assert.Equal(-2f, block[28]);
        Assert.Equal(MaterialCVars.GroundNormalStrength.Value, block[29]);
        GBufferPushBlock.Write(block, mapped, Matrix4f.Identity, BlendMode.Opaque);
        Assert.Equal(0f, block[24]);
        Assert.Equal(0f, block[25]);
        Assert.Equal(0f, block[26]);
        Assert.Equal(-1f, block[28]);
        Assert.Equal(mapped.Material.Metallic, block[29]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LampBoundsFollowEmissionWithAndWithoutAuthoredDetail(bool authored)
    {
        var fixture = SurfaceMaterial.Default with
        {
            AuthoredDetail = authored, Roughness = 0.6f, Metallic = 1f, EmissionBounds = (0xA6A64A, 0xE0E0FF),
        };
        var state = new GBufferDrawState(Matrix4f.Identity, Matrix3f.Identity, fixture);
        Span<float> block = stackalloc float[GBufferPushBlock.Floats];
        GBufferPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque);
        Assert.Equal(fixture.Roughness, block[28]);
        var on = state with { Material = fixture with { Emissive = 2f } };
        GBufferPushBlock.Write(block, on, Matrix4f.Identity, BlendMode.Opaque);
        Assert.Equal(-1f - 0xA6A64A, block[28]);
        Assert.Equal((float)0xE0E0FF, block[29]);
        Assert.Equal(2f, block[30]);
        Assert.Equal(authored ? GBufferPushBlock.AuthoredDetailMode : 0xFF99 / 131072f, block[19]);
        CardPushBlock.Write(block, Matrix4f.Identity, on.Material);
        Assert.Equal((float)0xA6A64A, block[16]);
        Assert.Equal((float)0xE0E0FF, block[17]);
        Assert.Equal(2f, block[30]);
        CardPushBlock.Write(block, Matrix4f.Identity, fixture);
        Assert.Equal(0f, block[16]);
        Assert.Equal(0f, block[17]);
        GBufferPushBlock.Write(block, on with { Material = on.Material with { EmissionBounds = default } },
            Matrix4f.Identity, BlendMode.Opaque);
        Assert.Equal(fixture.Roughness, block[28]);
        Assert.Equal(fixture.Metallic, block[29]);
    }

    private static float Mode(in GBufferDrawState state, BlendMode blend)
    {
        Span<float> block = stackalloc float[GBufferPushBlock.Floats];
        GBufferPushBlock.Write(block, state, Matrix4f.Identity, blend);
        return block[19];
    }
}
