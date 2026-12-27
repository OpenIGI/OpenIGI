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
    float _4153 = 1.0;
    float morph;
    vec3 localPosition;
    if (grass)
    {
        vec3 _125 = vec3(input_diffuseUv, input_lightmapUv.x);
        vec3 _2776;
        {
            vec3 _2777 = localPosition_1;
            vec3 _2781 = localPosition_1 - _125;
            float _2782 = _2781.z;
            if (_2782 <= 0.0)
            {
                _2776 = _2777;
            }
            else
            {
                float _2802 = _2782 * clamp(0.3499999940395355224609375 + (_2782 * 1.7999999523162841796875), 0.0, 1.0);
                vec3 _2803 = _2777;
                vec2 _2807 = _2803.xy + (vec2(1.0, 0.4199999868869781494140625) * (_2802 * ((0.093000002205371856689453125 * sin(input_lightmapUv.y - push.normal1.w)) + (0.0379999987781047821044921875 * sin((input_lightmapUv.y * 3.0) - (push.normal1.w * 4.0))))));
                vec3 _4278 = _2803;
                _4278.x = _2807.x;
                _4278.y = _2807.y;
                _2777 = _4278;
                vec3 _2820 = push.normal0.xyz - _125;
                if (dot(_2820, _2820) > 64.0)
                {
                    _2776 = _2777;
                }
                else
                {
                    vec3 _2863 = push.normal1.xyz - push.normal0.xyz;
                    float _2869 = clamp(dot(_125 - push.normal0.xyz, _2863) / max(dot(_2863, _2863), 9.9999997473787516355514526367188e-05), 0.0, 1.0);
                    vec3 _2872 = _125 - (push.normal0.xyz + (_2863 * _2869));
                    vec2 _2874 = _2872.xy;
                    vec2 _2886 = _2863.xy;
                    vec2 _2892 = _2874 - (_2886 * (0.119999997317790985107421875 * inversesqrt(0.039999999105930328369140625 + dot(_2886, _2886))));
                    vec3 _2897 = vec3(_2892 * inversesqrt(0.0030000000260770320892333984375 + dot(_2892, _2892)), ((1.0 - smoothstep(0.12999999523162841796875, 0.62999999523162841796875, length(_2874))) * (1.0 - smoothstep(0.25, 0.64999997615814208984375, abs(_2872.z)))) * (1.0 - smoothstep(0.0350000001490116119384765625, 0.560000002384185791015625, mix(0.0, 0.180000007152557373046875, _2869))));
                    vec3 _2900 = push.normal2.xyz - push.normal1.xyz;
                    float _2906 = clamp(dot(_125 - push.normal1.xyz, _2900) / max(dot(_2900, _2900), 9.9999997473787516355514526367188e-05), 0.0, 1.0);
                    vec3 _2909 = _125 - (push.normal1.xyz + (_2900 * _2906));
                    vec2 _2911 = _2909.xy;
                    vec2 _2923 = _2900.xy;
                    vec2 _2929 = _2911 - (_2923 * (0.119999997317790985107421875 * inversesqrt(0.039999999105930328369140625 + dot(_2923, _2923))));
                    vec3 _2934 = vec3(_2929 * inversesqrt(0.0030000000260770320892333984375 + dot(_2929, _2929)), ((1.0 - smoothstep(0.12999999523162841796875, 0.62999999523162841796875, length(_2911))) * (1.0 - smoothstep(0.25, 0.64999997615814208984375, abs(_2909.z)))) * (1.0 - smoothstep(0.0350000001490116119384765625, 0.560000002384185791015625, mix(0.180000007152557373046875, 0.560000002384185791015625, _2906))));
                    float _2830 = _2934.z;
                    float _2831 = _2897.z;
                    float _2836 = max(_2831, _2830);
                    vec3 _2838 = _2777;
                    vec2 _2846 = _2838.xy + ((((mix(_2897.xy, _2934.xy, vec2(smoothstep(-0.1500000059604644775390625, 0.1500000059604644775390625, _2830 - _2831))) * _2802) * 0.86000001430511474609375) - (_2781.xy * 0.4799999892711639404296875)) * _2836);
                    vec3 _4282 = _2838;
                    _4282.x = _2846.x;
                    _4282.y = _2846.y;
                    _4282.z = _4282.z - ((_2782 * _2836) * (0.319999992847442626953125 + (0.319999992847442626953125 * smoothstep(0.039999999105930328369140625, 0.37999999523162841796875, _2782))));
                    _2777 = _4282;
                    _2776 = _4282;
                }
            }
        }
        morph = 0.0;
        localPosition = _2776;
    }
    else
    {
        if (ramped)
        {
            vec3 target = (localPosition_1 + push.normal1.xyz) + input_normal;
            float _324 = clamp(((max(abs(target.x), max(abs(target.y), abs(target.z))) * push.normal0.x) - push.normal0.y) * push.normal0.z, 0.0, 1.0);
            float _2936;
            {
                bool _2937;
                if (input_colorBgra.x > 0.999000012874603271484375)
                {
                    _2937 = input_colorBgra.y > 0.999000012874603271484375;
                }
                else
                {
                    _2937 = false;
                }
                if (_2937)
                {
                    _2937 = input_colorBgra.z > 0.999000012874603271484375;
                }
                else
                {
                    _2937 = false;
                }
                if (_2937)
                {
                    float _2958 = input_colorBgra.w * 3.0;
                    float _2938;
                    if (_2958 < 0.5)
                    {
                        _2938 = 0.0;
                    }
                    else
                    {
                        if (_2958 < 1.5)
                        {
                            _2938 = _324;
                        }
                        else
                        {
                            if (_2958 < 2.5)
                            {
                                _2938 = 1.0 - _324;
                            }
                            else
                            {
                                _2938 = 1.0;
                            }
                        }
                    }
                    _2936 = _2938;
                }
                else
                {
                    _2936 = input_colorBgra.z + ((input_colorBgra.y - input_colorBgra.x) * _324);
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
                morph = _2936 * morph;
            }
            _4153 = morph;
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
    float _2981;
    if (_447)
    {
        _2981 = -_436;
    }
    else
    {
        _2981 = _436;
    }
    vec4 _4288 = clip;
    _4288.y = _2981;
    _4288.z = (_4288.w - _4288.z) * 0.5;
    clip = _4288;
    vec4 _4148 = _4288;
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
        vec2 _2995 = ((input_surfaceNormal.xy * 255.0) - vec2(127.0)) * vec2(0.007936508394777774810791015625);
        float _2996 = dot(_2995, _2995);
        vec2 _3010 = ((input_surfaceNormal.zw * 255.0) - vec2(127.0)) * vec2(0.007936508394777774810791015625);
        float _3011 = dot(_3010, _3010);
        localNormal = mix(vec3(_2995 * 2.0, max(0.0, 1.0 - _2996)) / vec3(1.0 + _2996), vec3(_3010 * 2.0, max(0.0, 1.0 - _3011)) / vec3(1.0 + _3011), vec3(morph));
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
    vec3 _4152 = localNormal;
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
    vec3 _4154 = localPosition;
    vec2 _25;
    if (ramped)
    {
        _25 = input_diffuseUv + (input_lightmapUv * morph);
    }
    else
    {
        _25 = input_diffuseUv;
    }
    vec2 _4149 = _25;
    vec2 _4150 = input_lightmapUv;
    vec4 _26;
    if (ramped)
    {
        _26 = vec4(1.0);
    }
    else
    {
        _26 = input_colorBgra.zyxw;
    }
    gl_Position = _4148;
    entryPointParam_vertexMain_diffuseUv = _4149;
    entryPointParam_vertexMain_lightmapUv = _4150;
    entryPointParam_vertexMain_color = _26;
    entryPointParam_vertexMain_worldNormal = _4152;
    entryPointParam_vertexMain_fade = _4153;
    entryPointParam_vertexMain_surfacePosition = _4154;
}

