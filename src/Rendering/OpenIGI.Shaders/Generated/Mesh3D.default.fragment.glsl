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
#ifndef SPIRV_CROSS_CONSTANT_ID_66
#define SPIRV_CROSS_CONSTANT_ID_66 0
#endif
const int cSamplerDecodes = SPIRV_CROSS_CONSTANT_ID_66;
const bool _1102 = (cSamplerDecodes != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_0
#define SPIRV_CROSS_CONSTANT_ID_0 0.501960813999176025390625
#endif
const float cAlphaReference = SPIRV_CROSS_CONSTANT_ID_0;
#ifndef SPIRV_CROSS_CONSTANT_ID_12
#define SPIRV_CROSS_CONSTANT_ID_12 0
#endif
const int cLinearScene = SPIRV_CROSS_CONSTANT_ID_12;
const bool _1185 = (cLinearScene == 0);
const bool _1285 = (cLinearScene != 0);

layout(binding = 0, std430) restrict readonly buffer StructuredBuffer
{
    float _member0[];
} pushBlocks;

layout(binding = 0) uniform sampler2D _2172;
layout(binding = 1) uniform sampler2D _2174;
layout(binding = 3) uniform samplerCube _2176;
layout(binding = 2) uniform sampler2D _2178;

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
        uint _884 = input_pushIndex * 128u;
        MeshPush _1021 = MeshPush(mat4(vec4(pushBlocks._member0[_884 / 4u], pushBlocks._member0[(_884 + 16u) / 4u], pushBlocks._member0[(_884 + 32u) / 4u], pushBlocks._member0[(_884 + 48u) / 4u]), vec4(pushBlocks._member0[(_884 + 4u) / 4u], pushBlocks._member0[(_884 + 20u) / 4u], pushBlocks._member0[(_884 + 36u) / 4u], pushBlocks._member0[(_884 + 52u) / 4u]), vec4(pushBlocks._member0[(_884 + 8u) / 4u], pushBlocks._member0[(_884 + 24u) / 4u], pushBlocks._member0[(_884 + 40u) / 4u], pushBlocks._member0[(_884 + 56u) / 4u]), vec4(pushBlocks._member0[(_884 + 12u) / 4u], pushBlocks._member0[(_884 + 28u) / 4u], pushBlocks._member0[(_884 + 44u) / 4u], pushBlocks._member0[(_884 + 60u) / 4u])), vec4(pushBlocks._member0[(_884 + 64u) / 4u], pushBlocks._member0[(_884 + 68u) / 4u], pushBlocks._member0[(_884 + 72u) / 4u], pushBlocks._member0[(_884 + 76u) / 4u]), vec4(pushBlocks._member0[(_884 + 80u) / 4u], pushBlocks._member0[(_884 + 84u) / 4u], pushBlocks._member0[(_884 + 88u) / 4u], pushBlocks._member0[(_884 + 92u) / 4u]), vec4(pushBlocks._member0[(_884 + 96u) / 4u], pushBlocks._member0[(_884 + 100u) / 4u], pushBlocks._member0[(_884 + 104u) / 4u], pushBlocks._member0[(_884 + 108u) / 4u]), vec4(pushBlocks._member0[(_884 + 112u) / 4u], pushBlocks._member0[(_884 + 116u) / 4u], pushBlocks._member0[(_884 + 120u) / 4u], pushBlocks._member0[(_884 + 124u) / 4u]));
        push = _1021;
        vec3 _1849 = dFdx(input_reflection);
        vec3 _1852 = dFdy(input_reflection);
        vec2 _1855 = dFdx(input_diffuseUv);
        vec2 _1858 = dFdy(input_diffuseUv);
        vec4 sampled = texture(_2172, input_diffuseUv);
        vec4 sampled_1 = texture(_2174, input_lightmapUv);
        vec3 _1092 = sampled_1.xyz;
        vec3 _1859;
        if (_1102)
        {
            _1859 = mix((pow(max(_1092, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1092 * 12.9200000762939453125, step(_1092, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1859 = _1092;
        }
        bool translucent = push.markerExposure.x < 0.0;
        bool _818;
        if (push.markerExposure.x == (-2.0))
        {
            _818 = sampled.w <= 0.0039215688593685626983642578125;
        }
        else
        {
            _818 = false;
        }
        if (_818)
        {
            discard;
        }
        if (!translucent)
        {
            _818 = sampled.w < cAlphaReference;
        }
        else
        {
            _818 = false;
        }
        if (_818)
        {
            discard;
        }
        if (abs(push.normalKey0.w) > 0.5)
        {
            _818 = true;
        }
        else
        {
            _818 = push.markerExposure.x < 0.5;
        }
        vec3 modelTint;
        if (_818)
        {
            modelTint = vec3(1.0);
        }
        else
        {
            modelTint = push.normalKey1.xyz;
        }
        bool _1182 = abs(push.markerExposure.x) > 0.5;
        if (_1182)
        {
            _818 = _1185;
        }
        else
        {
            _818 = false;
        }
        float lightmapGain;
        if (_818)
        {
            lightmapGain = push.markerExposure.y;
        }
        else
        {
            lightmapGain = 1.0;
        }
        vec3 _1198 = sampled.xyz;
        vec3 _1877;
        if (_1102)
        {
            _1877 = mix((pow(max(_1198, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1198 * 12.9200000762939453125, step(_1198, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1877 = _1198;
        }
        vec3 base_1 = ((((_1877 * _1859) * lightmapGain) * input_color.xyz) * input_fade) * modelTint;
        vec3 base;
        if (_307)
        {
            vec4 sampled_2 = texture(_2176, normalize(input_reflection).xzy);
            vec3 reflected = sampled_2.xyz;
            bool _1895;
            if (push.markerExposure.x == 0.25)
            {
                _1895 = true;
            }
            else
            {
                _1895 = push.markerExposure.x == 0.375;
            }
            if (!_1895)
            {
                vec3 _1904;
                if (_1102)
                {
                    _1904 = mix((pow(max(reflected, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), reflected * 12.9200000762939453125, step(reflected, vec3(0.003130800090730190277099609375)));
                }
                else
                {
                    _1904 = reflected;
                }
                base = base_1 + _1904;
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
                _818 = true;
            }
            else
            {
                _818 = push.markerExposure.x < 0.5;
            }
            if (_818)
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
        if (_1182)
        {
            if (push.normalKey0.w < (-0.5))
            {
                specularWeight = input_color.x;
            }
            else
            {
                specularWeight = 1.0;
            }
            vec3 _1284 = mix(push.normalKey2.xyz * specularWeight, base, vec3(input_fog));
            if (_1285)
            {
                vec3 _1287 = max(_1284, vec3(0.0));
                entryPointParam_fragmentMain = vec4(mix(pow(max((_1287 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1287 * vec3(0.077399380505084991455078125), step(_1287, vec3(0.040449999272823333740234375))) * push.markerExposure.y, alpha);
            }
            else
            {
                entryPointParam_fragmentMain = vec4(_1284, alpha);
            }
        }
        else
        {
            if (_1285)
            {
                vec3 _1323 = max(base, vec3(0.0));
                base = mix(pow(max((_1323 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1323 * vec3(0.077399380505084991455078125), step(_1323, vec3(0.040449999272823333740234375)));
            }
            vec3 _1331 = normalize(push.normalKey2.xyz);
            vec3 _1332 = normalize(vec3(0.550000011920928955078125, -0.20000000298023223876953125, -0.550000011920928955078125));
            vec2 _2133 = input_diffuseUv;
            vec3 _2135 = input_normal;
            vec3 _2137 = input_reflection;
            vec3 _2142 = _1849;
            vec3 _2143 = _1852;
            vec2 _2144 = _1855;
            vec2 _2145 = _1858;
            float roughness;
            float metallic;
            vec3 _1947;
            {
                roughness = 0.449999988079071044921875;
                metallic = 0.3499999940395355224609375;
                bool _2045;
                if (push.markerExposure.x == 0.25)
                {
                    _2045 = true;
                }
                else
                {
                    _2045 = push.markerExposure.x == 0.375;
                }
                if (!_2045)
                {
                    _1947 = normalize(_2135);
                }
                else
                {
                    vec4 _1973 = textureGrad(_2178, _2133, _2144, _2145);
                    roughness = clamp(_1973.z, 0.119999997317790985107421875, 1.0);
                    metallic = _1973.w;
                    vec3 _1948;
                    if (dot(_2135, _2135) > 1.000000016862383526387164645044e-16)
                    {
                        _1948 = _2135;
                    }
                    else
                    {
                        _1948 = cross(_2142, _2143);
                    }
                    vec3 _1992 = _1948;
                    vec3 _1998 = _1992 * inversesqrt(max(dot(_1992, _1992), 1.0000000031710768509710513471353e-30));
                    if (dot(_1998, _2137) > 0.0)
                    {
                        _1948 = -_1998;
                    }
                    else
                    {
                        _1948 = _1998;
                    }
                    vec3 _2063 = cross(_2143, _1948);
                    vec3 _2064 = cross(_1948, _2142);
                    vec3 _2069 = (_2063 * _2144.x) + (_2064 * _2145.x);
                    vec3 _2074 = (_2063 * _2144.y) + (_2064 * _2145.y);
                    float _2079 = inversesqrt(max(max(dot(_2069, _2069), dot(_2074, _2074)), 9.9999999392252902907785028219223e-09));
                    vec3 _2080 = _2069 * _2079;
                    vec3 _2081 = _2074 * _2079;
                    float _2009 = dot(_2080, _2080);
                    float _2012 = dot(_2081, _2081);
                    vec2 _2019 = inversesqrt(max(vec2(_2009, _2012), vec2(max(1.000000016862383526387164645044e-16, max(_2009, _2012) * 9.9999999747524270787835121154785e-07))));
                    vec2 _2023 = (_1973.xy * 2.0) - vec2(1.0);
                    _1947 = normalize(((_1948 * sqrt(max(1.0 - dot(_2023, _2023), 9.9999997473787516355514526367188e-05))) + (_2080 * (_2023.x * _2019.x))) + (_2081 * (_2023.y * _2019.y)));
                }
            }
            vec3 keyColour = vec3(push.normalKey0.w, push.normalKey1.w, push.normalKey2.w);
            vec3 ambientColour = vec3(push.markerExposure.w, push.markerExposure.w, push.markerExposure.w);
            bool _2082;
            if (push.markerExposure.x == 0.25)
            {
                _2082 = true;
            }
            else
            {
                _2082 = push.markerExposure.x == 0.375;
            }
            if (_2082)
            {
                vec3 keyColour_1 = keyColour * (3.2000000476837158203125 / (3.2000000476837158203125 + max(push.normalKey0.w, max(push.normalKey1.w, push.normalKey2.w))));
                vec3 _1542 = normalize(-input_reflection);
                float _1544 = max(dot(_1947, _1542), 0.001000000047497451305389404296875);
                float _1547 = clamp(dot(_1947, _1331), 0.0, 1.0);
                vec3 h = _1331 + _1542;
                vec3 h_1 = h * inversesqrt(max(dot(h, h), 9.9999999392252902907785028219223e-09));
                float _1554 = clamp(dot(_1947, h_1), 0.0, 1.0);
                vec3 _1560 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                vec3 f = _1560 + ((vec3(1.0) - _1560) * pow(1.0 - clamp(dot(_1542, h_1), 0.0, 1.0), 5.0));
                float a = roughness * roughness;
                float a2 = a * a;
                float d = 1.0 + ((_1554 * _1554) * (a2 - 1.0));
                float _1579 = 1.0 - a2;
                vec3 diffuseTerm = base * (1.0 - metallic);
                if (push.markerExposure.x == 0.375)
                {
                    specularWeight = mix(0.07999999821186065673828125, 1.0, metallic);
                }
                else
                {
                    specularWeight = 1.0;
                }
                float _1619 = 1.39999997615814208984375 * a;
                vec3 fill = (ambientColour / (vec3(1.0) + ambientColour)) + (keyColour_1 * 0.319999992847442626953125);
                vec3 lit = (((keyColour_1 * _1547) * (((vec3(1.0) - f) * diffuseTerm) + ((f * specularWeight) * ((a2 * (0.5 / max(9.9999997473787516355514526367188e-05, (_1547 * sqrt(((_1544 * _1544) * _1579) + a2)) + (_1544 * sqrt(((_1547 * _1547) * _1579) + a2))))) / (d * d))))) + (diffuseTerm * (fill * (0.64999997615814208984375 + (0.3499999940395355224609375 * clamp(dot(_1947, _1332), 0.0, 1.0)))))) + (((((_1560 + ((max(vec3(1.0 - roughness), _1560) - _1560) * pow(1.0 - clamp(_1544, 0.0, 1.0), 5.0))) * specularWeight) * fill) * mix(vec3(0.3400000035762786865234375, 0.310000002384185791015625, 0.2800000011920928955078125), vec3(1.17999994754791259765625, 1.36000001430511474609375, 1.62000000476837158203125), vec3(smoothstep((-0.070000000298023223876953125) - _1619, 0.070000000298023223876953125 + _1619, reflect(-_1542, _1947).y)))) * (1.0 - (0.449999988079071044921875 * a)));
                entryPointParam_fragmentMain = vec4((lit * (1.0 / (1.0 + (0.449999988079071044921875 * max(lit.x, max(lit.y, lit.z)))))) * push.markerExposure.y, alpha);
            }
            else
            {
                vec3 _1688 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                float _1691 = max(dot(_1947, _1331), 0.0);
                float _1707 = exp2(1.0 + (11.0 * (1.0 - roughness)));
                float _1720 = pow(1.0 - clamp(abs(dot(_1947, vec3(0.0, 0.0, -1.0))), 0.0, 1.0), 4.0);
                vec3 _1741 = _1688 * keyColour;
                entryPointParam_fragmentMain = vec4((((((base * (1.0 - metallic)) * ((ambientColour + (keyColour * _1691)) + ((keyColour * 0.25) * max(dot(_1947, _1332), 0.0)))) + ((min(ambientColour, vec3(0.3499999940395355224609375)) * mix(0.550000011920928955078125, 1.0, clamp(0.5 + (0.5 * reflect(vec3(-0.0, -0.0, 1.0), _1947).y), 0.0, 1.0))) * (max(_1688, vec3(0.039999999105930328369140625)) + vec3(0.07500000298023223876953125 * _1720)))) + ((_1741 * ((pow(max(dot(_1947, normalize(_1331 + vec3(0.0, 0.0, -1.0))), 0.0), _1707) * (_1707 + 8.0)) * 0.039999999105930328369140625)) * _1691)) + (((_1741 * _1720) * 0.3499999940395355224609375) * (0.25 + metallic))) * push.markerExposure.y, alpha);
            }
        }
    }
}

