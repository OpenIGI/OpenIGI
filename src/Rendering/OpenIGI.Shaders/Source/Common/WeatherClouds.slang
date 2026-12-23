#include "CloudTint.slang"

// Two-dimensional value noise on a curved layer above the eye. Use one hash
// per corner, with no angular seam or pole in the world-space projection.
float CloudHash(float2 cell)
{
    float3 h = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
    h += dot(h, h.yzx + 33.33);
    return frac((h.x + h.y) * h.z);
}

float CloudNoise(float2 p)
{
    float2 cell = floor(p);
    float2 t = frac(p);
    t = t * t * (3.0 - 2.0 * t);
    float a = lerp(CloudHash(cell), CloudHash(cell + float2(1.0, 0.0)), t.x);
    float b = lerp(CloudHash(cell + float2(0.0, 1.0)), CloudHash(cell + 1.0), t.x);
    return lerp(a, b, t.y);
}

float2 CloudOctave(float2 p)
{
    return float2(1.64 * p.x - 1.23 * p.y, 1.23 * p.x + 1.64 * p.y) + float2(13.2, 4.7);
}

// A broken bank with a varying top, projected at several heights. Wind
// translates the entire layer. As a sightline crosses its depth it can
// leave one cloud, pass through a gap, then meet another on the far side.
float BankHeight(float2 p)
{
    float2 q = CloudOctave(p);
    float2 r = CloudOctave(q);
    float2 s = CloudOctave(r);
    return 0.40 * CloudNoise(p) + 0.275 * CloudNoise(q) + 0.17 * CloudNoise(r)
        + 0.10 * CloudNoise(s) + 0.055 * CloudNoise(CloudOctave(s));
}

// Integrate extinction and in-scattered light front to back. Two offset
// height samples approximate occlusion along the low sun's path. Only the
// exposed parts of the bank get a warm rim, leaving cool pockets beneath.
float4 TwilightBank(float3 ray, float2 sun, float2 drift, float cover, float3 deck, float3 clear)
{
    float up = saturate(ray.z);
    float2 projected = ray.xy * (2.12 / sqrt(up * up + 0.01));
    float face = saturate(dot(ray.xy, sun));
    float scatter = face * face;
    float threshold = 0.5 + (0.5 - cover) * 0.60;
    float path = min(3.0, 0.92 / (up + 0.14));
    float3 shadow = deck * float3(0.46, 0.52, 0.59) + clear * float3(0.065, 0.09, 0.11);
    float3 warm = (0.07 + 1.32 * scatter) * (deck.r + 0.18 * clear.r)
        * float3(1.38, 0.40, 0.18) * exp(-up * 2.1);

    // Share wind-sheared detail along the short path through the layer.
    // Fade the finest octave as the projected footprint grows at the horizon.
    float2 uv = projected - drift;
    float2 warp = float2(CloudNoise(uv * 2.7), CloudNoise(uv * 2.7 + 8.5)) - 0.5;
    float2 fines = (uv + warp * 0.15) * 11.0;
    float2 grain = CloudOctave(fines);
    float erosion = 0.14 * (CloudNoise(fines) - 0.5) + 0.095 * (CloudNoise(grain) - 0.5)
        + smoothstep(0.1, 0.35, up) * 0.062 * (CloudNoise(CloudOctave(grain)) - 0.5);
    float3 radiance = 0.0;
    float through = 1.0;
    const int steps = 6;
    for (int i = 0; i < steps; i++)
    {
        float h = (float(i) + 0.5) / float(steps);
        float2 p = uv + projected * (0.105 * h) + warp * 0.32;
        float bank = BankHeight(p) + erosion;
        float height = threshold + 0.20 * h * h;
        float density = smoothstep(height - 0.075, height + 0.095, bank);
        float extinction = exp(-density * path * (3.4 / float(steps)));
        float nearSun = CloudNoise(p + sun * 0.22);
        float farSun = CloudNoise(p + sun * 0.68);
        float occlusion = max(0.0, nearSun - height) + 0.55 * max(0.0, farSun - height);
        float lit = exp(-6.0 * occlusion - 4.0 * max(0.0, bank - height));
        float3 source = shadow * (0.77 + h * 0.7) + warm * lit * (0.62 + h);
        radiance += through * (1.0 - extinction) * source;
        through *= extinction;
    }

    // High ice streaks shear past the lower clouds at a different speed.
    float2 veil = projected * float2(1.2, 4.0) - drift * 0.38;
    veil.y += 0.86 * CloudNoise(veil * 0.6);
    float cirrus = smoothstep(0.35, 0.76, BankHeight(veil)) * 0.83 * cover;
    float3 high = lerp(clear, deck + warm * 0.66, cirrus);
    return float4(radiance + through * high, 1.0 - through * (1.0 - cirrus));
}

// The sky table includes the average cloud contribution. Redistribute it
// across the visible sky, retaining the mean at the horizon where distant
// cloud layers overlap. Local opacity also masks the discs and the stars.
float3 WeatherClouds(float4 sky, float3 ray, float3 lightDir, float meanCover,
    float2 drift, float sunHeight, float dusk, float2 solarDirection, out float opacity)
{
    opacity = meanCover;
    if (meanCover <= 0.0 || ray.z <= 0.0)
    {
        return sky.rgb;
    }

    float up = saturate(ray.z);
    float detail = smoothstep(0.0, 0.17, up);
    float2 p = ray.xy * (2.1 / sqrt(up * up + 0.018)) - drift;
    float2 q = CloudOctave(p);
    float2 r = CloudOctave(q);
    float2 s = CloudOctave(r);
    float mass = 0.47 * CloudNoise(p) + 0.26 * CloudNoise(q) + 0.15 * CloudNoise(r)
        + 0.08 * CloudNoise(s) + 0.04 * CloudNoise(CloudOctave(s));
    float threshold = 0.5 + (0.5 - meanCover) * 0.54;
    float local = smoothstep(threshold - 0.085, threshold + 0.085, mass);
    local *= smoothstep(0.0, 0.14, meanCover);
    local = lerp(local, 1.0, smoothstep(0.78, 1.0, meanCover));
    opacity = lerp(meanCover, local, detail);

    float3 deck = sky.a * CloudTint(sunHeight, dusk, up);
    // At high coverage the clear component is tiny. Fade out the inversion
    // before half-float quantisation could amplify small errors in that term.
    float3 clear = max(sky.rgb - deck * meanCover, 0.0) / max(1.0 - meanCover, 0.08);
    float3 base = sky.rgb + (deck - clear) * (opacity - meanCover);

    // A brighter windward edge in the direction of the light, a denser
    // underside in thick patches, and broad forward scatter around the source.
    float toward = saturate(dot(ray, lightDir));
    float slope = CloudNoise(p + lightDir.xy * 0.14) - CloudNoise(p);
    float edge = saturate(1.0 - abs(mass - threshold) * 5.0);
    float shade = (0.5 - mass) * 1.05 - slope * 0.75
        + (0.16 + edge * 0.45) * pow(toward, 7.0);
    float3 result = max(base + deck * (shade * opacity * detail), 0.0);
    if (dusk > 0.0)
    {
        float4 bank = TwilightBank(ray, normalize(solarDirection), drift, meanCover, deck, clear);
        float weight = dusk * smoothstep(0.0, 0.095, up) * smoothstep(0.0, 0.14, meanCover);
        result = lerp(result, bank.rgb, weight);
        opacity = lerp(opacity, bank.a, weight);
    }

    return result;
}
