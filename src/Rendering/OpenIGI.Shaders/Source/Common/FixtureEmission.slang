#ifndef OPENIGI_FIXTURE_EMISSION_INCLUDED
#define OPENIGI_FIXTURE_EMISSION_INCLUDED

// Authored lamp inserts share a texture with a non-emitting housing. Bounds are
// packed as one U interval and two V intervals in the original repeating UVs.
bool FixtureEmits(float2 diffuseUv, uint lo, uint hi)
{
    float3 lower = float3(lo & 255u, (lo >> 8u) & 255u, lo >> 16u);
    float3 upper = float3(hi & 255u, (hi >> 8u) & 255u, hi >> 16u);
    float3 uv = frac(diffuseUv).xyy * 255.0;
    return uv.x >= lower.x && uv.x <= upper.x &&
        ((uv.y >= lower.y && uv.y <= upper.y) || (uv.z >= lower.z && uv.z <= upper.z));
}
#endif
