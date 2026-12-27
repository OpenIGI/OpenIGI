using OpenIGI.Core.Numerics;

namespace OpenIGI.Rendering.Mesh3D;

/// <summary>Everything a forward draw needs to know about the scene it is in.</summary>
/// <param name="Projection">The projection the frame is drawn with.</param>
/// <param name="Lighting">The scene's lighting, whose model decides how the rig is shaded.</param>
/// <param name="Fog">The frame's fog.</param>
/// <param name="FogTarget">Which target the fog colour is taken from.</param>
/// <param name="DetailFade">The terrain's level-of-detail slide: scale, offset, slope and mode.</param>
/// <param name="ModelAmbient">The level's flat model light, for a sub-mesh with no lightmap.</param>
/// <param name="VertexSun">The model-space direction towards the fixed-function sun.</param>
/// <param name="LightmapScale">What a baked lightmap's values are multiplied by.</param>
/// <param name="PoseBlend">How much of the previous pose is in the position drawn.</param>
/// <param name="Exposure">The exposure the resolve will apply, which the lit rig is divided by.</param>
/// <param name="LampLight">What the level's lamps put on the rig, in the same units as the sun.</param>
/// <param name="FirstPerson">Whether the draw is bracketed as first-person geometry.</param>
/// <param name="LinearScene">
/// Whether the draw lands in the scene's linear image rather than the frame: its shader then decodes what it
/// composited and divides it by <see cref="Exposure"/>, which the block carries in place of the lightmap
/// scale.
/// </param>
/// <param name="ObjectFogNear">The near view depth of the drawn object's sphere, in metres, for its linear fog.</param>
/// <param name="ObjectFogFar">Its far view depth; equal to the near for the frame's exponential fog.</param>
/// <param name="SunShare">
/// How much of the sun reaches the first-person rig, from nought in shade to one in the open; the lit rig's key is the sun
/// times this, so the hands and the gun go dark under a roof as the world around them does.
/// </param>
/// <param name="SkyShare">
/// How much of the open sky the first-person rig sees, from nought under a roof to one in the open. Out of the sun the rig is
/// lit by the sky it still sees, as the shaded ground around it is.
/// </param>
/// <param name="AuthoredDetail">Use the uploaded material channels on a lit rig subset.</param>
public readonly record struct ForwardDrawState(
    Matrix4f Projection,
    SceneLighting Lighting,
    SceneFog Fog,
    FogTarget FogTarget,
    DetailFade DetailFade,
    Vector3f ModelAmbient,
    Vector3f VertexSun,
    float LightmapScale,
    float PoseBlend,
    float Exposure,
    Vector3f LampLight,
    bool FirstPerson,
    bool LinearScene = false,
    float ObjectFogNear = 0f,
    float ObjectFogFar = 0f,
    float SunShare = 1f,
    float SkyShare = 1f,
    bool AuthoredDetail = false)
{
    /// <summary>Suppress hard reflections on mapped body materials without dropping their texture channels.</summary>
    public bool Matte { get; init; }
}

/// <summary>The terrain's level-of-detail slide.</summary>
/// <param name="Scale">How the ramp is scaled.</param>
/// <param name="Offset">Where it starts.</param>
/// <param name="Slope">How steeply it runs.</param>
/// <param name="Mode">Which slide is in force; zero is none.</param>
public readonly record struct DetailFade(float Scale, float Offset, float Slope, float Mode)
{
    /// <summary>Gets no slide at all, which is what everything but the terrain draws with.</summary>
    public static DetailFade None => default;

    /// <summary>Gets whether a slide is in force.</summary>
    public bool Active => Mode > 0f;
}

/// <summary>
/// The 128 bytes a forward mesh draw pushes, filled from the scene rather than from a device.
/// </summary>
/// <remarks>
/// <para>
/// Lifted out because it is the part of the 3D path most easily got wrong and least visible when it is:
/// every float of the block is spoken for, several slots carry different things depending on what the
/// draw is, and a slot written with the wrong one shades plausibly and incorrectly. As a function of a
/// state and a draw it can simply be checked.
/// </para>
/// <para>
/// The layout, slot by slot: the model-view-projection in the first sixteen; the marker and the
/// lightmap scale or inverse exposure; the pose blend; and the rig's ambient level. The last three rows
/// are read three different ways — as the terrain's fade ramp and camera
/// offset, as the model-to-view rotation with the key colour in the w's for the lit rig, or as a single
/// model-space sun plus the flat model light for an ordinary world draw — and the frame's fog rides in the
/// final row of the two that do not need it.
/// </para>
/// </remarks>
public static class ForwardPushBlock
{
    /// <summary>How many floats the block holds.</summary>
    public const int Floats = 32;

