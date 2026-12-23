#version 430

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

layout(binding = 0) uniform sampler2D _1578;
layout(binding = 1) uniform sampler2D _1580;
layout(binding = 2) uniform samplerCube _1582;

#ifdef GL_ARB_shader_draw_parameters
#define SPIRV_Cross_BaseInstance gl_BaseInstanceARB
#else
uniform int SPIRV_Cross_BaseInstance;
#endif
layout(location = 7) flat in uint input_pushIndex;
layout(location = 0) in vec2 input_diffuseUv;
layout(location = 1) in vec2 input_lightmapUv;
layout(location = 2) in vec4 input_color;
layout(location = 4) in float input_fade;
layout(location = 6) in vec3 input_reflection;
layout(location = 5) in float input_fog;
layout(location = 0) out vec4 entryPointParam_fragmentMain;
layout(location = 3) in vec3 input_normal;
MeshPush push;

void main()
{
    {
        uint _900 = input_pushIndex * 128u;
        MeshPush _1037 = MeshPush(mat4(vec4(pushBlocks._member0[_900 / 4u], pushBlocks._member0[(_900 + 16u) / 4u], pushBlocks._member0[(_900 + 32u) / 4u], pushBlocks._member0[(_900 + 48u) / 4u]), vec4(pushBlocks._member0[(_900 + 4u) / 4u], pushBlocks._member0[(_900 + 20u) / 4u], pushBlocks._member0[(_900 + 36u) / 4u], pushBlocks._member0[(_900 + 52u) / 4u]), vec4(pushBlocks._member0[(_900 + 8u) / 4u], pushBlocks._member0[(_900 + 24u) / 4u], pushBlocks._member0[(_900 + 40u) / 4u], pushBlocks._member0[(_900 + 56u) / 4u]), vec4(pushBlocks._member0[(_900 + 12u) / 4u], pushBlocks._member0[(_900 + 28u) / 4u], pushBlocks._member0[(_900 + 44u) / 4u], pushBlocks._member0[(_900 + 60u) / 4u])), vec4(pushBlocks._member0[(_900 + 64u) / 4u], pushBlocks._member0[(_900 + 68u) / 4u], pushBlocks._member0[(_900 + 72u) / 4u], pushBlocks._member0[(_900 + 76u) / 4u]), vec4(pushBlocks._member0[(_900 + 80u) / 4u], pushBlocks._member0[(_900 + 84u) / 4u], pushBlocks._member0[(_900 + 88u) / 4u], pushBlocks._member0[(_900 + 92u) / 4u]), vec4(pushBlocks._member0[(_900 + 96u) / 4u], pushBlocks._member0[(_900 + 100u) / 4u], pushBlocks._member0[(_900 + 104u) / 4u], pushBlocks._member0[(_900 + 108u) / 4u]), vec4(pushBlocks._member0[(_900 + 112u) / 4u], pushBlocks._member0[(_900 + 116u) / 4u], pushBlocks._member0[(_900 + 120u) / 4u], pushBlocks._member0[(_900 + 124u) / 4u]));
        push = _1037;
        vec4 sampled = texture(_1578, input_diffuseUv);
        bool translucent = push.markerExposure.x < 0.0;
        bool _857;
        if (!translucent)
        {
            _857 = sampled.w < cAlphaReference;
        }
        else
        {
            _857 = false;
        }
        if (_857)
        {
            discard;
        }
        vec4 sampled_1 = texture(_1580, input_lightmapUv);
        vec3 _1078 = sampled_1.xyz;
        vec3 _1439;
        if (_1089)
        {
            _1439 = mix((pow(max(_1078, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1078 * 12.9200000762939453125, step(_1078, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1439 = _1078;
        }
        if (abs(push.normalKey0.w) > 0.5)
        {
            _857 = true;
        }
        else
        {
            _857 = push.markerExposure.x < 0.5;
        }
        vec3 modelTint;
        if (_857)
        {
            modelTint = vec3(1.0);
        }
        else
        {
            modelTint = push.normalKey1.xyz;
        }
        bool _1141 = abs(push.markerExposure.x) > 0.5;
        if (_1141)
        {
            _857 = _1144;
        }
        else
        {
            _857 = false;
        }
        float lightmapGain;
        if (_857)
        {
            lightmapGain = push.markerExposure.y;
        }
        else
        {
            lightmapGain = 1.0;
        }
        vec3 _1157 = sampled.xyz;
        vec3 _1457;
        if (_1089)
        {
            _1457 = mix((pow(max(_1157, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1157 * 12.9200000762939453125, step(_1157, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1457 = _1157;
        }
        vec3 base_1 = ((((_1457 * _1439) * lightmapGain) * input_color.xyz) * input_fade) * modelTint;
        vec3 base;
        if (_422)
        {
            vec4 sampled_2 = texture(_1582, normalize(input_reflection).xzy);
            vec3 _1187 = sampled_2.xyz;
            vec3 _1475;
            if (_1089)
            {
                _1475 = mix((pow(max(_1187, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1187 * 12.9200000762939453125, step(_1187, vec3(0.003130800090730190277099609375)));
            }
            else
            {
                _1475 = _1187;
            }
            base = base_1 + _1475;
        }
        else
        {
            base = base_1;
        }
        float alpha;
        if (translucent)
        {
            alpha = sampled.w * input_color.w;
        }
        else
        {
            if (push.markerExposure.x > 1.5)
            {
                lightmapGain = 0.0;
            }
            else
            {
                lightmapGain = push.markerExposure.x;
            }
            alpha = lightmapGain;
        }
        if (_1141)
        {
            float fogShare;
            if (push.normalKey0.w < (-0.5))
            {
                fogShare = input_color.x;
            }
            else
            {
                fogShare = 1.0;
            }
            vec3 _1231 = mix(push.normalKey2.xyz * fogShare, base, vec3(input_fog));
            if (_1232)
            {
                vec3 _1234 = max(_1231, vec3(0.0));
                entryPointParam_fragmentMain = vec4(mix(pow(max((_1234 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1234 * vec3(0.077399380505084991455078125), step(_1234, vec3(0.040449999272823333740234375))) * push.markerExposure.y, alpha);
            }
            else
            {
                entryPointParam_fragmentMain = vec4(_1231, alpha);
            }
        }
        else
        {
            if (_1232)
            {
                vec3 _1270 = max(base, vec3(0.0));
                base = mix(pow(max((_1270 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1270 * vec3(0.077399380505084991455078125), step(_1270, vec3(0.040449999272823333740234375)));
            }
            vec3 _1278 = normalize(push.normalKey2.xyz);
            vec3 _1286 = normalize(input_normal);
            vec3 keyColour = vec3(push.normalKey0.w, push.normalKey1.w, push.normalKey2.w);
            vec3 ambientColour = vec3(push.markerExposure.w, push.markerExposure.w, push.markerExposure.w);
            vec3 _1306 = mix(vec3(0.039999999105930328369140625), base, vec3(0.3499999940395355224609375));
            float _1312 = max(dot(_1286, _1278), 0.0);
            float _1338 = pow(1.0 - clamp(abs(dot(_1286, vec3(0.0, 0.0, -1.0))), 0.0, 1.0), 4.0);
            vec3 _1358 = _1306 * keyColour;
            entryPointParam_fragmentMain = vec4((((((base * 0.64999997615814208984375) * ((ambientColour + (keyColour * _1312)) + ((keyColour * 0.25) * max(dot(_1286, normalize(vec3(0.550000011920928955078125, -0.20000000298023223876953125, -0.550000011920928955078125))), 0.0)))) + ((min(ambientColour, vec3(0.3499999940395355224609375)) * mix(0.550000011920928955078125, 1.0, clamp(0.5 + (0.5 * reflect(vec3(-0.0, -0.0, 1.0), _1286).y), 0.0, 1.0))) * (max(_1306, vec3(0.039999999105930328369140625)) + vec3(0.07500000298023223876953125 * _1338)))) + ((_1358 * (pow(max(dot(_1286, normalize(_1278 + vec3(0.0, 0.0, -1.0))), 0.0), 132.5139312744140625) * 5.620557308197021484375)) * _1312)) + (((_1358 * _1338) * 0.3499999940395355224609375) * 0.60000002384185791015625)) * push.markerExposure.y, alpha);
        }
    }
}

