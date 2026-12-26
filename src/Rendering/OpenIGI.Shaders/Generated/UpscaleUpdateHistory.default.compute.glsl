#version 430
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

layout(binding = 0, std140) uniform Params_std140
{
    vec4 _input;
    vec4 history;
    vec4 control;
    vec4 control2;
    vec4 control3;
} p;

layout(binding = 0, rgba16f) uniform restrict writeonly image2D uHistoryColour;
layout(binding = 1, r8) uniform restrict writeonly image2D uHistoryMetadata;
layout(binding = 1) uniform sampler2D _2559;
layout(binding = 9) uniform sampler2D _2561;
layout(binding = 2) uniform sampler2D _2563;
layout(binding = 5) uniform sampler2D _2565;
layout(binding = 7) uniform sampler2D _2567;
layout(binding = 8) uniform sampler2D _2569;
layout(binding = 6) uniform sampler2D _2572;
layout(binding = 0) uniform sampler2D _2575;
layout(binding = 3) uniform sampler2D _2577;
layout(binding = 4) uniform sampler2D _2579;

void main()
{
    {
        ivec2 _320 = ivec2(gl_GlobalInvocationID.xy);
        ivec2 _330 = ivec2(p.history.xy);
        bool offScreen;
        if (_320.x >= _330.x)
        {
            offScreen = true;
        }
        else
        {
            offScreen = _320.y >= _330.y;
        }
        if (!(offScreen))
        {
            float _350 = max(1.0, p.control.y);
            vec2 jitter = vec2(p.control.w, p.control2.x);
            ivec2 _367 = ivec2(p._input.xy);
            vec2 inputPos_1 = ((vec2(_320) + vec2(0.5)) * p._input.xy) / p.history.xy;
            vec2 uv = inputPos_1 / p._input.xy;
            vec2 uvJ = uv + (jitter / p._input.xy);
            vec4 _400 = textureGather(_2561, uvJ);
            if (p.control.x < 0.5)
            {
                imageStore(uHistoryColour, ivec2(gl_GlobalInvocationID.xy), vec4(max(textureLod(_2559, uv, 0.0).xyz, vec3(0.0)), 1.0));
                imageStore(uHistoryMetadata, ivec2(gl_GlobalInvocationID.xy), vec4(1.0, 0.0, 0.0, 0.0));
            }
            else
            {
                vec2 v = textureLod(_2563, uvJ, 0.0).xy;
                vec2 prevUv = uv - v;
                vec2 grid;
                if (abs(p.control.z - p.control3.w) > 9.9999997473787516355514526367188e-06)
                {
                    grid = p.history.xy / vec2(max(p.control3.w, 1.0));
                }
                else
                {
                    grid = p._input.xy;
                }
                float _468 = length(v * grid);
                if (any(lessThan(prevUv, vec2(0.0))))
                {
                    offScreen = true;
                }
                else
                {
                    offScreen = any(greaterThan(prevUv, vec2(1.0)));
                }
                float believable;
                if (p.control2.y > 0.5)
                {
                    believable = textureLod(_2565, uvJ, 0.0).x;
                }
                else
                {
                    believable = 1.0;
                }
                float shading;
                if (p.control2.w > 0.5)
                {
                    shading = textureLod(_2567, uvJ, 0.0).x;
                }
                else
                {
                    shading = 1.0;
                }
                float relaxClamp;
                if (p.control2.w > 0.5)
                {
                    relaxClamp = textureLod(_2569, uvJ, 0.0).x;
                }
                else
                {
                    relaxClamp = 1.0;
                }
                bool _16;
                if (offScreen)
                {
                    _16 = true;
                }
                else
                {
                    _16 = believable < 0.5;
                }
                if (_16)
                {
                    relaxClamp = 0.0;
                }
                float _542 = relaxClamp;
                float relaxClamp_1 = _542 * believable;
                float refine;
                if (offScreen)
                {
                    refine = 0.0;
                }
                else
                {
                    refine = clamp(((16.0 * believable) * shading) - 13.0, 0.0, 1.0);
                }
                float _559 = mix(1.0, max(p.control.z, 1.0), refine);
                vec2 inputPos;
                float lerpAmt;
                if (p.control2.z > 0.5)
                {
                    if (offScreen)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = believable < 0.5;
                    }
                    if (_16)
                    {
                        lerpAmt = 1.0;
                    }
                    else
                    {
                        lerpAmt = clamp(1.0 - (4.0 * min(shading, relaxClamp_1)), 0.0, 1.0);
                    }
                    inputPos = inputPos_1 + (texelFetch(_2572, ivec3(clamp(ivec2(inputPos_1 + jitter), ivec2(0), _367 - ivec2(1)), 0).xy, 0).xy * lerpAmt);
                }
                else
                {
                    inputPos = inputPos_1;
                }
                ivec2 _609 = ivec2(floor(inputPos - vec2(1.0)));
                float cov;
                vec3 sumColour;
                {
                    int _614 = _609.x;
                    if (_614 < 0)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _609.y < 0;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _614 >= _367.x;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _609.y >= _367.y;
                    }
                    if (_16)
                    {
                        sumColour = vec3(0.0);
                        lerpAmt = 0.0;
                        cov = 0.0;
                    }
                    else
                    {
                        vec2 _652 = ((vec2(_609) + vec2(0.5)) - jitter) - inputPos;
                        float _1850 = clamp((_559 * _559) * dot(_652, _652), 0.0, 1.0);
                        float _1857 = clamp(((1.0 - (1.89999997615814208984375 * _1850)) + ((0.89999997615814208984375 * _1850) * _1850)) + 0.004999999888241291046142578125, 0.0, 1.0);
                        vec3 _679 = max(texelFetch(_2575, ivec3(_609, 0).xy, 0).xyz, vec3(0.0));
                        vec3 _1861 = _679 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                        float hw = _1857 * max(9.9999997473787516355514526367188e-05, 1.0 / (((_1861.x + (2.0 * _1861.y)) + _1861.z) + 4.0));
                        sumColour = _679 * hw;
                        lerpAmt = hw;
                        cov = _1857;
                    }
                }
                {
                    ivec2 kk = _609 + ivec2(1, 0);
                    int _719 = kk.x;
                    if (_719 < 0)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk.y < 0;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _719 >= _367.x;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk.y >= _367.y;
                    }
                    if (!(_16))
                    {
                        vec2 _753 = ((vec2(kk) + vec2(0.5)) - jitter) - inputPos;
                        float _1882 = clamp((_559 * _559) * dot(_753, _753), 0.0, 1.0);
                        float _1889 = clamp(((1.0 - (1.89999997615814208984375 * _1882)) + ((0.89999997615814208984375 * _1882) * _1882)) + 0.004999999888241291046142578125, 0.0, 1.0);
                        vec3 _761 = max(texelFetch(_2575, ivec3(kk, 0).xy, 0).xyz, vec3(0.0));
                        vec3 _1893 = _761 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                        float hw_1 = _1889 * max(9.9999997473787516355514526367188e-05, 1.0 / (((_1893.x + (2.0 * _1893.y)) + _1893.z) + 4.0));
                        sumColour += (_761 * hw_1);
                        lerpAmt += hw_1;
                        cov += _1889;
                    }
                }
                {
                    ivec2 kk_1 = _609 + ivec2(2, 0);
                    int _781 = kk_1.x;
                    if (_781 < 0)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_1.y < 0;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _781 >= _367.x;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_1.y >= _367.y;
                    }
                    if (!(_16))
                    {
                        vec2 _815 = ((vec2(kk_1) + vec2(0.5)) - jitter) - inputPos;
                        float _1914 = clamp((_559 * _559) * dot(_815, _815), 0.0, 1.0);
                        float _1921 = clamp(((1.0 - (1.89999997615814208984375 * _1914)) + ((0.89999997615814208984375 * _1914) * _1914)) + 0.004999999888241291046142578125, 0.0, 1.0);
                        vec3 _823 = max(texelFetch(_2575, ivec3(kk_1, 0).xy, 0).xyz, vec3(0.0));
                        vec3 _1925 = _823 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                        float hw_2 = _1921 * max(9.9999997473787516355514526367188e-05, 1.0 / (((_1925.x + (2.0 * _1925.y)) + _1925.z) + 4.0));
                        sumColour += (_823 * hw_2);
                        lerpAmt += hw_2;
                        cov += _1921;
                    }
                }
                {
                    ivec2 kk_2 = _609 + ivec2(0, 1);
                    int _850 = kk_2.x;
                    if (_850 < 0)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_2.y < 0;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _850 >= _367.x;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_2.y >= _367.y;
                    }
                    if (!(_16))
                    {
                        vec2 _884 = ((vec2(kk_2) + vec2(0.5)) - jitter) - inputPos;
                        float _1946 = clamp((_559 * _559) * dot(_884, _884), 0.0, 1.0);
                        float _1953 = clamp(((1.0 - (1.89999997615814208984375 * _1946)) + ((0.89999997615814208984375 * _1946) * _1946)) + 0.004999999888241291046142578125, 0.0, 1.0);
                        vec3 _892 = max(texelFetch(_2575, ivec3(kk_2, 0).xy, 0).xyz, vec3(0.0));
                        vec3 _1957 = _892 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                        float hw_3 = _1953 * max(9.9999997473787516355514526367188e-05, 1.0 / (((_1957.x + (2.0 * _1957.y)) + _1957.z) + 4.0));
                        sumColour += (_892 * hw_3);
                        lerpAmt += hw_3;
                        cov += _1953;
                    }
                }
                {
                    ivec2 kk_3 = _609 + ivec2(1);
                    int _912 = kk_3.x;
                    if (_912 < 0)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_3.y < 0;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _912 >= _367.x;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_3.y >= _367.y;
                    }
                    if (!(_16))
                    {
                        vec2 _946 = ((vec2(kk_3) + vec2(0.5)) - jitter) - inputPos;
                        float _1978 = clamp((_559 * _559) * dot(_946, _946), 0.0, 1.0);
                        float _1985 = clamp(((1.0 - (1.89999997615814208984375 * _1978)) + ((0.89999997615814208984375 * _1978) * _1978)) + 0.004999999888241291046142578125, 0.0, 1.0);
                        vec3 _954 = max(texelFetch(_2575, ivec3(kk_3, 0).xy, 0).xyz, vec3(0.0));
                        vec3 _1989 = _954 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                        float hw_4 = _1985 * max(9.9999997473787516355514526367188e-05, 1.0 / (((_1989.x + (2.0 * _1989.y)) + _1989.z) + 4.0));
                        sumColour += (_954 * hw_4);
                        lerpAmt += hw_4;
                        cov += _1985;
                    }
                }
                {
                    ivec2 kk_4 = _609 + ivec2(2, 1);
                    int _974 = kk_4.x;
                    if (_974 < 0)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_4.y < 0;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _974 >= _367.x;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_4.y >= _367.y;
                    }
                    if (!(_16))
                    {
                        vec2 _1008 = ((vec2(kk_4) + vec2(0.5)) - jitter) - inputPos;
                        float _2010 = clamp((_559 * _559) * dot(_1008, _1008), 0.0, 1.0);
                        float _2017 = clamp(((1.0 - (1.89999997615814208984375 * _2010)) + ((0.89999997615814208984375 * _2010) * _2010)) + 0.004999999888241291046142578125, 0.0, 1.0);
                        vec3 _1016 = max(texelFetch(_2575, ivec3(kk_4, 0).xy, 0).xyz, vec3(0.0));
                        vec3 _2021 = _1016 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                        float hw_5 = _2017 * max(9.9999997473787516355514526367188e-05, 1.0 / (((_2021.x + (2.0 * _2021.y)) + _2021.z) + 4.0));
                        sumColour += (_1016 * hw_5);
                        lerpAmt += hw_5;
                        cov += _2017;
                    }
                }
                {
                    ivec2 kk_5 = _609 + ivec2(0, 2);
                    int _1043 = kk_5.x;
                    if (_1043 < 0)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_5.y < 0;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _1043 >= _367.x;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_5.y >= _367.y;
                    }
                    if (!(_16))
                    {
                        vec2 _1077 = ((vec2(kk_5) + vec2(0.5)) - jitter) - inputPos;
                        float _2042 = clamp((_559 * _559) * dot(_1077, _1077), 0.0, 1.0);
                        float _2049 = clamp(((1.0 - (1.89999997615814208984375 * _2042)) + ((0.89999997615814208984375 * _2042) * _2042)) + 0.004999999888241291046142578125, 0.0, 1.0);
                        vec3 _1085 = max(texelFetch(_2575, ivec3(kk_5, 0).xy, 0).xyz, vec3(0.0));
                        vec3 _2053 = _1085 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                        float hw_6 = _2049 * max(9.9999997473787516355514526367188e-05, 1.0 / (((_2053.x + (2.0 * _2053.y)) + _2053.z) + 4.0));
                        sumColour += (_1085 * hw_6);
                        lerpAmt += hw_6;
                        cov += _2049;
                    }
                }
                {
                    ivec2 kk_6 = _609 + ivec2(1, 2);
                    int _1105 = kk_6.x;
                    if (_1105 < 0)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_6.y < 0;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _1105 >= _367.x;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_6.y >= _367.y;
                    }
                    if (!(_16))
                    {
                        vec2 _1139 = ((vec2(kk_6) + vec2(0.5)) - jitter) - inputPos;
                        float _2074 = clamp((_559 * _559) * dot(_1139, _1139), 0.0, 1.0);
                        float _2081 = clamp(((1.0 - (1.89999997615814208984375 * _2074)) + ((0.89999997615814208984375 * _2074) * _2074)) + 0.004999999888241291046142578125, 0.0, 1.0);
                        vec3 _1147 = max(texelFetch(_2575, ivec3(kk_6, 0).xy, 0).xyz, vec3(0.0));
                        vec3 _2085 = _1147 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                        float hw_7 = _2081 * max(9.9999997473787516355514526367188e-05, 1.0 / (((_2085.x + (2.0 * _2085.y)) + _2085.z) + 4.0));
                        sumColour += (_1147 * hw_7);
                        lerpAmt += hw_7;
                        cov += _2081;
                    }
                }
                {
                    ivec2 kk_7 = _609 + ivec2(2);
                    int _1167 = kk_7.x;
                    if (_1167 < 0)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_7.y < 0;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = _1167 >= _367.x;
                    }
                    if (_16)
                    {
                        _16 = true;
                    }
                    else
                    {
                        _16 = kk_7.y >= _367.y;
                    }
                    if (!(_16))
                    {
                        vec2 _1201 = ((vec2(kk_7) + vec2(0.5)) - jitter) - inputPos;
                        float _2106 = clamp((_559 * _559) * dot(_1201, _1201), 0.0, 1.0);
                        float _2113 = clamp(((1.0 - (1.89999997615814208984375 * _2106)) + ((0.89999997615814208984375 * _2106) * _2106)) + 0.004999999888241291046142578125, 0.0, 1.0);
                        vec3 _1209 = max(texelFetch(_2575, ivec3(kk_7, 0).xy, 0).xyz, vec3(0.0));
                        vec3 _2117 = _1209 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                        float hw_8 = _2113 * max(9.9999997473787516355514526367188e-05, 1.0 / (((_2117.x + (2.0 * _2117.y)) + _2117.z) + 4.0));
                        lerpAmt += hw_8;
                        sumColour += (_1209 * hw_8);
                        cov += _2113;
                    }
                }
                vec3 current;
                if (lerpAmt > 9.9999999747524270787835121154785e-07)
                {
                    current = sumColour / vec3(lerpAmt);
                }
                else
                {
                    current = max(textureLod(_2559, uvJ, 0.0).xyz, vec3(0.0));
                }
                float _1245 = clamp(cov, 0.0, 1.0);
                vec4 sampled = textureLod(_2559, uvJ + (vec2(-1.0) / p._input.xy), 0.0);
                vec3 _2136 = max(sampled.xyz, vec3(0.0)) * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                vec3 _2139 = _2136 / (_2136 + vec3(0.17000000178813934326171875));
                vec3 _2140 = _2139 * _2139;
                vec4 sampled_1 = textureLod(_2559, uvJ + (vec2(0.0, -1.0) / p._input.xy), 0.0);
                vec3 _2150 = max(sampled_1.xyz, vec3(0.0)) * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                vec3 _2153 = _2150 / (_2150 + vec3(0.17000000178813934326171875));
                vec3 _2154 = _2153 * _2153;
                vec4 sampled_2 = textureLod(_2559, uvJ + (vec2(1.0, -1.0) / p._input.xy), 0.0);
                vec3 _2164 = max(sampled_2.xyz, vec3(0.0)) * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                vec3 _2167 = _2164 / (_2164 + vec3(0.17000000178813934326171875));
                vec3 _2168 = _2167 * _2167;
                vec4 sampled_3 = textureLod(_2559, uvJ + (vec2(-1.0, 0.0) / p._input.xy), 0.0);
                vec3 _2178 = max(sampled_3.xyz, vec3(0.0)) * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                vec3 _2181 = _2178 / (_2178 + vec3(0.17000000178813934326171875));
                vec3 _2182 = _2181 * _2181;
                vec4 sampled_4 = textureLod(_2559, uvJ, 0.0);
                vec3 _2192 = max(sampled_4.xyz, vec3(0.0)) * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                vec3 _2195 = _2192 / (_2192 + vec3(0.17000000178813934326171875));
                vec3 _2196 = _2195 * _2195;
                vec4 sampled_5 = textureLod(_2559, uvJ + (vec2(1.0, 0.0) / p._input.xy), 0.0);
                vec3 _2206 = max(sampled_5.xyz, vec3(0.0)) * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                vec3 _2209 = _2206 / (_2206 + vec3(0.17000000178813934326171875));
                vec3 _2210 = _2209 * _2209;
                vec4 sampled_6 = textureLod(_2559, uvJ + (vec2(-1.0, 1.0) / p._input.xy), 0.0);
                vec3 _2220 = max(sampled_6.xyz, vec3(0.0)) * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                vec3 _2223 = _2220 / (_2220 + vec3(0.17000000178813934326171875));
                vec3 _2224 = _2223 * _2223;
                vec4 sampled_7 = textureLod(_2559, uvJ + (vec2(0.0, 1.0) / p._input.xy), 0.0);
                vec3 _2234 = max(sampled_7.xyz, vec3(0.0)) * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                vec3 _2237 = _2234 / (_2234 + vec3(0.17000000178813934326171875));
                vec3 _2238 = _2237 * _2237;
                vec4 sampled_8 = textureLod(_2559, uvJ + (vec2(1.0) / p._input.xy), 0.0);
                vec3 _2248 = max(sampled_8.xyz, vec3(0.0)) * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                vec3 _2251 = _2248 / (_2248 + vec3(0.17000000178813934326171875));
                vec3 _2252 = _2251 * _2251;
                vec3 m1_1 = (((((((_2140 + _2154) + _2168) + _2182) + _2196) + _2210) + _2224) + _2238) + _2252;
                float _1435 = clamp(4.0 * max(0.0, max(max(max(max(max(max(max(max(max(0.0, sampled.w - 1.0), sampled_1.w - 1.0), sampled_2.w - 1.0), sampled_3.w - 1.0), sampled_4.w - 1.0), sampled_5.w - 1.0), sampled_6.w - 1.0), sampled_7.w - 1.0), sampled_8.w - 1.0)), 0.0, 1.0);
                vec3 mu = m1_1 * vec3(0.111111111938953399658203125);
                vec3 _1444 = sqrt(max(((((((((((_2140 * _2140) + (_2154 * _2154)) + (_2168 * _2168)) + (_2182 * _2182)) + (_2196 * _2196)) + (_2210 * _2210)) + (_2224 * _2224)) + (_2238 * _2238)) + (_2252 * _2252)) * vec3(0.111111111938953399658203125)) - (vec3(0.012345679104328155517578125) * (m1_1 * m1_1)), vec3(0.0)));
                vec3 _1446 = max(min(min(min(min(min(min(min(min(min(vec3(1000000015047466219876688855040.0), _2140), _2154), _2168), _2182), _2196), _2210), _2224), _2238), _2252), mu - _1444);
                vec3 _1448 = min(max(max(max(max(max(max(max(max(max(vec3(-1000000015047466219876688855040.0), _2140), _2154), _2168), _2182), _2196), _2210), _2224), _2238), _2252), mu + _1444);
                if (offScreen)
                {
                    imageStore(uHistoryColour, ivec2(gl_GlobalInvocationID.xy), vec4(current, 1.0 - _1435));
                    imageStore(uHistoryMetadata, ivec2(gl_GlobalInvocationID.xy), vec4(1.0 / _350, 0.0, 0.0, 0.0));
                }
                else
                {
                    if (believable < 0.5)
                    {
                        imageStore(uHistoryColour, ivec2(gl_GlobalInvocationID.xy), vec4(current, 1.0 - _1435));
                        imageStore(uHistoryMetadata, ivec2(gl_GlobalInvocationID.xy), vec4(_1245 / _350, 0.0, 0.0, 0.0));
                    }
                    else
                    {
                        vec2 _2265 = prevUv * p.history.xy;
                        vec2 _2268 = floor(_2265 - vec2(0.5));
                        vec2 _2270 = _2268 + vec2(0.5);
                        vec2 _2271 = _2265 - _2270;
                        vec2 _2272 = _2271 * 0.5;
                        vec2 _2278 = _2271 * (vec2(-0.5) + (_2271 * (vec2(1.0) - _2272)));
                        vec2 _2279 = _2271 * _2271;
                        vec2 _2280 = _2271 * 1.5;
                        vec2 _2291 = _2271 * (vec2(0.5) + (_2271 * (vec2(2.0) - _2280)));
                        vec2 _2294 = _2279 * (vec2(-0.5) + _2272);
                        vec2 _2295 = (vec2(1.0) + (_2279 * (vec2(-2.5) + _2280))) + _2291;
                        vec2 _2305 = (_2268 + vec2(-0.5)) * p.history.zw;
                        vec2 _2308 = (_2270 + (_2291 / max(_2295, vec2(9.9999997473787516355514526367188e-06)))) * p.history.zw;
                        vec2 _2311 = (_2268 + vec2(2.5)) * p.history.zw;
                        float _2312 = _2305.x;
                        float _2313 = _2308.x;
                        float _2314 = _2311.x;
                        float _2315 = _2305.y;
                        float _2316 = _2308.y;
                        float _2317 = _2311.y;
                        float _2318 = _2278.x;
                        float _2319 = _2295.x;
                        float _2320 = _2294.x;
                        float _2321 = _2278.y;
                        float _2322 = _2295.y;
                        float _2323 = _2294.y;
                        vec4 _2403 = ((((((((textureLod(_2577, _2305, 0.0) * (_2318 * _2321)) + (textureLod(_2577, vec2(_2313, _2315), 0.0) * (_2319 * _2321))) + (textureLod(_2577, vec2(_2314, _2315), 0.0) * (_2320 * _2321))) + (textureLod(_2577, vec2(_2312, _2316), 0.0) * (_2318 * _2322))) + (textureLod(_2577, _2308, 0.0) * (_2319 * _2322))) + (textureLod(_2577, vec2(_2314, _2316), 0.0) * (_2320 * _2322))) + (textureLod(_2577, vec2(_2312, _2317), 0.0) * (_2318 * _2323))) + (textureLod(_2577, vec2(_2313, _2317), 0.0) * (_2319 * _2323))) + (textureLod(_2577, _2311, 0.0) * (_2320 * _2323));
                        vec3 _1631 = max(_2403.xyz, vec3(0.0));
                        float count = _350 * textureLod(_2579, prevUv, 0.0).x;
                        bool _2404;
                        if (any(isnan(_1631)))
                        {
                            _2404 = true;
                        }
                        else
                        {
                            _2404 = any(isinf(_1631));
                        }
                        if (!(!_2404))
                        {
                            offScreen = true;
                        }
                        else
                        {
                            offScreen = count < 0.001000000047497451305389404296875;
                        }
                        if (offScreen)
                        {
                            imageStore(uHistoryColour, ivec2(gl_GlobalInvocationID.xy), vec4(current, 1.0 - _1435));
                            imageStore(uHistoryMetadata, ivec2(gl_GlobalInvocationID.xy), vec4(_1245 / _350, 0.0, 0.0, 0.0));
                        }
                        else
                        {
                            vec3 _2419 = _1631 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                            vec3 _2422 = _2419 / (_2419 + vec3(0.17000000178813934326171875));
                            vec3 _2423 = _2422 * _2422;
                            vec3 centre = (_1446 + _1448) * 0.5;
                            vec3 e = _2423 - centre;
                            vec3 ratio = abs(e) / max((_1448 - _1446) * 0.5, vec3(9.9999997473787516355514526367188e-06));
                            float _1698 = max(ratio.x, max(ratio.y, ratio.z));
                            vec3 h;
                            if (_1698 > 1.0)
                            {
                                h = centre + (e / vec3(_1698));
                            }
                            else
                            {
                                h = _2423;
                            }
                            vec3 _2433 = sqrt(max(h, vec3(0.0)));
                            vec3 _2441 = ((_2433 * 0.17000000178813934326171875) / max(vec3(1.0) - _2433, vec3(9.9999997473787516355514526367188e-05))) / vec3(max(p.control3.x, 9.9999997473787516355514526367188e-05));
                            float _1728 = clamp(1.0 - _2403.w, 0.0, 1.0);
                            float _1730 = min(relaxClamp_1, 1.0 - _1728);
                            if (max(max(_400.x, _400.y), max(_400.z, _400.w)) >= 0.89999997615814208984375)
                            {
                                relaxClamp = _1730 * clamp(1.0 - _468, 0.0, 1.0);
                            }
                            else
                            {
                                relaxClamp = _1730;
                            }
                            vec3 _2451 = _2441 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                            float wClip = (1.0 - relaxClamp) * max(9.9999997473787516355514526367188e-05, 1.0 / (((_2451.x + (2.0 * _2451.y)) + _2451.z) + 4.0));
                            vec3 _2470 = _1631 * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                            float wLin = relaxClamp * max(9.9999997473787516355514526367188e-05, 1.0 / (((_2470.x + (2.0 * _2470.y)) + _2470.z) + 4.0));
                            vec3 hist = ((_2441 * wClip) + (_1631 * wLin)) / vec3(max(wClip + wLin, 9.9999999747524270787835121154785e-07));
                            float _1760 = min(min(count + _1245, _350), mix(_350, 3.0, clamp(_468 * 0.125, 0.0, 1.0)));
                            float blend;
                            if (_1760 > 9.9999999747524270787835121154785e-07)
                            {
                                blend = clamp(_1245 / _1760, 0.0, 1.0);
                            }
                            else
                            {
                                blend = 1.0;
                            }
                            float _2493 = (current.x + (2.0 * current.y)) + current.z;
                            float _2501 = (hist.x + (2.0 * hist.y)) + hist.z;
                            float _1807 = max(max(max(blend, 1.0 - max(1.0 - (clamp(1.0 - (4.0 / _350), 0.0, 1.0) * clamp(_468, 0.0, 1.0)), clamp(abs(_2493 - _2501) / max(max(_2493, _2501), 9.9999997473787516355514526367188e-05), 0.0, 1.0))), clamp(2.0 * (0.5 - min(shading, relaxClamp)), 0.0, 1.0)), 0.85000002384185791015625 * _1435);
                            vec3 _2505 = current * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                            float wc = _1807 * max(9.9999997473787516355514526367188e-05, 1.0 / (((_2505.x + (2.0 * _2505.y)) + _2505.z) + 4.0));
                            vec3 _2524 = hist * max(p.control3.x, 9.9999997473787516355514526367188e-05);
                            float wh = (1.0 - _1807) * max(9.9999997473787516355514526367188e-05, 1.0 / (((_2524.x + (2.0 * _2524.y)) + _2524.z) + 4.0));
                            imageStore(uHistoryColour, ivec2(gl_GlobalInvocationID.xy), vec4(max(((current * wc) + (hist * wh)) / vec3(max(wc + wh, 9.9999999747524270787835121154785e-07)), vec3(0.0)), 1.0 - max(_1435, 0.5 * _1728)));
                            imageStore(uHistoryMetadata, ivec2(gl_GlobalInvocationID.xy), vec4(min(_1760, max(_1245, 0.25) / max(_1807, 0.001000000047497451305389404296875)) / _350, 0.0, 0.0, 0.0));
                        }
                    }
                }
            }
        }
    }
}