    /// <summary>
    /// The view-space direction the lit rig is keyed from when only the lamps light it: up, to the left and in front of the eye.
    /// View space has +Z running into the scene, so a negative Z points back toward the eye.
    /// </summary>
    public static readonly Vector3f StudioKey = Normalized(new Vector3f(-0.35f, 0.45f, -0.82f));

    /// <summary>
    /// What the open sky puts on the rig out of the sun, as a share of the sun's own brightness; the key's own tuning already
    /// covers the sky in the open. Matched by eye on Project I.G.I.'s first mission at dawn and early afternoon: at a tenth the
    /// knife in a building's shade reads as the shaded concrete beside it, where none left it near black and a fifth lit it
    /// almost as the sun does.
    /// </summary>
    public const float SkyFill = 0.1f;

    /// <summary>Fills the block for one draw.</summary>
    /// <param name="block">Room for <see cref="Floats"/> floats.</param>
    /// <param name="state">The scene the draw is in.</param>
    /// <param name="modelView">The draw's object-to-view transform.</param>
    /// <param name="blend">How the draw is blended.</param>
    /// <param name="hasLightmap">Whether the draw's sub-mesh carries a baked lightmap.</param>
    /// <exception cref="ArgumentException">The block is not <see cref="Floats"/> floats long.</exception>
    public static void Write(
        Span<float> block,
        in ForwardDrawState state,
        in Matrix4f modelView,
        BlendMode blend,
        bool hasLightmap)
    {
        if (block.Length != Floats)
        {
            throw new ArgumentException($"The forward push block is exactly {Floats} floats.", nameof(block));
        }

        block.Clear();

        // The forward pipelines take the combined model-view-projection; their shader applies the
        // clip-space correction.
        Matrix4f mvp = state.Projection * modelView;
        mvp.CopyColumnMajorTo(block[..16]);

        // What this draw is: the world, the rig, or something translucent -- and, for the rig, whether
        // there is a dynamic light to key it with. The studio key is a remaster light and the baked model
        // has none, which is what used to draw the vanilla rig as a black silhouette.
        block[16] = ForwardDrawMarker.For(blend, state.FirstPerson, state.Lighting.Model);

        bool litRig = ForwardDrawMarker.IsStudioRig(block[16]);
        if (litRig && state.AuthoredDetail)
        {
            block[16] = state.Matte ? ForwardDrawMarker.AuthoredMatteFirstPerson : ForwardDrawMarker.AuthoredFirstPerson;
        }

        // The lit rig's lighting is designed in display terms (the retail look), so it is divided by the
        // exposure the resolve will apply -- written raw, the eye adaptation of a dim interior multiplied
        // the arms into pure white. A world draw has no exposure to carry and puts the lightmap scale
        // there instead: the same scale the G-buffer path pushes in its material row, which this block
        // has no room for otherwise.
        //
        // Over the scene's linear image a world draw carries the inverse exposure as well, because its colour
        // is decoded there before it lands: the lightmap scale goes with it through the curve's own power,
        // which is what scaling the encoded colour comes to once decoded.
        float inverseExposure = 1f / MathF.Max(state.Exposure, 1e-3f);
        // The gun flame selects the texture alone, independent of the level's lightmap gain.
        float gain = blend == BlendMode.AddColourCutout ? 1f : state.LightmapScale;
        block[17] = litRig
            ? inverseExposure
            : state.LinearScene
                ? MathF.Pow(MathF.Max(gain, 0f), 2.2f) * inverseExposure
                : gain;

        block[18] = state.PoseBlend;

        // The rig's ambient level; ordinary world draws keep their complete sun in the first normal row.
        float lampFill = Luminance(state.LampLight);
        block[19] = litRig
            ? state.Lighting.AmbientColour.Length + lampFill + SkyLight(state)
            : 0f;

        if (state.DetailFade.Active && !litRig)
        {
            WriteTerrain(block, state, modelView, blend);
            return;
        }

        WriteRotation(block, state, modelView, blend, litRig, hasLightmap);
    }

    /// <summary>The terrain's rows: the fade ramp, and where the chunk's origin sits from the eye.</summary>
    /// <remarks>
    /// Terrain slides each vertex between levels of detail, and the slide is measured along the world
    /// axes from the eye, so the vertex stage needs the ramp and the offset. A chunk is drawn unrotated,
    /// so the model-view's rotation is the view's own and its transpose undoes it: the offset is that
    /// transpose applied to the model-view's translation. The rows this takes carry the rotation and the
    /// key colour for the lit rig, and a chunk is never the rig — the first row's w, zero for every
    /// other draw, is what says so.
    /// </remarks>
    private static void WriteTerrain(
        Span<float> block,
        in ForwardDrawState state,
        in Matrix4f modelView,
        BlendMode blend)
    {
        block[20] = state.DetailFade.Scale;
        block[21] = state.DetailFade.Offset;
        block[22] = state.DetailFade.Slope;
        block[23] = state.DetailFade.Mode;

        block[24] = (modelView.M11 * modelView.M14) + (modelView.M21 * modelView.M24) + (modelView.M31 * modelView.M34);
        block[25] = (modelView.M12 * modelView.M14) + (modelView.M22 * modelView.M24) + (modelView.M32 * modelView.M34);
        block[26] = (modelView.M13 * modelView.M14) + (modelView.M23 * modelView.M24) + (modelView.M33 * modelView.M34);
        block[27] = 0f;

        WriteFog(block, state, blend);
    }

