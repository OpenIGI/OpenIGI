// The geometry pass: world geometry into albedo, world normal, material and baked light, all linear.
//
// Everything the lighting reads is written here, and everything written here is written once per
// pixel. World-space terrain layers accumulate all material channels with
// the same weight. Legacy pages add only the albedo after their base pass.

#include "../Common/GBufferEncoding.slang"
#include "../Common/SampledColour.slang"
#include "../Common/PushConstants.slang"
#include "../Common/ClipSpace.slang"
#include "../Common/TerrainWeight.slang"
#include "../Common/CotangentFrame.slang"
#include "../Common/FixtureEmission.slang"

struct GBufferPush
{
    float4x4 modelViewProjection;
    float4 normal0;

    // w: how much of the previous pose is in the position drawn.
    float4 normal1;
    float4 normal2;

    // roughness, metallic, emissive, lightmapScale.
    float4 material;
};

OPENIGI_PUSH_CONSTANT(GBufferPush, push);

[[vk::binding(0, 0)]] Texture2D<float4> uDiffuse;
[[vk::binding(1, 0)]] SamplerState uDiffuseSampler;
[[vk::binding(2, 0)]] Texture2D<float4> uLightmap;
[[vk::binding(3, 0)]] SamplerState uLightmapSampler;

// The derived surface detail belonging to this draw's diffuse: the tangent-space normal's x and y,
// a roughness multiplier, and how dielectric the surface is. I.G.I. ships none of this, so it comes
// from a map derived from the diffuse itself. A diffuse with none registered is given the neutral
// map, whose every channel is the identity of the term it drives.
[[vk::binding(4, 0)]] Texture2D<float4> uDetail;
[[vk::binding(5, 0)]] SamplerState uDetailSampler;

// The frame's own surface settings, which are the same for every draw in it.
struct SurfaceSettings
{
    // detail strength, floor gloss, unused, unused.
    float4 surface;
};

[[vk::binding(0, 1)]] ConstantBuffer<SurfaceSettings> frame;

// The cut-out threshold, baked into the pipeline. D3DRS_ALPHAREF out of 255: the default is the half
// this port always tested at, I.G.I. 2 asks for 64 generally and 32 for foliage. It has to be the
// same value here as in the shadow pass and the forward mesh, or the passes disagree.
[vk::constant_id(0)] const float cAlphaReference = 0.5019608;

struct VertexInput
{
    [[vk::location(0)]] float3 position : TEXCOORD0;
    [[vk::location(1)]] float3 normal : TEXCOORD1;
    [[vk::location(2)]] float2 diffuseUv : TEXCOORD2;
    [[vk::location(3)]] float2 lightmapUv : TEXCOORD3;
    [[vk::location(4)]] float4 colorBgra : TEXCOORD4;
    [[vk::location(5)]] float4 surfaceNormal : TEXCOORD5;

    // The mesh's PREVIOUS pose, per vertex. A static mesh reports its own buffer as this one, so its
    // delta is exactly zero and no blend of it can move a vertex; a CPU-skinned body keeps the pose
    // it was last given in a second buffer, which is what lets a frame be drawn BETWEEN two
    // simulation ticks rather than snapped onto the last one.
    [[vk::location(6)]] float3 previousPosition : TEXCOORD6;
    [[vk::location(7)]] float3 previousNormal : TEXCOORD7;
};

struct Varyings
{
    float4 position : SV_Position;
    [[vk::location(0)]] float2 diffuseUv : TEXCOORD0;
    [[vk::location(1)]] float2 lightmapUv : TEXCOORD1;
    [[vk::location(2)]] float4 color : TEXCOORD2;
    [[vk::location(3)]] float3 worldNormal : TEXCOORD3;
    [[vk::location(4)]] float fade : TEXCOORD4;

    // A position in WORLD AXES, for the tangent frame the detail map is applied through. It is not
    // the world position -- the draw's translation is missing, because the push block carries a
    // rotation and no translation -- and it does not need to be: the frame is built from this
    // value's screen-space DERIVATIVES, and a constant offset over a primitive differs by zero.
    [[vk::location(5)]] float3 surfacePosition : TEXCOORD5;
};

/// The four attachments the geometry pass writes.
struct GBufferTargets
{
    float4 baseColour : SV_Target0;
    float4 normal : SV_Target1;
    float4 material : SV_Target2;
    float4 baked : SV_Target3;
};

// Refined I.G.I. terrain stores two upper-hemisphere normals in the existing four bytes.
// Invert the stereographic projection in TerrainChunkMesh.PackTerrainNormals.
float3 TerrainDirection(float2 encoded)
{
    float2 p = (encoded * 255.0 - 127.0) / 126.0;
    float r2 = dot(p, p);
    return float3(2.0 * p, max(0.0, 1.0 - r2)) / (1.0 + r2);
}

// Contact sweeps between samples instead of stamping a circle per frame. The first
// 180 ms maintain pressure, then the blade eases back to its rest pose by 560 ms.
float3 GrassContact(float3 root, float3 start, float3 end, float age0, float age1)
{
    float3 path = end - start;
    float along = saturate(dot(root - start, path) / max(dot(path, path), 0.0001));
    float3 delta = root - (start + along * path);
    float age = lerp(age0, age1, along);
    float weight = (1.0 - smoothstep(0.13, 0.63, length(delta.xy)))
                 * (1.0 - smoothstep(0.25, 0.65, abs(delta.z)))
                 * (1.0 - smoothstep(0.035, 0.56, age));
    // Part to either side. Directly underfoot the grass follows the stride.
    float2 away = delta.xy - path.xy * (0.12 * rsqrt(0.04 + dot(path.xy, path.xy)));
    return float3(away * rsqrt(0.003 + dot(away, away)), weight);
}

