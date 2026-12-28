// The world pipeline's shader: a mesh to clip space, shaded as diffuse x lightmap x colour --
// the original's direct-path look.
//
// This matches the OpenGL backend's forward mesh shader for the vanilla case: the diffuse
// texture, modulated by a baked lightmap and the vertex colour, with a hard alpha cut-out for
// foliage and fencing. Models with no lightmap bind an opaque white texture so the multiply is
// the identity and there is no branch. The sun-lit view-model path is layered on in the fragment
// stage, and the terrain's level-of-detail morph in the vertex stage; both ride the rows of the
// push block that the other has no use for.
//
// The projection the engine supplies is an OpenGL one -- clip space with Y up and Z in [-1, 1] --
// so the vertex stage corrects it to Vulkan's: Y is flipped and Z is remapped to [0, 1] in clip
// space. Doing it here rather than in the matrix keeps the CPU side using the engine's own
// matrices unchanged; the winding reversal the Y flip causes is compensated by the pipeline's
// clockwise front face.

#include "../Common/PushConstants.slang"
#include "../Common/ClipSpace.slang"
#include "../Common/CotangentFrame.slang"
#include "../Common/SampledColour.slang"
#include "../Common/TerrainWeight.slang"

// The guide form (World/RigGuides.slang): the same draw, writing what the surface is made of rather than
// how it is lit, for the first-person rig that the G-buffer never sees.
#ifndef OPENIGI_MESH_GUIDES
#define OPENIGI_MESH_GUIDES 0
#endif

// The combined model-view-projection, column-major and in the engine's OpenGL convention,
// and the lit-view-model block. Exactly the guaranteed 128 bytes.
struct MeshPush
{
    float4x4 modelViewProjection;

    // x: what this draw should leave in the lit target's alpha, so that a pass reading the
    //    lit colour back can tell world geometry from geometry that only exists in front of
    //    the eye. Negative means "leave the shaded alpha alone", which is what a translucent
    //    draw needs because its alpha is the blend's own source. Zero, 0.25 and 0.375 mark the first-person rig
    //    lit by the key below; TWO is that same rig shaded as ordinary geometry.
    // y: one over the exposure the resolve will apply.
    // z: how much of the previous pose is in the position drawn.
    // w: for the rig, the ambient level under the key light; zero for ordinary world draws.
    float4 markerExposure;

    // The model-to-view rotation, row by row; each w carries one channel of the key colour for
    // the rig. Ordinary world draws carry their complete model-space sun in normalKey0.xyz,
    // and normalKey0.w is the terrain flag. For terrain the first row is the level-of-detail ramp and the
    // second row's xyz is the chunk's origin relative to the eye. The third row is the frame's
    // distance fog for every draw but the lit rig.
    float4 normalKey0;
    float4 normalKey1;
    float4 normalKey2;
};

// Per instance: see PushConstants.slang and Mesh3DPipelineCache's layout, which must agree.
#if OPENIGI_TERRAIN_ARENA && !OPENIGI_INSTANCED_PUSH
// The arena's vertex stage puts each chunk's own rows into the block, so where the block is a real push
// constant it reads a copy it can write.
[[vk::push_constant]] ConstantBuffer<MeshPush> pushBlock;
static MeshPush push;
#else
OPENIGI_INSTANCED_PUSH_CONSTANT(MeshPush, push);
#endif

#if OPENIGI_TERRAIN_ARENA
// The terrain drawn many chunks to a draw (TerrainArena.slang): a draw covers every chunk in the arena
// that wears its texture in its pass, and each vertex finds its own chunk's rows of the block here. The
// rows are the ones a draw of that chunk alone would have pushed -- its model-view-projection, its ramp
// and where it sits from the eye -- written by the same code, so the arithmetic below is the same to the
// bit. A chunk this frame does not draw has no record and its triangles are put outside the view.
static const uint NoTerrainChunk = 0xFFFFFFFFu;

