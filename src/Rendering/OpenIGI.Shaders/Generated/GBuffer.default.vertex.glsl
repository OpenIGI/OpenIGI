#version 430

#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _447 = (cClipYDown != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_0
#define SPIRV_CROSS_CONSTANT_ID_0 0.501960813999176025390625
#endif
const float cAlphaReference = SPIRV_CROSS_CONSTANT_ID_0;
#ifndef SPIRV_CROSS_CONSTANT_ID_66
#define SPIRV_CROSS_CONSTANT_ID_66 0
#endif
const int cSamplerDecodes = SPIRV_CROSS_CONSTANT_ID_66;
const bool _1799 = (cSamplerDecodes != 0);

layout(binding = 1, std140) uniform GBufferPush_std140
{
    layout(row_major) mat4 modelViewProjection;
    vec4 normal0;
    vec4 normal1;
    vec4 normal2;
    vec4 material;
} push;

layout(location = 6) in vec3 input_previousPosition;
layout(location = 0) in vec3 input_position;
layout(location = 2) in vec2 input_diffuseUv;
layout(location = 3) in vec2 input_lightmapUv;
layout(location = 1) in vec3 input_normal;
layout(location = 4) in vec4 input_colorBgra;
layout(location = 7) in vec3 input_previousNormal;
layout(location = 5) in vec4 input_surfaceNormal;
layout(location = 0) out vec2 entryPointParam_vertexMain_diffuseUv;
layout(location = 1) out vec2 entryPointParam_vertexMain_lightmapUv;
layout(location = 2) out vec4 entryPointParam_vertexMain_color;
layout(location = 3) out vec3 entryPointParam_vertexMain_worldNormal;
layout(location = 4) out float entryPointParam_vertexMain_fade;
layout(location = 5) out vec3 entryPointParam_vertexMain_surfacePosition;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    bool ramped;
    if (push.normal0.w > 0.5)
    {
        ramped = push.normal0.w < 2.5;
    }
    else
    {
        ramped = false;
    }
    bool grass = push.normal0.w == (-1.375);
    float poseBlend;
    if (grass)
    {
        poseBlend = 0.0;
    }
    else
    {
        poseBlend = push.normal1.w;
    }
    vec3 localPosition_1 = input_position + ((input_previousPosition - input_position) * poseBlend);
    float _4211 = 1.0;
    float morph;
    vec3 localPosition;
    if (grass)
    {
        vec3 _125 = vec3(input_diffuseUv, input_lightmapUv.x);
        vec3 _2814;
        {
            vec3 _2815 = localPosition_1;
            vec3 _2819 = localPosition_1 - _125;
            float _2820 = _2819.z;
            if (_2820 <= 0.0)
            {
                _2814 = _2815;
            }
            else
            {
                float _2840 = _2820 * clamp(0.3499999940395355224609375 + (_2820 * 1.7999999523162841796875), 0.0, 1.0);
                vec3 _2841 = _2815;
                vec2 _2845 = _2841.xy + (vec2(1.0, 0.4199999868869781494140625) * (_2840 * ((0.093000002205371856689453125 * sin(input_lightmapUv.y - push.normal1.w)) + (0.0379999987781047821044921875 * sin((input_lightmapUv.y * 3.0) - (push.normal1.w * 4.0))))));
                vec3 _4366 = _2841;
                _4366.x = _2845.x;
                _4366.y = _2845.y;
                _2815 = _4366;
                vec3 _2858 = push.normal0.xyz - _125;
                if (dot(_2858, _2858) > 64.0)
                {
                    _2814 = _2815;
                }
                else
                {
                    vec3 _2901 = push.normal1.xyz - push.normal0.xyz;
                    float _2907 = clamp(dot(_125 - push.normal0.xyz, _2901) / max(dot(_2901, _2901), 9.9999997473787516355514526367188e-05), 0.0, 1.0);
                    vec3 _2910 = _125 - (push.normal0.xyz + (_2901 * _2907));
                    vec2 _2912 = _2910.xy;
                    vec2 _2924 = _2901.xy;
                    vec2 _2930 = _2912 - (_2924 * (0.119999997317790985107421875 * inversesqrt(0.039999999105930328369140625 + dot(_2924, _2924))));
                    vec3 _2935 = vec3(_2930 * inversesqrt(0.0030000000260770320892333984375 + dot(_2930, _2930)), ((1.0 - smoothstep(0.12999999523162841796875, 0.62999999523162841796875, length(_2912))) * (1.0 - smoothstep(0.25, 0.64999997615814208984375, abs(_2910.z)))) * (1.0 - smoothstep(0.0350000001490116119384765625, 0.560000002384185791015625, mix(0.0, 0.180000007152557373046875, _2907))));
                    vec3 _2938 = push.normal2.xyz - push.normal1.xyz;
                    float _2944 = clamp(dot(_125 - push.normal1.xyz, _2938) / max(dot(_2938, _2938), 9.9999997473787516355514526367188e-05), 0.0, 1.0);
                    vec3 _2947 = _125 - (push.normal1.xyz + (_2938 * _2944));
                    vec2 _2949 = _2947.xy;
                    vec2 _2961 = _2938.xy;
                    vec2 _2967 = _2949 - (_2961 * (0.119999997317790985107421875 * inversesqrt(0.039999999105930328369140625 + dot(_2961, _2961))));
                    vec3 _2972 = vec3(_2967 * inversesqrt(0.0030000000260770320892333984375 + dot(_2967, _2967)), ((1.0 - smoothstep(0.12999999523162841796875, 0.62999999523162841796875, length(_2949))) * (1.0 - smoothstep(0.25, 0.64999997615814208984375, abs(_2947.z)))) * (1.0 - smoothstep(0.0350000001490116119384765625, 0.560000002384185791015625, mix(0.180000007152557373046875, 0.560000002384185791015625, _2944))));
                    float _2868 = _2972.z;
                    float _2869 = _2935.z;
                    float _2874 = max(_2869, _2868);
                    vec3 _2876 = _2815;
                    vec2 _2884 = _2876.xy + ((((mix(_2935.xy, _2972.xy, vec2(smoothstep(-0.1500000059604644775390625, 0.1500000059604644775390625, _2868 - _2869))) * _2840) * 0.86000001430511474609375) - (_2819.xy * 0.4799999892711639404296875)) * _2874);
                    vec3 _4370 = _2876;
                    _4370.x = _2884.x;
                    _4370.y = _2884.y;
                    _4370.z = _4370.z - ((_2820 * _2874) * (0.319999992847442626953125 + (0.319999992847442626953125 * smoothstep(0.039999999105930328369140625, 0.37999999523162841796875, _2820))));
                    _2815 = _4370;
                    _2814 = _4370;
                }
            }
        }
        morph = 0.0;
        localPosition = _2814;
    }
    else
    {
        if (ramped)
        {
            vec3 target = (localPosition_1 + push.normal1.xyz) + input_normal;
            float _324 = clamp(((max(abs(target.x), max(abs(target.y), abs(target.z))) * push.normal0.x) - push.normal0.y) * push.normal0.z, 0.0, 1.0);
            float _2974;
            {
                bool _2975;
                if (input_colorBgra.x > 0.999000012874603271484375)
                {
                    _2975 = input_colorBgra.y > 0.999000012874603271484375;
                }
                else
                {
                    _2975 = false;
                }
                if (_2975)
                {
                    _2975 = input_colorBgra.z > 0.999000012874603271484375;
                }
                else
                {
                    _2975 = false;
                }
                if (_2975)
                {
                    float _2996 = input_colorBgra.w * 3.0;
                    float _2976;
                    if (_2996 < 0.5)
                    {
                        _2976 = 0.0;
                    }
                    else
                    {
                        if (_2996 < 1.5)
                        {
                            _2976 = _324;
                        }
                        else
                        {
                            if (_2996 < 2.5)
                            {
                                _2976 = 1.0 - _324;
                            }
                            else
                            {
                                _2976 = 1.0;
                            }
                        }
                    }
                    _2974 = _2976;
                }
                else
                {
                    _2974 = input_colorBgra.z + ((input_colorBgra.y - input_colorBgra.x) * _324);
                }
            }
            if (push.normal0.w > 2.5)
            {
                morph = 1.0;
            }
            else
            {
                if (push.normal0.w > 1.5)
                {
                    morph = 1.0 - _324;
                }
                else
                {
                    morph = _324;
                }
                morph = _2974 * morph;
            }
            _4211 = morph;
            morph = _324;
            localPosition = localPosition_1 + (input_normal * _324);
        }
        else
        {
            morph = 0.0;
            localPosition = localPosition_1;
        }
    }
    vec4 _433 = vec4(localPosition, 1.0) * spvWorkaroundRowMajor(push.modelViewProjection);
    vec4 clip = _433;
    float _436 = _433.y;
    float _3019;
    if (_447)
    {
        _3019 = -_436;
    }
    else
    {
        _3019 = _436;
    }
    vec4 _4376 = clip;
    _4376.y = _3019;
    _4376.z = (_4376.w - _4376.z) * 0.5;
    clip = _4376;
    vec4 _4206 = _4376;
    vec3 localNormal;
    if (input_surfaceNormal.w > 0.5)
    {
        localNormal = (input_surfaceNormal.xyz * 2.0) - vec3(1.0);
    }
    else
    {
        localNormal = input_normal + ((input_previousNormal - input_normal) * poseBlend);
    }
    bool _23;
    if (ramped)
    {
        _23 = input_surfaceNormal.w > 0.001000000047497451305389404296875;
    }
    else
    {
        _23 = false;
    }
    if (_23)
    {
        _23 = input_surfaceNormal.w < 0.999000012874603271484375;
    }
    else
    {
        _23 = false;
    }
    if (_23)
    {
        vec2 _3033 = ((input_surfaceNormal.xy * 255.0) - vec2(127.0)) * vec2(0.007936508394777774810791015625);
        float _3034 = dot(_3033, _3033);
        vec2 _3048 = ((input_surfaceNormal.zw * 255.0) - vec2(127.0)) * vec2(0.007936508394777774810791015625);
        float _3049 = dot(_3048, _3048);
        localNormal = mix(vec3(_3033 * 2.0, max(0.0, 1.0 - _3034)) / vec3(1.0 + _3034), vec3(_3048 * 2.0, max(0.0, 1.0 - _3049)) / vec3(1.0 + _3049), vec3(morph));
    }
    if (ramped)
    {
        _23 = true;
    }
    else
    {
        _23 = grass;
    }
    if (!_23)
    {
        localNormal = ((push.normal0.xyz * localNormal.x) + (push.normal1.xyz * localNormal.y)) + (push.normal2.xyz * localNormal.z);
    }
    vec3 _4210 = localNormal;
    if (!grass)
    {
        if (ramped)
        {
            localPosition += push.normal1.xyz;
        }
        else
        {
            localPosition = ((push.normal0.xyz * localPosition.x) + (push.normal1.xyz * localPosition.y)) + (push.normal2.xyz * localPosition.z);
        }
    }
    vec3 _4212 = localPosition;
    vec2 _25;
    if (ramped)
    {
        _25 = input_diffuseUv + (input_lightmapUv * morph);
    }
    else
    {
        _25 = input_diffuseUv;
    }
    vec2 _4207 = _25;
    vec2 _4208 = input_lightmapUv;
    vec4 _26;
    if (ramped)
    {
        _26 = vec4(1.0);
    }
    else
    {
        _26 = input_colorBgra.zyxw;
    }
    gl_Position = _4206;
    entryPointParam_vertexMain_diffuseUv = _4207;
    entryPointParam_vertexMain_lightmapUv = _4208;
    entryPointParam_vertexMain_color = _26;
    entryPointParam_vertexMain_worldNormal = _4210;
    entryPointParam_vertexMain_fade = _4211;
    entryPointParam_vertexMain_surfacePosition = _4212;
}

