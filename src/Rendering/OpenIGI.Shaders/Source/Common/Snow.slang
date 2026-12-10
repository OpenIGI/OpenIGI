// Lying snow: where it settles, what it does to a surface, and how it glimmers.
//
// The snow counterpart of Wetness.slang, and like it defined once so that the shading and the reflection
// agree about the same pixels: the shading turns a surface into snow where it lies; the reflection must not
// march a mirror into a pixel the shading has just buried.
//
// WHERE IT LIES is one question asked twice. Snow settles on what faces the sky -- and, in a wind, on what
// faces INTO the wind, because driven snow is thrown against a windward face and packs there. So the test is
// not against straight up but against a "snow up" leaned towards where the wind comes from, by as much as the
// wind is strong. Against that axis:
//
//   * a hard threshold on how squarely the surface faces it, which the fallen amount lowers -- a dusting
//     holds only on the level, a real fall climbs the slopes -- broken up by a noise field and then sharpened
//     to a near edge, so the snow line wanders over the ground the way a drift's edge does instead of fading
//     out evenly; and
//   * a second, much softer test on the same axis, which takes the snow off anything turned away from it.
//
// WHAT IT IS where it lies: an even, neutral white a little under nine tenths, rough, no metal, its own soft
// lumpy normal -- and lifted out of the occlusion a little, because snow fills the creases that made it.
//
// The tracks pressed into it are shaded through this same cover (SnowPrints.slang), so near and far it is one
// surface.
//
// Every lattice is camera-relative, through the water's own WetGrid, for the precision reason given there.

#ifndef OPENIGI_SNOW_INCLUDED
#define OPENIGI_SNOW_INCLUDED

#include "Wetness.slang"

// The snow as a surface cares about it. Assembled by the including pass from its own uniform.
struct SnowParams
{
    // the camera's world XY, which every lattice is anchored to.
    float2 camera;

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

// The threshold's three numbers. The facing is sharpened two and a half times before the breakup is taken
// from it, so the noise decides the edge of the snow and not the slope alone; the breakup is a noise of
// nought to one taken three times over, which is enough to open bare patches even on the level at a light
// fall; and the result is sharpened ten times more, which leaves an edge a few centimetres wide.
static const float kSnowFacingGain = 2.5;
static const float kSnowBreakup = 3.0;
static const float kSnowEdgeGain = 10.0;

// The soft test: anything facing more than a few degrees above the snow's horizon holds it fully.
static const float kSnowHorizonGain = 7.5;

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

// The snow's up axis: straight up, leaned into the wind. Deliberately not renormalised: a lean of one makes a
// windward wall face it exactly as squarely as a level floor does, and the floor loses nothing to the lean.
float3 SnowUp(SnowParams s)
{
    return float3(s.lean, 1.0);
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

// The surface deep snow takes over the ground: the lie of the ground smoothed, not its grain -- the seams and the
// texture of what is under it no longer reach the top.
float3 SnowBuriedNormal(SnowParams s, float3 normal, float cover)
{
    float buried = SnowBuried(s) * cover * saturate((normal.z - 0.45) * 4.0);
    return normalize(lerp(normal, float3(0.0, 0.0, 1.0), buried));
}


// How much of a surface the snow covers, 0 to 1. THE function the shading and the reflection agree on.
float SnowCover(SnowParams s, float3 relative, float3 normal)
{
    if (s.amount <= 0.0)
    {
        return 0.0;
    }

    float facing = dot(normal, SnowUp(s));

    float squarely = saturate(facing);
    float edge = ((squarely - (1.0 - s.amount)) * kSnowFacingGain) - (SnowBreakup(s, relative) * kSnowBreakup);
    // A dusting has no edge to speak of -- it thins out rather than stopping -- and lets the ground show through,
    // so the edge sharpens and the white thickens as the fall builds; below about a full fall a sharp edge drew
    // the first snow as white paint splashed on bare ground.
    float sharpness = lerp(2.0, kSnowEdgeGain, saturate(s.amount));
    float lies = saturate((edge * sharpness) + 0.5);
    float thickness = lerp(0.45, 1.0, saturate(s.amount * 1.2));

    float above = saturate(facing * kSnowHorizonGain);
    float cover = lies * above * thickness;

    // Snow deeper than a full fall buries what it lies on: the grain and the seams of the ground no longer reach
    // its surface, so anything turned to the sky is covered whole rather than speckled by the ground's own detail.
    float buried = SnowBuried(s);
    return max(cover, buried * saturate((facing - 0.45) * 4.0));
}


// The snow's own surface: a soft, lumpy normal over the shape of what it lies on.
float3 SnowNormal(SnowParams s, float3 relative, float3 normal)
{
    const float step = 0.05;
    const float size = 0.22;
    float here = SnowNoise(s, relative, size, kWetFineRotation);
    float east = SnowNoise(s, relative + float3(step, 0.0, 0.0), size, kWetFineRotation);
    float north = SnowNoise(s, relative + float3(0.0, step, 0.0), size, kWetFineRotation);
    float2 slope = float2(east - here, north - here) * 0.6;
    return normalize(normal + float3(-slope, 0.0));
}

// The glimmer of single crystals catching the sun: sparse points that appear and vanish as the eye moves,
// which is the one thing about a snowfield nothing else in a level does.
//
// Three things must line up for a point to glimmer: the snow faces the sun (a narrow power of the facing,
// so a slope turned away does not glimmer); a crystal is there (a fine world noise taken to its cube, so
// only its peaks count); and the eye happens to look at it from the angle it reflects along -- which is a
// noise in SCREEN space, so a point glimmers for one view and not the next and the field shimmers as the
// camera moves. Keyed to the cell and the pixel rather than to time, so a still camera sees a still field
// and the temporal resolve keeps it.
float SnowGlimmer(SnowParams s, float3 relative, float3 normal, float3 toSun, float2 pixel)
{
    if (s.sparkle <= 0.0 || toSun.z <= 0.0)
    {
        return 0.0;
    }

    float sunward = pow(saturate(dot(normal, toSun)), 10.0);
    if (sunward <= 0.0)
    {
        return 0.0;
    }

    WetGrid grid = WetGridAt(SnowLattice(s), relative, 0.025);
    float crystal = WetHash(floor(grid.uv) + grid.base);
    crystal = crystal * crystal * crystal;

    float view = WetHash(floor(pixel) + float2(4099.0, 7.0));

    return sunward * crystal * view * s.sparkle;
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
    return cover * 0.5;
}

#endif