    /// <summary>The rotation rows, each w carrying a channel of the key colour or something else.</summary>
    /// <remarks>
    /// The key is read by the lit rig alone, so every other draw leaves the first w at zero: that is the
    /// terrain flag the vertex stage reads, and a sun tint there would morph the world. A negative
    /// value marks material-weighted fog instead; it does not activate that morph. The other two
    /// w's are a world draw's remaining components of the direction towards the fixed-function sun.
    /// </remarks>
    private static void WriteRotation(
        Span<float> block,
        in ForwardDrawState state,
        in Matrix4f modelView,
        BlendMode blend,
        bool litRig,
        bool hasLightmap)
    {
        // Ordinary world geometry does not use the rig's normal transform. Keep all three sun
        // components here: the last row's w is fog density and cannot also hold the sun's z.
        block[20] = litRig ? modelView.M11 : state.VertexSun.X;
        block[21] = litRig ? modelView.M12 : state.VertexSun.Y;
        block[22] = litRig ? modelView.M13 : state.VertexSun.Z;
        block[23] = litRig ? 0f
            : state.FogTarget == FogTarget.MaterialWeightedHalfScene ? -1f : 0f;

        if (litRig)
        {
            Vector3f sun = state.Lighting.SunColour * Math.Clamp(state.SunShare, 0f, 1f);
            block[23] = sun.X + state.LampLight.X;
            block[24] = modelView.M21;
            block[25] = modelView.M22;
            block[26] = modelView.M23;
            block[27] = sun.Y + state.LampLight.Y;

            // The third rotation row is the cross of the first two, so the vertex stage rebuilds it and the row carries the
            // key's direction instead. A mirrored model-view turns the cross the other way: the direction is written twice as
            // long to say so.
            Vector3f key = KeyDirection(state.Lighting.SunDirection, Luminance(sun), Luminance(state.LampLight));
            float handed = Determinant(modelView) < 0f ? 2f : 1f;
            block[28] = key.X * handed;
            block[29] = key.Y * handed;
            block[30] = key.Z * handed;
            block[31] = sun.Z + state.LampLight.Z;
            return;
        }

        // The second normal row carries the level's flat model light instead. A sub-mesh with a lightmap
        // does not take it -- the original draws that one with Direct3D lighting off and the lightmap in
        // the second stage, and this one with lighting on and the ambient as its only term (sub_49F1C0).
        // White is the identity either way, so the shader multiplies unconditionally and nothing
        // branches.
        // Nor does one the fixed-function sun lights: Direct3D's vertex lighting already summed the ambient with the
        // sun's diffuse, and the flat light is only what a model is lit by when there is no sun to light it.
        bool sunLit = Vector3f.Dot(state.VertexSun, state.VertexSun) > 1e-8f;
        Vector3f tint = hasLightmap || sunLit ? Vector3f.One : state.ModelAmbient;
        block[24] = tint.X;
        block[25] = tint.Y;
        block[26] = tint.Z;
        block[27] = 0f;

        // The third row and the key's blue are read by the lit rig and by nothing else -- every other
        // draw returns out of the fragment stage before it touches either -- so this is where the
        // frame's fog rides in. The rig itself is never fogged, which is the original's arrangement too:
        // it is drawn a hand's length from the eye, where the exponential has not begun.
        WriteFog(block, state, blend);
        WriteObjectFog(block, state);
    }

    /// <summary>Writes the frame's fog into the last row of the block.</summary>
    /// <remarks>
    /// The colour follows the blend the way <c>sub_5144E0</c> sets <c>FOGCOLOR</c> per blend mode: an
    /// additive pass fogs to black, so that a surface drawn as several passes is fogged once and not
    /// once per pass. The density is per metre of view depth, and zero means the vertex stage leaves the
    /// draw alone.
    /// </remarks>
    private static void WriteFog(Span<float> block, in ForwardDrawState state, BlendMode blend)
    {
        Vector3f colour = state.Fog.ColourFor(blend, state.FogTarget);

        block[28] = colour.X;
        block[29] = colour.Y;
        block[30] = colour.Z;
        // Project I.G.I.'s added face groups -- the FireBall's among them -- are drawn with fog off (set_alpha_states, 0x49EC70),
        // so they keep their whole colour however far off they burn.
        block[31] = blend is BlendMode.AddColour or BlendMode.AddColourCutout ? 0f : state.Fog.DensityPerMetre;
    }