// Each record is six vectors: the matrix's four columns as the block's own bytes hold them (the build is
// column-major), the ramp and the offset from the eye. Vectors rather than a structure, because a vector
// array's stride is one every target agrees on.
static const uint TerrainChunkVectors = 6;

// By the chunk's slot in the arena, the record this frame wrote for it, or NoTerrainChunk.
[[vk::binding(0, 2)]] StructuredBuffer<uint> uTerrainChunkRecord;
[[vk::binding(1, 2)]] StructuredBuffer<float4> uTerrainChunks;
#endif

// The forward rig uses the same packed surface and sampler as the geometry pass.
[[vk::binding(4, 0)]] Texture2D<float4> uDetail;
[[vk::binding(5, 0)]] SamplerState uDetailSampler;
[[vk::binding(0, 0)]] Texture2D<float4> uDiffuse;
[[vk::binding(1, 0)]] SamplerState uDiffuseSampler;
[[vk::binding(2, 0)]] Texture2D<float4> uLightmap;
[[vk::binding(3, 0)]] SamplerState uLightmapSampler;

// Set ONE, not another binding on set zero: set zero is the trio every world draw rebinds
// constantly, and a cube beside them would widen a descriptor every mesh pays for.
[[vk::binding(0, 1)]] TextureCube<float4> uEnvironment;
[[vk::binding(1, 1)]] SamplerState uEnvironmentSampler;

// The cut-out threshold, baked into the pipeline. D3DRS_ALPHAREF out of 255.
[vk::constant_id(0)] const float cAlphaReference = 0.5019608;

// Whether this pipeline reflects an environment cube.
[vk::constant_id(1)] const int cReflective = 0;

// The fixed-function sun an object with no baked lightmap is lit by: the level's object
// ambient and its Dirlight's front colour. Constants of the LEVEL, and the push block has
// no room. A title without the light leaves them black, and black lights nothing.
[vk::constant_id(6)] const float cSunAmbientRed = 0.0;
[vk::constant_id(7)] const float cSunAmbientGreen = 0.0;
[vk::constant_id(8)] const float cSunAmbientBlue = 0.0;
[vk::constant_id(9)] const float cSunRed = 0.0;
[vk::constant_id(10)] const float cSunGreen = 0.0;
[vk::constant_id(11)] const float cSunBlue = 0.0;

// Whether the target holds the scene in linear light before exposure (Mesh3DConstants.LinearScene): the
// draw composites at the display encoding as the original did, then decodes once and is divided by the
// exposure the resolve will apply. Written straight into that image instead, an effect was encoded a second
// time on the way out -- washed out and too bright -- and swung with the eye's adaptation.
[vk::constant_id(12)] const int cLinearScene = 0;

struct VertexInput
{
    [[vk::location(0)]] float3 position : TEXCOORD0;
    [[vk::location(1)]] float3 normal : TEXCOORD1;
    [[vk::location(2)]] float2 diffuseUv : TEXCOORD2;
    [[vk::location(3)]] float2 lightmapUv : TEXCOORD3;
    [[vk::location(4)]] float4 colorBgra : TEXCOORD4;

    // The mesh's PREVIOUS pose. The first-person rig is skinned on the processor like a body,
    // and this is the pose it was last given; everything else reports its own buffer here, so
    // its delta is zero to the bit.
    [[vk::location(5)]] float3 previousPosition : TEXCOORD5;
    [[vk::location(6)]] float3 previousNormal : TEXCOORD6;

#if OPENIGI_INSTANCED_PUSH
    // Which of the frame's push blocks is this draw's.
    uint instance : OPENIGI_INSTANCE_INDEX;
#endif

#if OPENIGI_TERRAIN_ARENA
    // Which of the arena's chunks this vertex belongs to.
    [[vk::location(7)]] uint chunk : TEXCOORD7;
#endif
};

