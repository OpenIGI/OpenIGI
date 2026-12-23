// Material shared by deferred lighting and reflections. Gravity decides what can accumulate.
// Wind redistributes the powder and leaves a much thinner deposit on exposed vertical faces.
#ifndef OPENIGI_SNOW_INCLUDED
#define OPENIGI_SNOW_INCLUDED

float2 SnowRoofBias(float3 normal)
{
    return normal.xy * (1.0 - smoothstep(0.1, 0.7, normal.z));
}

#include "Wetness.slang"

// The snow as a surface cares about it. Assembled by the including pass from its own uniform.
struct SnowParams
{
    // the camera's world XY, which every lattice is anchored to.
    float2 camera;
    float cameraZ;

    // how much has fallen, 0 bare to 1 a full fall, and beyond to bury the level ground with no gaps at all:
    // what moves the threshold.
    float amount;

    // how deep it lies, in metres.
    float depth;

    // how far the snow's up axis leans into the wind, in the world's XY: the direction the wind comes FROM,
    // as long as how strong the wind is, up to one.
    float2 lean;

    // how strongly its crystals glimmer in the sun.
    float sparkle;
};

// Snow's albedo where it lies: even and neutral, a little under nine tenths. The blue of snow in shade is
// the sky lighting it, which the lighting already does; painting it in as well turned every snowfield cyan.
static const float3 kSnowAlbedo = float3(0.8, 0.8, 0.8);

// How rough lying snow is: very, with only a broad grazing sheen left.
static const float kSnowRoughness = 0.89;

// The camera-relative lattice the snow is addressed in, with the water's own precision trick.
WetParams SnowLattice(SnowParams s)
{
    WetParams w;
    w.camera = s.camera;
    w.amount = 0.0;
    w.coverage = 0.0;
    w.puddleSize = 1.0;
    w.rippleStrength = 0.0;
    w.rippleSize = 1.0;
    w.windStrength = 0.0;
    w.seconds = 0.0;
    return w;
}

float SnowNoise(SnowParams s, float3 relative, float size, float2 rotation)
{
    WetGrid grid = WetGridAt(SnowLattice(s), relative, size, rotation);
    return WetNoise(grid.uv, grid.base);
}

// The breakup the threshold is taken against: two octaves at an angle to each other, the coarse one warped by
// the fine, so the bare patches are drift-shaped and wander rather than sitting on a grid.
//
// A first dusting settles grain by grain, so while little has fallen the fine octave leads and the ground shows
// through in a speckle; as it deepens the coarse one takes over and what is left bare is drift-shaped patches.
float SnowBreakup(SnowParams s, float3 relative)
{
    float fine = SnowNoise(s, relative, 0.37, kWetFineRotation);
    WetGrid coarse = WetGridAt(SnowLattice(s), relative, 1.6);
    float body = WetNoise(coarse.uv + ((fine - 0.5) * 0.45), coarse.base);
    float fineShare = lerp(0.7, 0.28, saturate(s.amount));
    return saturate((body * (1.0 - fineShare)) + (fine * fineShare));
}

// How far past a full fall the snow is, nought to one: nought while it is still a covering, one once it lies deep
// enough to have smoothed the ground under it away.
float SnowBuried(SnowParams s)
{
    return saturate((s.amount - 1.0) / 0.6);
}

// The grain on a wall needs height as well as horizontal position. Using XY alone extrudes
// every spot into a vertical stripe. Project onto the dominant plane for the thin wind crust.
float WallFrost(SnowParams s, float3 relative, float3 normal, float exposure)
{
    if (exposure <= 0.0 || normal.z < -0.15)
    {
        return 0.0;
    }

    bool east = abs(normal.x) > abs(normal.y);
    SnowParams wall = s;
    wall.camera = float2(east ? s.camera.y : s.camera.x, s.cameraZ);
    float3 face = float3(east ? relative.y : relative.x, relative.z * 1.65, 0.0);
    float broken = SnowBreakup(wall, face);
    float frost = smoothstep(0.47, 0.84, broken) * smoothstep(0.0, 0.95, s.amount);
    return 0.24 * exposure * frost * smoothstep(-0.15, 0.05, normal.z);
}

float SnowCover(SnowParams s, float3 relative, float3 normal)
{
    if (s.amount <= 0.0 || normal.z <= -0.15)
    {
        return 0.0;
    }

    float wind = dot(normal.xy, s.lean);
    float frost = normal.z < 0.55 ? WallFrost(s, relative, normal, saturate(wind)) : 0.0;
    if (normal.z <= 0.32)
    {
        return frost;
    }

    // Even deep powder slips off a steep slope. A gust can shift the snow line slightly,
    // but neither a windward wall nor a downward-facing soffit can become a snowfield.
    float slope = smoothstep(0.35, 0.80, normal.z + 0.055 * wind);
    float buried = SnowBuried(s);
    if (buried >= 0.999 && slope >= 0.999)
    {
        return 1.0;
    }

    float deposit = saturate(s.amount) - 0.55 * (1.0 - normal.z) + 0.08 * wind;
    float width = lerp(0.18, 0.07, saturate(s.amount));
    float edge = deposit - 1.1 * SnowBreakup(s, relative);
    float powder = smoothstep(-width, width, edge) * smoothstep(0.0, 0.65, s.amount);
    return lerp(frost, lerp(powder, 1.0, buried), slope);
}

