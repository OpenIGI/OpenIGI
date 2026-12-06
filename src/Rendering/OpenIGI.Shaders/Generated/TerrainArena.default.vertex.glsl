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
const bool _422 = (cReflective != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _677 = (cClipYDown != 0);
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
const bool _1089 = (cSamplerDecodes != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_12
#define SPIRV_CROSS_CONSTANT_ID_12 0
#endif
const int cLinearScene = SPIRV_CROSS_CONSTANT_ID_12;
const bool _1144 = (cLinearScene == 0);
const bool _1232 = (cLinearScene != 0);

layout(binding = 2, std430) restrict readonly buffer StructuredBuffer
{
    float _member0[];
} pushBlocks;

layout(binding = 0, std430) restrict readonly buffer uTerrainChunkRecord
{
    uint _member0[];
} uTerrainChunkRecord_1;

layout(binding = 1, std430) restrict readonly buffer uTerrainChunks
{
    vec4 _member0[];
} uTerrainChunks_1;

#ifdef GL_ARB_shader_draw_parameters
#define SPIRV_Cross_BaseInstance gl_BaseInstanceARB
#else
uniform int SPIRV_Cross_BaseInstance;
#endif
layout(location = 7) in uint input_chunk;
layout(location = 0) out vec2 entryPointParam_vertexMain_diffuseUv;
layout(location = 1) out vec2 entryPointParam_vertexMain_lightmapUv;
layout(location = 2) out vec4 entryPointParam_vertexMain_color;
layout(location = 3) out vec3 entryPointParam_vertexMain_normal;
layout(location = 4) out float entryPointParam_vertexMain_fade;
layout(location = 5) out float entryPointParam_vertexMain_fog;
layout(location = 6) out vec3 entryPointParam_vertexMain_reflection;
layout(location = 7) flat out uint entryPointParam_vertexMain_pushIndex;
layout(location = 0) in vec3 input_position;
layout(location = 5) in vec3 input_previousPosition;
layout(location = 1) in vec3 input_normal;
layout(location = 6) in vec3 input_previousNormal;
layout(location = 2) in vec2 input_diffuseUv;
layout(location = 3) in vec2 input_lightmapUv;
layout(location = 4) in vec4 input_colorBgra;
MeshPush push;

void main()
{
    {
        uint _92 = uint((gl_InstanceID + SPIRV_Cross_BaseInstance)) * 128u;
        MeshPush _269 = MeshPush(mat4(vec4(pushBlocks._member0[_92 / 4u], pushBlocks._member0[(_92 + 16u) / 4u], pushBlocks._member0[(_92 + 32u) / 4u], pushBlocks._member0[(_92 + 48u) / 4u]), vec4(pushBlocks._member0[(_92 + 4u) / 4u], pushBlocks._member0[(_92 + 20u) / 4u], pushBlocks._member0[(_92 + 36u) / 4u], pushBlocks._member0[(_92 + 52u) / 4u]), vec4(pushBlocks._member0[(_92 + 8u) / 4u], pushBlocks._member0[(_92 + 24u) / 4u], pushBlocks._member0[(_92 + 40u) / 4u], pushBlocks._member0[(_92 + 56u) / 4u]), vec4(pushBlocks._member0[(_92 + 12u) / 4u], pushBlocks._member0[(_92 + 28u) / 4u], pushBlocks._member0[(_92 + 44u) / 4u], pushBlocks._member0[(_92 + 60u) / 4u])), vec4(pushBlocks._member0[(_92 + 64u) / 4u], pushBlocks._member0[(_92 + 68u) / 4u], pushBlocks._member0[(_92 + 72u) / 4u], pushBlocks._member0[(_92 + 76u) / 4u]), vec4(pushBlocks._member0[(_92 + 80u) / 4u], pushBlocks._member0[(_92 + 84u) / 4u], pushBlocks._member0[(_92 + 88u) / 4u], pushBlocks._member0[(_92 + 92u) / 4u]), vec4(pushBlocks._member0[(_92 + 96u) / 4u], pushBlocks._member0[(_92 + 100u) / 4u], pushBlocks._member0[(_92 + 104u) / 4u], pushBlocks._member0[(_92 + 108u) / 4u]), vec4(pushBlocks._member0[(_92 + 112u) / 4u], pushBlocks._member0[(_92 + 116u) / 4u], pushBlocks._member0[(_92 + 120u) / 4u], pushBlocks._member0[(_92 + 124u) / 4u]));
        push = _269;
        uint _1507 = uint((gl_InstanceID + SPIRV_Cross_BaseInstance));
        vec4 _1499;
        vec2 _1500;
        vec2 _1501;
        vec4 _1502;
        float _1504;
        float _1505;
        vec3 _1506;
        if (uTerrainChunkRecord_1._member0[input_chunk] == 4294967295u)
        {
            _1500 = vec2(0.0);
            _1501 = vec2(0.0);
            _1502 = vec4(0.0);
            _1504 = 0.0;
            _1505 = 0.0;
            _1506 = vec3(0.0);
            _1499 = vec4(2.0, 2.0, 2.0, 1.0);
            uint _305 = uint((gl_InstanceID + SPIRV_Cross_BaseInstance));
            _1507 = _305;
            gl_Position = vec4(2.0, 2.0, 2.0, 1.0);
            entryPointParam_vertexMain_diffuseUv = vec2(0.0);
            entryPointParam_vertexMain_lightmapUv = vec2(0.0);
            entryPointParam_vertexMain_color = vec4(0.0);
            entryPointParam_vertexMain_normal = vec3(0.0);
            entryPointParam_vertexMain_fade = 0.0;
            entryPointParam_vertexMain_fog = 0.0;
            entryPointParam_vertexMain_reflection = vec3(0.0);
            entryPointParam_vertexMain_pushIndex = _305;
        }
        else
        {
            uint at = uTerrainChunkRecord_1._member0[input_chunk] * 6u;
            push.modelViewProjection = transpose(mat4(uTerrainChunks_1._member0[at], uTerrainChunks_1._member0[at + 1u], uTerrainChunks_1._member0[at + 2u], uTerrainChunks_1._member0[at + 3u]));
            uint _370 = at + 4u;
            push.normalKey0.x = uTerrainChunks_1._member0[_370].x;
            push.normalKey0.y = uTerrainChunks_1._member0[_370].y;
            push.normalKey0.z = uTerrainChunks_1._member0[_370].z;
            uint _385 = at + 5u;
            push.normalKey1.x = uTerrainChunks_1._member0[_385].x;
            push.normalKey1.y = uTerrainChunks_1._member0[_385].y;
            push.normalKey1.z = uTerrainChunks_1._member0[_385].z;
            vec3 localPosition_1 = input_position + ((input_previousPosition - input_position) * push.markerExposure.z);
            vec3 localNormal = input_normal + ((input_previousNormal - input_normal) * push.markerExposure.z);
            _1506 = vec3(0.0);
            if (_422)
            {
                vec3 _425 = normalize(-localPosition_1);
                vec3 _427 = normalize(localNormal);
                _1506 = (_427 * (2.0 * dot(_425, _427))) - _425;
            }
            _1504 = 1.0;
            float terrain;
            if (abs(push.markerExposure.x) > 0.5)
            {
                terrain = push.normalKey0.w;
            }
            else
            {
                terrain = 0.0;
            }
            bool _453 = terrain > 0.5;
            float fogDensity;
            vec3 localPosition;
            vec2 diffuseUv;
            if (_453)
            {
                vec3 target = (input_position + push.normalKey1.xyz) + input_normal;
                float _477 = clamp(((max(abs(target.x), max(abs(target.y), abs(target.z))) * push.normalKey0.x) - push.normalKey0.y) * push.normalKey0.z, 0.0, 1.0);
                float _1368;
                {
                    bool _1369;
                    if (input_colorBgra.x > 0.999000012874603271484375)
                    {
                        _1369 = input_colorBgra.y > 0.999000012874603271484375;
                    }
                    else
                    {
                        _1369 = false;
                    }
                    if (_1369)
                    {
                        _1369 = input_colorBgra.z > 0.999000012874603271484375;
                    }
                    else
                    {
                        _1369 = false;
                    }
                    if (_1369)
                    {
                        float _1390 = input_colorBgra.w * 3.0;
                        float _1370;
                        if (_1390 < 0.5)
                        {
                            _1370 = 0.0;
                        }
                        else
                        {
                            if (_1390 < 1.5)
                            {
                                _1370 = _477;
                            }
                            else
                            {
                                if (_1390 < 2.5)
                                {
                                    _1370 = 1.0 - _477;
                                }
                                else
                                {
                                    _1370 = 1.0;
                                }
                            }
                        }
                        _1368 = _1370;
                    }
                    else
                    {
                        _1368 = input_colorBgra.z + ((input_colorBgra.y - input_colorBgra.x) * _477);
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
                        fogDensity = 1.0 - _477;
                    }
                    else
                    {
                        fogDensity = _477;
                    }
                    fogDensity = _1368 * fogDensity;
                }
                _1504 = fogDensity;
                localPosition = input_position + (input_normal * _477);
                diffuseUv = input_diffuseUv + (input_lightmapUv * _477);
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
            bool _620 = fogDensity > 0.0;
            float facing;
            if (_620)
            {
                facing = clamp(exp((-fogDensity) * max(clip.w, 0.0)), 0.0, 1.0);
            }
            else
            {
                facing = 1.0;
            }
            _1505 = facing;
            if (_620)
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
                _1505 = clamp(push.normalKey1.w - (fogDensity * clip.w), 0.0, 1.0);
            }
            float _1413;
            if (_677)
            {
                _1413 = -clip.y;
            }
            else
            {
                _1413 = clip.y;
            }
            vec4 _1547 = clip;
            _1547.y = _1413;
            _1547.z = (_1547.w - _1547.z) * 0.5;
            clip = _1547;
            _1499 = _1547;
            _1500 = diffuseUv;
            _1501 = input_lightmapUv;
            vec4 _26;
            if (_453)
            {
                _26 = vec4(1.0);
            }
            else
            {
                _26 = input_colorBgra.zyxw;
            }
            _1502 = _26;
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
                float _748 = length(localNormal);
                if (_748 > 0.0)
                {
                    facing = dot(localNormal / vec3(_748), push.normalKey0.xyz);
                }
                else
                {
                    facing = 0.0;
                }
                vec4 _770 = _1502;
                vec3 _775 = _770.xyz * clamp(vec3(cSunAmbientRed, cSunAmbientGreen, cSunAmbientBlue) + (vec3(cSunRed, cSunGreen, cSunBlue) * max(facing, 0.0)), vec3(0.0), vec3(1.0));
                vec4 _1552 = _770;
                _1552.x = _775.x;
                _1552.y = _775.y;
                _1552.z = _775.z;
                _1502 = _1552;
            }
            vec3 thirdRow;
            if (abs(push.markerExposure.x) < 0.5)
            {
                vec3 _796 = cross(push.normalKey0.xyz, push.normalKey1.xyz);
                if (dot(push.normalKey2.xyz, push.normalKey2.xyz) > 2.0)
                {
                    facing = -1.0;
                }
                else
                {
                    facing = 1.0;
                }
                float _805 = length(_796);
                if (_805 > 0.0)
                {
                    localPosition = _796 * ((facing * length(push.normalKey0.xyz)) / _805);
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
            gl_Position = _1499;
            entryPointParam_vertexMain_diffuseUv = _1500;
            entryPointParam_vertexMain_lightmapUv = _1501;
            entryPointParam_vertexMain_color = _1502;
            entryPointParam_vertexMain_normal = vec3(dot(push.normalKey0.xyz, localNormal), dot(push.normalKey1.xyz, localNormal), dot(thirdRow, localNormal));
            entryPointParam_vertexMain_fade = _1504;
            entryPointParam_vertexMain_fog = _1505;
            entryPointParam_vertexMain_reflection = _1506;
            entryPointParam_vertexMain_pushIndex = _1507;
        }
    }
}