float3 BendGrass(float3 vertex, float3 root, float phase)
{
    float3 stem = vertex - root;
    if (stem.z <= 0.0)
        return vertex;

    // Two travelling waves share the same world phase across patch boundaries.
    float time = push.normal1.w;
    float breeze = 0.093 * sin(phase - time) + 0.038 * sin(phase * 3.0 - time * 4.0);
    float flex = stem.z * saturate(0.35 + stem.z * 1.8);
    vertex.xy += float2(1.0, 0.42) * (flex * breeze);

    float3 feet = push.normal0.xyz;
    float3 recent = push.normal1.xyz;
    float3 oldest = push.normal2.xyz;
    float3 offset = feet - root;
    if (dot(offset, offset) > 64.0)
        return vertex;

    float3 touch = GrassContact(root, feet, recent, 0.0, 0.18);
    float3 wake = GrassContact(root, recent, oldest, 0.18, 0.56);
    float2 direction = lerp(touch.xy, wake.xy, smoothstep(-0.15, 0.15, wake.z - touch.z));
    float pressure = max(touch.z, wake.z);
    // Keep the lower stalk stiffer. The mesh begins 22 mm below the soil, so a
    // uniform bend would bury most of a short blade. Let the longer tips fold over.
    float pliancy = smoothstep(0.04, 0.38, stem.z);
    vertex.xy += (direction * flex * 0.86 - stem.xy * 0.48) * pressure;
    vertex.z -= stem.z * pressure * (0.32 + 0.32 * pliancy);
    return vertex;
}

/// The vertex stage: clip position, world normal, and the terrain's level-of-detail morph.
[shader("vertex")]
Varyings vertexMain(VertexInput input)
{
    Varyings output;

    // Terrain says so in the fourth component of the first normal row, which is zero for everything
    // else. When it does, the rows carry the level-of-detail ramp and the page's offset from the
    // camera rather than a rotation, because a terrain page has none.
    // One for I.G.I. 1's ground and two for its detail pass; THREE is the sequel's ground, which
    // wants none of the level-of-detail machinery below -- it morphs on the CPU and carries a real
    // normal -- and only asks the fragment stage to multiply its detail map in. So it is read out of
    // the flag here and every branch that follows is asked about the first game's.
    float terrain = push.normal0.w;
    bool ramped = terrain > 0.5 && terrain < 2.5;

    // Written as base + t * delta rather than as a mix: the delta is exactly zero for every mesh that
    // does not animate, so at any blend those come out as input.position to the bit and the world's
    // picture cannot depend on what the last animated draw left set.
    bool grass = terrain == -1.375;
    float poseBlend = grass ? 0.0 : push.normal1.w;
    float3 poseDelta = input.previousPosition - input.position;
    float3 localPosition = input.position + poseBlend * poseDelta;
    float morph = 0.0;
    output.fade = 1.0;

    if (grass)
    {
        localPosition = BendGrass(localPosition, float3(input.diffuseUv, input.lightmapUv.x), input.lightmapUv.y);
    }
    else if (ramped)
    {
        // scale, offset, slope.
        float3 ramp = push.normal0.xyz;
        float3 fromCamera = localPosition + push.normal1.xyz;

        // The vertex slides towards where it sits at the next level of detail, and how far along that
        // slide it is depends on how far away it ends up -- measured on the target rather than the
        // start, so two pages meeting at a shared vertex agree on it and no crack opens between them.
        // The distance is the largest of the three axes, which is the shape the ground is divided
        // into.
        float3 target = fromCamera + input.normal;
        float reach = max(abs(target.x), max(abs(target.y), abs(target.z)));
        morph = clamp((reach * ramp.x - ramp.y) * ramp.z, 0.0, 1.0);
        localPosition += input.normal * morph;

        // The weight this pass carries at this vertex, as sub_512C30 computes it from the same fade:
        // the colour's alpha selects one -- nothing, the fade, its complement, or one -- for how this
        // vertex's material relates to the pass's (see TerrainChunkMesh), and the pass's texture scale
        // then takes the complement for the dense scale, which is the near one, and the fade for the
        // sparse scale, which the next coarser level continues. Terrain passes add, and at every
        // vertex these weights sum to one across every pass and both scales, so the near scale
        // cross-fades into the far scale and a vertex's material into its source's, with nothing
        // popping and nothing over-bright. The weight scales the albedo rather than the alpha: it is a
        // share of the ground, not a coverage, and the colour's own channels are white for terrain.
        float material = TerrainPassWeight(input.colorBgra, morph);
        // Three: a pass with no share in the cross-fade (see World/Mesh3D.slang).
        output.fade = terrain > 2.5 ? 1.0 : material * (terrain > 1.5 ? 1.0 - morph : morph);
    }

    float4 clip = mul(push.modelViewProjection, float4(localPosition, 1.0));
    clip.y = OpenIgiClipY(clip.y);
    clip.z = (clip.w - clip.z) * 0.5;
    output.position = clip;

    // The matrix pushed here already carries the view-to-world rotation, so the normal lands in world
    // space rather than view space. Every pass that reads the G-buffer wants it there: a world normal
    // does not change when the camera turns, which is what makes it comparable against the previous
    // frame and against a ray that hit the same surface from elsewhere.
    //
    // Written as the three dot products the GLSL's mat3(row0, row1, row2) * v came to, rather than as
    // a matrix: a matrix constructor fills columns in GLSL and rows in Slang, and the difference is a
    // silent transpose.
    float3 rotate0 = push.normal0.xyz;
    float3 rotate1 = push.normal1.xyz;
    float3 rotate2 = push.normal2.xyz;

    // Most meshes keep their normal in the normal channel. The terrain cannot: that channel carries
    // the offset each vertex slides along as the ground morphs between levels of detail, and lighting
    // the ground with it is what made distant terrain read as a chequerboard. A mesh that has nowhere
    // to put its normal carries one here instead, and the fourth channel is how it says so -- all
    // zero means nothing was carried.
    // Blended along with the position, or a limb caught between two poses is lit as though it were at
    // the end of the second one. The terrain's channel is the morph offset rather than a normal and
    // is read raw above; it never animates, so nothing is blended out from under it.
    float3 posedNormal = input.normal + poseBlend * (input.previousNormal - input.normal);
    float3 localNormal = input.surfaceNormal.a > 0.5 ? ((input.surfaceNormal.rgb * 2.0) - 1.0) : posedNormal;

    // Alpha zero is absent and 255 is the ordinary XYZ encoding. Blend both ends of a
    // refined edge with its position fade so the boundary has the next chunk's lighting.
    if (ramped && input.surfaceNormal.a > 0.001 && input.surfaceNormal.a < 0.999)
    {
        localNormal = lerp(TerrainDirection(input.surfaceNormal.xy), TerrainDirection(input.surfaceNormal.zw), morph);
    }

    // A terrain page is drawn unrotated, so its normal is already the world one and the rows that
    // would have rotated it are carrying the ramp instead.
    output.worldNormal = (ramped || grass)
        ? localNormal
        : ((rotate0 * localNormal.x) + (rotate1 * localNormal.y) + (rotate2 * localNormal.z));

    // A terrain page is drawn unrotated and knows where it sits relative to the eye, so its own
    // camera-relative position is already in world axes; everything else is rotated into them.
    output.surfacePosition = grass ? localPosition : ramped
        ? localPosition + push.normal1.xyz
        : ((rotate0 * localPosition.x) + (rotate1 * localPosition.y) + (rotate2 * localPosition.z));

    // The terrain's second texture coordinate is not a lightmap: it is how far the first one slides
    // as the ground morphs, so the texture travels with the vertex under it.
    output.diffuseUv = ramped ? input.diffuseUv + (input.lightmapUv * morph) : input.diffuseUv;
    output.lightmapUv = input.lightmapUv;

    // The terrain's alpha is the weight selector read above, not a coverage; it must not gate the
    // cut-out test or scale the output, so the ground goes through as plain white.
    output.color = ramped ? float4(1.0, 1.0, 1.0, 1.0) : input.colorBgra.bgra;

    return output;
}

