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
const bool _1170 = (cSamplerDecodes != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_12
#define SPIRV_CROSS_CONSTANT_ID_12 0
#endif
const int cLinearScene = SPIRV_CROSS_CONSTANT_ID_12;
const bool _1224 = (cLinearScene == 0);
const bool _1327 = (cLinearScene != 0);

layout(binding = 2, std430) restrict readonly buffer StructuredBuffer
{
    float _member0[];
} pushBlocks;

layout(binding = 0) uniform sampler2D _2199;
layout(binding = 1) uniform sampler2D _2201;
layout(binding = 3) uniform samplerCube _2203;
layout(binding = 2) uniform sampler2D _2205;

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
        uint _968 = input_pushIndex * 128u;
        MeshPush _1105 = MeshPush(mat4(vec4(pushBlocks._member0[_968 / 4u], pushBlocks._member0[(_968 + 16u) / 4u], pushBlocks._member0[(_968 + 32u) / 4u], pushBlocks._member0[(_968 + 48u) / 4u]), vec4(pushBlocks._member0[(_968 + 4u) / 4u], pushBlocks._member0[(_968 + 20u) / 4u], pushBlocks._member0[(_968 + 36u) / 4u], pushBlocks._member0[(_968 + 52u) / 4u]), vec4(pushBlocks._member0[(_968 + 8u) / 4u], pushBlocks._member0[(_968 + 24u) / 4u], pushBlocks._member0[(_968 + 40u) / 4u], pushBlocks._member0[(_968 + 56u) / 4u]), vec4(pushBlocks._member0[(_968 + 12u) / 4u], pushBlocks._member0[(_968 + 28u) / 4u], pushBlocks._member0[(_968 + 44u) / 4u], pushBlocks._member0[(_968 + 60u) / 4u])), vec4(pushBlocks._member0[(_968 + 64u) / 4u], pushBlocks._member0[(_968 + 68u) / 4u], pushBlocks._member0[(_968 + 72u) / 4u], pushBlocks._member0[(_968 + 76u) / 4u]), vec4(pushBlocks._member0[(_968 + 80u) / 4u], pushBlocks._member0[(_968 + 84u) / 4u], pushBlocks._member0[(_968 + 88u) / 4u], pushBlocks._member0[(_968 + 92u) / 4u]), vec4(pushBlocks._member0[(_968 + 96u) / 4u], pushBlocks._member0[(_968 + 100u) / 4u], pushBlocks._member0[(_968 + 104u) / 4u], pushBlocks._member0[(_968 + 108u) / 4u]), vec4(pushBlocks._member0[(_968 + 112u) / 4u], pushBlocks._member0[(_968 + 116u) / 4u], pushBlocks._member0[(_968 + 120u) / 4u], pushBlocks._member0[(_968 + 124u) / 4u]));
        push = _1105;
        vec4 sampled = texture(_2199, input_diffuseUv);
        bool translucent = push.markerExposure.x < 0.0;
        bool _906;
        if (push.markerExposure.x == (-2.0))
        {
            _906 = sampled.w <= 0.0039215688593685626983642578125;
        }
        else
        {
            _906 = false;
        }
        if (_906)
        {
            discard;
        }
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
        vec4 sampled_1 = texture(_2201, input_lightmapUv);
        vec3 _1159 = sampled_1.xyz;
        vec3 _1889;
        if (_1170)
        {
            _1889 = mix((pow(max(_1159, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1159 * 12.9200000762939453125, step(_1159, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1889 = _1159;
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
        bool _1221 = abs(push.markerExposure.x) > 0.5;
        if (_1221)
        {
            _906 = _1224;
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
        vec3 _1237 = sampled.xyz;
        vec3 _1907;
        if (_1170)
        {
            _1907 = mix((pow(max(_1237, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1237 * 12.9200000762939453125, step(_1237, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1907 = _1237;
        }
        vec3 base_1 = ((((_1907 * _1889) * lightmapGain) * input_color.xyz) * input_fade) * modelTint;
        if (_424)
        {
            bool _1925;
            if (push.markerExposure.x == 0.25)
            {
                _1925 = true;
            }
            else
            {
                _1925 = push.markerExposure.x == 0.375;
            }
            _906 = !_1925;
        }
        else
        {
            _906 = false;
        }
        vec3 base;
        if (_906)
        {
            vec4 sampled_2 = texture(_2203, normalize(input_reflection).xzy);
            vec3 _1275 = sampled_2.xyz;
            vec3 _1934;
            if (_1170)
            {
                _1934 = mix((pow(max(_1275, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1275 * 12.9200000762939453125, step(_1275, vec3(0.003130800090730190277099609375)));
            }
            else
            {
                _1934 = _1275;
            }
            base = base_1 + _1934;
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
        if (_1221)
        {
            if (push.normalKey0.w < (-0.5))
            {
                specularWeight = input_color.x;
            }
            else
            {
                specularWeight = 1.0;
            }
            vec3 _1326 = mix(push.normalKey2.xyz * specularWeight, base, vec3(input_fog));
            if (_1327)
            {
                vec3 _1329 = max(_1326, vec3(0.0));
                entryPointParam_fragmentMain = vec4(mix(pow(max((_1329 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1329 * vec3(0.077399380505084991455078125), step(_1329, vec3(0.040449999272823333740234375))) * push.markerExposure.y, alpha);
            }
            else
            {
                entryPointParam_fragmentMain = vec4(_1326, alpha);
            }
        }
        else
        {
            if (_1327)
            {
                vec3 _1365 = max(base, vec3(0.0));
                base = mix(pow(max((_1365 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1365 * vec3(0.077399380505084991455078125), step(_1365, vec3(0.040449999272823333740234375)));
            }
            vec3 _1373 = normalize(push.normalKey2.xyz);
            vec3 _1374 = normalize(vec3(0.550000011920928955078125, -0.20000000298023223876953125, -0.550000011920928955078125));
            vec2 _2168 = input_diffuseUv;
            vec3 _2170 = input_normal;
            vec3 _2172 = input_reflection;
            float roughness;
            float metallic;
            vec3 _1977;
            {
                roughness = 0.449999988079071044921875;
                metallic = 0.3499999940395355224609375;
                bool _2069;
                if (push.markerExposure.x == 0.25)
                {
                    _2069 = true;
                }
                else
                {
                    _2069 = push.markerExposure.x == 0.375;
                }
                if (!_2069)
                {
                    _1977 = normalize(_2170);
                }
                else
                {
                    vec4 _1999 = texture(_2205, _2168);
                    roughness = clamp(_1999.z, 0.119999997317790985107421875, 1.0);
                    metallic = _1999.w;
                    vec3 _2080 = dFdx(_2172);
                    vec3 _2083 = dFdy(_2172);
                    vec3 _1978;
                    if (dot(_2170, _2170) > 1.000000016862383526387164645044e-16)
                    {
                        _1978 = _2170;
                    }
                    else
                    {
                        _1978 = cross(_2080, _2083);
                    }
                    vec3 _2016 = _1978;
                    vec3 _2022 = _2016 * inversesqrt(max(dot(_2016, _2016), 1.0000000031710768509710513471353e-30));
                    if (dot(_2022, _2172) > 0.0)
                    {
                        _1978 = -_2022;
                    }
                    else
                    {
                        _1978 = _2022;
                    }
                    vec2 _2116 = dFdx(_2168);
                    vec2 _2119 = dFdy(_2168);
                    vec3 _2089 = cross(dFdy(_2172), _1978);
                    vec3 _2090 = cross(_1978, dFdx(_2172));
                    vec3 _2095 = (_2089 * _2116.x) + (_2090 * _2119.x);
                    vec3 _2100 = (_2089 * _2116.y) + (_2090 * _2119.y);
                    float _2105 = inversesqrt(max(max(dot(_2095, _2095), dot(_2100, _2100)), 9.9999999392252902907785028219223e-09));
                    vec3 _2106 = _2095 * _2105;
                    vec3 _2107 = _2100 * _2105;
                    float _2033 = dot(_2106, _2106);
                    float _2036 = dot(_2107, _2107);
                    vec2 _2043 = inversesqrt(max(vec2(_2033, _2036), vec2(max(1.000000016862383526387164645044e-16, max(_2033, _2036) * 9.9999999747524270787835121154785e-07))));
                    vec2 _2047 = (_1999.xy * 2.0) - vec2(1.0);
                    _1977 = normalize(((_1978 * sqrt(max(1.0 - dot(_2047, _2047), 9.9999997473787516355514526367188e-05))) + (_2106 * (_2047.x * _2043.x))) + (_2107 * (_2047.y * _2043.y)));
                }
            }
            vec3 keyColour = vec3(push.normalKey0.w, push.normalKey1.w, push.normalKey2.w);
            vec3 ambientColour = vec3(push.markerExposure.w, push.markerExposure.w, push.markerExposure.w);
            bool _2120;
            if (push.markerExposure.x == 0.25)
            {
                _2120 = true;
            }
            else
            {
                _2120 = push.markerExposure.x == 0.375;
            }
            if (_2120)
            {
                vec3 keyColour_1 = keyColour * (3.2000000476837158203125 / (3.2000000476837158203125 + max(push.normalKey0.w, max(push.normalKey1.w, push.normalKey2.w))));
                vec3 _1594 = normalize(-input_reflection);
                float _1596 = max(dot(_1977, _1594), 0.001000000047497451305389404296875);
                float _1599 = clamp(dot(_1977, _1373), 0.0, 1.0);
                vec3 h = _1373 + _1594;
                vec3 h_1 = h * inversesqrt(max(dot(h, h), 9.9999999392252902907785028219223e-09));
                float _1606 = clamp(dot(_1977, h_1), 0.0, 1.0);
                vec3 _1612 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                vec3 f = _1612 + ((vec3(1.0) - _1612) * pow(1.0 - clamp(dot(_1594, h_1), 0.0, 1.0), 5.0));
                float a = roughness * roughness;
                float a2 = a * a;
                float d = 1.0 + ((_1606 * _1606) * (a2 - 1.0));
                float _1631 = 1.0 - a2;
                vec3 diffuseTerm = base * (1.0 - metallic);
                if (push.markerExposure.x == 0.375)
                {
                    specularWeight = mix(0.07999999821186065673828125, 1.0, metallic);
                }
                else
                {
                    specularWeight = 1.0;
                }
                float _1671 = 1.39999997615814208984375 * a;
                vec3 fill = (ambientColour / (vec3(1.0) + ambientColour)) + (keyColour_1 * 0.319999992847442626953125);
                vec3 lit = (((keyColour_1 * _1599) * (((vec3(1.0) - f) * diffuseTerm) + ((f * specularWeight) * ((a2 * (0.5 / max(9.9999997473787516355514526367188e-05, (_1599 * sqrt(((_1596 * _1596) * _1631) + a2)) + (_1596 * sqrt(((_1599 * _1599) * _1631) + a2))))) / (d * d))))) + (diffuseTerm * (fill * (0.64999997615814208984375 + (0.3499999940395355224609375 * clamp(dot(_1977, _1374), 0.0, 1.0)))))) + (((((_1612 + ((max(vec3(1.0 - roughness), _1612) - _1612) * pow(1.0 - clamp(_1596, 0.0, 1.0), 5.0))) * specularWeight) * fill) * mix(vec3(0.3400000035762786865234375, 0.310000002384185791015625, 0.2800000011920928955078125), vec3(1.17999994754791259765625, 1.36000001430511474609375, 1.62000000476837158203125), vec3(smoothstep((-0.070000000298023223876953125) - _1671, 0.070000000298023223876953125 + _1671, reflect(-_1594, _1977).y)))) * (1.0 - (0.449999988079071044921875 * a)));
                entryPointParam_fragmentMain = vec4((lit * (1.0 / (1.0 + (0.449999988079071044921875 * max(lit.x, max(lit.y, lit.z)))))) * push.markerExposure.y, alpha);
            }
            else
            {
                vec3 _1740 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                float _1743 = max(dot(_1977, _1373), 0.0);
                float _1759 = exp2(1.0 + (11.0 * (1.0 - roughness)));
                float _1772 = pow(1.0 - clamp(abs(dot(_1977, vec3(0.0, 0.0, -1.0))), 0.0, 1.0), 4.0);
                vec3 _1793 = _1740 * keyColour;
                entryPointParam_fragmentMain = vec4((((((base * (1.0 - metallic)) * ((ambientColour + (keyColour * _1743)) + ((keyColour * 0.25) * max(dot(_1977, _1374), 0.0)))) + ((min(ambientColour, vec3(0.3499999940395355224609375)) * mix(0.550000011920928955078125, 1.0, clamp(0.5 + (0.5 * reflect(vec3(-0.0, -0.0, 1.0), _1977).y), 0.0, 1.0))) * (max(_1740, vec3(0.039999999105930328369140625)) + vec3(0.07500000298023223876953125 * _1772)))) + ((_1793 * ((pow(max(dot(_1977, normalize(_1373 + vec3(0.0, 0.0, -1.0))), 0.0), _1759) * (_1759 + 8.0)) * 0.039999999105930328369140625)) * _1743)) + (((_1793 * _1772) * 0.3499999940395355224609375) * (0.25 + metallic))) * push.markerExposure.y, alpha);
            }
        }
    }
}

