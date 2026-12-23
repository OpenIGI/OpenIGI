#version 430
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

struct _Array_std140_vector_float_4_4
{
    vec4 data[4];
};

struct _Array_std140_float4
{
    float data[4];
};

struct _Array_std140_vector_float_4_32
{
    vec4 data[32];
};

layout(binding = 0, std140) uniform Params_std140
{
    layout(row_major) mat4 viewToWorld;
    vec4 unproject;
    vec4 resolution;
    vec4 trace;
    vec4 cacheOrigin;
    vec4 cacheGrid;
    vec4 cacheAtlas;
    vec4 debug;
    vec4 cameraWorld;
    uvec4 records;
    vec4 sun;
    vec4 sunColour;
    vec4 ambient;
    vec4 field;
    _Array_std140_vector_float_4_4 sdfOrigin;
    _Array_std140_float4 sdfRange;
    vec4 shelter0;
    vec4 shelter1;
    vec4 shelter2;
    _Array_std140_vector_float_4_32 fixtures;
} p;

layout(binding = 1, std430) restrict readonly buffer StructuredBuffer
{
    ivec2 _member0[];
} uCells;

layout(binding = 2, std430) restrict readonly buffer uCellPages
{
    int _member0[];
} uCellPages_1;

layout(binding = 0, std430) restrict readonly buffer uPages
{
    vec4 _member0[];
} uPages_1;