// Analytic derivative of the cubic value noise. Each octave takes four hashes and has
// continuous slopes across cells. Rotate the gradient back into world space before use.
float2 SnowSlope(SnowParams s, float3 relative, float size, float2 rotation, float stretch)
{
    WetGrid grid = WetGridAt(SnowLattice(s), relative, size, rotation);
    float y = grid.base.y / stretch;
    grid.uv.y = grid.uv.y / stretch + frac(y);
    grid.base.y = floor(y);
    float2 cell = floor(grid.uv) + grid.base;
    float2 f = frac(grid.uv);
    float2 t = f * f * (3.0 - 2.0 * f);
    float a = WetHash(cell);
    float b = WetHash(cell + float2(1.0, 0.0));
    float c = WetHash(cell + float2(0.0, 1.0));
    float d = WetHash(cell + float2(1.0, 1.0));
    float2 slope = 6.0 * f * (1.0 - f) * float2(lerp(b-a, d-c, t.y), lerp(c-a, d-b, t.x) / stretch);
    return WetRotate(slope, float2(rotation.x, -rotation.y));
}

float3 SnowNormal(SnowParams s, float3 relative, float3 normal)
{
    // Keep the underlying slope, including actual trench walls and banks on the snow mesh.
    // Large wind ripples carry fine powder that fades before it becomes subpixel noise.
    float wind = length(s.lean);
    float2 rotation = wind > 0.01 ? float2(s.lean.x, -s.lean.y) / wind : kWetFineRotation;
    float distance = length(relative);
    float2 ripple = SnowSlope(s, relative, 0.48, rotation, 1.0 + 1.8 * wind);
    float2 powder = SnowSlope(s, relative, 0.137, float2(0.6, -0.8), 1.0);
    float2 grain = SnowSlope(s, relative, 0.036, kWetFineRotation, 1.0);
    float2 slope = ripple * 0.065 + powder * (0.046 * (1.0 - smoothstep(9.0, 30.0, distance)))
        + grain * (0.045 * (1.0 - smoothstep(2.0, 9.0, distance)));
    return normalize(normal - float3(slope, 0.0) * smoothstep(0.25, 0.8, normal.z));
}

// A sparse, world-anchored microfacet with a view-dependent highlight. Screen-space
// random numbers used to make the entire field flicker as the camera panned.
float SnowGlimmer(SnowParams s, float3 relative, float3 normal, float3 toSun)
{
    float sunward = saturate(dot(normal, toSun));
    float range = 1.0 - smoothstep(2.0, 11.0, length(relative));
    if (s.sparkle <= 0.0 || toSun.z <= 0.0 || range * sunward <= 0.0)
    {
        return 0.0;
    }

    WetGrid grid = WetGridAt(SnowLattice(s), relative, 0.018);
    float3 seed = WetHash3(floor(grid.uv) + grid.base);
    float2 offset = frac(grid.uv) - 0.5;
    float spot = 1.0 - smoothstep(0.002, 0.12, dot(offset, offset));
    float3 facet = normalize(normal + float3((seed.xy - 0.5) * 1.6, 0.0));
    float alignment = saturate(dot(reflect(-toSun, facet), -normalize(relative)));
    return s.sparkle * range * spot * sunward * smoothstep(0.84, 1.0, seed.z) * pow(alignment, 32.0);
}

// The colour light takes on passing through snow: the cold blue-grey of ice a few millimetres deep.
static const float3 kSnowScatterColour = float3(0.16, 0.2, 0.26);

// How solid snow is to light passing through it, 0 clear to 1 opaque: nearly, but not quite.
static const float kSnowOpacity = 0.9;

// The light snow sends on from the sun or a lamp, per unit of that light, on top of what it reflects.
//
// Two parts. Looking towards the light through snow, a narrow forward lobe: a flake against a low sun is a
// point of light. And, all round, a soft back-scatter that wraps the light past the terminator, so a drift's
// shaded flank is lit a little by the light that went in on its sunny side. The more opaque the snow, the
// weaker the forward lobe and the more the back-scatter follows the surface's own facing.
float3 SnowTransmission(float3 albedo, float3 normal, float3 toEye, float3 toLight, float occlusion)
{
    float forward = pow(saturate(dot(toLight, -toEye)), 12.0) * lerp(3.0, 0.1, kSnowOpacity);
    float wrapped = pow(saturate((dot(normal, toLight) / 1.5) + (0.5 / 1.5)), 1.5) * (2.5 / 1.5);
    float facing = lerp(1.0, wrapped, kSnowOpacity);
    float back = occlusion * facing / 6.2831853;
    return lerp(float3(back, back, back), float3(1.0, 1.0, 1.0), forward) * kSnowScatterColour;
}

// How much brighter a lying snow is in the occlusion: snow fills the creases that darkened the surface.
float SnowOcclusionLift(float cover)
{
    return cover * 0.14;
}

#endif
