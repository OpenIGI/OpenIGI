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
const bool _305 = (cReflective != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _571 = (cClipYDown != 0);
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
const bool _1001 = (cSamplerDecodes != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_12
#define SPIRV_CROSS_CONSTANT_ID_12 0
#endif
const int cLinearScene = SPIRV_CROSS_CONSTANT_ID_12;
const bool _1056 = (cLinearScene == 0);
const bool _1144 = (cLinearScene != 0);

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
    uint _90 = uint((gl_InstanceID + SPIRV_Cross_BaseInstance)) * 128u;
    MeshPush _267 = MeshPush(mat4(vec4(pushBlocks._member0[_90 / 4u], pushBlocks._member0[(_90 + 16u) / 4u], pushBlocks._member0[(_90 + 32u) / 4u], pushBlocks._member0[(_90 + 48u) / 4u]), vec4(pushBlocks._member0[(_90 + 4u) / 4u], pushBlocks._member0[(_90 + 20u) / 4u], pushBlocks._member0[(_90 + 36u) / 4u], pushBlocks._member0[(_90 + 52u) / 4u]), vec4(pushBlocks._member0[(_90 + 8u) / 4u], pushBlocks._member0[(_90 + 24u) / 4u], pushBlocks._member0[(_90 + 40u) / 4u], pushBlocks._member0[(_90 + 56u) / 4u]), vec4(pushBlocks._member0[(_90 + 12u) / 4u], pushBlocks._member0[(_90 + 28u) / 4u], pushBlocks._member0[(_90 + 44u) / 4u], pushBlocks._member0[(_90 + 60u) / 4u])), vec4(pushBlocks._member0[(_90 + 64u) / 4u], pushBlocks._member0[(_90 + 68u) / 4u], pushBlocks._member0[(_90 + 72u) / 4u], pushBlocks._member0[(_90 + 76u) / 4u]), vec4(pushBlocks._member0[(_90 + 80u) / 4u], pushBlocks._member0[(_90 + 84u) / 4u], pushBlocks._member0[(_90 + 88u) / 4u], pushBlocks._member0[(_90 + 92u) / 4u]), vec4(pushBlocks._member0[(_90 + 96u) / 4u], pushBlocks._member0[(_90 + 100u) / 4u], pushBlocks._member0[(_90 + 104u) / 4u], pushBlocks._member0[(_90 + 108u) / 4u]), vec4(pushBlocks._member0[(_90 + 112u) / 4u], pushBlocks._member0[(_90 + 116u) / 4u], pushBlocks._member0[(_90 + 120u) / 4u], pushBlocks._member0[(_90 + 124u) / 4u]));
    push = _267;
    uint _1417 = uint((gl_InstanceID + SPIRV_Cross_BaseInstance));
    vec3 localPosition_1 = input_position + ((input_previousPosition - input_position) * push.markerExposure.z);
    vec3 localNormal = input_normal + ((input_previousNormal - input_normal) * push.markerExposure.z);
    vec3 _1416 = vec3(0.0);
    if (_305)
    {
        vec3 _308 = normalize(-localPosition_1);
        vec3 _310 = normalize(localNormal);
        _1416 = (_310 * (2.0 * dot(_308, _310))) - _308;
    }
    float _1414 = 1.0;
    float terrain;
    if (abs(push.markerExposure.x) > 0.5)
    {
        terrain = push.normalKey0.w;
    }
    else
    {
        terrain = 0.0;
    }
    bool _340 = terrain > 0.5;
    float fogDensity;
    vec3 localPosition;
    vec2 diffuseUv;
    if (_340)
    {
        vec3 target = (input_position + push.normalKey1.xyz) + input_normal;
        float _367 = clamp(((max(abs(target.x), max(abs(target.y), abs(target.z))) * push.normalKey0.x) - push.normalKey0.y) * push.normalKey0.z, 0.0, 1.0);
        float _1278;
        {
            bool _1279;
            if (input_colorBgra.x > 0.999000012874603271484375)
            {
                _1279 = input_colorBgra.y > 0.999000012874603271484375;
            }
            else
            {
                _1279 = false;
            }
            if (_1279)
            {
                _1279 = input_colorBgra.z > 0.999000012874603271484375;
            }
            else
            {
                _1279 = false;
            }
            if (_1279)
            {
                float _1300 = input_colorBgra.w * 3.0;
                float _1280;
                if (_1300 < 0.5)
                {
                    _1280 = 0.0;
                }
                else
                {
                    if (_1300 < 1.5)
                    {
                        _1280 = _367;
                    }
                    else
                    {
                        if (_1300 < 2.5)
                        {
                            _1280 = 1.0 - _367;
                        }
                        else
                        {
                            _1280 = 1.0;
                        }
                    }
                }
                _1278 = _1280;
            }
            else
            {
                _1278 = input_colorBgra.z + ((input_colorBgra.y - input_colorBgra.x) * _367);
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
                fogDensity = 1.0 - _367;
            }
            else
            {
                fogDensity = _367;
            }
            fogDensity = _1278 * fogDensity;
        }
        _1414 = fogDensity;
        localPosition = input_position + (input_normal * _367);
        diffuseUv = input_diffuseUv + (input_lightmapUv * _367);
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
    bool _512 = fogDensity > 0.0;
    float facing;
    if (_512)
    {
        facing = clamp(exp((-fogDensity) * max(clip.w, 0.0)), 0.0, 1.0);
    }
    else
    {
        facing = 1.0;
    }
    float _1415 = facing;
    if (_512)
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
        _1415 = clamp(push.normalKey1.w - (fogDensity * clip.w), 0.0, 1.0);
    }
    float _1323;
    if (_571)
    {
        _1323 = -clip.y;
    }
    else
    {
        _1323 = clip.y;
    }
    vec4 _1438 = clip;
    _1438.y = _1323;
    _1438.z = (_1438.w - _1438.z) * 0.5;
    clip = _1438;
    vec4 _1409 = _1438;
    vec2 _1410 = diffuseUv;
    vec2 _1411 = input_lightmapUv;
    vec4 _26;
    if (_340)
    {
        _26 = vec4(1.0);
    }
    else
    {
        _26 = input_colorBgra.zyxw;
    }
    vec4 _1412 = _26;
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
        float _643 = length(localNormal);
        if (_643 > 0.0)
        {
            facing = dot(localNormal / vec3(_643), push.normalKey0.xyz);
        }
        else
        {
            facing = 0.0;
        }
        vec4 _665 = _1412;
        vec3 _670 = _665.xyz * clamp(vec3(cSunAmbientRed, cSunAmbientGreen, cSunAmbientBlue) + (vec3(cSunRed, cSunGreen, cSunBlue) * max(facing, 0.0)), vec3(0.0), vec3(1.0));
        vec4 _1443 = _665;
        _1443.x = _670.x;
        _1443.y = _670.y;
        _1443.z = _670.z;
        _1412 = _1443;
    }
    vec3 thirdRow;
    if (abs(push.markerExposure.x) < 0.5)
    {
        vec3 _692 = cross(push.normalKey0.xyz, push.normalKey1.xyz);
        if (dot(push.normalKey2.xyz, push.normalKey2.xyz) > 2.0)
        {
            facing = -1.0;
        }
        else
        {
            facing = 1.0;
        }
        float _701 = length(_692);
        if (_701 > 0.0)
        {
            localPosition = _692 * ((facing * length(push.normalKey0.xyz)) / _701);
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
    gl_Position = _1409;
    entryPointParam_vertexMain_diffuseUv = _1410;
    entryPointParam_vertexMain_lightmapUv = _1411;
    entryPointParam_vertexMain_color = _1412;
    entryPointParam_vertexMain_normal = vec3(dot(push.normalKey0.xyz, localNormal), dot(push.normalKey1.xyz, localNormal), dot(thirdRow, localNormal));
    entryPointParam_vertexMain_fade = _1414;
    entryPointParam_vertexMain_fog = _1415;
    entryPointParam_vertexMain_reflection = _1416;
    entryPointParam_vertexMain_pushIndex = _1417;
}