struct Varyings
{
    float4 position : SV_Position;
    [[vk::location(0)]] float2 diffuseUv : TEXCOORD0;
    [[vk::location(1)]] float2 lightmapUv : TEXCOORD1;
    [[vk::location(2)]] float4 color : TEXCOORD2;
    [[vk::location(3)]] float3 normal : TEXCOORD3;
    [[vk::location(4)]] float fade : TEXCOORD4;

    // How much of this vertex's surface the air leaves, one at the eye and falling with depth.
    [[vk::location(5)]] float fog : TEXCOORD5;
    [[vk::location(6)]] float3 reflection : TEXCOORD6;

#if OPENIGI_INSTANCED_PUSH
    // The draw's push block, for the fragment stage to load the same one.
    [[vk::location(7)]] nointerpolation uint pushIndex : TEXCOORD7;
#endif
};

// Match ForwardDrawMarker. Both authored modes need the same tangent frame
// and reconstruction guides. Only their specular lighting differs.
static const float kAddColourCutout = -2.0;
static const float kMappedRig = 0.25;
static const float kMatteRig = 0.375;
bool IsMappedRig(float marker)
{
    return marker == kMappedRig || marker == kMatteRig;
}

/// The vertex stage: model space to Vulkan clip space, colour unswizzled from BGRA.
[shader("vertex")]
Varyings vertexMain(VertexInput input)
{
    Varyings output;

#if OPENIGI_INSTANCED_PUSH
    OPENIGI_LOAD_INSTANCED_PUSH(push, input.instance);
    output.pushIndex = input.instance;
#elif OPENIGI_TERRAIN_ARENA
    push = pushBlock;
#endif

#if OPENIGI_TERRAIN_ARENA
    uint record = uTerrainChunkRecord[input.chunk];
    if (record == NoTerrainChunk)
    {
        // Outside every clip plane, so the triangle is dropped before it is rasterised.
        output = (Varyings)0;
        output.position = float4(2.0, 2.0, 2.0, 1.0);
#if OPENIGI_INSTANCED_PUSH
        output.pushIndex = input.instance;
#endif
        return output;
    }

    uint at = record * TerrainChunkVectors;

    // A constructor takes rows, so the columns go in and are turned.
    push.modelViewProjection = transpose(float4x4(
        uTerrainChunks[at], uTerrainChunks[at + 1], uTerrainChunks[at + 2], uTerrainChunks[at + 3]));
    push.normalKey0.xyz = uTerrainChunks[at + 4].xyz;
    push.normalKey1.xyz = uTerrainChunks[at + 5].xyz;
#endif

    // Base plus blend times delta, not a mix: a mesh that does not animate has a zero delta
    // and comes out at input.position to the bit whatever this is set to.
    float poseBlend = push.markerExposure.z;
    float3 localPosition = input.position + poseBlend * (input.previousPosition - input.position);
    float3 localNormal = input.normal + poseBlend * (input.previousNormal - input.normal);

    // The reflection direction, built in MODEL space and left there. A reflective draw here is
    // water, and I.G.I. 2 draws its water camera-relative: the model origin IS the eye, so the
    // vector from eye to surface is the vertex's own position and the model axes are the
    // world's. A cube lookup takes a direction and ignores translation.
    //
    // R = 2 * (V . N) * N - V, with V pointing from the surface to the eye.
    output.reflection = float3(0.0, 0.0, 0.0);
    if (cReflective != 0)
    {
        float3 toEye = normalize(-localPosition);
        float3 unitNormal = normalize(localNormal);
        output.reflection = (2.0 * dot(toEye, unitNormal) * unitNormal) - toEye;
    }

    float2 diffuseUv = input.diffuseUv;
    output.fade = 1.0;

    // The terrain's seam morph, as the original computes it (sub_512C30). The normal channel
    // carries the offset to where the vertex sits at the next level of detail and the lightmap
    // channel the texture offset that goes with it; the vertex slides onto that far position as
    // its distance from the eye approaches the level's far edge, so a chunk meets its coarser
    // neighbour at a shared vertex instead of leaving a crack.
    float terrain = abs(push.markerExposure.x) > 0.5 ? push.normalKey0.w : 0.0;
    if (terrain > 0.5)
    {
        float3 ramp = push.normalKey0.xyz;
        float3 fromCamera = input.position + push.normalKey1.xyz;
        float3 target = fromCamera + input.normal;
        float reach = max(abs(target.x), max(abs(target.y), abs(target.z)));
        float morph = clamp((reach * ramp.x - ramp.y) * ramp.z, 0.0, 1.0);
        localPosition = input.position + input.normal * morph;
        diffuseUv += input.lightmapUv * morph;

        // The weight this pass carries at this vertex: the colour's alpha selects one -- nothing,
        // the fade, its complement, or one -- for how this vertex's material relates to the
        // pass's, and the pass's texture scale then takes the complement for the dense scale and
        // the fade for the sparse scale. Terrain passes add, and at every vertex these weights
        // sum to one across every pass and both scales.
        float material = TerrainPassWeight(input.colorBgra, morph);

        // Three is a pass that covers the chunk once and has no share in the cross-fade -- Project
        // I.G.I.'s terrain lightmap, multiplied over everything the material passes added: the
        // morph slides it with the ground and nothing scales it.
        output.fade = terrain > 2.5 ? 1.0 : material * (terrain > 1.5 ? 1.0 - morph : morph);
    }

    float4 clip = mul(push.modelViewProjection, float4(localPosition, 1.0));

    // The original's distance fog, exp(-density * z) per vertex, evaluated where it evaluates
    // it: the view-space depth, which for this projection is exactly the clip w. The lit rig is
    // excluded -- it is the marker's zero and the only draw whose third push row is a rotation.
    float fogDensity = (abs(push.markerExposure.x) > 0.5 && push.markerExposure.x < 1.5)
        ? push.normalKey2.w
        : 0.0;
    output.fog = fogDensity > 0.0 ? clamp(exp(-fogDensity * max(clip.w, 0.0)), 0.0, 1.0) : 1.0;

    // An object both games fog linearly between its sphere's near and far depths (Fog_SetRange 0x49B2D0,
    // Direct3DRender_SetFogParameters): the ramp's value at the eye rides in the second row's w and its fall per
    // metre where the density was.
    if (fogDensity > 0.0 && terrain < 0.5 && push.normalKey1.w > 0.0)
    {
        output.fog = clamp(push.normalKey1.w - fogDensity * clip.w, 0.0, 1.0);
    }

    // Authored rig draws use the cube varying for view position. Undo the projection
    // scale before the clip correction. The model-view rows have uniform scale.
    if (IsMappedRig(push.markerExposure.x))
    {
        float2 rows = float2(length(push.modelViewProjection[0].xyz), length(push.modelViewProjection[1].xyz));
        output.reflection = float3(clip.xy * length(push.normalKey0.xyz) / max(rows, 1e-8), clip.w);
    }

    // OpenGL clip -> Vulkan clip: flip Y, and map Z onto reverse-Z [1, 0] (near = 1, far = 0).
    clip.y = OpenIgiClipY(clip.y);
    clip.z = (clip.w - clip.z) * 0.5;
    output.position = clip;

    output.diffuseUv = diffuseUv;
    output.lightmapUv = input.lightmapUv;

    // The terrain's alpha is the weight selector read above, not a coverage: the ground goes
    // through white and opaque, and the weight scales the colour instead.
    output.color = terrain > 0.5 ? float4(1.0, 1.0, 1.0, 1.0) : input.colorBgra.bgra;

    // The sun on an object with no bake, as Direct3D's vertex pipeline computed it for I.G.I. 2
    // (Direct3DRender_SetGenericStateRigid, igi2ed 0x56CA90): the global ambient plus the
    // light's diffuse times the cosine to the normal, saturated to one. The direction's length is the
    // material's diffuse, one for a model and a trunk's grey for a tree (ForestRender_SetGenericState_Trunk).
    float3 sunModel = push.normalKey0.xyz;
    if (abs(push.markerExposure.x) > 0.5 && terrain < 0.5 && push.normalKey0.w >= 0.0 && dot(sunModel, sunModel) > 1e-8)
    {
        float normalLength = length(localNormal);
        float facing = normalLength > 0.0 ? dot(localNormal / normalLength, sunModel) : 0.0;
        float3 sunlight = float3(cSunAmbientRed, cSunAmbientGreen, cSunAmbientBlue)
            + float3(cSunRed, cSunGreen, cSunBlue) * max(facing, 0.0);
        output.color.rgb *= clamp(sunlight, 0.0, 1.0);
    }

    // The lit rig's third row carries its key light's direction (ForwardPushBlock), so its third rotation row is rebuilt
    // from the first two: their cross, scaled as they are, and turned the other way where the direction was written twice
    // as long to say the model-view is mirrored.
    float3 thirdRow = push.normalKey2.xyz;
    if (abs(push.markerExposure.x) < 0.5)
    {
        float3 crossed = cross(push.normalKey0.xyz, push.normalKey1.xyz);
        float handed = dot(thirdRow, thirdRow) > 2.0 ? -1.0 : 1.0;
        float crossedLength = length(crossed);
        thirdRow = crossedLength > 0.0 ? crossed * (handed * length(push.normalKey0.xyz) / crossedLength) : float3(0.0, 0.0, 0.0);
    }

    output.normal = float3(
        dot(push.normalKey0.xyz, localNormal),
        dot(push.normalKey1.xyz, localNormal),
        dot(thirdRow, localNormal));

    return output;
}

