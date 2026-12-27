using OpenIGI.Core.Numerics;
using OpenIGI.Rendering.Mesh3D;
using Xunit;

namespace OpenIGI.Rendering.Tests;

/// <summary>
/// That every slot of the forward push block carries what it is supposed to.
/// </summary>
/// <remarks>
/// The block is 128 bytes with nothing spare and several slots that mean different things depending on
/// what the draw is. A slot written with the wrong one shades plausibly and incorrectly, which is the
/// worst kind of defect to have in a renderer: nothing fails, the picture is merely wrong somewhere.
/// </remarks>
public sealed class ForwardPushBlockTests
{
    [Theory]
    [InlineData(true, false, 1f)]
    [InlineData(false, false, 1f)]
    [InlineData(true, true, 0.5f)]
    public void GunFlamesKeepTheAlphaTestAndIgnoreTheLevelLightmapGain(bool firstPerson, bool linear, float gain)
    {
        Span<float> push = stackalloc float[ForwardPushBlock.Floats];
        ForwardDrawState state = World with { FirstPerson = firstPerson, LinearScene = linear, Exposure = 2f, LightmapScale = 3f };
        ForwardPushBlock.Write(push, state, Matrix4f.Identity, BlendMode.AddColourCutout, hasLightmap: false);
        Assert.Equal(-2f, push[16]);
        Assert.Equal(gain, push[17]);
    }

    [Fact]
    public void EnclosedLevelLightsTheRigWithoutSunSkyOrNearbyLamps()
    {
        Vector3f ambient = new(0.2f, 0.22f, 0.2325f);
        SceneLighting room = Rig.Lighting with
        {
            Skyless = true,
            SkyColour = ambient,
            SunColour = Vector3f.Zero,
            AmbientColour = Vector3f.Zero,
        };
        Vector3f key = ForwardPushBlock.EnvironmentKey(room, Vector3f.Zero, 0f, 12f);
        Assert.Equal(ambient * MathF.PI, key);
        Assert.Equal(key, ForwardPushBlock.EnvironmentKey(room, Vector3f.One, 1f, 1f));
        Assert.Equal(Vector3f.Zero, ForwardPushBlock.EnvironmentKey(room with { Skyless = false }, Vector3f.Zero, 0f, 12f));

        Span<float> push = stackalloc float[ForwardPushBlock.Floats];
        ForwardDrawState state = Rig with { Lighting = room, LampLight = key, SkyShare = 0f, SunShare = 0f };
        ForwardPushBlock.Write(push, state, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);
        Assert.InRange(push[19], key.X, key.Z);
        Assert.Equal(key, new Vector3f(push[23], push[27], push[31]));
    }

    [Fact]
    public void The_rig_sees_diffuse_sky_without_direct_moonlight()
    {
        Vector3f sky = new(0.0125f, 0.01275f, 0.0132f);
        Vector3f moon = new(0.039f, 0.047f, 0.063f);
        Vector3f fill = ForwardPushBlock.SkyKey(sky, 1f, 6.3f, moon);
        Assert.True(fill.X > 0f && fill.Z > fill.X);
        Assert.Equal(fill * 0.5f, ForwardPushBlock.SkyKey(sky, 0.5f, 6.3f, moon));
        Assert.Equal(Vector3f.Zero, ForwardPushBlock.SkyKey(sky, 0f, 6.3f, moon));
        Assert.Equal(Vector3f.Zero, ForwardPushBlock.SkyKey(sky, 1f, 6.3f, Vector3f.One * 2f));
        Assert.Equal(Vector3f.Zero, ForwardPushBlock.SkyKey(Vector3f.Zero, 1f, 6.3f, moon));
    }

