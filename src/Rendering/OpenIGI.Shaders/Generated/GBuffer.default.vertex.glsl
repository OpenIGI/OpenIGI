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
const bool _1567 = (cSamplerDecodes != 0);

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
    float _3545 = 1.0;
    float morph;
    vec3 localPosition;
    if (ramped)
    {
        vec3 target = (localPosition_1 + push.normal1.xyz) + input_normal;
        float _122 = clamp(((max(abs(target.x), max(abs(target.y), abs(target.z))) * push.normal0.x) - push.normal0.y) * push.normal0.z, 0.0, 1.0);
        float _2359;
        {
            bool _2360;
            if (input_colorBgra.x > 0.999000012874603271484375)
            {
                _2360 = input_colorBgra.y > 0.999000012874603271484375;
            }
            else
            {
                _2360 = false;
            }
            if (_2360)
            {
                _2360 = input_colorBgra.z > 0.999000012874603271484375;
            }
            else
            {
                _2360 = false;
            }
            if (_2360)
            {
                float _2381 = input_colorBgra.w * 3.0;
                float _2361;
                if (_2381 < 0.5)
                {
                    _2361 = 0.0;
                }
                else
                {
                    if (_2381 < 1.5)
                    {
                        _2361 = _122;
                    }
                    else
                    {
                        if (_2381 < 2.5)
                        {
                            _2361 = 1.0 - _122;
                        }
                        else
                        {
                            _2361 = 1.0;
                        }
                    }
                }
                _2359 = _2361;
            }
            else
            {
                _2359 = input_colorBgra.z + ((input_colorBgra.y - input_colorBgra.x) * _122);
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
            morph = _2359 * morph;
        }
        _3545 = morph;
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
    float _2404;
    if (_247)
    {
        _2404 = -_236;
    }
    else
    {
        _2404 = _236;
    }
    vec4 _3668 = clip;
    _3668.y = _2404;
    _3668.z = (_3668.w - _3668.z) * 0.5;
    clip = _3668;
    vec4 _3540 = _3668;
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
        vec2 _2418 = ((input_surfaceNormal.xy * 255.0) - vec2(127.0)) * vec2(0.007936508394777774810791015625);
        float _2419 = dot(_2418, _2418);
        vec2 _2433 = ((input_surfaceNormal.zw * 255.0) - vec2(127.0)) * vec2(0.007936508394777774810791015625);
        float _2434 = dot(_2433, _2433);
        localNormal = mix(vec3(_2418 * 2.0, max(0.0, 1.0 - _2419)) / vec3(1.0 + _2419), vec3(_2433 * 2.0, max(0.0, 1.0 - _2434)) / vec3(1.0 + _2434), vec3(morph));
    }
    if (!ramped)
    {
        localNormal = ((push.normal0.xyz * localNormal.x) + (push.normal1.xyz * localNormal.y)) + (push.normal2.xyz * localNormal.z);
    }
    vec3 _3544 = localNormal;
    if (ramped)
    {
        localPosition += push.normal1.xyz;
    }
    else
    {
        localPosition = ((push.normal0.xyz * localPosition.x) + (push.normal1.xyz * localPosition.y)) + (push.normal2.xyz * localPosition.z);
    }
    vec3 _3546 = localPosition;
    vec2 _24;
    if (ramped)
    {
        _24 = input_diffuseUv + (input_lightmapUv * morph);
    }
    else
    {
        _24 = input_diffuseUv;
    }
    vec2 _3541 = _24;
    vec2 _3542 = input_lightmapUv;
    vec4 _25;
    if (ramped)
    {
        _25 = vec4(1.0);
    }
    else
    {
        _25 = input_colorBgra.zyxw;
    }
    gl_Position = _3540;
    entryPointParam_vertexMain_diffuseUv = _3541;
    entryPointParam_vertexMain_lightmapUv = _3542;
    entryPointParam_vertexMain_color = _25;
    entryPointParam_vertexMain_worldNormal = _3544;
    entryPointParam_vertexMain_fade = _3545;
    entryPointParam_vertexMain_surfacePosition = _3546;
}