// Shared by the colour pass and reconstruction guides. A derivative frame
// avoids changing the old mesh layout and follows mirrored UV islands.
float3 RigNormal(Varyings input, SurfaceDerivatives gradients, out float roughness, out float metallic)
{
    roughness = 0.45;
    metallic = 0.35;
    if (!IsMappedRig(push.markerExposure.x))
        return normalize(input.normal);

    float4 packed = uDetail.SampleGrad(uDetailSampler, input.diffuseUv, gradients.dUvX, gradients.dUvY);
    roughness = clamp(packed.z, 0.12, 1.0);
    metallic = packed.w;
    float3 p = input.reflection;
    float3 face = cross(gradients.dPositionX, gradients.dPositionY);
    float3 n = dot(input.normal, input.normal) > 1e-16 ? input.normal : face;
    n *= rsqrt(max(dot(n, n), 1e-30));
    if (dot(n, p) > 0.0) n = -n;
    float3 t, b;
    CotangentFrame(n, gradients, t, b);
    float2 len2 = float2(dot(t,t), dot(b,b));
    float2 scales = rsqrt(max(len2, max(1e-16, max(len2.x, len2.y) * 1e-6)));
    float2 xy = packed.xy * 2.0 - 1.0;
    float z = sqrt(max(1.0 - dot(xy,xy), 0.0001));
    return normalize(n*z + t*(xy.x*scales.x) + b*(xy.y*scales.y));
}