    /// <summary>Turning the model must preserve the complete sun direction independently of distance fog.</summary>
    [Theory]
    [InlineData(1f, 0f, 0f)]
    [InlineData(0f, 1f, 0f)]
    [InlineData(0f, 0f, 1f)]
    [InlineData(-0.6f, 0f, 0.8f)]
    public void World_sun_direction_does_not_alias_the_fog_density(float x, float y, float z)
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        ForwardDrawState state = World with
        {
            VertexSun = new Vector3f(x, y, z),
            Fog = new SceneFog(new Vector3f(0.2f, 0.3f, 0.4f), 0.002f),
        };
        ForwardPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);
        Assert.Equal(new[] { x, y, z }, block[20..23].ToArray());
        Assert.Equal(0.002f, block[31]);
        Assert.Equal([0.2f, 0.3f, 0.4f], block[28..31].ToArray());
    }

    /// <summary>Material fog is explicitly weighted without activating the IGI1 terrain morph or the rig light.</summary>
    [Theory]
    [InlineData(BlendMode.Opaque)]
    [InlineData(BlendMode.Additive)]
    public void Material_fog_preserves_the_weight_after_fogging(BlendMode blend)
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        SceneFog fog = new(new Vector3f(0.2f, 0.4f, 0.6f), 0.001f);
        ForwardPushBlock.Write(block, World with { Fog = fog, FogTarget = FogTarget.MaterialWeightedHalfScene },
            Matrix4f.Identity, blend, hasLightmap: true);
        Assert.Equal(-1f, block[23]);
        Assert.Equal(fog.Colour.X * SceneFog.HalfTarget, block[28]);
        Assert.Equal(fog.Colour.Y * SceneFog.HalfTarget, block[29]);
        Assert.Equal(fog.Colour.Z * SceneFog.HalfTarget, block[30]);
        Assert.Equal(fog.DensityPerMetre, block[31]);
    }

    /// <summary>Project I.G.I.'s added face groups are drawn with fog off (0x49EC70); an alpha-weighted add still fogs to black.</summary>
    [Theory]
    [InlineData(BlendMode.AddColour, 0f)]
    [InlineData(BlendMode.AddColourCutout, 0f)]
    [InlineData(BlendMode.Additive, 0.002f)]
    public void Project_IGIs_added_face_groups_are_not_fogged(BlendMode blend, float density)
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        ForwardPushBlock.Write(block, World with { Fog = new SceneFog(new Vector3f(0.2f, 0.3f, 0.4f), 0.002f) }, Matrix4f.Identity, blend, hasLightmap: false);
        Assert.Equal(density, block[31]);
    }

    /// <summary>
    /// An object's linear fog (Fog_SetRange, 0x49B2D0) is the line through the exponential's values at its sphere's near and far
    /// depths: the value at the eye in the second row's w, the fall per metre where the density was.
    /// </summary>
    [Fact]
    public void An_objects_fog_is_the_line_through_the_exponential_at_its_spheres_ends()
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        const float density = 0.01f, near = 40f, far = 60f;
        ForwardPushBlock.Write(
            block,
            World with { Fog = new SceneFog(new Vector3f(0.2f, 0.3f, 0.4f), density), ObjectFogNear = near, ObjectFogFar = far },
            Matrix4f.Identity,
            BlendMode.Opaque,
            hasLightmap: false);

        float atNear = MathF.Exp(-density * near), atFar = MathF.Exp(-density * far);
        Assert.Equal(atNear, block[27] - (block[31] * near), 5);
        Assert.Equal(atFar, block[27] - (block[31] * far), 5);

        // Without a sphere the draw keeps the exponential.
        ForwardPushBlock.Write(block, World with { Fog = new SceneFog(default, density) }, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);
        Assert.Equal(0f, block[27]);
        Assert.Equal(density, block[31]);
    }

    [Fact]
    public void The_first_sixteen_slots_are_the_model_view_projection()
    {
        Matrix4f modelView = Matrix4f.CreateTranslation(1f, 2f, 3f);
        ForwardDrawState state = World with { Projection = Matrix4f.Identity };

        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        ForwardPushBlock.Write(block, state, modelView, BlendMode.Opaque, hasLightmap: false);

        Span<float> expected = stackalloc float[16];
        modelView.CopyColumnMajorTo(expected);

        Assert.Equal(expected.ToArray(), block[..16].ToArray());
    }

    [Fact]
    public void A_world_draw_is_marked_as_the_world_and_carries_the_lightmap_scale()
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        ForwardPushBlock.Write(
            block,
            World with { LightmapScale = 2f },
            Matrix4f.Identity,
            BlendMode.Opaque,
            hasLightmap: true);

        Assert.Equal(ForwardDrawMarker.World, block[16]);
        Assert.Equal(2f, block[17]);
    }

    [Fact]
    public void Anything_blended_is_marked_translucent_whatever_it_is()
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];

        ForwardPushBlock.Write(block, World, Matrix4f.Identity, BlendMode.Additive, hasLightmap: false);
        Assert.Equal(ForwardDrawMarker.Translucent, block[16]);

        ForwardPushBlock.Write(
            block,
            World with { FirstPerson = true },
            Matrix4f.Identity,
            BlendMode.AlphaBlend,
            hasLightmap: false);

        Assert.Equal(ForwardDrawMarker.Translucent, block[16]);
    }

    [Fact]
    public void The_lit_rig_carries_the_inverse_exposure_rather_than_the_lightmap_scale()
    {
        // Written raw, the eye adaptation of a dim interior multiplies the arms into pure white.
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];

        ForwardPushBlock.Write(
            block,
            Rig with { Exposure = 4f, LightmapScale = 2f },
            Matrix4f.Identity,
            BlendMode.Opaque,
            hasLightmap: false);

        Assert.Equal(ForwardDrawMarker.LitFirstPerson, block[16]);
        Assert.Equal(0.25f, block[17]);
    }

    [Fact]
    public void An_exposure_of_nothing_does_not_divide_by_nothing()
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];

        ForwardPushBlock.Write(
            block,
            Rig with { Exposure = 0f },
            Matrix4f.Identity,
            BlendMode.Opaque,
            hasLightmap: false);

        Assert.True(float.IsFinite(block[17]));
    }

    [Fact]
    public void The_rig_takes_the_key_colour_and_the_lamps_standing_around_it()
    {
        // Without the lamps the arms are lit by the sun and nothing else: at noon that is right, and at
        // night it is a black key over a nearly black ambient, so the weapon stays a silhouette while
        // the player walks under a lit fitting.
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];

        ForwardDrawState state = Rig with { LampLight = new Vector3f(0.1f, 0.2f, 0.3f) };

        ForwardPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);

        Assert.Equal(state.Lighting.SunColour.X + 0.1f, block[23], 5);
        Assert.Equal(state.Lighting.SunColour.Y + 0.2f, block[27], 5);
        Assert.Equal(state.Lighting.SunColour.Z + 0.3f, block[31], 5);
    }

    [Fact]
    public void The_rig_in_shade_keeps_its_lamps_but_loses_the_sun()
    {
        // Issue #73: under a roof the gun was lit as if it stood in the open.
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        ForwardDrawState state = Rig with { LampLight = new Vector3f(0.1f, 0.2f, 0.3f), SunShare = 0f };

        ForwardPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);

        Assert.Equal(0.1f, block[23], 5);
        Assert.Equal(0.2f, block[27], 5);
        Assert.Equal(0.3f, block[31], 5);
    }

    [Fact]
    public void The_rig_is_keyed_from_the_sun_as_the_view_turns()
    {
        // Issue #73: the key was fixed to the camera, so turning never moved the light across the gun.
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        Vector3f sun = new(0.6f, 0.8f, 0f);
        ForwardDrawState state = Rig with { Lighting = Rig.Lighting with { SunDirection = sun } };

        ForwardPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);

        Assert.Equal(sun.X, block[28], 5);
        Assert.Equal(sun.Y, block[29], 5);
        Assert.Equal(sun.Z, block[30], 5);
    }

    [Fact]
    public void Lamps_alone_key_the_rig_from_the_studio_direction()
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        ForwardDrawState state = Rig with { LampLight = new Vector3f(0.5f, 0.5f, 0.5f), SunShare = 0f };

        ForwardPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);

        Assert.Equal(ForwardPushBlock.StudioKey.X, block[28], 5);
        Assert.Equal(ForwardPushBlock.StudioKey.Y, block[29], 5);
        Assert.Equal(ForwardPushBlock.StudioKey.Z, block[30], 5);
    }

    [Fact]
    public void The_sky_lights_the_rig_in_shade_and_not_under_a_roof()
    {
        // Out of the sun the rig keeps the sky it sees; in the sun the key covers it, and under a roof there is none.
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];

        ForwardPushBlock.Write(block, Rig with { SunShare = 1f, SkyShare = 1f }, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);
        float inSun = block[19];
        ForwardPushBlock.Write(block, Rig with { SunShare = 0f, SkyShare = 1f }, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);
        float inShade = block[19];
        ForwardPushBlock.Write(block, Rig with { SunShare = 0f, SkyShare = 0f }, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);
        float underRoof = block[19];

        Assert.Equal(inSun, underRoof, 5);
        Assert.True(inShade > inSun);
        Assert.Equal(ForwardPushBlock.SkyFill * (0.212639f + (0.9f * 0.715169f) + (0.8f * 0.072192f)), inShade - inSun, 4);
    }

    [Fact]
    public void A_mirrored_rig_says_so_in_the_length_of_its_key()
    {
        // The vertex stage rebuilds the third rotation row from the first two; a mirror turns that cross the other way.
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        Matrix4f mirrored = new(1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, -1f, 0f, 0f, 0f, 0f, 1f);

        ForwardPushBlock.Write(block, Rig, mirrored, BlendMode.Opaque, hasLightmap: false);
        Vector3f written = new(block[28], block[29], block[30]);

        Assert.Equal(2f, MathF.Sqrt(Vector3f.Dot(written, written)), 4);
    }

    [Fact]
    public void A_world_draw_leaves_the_key_slot_at_zero()
    {
        // That slot is the terrain flag the vertex stage reads; a sun tint there would morph the world.
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];

        ForwardPushBlock.Write(block, World, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);

        Assert.Equal(0f, block[23]);
    }

    [Fact]
    public void A_sub_mesh_with_a_lightmap_does_not_also_take_the_flat_model_light()
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];
        ForwardDrawState state = World with { ModelAmbient = new Vector3f(0.5f, 0.6f, 0.7f) };

        ForwardPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: true);
        Assert.Equal([1f, 1f, 1f], block[24..27].ToArray());

        ForwardPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);
        Assert.Equal([0.5f, 0.6f, 0.7f], block[24..27].ToArray());
    }

    [Fact]
    public void Terrain_takes_the_fade_ramp_and_the_offset_from_the_eye()
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];

        ForwardDrawState state = World with { DetailFade = new DetailFade(2f, 3f, 4f, 1f) };
        Matrix4f modelView = Matrix4f.CreateTranslation(10f, 20f, 30f);

        ForwardPushBlock.Write(block, state, modelView, BlendMode.Opaque, hasLightmap: false);

        Assert.Equal([2f, 3f, 4f, 1f], block[20..24].ToArray());
        Assert.Equal([10f, 20f, 30f], block[24..27].ToArray());
    }

    [Fact]
    public void The_rig_is_never_drawn_with_the_terrain_slide_even_when_one_is_set()
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];

        ForwardDrawState state = Rig with { DetailFade = new DetailFade(2f, 3f, 4f, 1f) };

        ForwardPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);

        // The rotation rows, not the ramp: an identity model-view leaves the first at one.
        Assert.Equal(1f, block[20]);
    }

    [Fact]
    public void The_fog_rides_in_the_last_row_of_every_draw_that_is_not_the_lit_rig()
    {
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];

        SceneFog fog = new(new Vector3f(0.4f, 0.5f, 0.6f), 0.002f);
        ForwardDrawState state = World with { Fog = fog };

        ForwardPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);

        Assert.Equal([0.4f, 0.5f, 0.6f], block[28..31].ToArray());
        Assert.Equal(0.002f, block[31]);
    }

    [Fact]
    public void An_additive_pass_fogs_to_black_so_a_surface_is_fogged_once()
    {
        // sub_5144E0 sets FOGCOLOR per blend mode: a surface drawn as several passes must be fogged
        // once, not once per pass.
        Span<float> block = stackalloc float[ForwardPushBlock.Floats];

        ForwardDrawState state = World with { Fog = new SceneFog(new Vector3f(0.4f, 0.5f, 0.6f), 0.002f) };

        ForwardPushBlock.Write(block, state, Matrix4f.Identity, BlendMode.Additive, hasLightmap: false);

        Assert.Equal([0f, 0f, 0f], block[28..31].ToArray());
    }

    [Fact]
    public void A_block_of_the_wrong_length_is_refused()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            float[] block = new float[16];
            ForwardPushBlock.Write(block, World, Matrix4f.Identity, BlendMode.Opaque, hasLightmap: false);
        });
    }

    [Fact]
    public void OnlyLitOpaqueRigSubsetsCanOptIntoAuthoredDetail()
    {
        Span<float> push = stackalloc float[ForwardPushBlock.Floats];
        var mapped = Rig with { AuthoredDetail = true };
        ForwardPushBlock.Write(push, mapped, Matrix4f.Identity, BlendMode.Opaque, false);
        Assert.Equal(ForwardDrawMarker.AuthoredFirstPerson, push[16]);
        Assert.True(ForwardDrawMarker.IsStudioRig(push[16]));
        Assert.Equal(0f, ForwardDrawMarker.AlphaFor(push[16]));

        ForwardPushBlock.Write(push, mapped with { Matte = true }, Matrix4f.Identity, BlendMode.Opaque, false);
        Assert.Equal(ForwardDrawMarker.AuthoredMatteFirstPerson, push[16]);
        Assert.True(ForwardDrawMarker.IsStudioRig(push[16]));
        Assert.Equal(0f, ForwardDrawMarker.AlphaFor(push[16]));

        ForwardPushBlock.Write(push, Rig, Matrix4f.Identity, BlendMode.Opaque, false);
        Assert.Equal(ForwardDrawMarker.LitFirstPerson, push[16]);
        ForwardPushBlock.Write(push, mapped with { Lighting = SceneLighting.Baked }, Matrix4f.Identity, BlendMode.Opaque, false);
        Assert.Equal(ForwardDrawMarker.UnlitFirstPerson, push[16]);
        ForwardPushBlock.Write(push, mapped with { FirstPerson = false }, Matrix4f.Identity, BlendMode.Opaque, false);
        Assert.Equal(ForwardDrawMarker.World, push[16]);
        ForwardPushBlock.Write(push, mapped, Matrix4f.Identity, BlendMode.Additive, false);
        Assert.Equal(ForwardDrawMarker.Translucent, push[16]);
    }

    private static ForwardDrawState World => new(
        Matrix4f.Identity,
        SceneLighting.Baked,
        SceneFog.None,
        FogTarget.Scene,
        DetailFade.None,
        Vector3f.One,
        Vector3f.Zero,
        LightmapScale: 1f,
        PoseBlend: 0f,
        Exposure: 1f,
        LampLight: Vector3f.Zero,
        FirstPerson: false);

    private static ForwardDrawState Rig => World with
    {
        Lighting = SceneLighting.Baked with
        {
            Model = LightingModel.Dynamic,
            SunColour = new Vector3f(1f, 0.9f, 0.8f),
        },
        FirstPerson = true,
    };
}
