// The low sun warms the deck through twilight. Fade back to moonlit slate
// below the horizon. Both the mean sky and the resolved clouds use this tint.
float3 CloudTint(float sunHeight, float dusk, float up)
{
    float day = smoothstep(-0.15, 0.15, sunHeight);
    float sunset = smoothstep(-0.12, 0.04, sunHeight) * (1.0 - smoothstep(0.04, 0.35, sunHeight));
    float3 neutral = lerp(float3(0.64, 0.78, 1.0), float3(0.88, 0.93, 1.0), day);
    float3 standard = lerp(neutral, float3(1.12, 0.78, 0.62), sunset * 0.8);
    float3 twilight = lerp(float3(0.81, 0.29, 0.18), float3(0.34, 0.35, 0.42), smoothstep(0.0, 0.36, up));
    return lerp(standard, twilight, dusk);
}