#if OPENIGI_MESH_GUIDES

struct GuideTargets
{
    // The surface's colour in linear light, before any light: what the key light below multiplies.
    float4 baseColour : SV_Target0;

    // The view-space shading normal, with one plus roughness in w to say a rig surface is here.
    float4 normal : SV_Target1;
};

/// The guide stage: the rig's base colour and normal, exactly as the lit stage below derives them.
[shader("fragment")]
GuideTargets fragmentMain(Varyings input)
{
#if OPENIGI_INSTANCED_PUSH
    OPENIGI_LOAD_INSTANCED_PUSH(push, input.pushIndex);
#elif OPENIGI_TERRAIN_ARENA
    push = pushBlock;
#endif

    // The marker is per instance. Take the quad derivatives before cutouts or material
    // branches, then sample the detail texture only for rigs that actually use it.
    SurfaceDerivatives gradients = SurfaceGradients(input.reflection, input.diffuseUv);
    float4 diffuse = uDiffuse.Sample(uDiffuseSampler, input.diffuseUv);
    float3 lightmap = SampledDisplay(uLightmap.Sample(uLightmapSampler, input.lightmapUv).rgb);
    if (diffuse.a < cAlphaReference)
    {
        discard;
    }

    float3 base = SampledDisplay(diffuse.rgb) * lightmap * input.color.rgb * input.fade;

    float roughness, metallic;
    float3 normal = RigNormal(input, gradients, roughness, metallic);
    GuideTargets output;
    output.baseColour = float4(DecodeSrgb(max(base, float3(0.0, 0.0, 0.0))), metallic);
    output.normal = float4(normal, 1.0 + roughness);
    return output;
}

