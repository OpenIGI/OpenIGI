using Xunit;

namespace OpenIGI.Shaders.Tests;

/// <summary>
/// The forward mesh shader's two title-scoped compositing terms — the lightmap gain and the
/// fixed-function sun — and the cut-out threshold it shares with the passes that draw the same
/// geometry.
/// </summary>
/// <remarks>
/// <para>
/// Both terms ride slots of a push block that is exactly the 128 bytes Vulkan guarantees, and both
/// are read only by the draws they are meant for: a world draw's exposure slot is its lightmap gain,
/// and the first normal row carries its sun direction separately from fog. The rig keeps its exposure and its
/// key colour in the same places. What these check is the contract that keeps the two apart — the
/// gating on the marker and the terrain flag.
/// </para>
/// <para>
/// These came from <c>OpenIGI.Rendering.Vulkan.Tests</c> with the shader itself. The specialization
/// constants are now checked against the compiled module's reflection rather than against the text
/// that declares them, which is the stronger statement: a constant the shader declares but the
/// compiler drops would pass a text check and still be silently ignored at pipeline creation.
/// </para>
/// </remarks>
public sealed class Mesh3DShaderTests
{
    private static string Source => ShaderRepository.ReadSource("World/Mesh3D.slang");

    /// <summary>The sun's six colour channels arrive as constants at the ids the specialization writes.</summary>
    [Theory]
    [InlineData(6, "cSunAmbientRed")]
    [InlineData(7, "cSunAmbientGreen")]
    [InlineData(8, "cSunAmbientBlue")]
    [InlineData(9, "cSunRed")]
    [InlineData(10, "cSunGreen")]
    [InlineData(11, "cSunBlue")]
    public void The_sun_constants_survive_to_the_compiled_module(int id, string name)
    {
        ShaderReflection reflection = ShaderCatalog.GetReflection(ShaderModuleId.Mesh3D);

        ShaderSpecializationConstant constant = Assert.Single(
            reflection.SpecializationConstants,
            candidate => candidate.Name == name);
        Assert.Equal(id, constant.Id);
    }

    /// <summary>
    /// The cut-out threshold is the constant the device specializes, declared at id zero and
    /// defaulting to the half this port has always tested at.
    /// </summary>
    [Fact]
    public void The_cut_out_threshold_is_the_constant_at_id_zero()
    {
        ShaderReflection reflection = ShaderCatalog.GetReflection(ShaderModuleId.Mesh3D);

        ShaderSpecializationConstant constant = Assert.Single(
            reflection.SpecializationConstants,
            candidate => candidate.Name == "cAlphaReference");
        Assert.Equal(0, constant.Id);
        Assert.Contains("const float cAlphaReference = 0.5019608;", Source, StringComparison.Ordinal);
    }

    /// <summary>Whether a draw reflects a cube is a constant of a run of draws, not of one.</summary>
    [Fact]
    public void Reflectivity_is_the_constant_at_id_one()
    {
        ShaderReflection reflection = ShaderCatalog.GetReflection(ShaderModuleId.Mesh3D);

        ShaderSpecializationConstant constant = Assert.Single(
            reflection.SpecializationConstants,
            candidate => candidate.Name == "cReflective");
        Assert.Equal(1, constant.Id);
    }

    /// <summary>The push block is exactly the 128 bytes Vulkan guarantees, and no more.</summary>
    [Fact]
    public void The_push_block_is_the_guaranteed_128_bytes()
    {
        ShaderPushBlock push = Assert.IsType<ShaderPushBlock>(
            ShaderCatalog.GetReflection(ShaderModuleId.Mesh3D).PushBlock);

        Assert.Equal(128, push.Size);
    }

    /// <summary>The sun is gated on a world draw that is not terrain and has a direction.</summary>
    [Fact]
    public void The_sun_lights_world_draws_only()
    {
        Assert.Contains("float3 sunModel = push.normalKey0.xyz;", Source, StringComparison.Ordinal);
        Assert.Contains(
            "if (abs(push.markerExposure.x) > 0.5 && terrain < 0.5 && push.normalKey0.w >= 0.0 && dot(sunModel, sunModel) > 1e-8)",
            Source,
            StringComparison.Ordinal);
        Assert.Contains("output.color.rgb *= clamp(sunlight, 0.0, 1.0);", Source, StringComparison.Ordinal);
    }

    /// <summary>The lightmap is multiplied by the gain a world draw carries, and by one for the rig.</summary>
    [Fact]
    public void The_fragment_stage_applies_the_lightmap_gain()
    {
        Assert.Contains(
            "float lightmapGain = (abs(marker) > 0.5 && cLinearScene == 0) ? push.markerExposure.y : 1.0;",
            Source,
            StringComparison.Ordinal);
        Assert.Contains(
            "float3 base = SampledDisplay(diffuse.rgb) * lightmap * lightmapGain * input.color.rgb * input.fade * modelTint;",
            Source,
            StringComparison.Ordinal);
    }

