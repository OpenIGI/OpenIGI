#version 430
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

uniform ivec2 _248_comp[4] = ivec2[](ivec2(1, 0), ivec2(-1, 0), ivec2(0, 1), ivec2(0, -1));

layout(binding = 0, std140) uniform Globals_std140
{
    int uWidth;
    int uHeight;
    int uRadius;
    int uProbeStep;
    int uProbeFrame;
    int uAccum;
    int uPosition;
    int uSceneNormal;
} g;

layout(binding = 0, rgba16f) uniform restrict writeonly image2D uFiltered;
layout(binding = 1) uniform sampler2D _598;
layout(binding = 0) uniform sampler2D _601;
layout(binding = 2) uniform sampler2D _604;
layout(binding = 3) uniform sampler2D _606;

void main()
{
    {
        ivec2 _95 = ivec2(gl_GlobalInvocationID.xy);
        bool _7;
        if (_95.x >= g.uWidth)
        {
            _7 = true;
        }
        else
        {
            _7 = _95.y >= g.uHeight;
        }
        if (!(_7))
        {
            ivec2 _121 = ivec3(_95, 0).xy;
            vec4 sampled = texelFetch(_598, _121, 0);
            vec4 sampled_1 = texelFetch(_601, _121, 0);
            if (sampled.w <= 0.0)
            {
                imageStore(uFiltered, ivec2(gl_GlobalInvocationID.xy), sampled_1);
            }
            else
            {
                vec3 _144 = sampled.xyz;
                uvec2 _465 = uvec2(textureSize(_604, 0));
                ivec2 _472 = ivec2(int(_465.x), int(_465.y));
                vec4 _520 = texture(_606, (vec2(min(((_95 * ivec2(g.uProbeStep)) + max(ivec2(0), (ivec2(g.uProbeStep / 2, g.uProbeStep / 2) - ivec2(g.uProbeFrame & 1, (g.uProbeFrame >> 1) & 1)))), (_472 - ivec2(1)))) + vec2(0.5)) / vec2(_472));
                vec3 _495 = (_520.xyz * 2.0) - vec3(1.0);
                float _496 = length(_495);
                vec3 _461;
                if (_496 > 0.001000000047497451305389404296875)
                {
                    _461 = _495 / vec3(_496);
                }
                else
                {
                    _461 = vec3(0.0);
                }
                int i = 0;
                float spacing = 0.0;
                float spacingCount = 0.0;
                for (;;)
                {
                    if (!(i < 4))
                    {
                        break;
                    }
                    vec4 sampled_2 = texelFetch(_598, ivec3(clamp(_95 + _248_comp[i], ivec2(0), ivec2(g.uWidth - 1, g.uHeight - 1)), 0).xy, 0);
                    if (sampled_2.w > 0.0)
                    {
                        spacing += length(sampled_2.xyz - _144);
                        spacingCount += 1.0;
                    }
                    i++;
                    continue;
                }
                if (spacingCount > 0.0)
                {
                    spacing /= spacingCount;
                }
                else
                {
                    spacing = 1.0;
                }
                float _307 = ((8.0 * spacing) * spacing) + 9.9999999747524270787835121154785e-07;
                int y = -g.uRadius;
                vec3 sum = vec3(0.0);
                float weight = 0.0;
                vec3 filtered;
                bool _28;
                float facing;
                vec3 _524;
                for (;;)
                {
                    if (!(y <= g.uRadius))
                    {
                        break;
                    }
                    int x = -g.uRadius;
                    filtered = sum;
                    float weight_1 = weight;
                    for (;;)
                    {
                        bool _59_ladder_break = false;
                        {
                            if (!(x <= g.uRadius))
                            {
                                _59_ladder_break = true;
                            }
                            else
                            {
                                ivec2 n = _95 + (ivec2(2) * ivec2(x, y));
                                if (any(lessThan(n, ivec2(0))))
                                {
                                    _7 = true;
                                }
                                else
                                {
                                    _7 = any(greaterThanEqual(n, ivec2(g.uWidth, g.uHeight)));
                                }
                                if (!(_7))
                                {
                                    ivec2 _356 = ivec3(n, 0).xy;
                                    vec4 sampled_3 = texelFetch(_598, _356, 0);
                                    if (!(sampled_3.w <= 0.0))
                                    {
                                        vec4 sampled_4 = texelFetch(_601, _356, 0);
                                        vec3 delta = sampled_3.xyz - _144;
                                        uvec2 _528 = uvec2(textureSize(_604, 0));
                                        ivec2 _535 = ivec2(int(_528.x), int(_528.y));
                                        vec4 _582 = texture(_606, (vec2(min(((n * ivec2(g.uProbeStep)) + max(ivec2(0), (ivec2(g.uProbeStep / 2, g.uProbeStep / 2) - ivec2(g.uProbeFrame & 1, (g.uProbeFrame >> 1) & 1)))), (_535 - ivec2(1)))) + vec2(0.5)) / vec2(_535));
                                        vec3 _558 = (_582.xyz * 2.0) - vec3(1.0);
                                        float _559 = length(_558);
                                        if (_559 > 0.001000000047497451305389404296875)
                                        {
                                            _524 = _558 / vec3(_559);
                                        }
                                        else
                                        {
                                            _524 = vec3(0.0);
                                        }
                                        if (dot(_461, _461) < 0.5)
                                        {
                                            _28 = true;
                                        }
                                        else
                                        {
                                            _28 = dot(_524, _524) < 0.5;
                                        }
                                        if (_28)
                                        {
                                            facing = 1.0;
                                        }
                                        else
                                        {
                                            float _586 = max(dot(_461, _524), 0.0);
                                            float _587 = _586 * _586;
                                            facing = _587 * _587;
                                        }
                                        float _395 = dot(delta, _461);
                                        float w = (exp((-(dot(delta, delta) + ((12.0 * _395) * _395))) / _307) * (sampled_4.w + 1.0)) * facing;
                                        filtered += (sampled_4.xyz * w);
                                        weight_1 += w;
                                    }
                                }
                            }
                        }
                        if (_59_ladder_break)
                        {
                            break;
                        }
                        x++;
                        continue;
                    }
                    y++;
                    sum = filtered;
                    weight = weight_1;
                    continue;
                }
                if (weight > 0.0)
                {
                    filtered = sum / vec3(weight);
                }
                else
                {
                    filtered = sampled_1.xyz;
                }
                imageStore(uFiltered, ivec2(gl_GlobalInvocationID.xy), vec4(filtered, sampled_1.w));
            }
        }
    }
}

