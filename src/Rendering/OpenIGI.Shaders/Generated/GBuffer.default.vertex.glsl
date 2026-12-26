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
const bool _1792 = (cSamplerDecodes != 0);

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
    float _4127 = 1.0;
    float morph;
    vec3 localPosition;
    if (grass)
    {
        vec3 _125 = vec3(input_diffuseUv, input_lightmapUv.x);
        vec3 _2750;
        {
            vec3 _2751 = localPosition_1;
            vec3 _2755 = localPosition_1 - _125;
            float _2756 = _2755.z;
            if (_2756 <= 0.0)
            {
                _2750 = _2751;
            }
            else
            {
                float _2776 = _2756 * clamp(0.3499999940395355224609375 + (_2756 * 1.7999999523162841796875), 0.0, 1.0);
                vec3 _2777 = _2751;
                vec2 _2781 = _2777.xy + (vec2(1.0, 0.4199999868869781494140625) * (_2776 * ((0.093000002205371856689453125 * sin(input_lightmapUv.y - push.normal1.w)) + (0.0379999987781047821044921875 * sin((input_lightmapUv.y * 3.0) - (push.normal1.w * 4.0))))));
                vec3 _4252 = _2777;
                _4252.x = _2781.x;
                _4252.y = _2781.y;
                _2751 = _4252;
                vec3 _2794 = push.normal0.xyz - _125;
                if (dot(_2794, _2794) > 64.0)
                {
                    _2750 = _2751;
                }
                else
                {
                    vec3 _2837 = push.normal1.xyz - push.normal0.xyz;
                    float _2843 = clamp(dot(_125 - push.normal0.xyz, _2837) / max(dot(_2837, _2837), 9.9999997473787516355514526367188e-05), 0.0, 1.0);
                    vec3 _2846 = _125 - (push.normal0.xyz + (_2837 * _2843));
                    vec2 _2848 = _2846.xy;
                    vec2 _2860 = _2837.xy;
                    vec2 _2866 = _2848 - (_2860 * (0.119999997317790985107421875 * inversesqrt(0.039999999105930328369140625 + dot(_2860, _2860))));
                    vec3 _2871 = vec3(_2866 * inversesqrt(0.0030000000260770320892333984375 + dot(_2866, _2866)), ((1.0 - smoothstep(0.12999999523162841796875, 0.62999999523162841796875, length(_2848))) * (1.0 - smoothstep(0.25, 0.64999997615814208984375, abs(_2846.z)))) * (1.0 - smoothstep(0.0350000001490116119384765625, 0.560000002384185791015625, mix(0.0, 0.180000007152557373046875, _2843))));
                    vec3 _2874 = push.normal2.xyz - push.normal1.xyz;
                    float _2880 = clamp(dot(_125 - push.normal1.xyz, _2874) / max(dot(_2874, _2874), 9.9999997473787516355514526367188e-05), 0.0, 1.0);
                    vec3 _2883 = _125 - (push.normal1.xyz + (_2874 * _2880));
                    vec2 _2885 = _2883.xy;
                    vec2 _2897 = _2874.xy;
                    vec2 _2903 = _2885 - (_2897 * (0.119999997317790985107421875 * inversesqrt(0.039999999105930328369140625 + dot(_2897, _2897))));
                    vec3 _2908 = vec3(_2903 * inversesqrt(0.0030000000260770320892333984375 + dot(_2903, _2903)), ((1.0 - smoothstep(0.12999999523162841796875, 0.62999999523162841796875, length(_2885))) * (1.0 - smoothstep(0.25, 0.64999997615814208984375, abs(_2883.z)))) * (1.0 - smoothstep(0.0350000001490116119384765625, 0.560000002384185791015625, mix(0.180000007152557373046875, 0.560000002384185791015625, _2880))));
                    float _2804 = _2908.z;
                    float _2805 = _2871.z;
                    float _2810 = max(_2805, _2804);
                    vec3 _2812 = _2751;
                    vec2 _2820 = _2812.xy + ((((mix(_2871.xy, _2908.xy, vec2(smoothstep(-0.1500000059604644775390625, 0.1500000059604644775390625, _2804 - _2805))) * _2776) * 0.86000001430511474609375) - (_2755.xy * 0.4799999892711639404296875)) * _2810);
                    vec3 _4256 = _2812;
                    _4256.x = _2820.x;
                    _4256.y = _2820.y;
                    _4256.z = _4256.z - ((_2756 * _2810) * (0.319999992847442626953125 + (0.319999992847442626953125 * smoothstep(0.039999999105930328369140625, 0.37999999523162841796875, _2756))));
                    _2751 = _4256;
                    _2750 = _4256;
                }
            }
        }
        morph = 0.0;
        localPosition = _2750;
    }
    else
    {
        if (ramped)
        {
            vec3 target = (localPosition_1 + push.normal1.xyz) + input_normal;
            float _324 = clamp(((max(abs(target.x), max(abs(target.y), abs(target.z))) * push.normal0.x) - push.normal0.y) * push.normal0.z, 0.0, 1.0);
            float _2910;
            {
                bool _2911;
                if (input_colorBgra.x > 0.999000012874603271484375)
                {
                    _2911 = input_colorBgra.y > 0.999000012874603271484375;
                }
                else
                {
                    _2911 = false;
                }
                if (_2911)
                {
                    _2911 = input_colorBgra.z > 0.999000012874603271484375;
                }
                else
                {
                    _2911 = false;
                }
                if (_2911)
                {
                    float _2932 = input_colorBgra.w * 3.0;
                    float _2912;
                    if (_2932 < 0.5)
                    {
                        _2912 = 0.0;
                    }
                    else
                    {
                        if (_2932 < 1.5)
                        {
                            _2912 = _324;
                        }
                        else
                        {
                            if (_2932 < 2.5)
                            {
                                _2912 = 1.0 - _324;
                            }
                            else
                            {
                                _2912 = 1.0;
                            }
                        }
                    }
                    _2910 = _2912;
                }
                else
                {
                    _2910 = input_colorBgra.z + ((input_colorBgra.y - input_colorBgra.x) * _324);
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
                morph = _2910 * morph;
            }
            _4127 = morph;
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
    float _2955;
    if (_447)
    {
        _2955 = -_436;
    }
    else
    {
        _2955 = _436;
    }
    vec4 _4262 = clip;
    _4262.y = _2955;
    _4262.z = (_4262.w - _4262.z) * 0.5;
    clip = _4262;
    vec4 _4122 = _4262;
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
        vec2 _2969 = ((input_surfaceNormal.xy * 255.0) - vec2(127.0)) * vec2(0.007936508394777774810791015625);
        float _2970 = dot(_2969, _2969);
        vec2 _2984 = ((input_surfaceNormal.zw * 255.0) - vec2(127.0)) * vec2(0.007936508394777774810791015625);
        float _2985 = dot(_2984, _2984);
        localNormal = mix(vec3(_2969 * 2.0, max(0.0, 1.0 - _2970)) / vec3(1.0 + _2970), vec3(_2984 * 2.0, max(0.0, 1.0 - _2985)) / vec3(1.0 + _2985), vec3(morph));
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
    vec3 _4126 = localNormal;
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
    vec3 _4128 = localPosition;
    vec2 _25;
    if (ramped)
    {
        _25 = input_diffuseUv + (input_lightmapUv * morph);
    }
    else
    {
        _25 = input_diffuseUv;
    }
    vec2 _4123 = _25;
    vec2 _4124 = input_lightmapUv;
    vec4 _26;
    if (ramped)
    {
        _26 = vec4(1.0);
    }
    else
    {
        _26 = input_colorBgra.zyxw;
    }
    gl_Position = _4122;
    entryPointParam_vertexMain_diffuseUv = _4123;
    entryPointParam_vertexMain_lightmapUv = _4124;
    entryPointParam_vertexMain_color = _26;
    entryPointParam_vertexMain_worldNormal = _4126;
    entryPointParam_vertexMain_fade = _4127;
    entryPointParam_vertexMain_surfacePosition = _4128;
}