// Periodic, camera-stable variation across all terrain materials and LODs.
// A 256 m camera-origin wrap moves the grid by whole periods in both
// axes. Wrap both corners before hashing so the patch stays put.
float GroundPatch(float2 metres, float2 rotation, uint period)
{
    float2 q = float2(dot(metres, rotation), dot(metres, float2(-rotation.y, rotation.x))) * (float(period) / 256.0);
    float2 f = frac(q);
    f = f * f * (3.0 - 2.0 * f);
    uint2 cell = uint2(int2(floor(q))) & (period - 1u);
    uint2 nextCell = (cell + 1u) & (period - 1u);
    uint4 h = uint4(cell.x, nextCell.x, cell.x, nextCell.x)
            + 256u * uint4(cell.y, cell.y, nextCell.y, nextCell.y);
    h = (h ^ (h >> 8u)) * 0x7feb352du;
    h = (h ^ (h >> 15u)) * 0x846ca68bu;
    float4 values = float4(h >> 8u) * (2.0 / 16777216.0) - 1.0;
    float2 row = lerp(values.xz, values.yw, f.x);
    return lerp(row.x, row.y, f.y);
}

// Split a world grid into triangles. Neighbours share the two offsets
// on their common edge, and the third sample fades to zero there.
struct GroundSurface
{
    float3 colour;
    float4 detail;
};

float2 GroundOffset(int2 vertex, uint period)
{
    uint2 wrapped = uint2(vertex) & (period - 1u);
    uint h = wrapped.x + 256u * wrapped.y + 65536u * period;
    h = (h ^ (h >> 16u)) * 0x7feb352du;
    h = (h ^ (h >> 15u)) * 0x846ca68bu;
    h ^= h >> 16u;
    return float2(h & 65535u, h >> 16u) / 65536.0;
}

GroundSurface SampleGround(float2 metres, float2 uv, float2 dx, float2 dy, uint period)
{
    float2 grid = metres * (float(period) / 256.0);
    float2 f = frac(grid);
    int2 cell = int2(floor(grid));
    bool upper = f.x + f.y > 1.0;
    float2 p = upper ? 1.0 - f : f;
    int2 corner = upper ? cell + int2(1, 1) : cell;
    float2 a = uv + GroundOffset(corner, period);
    float2 b = uv + GroundOffset(cell + int2(1, 0), period);
    float2 c = uv + GroundOffset(cell + int2(0, 1), period);
    if (upper)
    {
        p = p.yx;
    }

    // Explicit gradients exclude the change of offset across triangles.
    float4 x = uDiffuse.SampleGrad(uDiffuseSampler, a, dx, dy);
    float4 y = uDiffuse.SampleGrad(uDiffuseSampler, b, dx, dy);
    float4 z = uDiffuse.SampleGrad(uDiffuseSampler, c, dx, dy);
    float3 weights = saturate(float3(1.0 - p.x - p.y, p.x, p.y));
    weights *= weights * (0.25 + float3(x.a, y.a, z.a));
    weights /= weights.x + weights.y + weights.z;

    GroundSurface value;
    value.colour = x.rgb * weights.x + y.rgb * weights.y + z.rgb * weights.z;
    value.detail = uDetail.SampleGrad(uDetailSampler, a, dx, dy) * weights.x
                 + uDetail.SampleGrad(uDetailSampler, b, dx, dy) * weights.y
                 + uDetail.SampleGrad(uDetailSampler, c, dx, dy) * weights.z;
    return value;
}