    /// <summary>Turns the frame's exponential fog into the straight line an object is fogged along, where the draw names one.</summary>
    /// <remarks>
    /// <c>Fog_SetRange</c> (<c>0x49B2D0</c>) and I.G.I. 2's <c>Direct3DRender_SetFogParameters</c> set linear fog from the object's
    /// sphere: the line through the exponential's values at its near and far depths. The value at the eye goes in the second row's
    /// w, which an ordinary world draw leaves at nought, and the fall per metre in the density's place.
    /// </remarks>
    private static void WriteObjectFog(Span<float> block, in ForwardDrawState state)
    {
        float density = block[31];
        float near = state.ObjectFogNear, far = state.ObjectFogFar;
        if (!(density > 0f) || !(far > near))
        {
            return;
        }

        float atNear = MathF.Exp(-density * near), atFar = MathF.Exp(-density * far);
        float fall = (atNear - atFar) / (far - near);
        if (!(fall > 0f))
        {
            return;
        }

        block[27] = atNear + (fall * near);
        block[31] = fall;
    }

    /// <summary>How bright a light is, by the same weights the rest of the renderer meters with.</summary>
    private static float Luminance(Vector3f colour) =>
        (colour.X * 0.212639f) + (colour.Y * 0.715169f) + (colour.Z * 0.072192f);

    /// <summary>
    /// The view-space direction the lit rig's key comes from: the sun's where the sun is what lights it, turning towards
    /// <see cref="StudioKey"/> as the lamps around the eye outweigh it.
    /// </summary>
    /// <param name="sunDirection">The view-space direction towards the sun.</param>
    /// <param name="sun">How bright the sun on the rig is.</param>
    /// <param name="lamps">How bright the lamps on the rig are.</param>
    /// <returns>A unit direction.</returns>
    public static Vector3f KeyDirection(Vector3f sunDirection, float sun, float lamps)
    {
        float total = sun + lamps;
        float share = total > 1e-6f ? sun / total : 0f;
        Vector3f toward = Normalized(sunDirection);
        Vector3f blended = (StudioKey * (1f - share)) + (toward * share);
        return Vector3f.Dot(blended, blended) > 1e-8f ? Normalized(blended) : StudioKey;
    }

    /// <summary>What the sky the rig sees puts on it where the sun does not: nothing in the open, nothing under a roof.</summary>
    /// <param name="state">The scene the draw is in.</param>
    /// <returns>A grey level, in the units of the ambient.</returns>
    public static float SkyLight(in ForwardDrawState state) =>
        SkyFill * Luminance(state.Lighting.SunColour)
        * Math.Clamp(state.SkyShare, 0f, 1f) * (1f - Math.Clamp(state.SunShare, 0f, 1f));

    /// <summary>The forward rig cannot sample the baked lightmaps that light a fully enclosed level.</summary>
    public static Vector3f EnvironmentKey(in SceneLighting lighting, Vector3f sky, float skyShare, float exposure) =>
        // The level specifies a diffuse multiplier. The key expects irradiance,
        // as in SkyKey. Its strength stays fixed when the eye adapts.
        lighting.Skyless ? lighting.SkyColour * MathF.PI : SkyKey(sky, skyShare, exposure, lighting.SunColour);

    /// <summary>Diffuse skylight for a first-person rig when direct light is too weak to supply its fill.</summary>
    public static Vector3f SkyKey(Vector3f irradiance, float skyShare, float exposure, Vector3f sunColour)
    {
        // The rig cancels exposure, but the sky is in scene units. Carry the eye's adaptation
        // into this term only. Fade it out as the daylight key takes over.
        float dim = Math.Clamp(1f - Luminance(sunColour), 0f, 1f);
        // The packed sky already includes the Lambertian 1/pi. The key input expects irradiance.
        float scale = Math.Min(MathF.PI * exposure, 0.35f / Math.Max(Luminance(irradiance), 1e-5f));
        return irradiance * (scale * dim * Math.Clamp(skyShare, 0f, 1f));
    }

    private static Vector3f Normalized(Vector3f v)
    {
        float length = MathF.Sqrt(Vector3f.Dot(v, v));
        return length > 1e-6f ? v * (1f / length) : new Vector3f(0f, 0f, 1f);
    }

    private static float Determinant(in Matrix4f m) =>
        (m.M11 * ((m.M22 * m.M33) - (m.M23 * m.M32)))
        - (m.M12 * ((m.M21 * m.M33) - (m.M23 * m.M31)))
        + (m.M13 * ((m.M21 * m.M32) - (m.M22 * m.M31)));
}
