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
const bool _424 = (cReflective != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _727 = (cClipYDown != 0);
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
const bool _1152 = (cSamplerDecodes != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_12
#define SPIRV_CROSS_CONSTANT_ID_12 0
#endif
const int cLinearScene = SPIRV_CROSS_CONSTANT_ID_12;
const bool _1206 = (cLinearScene == 0);
const bool _1309 = (cLinearScene != 0);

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
        uint _94 = uint((gl_InstanceID + SPIRV_Cross_BaseInstance)) * 128u;
        MeshPush _271 = MeshPush(mat4(vec4(pushBlocks._member0[_94 / 4u], pushBlocks._member0[(_94 + 16u) / 4u], pushBlocks._member0[(_94 + 32u) / 4u], pushBlocks._member0[(_94 + 48u) / 4u]), vec4(pushBlocks._member0[(_94 + 4u) / 4u], pushBlocks._member0[(_94 + 20u) / 4u], pushBlocks._member0[(_94 + 36u) / 4u], pushBlocks._member0[(_94 + 52u) / 4u]), vec4(pushBlocks._member0[(_94 + 8u) / 4u], pushBlocks._member0[(_94 + 24u) / 4u], pushBlocks._member0[(_94 + 40u) / 4u], pushBlocks._member0[(_94 + 56u) / 4u]), vec4(pushBlocks._member0[(_94 + 12u) / 4u], pushBlocks._member0[(_94 + 28u) / 4u], pushBlocks._member0[(_94 + 44u) / 4u], pushBlocks._member0[(_94 + 60u) / 4u])), vec4(pushBlocks._member0[(_94 + 64u) / 4u], pushBlocks._member0[(_94 + 68u) / 4u], pushBlocks._member0[(_94 + 72u) / 4u], pushBlocks._member0[(_94 + 76u) / 4u]), vec4(pushBlocks._member0[(_94 + 80u) / 4u], pushBlocks._member0[(_94 + 84u) / 4u], pushBlocks._member0[(_94 + 88u) / 4u], pushBlocks._member0[(_94 + 92u) / 4u]), vec4(pushBlocks._member0[(_94 + 96u) / 4u], pushBlocks._member0[(_94 + 100u) / 4u], pushBlocks._member0[(_94 + 104u) / 4u], pushBlocks._member0[(_94 + 108u) / 4u]), vec4(pushBlocks._member0[(_94 + 112u) / 4u], pushBlocks._member0[(_94 + 116u) / 4u], pushBlocks._member0[(_94 + 120u) / 4u], pushBlocks._member0[(_94 + 124u) / 4u]));
        push = _271;
        uint _2119 = uint((gl_InstanceID + SPIRV_Cross_BaseInstance));
        vec4 _2111;
        vec2 _2112;
        vec2 _2113;
        vec4 _2114;
        float _2116;
        float _2117;
        vec3 _2118;
        if (uTerrainChunkRecord_1._member0[input_chunk] == 4294967295u)
        {
            _2112 = vec2(0.0);
            _2113 = vec2(0.0);
            _2114 = vec4(0.0);
            _2116 = 0.0;
            _2117 = 0.0;
            _2118 = vec3(0.0);
            _2111 = vec4(2.0, 2.0, 2.0, 1.0);
            uint _307 = uint((gl_InstanceID + SPIRV_Cross_BaseInstance));
            _2119 = _307;
            gl_Position = vec4(2.0, 2.0, 2.0, 1.0);
            entryPointParam_vertexMain_diffuseUv = vec2(0.0);
            entryPointParam_vertexMain_lightmapUv = vec2(0.0);
            entryPointParam_vertexMain_color = vec4(0.0);
            entryPointParam_vertexMain_normal = vec3(0.0);
            entryPointParam_vertexMain_fade = 0.0;
            entryPointParam_vertexMain_fog = 0.0;
            entryPointParam_vertexMain_reflection = vec3(0.0);
            entryPointParam_vertexMain_pushIndex = _307;
        }
        else
        {
            uint at = uTerrainChunkRecord_1._member0[input_chunk] * 6u;
            push.modelViewProjection = transpose(mat4(uTerrainChunks_1._member0[at], uTerrainChunks_1._member0[at + 1u], uTerrainChunks_1._member0[at + 2u], uTerrainChunks_1._member0[at + 3u]));
            uint _372 = at + 4u;
            push.normalKey0.x = uTerrainChunks_1._member0[_372].x;
            push.normalKey0.y = uTerrainChunks_1._member0[_372].y;
            push.normalKey0.z = uTerrainChunks_1._member0[_372].z;
            uint _387 = at + 5u;
            push.normalKey1.x = uTerrainChunks_1._member0[_387].x;
            push.normalKey1.y = uTerrainChunks_1._member0[_387].y;
            push.normalKey1.z = uTerrainChunks_1._member0[_387].z;
            vec3 localPosition_1 = input_position + ((input_previousPosition - input_position) * push.markerExposure.z);
            vec3 localNormal = input_normal + ((input_previousNormal - input_normal) * push.markerExposure.z);
            _2118 = vec3(0.0);
            if (_424)
            {
                vec3 _427 = normalize(-localPosition_1);
                vec3 _429 = normalize(localNormal);
                _2118 = (_429 * (2.0 * dot(_427, _429))) - _427;
            }
            _2116 = 1.0;
            float terrain;
            if (abs(push.markerExposure.x) > 0.5)
            {
                terrain = push.normalKey0.w;
            }
            else
            {
                terrain = 0.0;
            }
            bool _455 = terrain > 0.5;
            float fogDensity;
            vec3 localPosition;
            vec2 diffuseUv;
            if (_455)
            {
                vec3 target = (input_position + push.normalKey1.xyz) + input_normal;
                float _479 = clamp(((max(abs(target.x), max(abs(target.y), abs(target.z))) * push.normalKey0.x) - push.normalKey0.y) * push.normalKey0.z, 0.0, 1.0);
                float _1809;
                {
                    bool _1810;
                    if (input_colorBgra.x > 0.999000012874603271484375)
                    {
                        _1810 = input_colorBgra.y > 0.999000012874603271484375;
                    }
                    else
                    {
                        _1810 = false;
                    }
                    if (_1810)
                    {
                        _1810 = input_colorBgra.z > 0.999000012874603271484375;
                    }
                    else
                    {
                        _1810 = false;
                    }
                    if (_1810)
                    {
                        float _1831 = input_colorBgra.w * 3.0;
                        float _1811;
                        if (_1831 < 0.5)
                        {
                            _1811 = 0.0;
                        }
                        else
                        {
                            if (_1831 < 1.5)
                            {
                                _1811 = _479;
                            }
                            else
                            {
                                if (_1831 < 2.5)
                                {
                                    _1811 = 1.0 - _479;
                                }
                                else
                                {
                                    _1811 = 1.0;
                                }
                            }
                        }
                        _1809 = _1811;
                    }
                    else
                    {
                        _1809 = input_colorBgra.z + ((input_colorBgra.y - input_colorBgra.x) * _479);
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
                        fogDensity = 1.0 - _479;
                    }
                    else
                    {
                        fogDensity = _479;
                    }
                    fogDensity = _1809 * fogDensity;
                }
                _2116 = fogDensity;
                localPosition = input_position + (input_normal * _479);
                diffuseUv = input_diffuseUv + (input_lightmapUv * _479);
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
            bool _622 = fogDensity > 0.0;
            float facing;
            if (_622)
            {
                facing = clamp(exp((-fogDensity) * max(clip.w, 0.0)), 0.0, 1.0);
            }
            else
            {
                facing = 1.0;
            }
            _2117 = facing;
            if (_622)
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
                _2117 = clamp(push.normalKey1.w - (fogDensity * clip.w), 0.0, 1.0);
            }
            bool _1854;
            if (push.markerExposure.x == 0.25)
            {
                _1854 = true;
            }
            else
            {
                _1854 = push.markerExposure.x == 0.375;
            }
            if (_1854)
            {
                _2118 = vec3((clip.xy * length(push.normalKey0.xyz)) / max(vec2(length(push.modelViewProjection[0].xyz), length(push.modelViewProjection[1].xyz)), vec2(9.9999999392252902907785028219223e-09)), clip.w);
            }
            float _1863;
            if (_727)
            {
                _1863 = -clip.y;
            }
            else
            {
                _1863 = clip.y;
            }
            vec4 _2170 = clip;
            _2170.y = _1863;
            _2170.z = (_2170.w - _2170.z) * 0.5;
            clip = _2170;
            _2111 = _2170;
            _2112 = diffuseUv;
            _2113 = input_lightmapUv;
            vec4 _26;
            if (_455)
            {
                _26 = vec4(1.0);
            }
            else
            {
                _26 = input_colorBgra.zyxw;
            }
            _2114 = _26;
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
                float _797 = length(localNormal);
                if (_797 > 0.0)
                {
                    facing = dot(localNormal / vec3(_797), push.normalKey0.xyz);
                }
                else
                {
                    facing = 0.0;
                }
                vec4 _819 = _2114;
                vec3 _824 = _819.xyz * clamp(vec3(cSunAmbientRed, cSunAmbientGreen, cSunAmbientBlue) + (vec3(cSunRed, cSunGreen, cSunBlue) * max(facing, 0.0)), vec3(0.0), vec3(1.0));
                vec4 _2175 = _819;
                _2175.x = _824.x;
                _2175.y = _824.y;
                _2175.z = _824.z;
                _2114 = _2175;
            }
            vec3 thirdRow;
            if (abs(push.markerExposure.x) < 0.5)
            {
                vec3 _845 = cross(push.normalKey0.xyz, push.normalKey1.xyz);
                if (dot(push.normalKey2.xyz, push.normalKey2.xyz) > 2.0)
                {
                    facing = -1.0;
                }
                else
                {
                    facing = 1.0;
                }
                float _854 = length(_845);
                if (_854 > 0.0)
                {
                    localPosition = _845 * ((facing * length(push.normalKey0.xyz)) / _854);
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
            gl_Position = _2111;
            entryPointParam_vertexMain_diffuseUv = _2112;
            entryPointParam_vertexMain_lightmapUv = _2113;
            entryPointParam_vertexMain_color = _2114;
            entryPointParam_vertexMain_normal = vec3(dot(push.normalKey0.xyz, localNormal), dot(push.normalKey1.xyz, localNormal), dot(thirdRow, localNormal));
            entryPointParam_vertexMain_fade = _2116;
            entryPointParam_vertexMain_fog = _2117;
            entryPointParam_vertexMain_reflection = _2118;
            entryPointParam_vertexMain_pushIndex = _2119;
        }
    }
}

