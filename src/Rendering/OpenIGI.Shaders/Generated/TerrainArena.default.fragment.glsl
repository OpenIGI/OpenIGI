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

layout(binding = 0) uniform sampler2D _2181;
layout(binding = 1) uniform sampler2D _2183;
layout(binding = 3) uniform samplerCube _2185;
layout(binding = 2) uniform sampler2D _2187;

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
        uint _963 = input_pushIndex * 128u;
        MeshPush _1100 = MeshPush(mat4(vec4(pushBlocks._member0[_963 / 4u], pushBlocks._member0[(_963 + 16u) / 4u], pushBlocks._member0[(_963 + 32u) / 4u], pushBlocks._member0[(_963 + 48u) / 4u]), vec4(pushBlocks._member0[(_963 + 4u) / 4u], pushBlocks._member0[(_963 + 20u) / 4u], pushBlocks._member0[(_963 + 36u) / 4u], pushBlocks._member0[(_963 + 52u) / 4u]), vec4(pushBlocks._member0[(_963 + 8u) / 4u], pushBlocks._member0[(_963 + 24u) / 4u], pushBlocks._member0[(_963 + 40u) / 4u], pushBlocks._member0[(_963 + 56u) / 4u]), vec4(pushBlocks._member0[(_963 + 12u) / 4u], pushBlocks._member0[(_963 + 28u) / 4u], pushBlocks._member0[(_963 + 44u) / 4u], pushBlocks._member0[(_963 + 60u) / 4u])), vec4(pushBlocks._member0[(_963 + 64u) / 4u], pushBlocks._member0[(_963 + 68u) / 4u], pushBlocks._member0[(_963 + 72u) / 4u], pushBlocks._member0[(_963 + 76u) / 4u]), vec4(pushBlocks._member0[(_963 + 80u) / 4u], pushBlocks._member0[(_963 + 84u) / 4u], pushBlocks._member0[(_963 + 88u) / 4u], pushBlocks._member0[(_963 + 92u) / 4u]), vec4(pushBlocks._member0[(_963 + 96u) / 4u], pushBlocks._member0[(_963 + 100u) / 4u], pushBlocks._member0[(_963 + 104u) / 4u], pushBlocks._member0[(_963 + 108u) / 4u]), vec4(pushBlocks._member0[(_963 + 112u) / 4u], pushBlocks._member0[(_963 + 116u) / 4u], pushBlocks._member0[(_963 + 120u) / 4u], pushBlocks._member0[(_963 + 124u) / 4u]));
        push = _1100;
        vec4 sampled = texture(_2181, input_diffuseUv);
        bool translucent = push.markerExposure.x < 0.0;
        bool _906;
        if (!translucent)
        {
            _906 = sampled.w < cAlphaReference;
        }
        else
        {
            _906 = false;
        }
        if (_906)
        {
            discard;
        }
        vec4 sampled_1 = texture(_2183, input_lightmapUv);
        vec3 _1141 = sampled_1.xyz;
        vec3 _1871;
        if (_1152)
        {
            _1871 = mix((pow(max(_1141, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1141 * 12.9200000762939453125, step(_1141, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1871 = _1141;
        }
        if (abs(push.normalKey0.w) > 0.5)
        {
            _906 = true;
        }
        else
        {
            _906 = push.markerExposure.x < 0.5;
        }
        vec3 modelTint;
        if (_906)
        {
            modelTint = vec3(1.0);
        }
        else
        {
            modelTint = push.normalKey1.xyz;
        }
        bool _1203 = abs(push.markerExposure.x) > 0.5;
        if (_1203)
        {
            _906 = _1206;
        }
        else
        {
            _906 = false;
        }
        float lightmapGain;
        if (_906)
        {
            lightmapGain = push.markerExposure.y;
        }
        else
        {
            lightmapGain = 1.0;
        }
        vec3 _1219 = sampled.xyz;
        vec3 _1889;
        if (_1152)
        {
            _1889 = mix((pow(max(_1219, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1219 * 12.9200000762939453125, step(_1219, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1889 = _1219;
        }
        vec3 base_1 = ((((_1889 * _1871) * lightmapGain) * input_color.xyz) * input_fade) * modelTint;
        if (_424)
        {
            bool _1907;
            if (push.markerExposure.x == 0.25)
            {
                _1907 = true;
            }
            else
            {
                _1907 = push.markerExposure.x == 0.375;
            }
            _906 = !_1907;
        }
        else
        {
            _906 = false;
        }
        vec3 base;
        if (_906)
        {
            vec4 sampled_2 = texture(_2185, normalize(input_reflection).xzy);
            vec3 _1257 = sampled_2.xyz;
            vec3 _1916;
            if (_1152)
            {
                _1916 = mix((pow(max(_1257, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1257 * 12.9200000762939453125, step(_1257, vec3(0.003130800090730190277099609375)));
            }
            else
            {
                _1916 = _1257;
            }
            base = base_1 + _1916;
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
                _906 = true;
            }
            else
            {
                _906 = push.markerExposure.x < 0.5;
            }
            if (_906)
            {
                lightmapGain = 0.0;
            }
            else
            {
                lightmapGain = push.markerExposure.x;
            }
            alpha = lightmapGain;
        }
        float specularWeight;
        if (_1203)
        {
            if (push.normalKey0.w < (-0.5))
            {
                specularWeight = input_color.x;
            }
            else
            {
                specularWeight = 1.0;
            }
            vec3 _1308 = mix(push.normalKey2.xyz * specularWeight, base, vec3(input_fog));
            if (_1309)
            {
                vec3 _1311 = max(_1308, vec3(0.0));
                entryPointParam_fragmentMain = vec4(mix(pow(max((_1311 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1311 * vec3(0.077399380505084991455078125), step(_1311, vec3(0.040449999272823333740234375))) * push.markerExposure.y, alpha);
            }
            else
            {
                entryPointParam_fragmentMain = vec4(_1308, alpha);
            }
        }
        else
        {
            if (_1309)
            {
                vec3 _1347 = max(base, vec3(0.0));
                base = mix(pow(max((_1347 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1347 * vec3(0.077399380505084991455078125), step(_1347, vec3(0.040449999272823333740234375)));
            }
            vec3 _1355 = normalize(push.normalKey2.xyz);
            vec3 _1356 = normalize(vec3(0.550000011920928955078125, -0.20000000298023223876953125, -0.550000011920928955078125));
            vec2 _2150 = input_diffuseUv;
            vec3 _2152 = input_normal;
            vec3 _2154 = input_reflection;
            float roughness;
            float metallic;
            vec3 _1959;
            {
                roughness = 0.449999988079071044921875;
                metallic = 0.3499999940395355224609375;
                bool _2051;
                if (push.markerExposure.x == 0.25)
                {
                    _2051 = true;
                }
                else
                {
                    _2051 = push.markerExposure.x == 0.375;
                }
                if (!_2051)
                {
                    _1959 = normalize(_2152);
                }
                else
                {
                    vec4 _1981 = texture(_2187, _2150);
                    roughness = clamp(_1981.z, 0.119999997317790985107421875, 1.0);
                    metallic = _1981.w;
                    vec3 _2062 = dFdx(_2154);
                    vec3 _2065 = dFdy(_2154);
                    vec3 _1960;
                    if (dot(_2152, _2152) > 1.000000016862383526387164645044e-16)
                    {
                        _1960 = _2152;
                    }
                    else
                    {
                        _1960 = cross(_2062, _2065);
                    }
                    vec3 _1998 = _1960;
                    vec3 _2004 = _1998 * inversesqrt(max(dot(_1998, _1998), 1.0000000031710768509710513471353e-30));
                    if (dot(_2004, _2154) > 0.0)
                    {
                        _1960 = -_2004;
                    }
                    else
                    {
                        _1960 = _2004;
                    }
                    vec2 _2098 = dFdx(_2150);
                    vec2 _2101 = dFdy(_2150);
                    vec3 _2071 = cross(dFdy(_2154), _1960);
                    vec3 _2072 = cross(_1960, dFdx(_2154));
                    vec3 _2077 = (_2071 * _2098.x) + (_2072 * _2101.x);
                    vec3 _2082 = (_2071 * _2098.y) + (_2072 * _2101.y);
                    float _2087 = inversesqrt(max(max(dot(_2077, _2077), dot(_2082, _2082)), 9.9999999392252902907785028219223e-09));
                    vec3 _2088 = _2077 * _2087;
                    vec3 _2089 = _2082 * _2087;
                    float _2015 = dot(_2088, _2088);
                    float _2018 = dot(_2089, _2089);
                    vec2 _2025 = inversesqrt(max(vec2(_2015, _2018), vec2(max(1.000000016862383526387164645044e-16, max(_2015, _2018) * 9.9999999747524270787835121154785e-07))));
                    vec2 _2029 = (_1981.xy * 2.0) - vec2(1.0);
                    _1959 = normalize(((_1960 * sqrt(max(1.0 - dot(_2029, _2029), 9.9999997473787516355514526367188e-05))) + (_2088 * (_2029.x * _2025.x))) + (_2089 * (_2029.y * _2025.y)));
                }
            }
            vec3 keyColour = vec3(push.normalKey0.w, push.normalKey1.w, push.normalKey2.w);
            vec3 ambientColour = vec3(push.markerExposure.w, push.markerExposure.w, push.markerExposure.w);
            bool _2102;
            if (push.markerExposure.x == 0.25)
            {
                _2102 = true;
            }
            else
            {
                _2102 = push.markerExposure.x == 0.375;
            }
            if (_2102)
            {
                vec3 keyColour_1 = keyColour * (3.2000000476837158203125 / (3.2000000476837158203125 + max(push.normalKey0.w, max(push.normalKey1.w, push.normalKey2.w))));
                vec3 _1576 = normalize(-input_reflection);
                float _1578 = max(dot(_1959, _1576), 0.001000000047497451305389404296875);
                float _1581 = clamp(dot(_1959, _1355), 0.0, 1.0);
                vec3 h = _1355 + _1576;
                vec3 h_1 = h * inversesqrt(max(dot(h, h), 9.9999999392252902907785028219223e-09));
                float _1588 = clamp(dot(_1959, h_1), 0.0, 1.0);
                vec3 _1594 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                vec3 f = _1594 + ((vec3(1.0) - _1594) * pow(1.0 - clamp(dot(_1576, h_1), 0.0, 1.0), 5.0));
                float a = roughness * roughness;
                float a2 = a * a;
                float d = 1.0 + ((_1588 * _1588) * (a2 - 1.0));
                float _1613 = 1.0 - a2;
                vec3 diffuseTerm = base * (1.0 - metallic);
                if (push.markerExposure.x == 0.375)
                {
                    specularWeight = mix(0.07999999821186065673828125, 1.0, metallic);
                }
                else
                {
                    specularWeight = 1.0;
                }
                float _1653 = 1.39999997615814208984375 * a;
                vec3 fill = (ambientColour / (vec3(1.0) + ambientColour)) + (keyColour_1 * 0.319999992847442626953125);
                vec3 lit = (((keyColour_1 * _1581) * (((vec3(1.0) - f) * diffuseTerm) + ((f * specularWeight) * ((a2 * (0.5 / max(9.9999997473787516355514526367188e-05, (_1581 * sqrt(((_1578 * _1578) * _1613) + a2)) + (_1578 * sqrt(((_1581 * _1581) * _1613) + a2))))) / (d * d))))) + (diffuseTerm * (fill * (0.64999997615814208984375 + (0.3499999940395355224609375 * clamp(dot(_1959, _1356), 0.0, 1.0)))))) + (((((_1594 + ((max(vec3(1.0 - roughness), _1594) - _1594) * pow(1.0 - clamp(_1578, 0.0, 1.0), 5.0))) * specularWeight) * fill) * mix(vec3(0.3400000035762786865234375, 0.310000002384185791015625, 0.2800000011920928955078125), vec3(1.17999994754791259765625, 1.36000001430511474609375, 1.62000000476837158203125), vec3(smoothstep((-0.070000000298023223876953125) - _1653, 0.070000000298023223876953125 + _1653, reflect(-_1576, _1959).y)))) * (1.0 - (0.449999988079071044921875 * a)));
                entryPointParam_fragmentMain = vec4((lit * (1.0 / (1.0 + (0.449999988079071044921875 * max(lit.x, max(lit.y, lit.z)))))) * push.markerExposure.y, alpha);
            }
            else
            {
                vec3 _1722 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                float _1725 = max(dot(_1959, _1355), 0.0);
                float _1741 = exp2(1.0 + (11.0 * (1.0 - roughness)));
                float _1754 = pow(1.0 - clamp(abs(dot(_1959, vec3(0.0, 0.0, -1.0))), 0.0, 1.0), 4.0);
                vec3 _1775 = _1722 * keyColour;
                entryPointParam_fragmentMain = vec4((((((base * (1.0 - metallic)) * ((ambientColour + (keyColour * _1725)) + ((keyColour * 0.25) * max(dot(_1959, _1356), 0.0)))) + ((min(ambientColour, vec3(0.3499999940395355224609375)) * mix(0.550000011920928955078125, 1.0, clamp(0.5 + (0.5 * reflect(vec3(-0.0, -0.0, 1.0), _1959).y), 0.0, 1.0))) * (max(_1722, vec3(0.039999999105930328369140625)) + vec3(0.07500000298023223876953125 * _1754)))) + ((_1775 * ((pow(max(dot(_1959, normalize(_1355 + vec3(0.0, 0.0, -1.0))), 0.0), _1741) * (_1741 + 8.0)) * 0.039999999105930328369140625)) * _1725)) + (((_1775 * _1754) * 0.3499999940395355224609375) * (0.25 + metallic))) * push.markerExposure.y, alpha);
            }
        }
    }
}