#else

/// The fragment stage: the diffuse sample modulated by the lightmap and vertex colour,
/// alpha-tested, with the view-model key light layered on for the first-person rig.
[shader("fragment")]
float4 fragmentMain(Varyings input) : SV_Target
{
#if OPENIGI_INSTANCED_PUSH
    OPENIGI_LOAD_INSTANCED_PUSH(push, input.pushIndex);
#elif OPENIGI_TERRAIN_ARENA
    push = pushBlock;
#endif

    // The marker is per instance. Take the quad derivatives before cutouts or material
    // branches, then sample the detail texture only for rigs that actually use it.
    SurfaceDerivatives gradients = SurfaceGradients(input.reflection, input.diffuseUv);
    float4 diffuse = uDiffuse.Sample(uDiffuseSampler, input.diffuseUv);
    float3 lightmap = SampledDisplay(uLightmap.Sample(uLightmapSampler, input.lightmapUv).rgb);

    // An opaque draw's alpha is unused by the blend, so it carries the marker instead: one for
    // the world, zero for what is only in front of the eye. A translucent draw needs its real
    // alpha and asks for it with a negative marker.
    float marker = push.markerExposure.x;
    bool translucent = marker < 0.0;

    // Gun flames use ONE, ONE after the fixed-function GREATER 1 test. Their
    // vertex colour carries the optional brightness adjustment.
    if (marker == kAddColourCutout && diffuse.a <= 1.0 / 255.0)
    {
        discard;
    }

    // The ordinary cut-out test is on the TEXTURE alpha alone -- foliage and fencing carry strictly
    // 0-or-255 texture alpha. And it is for OPAQUE draws only: a translucent draw carries its
    // shape in that same channel as a smooth ramp, and testing it threw away every rain
    // streak's soft edge and tapered tail. A translucent draw blends its alpha; it must never
    // test it.
    if (!translucent && diffuse.a < cAlphaReference)
    {
        discard;
    }

    // The level's flat light on models, and the two draws it is not for: terrain, which is lit
    // by its materials, and anything blended, which the original draws with Direct3D lighting
    // off. White everywhere else it does not apply, so this is a multiply and not a branch.
    float3 modelTint = (abs(push.normalKey0.w) > 0.5 || marker < 0.5) ? float3(1.0, 1.0, 1.0) : push.normalKey1.xyz;

    // What the sampled lightmap is multiplied by before it modulates the texture: the device's
    // lightmap scale, which a WORLD draw carries in the exposure slot it has no other use for.
    // The rig reads that same slot as its exposure, which is why this is gated on the marker.
    float lightmapGain = (abs(marker) > 0.5 && cLinearScene == 0) ? push.markerExposure.y : 1.0;

    float3 base = SampledDisplay(diffuse.rgb) * lightmap * lightmapGain * input.color.rgb * input.fade * modelTint;

    // The baked reflection, added over the surface's own colour. Additive because that is what
    // the original's cube stage does. The .xzy swizzle puts the engine's Z-up faces where a cube
    // sampler expects them.
    if (cReflective != 0)
    {
        float3 reflected = uEnvironment.Sample(uEnvironmentSampler, normalize(input.reflection).xzy).rgb;
        if (!IsMappedRig(marker))
            base += SampledDisplay(reflected);
    }

    // The unlit rig's marker is a shading instruction, not an alpha: what it leaves behind is
    // the rig's own zero, so the metering and the indirect gather still know to skip it.
    float alpha = translucent ? (diffuse.a * input.color.a) : (marker > 1.5 || marker < 0.5 ? 0.0 : marker);

    // The key light below is for the first-person rig and nothing else, and the marker already
    // says which draw that is: a lit draw is exactly an opaque one that is only in front of the
    // eye, with a legacy or mapped rig marker. Every other marker returns here -- the world, anything
    // translucent, and the UNLIT rig's two, which is the rig shaded as ordinary geometry. Two
    // once fell through into the key below with no key to light it, and the vanilla rig was a
    // black silhouette.
    if (abs(marker) > 0.5)
    {
        // What the hardware fog did for the original: the surface faded into the air's own
        // colour, which an additive pass is handed as black so that a ground drawn as several
        // passes fogs once rather than once per pass.
        // pc_terrainrender.c TerrainRender_SetBlendMode: SRCALPHA weights the result AFTER hardware fog.
        // IGI2 stores the material share in grey RGB, so fog must carry the same share as the texture.
        // Otherwise each extra material contributes a whole blue haze triangle, even at zero weight.
        float fogShare = push.normalKey0.w < -0.5 ? input.color.r : 1.0;
        float3 shown = lerp(push.normalKey2.xyz * fogShare, base, input.fog);
        if (cLinearScene != 0)
        {
            // The lightmap scale and the inverse exposure, together: see ForwardPushBlock.
            return float4(DecodeSrgb(max(shown, float3(0.0, 0.0, 0.0))) * push.markerExposure.y, alpha);
        }

        return float4(shown, alpha);
    }

    // The rig is lit, and light falls on albedo, which is linear: over the scene's linear image the
    // composited colour is decoded first, as the G-buffer's is.
    if (cLinearScene != 0)
    {
        base = DecodeSrgb(max(base, float3(0.0, 0.0, 0.0)));
    }

    // The key comes from the sun, turned into view space, so looking around turns the light across the hands and the gun;
    // where the lamps outweigh it the host leans it towards a studio key above the eye's left (ForwardPushBlock.KeyDirection).
    // The fill stays with the camera. View space here has +Z running into the scene, so a negative Z points back toward
    // the eye.
    float3 keyDirection = normalize(push.normalKey2.xyz);
    const float3 fillDirection = normalize(float3(0.55, -0.20, -0.55));

    float roughness, metallic;
    float3 normal = RigNormal(input, gradients, roughness, metallic);

    float3 keyColour = float3(push.normalKey0.w, push.normalKey1.w, push.normalKey2.w);
    float3 ambientColour = float3(push.markerExposure.w, push.markerExposure.w, push.markerExposure.w);

    if (IsMappedRig(marker))
    {
        // The studio key includes the scene sun in physical units, while the
        // overlay cancels scene exposure. Compress its intensity into the same
        // display range as the rig, preserving hue and low-light response.
        float energy = max(keyColour.x, max(keyColour.y, keyColour.z));
        keyColour *= 3.2 / (3.2 + energy);
        ambientColour = ambientColour / (1.0 + ambientColour);
        float3 v = normalize(-input.reflection);
        float nv = max(dot(normal, v), 0.001);
        float nl = saturate(dot(normal, keyDirection));
        float3 h = keyDirection + v;
        h *= rsqrt(max(dot(h,h), 1e-8));
        float nh = saturate(dot(normal, h));
        float vh = saturate(dot(v, h));
        float3 f0 = lerp(float3(0.04), base, metallic);
        float3 f = f0 + (1.0 - f0) * pow(1.0 - vh, 5.0);
        // GGX with height-correlated Smith visibility. The rig key is calibrated
        // as diffuse irradiance divided by pi, so pi cancels in the distribution.
        float a = roughness * roughness;
        float a2 = a*a;
        float d = 1.0 + nh*nh*(a2 - 1.0);
        float vis = 0.5 / max(0.0001, nl*sqrt(nv*nv*(1.0-a2)+a2) + nv*sqrt(nl*nl*(1.0-a2)+a2));
        float3 diffuseTerm = base * (1.0 - metallic);
        // The studio's broad, unoccluded sky and key otherwise produce a
        // polished rim on dark cloth. Keep a soft sheen on matte dielectrics.
        float specularWeight = marker == kMatteRig ? lerp(0.08, 1.0, metallic) : 1.0;
        float3 direct = keyColour * nl * ((1.0-f)*diffuseTerm + specularWeight*f*(a2*vis/(d*d)));
        float3 reflected = reflect(-v, normal);
        // Approximate a blurred sky and ground reflection. Smooth metal resolves
        // the horizon, while a rough finish integrates the two hemispheres.
        float width = 0.07 + 1.4*a;
        float sky = smoothstep(-width, width, reflected.y);
        float3 fill = ambientColour + keyColour * 0.32;
        float3 indirect = fill * (0.65 + 0.35*saturate(dot(normal, fillDirection)));
        float3 envF = f0 + (max(1.0-roughness, f0)-f0)*pow(1.0-saturate(nv),5.0);
        float3 skyLight = lerp(float3(0.34, 0.31, 0.28), float3(1.18, 1.36, 1.62), sky);
        float3 lit = direct + diffuseTerm*indirect + specularWeight*envF*fill*skyLight*(1.0-0.45*a);
        float peak = max(lit.x, max(lit.y, lit.z));
        lit *= 1.0 / (1.0 + 0.45 * peak);
        return float4(lit * push.markerExposure.y, alpha);
    }

    // The original rig uses the view axis in place of a per-pixel eye vector.
    const float3 toEye = float3(0.0, 0.0, -1.0);
    float3 diffuseColour = base * (1.0 - metallic);
    float3 specularColour = lerp(float3(0.04, 0.04, 0.04), base, metallic);

    float keyDot = max(dot(normal, keyDirection), 0.0);
    float fillDot = max(dot(normal, fillDirection), 0.0);
    float3 irradiance = ambientColour + keyColour * keyDot + keyColour * 0.25 * fillDot;

    float3 half0 = normalize(keyDirection + toEye);
    float gloss = exp2(1.0 + 11.0 * (1.0 - roughness));
    float specular = pow(max(dot(normal, half0), 0.0), gloss) * (gloss + 8.0) / 25.0;

    // Two-sided rig faces can point away from the eye. Only grazing angles catch the rim.
    float rim = pow(1.0 - saturate(abs(dot(normal, toEye))), 4.0);

    // The soft light around the eye also reflects off dark gloves and blued steel.
    // Approximate the upper hemisphere with the reflected view direction. Its broad
    // lobe survives away from the narrow key highlight, including on grazing edges.
    float3 reflected = reflect(-toEye, normal);
    float skyWeight = saturate(0.5 + 0.5 * reflected.y);
    float3 fresnel = max(specularColour, 0.04) + 0.075 * rim;
    float3 environment = min(ambientColour, 0.35) * lerp(0.55, 1.0, skyWeight) * fresnel;

    float3 lit = diffuseColour * irradiance
        + environment
        + specularColour * keyColour * specular * keyDot
        + specularColour * keyColour * rim * 0.35 * (0.25 + metallic);

    return float4(lit * push.markerExposure.y, alpha);
}

#endif