GroundSurface Landscape(Varyings input, float repeats, bool blendHd)
{
    float2 metres = input.surfacePosition.xy + push.normal2.xy;
    float2 uv = metres * (repeats / 256.0);
    uint period = repeats >= 64.0 ? 128u : 32u;
    float2 dx = ddx(uv);
    float2 dy = ddy(uv);
    float distance = length(input.surfacePosition);
    float farWeight = smoothstep(5.0, 27.0, distance);
    GroundSurface surface;
    if (farWeight >= 1.0)
    {
        surface = SampleGround(metres, uv * 0.25, dx * 0.25, dy * 0.25, period / 4u);
    }
    else
    {
        surface = SampleGround(metres, uv, dx, dy, period);
        if (farWeight > 0.0)
        {
            GroundSurface coarse = SampleGround(metres, uv * 0.25, dx * 0.25, dy * 0.25, period / 4u);
            surface.colour = lerp(surface.colour, coarse.colour, farWeight);
            surface.detail = lerp(surface.detail, coarse.detail, farWeight);
        }
    }
    if (blendHd)
    {
        // HD owns the placement of paths, ledges and snow banks. Near the
        // player take the palette from its low frequencies and let the scan
        // supply the actual surface. Resolve the original landscape at range.
        float2 hdDx = ddx(input.diffuseUv);
        float2 hdDy = ddy(input.diffuseUv);
        float3 hd = uLightmap.SampleGrad(uLightmapSampler, input.diffuseUv, hdDx, hdDy).rgb;
        float3 palette = uLightmap.SampleLevel(uLightmapSampler, input.diffuseUv, 2.5).rgb;
        float3 mean = uDiffuse.SampleLevel(uDiffuseSampler, float2(0.5), 10.0).rgb;
        float3 tint = (lerp(palette, hd, 0.40) + 0.008) / (mean + 0.008);
        float3 close = surface.colour * lerp(float3(1.0), clamp(tint, 0.12, 4.5), 0.90);
        float3 relief = clamp((surface.colour + 0.02) / (mean + 0.02), 0.32, 2.4);
        float3 distant = hd * lerp(float3(1.0), relief, 0.76);
        surface.colour = lerp(close, distant, smoothstep(3.0, 16.0, distance));
    }
    return surface;
}

