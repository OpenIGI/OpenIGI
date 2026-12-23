// Limit daylight per unit of terrain reflectance in exposed linear light.
// A common ceiling on the final colour would flatten snow and sunlit rock
// to the same grey as grass. Use the finished albedo, including deposited
// snow, to keep those differences even on slopes facing straight into sun.
float TerrainShoulder(float3 reflected, float3 albedo, float sunHeight, float inverseExposure)
{
    if (sunHeight <= 0.0 || inverseExposure <= 0.0)
    {
        return 1.0;
    }

    const float3 luma = float3(0.2126, 0.7152, 0.0722);
    float reflectance = saturate(dot(albedo, luma));
    // The small floor protects dark texels. The same upper bound applies
    // in every level, with the last resolved exposure shared by the sky.
    // Midtone soil and grass reach middle grey in strong sun. Leave a
    // steeper response at high reflectance for ice, snow and pale rock.
    float ceiling = min(0.90, 0.015 + reflectance * (0.48 + 0.76 * reflectance)) * inverseExposure;

    // Join the unmodified response with slope one, approaching the ceiling
    // smoothly. Scale RGB together to avoid hue shifts at the shoulder.
    float knee = 0.5 * ceiling;
    float luminance = dot(reflected, luma);
    float excess = max(0.0, luminance - knee);
    float removed = excess * (excess / (ceiling - knee + excess));
    return 1.0 - smoothstep(0.0, 0.18, sunHeight) * removed / max(luminance, 1e-6);
}
