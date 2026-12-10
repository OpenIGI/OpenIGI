// The weather as the lighting pass reads it: the rain's and the snow's parameters out of the frame's block,
// the roof map that keeps both off what is under cover, and the rain's change to a surface.
//
// The host must include this after declaring its Gi block as `gi`, with the shelter map bound as
// `uShelterMap` and the finer one round the eye as `uNearShelter`, and after Wetness.slang and Snow.slang.

#ifndef OPENIGI_LIGHTING_WEATHER_INCLUDED
#define OPENIGI_LIGHTING_WEATHER_INCLUDED

// The weather, gathered out of this pass's own parameter block. The reflection pass fills the same struct
// from its uniform; that both do it by hand from different layouts is the whole reason the struct exists.
WetParams Weather()
{
    WetParams w;
    w.camera = gi.camera.xy;
    w.amount = max(gi.wetness0.x, 0.0);
    w.coverage = gi.wetness0.y;
    w.rippleStrength = gi.wetness0.z;
    w.seconds = gi.wetness0.w;
    w.puddleSize = gi.wetness1.x;
    w.rippleSize = gi.wetness1.y;
    w.windStrength = gi.wetness1.z;
    return w;
}

// The lying snow, gathered out of this pass's own parameter block, as the weather is above.
SnowParams Snowfall()
{
    SnowParams s;
    s.camera = gi.camera.xy;
    s.amount = max(gi.snow0.x, 0.0);
    s.depth = max(gi.snow0.y, 0.0);
    s.lean = gi.snow0.zw;
    s.sparkle = max(gi.snow1.x, 0.0);
    return s;
}

ShelterMap Roofs()
{
    ShelterMap m;
    m.origin = gi.shelterMap0.xy;
    m.invCell = gi.shelterMap0.z;
    m.lowestZ = gi.shelterMap0.w;
    m.scale = gi.shelterMap1.x;
    m.headroom = gi.shelterMap1.y;
    m.reach = gi.shelterMap1.z;
    m.size = gi.shelterMap2.xy;
    m.present = gi.wetness1.w;
    return m;
}

bool UnderShelter(float3 relative)
{
    ShelterMap m = Roofs();
    int2 at = ShelterTexel(m, relative.xy + gi.camera.xy);
    if (!ShelterHolds(m, at))
    {
        return false;
    }

    float surface = ShelterSurface(m, uShelterMap.Load(int3(at, 0)));
    return ShelterCovers(m, surface, relative.z + gi.camera.z);
}

// The finer roof map the host draws over the ground round the eye, read by the same rules as the level's.
ShelterMap NearRoofs()
{
    ShelterMap m = Roofs();
    m.origin = gi.snow3.xy;
    m.invCell = gi.snow3.z;
    m.lowestZ = gi.snow3.w;
    m.scale = gi.snow1.z;
    m.size = float2(gi.snow1.w, gi.snow1.w);
    m.present = (m.present > 0.5 && gi.snow1.w > 0.0) ? 1.0 : 0.0;
    return m;
}

bool UnderNearShelter(ShelterMap m, float3 relative)
{
    int2 at = ShelterTexel(m, relative.xy + gi.camera.xy);
    return ShelterCovers(m, ShelterSurface(m, uNearShelter.Load(int3(at, 0))), relative.z + gi.camera.z);
}

