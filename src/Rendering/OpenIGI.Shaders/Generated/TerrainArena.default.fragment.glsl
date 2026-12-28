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
#ifndef SPIRV_CROSS_CONSTANT_ID_66
#define SPIRV_CROSS_CONSTANT_ID_66 0
#endif
const int cSamplerDecodes = SPIRV_CROSS_CONSTANT_ID_66;
const bool _1189 = (cSamplerDecodes != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_0
#define SPIRV_CROSS_CONSTANT_ID_0 0.501960813999176025390625
#endif
const float cAlphaReference = SPIRV_CROSS_CONSTANT_ID_0;
#ifndef SPIRV_CROSS_CONSTANT_ID_12
#define SPIRV_CROSS_CONSTANT_ID_12 0
#endif
const int cLinearScene = SPIRV_CROSS_CONSTANT_ID_12;
const bool _1272 = (cLinearScene == 0);
const bool _1372 = (cLinearScene != 0);

layout(binding = 2, std430) restrict readonly buffer StructuredBuffer
{
    float _member0[];
} pushBlocks;

layout(binding = 0) uniform sampler2D _2280;
layout(binding = 1) uniform sampler2D _2282;
layout(binding = 3) uniform samplerCube _2284;
layout(binding = 2) uniform sampler2D _2286;

#ifdef GL_ARB_shader_draw_parameters
#define SPIRV_Cross_BaseInstance gl_BaseInstanceARB
#else
uniform int SPIRV_Cross_BaseInstance;
#endif
layout(location = 7) flat in uint input_pushIndex;
layout(location = 6) in vec3 input_reflection;
layout(location = 0) in vec2 input_diffuseUv;
layout(location = 1) in vec2 input_lightmapUv;
layout(location = 2) in vec4 input_color;
layout(location = 4) in float input_fade;
layout(location = 5) in float input_fog;
layout(location = 0) out vec4 entryPointParam_fragmentMain;
layout(location = 3) in vec3 input_normal;
MeshPush push;

void main()
{
    {
        uint _971 = input_pushIndex * 128u;
        MeshPush _1108 = MeshPush(mat4(vec4(pushBlocks._member0[_971 / 4u], pushBlocks._member0[(_971 + 16u) / 4u], pushBlocks._member0[(_971 + 32u) / 4u], pushBlocks._member0[(_971 + 48u) / 4u]), vec4(pushBlocks._member0[(_971 + 4u) / 4u], pushBlocks._member0[(_971 + 20u) / 4u], pushBlocks._member0[(_971 + 36u) / 4u], pushBlocks._member0[(_971 + 52u) / 4u]), vec4(pushBlocks._member0[(_971 + 8u) / 4u], pushBlocks._member0[(_971 + 24u) / 4u], pushBlocks._member0[(_971 + 40u) / 4u], pushBlocks._member0[(_971 + 56u) / 4u]), vec4(pushBlocks._member0[(_971 + 12u) / 4u], pushBlocks._member0[(_971 + 28u) / 4u], pushBlocks._member0[(_971 + 44u) / 4u], pushBlocks._member0[(_971 + 60u) / 4u])), vec4(pushBlocks._member0[(_971 + 64u) / 4u], pushBlocks._member0[(_971 + 68u) / 4u], pushBlocks._member0[(_971 + 72u) / 4u], pushBlocks._member0[(_971 + 76u) / 4u]), vec4(pushBlocks._member0[(_971 + 80u) / 4u], pushBlocks._member0[(_971 + 84u) / 4u], pushBlocks._member0[(_971 + 88u) / 4u], pushBlocks._member0[(_971 + 92u) / 4u]), vec4(pushBlocks._member0[(_971 + 96u) / 4u], pushBlocks._member0[(_971 + 100u) / 4u], pushBlocks._member0[(_971 + 104u) / 4u], pushBlocks._member0[(_971 + 108u) / 4u]), vec4(pushBlocks._member0[(_971 + 112u) / 4u], pushBlocks._member0[(_971 + 116u) / 4u], pushBlocks._member0[(_971 + 120u) / 4u], pushBlocks._member0[(_971 + 124u) / 4u]));
        push = _1108;
        vec3 _1938 = dFdx(input_reflection);
        vec3 _1941 = dFdy(input_reflection);
        vec2 _1944 = dFdx(input_diffuseUv);
        vec2 _1947 = dFdy(input_diffuseUv);
        vec4 sampled = texture(_2280, input_diffuseUv);
        vec4 sampled_1 = texture(_2282, input_lightmapUv);
        vec3 _1179 = sampled_1.xyz;
        vec3 _1948;
        if (_1189)
        {
            _1948 = mix((pow(max(_1179, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1179 * 12.9200000762939453125, step(_1179, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1948 = _1179;
        }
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
        bool _1269 = abs(push.markerExposure.x) > 0.5;
        if (_1269)
        {
            _906 = _1272;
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
        vec3 _1285 = sampled.xyz;
        vec3 _1966;
        if (_1189)
        {
            _1966 = mix((pow(max(_1285, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1285 * 12.9200000762939453125, step(_1285, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1966 = _1285;
        }
        vec3 base_1 = ((((_1966 * _1948) * lightmapGain) * input_color.xyz) * input_fade) * modelTint;
        vec3 base;
        if (_424)
        {
            vec4 sampled_2 = texture(_2284, normalize(input_reflection).xzy);
            vec3 reflected = sampled_2.xyz;
            bool _1984;
            if (push.markerExposure.x == 0.25)
            {
                _1984 = true;
            }
            else
            {
                _1984 = push.markerExposure.x == 0.375;
            }
            if (!_1984)
            {
                vec3 _1993;
                if (_1189)
                {
                    _1993 = mix((pow(max(reflected, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), reflected * 12.9200000762939453125, step(reflected, vec3(0.003130800090730190277099609375)));
                }
                else
                {
                    _1993 = reflected;
                }
                base = base_1 + _1993;
            }
            else
            {
                base = base_1;
            }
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
        if (_1269)
        {
            if (push.normalKey0.w < (-0.5))
            {
                specularWeight = input_color.x;
            }
            else
            {
                specularWeight = 1.0;
            }
            vec3 _1371 = mix(push.normalKey2.xyz * specularWeight, base, vec3(input_fog));
            if (_1372)
            {
                vec3 _1374 = max(_1371, vec3(0.0));
                entryPointParam_fragmentMain = vec4(mix(pow(max((_1374 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1374 * vec3(0.077399380505084991455078125), step(_1374, vec3(0.040449999272823333740234375))) * push.markerExposure.y, alpha);
            }
            else
            {
                entryPointParam_fragmentMain = vec4(_1371, alpha);
            }
        }
        else
        {
            if (_1372)
            {
                vec3 _1410 = max(base, vec3(0.0));
                base = mix(pow(max((_1410 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1410 * vec3(0.077399380505084991455078125), step(_1410, vec3(0.040449999272823333740234375)));
            }
            vec3 _1418 = normalize(push.normalKey2.xyz);
            vec3 _1419 = normalize(vec3(0.550000011920928955078125, -0.20000000298023223876953125, -0.550000011920928955078125));
            vec2 _2241 = input_diffuseUv;
            vec3 _2243 = input_normal;
            vec3 _2245 = input_reflection;
            vec3 _2250 = _1938;
            vec3 _2251 = _1941;
            vec2 _2252 = _1944;
            vec2 _2253 = _1947;
            float roughness;
            float metallic;
            vec3 _2036;
            {
                roughness = 0.449999988079071044921875;
                metallic = 0.3499999940395355224609375;
                bool _2134;
                if (push.markerExposure.x == 0.25)
                {
                    _2134 = true;
                }
                else
                {
                    _2134 = push.markerExposure.x == 0.375;
                }
                if (!_2134)
                {
                    _2036 = normalize(_2243);
                }
                else
                {
                    vec4 _2062 = textureGrad(_2286, _2241, _2252, _2253);
                    roughness = clamp(_2062.z, 0.119999997317790985107421875, 1.0);
                    metallic = _2062.w;
                    vec3 _2037;
                    if (dot(_2243, _2243) > 1.000000016862383526387164645044e-16)
                    {
                        _2037 = _2243;
                    }
                    else
                    {
                        _2037 = cross(_2250, _2251);
                    }
                    vec3 _2081 = _2037;
                    vec3 _2087 = _2081 * inversesqrt(max(dot(_2081, _2081), 1.0000000031710768509710513471353e-30));
                    if (dot(_2087, _2245) > 0.0)
                    {
                        _2037 = -_2087;
                    }
                    else
                    {
                        _2037 = _2087;
                    }
                    vec3 _2152 = cross(_2251, _2037);
                    vec3 _2153 = cross(_2037, _2250);
                    vec3 _2158 = (_2152 * _2252.x) + (_2153 * _2253.x);
                    vec3 _2163 = (_2152 * _2252.y) + (_2153 * _2253.y);
                    float _2168 = inversesqrt(max(max(dot(_2158, _2158), dot(_2163, _2163)), 9.9999999392252902907785028219223e-09));
                    vec3 _2169 = _2158 * _2168;
                    vec3 _2170 = _2163 * _2168;
                    float _2098 = dot(_2169, _2169);
                    float _2101 = dot(_2170, _2170);
                    vec2 _2108 = inversesqrt(max(vec2(_2098, _2101), vec2(max(1.000000016862383526387164645044e-16, max(_2098, _2101) * 9.9999999747524270787835121154785e-07))));
                    vec2 _2112 = (_2062.xy * 2.0) - vec2(1.0);
                    _2036 = normalize(((_2037 * sqrt(max(1.0 - dot(_2112, _2112), 9.9999997473787516355514526367188e-05))) + (_2169 * (_2112.x * _2108.x))) + (_2170 * (_2112.y * _2108.y)));
                }
            }
            vec3 keyColour = vec3(push.normalKey0.w, push.normalKey1.w, push.normalKey2.w);
            vec3 ambientColour = vec3(push.markerExposure.w, push.markerExposure.w, push.markerExposure.w);
            bool _2171;
            if (push.markerExposure.x == 0.25)
            {
                _2171 = true;
            }
            else
            {
                _2171 = push.markerExposure.x == 0.375;
            }
            if (_2171)
            {
                vec3 keyColour_1 = keyColour * (3.2000000476837158203125 / (3.2000000476837158203125 + max(push.normalKey0.w, max(push.normalKey1.w, push.normalKey2.w))));
                vec3 _1629 = normalize(-input_reflection);
                float _1631 = max(dot(_2036, _1629), 0.001000000047497451305389404296875);
                float _1634 = clamp(dot(_2036, _1418), 0.0, 1.0);
                vec3 h = _1418 + _1629;
                vec3 h_1 = h * inversesqrt(max(dot(h, h), 9.9999999392252902907785028219223e-09));
                float _1641 = clamp(dot(_2036, h_1), 0.0, 1.0);
                vec3 _1647 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                vec3 f = _1647 + ((vec3(1.0) - _1647) * pow(1.0 - clamp(dot(_1629, h_1), 0.0, 1.0), 5.0));
                float a = roughness * roughness;
                float a2 = a * a;
                float d = 1.0 + ((_1641 * _1641) * (a2 - 1.0));
                float _1666 = 1.0 - a2;
                vec3 diffuseTerm = base * (1.0 - metallic);
                if (push.markerExposure.x == 0.375)
                {
                    specularWeight = mix(0.07999999821186065673828125, 1.0, metallic);
                }
                else
                {
                    specularWeight = 1.0;
                }
                float _1706 = 1.39999997615814208984375 * a;
                vec3 fill = (ambientColour / (vec3(1.0) + ambientColour)) + (keyColour_1 * 0.319999992847442626953125);
                vec3 lit = (((keyColour_1 * _1634) * (((vec3(1.0) - f) * diffuseTerm) + ((f * specularWeight) * ((a2 * (0.5 / max(9.9999997473787516355514526367188e-05, (_1634 * sqrt(((_1631 * _1631) * _1666) + a2)) + (_1631 * sqrt(((_1634 * _1634) * _1666) + a2))))) / (d * d))))) + (diffuseTerm * (fill * (0.64999997615814208984375 + (0.3499999940395355224609375 * clamp(dot(_2036, _1419), 0.0, 1.0)))))) + (((((_1647 + ((max(vec3(1.0 - roughness), _1647) - _1647) * pow(1.0 - clamp(_1631, 0.0, 1.0), 5.0))) * specularWeight) * fill) * mix(vec3(0.3400000035762786865234375, 0.310000002384185791015625, 0.2800000011920928955078125), vec3(1.17999994754791259765625, 1.36000001430511474609375, 1.62000000476837158203125), vec3(smoothstep((-0.070000000298023223876953125) - _1706, 0.070000000298023223876953125 + _1706, reflect(-_1629, _2036).y)))) * (1.0 - (0.449999988079071044921875 * a)));
                entryPointParam_fragmentMain = vec4((lit * (1.0 / (1.0 + (0.449999988079071044921875 * max(lit.x, max(lit.y, lit.z)))))) * push.markerExposure.y, alpha);
            }
            else
            {
                vec3 _1775 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                float _1778 = max(dot(_2036, _1418), 0.0);
                float _1794 = exp2(1.0 + (11.0 * (1.0 - roughness)));
                float _1807 = pow(1.0 - clamp(abs(dot(_2036, vec3(0.0, 0.0, -1.0))), 0.0, 1.0), 4.0);
                vec3 _1828 = _1775 * keyColour;
                entryPointParam_fragmentMain = vec4((((((base * (1.0 - metallic)) * ((ambientColour + (keyColour * _1778)) + ((keyColour * 0.25) * max(dot(_2036, _1419), 0.0)))) + ((min(ambientColour, vec3(0.3499999940395355224609375)) * mix(0.550000011920928955078125, 1.0, clamp(0.5 + (0.5 * reflect(vec3(-0.0, -0.0, 1.0), _2036).y), 0.0, 1.0))) * (max(_1775, vec3(0.039999999105930328369140625)) + vec3(0.07500000298023223876953125 * _1807)))) + ((_1828 * ((pow(max(dot(_2036, normalize(_1418 + vec3(0.0, 0.0, -1.0))), 0.0), _1794) * (_1794 + 8.0)) * 0.039999999105930328369140625)) * _1778)) + (((_1828 * _1807) * 0.3499999940395355224609375) * (0.25 + metallic))) * push.markerExposure.y, alpha);
            }
        }
    }
}

