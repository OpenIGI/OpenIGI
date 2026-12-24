#version 430

#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _247 = (cClipYDown != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_0
#define SPIRV_CROSS_CONSTANT_ID_0 0.501960813999176025390625
#endif
const float cAlphaReference = SPIRV_CROSS_CONSTANT_ID_0;
#ifndef SPIRV_CROSS_CONSTANT_ID_66
#define SPIRV_CROSS_CONSTANT_ID_66 0
#endif
const int cSamplerDecodes = SPIRV_CROSS_CONSTANT_ID_66;
const bool _1569 = (cSamplerDecodes != 0);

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
layout(location = 1) in vec3 input_normal;
layout(location = 4) in vec4 input_colorBgra;
layout(location = 7) in vec3 input_previousNormal;
layout(location = 5) in vec4 input_surfaceNormal;
layout(location = 2) in vec2 input_diffuseUv;
layout(location = 3) in vec2 input_lightmapUv;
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
    vec3 localPosition_1 = input_position + ((input_previousPosition - input_position) * push.normal1.w);
    float _3640 = 1.0;
    float morph;
    vec3 localPosition;
    if (ramped)
    {
        vec3 target = (localPosition_1 + push.normal1.xyz) + input_normal;
        float _122 = clamp(((max(abs(target.x), max(abs(target.y), abs(target.z))) * push.normal0.x) - push.normal0.y) * push.normal0.z, 0.0, 1.0);
        float _2423;
        {
            bool _2424;
            if (input_colorBgra.x > 0.999000012874603271484375)
            {
                _2424 = input_colorBgra.y > 0.999000012874603271484375;
            }
            else
            {
                _2424 = false;
            }
            if (_2424)
            {
                _2424 = input_colorBgra.z > 0.999000012874603271484375;
            }
            else
            {
                _2424 = false;
            }
            if (_2424)
            {
                float _2445 = input_colorBgra.w * 3.0;
                float _2425;
                if (_2445 < 0.5)
                {
                    _2425 = 0.0;
                }
                else
                {
                    if (_2445 < 1.5)
                    {
                        _2425 = _122;
                    }
                    else
                    {
                        if (_2445 < 2.5)
                        {
                            _2425 = 1.0 - _122;
                        }
                        else
                        {
                            _2425 = 1.0;
                        }
                    }
                }
                _2423 = _2425;
            }
            else
            {
                _2423 = input_colorBgra.z + ((input_colorBgra.y - input_colorBgra.x) * _122);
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
                morph = 1.0 - _122;
            }
            else
            {
                morph = _122;
            }
            morph = _2423 * morph;
        }
        _3640 = morph;
        morph = _122;
        localPosition = localPosition_1 + (input_normal * _122);
    }
    else
    {
        morph = 0.0;
        localPosition = localPosition_1;
    }
    vec4 _233 = vec4(localPosition, 1.0) * spvWorkaroundRowMajor(push.modelViewProjection);
    vec4 clip = _233;
    float _236 = _233.y;
    float _2468;
    if (_247)
    {
        _2468 = -_236;
    }
    else
    {
        _2468 = _236;
    }
    vec4 _3763 = clip;
    _3763.y = _2468;
    _3763.z = (_3763.w - _3763.z) * 0.5;
    clip = _3763;
    vec4 _3635 = _3763;
    vec3 localNormal;
    if (input_surfaceNormal.w > 0.5)
    {
        localNormal = (input_surfaceNormal.xyz * 2.0) - vec3(1.0);
    }
    else
    {
        localNormal = input_normal + ((input_previousNormal - input_normal) * push.normal1.w);
    }
    bool _22;
    if (ramped)
    {
        _22 = input_surfaceNormal.w > 0.001000000047497451305389404296875;
    }
    else
    {
        _22 = false;
    }
    if (_22)
    {
        _22 = input_surfaceNormal.w < 0.999000012874603271484375;
    }
    else
    {
        _22 = false;
    }
    if (_22)
    {
        vec2 _2482 = ((input_surfaceNormal.xy * 255.0) - vec2(127.0)) * vec2(0.007936508394777774810791015625);
        float _2483 = dot(_2482, _2482);
        vec2 _2497 = ((input_surfaceNormal.zw * 255.0) - vec2(127.0)) * vec2(0.007936508394777774810791015625);
        float _2498 = dot(_2497, _2497);
        localNormal = mix(vec3(_2482 * 2.0, max(0.0, 1.0 - _2483)) / vec3(1.0 + _2483), vec3(_2497 * 2.0, max(0.0, 1.0 - _2498)) / vec3(1.0 + _2498), vec3(morph));
    }
    if (!ramped)
    {
        localNormal = ((push.normal0.xyz * localNormal.x) + (push.normal1.xyz * localNormal.y)) + (push.normal2.xyz * localNormal.z);
    }
    vec3 _3639 = localNormal;
    if (ramped)
    {
        localPosition += push.normal1.xyz;
    }
    else
    {
        localPosition = ((push.normal0.xyz * localPosition.x) + (push.normal1.xyz * localPosition.y)) + (push.normal2.xyz * localPosition.z);
    }
    vec3 _3641 = localPosition;
    vec2 _24;
    if (ramped)
    {
        _24 = input_diffuseUv + (input_lightmapUv * morph);
    }
    else
    {
        _24 = input_diffuseUv;
    }
    vec2 _3636 = _24;
    vec2 _3637 = input_lightmapUv;
    vec4 _25;
    if (ramped)
    {
        _25 = vec4(1.0);
    }
    else
    {
        _25 = input_colorBgra.zyxw;
    }
    gl_Position = _3635;
    entryPointParam_vertexMain_diffuseUv = _3636;
    entryPointParam_vertexMain_lightmapUv = _3637;
    entryPointParam_vertexMain_color = _25;
    entryPointParam_vertexMain_worldNormal = _3639;
    entryPointParam_vertexMain_fade = _3640;
    entryPointParam_vertexMain_surfacePosition = _3641;
}