// How much of a point the roofs keep the snow off, nought to one.
//
// Read from the fine map round the eye where there is one -- an eighth of a metre a cell, so a roof's edge
// lands where the roof does and a ladder or a ledge shelters only what is under it -- and from the level's
// half-metre map beyond it, which is far enough off that a cell's worth of error is a few pixels. Either way
// the four cells round the point are blended by where it lies between their middles, so an edge is a ramp a
// cell wide and not a step, and the lookup is pushed about by the snow's own breakup so the edge wanders the
// way the line of a drift under an eave does.
//
// A face turned from the sky asks about the air in front of it, out along the way it faces: where it stands,
// a wall shares its cell with the roof of its own building.
float SnowShelter(SnowParams s, float3 relative, float3 normal)
{
    ShelterMap near = NearRoofs();
    ShelterMap m = Roofs();
    bool fine = false;
    if (near.present > 0.5)
    {
        float2 local = (relative.xy + gi.camera.xy - near.origin) * near.invCell;
        fine = all(local > 2.0) && all(local < near.size - 2.0);
        m = fine ? near : m;
    }

    float cell = 1.0 / max(m.invCell, 1e-4);
    // Three quarters of a metre out on either map, so a wall reads the same whichever map it falls in, and the
    // snow the wind has thrown at it does not change as the fine map is drawn afresh round the eye.
    float3 at = relative + float3(normal.xy * 0.75, 0.0);
    float2 wander = (float2(SnowBreakup(s, at), SnowBreakup(s, at.yxz)) - 0.5) * cell;

    // The cell middles round the point, camera-relative.
    float2 g = ((at.xy + wander + gi.camera.xy - m.origin) * m.invCell) - 0.5;
    float2 low = floor(g);
    float2 f = g - low;
    float2 middle = ((low + 0.5) * cell) + m.origin - gi.camera.xy;

    float a;
    float b;
    float c;
    float d;
    if (fine)
    {
        a = UnderNearShelter(m, float3(middle, at.z)) ? 1.0 : 0.0;
        b = UnderNearShelter(m, float3(middle + float2(cell, 0.0), at.z)) ? 1.0 : 0.0;
        c = UnderNearShelter(m, float3(middle + float2(0.0, cell), at.z)) ? 1.0 : 0.0;
        d = UnderNearShelter(m, float3(middle + float2(cell, cell), at.z)) ? 1.0 : 0.0;
    }
    else
    {
        a = UnderShelter(float3(middle, at.z)) ? 1.0 : 0.0;
        b = UnderShelter(float3(middle + float2(cell, 0.0), at.z)) ? 1.0 : 0.0;
        c = UnderShelter(float3(middle + float2(0.0, cell), at.z)) ? 1.0 : 0.0;
        d = UnderShelter(float3(middle + float2(cell, cell), at.z)) ? 1.0 : 0.0;
    }

    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

// Rain, as it changes a surface: darker where it has soaked in, smoother where it stands, and rippled
// and reflective where it has pooled. The reflection pass asks the same functions of the same weather, so
// the two land on exactly the same water.
void ApplyWetness(
    float3 relative,
    float3 toEye,
    float footprint,
    inout float3 albedo,
    inout float3 normal,
    inout float roughness,
    out float waterMask,
    out float waterReflectance)
{
    waterMask = 0.0;
    waterReflectance = 0.0;

    WetParams w = Weather();
    if (w.amount <= 0.0 || UnderShelter(relative))
    {
        return;
    }

    float damp = DampAmount(w, relative, normal);
    float puddle = PuddleMask(w, relative, normal);
    waterMask = puddle;

    albedo *= lerp(1.0, 0.6, damp);
    roughness = DampRoughness(roughness, damp);

    if (puddle <= 0.0)
    {
        return;
    }

    // The ground under standing water is darker than the damp ground around it: the water takes what light
    // would have come back off it. At a half the bed of a moonlit puddle read as a milky film.
    albedo = lerp(albedo, albedo * 0.3, puddle);

    WaterSurface water = WaterSurfaceAt(w, relative, footprint);
    normal = normalize(lerp(normal, water.normal, puddle));
    roughness = lerp(roughness, water.roughness, puddle);

    waterReflectance = WaterFresnel(normal, toEye) * puddle * RainReflection(w);
    albedo *= 1.0 - waterReflectance;
}

// The sun's angular radius, in radians, and the most a pixel of its disc may carry: a half-float target
// holds no more than some sixty-five thousand, and the bloom and the temporal resolve want headroom over it.
static const float kSunAngularRadius = 0.00468;
static const float kSunDiscCeiling = 4000.0;

#endif