/// The fragment stage: albedo, world normal, material and baked light, linear.
[shader("fragment")]
GBufferTargets fragmentMain(Varyings input)
{
    GBufferTargets output;

    // Break repetition without sliding under a moving camera. All frequencies have an
    // integer number of cycles over the 256 m origin wrap. Use identical coordinates
    // and weights for albedo and packed detail, including across mip transitions.
    bool groundTile = push.normal0.w > 0.5 && push.normal0.w < 2.5 && push.material.x == -2.0;
    bool worldScan = groundTile && abs(push.normal2.z) >= 4.0;
    bool hdLandscape = groundTile && push.normal2.z > 0.5;
    bool varyGround = (groundTile && !worldScan) || (push.normal0.w == -2.0 && push.material.y == -1.0);
    bool tiledMesh = push.normal0.w == -2.0 && push.material.y <= -65.0;
    float2 uvDx = ddx(input.diffuseUv);
    float2 uvDy = ddy(input.diffuseUv);
    float2 primary = input.diffuseUv;
    float2 shifted = frac(primary + float2(0.397, 0.613));
    const float grainScale = 6.0;
    float grainWeight = 0.0;
    const float2 pageShift = float2(0.375, 0.625);
    float2 grainUv = primary;
    float phase = 0.0;
    float3 modulation = float3(1.0);
    if (varyGround)
    {
        float2 metres = input.surfacePosition.xy + (groundTile ? push.normal2.xy : float2(0.0));
        float2 p = metres * (6.2831853 / 256.0);
        float broad = sin(dot(p, float2(9, 13))) + 0.63 * sin(dot(p, float2(17, -7)));
        float fine = sin(dot(p, float2(46, 31))) + 0.6 * sin(dot(p, float2(-27, 68)));
        phase = smoothstep(-1.15, 1.15, broad + 0.69 * fine);
        if (groundTile)
        {
            // TerrainChunkMesh includes a legacy one-step inset. Centre the
            // repeat sampler on the join. The bake matches both footprints
            // across pages, so neither the blend nor its contrast has to
            // reset along a straight line. Keep drift inside the 1/32 gutter.
            float2 drift = sin(float2(dot(p, float2(3, -2)), dot(p, float2(2, 5))));
            float2 page = primary - (1.0 / 256.0);
            primary = page + 0.014 * drift;
            shifted = primary + pageShift;
            // Integer repeats meet in the same baked gutters. Apply drift
            // AFTER scaling so it still stays inside the matching strips.
            grainUv = page * grainScale + 0.014 * drift;
            // Restore large patches of colour in metres, independent of the
            // tile shape. Fine texture and material masks stay in the maps.
            float field = GroundPatch(metres, float2(3, 1), 8u);
            float soil = GroundPatch(metres, float2(3, -2), 16u);
            float grain = GroundPatch(metres, float2(5, 3), 32u);
            phase = smoothstep(-1.0, 1.0, field + soil + 0.54 * fine + 0.35 * grain);
            modulation += float3(0.14, 0.11, 0.085) * field
                        + float3(0.085, 0.115, 0.13) * soil + 0.065 * grain;
            if (hdLandscape)
            {
                // Once the fine layer falls below a pixel, keep the relief
                // of the coarser rock instead of averaging it with grey.
                float footprint = 512.0 * max(length(uvDx), length(uvDy));
                grainWeight = 0.8 * (1.0 - smoothstep(0.13, 1.15, footprint));
                modulation += float3(0.13, 0.08, 0.04) * field
                            + float3(0.07, 0.15, 0.13) * soil + 0.12 * grain;
            }
        }
        else
        {
            modulation += 0.038 * broad + 0.012 * fine;
        }
    }
    float4 scanDetail = float4(0.5, 0.5, 1.0, 1.0);
    float4 diffuse;
    if (worldScan)
    {
        GroundSurface scan = Landscape(input, abs(push.normal2.z), hdLandscape);
        diffuse = float4(scan.colour, 1.0);
        scanDetail = scan.detail;
    }
    else
    {
        diffuse = uDiffuse.SampleGrad(uDiffuseSampler, primary, uvDx, uvDy);
    }
    if (varyGround)
    {
        float3 second = uDiffuse.SampleGrad(uDiffuseSampler, shifted, uvDx, uvDy).rgb;
        float3 mixed = lerp(diffuse.rgb, second, phase);
        if (hdLandscape)
        {
            // Keep the HD paths and outcrops in place. Transfer the scan's
            // contrast relative to its local colour, so dark soil can show
            // grain without adding a pale veil or clipping the crevices.
            float3 hd = uLightmap.SampleGrad(uLightmapSampler, input.diffuseUv, uvDx, uvDy).rgb;
            float3 broad = uDiffuse.SampleGrad(uDiffuseSampler, primary, uvDx * 24.0, uvDy * 24.0).rgb;
            if (grainWeight > 0.0)
            {
                float3 fine = lerp(
                    uDiffuse.SampleGrad(uDiffuseSampler, grainUv, uvDx * grainScale, uvDy * grainScale).rgb,
                    uDiffuse.SampleGrad(uDiffuseSampler, grainUv + pageShift, uvDx * grainScale, uvDy * grainScale).rgb, phase);
                mixed = lerp(mixed, fine, grainWeight);
            }
            const float3 luma = float3(0.2126, 0.7152, 0.0722);
            float contrast = dot(mixed - broad, luma) / (dot(mixed + broad, luma) + 0.025);
            float3 hdLow = uLightmap.SampleGrad(uLightmapSampler, input.diffuseUv, uvDx * 10.0, uvDy * 10.0).rgb;
            float3 base = lerp(hd, broad, 0.25) + 0.34 * (hd - hdLow);
            float gain = lerp(3.25, 2.75, grainWeight);
            mixed = max(base, hd * 0.55) * clamp(1.0 + gain * contrast, 0.23, 2.5);
        }
        // Reduce colour variation on bright snow to preserve headroom.
        float amount = groundTile ? 1.0 - 0.78 * smoothstep(0.52, 0.82, mixed.g) : 1.0;
        diffuse.rgb = mixed * (1.0 + amount * (modulation - 1.0));
    }
    float alpha = diffuse.a * input.color.a;

    // A hard cut-out keeps or drops a WHOLE pixel, so a chain-link mesh or a wire thinner than a pixel
    // is present in one frame and gone the next depending on where the jitter fell -- and it fades out
    // entirely once it is narrow enough to miss most centres. The hashed test instead recovers the
    // edge's coverage from the alpha gradient and keeps the pixel with THAT probability, dithered per
    // pixel and per frame, which the temporal resolve averages into a smooth edge: a wire covering a
    // third of a pixel comes out a third as bright rather than absent two frames in three. This is a
    // dithered opacity mask, and it only works where a temporal filter runs, which is why it follows
    // the same presets.
    float alphaGradient = fwidth(alpha);

    // GATED ON THE ALPHA ACTUALLY VARYING ACROSS THE PIXEL, and that gate is load-bearing rather than
    // an optimisation. Plenty of this game's textures carry a flat alpha somewhere below one without
    // being cut-outs at all; run those through the dither and a constant alpha of a half computes a
    // coverage of a half and throws away every other pixel of an ordinary wall. The OpenGL path is
    // spared this because it only alpha-tests materials that asked to be tested; this path tests
    // everything, so it has to tell an EDGE from a merely translucent surface. A cut-out edge is
    // exactly where the alpha changes steeply from texel to texel; a flat one has no gradient and
    // takes the hard test unchanged.
    if (push.normal2.w > 0.0 && alphaGradient > 0.002)
    {
        float coverage = clamp(((alpha - cAlphaReference) / alphaGradient) + 0.5, 0.0, 1.0);
        float hash = frac(sin(dot(input.position.xy, float2(12.9898, 78.233)) + push.normal2.w) * 43758.5453);
        if (hash > coverage)
        {
            discard;
        }
    }
    else if (alpha < cAlphaReference)
    {
        discard;
    }

    // Decode the display-encoded textures to linear before they enter the G-buffer, so all the
    // lighting downstream is linear.
    // The fade is one for everything but terrain, where it is this pass's share of the ground at this
    // pixel: the passes are added, so the share scales the albedo and never the alpha.
    float3 albedo = SampledLinear(diffuse.rgb) * DecodeSrgb(input.color.rgb) * input.fade;
    float3 baked = (hdLandscape ? float3(1.0) : SampledLinear(uLightmap.Sample(uLightmapSampler, input.lightmapUv).rgb)) * push.material.w;

    // The sequel's ground draws its bake as a THIRD pass, MODULATE2X over the two under it
    // (TerrainRender_SetBlendMode, igi2ed 0x666B90). On the original's forward path that lands in the
    // picture and is the end of it. A deferred path cannot take it there: the base colour attachment
    // holds an ALBEDO, and a bake multiplied into an albedo is lit a SECOND time by whatever lights
    // the frame.
    //
    // Mission 1 is where that showed. Its bake is a night one, so the ground's albedo came out at
    // about a hundredth of its own texture -- 0.01 against a tan nearer 0.35 -- and the dynamic model
    // then lit that with a sun the level paints (0.10, 0.15, 0.25). The hillsides went black,
    // textureless and blue, where the baked model draws them tan and grained. Every preset but
    // vanilla lights dynamically, which is exactly the set that showed it.
    //
    // The pipeline masks every other attachment for this pass, so the three below it are written only
    // to keep the shader well defined.
    if (push.normal0.w > 3.5)
    {
        output.baseColour = float4(0.0, 0.0, 0.0, 0.0);
        output.normal = float4(0.0, 0.0, 0.0, 0.0);
        output.material = float4(0.0, 0.0, 0.0, 0.0);
        output.baked = float4(SampledLinear(diffuse.rgb) * DecodeSrgb(input.color.rgb), 1.0);
        return output;
    }

    // The sequel's ground: the lightmap slot is its material's DETAIL map, sampled at the second
    // texture coordinate and multiplied into the colour -- stage 1's MODULATE(TEXTURE, CURRENT) at
    // TEXCOORDINDEX 1 (TerrainRender_SetTextureState, igi2ed 0x66B810), over the diffuse stage 0
    // already laid down. It is what puts the grain in a hillside: the diffuse alone repeats every few
    // tens of metres and reads as a wash. Its bake is not here at all -- it is per sample and already
    // folded into the vertex colour -- so the baked attachment goes through neutral, exactly as an
    // unbound lightmap did.
    if (push.normal0.w > 2.5)
    {
        albedo *= SampledLinear(uLightmap.Sample(uLightmapSampler, input.lightmapUv).rgb);
        baked = float3(push.material.w, push.material.w, push.material.w);
    }

    float3 normal = normalize(input.worldNormal);

    // A surface whose detail map was AUTHORED with it rather than derived from its diffuse (a model that ships
    // its own normal, roughness and metal maps, SurfaceMaterial.AuthoredDetail): the map is applied whole
    // whatever the preset's strength, its third channel is the roughness itself and its fourth the metalness,
    // texel by texel. Blended landscape pages reuse the fourth channel for ambient visibility.
    // Porous masonry carries a linear reflectance correction below mode -3.
    // Keep its grain, including the derived normal, without polishing the floor.
    bool porous = push.normal0.w <= -3.0;
    if (porous)
    {
        albedo *= -3.0 - push.normal0.w;
    }

    bool authoredTerrain = push.normal0.w > 0.5 && push.normal0.w < 2.5 && push.material.x < 0.0;
    bool authored = (push.normal0.w < -1.5 && !porous) || authoredTerrain;

    // Both body modes stay matte. AuthoredMatteMode (-2.5) also needs the
    // authored tangent normal and packing, unlike the derived body mode (-1).
    bool mappedLeaf = push.normal0.w == -2.75;
    bool foliage = push.normal0.w == -1.25 || mappedLeaf;
    bool matte = push.normal0.w == -1.25 || push.normal0.w == -1.375 || push.normal0.w == -1.0 || push.normal0.w == -2.5;

    float roughness = push.material.x;
    float metallic = push.material.y;
    // Both material paths use the same UV mask. A plain fixture still needs
    // its scalar finish outside the tubes, carried in the mesh mode lane.
    bool maskedFixture = !authoredTerrain && push.material.x < 0.0 && push.material.z > 0.0;
    if (maskedFixture && !authored)
    {
        uint finish = uint(push.normal0.w * 131072.0);
        roughness = float(finish & 255u) / 255.0;
        metallic = float((finish >> 8u) & 255u) / 255.0;
    }

    // Fully open until a detail map says otherwise, which is both the neutral value and what a
    // surface with no map has to read as.
    float occlusion = 1.0;

    // The derived detail. Skipped whole when the preset asks for no strength, which is every tier
    // below high.
    //
    // TERRAIN IS INCLUDED, and used to be excluded. The reason given was that its normal channel
    // carries the level-of-detail morph target rather than a normal -- which was true then and is not
    // now: the ground's real normal moved to surfaceNormal, and the vertex stage already hands this
    // one a world-space normal, a world-space surface position and a diffuse coordinate that slides
    // with the morph, which is everything CotangentFrame needs. The exclusion outlived its reason,
    // and it was the single largest hole in this feature: the ground is most of what an outdoor frame
    // shows, so a map applied to every building and no terrain reads as the maps doing nothing at all.
    //
    // The scan's mapped normal participates in the same fade as its albedo.
    float detailStrength = authored ? 1.0 : frame.surface.x;
    if (detailStrength > 0.0)
    {
        float4 detail;
        if (tiledMesh)
        {
            // Leave road paint, slab joints and wear in the diffuse UVs. The BC7
            // chain holds relief, roughness and mid-grey grain at scan scale.
            float code = -push.material.y;
            float u = floor(code / 64.0);
            float2 repeatCount = float2(u, code - 64.0 * u);
            float2 micro = primary * repeatCount;
            float2 dx = uvDx * repeatCount;
            float2 dy = uvDy * repeatCount;
            detail = uDetail.SampleGrad(uDetailSampler, micro, dx, dy);
            // Use periodic offsets with identical mip footprints across UV joins.
            float2 p = primary * 6.2831853;
            float weight = smoothstep(-0.9, 0.9, sin(dot(p, float2(3, 2))) + 0.7 * sin(dot(p, float2(-5, 7))));
            detail = lerp(detail, uDetail.SampleGrad(uDetailSampler, micro + pageShift, dx, dy), weight);
            float grain = detail.w * 2.0 - 1.0;
            albedo *= max(0.15, 1.0 + grain * (1.0 - 0.55 * smoothstep(0.35, 0.70, albedo.g)));
            detail.w = 0.0;
        }
        else
        {
            detail = worldScan ? scanDetail : uDetail.SampleGrad(uDetailSampler, primary, uvDx, uvDy);
        }
        if (varyGround)
        {
            detail = lerp(detail, uDetail.SampleGrad(uDetailSampler, shifted, uvDx, uvDy), phase);
            if (grainWeight > 0.0)
            {
                float4 fine = lerp(
                    uDetail.SampleGrad(uDetailSampler, grainUv, uvDx * grainScale, uvDy * grainScale),
                    uDetail.SampleGrad(uDetailSampler, grainUv + pageShift, uvDx * grainScale, uvDy * grainScale), phase);
                detail = lerp(detail, fine, grainWeight);
            }
        }

        // The stored x and y, with z rebuilt rather than read: a unit vector's third component is not
        // independent information, and the generator spends its two channels on the two that are.
        //
        // The strength is applied by BLENDING towards the mapped normal, not by scaling the stored
        // pair before z is rebuilt. That older form could not survive a strength above one: what is
        // stored is the xy of an already-unit-length normal, so x^2 + y^2 <= 1 by construction, and
        // scaling it by s made the pair longer than one for every texel tilted past asin(1/s). The
        // rebuilt z then hit its own floor and the world normal came out lying IN the tangent plane,
        // pointing along the wall rather than off it. At s = 3 that is every texel past 19.5 degrees
        // of tilt -- most of a gravel or brick map, which is why turning the strength up made surfaces
        // worse rather than more detailed.
        //
        // Blending cannot degenerate: the two ends are both unit vectors and everything between them
        // is a real direction. This is Godot's arrangement (scene_forward_clustered.glsl,
        // NORMAL_MAP_USED).
        float3 tangentNormal = float3((detail.xy * 2.0) - 1.0, 0.0);
        tangentNormal.z = sqrt(max(1.0 - dot(tangentNormal.xy, tangentNormal.xy), 0.0));

        float3 tangentAxis;
        float3 bitangentAxis;
        CotangentFrame(normal, input.surfacePosition, worldScan ? input.surfacePosition.xy : input.diffuseUv, tangentAxis, bitangentAxis);
        if (authored)
        {
            // These maps encode a unit tangent-space direction, including on long,
            // narrow UV islands. The common frame scales by its longer axis and
            // floors the derivative product. At close range that product can be
            // tiny on both axes, flattening the material as the camera gets closer.
            // Keep the frame's handedness and fade only nearly collapsed axes.
            float2 length2 = float2(dot(tangentAxis, tangentAxis), dot(bitangentAxis, bitangentAxis));
            float floor2 = max(1e-16, max(length2.x, length2.y) * 1e-6);
            float2 scale = rsqrt(max(length2, float2(floor2, floor2)));
            tangentAxis *= scale.x;
            bitangentAxis *= scale.y;
        }
        float3 lateral = tangentAxis * tangentNormal.x + bitangentAxis * tangentNormal.y;
        float3 mapped = lateral + normal * tangentNormal.z;
        if (groundTile)
        {
            // Near-horizontal scan normals turn individual gravel texels away
            // from the sun. Roll off the slope smoothly towards 1:3 (18.4
            // degrees), keeping shallow detail and the terrain's own incline.
            float slopeScale = rsqrt(max(tangentNormal.z * tangentNormal.z + 9.0 * dot(lateral, lateral), 1e-6));
            mapped = normal + lateral * (slopeScale * push.material.y);
        }
        normal = normalize(lerp(normal, mapped, detailStrength));

        // The map's roughness is a MULTIPLIER on whatever the material said, not a replacement for it:
        // materials.json knows that a given texture is glass and the derivation does not, so the
        // derivation is only allowed to say how much finer structure sits on top. Stored halved,
        // because a multiplier runs past one and a texture channel does not.
        //
        // And scaled by the same strength the normal is, which it was not: at High's quarter strength the
        // normal took a quarter of the map and the roughness took all of it, so a smooth texel on a 0.6
        // floor came out at 0.36 -- under both reflection ceilings, and handed a full-strength reflection
        // at the 1.7 intensity. The two halves of one map now move together.
        float roughnessScale = lerp(1.0, detail.z * 2.0, saturate(frame.surface.x));
        roughness = authored ? clamp(detail.z, 0.02, 1.0) : clamp(roughness * roughnessScale, 0.02, 1.0);

        // Alpha is OCCLUSION -- how much of its surroundings a texel can see, from the horizon search
        // the generator has always run and nothing has ever read. Metal moved to materials.json, where
        // it belongs: it is a property of a material and not of a texel, and no filter over a
        // photograph can tell painted grey from steel.
        if (hdLandscape || worldScan)
        {
            // The blended terrain upload carries scan AO in place of metal.
            // Let the deferred pass apply it to indirect light only.
            metallic = 0.0;
            occlusion = detail.w;
        }
        else if (authored)
        {
            metallic = detail.w;
        }
        else
        {
            occlusion = detail.w;
        }
    }

    // Up-facing surfaces are smoothed towards the floor sheen so a floor takes a reflection while the
    // walls stay matte -- or, above one, roughened, so a floor seen at a grazing angle does not
    // out-shine the walls around it. Here the normal is already in world space and this world's up is
    // Z, so how up-facing a surface is needs no transform. In the G-buffer rather than in the shading
    // because the roughness written here is what the screen-space reflections decide by as well -- a
    // floor glossy only to the light would be the one surface the setting exists for and still not
    // reflect.
    if (porous)
    {
        roughness = max(roughness, push.material.x);
    }
    else if (frame.surface.y != 1.0 && !matte && !authored)
    {
        float upFacing = clamp(normal.z, 0.0, 1.0);
        roughness = min(roughness * lerp(1.0, frame.surface.y, smoothstep(0.55, 0.85, upFacing)), 1.0);
    }

    // Geometric specular anti-aliasing, and it is the last thing done to the roughness because it is a
    // statement about the pixel rather than about the material: wherever the shading normal swings
    // hard across one pixel, that pixel does not have A normal, it has a distribution of them -- and a
    // narrow GGX lobe evaluated at the middle of that distribution is what turns a derived normal map
    // into crawling glitter under a moving light.
    //
    // The fix is to widen the lobe by exactly the variance the pixel actually holds, measured from the
    // screen-space derivatives of the normal and added in ALPHA space, where variances are additive.
    // [Kaplanyan et al., "Improved Geometric Specular Antialiasing", and this is Godot's arrangement
    // of it -- scene_forward_clustered.glsl, with its own defaults of 0.25 and 0.18.] Deriving it from
    // the VERTEX normal's curvature instead cannot see a normal map at all; this runs on the shading
    // normal, which is the one that is actually aliasing.
    //
    // Unconditional, not gated on whether a detail map was applied: a curved railing or a distant
    // fence post swings its normal across a pixel with no map involved, and those were glittering too.
    //
    // This is what pays for the lamp specular being at full strength in the lighting pass.
    {
        const float kSpecularAaAmount = 0.25;
        const float kSpecularAaLimit = 0.18;

        float3 dNormalX = ddx(normal);
        float3 dNormalY = ddy(normal);
        float variance = kSpecularAaAmount * (dot(dNormalX, dNormalX) + dot(dNormalY, dNormalY));
        float alpha2 = roughness * roughness;
        roughness = sqrt(min(1.0, alpha2 + min(2.0 * variance, kSpecularAaLimit)));
    }

    // The alpha carries the material's own occlusion -- the fine contact shading that is a property of
    // the TEXTURE rather than of where the surface stands, so it is the same from every angle in every
    // frame and costs nothing per pixel to have.
    //
    // It survives the attachment unencoded, and that is not luck: this target is R8G8B8A8Srgb, and a
    // Vulkan sRGB format applies its transfer function to the three colour channels and never to
    // alpha. So the albedo beside it is display-encoded and this is linear, which is what a visibility
    // term has to be -- putting occlusion through a gamma curve would darken every crease in the game
    // by about a stop.
    output.baseColour = float4(albedo, occlusion);
    // Two spare bits on the normal target carry leaf transmission to both the
    // visibility and lighting passes. The brown twigs on the same sheet stay opaque.
    float transmission = foliage ? saturate(6.0 * (diffuse.g - diffuse.r) / max(diffuse.g, 0.001)) : 0.0;
    output.normal = EncodeGBufferNormal(normal, transmission);

    // The sky dome is light rather than a lit surface, and that is said with the shading model rather
    // than with a separate channel -- so the flag the material carries becomes an unlit shading model
    // here, and the lighting pass reads it from the same place it reads everything else.
    bool emits = push.material.z > 0.0;
    if (maskedFixture)
    {
        // One horizontal span and either of two vertical spans. Leave lamp housings lit.
        uint lo = uint(-push.material.x - 1.0);
        uint hi = uint(push.material.y);
        emits = FixtureEmits(input.diffuseUv, lo, hi);
    }
    int shadingModel = emits ? kShadingModelUnlit : kShadingModelDefaultLit;

    // Specular is the conventional default 0.5, which is what makes a non-metal's normal-incidence
    // reflectance the 0.04 every dielectric in this scene wants -- except on an unlit surface, which
    // reflects nothing and lends the slot to how brightly it emits instead.
    float specular = shadingModel == kShadingModelUnlit
        ? EncodeEmissiveStrength(push.material.z)
        : (porous || mappedLeaf ? 0.28 : 0.5);

    // Stock ground has no specular response. An authored terrain layer supplies its own roughness.
    //
    // Project I.G.I. draws its terrain with the fixed function told outright not to: sub_512C30 sets
    // D3DRENDERSTATE_LIGHTING (137) to 0 and D3DRENDERSTATE_SPECULARENABLE (29) to 0 in the state
    // block it lays down before a single page goes out, so the ground is its baked vertex colour times
    // its texture and the hardware is forbidden from putting a highlight on it. I.G.I. 2's is three
    // texture passes with no lighting in them at all -- TerrainRender_SetGenericState (igi2ed
    // 0x66BAD0) and TerrainRender_SetTextureState (0x66B810) set up colour stages and a blend and
    // nothing else -- and the one directional light the sequel does apply is gated off terrain
    // explicitly in the forward path.
    //
    // Given a lobe it laid a broad sheen down every slope turned towards the sun, worst at distance
    // where one coarse tile is a whole hillside and the highlight is uniform across it, and it fed the
    // screen-space reflections on top. What the remaster adds to the ground and retail does not have
    // is the sun's and the lamps' DIFFUSE light, and that is untouched here: this takes the highlight
    // off the hillside, not the daylight.
    //
    // Standing water is the exception, and it puts itself back: the lighting pass restores a
    // dielectric's specular level wherever its puddle mask is, so rain still glints on ground the dry
    // frame keeps matte.
    if (push.normal0.w > 0.5)
    {
        shadingModel |= kShadingFlagTerrain;
        specular = authoredTerrain ? 0.28 : 0.0;
        roughness = authoredTerrain ? roughness : 1.0;
    }

    // NOR DO THE BODIES, and for a body there is no water exception either.
    //
    // A soldier drawn as the default dielectric took every gloss term the modern path has: the derived
    // roughness map multiplied its 0.6 down towards a mirror, the floor-gloss term above smoothed every
    // helmet and shoulder for facing up, the specular anti-aliasing could only widen what was left, and
    // anything under the reflection pass's ceiling was handed a traced reflection. Uniforms read as
    // plastic. So a body is the ground's treatment -- no specular level, full roughness -- which takes
    // the sun's and the lamps' highlight and the ambient sheen off it, and the flag tells the two later
    // passes that would add shine back regardless (the puddle mask in the shading, the reflections) to
    // leave the pixel alone. The detail NORMAL still applies: that is the folds of the cloth under the
    // diffuse light, not a sheen.
    if (matte && shadingModel == kShadingModelDefaultLit)
    {
        specular = 0.0;
        roughness = 1.0;
        metallic = 0.0;
        shadingModel |= kShadingFlagMatte;
    }

    output.material = EncodeGBufferMaterial(metallic, specular, roughness, shadingModel);
    if (worldScan)
    {
        // Weights sum to one over the page's material and LOD passes.
        // Encode first so the normal bias sums to 0.5. The base pass
        // alone owns the integer flags in normal.a and material.a.
        output.baseColour.a *= input.fade;
        output.normal.rgb *= input.fade;
        output.material.rgb *= input.fade;
    }
    output.baked = float4(baked, 1.0);

    return output;
}