    /// <summary>The fragment stage fogs towards the frame's own air, through the factor the vertex stage sent.</summary>
    /// <remarks>
    /// The mechanism this replaced is gone rather than half-present, which is the thing a reader of
    /// the shader would otherwise trip over: <c>cFogTarget</c> is absent because the target is push
    /// data now, not because it is unimplemented.
    /// </remarks>
    [Fact]
    public void The_fragment_stage_fogs_towards_the_frames_air()
    {
        Assert.Contains(
            "float3 shown = lerp(push.normalKey2.xyz * fogShare, base, input.fog);",
            Source,
            StringComparison.Ordinal);

        Assert.DoesNotContain("cFogTarget", Source, StringComparison.Ordinal);
        Assert.DoesNotContain("fogDepth", Source, StringComparison.Ordinal);
    }

    /// <summary>The unlit first-person rig is not fogged; the world and translucent draws are.</summary>
    /// <remarks>
    /// Marker 2 is an unlit first-person draw. World (1) and translucent (-1) remain fogged; the
    /// vertex stage's fog range excludes only that rig, while the dynamic first-person marker (0) was
    /// already excluded -- so a density of nought reaches the fragment stage and its fogged return
    /// leaves the rig as it is.
    /// </remarks>
    [Fact]
    public void The_unlit_first_person_marker_is_not_fogged()
    {
        Assert.Contains(
            "abs(push.markerExposure.x) > 0.5 && push.markerExposure.x < 1.5",
            Source,
            StringComparison.Ordinal);
    }

    /// <summary>The unlit rig is shaded as ordinary geometry, not by the studio key.</summary>
    /// <remarks>
    /// Every marker but the lit rig's zero leaves the fragment stage through the ordinary return. Two
    /// once fell through into the studio key with no key set, and the vanilla rig -- which is what a
    /// fresh install starts on -- was a black silhouette on both renderers.
    /// </remarks>
    [Fact]
    public void Only_the_lit_rig_reaches_the_studio_key()
    {
        Assert.Contains("if (abs(marker) > 0.5)", Source, StringComparison.Ordinal);
        Assert.DoesNotContain("abs(marker) > 0.5 && marker < 1.5", Source, StringComparison.Ordinal);
    }

    /// <summary>
    /// The mesh set reserves the detail texture's slots although this shader never samples it, so that
    /// every pipeline sharing the set agrees about its shape.
    /// </summary>
    [Fact]
    public void The_mesh_set_binds_image_and_sampler_apart()
    {
        ShaderReflection reflection = ShaderCatalog.GetReflection(ShaderModuleId.Mesh3D);

        Assert.Collection(
            reflection.Bindings,
            binding => AssertBinding(binding, "uDiffuse", 0, 0, ShaderBindingKind.Texture),
            binding => AssertBinding(binding, "uDiffuseSampler", 0, 1, ShaderBindingKind.Sampler),
            binding => AssertBinding(binding, "uLightmap", 0, 2, ShaderBindingKind.Texture),
            binding => AssertBinding(binding, "uLightmapSampler", 0, 3, ShaderBindingKind.Sampler),
            binding => AssertBinding(binding, "uDetail", 0, 4, ShaderBindingKind.Texture),
            binding => AssertBinding(binding, "uDetailSampler", 0, 5, ShaderBindingKind.Sampler),
            binding => AssertBinding(binding, "uEnvironment", 1, 0, ShaderBindingKind.Texture),
            binding => AssertBinding(binding, "uEnvironmentSampler", 1, 1, ShaderBindingKind.Sampler));
    }

    /// <summary>The per-instance marker may differ between fragments of a quad on WebGPU.</summary>
    [Fact]
    public void Mapped_rigs_take_derivatives_before_material_branches()
    {
        string shader = Source;
        string rig = shader[shader.IndexOf("float3 RigNormal(", StringComparison.Ordinal)..];
        rig = rig[..rig.IndexOf("#if OPENIGI_MESH_GUIDES", StringComparison.Ordinal)];
        Assert.Contains("uDetail.SampleGrad(", rig, StringComparison.Ordinal);
        Assert.DoesNotContain("ddx(", rig, StringComparison.Ordinal);
        Assert.DoesNotContain("ddy(", rig, StringComparison.Ordinal);

        string[] passes = shader.Split("fragmentMain(Varyings input)", StringSplitOptions.None);
        Assert.Equal(3, passes.Length);
        foreach (string pass in passes.Skip(1))
        {
            int gradients = pass.IndexOf("SurfaceGradients(", StringComparison.Ordinal);
            Assert.InRange(gradients, 0, pass.IndexOf("discard;", StringComparison.Ordinal) - 1);
        }
    }

    private static void AssertBinding(
        ShaderBinding binding,
        string name,
        int group,
        int slot,
        ShaderBindingKind kind)
    {
        Assert.Equal(name, binding.Name);
        Assert.Equal(group, binding.Group);
        Assert.Equal(slot, binding.Binding);
        Assert.Equal(kind, binding.Kind);
    }
}