layout(binding = 0, rgba16f) uniform restrict writeonly image2D uOut;
layout(binding = 0) uniform sampler2D _4995;
layout(binding = 1) uniform sampler2D _4998;
layout(binding = 2) uniform sampler2D _5000;
layout(binding = 8) uniform sampler2D _5003;
layout(binding = 7) uniform sampler3D _5005;
layout(binding = 3) uniform sampler2D _5008;
layout(binding = 4) uniform sampler2D _5010;
layout(binding = 5) uniform sampler2D _5012;
layout(binding = 6) uniform sampler2D _5014;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    bool _4047 = false;
    bool _3933 = false;
    bool _3819 = false;
    bool _3705 = false;
    bool _3591 = false;
    bool _3477 = false;
    bool _3087 = false;
    bool _2929 = false;
    bool _2771 = false;
    bool _2660 = false;
    {
        int gRoute = 0;
        ivec2 _59 = ivec2(gl_GlobalInvocationID.xy);
        bool _7;
        if (_59.x >= int(p.resolution.x))
        {
            _7 = true;
        }
        else
        {
            _7 = _59.y >= int(p.resolution.y);
        }
        if (!(_7))
        {
            vec4 sampled = texelFetch(_4995, ivec3(_59, 0).xy, 0);
            float _105 = sampled.w;
            if (_105 <= 0.0)
            {
                imageStore(uOut, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
            }
            else
            {
                vec3 _118 = normalize(sampled.xyz);
                vec2 ndc = (((vec2(_59) + vec2(0.5)) * p.resolution.zw) * 2.0) - vec2(1.0);
                vec3 _158 = vec3((ndc.x * _105) / p.unproject.x, ((-ndc.y) * _105) / p.unproject.y, _105) * mat3(spvWorkaroundRowMajor(p.viewToWorld)[0].xyz, spvWorkaroundRowMajor(p.viewToWorld)[1].xyz, spvWorkaroundRowMajor(p.viewToWorld)[2].xyz);
                vec3 _159 = normalize(_158);
                vec3 normalW;
                if (dot(_118, _159) > 0.0)
                {
                    normalW = -_118;
                }
                else
                {
                    normalW = _118;
                }
                vec3 _170 = normalize(reflect(_159, normalW));
                float _2194 = clamp(clamp(dot(normalW, -_159), 0.0, 1.0), 0.0, 1.0);
                float _2225 = sqrt(1.0 - ((1.0 - (_2194 * _2194)) * 0.4328254759311676025390625));
                float _2196 = 1.519999980926513671875 * _2225;
                float _2199 = (_2194 - _2196) / (_2194 + _2196);
                float _2200 = 1.519999980926513671875 * _2194;
                float _2203 = (_2200 - _2225) / (_2200 + _2225);
                float _2204 = _2199 * _2199;
                float _2207 = _2203 * _2203;
                float _2210 = (_2204 / (1.0 + _2204)) + (_2207 / (1.0 + _2207));
                vec3 _2227;
                {
                    gRoute = 0;
                    if (int(p.field.x) <= 0)
                    {
                        vec3 _2326;
                        {
                            if (p.cameraWorld.w > 0.5)
                            {
                                _2326 = vec3(0.0);
                            }
                            else
                            {
                                uvec2 _2355 = uvec2(textureSize(_4998, 0));
                                uint _2350 = _2355.x;
                                uint _2351 = _2355.y;
                                float _2382 = acos(clamp(sqrt(max(0.0, (p.trace.w * p.trace.w) - 40449600.0)) / p.trace.w, -1.0, 1.0));
                                float _2383 = 3.1415927410125732421875 - _2382;
                                float _2386 = acos(clamp(_170.z, -1.0, 1.0));
                                float _2372;
                                if (_2386 < _2383)
                                {
                                    _2372 = (1.0 - sqrt(max(0.0, 1.0 - (_2386 / _2383)))) * 0.5;
                                }
                                else
                                {
                                    _2372 = (sqrt(max(0.0, (_2386 - _2383) / max(_2382, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                }
                                float _2406 = atan(_170.y, _170.x);
                                float _2373;
                                if (_2406 < 0.0)
                                {
                                    _2373 = _2406 + 6.283185482025146484375;
                                }
                                else
                                {
                                    _2373 = _2406;
                                }
                                vec2 _2415 = vec2(_2373 * 0.15915493667125701904296875, _2372);
                                float _2360 = float(_2351);
                                _2415.y = min(_2415.y, (floor(_2360 * 0.5) - 1.0) / max(_2360 - 1.0, 1.0));
                                vec2 _2366 = vec2(float(_2350), float(_2351));
                                _2326 = textureLod(_5000, (_2415 * ((_2366 - vec2(1.0)) / _2366)) + (vec2(0.5) / _2366), 0.0).xyz * smoothstep(-0.100000001490116119384765625, 0.25, _170.z);
                            }
                        }
                        _2227 = _2326;
                    }
                    else
                    {
                        vec2 _2250 = _158.xy + p.cameraWorld.xy;
                        float _2254 = _158.z + p.cameraWorld.z;
                        vec2 _4959 = p.shelter0.xy;
                        float _4960 = p.shelter0.z;
                        float _4961 = p.shelter0.w;
                        float _4962 = p.shelter1.x;
                        float _4963 = p.shelter1.y;
                        vec2 _4965 = p.shelter2.xy;
                        float _4966 = p.shelter1.w;
                        bool _2470;
                        {
                            ivec2 _2523 = ivec2(floor((_2250 - _4959) * _4960));
                            bool _2524;
                            if (_4966 > 0.5)
                            {
                                _2524 = _2523.x >= 0;
                            }
                            else
                            {
                                _2524 = false;
                            }
                            if (_2524)
                            {
                                _2524 = _2523.y >= 0;
                            }
                            else
                            {
                                _2524 = false;
                            }
                            if (_2524)
                            {
                                _2524 = _2523.x < int(_4965.x);
                            }
                            else
                            {
                                _2524 = false;
                            }
                            if (_2524)
                            {
                                _2524 = _2523.y < int(_4965.y);
                            }
                            else
                            {
                                _2524 = false;
                            }
                            if (!_2524)
                            {
                                _2470 = false;
                            }
                            else
                            {
                                vec4 _2482 = texelFetch(_5003, ivec3(_2523, 0).xy, 0);
                                float _2574 = floor((_2482.z * 255.0) + 0.5) + (floor((_2482.y * 255.0) + 0.5) * 256.0);
                                float _2562;
                                if (_2574 < 0.5)
                                {
                                    _2562 = -1000000015047466219876688855040.0;
                                }
                                else
                                {
                                    _2562 = _4961 + ((_2574 - 1.0) * _4962);
                                }
                                float _2487 = _2254 + _4963;
                                if (_2562 <= _2487)
                                {
                                    _2470 = false;
                                }
                                else
                                {
                                    float _2491 = _170.z;
                                    if (_2491 <= 0.0500000007450580596923828125)
                                    {
                                        _2470 = false;
                                    }
                                    else
                                    {
                                        ivec2 _2596 = ivec2(floor(((_2250 + (_170.xy * ((_2562 - _2254) / _2491))) - _4959) * _4960));
                                        bool _2597;
                                        if (_4966 > 0.5)
                                        {
                                            _2597 = _2596.x >= 0;
                                        }
                                        else
                                        {
                                            _2597 = false;
                                        }
                                        if (_2597)
                                        {
                                            _2597 = _2596.y >= 0;
                                        }
                                        else
                                        {
                                            _2597 = false;
                                        }
                                        if (_2597)
                                        {
                                            _2597 = _2596.x < int(_4965.x);
                                        }
                                        else
                                        {
                                            _2597 = false;
                                        }
                                        if (_2597)
                                        {
                                            _2597 = _2596.y < int(_4965.y);
                                        }
                                        else
                                        {
                                            _2597 = false;
                                        }
                                        if (!_2597)
                                        {
                                            _2470 = false;
                                        }
                                        else
                                        {
                                            vec4 _2508 = texelFetch(_5003, ivec3(_2596, 0).xy, 0);
                                            float _2647 = floor((_2508.z * 255.0) + 0.5) + (floor((_2508.y * 255.0) + 0.5) * 256.0);
                                            float _2635;
                                            if (_2647 < 0.5)
                                            {
                                                _2635 = -1000000015047466219876688855040.0;
                                            }
                                            else
                                            {
                                                _2635 = _4961 + ((_2647 - 1.0) * _4962);
                                            }
                                            _2470 = _2635 > _2487;
                                        }
                                    }
                                }
                            }
                        }
                        _2660 = false;
                        vec3 _2229;
                        float _2230;
                        bool _2661;
                        {
                            _2229 = _158;
                            _2230 = p.sdfOrigin.data[0].w;
                            if (int(p.field.x) <= 0)
                            {
                                _2660 = true;
                                _2661 = false;
                            }
                            else
                            {
                                vec3 _2692 = _158 + ((normalW * p.sdfOrigin.data[0].w) * 1.5);
                                bool _2662 = false;
                                float _2663 = 0.0;
                                float _2664 = 0.0;
                                int _2666 = 0;
                                float _2665 = 0.0;
                                bool _2667;
                                bool _2668;
                                float _2670;
                                float _2671;
                                bool _2672;
                                float _2772;
                                bool _2774;
                                bool _2887;
                                float _2889;
                                float _2930;
                                bool _2932;
                                bool _3045;
                                float _3047;
                                float _3088;
                                bool _3090;
                                for (;;)
                                {
                                    if (_2666 < 96)
                                    {
                                        _2667 = _2665 < p.trace.y;
                                    }
                                    else
                                    {
                                        _2667 = false;
                                    }
                                    if (!_2667)
                                    {
                                        break;
                                    }
                                    vec3 _2709 = _2692 + (_170 * _2665);
                                    _2771 = false;
                                    {
                                        _2668 = false;
                                        _2670 = p.sdfOrigin.data[0].w;
                                        int _2773 = 0;
                                        for (;;)
                                        {
                                            bool _2785_ladder_break = false;
                                            {
                                                if (!(_2773 < int(p.field.x)))
                                                {
                                                    _2785_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _2802 = (_2709 - p.sdfOrigin.data[_2773].xyz) / vec3(p.sdfOrigin.data[_2773].w);
                                                    if (any(lessThan(_2802, vec3(0.5))))
                                                    {
                                                        _2774 = true;
                                                    }
                                                    else
                                                    {
                                                        _2774 = any(greaterThan(_2802, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                                    }
                                                    if (!(_2774))
                                                    {
                                                        _2668 = true;
                                                        _2670 = p.sdfOrigin.data[_2773].w;
                                                        _2771 = true;
                                                        _2772 = ((textureLod(_5005, vec3(_2802.x / float(int(p.field.y)), _2802.y / float(int(p.field.y)), ((float(_2773) * float(int(p.field.y))) + _2802.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_2773];
                                                        _2785_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_2785_ladder_break)
                                            {
                                                break;
                                            }
                                            _2773++;
                                            continue;
                                        }
                                        if (!(_2771))
                                        {
                                            _2771 = true;
                                            _2772 = 1000000.0;
                                        }
                                    }
                                    if (!_2668)
                                    {
                                        _2660 = true;
                                        _2661 = false;
                                        break;
                                    }
                                    if (_2662)
                                    {
                                        if (_2772 <= 0.0)
                                        {
                                            float _2723 = _2664 - _2772;
                                            if (_2723 > 9.9999997473787516355514526367188e-06)
                                            {
                                                _2671 = _2663 + ((_2665 - _2663) * (_2664 / _2723));
                                            }
                                            else
                                            {
                                                _2671 = _2665;
                                            }
                                            _2230 = p.sdfOrigin.data[0].w;
                                            int _2885 = 0;
                                            float _2886 = clamp(_2671, _2663, _2665);
                                            for (;;)
                                            {
                                                if (!(_2885 < 2))
                                                {
                                                    break;
                                                }
                                                vec3 _2907 = _2692 + (_170 * _2886);
                                                _2929 = false;
                                                {
                                                    _2887 = false;
                                                    _2889 = p.sdfOrigin.data[0].w;
                                                    int _2931 = 0;
                                                    for (;;)
                                                    {
                                                        bool _2943_ladder_break = false;
                                                        {
                                                            if (!(_2931 < int(p.field.x)))
                                                            {
                                                                _2943_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                vec3 _2960 = (_2907 - p.sdfOrigin.data[_2931].xyz) / vec3(p.sdfOrigin.data[_2931].w);
                                                                if (any(lessThan(_2960, vec3(0.5))))
                                                                {
                                                                    _2932 = true;
                                                                }
                                                                else
                                                                {
                                                                    _2932 = any(greaterThan(_2960, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                                                }
                                                                if (!(_2932))
                                                                {
                                                                    _2887 = true;
                                                                    _2889 = p.sdfOrigin.data[_2931].w;
                                                                    _2929 = true;
                                                                    _2930 = ((textureLod(_5005, vec3(_2960.x / float(int(p.field.y)), _2960.y / float(int(p.field.y)), ((float(_2931) * float(int(p.field.y))) + _2960.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_2931];
                                                                    _2943_ladder_break = true;
                                                                }
                                                            }
                                                        }
                                                        if (_2943_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _2931++;
                                                        continue;
                                                    }
                                                    if (!(_2929))
                                                    {
                                                        _2929 = true;
                                                        _2930 = 1000000.0;
                                                    }
                                                }
                                                if (!_2887)
                                                {
                                                    break;
                                                }
                                                _2230 = _2889;
                                                _2885++;
                                                _2886 += max(_2930, 0.0);
                                                continue;
                                            }
                                            _2229 = _2692 + (_170 * (_2886 + (_2230 * 0.25)));
                                            _2660 = true;
                                            _2661 = true;
                                            break;
                                        }
                                        if (_2772 > _2664)
                                        {
                                            _2672 = _2664 < (_2670 * 0.0500000007450580596923828125);
                                        }
                                        else
                                        {
                                            _2672 = false;
                                        }
                                        if (_2672)
                                        {
                                            _2230 = p.sdfOrigin.data[0].w;
                                            int _3043 = 0;
                                            float _3044 = _2663;
                                            for (;;)
                                            {
                                                if (!(_3043 < 2))
                                                {
                                                    break;
                                                }
                                                vec3 _3065 = _2692 + (_170 * _3044);
                                                _3087 = false;
                                                {
                                                    _3045 = false;
                                                    _3047 = p.sdfOrigin.data[0].w;
                                                    int _3089 = 0;
                                                    for (;;)
                                                    {
                                                        bool _3101_ladder_break = false;
                                                        {
                                                            if (!(_3089 < int(p.field.x)))
                                                            {
                                                                _3101_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                vec3 _3118 = (_3065 - p.sdfOrigin.data[_3089].xyz) / vec3(p.sdfOrigin.data[_3089].w);
                                                                if (any(lessThan(_3118, vec3(0.5))))
                                                                {
                                                                    _3090 = true;
                                                                }
                                                                else
                                                                {
                                                                    _3090 = any(greaterThan(_3118, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                                                }
                                                                if (!(_3090))
                                                                {
                                                                    _3045 = true;
                                                                    _3047 = p.sdfOrigin.data[_3089].w;
                                                                    _3087 = true;
                                                                    _3088 = ((textureLod(_5005, vec3(_3118.x / float(int(p.field.y)), _3118.y / float(int(p.field.y)), ((float(_3089) * float(int(p.field.y))) + _3118.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_3089];
                                                                    _3101_ladder_break = true;
                                                                }
                                                            }
                                                        }
                                                        if (_3101_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _3089++;
                                                        continue;
                                                    }
                                                    if (!(_3087))
                                                    {
                                                        _3087 = true;
                                                        _3088 = 1000000.0;
                                                    }
                                                }
                                                if (!_3045)
                                                {
                                                    break;
                                                }
                                                _2230 = _3047;
                                                _3043++;
                                                _3044 += max(_3088, 0.0);
                                                continue;
                                            }
                                            _2229 = _2692 + (_170 * (_3044 + (_2230 * 0.25)));
                                            _2660 = true;
                                            _2661 = true;
                                            break;
                                        }
                                    }
                                    _2662 = true;
                                    _2663 = _2665;
                                    _2665 += max(_2772, _2670 * 0.25);
                                    _2664 = _2772;
                                    _2666++;
                                    continue;
                                }
                                if (!(_2660))
                                {
                                    _2660 = true;
                                    _2661 = false;
                                }
                            }
                        }
                        if (!_2661)
                        {
                            if (!_2470)
                            {
                                vec3 _3202;
                                {
                                    if (p.cameraWorld.w > 0.5)
                                    {
                                        _3202 = vec3(0.0);
                                    }
                                    else
                                    {
                                        uvec2 _3231 = uvec2(textureSize(_4998, 0));
                                        uint _3226 = _3231.x;
                                        uint _3227 = _3231.y;
                                        float _3258 = acos(clamp(sqrt(max(0.0, (p.trace.w * p.trace.w) - 40449600.0)) / p.trace.w, -1.0, 1.0));
                                        float _3259 = 3.1415927410125732421875 - _3258;
                                        float _3262 = acos(clamp(_170.z, -1.0, 1.0));
                                        float _3248;
                                        if (_3262 < _3259)
                                        {
                                            _3248 = (1.0 - sqrt(max(0.0, 1.0 - (_3262 / _3259)))) * 0.5;
                                        }
                                        else
                                        {
                                            _3248 = (sqrt(max(0.0, (_3262 - _3259) / max(_3258, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                        }
                                        float _3282 = atan(_170.y, _170.x);
                                        float _3249;
                                        if (_3282 < 0.0)
                                        {
                                            _3249 = _3282 + 6.283185482025146484375;
                                        }
                                        else
                                        {
                                            _3249 = _3282;
                                        }
                                        vec2 _3291 = vec2(_3249 * 0.15915493667125701904296875, _3248);
                                        float _3236 = float(_3227);
                                        _3291.y = min(_3291.y, (floor(_3236 * 0.5) - 1.0) / max(_3236 - 1.0, 1.0));
                                        vec2 _3242 = vec2(float(_3226), float(_3227));
                                        _3202 = textureLod(_5000, (_3291 * ((_3242 - vec2(1.0)) / _3242)) + (vec2(0.5) / _3242), 0.0).xyz * smoothstep(-0.100000001490116119384765625, 0.25, _170.z);
                                    }
                                }
                                _2227 = _3202;
                            }
                            else
                            {
                                gRoute = 3;
                                vec3 _3325;
                                {
                                    if (p.cameraWorld.w > 0.5)
                                    {
                                        _3325 = vec3(0.0);
                                    }
                                    else
                                    {
                                        uvec2 _3354 = uvec2(textureSize(_4998, 0));
                                        uint _3349 = _3354.x;
                                        uint _3350 = _3354.y;
                                        float _3381 = acos(clamp(sqrt(max(0.0, (p.trace.w * p.trace.w) - 40449600.0)) / p.trace.w, -1.0, 1.0));
                                        float _3382 = 3.1415927410125732421875 - _3381;
                                        float _3385 = acos(clamp(_170.z, -1.0, 1.0));
                                        float _3371;
                                        if (_3385 < _3382)
                                        {
                                            _3371 = (1.0 - sqrt(max(0.0, 1.0 - (_3385 / _3382)))) * 0.5;
                                        }
                                        else
                                        {
                                            _3371 = (sqrt(max(0.0, (_3385 - _3382) / max(_3381, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                        }
                                        float _3405 = atan(_170.y, _170.x);
                                        float _3372;
                                        if (_3405 < 0.0)
                                        {
                                            _3372 = _3405 + 6.283185482025146484375;
                                        }
                                        else
                                        {
                                            _3372 = _3405;
                                        }
                                        vec2 _3414 = vec2(_3372 * 0.15915493667125701904296875, _3371);
                                        float _3359 = float(_3350);
                                        _3414.y = min(_3414.y, (floor(_3359 * 0.5) - 1.0) / max(_3359 - 1.0, 1.0));
                                        vec2 _3365 = vec2(float(_3349), float(_3350));
                                        _3325 = textureLod(_5000, (_3414 * ((_3365 - vec2(1.0)) / _3365)) + (vec2(0.5) / _3365), 0.0).xyz * smoothstep(-0.100000001490116119384765625, 0.25, _170.z);
                                    }
                                }
                                _2227 = vec3(dot(_3325, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) * 0.300000011920928955078125) + p.ambient.xyz;
                            }
                        }
                        else
                        {
                            float _3444 = max(_2230, 0.001000000047497451305389404296875);
                            vec3 _3445 = vec3(_3444, 0.0, 0.0);
                            vec3 _3446 = _2229 + _3445;
                            _3477 = false;
                            float _3478;
                            {
                                int _3479 = 0;
                                bool _3480;
                                for (;;)
                                {
                                    bool _3491_ladder_break = false;
                                    {
                                        if (!(_3479 < int(p.field.x)))
                                        {
                                            _3491_ladder_break = true;
                                        }
                                        else
                                        {
                                            vec3 _3508 = (_3446 - p.sdfOrigin.data[_3479].xyz) / vec3(p.sdfOrigin.data[_3479].w);
                                            if (any(lessThan(_3508, vec3(0.5))))
                                            {
                                                _3480 = true;
                                            }
                                            else
                                            {
                                                _3480 = any(greaterThan(_3508, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                            }
                                            if (!(_3480))
                                            {
                                                _3477 = true;
                                                _3478 = ((textureLod(_5005, vec3(_3508.x / float(int(p.field.y)), _3508.y / float(int(p.field.y)), ((float(_3479) * float(int(p.field.y))) + _3508.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_3479];
                                                _3491_ladder_break = true;
                                            }
                                        }
                                    }
                                    if (_3491_ladder_break)
                                    {
                                        break;
                                    }
                                    _3479++;
                                    continue;
                                }
                                if (!(_3477))
                                {
                                    _3477 = true;
                                    _3478 = 1000000.0;
                                }
                            }
                            vec3 _3448 = _2229 - _3445;
                            _3591 = false;
                            float _3592;
                            {
                                int _3593 = 0;
                                bool _3594;
                                for (;;)
                                {
                                    bool _3605_ladder_break = false;
                                    {
                                        if (!(_3593 < int(p.field.x)))
                                        {
                                            _3605_ladder_break = true;
                                        }
                                        else
                                        {
                                            vec3 _3622 = (_3448 - p.sdfOrigin.data[_3593].xyz) / vec3(p.sdfOrigin.data[_3593].w);
                                            if (any(lessThan(_3622, vec3(0.5))))
                                            {
                                                _3594 = true;
                                            }
                                            else
                                            {
                                                _3594 = any(greaterThan(_3622, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                            }
                                            if (!(_3594))
                                            {
                                                _3591 = true;
                                                _3592 = ((textureLod(_5005, vec3(_3622.x / float(int(p.field.y)), _3622.y / float(int(p.field.y)), ((float(_3593) * float(int(p.field.y))) + _3622.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_3593];
                                                _3605_ladder_break = true;
                                            }
                                        }
                                    }
                                    if (_3605_ladder_break)
                                    {
                                        break;
                                    }
                                    _3593++;
                                    continue;
                                }
                                if (!(_3591))
                                {
                                    _3591 = true;
                                    _3592 = 1000000.0;
                                }
                            }
                            vec3 _3451 = vec3(0.0, _3444, 0.0);
                            vec3 _3452 = _2229 + _3451;
                            _3705 = false;
                            float _3706;
                            {
                                int _3707 = 0;
                                bool _3708;
                                for (;;)
                                {
                                    bool _3719_ladder_break = false;
                                    {
                                        if (!(_3707 < int(p.field.x)))
                                        {
                                            _3719_ladder_break = true;
                                        }
                                        else
                                        {
                                            vec3 _3736 = (_3452 - p.sdfOrigin.data[_3707].xyz) / vec3(p.sdfOrigin.data[_3707].w);
                                            if (any(lessThan(_3736, vec3(0.5))))
                                            {
                                                _3708 = true;
                                            }
                                            else
                                            {
                                                _3708 = any(greaterThan(_3736, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                            }
                                            if (!(_3708))
                                            {
                                                _3705 = true;
                                                _3706 = ((textureLod(_5005, vec3(_3736.x / float(int(p.field.y)), _3736.y / float(int(p.field.y)), ((float(_3707) * float(int(p.field.y))) + _3736.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_3707];
                                                _3719_ladder_break = true;
                                            }
                                        }
                                    }
                                    if (_3719_ladder_break)
                                    {
                                        break;
                                    }
                                    _3707++;
                                    continue;
                                }
                                if (!(_3705))
                                {
                                    _3705 = true;
                                    _3706 = 1000000.0;
                                }
                            }
                            vec3 _3454 = _2229 - _3451;
                            _3819 = false;
                            float _3820;
                            {
                                int _3821 = 0;
                                bool _3822;
                                for (;;)
                                {
                                    bool _3833_ladder_break = false;
                                    {
                                        if (!(_3821 < int(p.field.x)))
                                        {
                                            _3833_ladder_break = true;
                                        }
                                        else
                                        {
                                            vec3 _3850 = (_3454 - p.sdfOrigin.data[_3821].xyz) / vec3(p.sdfOrigin.data[_3821].w);
                                            if (any(lessThan(_3850, vec3(0.5))))
                                            {
                                                _3822 = true;
                                            }
                                            else
                                            {
                                                _3822 = any(greaterThan(_3850, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                            }
                                            if (!(_3822))
                                            {
                                                _3819 = true;
                                                _3820 = ((textureLod(_5005, vec3(_3850.x / float(int(p.field.y)), _3850.y / float(int(p.field.y)), ((float(_3821) * float(int(p.field.y))) + _3850.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_3821];
                                                _3833_ladder_break = true;
                                            }
                                        }
                                    }
                                    if (_3833_ladder_break)
                                    {
                                        break;
                                    }
                                    _3821++;
                                    continue;
                                }
                                if (!(_3819))
                                {
                                    _3819 = true;
                                    _3820 = 1000000.0;
                                }
                            }
                            vec3 _3457 = vec3(0.0, 0.0, _3444);
                            vec3 _3458 = _2229 + _3457;
                            _3933 = false;
                            float _3934;
                            {
                                int _3935 = 0;
                                bool _3936;
                                for (;;)
                                {
                                    bool _3947_ladder_break = false;
                                    {
                                        if (!(_3935 < int(p.field.x)))
                                        {
                                            _3947_ladder_break = true;
                                        }
                                        else
                                        {
                                            vec3 _3964 = (_3458 - p.sdfOrigin.data[_3935].xyz) / vec3(p.sdfOrigin.data[_3935].w);
                                            if (any(lessThan(_3964, vec3(0.5))))
                                            {
                                                _3936 = true;
                                            }
                                            else
                                            {
                                                _3936 = any(greaterThan(_3964, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                            }
                                            if (!(_3936))
                                            {
                                                _3933 = true;
                                                _3934 = ((textureLod(_5005, vec3(_3964.x / float(int(p.field.y)), _3964.y / float(int(p.field.y)), ((float(_3935) * float(int(p.field.y))) + _3964.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_3935];
                                                _3947_ladder_break = true;
                                            }
                                        }
                                    }
                                    if (_3947_ladder_break)
                                    {
                                        break;
                                    }
                                    _3935++;
                                    continue;
                                }
                                if (!(_3933))
                                {
                                    _3933 = true;
                                    _3934 = 1000000.0;
                                }
                            }
                            vec3 _3460 = _2229 - _3457;
                            _4047 = false;
                            float _4048;
                            {
                                int _4049 = 0;
                                bool _4050;
                                for (;;)
                                {
                                    bool _4061_ladder_break = false;
                                    {
                                        if (!(_4049 < int(p.field.x)))
                                        {
                                            _4061_ladder_break = true;
                                        }
                                        else
                                        {
                                            vec3 _4078 = (_3460 - p.sdfOrigin.data[_4049].xyz) / vec3(p.sdfOrigin.data[_4049].w);
                                            if (any(lessThan(_4078, vec3(0.5))))
                                            {
                                                _4050 = true;
                                            }
                                            else
                                            {
                                                _4050 = any(greaterThan(_4078, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                            }
                                            if (!(_4050))
                                            {
                                                _4047 = true;
                                                _4048 = ((textureLod(_5005, vec3(_4078.x / float(int(p.field.y)), _4078.y / float(int(p.field.y)), ((float(_4049) * float(int(p.field.y))) + _4078.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_4049];
                                                _4061_ladder_break = true;
                                            }
                                        }
                                    }
                                    if (_4061_ladder_break)
                                    {
                                        break;
                                    }
                                    _4049++;
                                    continue;
                                }
                                if (!(_4047))
                                {
                                    _4047 = true;
                                    _4048 = 1000000.0;
                                }
                            }
                            vec3 _3463 = vec3(_3478 - _3592, _3706 - _3820, _3934 - _4048);
                            float _3464 = dot(_3463, _3463);
                            bool _3440;
                            if (_3464 > 9.9999999600419720025001879548654e-13)
                            {
                                _3440 = _3464 < 1000000.0;
                            }
                            else
                            {
                                _3440 = false;
                            }
                            vec3 _3441;
                            if (_3440)
                            {
                                _3441 = _3463 * inversesqrt(_3464);
                            }
                            else
                            {
                                _3441 = vec3(0.0);
                            }
                            vec3 _2231;
                            if (dot(_3441, _3441) <= 0.0)
                            {
                                _2231 = -_170;
                            }
                            else
                            {
                                _2231 = _3441;
                            }
                            vec3 _2281 = _2229 + p.cacheOrigin.xyz;
                            float _2284 = 0.25 + (_2230 * 2.0);
                            vec3 _2232;
                            bool _4166;
                            {
                                _2232 = vec3(0.0);
                                if (int(p.cacheGrid.w) <= 0)
                                {
                                    _4166 = false;
                                }
                                else
                                {
                                    ivec3 _4208 = ivec3(floor((_2281 - p.cacheGrid.xyz) / vec3(p.cacheOrigin.w)));
                                    int _4561 = int((((uint(_4208.x) * 2376512323u) ^ (uint(_4208.y) * 3625334849u)) ^ (uint(_4208.z) * 3407524639u)) & uint(int(p.cacheGrid.w) - 1));
                                    uvec2 _4213 = uvec2(textureSize(_5008, 0));
                                    vec2 _4220 = vec2(float(_4213.x), float(_4213.y));
                                    int _4223 = int(p.cacheGrid.w);
                                    int _4169 = 0;
                                    float _4170 = 0.0;
                                    ivec2 _4171;
                                    bool _4182;
                                    bool _4183;
                                    vec3 _4185[4];
                                    float _4188;
                                    ivec2 _4562;
                                    for (;;)
                                    {
                                        if (!(_4169 <= uCells._member0[_4223].y))
                                        {
                                            break;
                                        }
                                        bool _4236 = _4169 == 0;
                                        if (_4236)
                                        {
                                            _4171 = uCells._member0[_4561];
                                        }
                                        else
                                        {
                                            int _4566 = uCells._member0[_4223].x + ((_4169 - 1) * 6);
                                            float _4583 = intBitsToFloat(uCellPages_1._member0[_4566 + 3]) + _2284;
                                            vec3 _4584 = _2281 - vec3(intBitsToFloat(uCellPages_1._member0[_4566]), intBitsToFloat(uCellPages_1._member0[_4566 + 1]), intBitsToFloat(uCellPages_1._member0[_4566 + 2]));
                                            if (dot(_4584, _4584) > (_4583 * _4583))
                                            {
                                                _4562 = ivec2(0);
                                            }
                                            else
                                            {
                                                _4562 = ivec2(uCellPages_1._member0[_4566 + 4], uCellPages_1._member0[_4566 + 5]);
                                            }
                                            _4171 = _4562;
                                        }
                                        int _4172 = 0;
                                        float _4173 = _4170;
                                        for (;;)
                                        {
                                            bool _4247_ladder_break = false;
                                            {
                                                if (!(_4172 < _4171.y))
                                                {
                                                    _4247_ladder_break = true;
                                                }
                                                else
                                                {
                                                    int _4258 = _4171.x + _4172;
                                                    int _4261 = uCellPages_1._member0[_4258] * 10;
                                                    if (!((uPages_1._member0[_4261 + 5].w > 0.5) == _4236))
                                                    {
                                                        int _4270 = _4261 + 9;
                                                        vec3 _4274 = _2281 - uPages_1._member0[_4270].xyz;
                                                        float _4276 = uPages_1._member0[_4270].w + _2284;
                                                        if (!(dot(_4274, _4274) > (_4276 * _4276)))
                                                        {
                                                            int _4600 = uCellPages_1._member0[_4258] * 10;
                                                            vec4 _4180 = uPages_1._member0[_4600];
                                                            vec4 _4181 = uPages_1._member0[_4600 + 1];
                                                            int _4606 = _4600 + 2;
                                                            int _4609 = _4600 + 3;
                                                            int _4612 = _4600 + 4;
                                                            int _4618 = _4600 + 6;
                                                            int _4621 = _4600 + 7;
                                                            int _4624 = _4600 + 8;
                                                            vec3 _4631 = _2281 - vec3(uPages_1._member0[_4618].w, uPages_1._member0[_4621].w, uPages_1._member0[_4624].w);
                                                            vec3 _4644 = vec3(dot(uPages_1._member0[_4618].xyz, _4631), dot(uPages_1._member0[_4621].xyz, _4631), dot(uPages_1._member0[_4624].xyz, _4631)) - uPages_1._member0[_4606].xyz;
                                                            vec2 _4648 = max(vec2(uPages_1._member0[_4606].w, uPages_1._member0[_4609].w), vec2(9.9999999747524270787835121154785e-07));
                                                            vec2 _4175 = _4648;
                                                            vec2 _4174 = vec2(dot(_4644, uPages_1._member0[_4609].xyz), dot(_4644, uPages_1._member0[_4612].xyz)) / _4648;
                                                            float _4176 = -dot(_4644, uPages_1._member0[_4600 + 5].xyz);
                                                            float _4177 = uPages_1._member0[_4612].w;
                                                            float _4285 = dot(uPages_1._member0[_4600 + 5].xyz, vec3(dot(uPages_1._member0[_4618].xyz, _2231), dot(uPages_1._member0[_4621].xyz, _2231), dot(uPages_1._member0[_4624].xyz, _2231)));
                                                            if (!(_4285 < 0.100000001490116119384765625))
                                                            {
                                                                float _4290 = 0.5 * _2284;
                                                                vec2 _4293 = vec2(_4290) / _4175;
                                                                if (abs(_4174.x) > (1.0 + _4293.x))
                                                                {
                                                                    _4182 = true;
                                                                }
                                                                else
                                                                {
                                                                    _4182 = abs(_4174.y) > (1.0 + _4293.y);
                                                                }
                                                                if (!(_4182))
                                                                {
                                                                    if (_4176 < (_2284 * (-0.5)))
                                                                    {
                                                                        _4183 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _4183 = _4176 > (_4177 + _4290);
                                                                    }
                                                                    if (!(_4183))
                                                                    {
                                                                        vec2 _4337 = (_4181.xy + (((clamp(_4174, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _4181.zw)) - vec2(0.5);
                                                                        vec2 _4338 = floor(_4337);
                                                                        vec2 _4339 = _4337 - _4338;
                                                                        vec2 _4345 = _4180.zw / max(_4181.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                        float _4349 = _4176 / max(_4177, 9.9999999747524270787835121154785e-07);
                                                                        float _4353 = _2284 / max(0.5 * _4177, 9.9999999747524270787835121154785e-07);
                                                                        vec4 _4184 = vec4(0.0);
                                                                        int _4187 = 0;
                                                                        for (;;)
                                                                        {
                                                                            if (!(_4187 < 4))
                                                                            {
                                                                                break;
                                                                            }
                                                                            vec2 _4368 = vec2(float(_4187 & 1), float(_4187 >> 1));
                                                                            vec2 _4371 = (_4338 + _4368) + vec2(0.5);
                                                                            vec2 _4372 = _4371 / _4220;
                                                                            if (textureLod(_5010, _4372, 0.0).w >= 0.5)
                                                                            {
                                                                                _4188 = 1.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4188 = 0.0;
                                                                            }
                                                                            vec2 _4401 = mix(vec2(1.0) - _4339, _4339, _4368);
                                                                            _4184[_4187] = ((_4401.x * _4401.y) * _4188) * (1.0 - clamp((abs(_4349 - textureLod(_5012, _4372, 0.0).x) - _4353) / (0.25 * _4353), 0.0, 1.0));
                                                                            _4185[_4187] = textureLod(_5014, (floor(_4180.xy + ((_4371 - _4181.xy) * _4345)) + vec2(0.5)) / vec3(p.cacheAtlas.xy, 0.0).xy, 0.0).xyz;
                                                                            _4187++;
                                                                            continue;
                                                                        }
                                                                        float _4450 = ((_4184.x + _4184.y) + _4184.z) + _4184.w;
                                                                        float _4451 = (_4285 * _4285) * _4450;
                                                                        if (!(_4451 <= 0.0))
                                                                        {
                                                                            _2232 += (max(((((_4185[0] * _4184.x) + (_4185[1] * _4184.y)) + (_4185[2] * _4184.z)) + (_4185[3] * _4184.w)) / vec3(_4450), vec3(0.0)) * _4451);
                                                                            _4173 += _4451;
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                            if (_4247_ladder_break)
                                            {
                                                break;
                                            }
                                            _4172++;
                                            continue;
                                        }
                                        _4169++;
                                        _4170 = _4173;
                                        continue;
                                    }
                                    if (_4170 <= 0.0)
                                    {
                                        _2232 = vec3(0.0);
                                        _4166 = false;
                                    }
                                    else
                                    {
                                        _2232 /= vec3(_4170);
                                        _4166 = true;
                                    }
                                }
                            }
                            vec3 _2233;
                            if (_4166)
                            {
                                gRoute = 2;
                                _2233 = _2232 * p.cacheAtlas.z;
                            }
                            else
                            {
                                _2233 = vec3(0.0);
                            }
                            if (!_4166)
                            {
                                gRoute = 3;
                                if (_2470)
                                {
                                    vec3 _4783;
                                    {
                                        if (p.cameraWorld.w > 0.5)
                                        {
                                            _4783 = vec3(0.0);
                                        }
                                        else
                                        {
                                            uvec2 _4812 = uvec2(textureSize(_4998, 0));
                                            uint _4807 = _4812.x;
                                            uint _4808 = _4812.y;
                                            float _4839 = acos(clamp(sqrt(max(0.0, (p.trace.w * p.trace.w) - 40449600.0)) / p.trace.w, -1.0, 1.0));
                                            float _4840 = 3.1415927410125732421875 - _4839;
                                            float _4843 = acos(clamp(_170.z, -1.0, 1.0));
                                            float _4829;
                                            if (_4843 < _4840)
                                            {
                                                _4829 = (1.0 - sqrt(max(0.0, 1.0 - (_4843 / _4840)))) * 0.5;
                                            }
                                            else
                                            {
                                                _4829 = (sqrt(max(0.0, (_4843 - _4840) / max(_4839, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                            }
                                            float _4863 = atan(_170.y, _170.x);
                                            float _4830;
                                            if (_4863 < 0.0)
                                            {
                                                _4830 = _4863 + 6.283185482025146484375;
                                            }
                                            else
                                            {
                                                _4830 = _4863;
                                            }
                                            vec2 _4872 = vec2(_4830 * 0.15915493667125701904296875, _4829);
                                            float _4817 = float(_4808);
                                            _4872.y = min(_4872.y, (floor(_4817 * 0.5) - 1.0) / max(_4817 - 1.0, 1.0));
                                            vec2 _4823 = vec2(float(_4807), float(_4808));
                                            _4783 = textureLod(_5000, (_4872 * ((_4823 - vec2(1.0)) / _4823)) + (vec2(0.5) / _4823), 0.0).xyz * smoothstep(-0.100000001490116119384765625, 0.25, _170.z);
                                        }
                                    }
                                    _2231 = vec3(dot(_4783, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) * 0.300000011920928955078125) + p.ambient.xyz;
                                }
                                else
                                {
                                    vec3 _4660;
                                    {
                                        if (p.cameraWorld.w > 0.5)
                                        {
                                            _4660 = vec3(0.0);
                                        }
                                        else
                                        {
                                            uvec2 _4689 = uvec2(textureSize(_4998, 0));
                                            uint _4684 = _4689.x;
                                            uint _4685 = _4689.y;
                                            float _4716 = acos(clamp(sqrt(max(0.0, (p.trace.w * p.trace.w) - 40449600.0)) / p.trace.w, -1.0, 1.0));
                                            float _4717 = 3.1415927410125732421875 - _4716;
                                            float _4720 = acos(clamp(_170.z, -1.0, 1.0));
                                            float _4706;
                                            if (_4720 < _4717)
                                            {
                                                _4706 = (1.0 - sqrt(max(0.0, 1.0 - (_4720 / _4717)))) * 0.5;
                                            }
                                            else
                                            {
                                                _4706 = (sqrt(max(0.0, (_4720 - _4717) / max(_4716, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                            }
                                            float _4740 = atan(_170.y, _170.x);
                                            float _4707;
                                            if (_4740 < 0.0)
                                            {
                                                _4707 = _4740 + 6.283185482025146484375;
                                            }
                                            else
                                            {
                                                _4707 = _4740;
                                            }
                                            vec2 _4749 = vec2(_4707 * 0.15915493667125701904296875, _4706);
                                            float _4694 = float(_4685);
                                            _4749.y = min(_4749.y, (floor(_4694 * 0.5) - 1.0) / max(_4694 - 1.0, 1.0));
                                            vec2 _4700 = vec2(float(_4684), float(_4685));
                                            _4660 = textureLod(_5000, (_4749 * ((_4700 - vec2(1.0)) / _4700)) + (vec2(0.5) / _4700), 0.0).xyz * smoothstep(-0.100000001490116119384765625, 0.25, _170.z);
                                        }
                                    }
                                    _2231 = _4660;
                                }
                                _2227 = _2231;
                            }
                            else
                            {
                                float _2311 = max(_2233.x, max(_2233.y, _2233.z));
                                if (_2311 > p.trace.z)
                                {
                                    _2233 *= (p.trace.z / _2311);
                                }
                                _2227 = _2233;
                            }
                        }
                    }
                }
                if (int(p.field.x) > 0)
                {
                    _7 = gRoute == 0;
                }
                else
                {
                    _7 = false;
                }
                if (_7)
                {
                    _7 = p.cameraWorld.w < 0.5;
                }
                else
                {
                    _7 = false;
                }
                if (_7)
                {
                    _7 = p.sun.z > 0.0;
                }
                else
                {
                    _7 = false;
                }
                vec3 radiance;
                if (_7)
                {
                    radiance = _2227 + (p.sunColour.xyz * ((exp(max(0.0, 1.0 - dot(_170, p.sun.xyz)) * (-13333.3330078125)) * 8.0) * smoothstep(0.0, 0.07500000298023223876953125, p.sun.z)));
                }
                else
                {
                    radiance = _2227;
                }
                if (p.debug.w > 3.5)
                {
                    imageStore(uOut, ivec2(gl_GlobalInvocationID.xy), vec4((normalW * 0.5) + vec3(0.5), 1.0));
                }
                else
                {
                    if (p.debug.w > 2.5)
                    {
                        imageStore(uOut, ivec2(gl_GlobalInvocationID.xy), vec4((_170 * 0.5) + vec3(0.5), 1.0));
                    }
                    else
                    {
                        if (p.debug.w > 0.5)
                        {
                            _7 = p.debug.w < 1.5;
                        }
                        else
                        {
                            _7 = false;
                        }
                        if (_7)
                        {
                            vec3 _4896;
                            {
                                if (gRoute == 1)
                                {
                                    _4896 = vec3(0.0, 1.0, 0.0);
                                }
                                else
                                {
                                    if (gRoute == 2)
                                    {
                                        _4896 = vec3(0.0, 0.20000000298023223876953125, 1.0);
                                    }
                                    else
                                    {
                                        if (gRoute == 3)
                                        {
                                            _4896 = vec3(1.0, 0.0, 0.0);
                                        }
                                        else
                                        {
                                            if (gRoute == 4)
                                            {
                                                _4896 = vec3(1.0, 0.800000011920928955078125, 0.0);
                                            }
                                            else
                                            {
                                                if (gRoute == 5)
                                                {
                                                    _4896 = vec3(1.0);
                                                }
                                                else
                                                {
                                                    _4896 = vec3(0.25);
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            imageStore(uOut, ivec2(gl_GlobalInvocationID.xy), vec4(_4896, 1.0));
                        }
                        else
                        {
                            if (p.debug.x > 0.5)
                            {
                                imageStore(uOut, ivec2(gl_GlobalInvocationID.xy), vec4(radiance, 1.0));
                            }
                            else
                            {
                                imageStore(uOut, ivec2(gl_GlobalInvocationID.xy), vec4((radiance * (vec3(_2210) + ((vec3(0.05200000107288360595703125, 0.076999999582767486572265625, 0.0949999988079071044921875) * (1.0 + (0.85000002384185791015625 * (1.0 - _2194)))) * (1.0 - _2210)))) * p.cacheAtlas.w, 1.0));
                            }
                        }
                    }
                }
            }
        }
    }
}

