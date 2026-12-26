#version 430
#ifdef GL_ARB_shader_draw_parameters
#extension GL_ARB_shader_draw_parameters : enable
#endif

struct MeshPush
{
    mat4 modelViewProjection;
    vec4 markerExposure;
    vec4 normalKey0;
    vec4 normalKey1;
    vec4 normalKey2;
};

#ifndef SPIRV_CROSS_CONSTANT_ID_1
#define SPIRV_CROSS_CONSTANT_ID_1 0
#endif
const int cReflective = SPIRV_CROSS_CONSTANT_ID_1;
const bool _307 = (cReflective != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _622 = (cClipYDown != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_6
#define SPIRV_CROSS_CONSTANT_ID_6 0.0
#endif
const float cSunAmbientRed = SPIRV_CROSS_CONSTANT_ID_6;
#ifndef SPIRV_CROSS_CONSTANT_ID_7
#define SPIRV_CROSS_CONSTANT_ID_7 0.0
#endif
const float cSunAmbientGreen = SPIRV_CROSS_CONSTANT_ID_7;
#ifndef SPIRV_CROSS_CONSTANT_ID_8
#define SPIRV_CROSS_CONSTANT_ID_8 0.0
#endif
const float cSunAmbientBlue = SPIRV_CROSS_CONSTANT_ID_8;
#ifndef SPIRV_CROSS_CONSTANT_ID_9
#define SPIRV_CROSS_CONSTANT_ID_9 0.0
#endif
const float cSunRed = SPIRV_CROSS_CONSTANT_ID_9;
#ifndef SPIRV_CROSS_CONSTANT_ID_10
#define SPIRV_CROSS_CONSTANT_ID_10 0.0
#endif
const float cSunGreen = SPIRV_CROSS_CONSTANT_ID_10;
#ifndef SPIRV_CROSS_CONSTANT_ID_11
#define SPIRV_CROSS_CONSTANT_ID_11 0.0
#endif
const float cSunBlue = SPIRV_CROSS_CONSTANT_ID_11;
#ifndef SPIRV_CROSS_CONSTANT_ID_0
#define SPIRV_CROSS_CONSTANT_ID_0 0.501960813999176025390625
#endif
const float cAlphaReference = SPIRV_CROSS_CONSTANT_ID_0;
#ifndef SPIRV_CROSS_CONSTANT_ID_66
#define SPIRV_CROSS_CONSTANT_ID_66 0
#endif
const int cSamplerDecodes = SPIRV_CROSS_CONSTANT_ID_66;
const bool _1065 = (cSamplerDecodes != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_12
#define SPIRV_CROSS_CONSTANT_ID_12 0
#endif
const int cLinearScene = SPIRV_CROSS_CONSTANT_ID_12;
const bool _1119 = (cLinearScene == 0);
const bool _1222 = (cLinearScene != 0);

layout(binding = 0, std430) restrict readonly buffer StructuredBuffer
{
    float _member0[];
} pushBlocks;

#ifdef GL_ARB_shader_draw_parameters
#define SPIRV_Cross_BaseInstance gl_BaseInstanceARB
#else
uniform int SPIRV_Cross_BaseInstance;
#endif
layout(location = 0) in vec3 input_position;
layout(location = 5) in vec3 input_previousPosition;
layout(location = 1) in vec3 input_normal;
layout(location = 6) in vec3 input_previousNormal;
layout(location = 2) in vec2 input_diffuseUv;
layout(location = 3) in vec2 input_lightmapUv;
layout(location = 4) in vec4 input_colorBgra;
layout(location = 0) out vec2 entryPointParam_vertexMain_diffuseUv;
layout(location = 1) out vec2 entryPointParam_vertexMain_lightmapUv;
layout(location = 2) out vec4 entryPointParam_vertexMain_color;
layout(location = 3) out vec3 entryPointParam_vertexMain_normal;
layout(location = 4) out float entryPointParam_vertexMain_fade;
layout(location = 5) out float entryPointParam_vertexMain_fog;
layout(location = 6) out vec3 entryPointParam_vertexMain_reflection;
layout(location = 7) flat out uint entryPointParam_vertexMain_pushIndex;
MeshPush push;

void main()
{
    uint _92 = uint((gl_InstanceID + SPIRV_Cross_BaseInstance)) * 128u;
    MeshPush _269 = MeshPush(mat4(vec4(pushBlocks._member0[_92 / 4u], pushBlocks._member0[(_92 + 16u) / 4u], pushBlocks._member0[(_92 + 32u) / 4u], pushBlocks._member0[(_92 + 48u) / 4u]), vec4(pushBlocks._member0[(_92 + 4u) / 4u], pushBlocks._member0[(_92 + 20u) / 4u], pushBlocks._member0[(_92 + 36u) / 4u], pushBlocks._member0[(_92 + 52u) / 4u]), vec4(pushBlocks._member0[(_92 + 8u) / 4u], pushBlocks._member0[(_92 + 24u) / 4u], pushBlocks._member0[(_92 + 40u) / 4u], pushBlocks._member0[(_92 + 56u) / 4u]), vec4(pushBlocks._member0[(_92 + 12u) / 4u], pushBlocks._member0[(_92 + 28u) / 4u], pushBlocks._member0[(_92 + 44u) / 4u], pushBlocks._member0[(_92 + 60u) / 4u])), vec4(pushBlocks._member0[(_92 + 64u) / 4u], pushBlocks._member0[(_92 + 68u) / 4u], pushBlocks._member0[(_92 + 72u) / 4u], pushBlocks._member0[(_92 + 76u) / 4u]), vec4(pushBlocks._member0[(_92 + 80u) / 4u], pushBlocks._member0[(_92 + 84u) / 4u], pushBlocks._member0[(_92 + 88u) / 4u], pushBlocks._member0[(_92 + 92u) / 4u]), vec4(pushBlocks._member0[(_92 + 96u) / 4u], pushBlocks._member0[(_92 + 100u) / 4u], pushBlocks._member0[(_92 + 104u) / 4u], pushBlocks._member0[(_92 + 108u) / 4u]), vec4(pushBlocks._member0[(_92 + 112u) / 4u], pushBlocks._member0[(_92 + 116u) / 4u], pushBlocks._member0[(_92 + 120u) / 4u], pushBlocks._member0[(_92 + 124u) / 4u]));
    push = _269;
    uint _2030 = uint((gl_InstanceID + SPIRV_Cross_BaseInstance));
    vec3 localPosition_1 = input_position + ((input_previousPosition - input_position) * push.markerExposure.z);
    vec3 localNormal = input_normal + ((input_previousNormal - input_normal) * push.markerExposure.z);
    vec3 _2029 = vec3(0.0);
    if (_307)
    {
        vec3 _310 = normalize(-localPosition_1);
        vec3 _312 = normalize(localNormal);
        _2029 = (_312 * (2.0 * dot(_310, _312))) - _310;
    }
    float _2027 = 1.0;
    float terrain;
    if (abs(push.markerExposure.x) > 0.5)
    {
        terrain = push.normalKey0.w;
    }
    else
    {
        terrain = 0.0;
    }
    bool _342 = terrain > 0.5;
    float fogDensity;
    vec3 localPosition;
    vec2 diffuseUv;
    if (_342)
    {
        vec3 target = (input_position + push.normalKey1.xyz) + input_normal;
        float _369 = clamp(((max(abs(target.x), max(abs(target.y), abs(target.z))) * push.normalKey0.x) - push.normalKey0.y) * push.normalKey0.z, 0.0, 1.0);
        float _1720;
        {
            bool _1721;
            if (input_colorBgra.x > 0.999000012874603271484375)
            {
                _1721 = input_colorBgra.y > 0.999000012874603271484375;
            }
            else
            {
                _1721 = false;
            }
            if (_1721)
            {
                _1721 = input_colorBgra.z > 0.999000012874603271484375;
            }
            else
            {
                _1721 = false;
            }
            if (_1721)
            {
                float _1742 = input_colorBgra.w * 3.0;
                float _1722;
                if (_1742 < 0.5)
                {
                    _1722 = 0.0;
                }
                else
                {
                    if (_1742 < 1.5)
                    {
                        _1722 = _369;
                    }
                    else
                    {
                        if (_1742 < 2.5)
                        {
                            _1722 = 1.0 - _369;
                        }
                        else
                        {
                            _1722 = 1.0;
                        }
                    }
                }
                _1720 = _1722;
            }
            else
            {
                _1720 = input_colorBgra.z + ((input_colorBgra.y - input_colorBgra.x) * _369);
            }
        }
        if (terrain > 2.5)
        {
            fogDensity = 1.0;
        }
        else
        {
            if (terrain > 1.5)
            {
                fogDensity = 1.0 - _369;
            }
            else
            {
                fogDensity = _369;
            }
            fogDensity = _1720 * fogDensity;
        }
        _2027 = fogDensity;
        localPosition = input_position + (input_normal * _369);
        diffuseUv = input_diffuseUv + (input_lightmapUv * _369);
    }
    else
    {
        localPosition = localPosition_1;
        diffuseUv = input_diffuseUv;
    }
    vec4 clip = vec4(localPosition, 1.0) * push.modelViewProjection;
    bool _24;
    if (abs(push.markerExposure.x) > 0.5)
    {
        _24 = push.markerExposure.x < 1.5;
    }
    else
    {
        _24 = false;
    }
    if (_24)
    {
        fogDensity = push.normalKey2.w;
    }
    else
    {
        fogDensity = 0.0;
    }
    bool _514 = fogDensity > 0.0;
    float facing;
    if (_514)
    {
        facing = clamp(exp((-fogDensity) * max(clip.w, 0.0)), 0.0, 1.0);
    }
    else
    {
        facing = 1.0;
    }
    float _2028 = facing;
    if (_514)
    {
        _24 = terrain < 0.5;
    }
    else
    {
        _24 = false;
    }
    if (_24)
    {
        _24 = push.normalKey1.w > 0.0;
    }
    else
    {
        _24 = false;
    }
    if (_24)
    {
        _2028 = clamp(push.normalKey1.w - (fogDensity * clip.w), 0.0, 1.0);
    }
    bool _1765;
    if (push.markerExposure.x == 0.25)
    {
        _1765 = true;
    }
    else
    {
        _1765 = push.markerExposure.x == 0.375;
    }
    if (_1765)
    {
        _2029 = vec3((clip.xy * length(push.normalKey0.xyz)) / max(vec2(length(push.modelViewProjection[0].xyz), length(push.modelViewProjection[1].xyz)), vec2(9.9999999392252902907785028219223e-09)), clip.w);
    }
    float _1774;
    if (_622)
    {
        _1774 = -clip.y;
    }
    else
    {
        _1774 = clip.y;
    }
    vec4 _2062 = clip;
    _2062.y = _1774;
    _2062.z = (_2062.w - _2062.z) * 0.5;
    clip = _2062;
    vec4 _2022 = _2062;
    vec2 _2023 = diffuseUv;
    vec2 _2024 = input_lightmapUv;
    vec4 _26;
    if (_342)
    {
        _26 = vec4(1.0);
    }
    else
    {
        _26 = input_colorBgra.zyxw;
    }
    vec4 _2025 = _26;
    if (abs(push.markerExposure.x) > 0.5)
    {
        _24 = terrain < 0.5;
    }
    else
    {
        _24 = false;
    }
    if (_24)
    {
        _24 = push.normalKey0.w >= 0.0;
    }
    else
    {
        _24 = false;
    }
    if (_24)
    {
        _24 = dot(push.normalKey0.xyz, push.normalKey0.xyz) > 9.9999999392252902907785028219223e-09;
    }
    else
    {
        _24 = false;
    }
    if (_24)
    {
        float _693 = length(localNormal);
        if (_693 > 0.0)
        {
            facing = dot(localNormal / vec3(_693), push.normalKey0.xyz);
        }
        else
        {
            facing = 0.0;
        }
        vec4 _715 = _2025;
        vec3 _720 = _715.xyz * clamp(vec3(cSunAmbientRed, cSunAmbientGreen, cSunAmbientBlue) + (vec3(cSunRed, cSunGreen, cSunBlue) * max(facing, 0.0)), vec3(0.0), vec3(1.0));
        vec4 _2067 = _715;
        _2067.x = _720.x;
        _2067.y = _720.y;
        _2067.z = _720.z;
        _2025 = _2067;
    }
    vec3 thirdRow;
    if (abs(push.markerExposure.x) < 0.5)
    {
        vec3 _742 = cross(push.normalKey0.xyz, push.normalKey1.xyz);
        if (dot(push.normalKey2.xyz, push.normalKey2.xyz) > 2.0)
        {
            facing = -1.0;
        }
        else
        {
            facing = 1.0;
        }
        float _751 = length(_742);
        if (_751 > 0.0)
        {
            localPosition = _742 * ((facing * length(push.normalKey0.xyz)) / _751);
        }
        else
        {
            localPosition = vec3(0.0);
        }
        thirdRow = localPosition;
    }
    else
    {
        thirdRow = push.normalKey2.xyz;
    }
    gl_Position = _2022;
    entryPointParam_vertexMain_diffuseUv = _2023;
    entryPointParam_vertexMain_lightmapUv = _2024;
    entryPointParam_vertexMain_color = _2025;
    entryPointParam_vertexMain_normal = vec3(dot(push.normalKey0.xyz, localNormal), dot(push.normalKey1.xyz, localNormal), dot(thirdRow, localNormal));
    entryPointParam_vertexMain_fade = _2027;
    entryPointParam_vertexMain_fog = _2028;
    entryPointParam_vertexMain_reflection = _2029;
    entryPointParam_vertexMain_pushIndex = _2030;
}

