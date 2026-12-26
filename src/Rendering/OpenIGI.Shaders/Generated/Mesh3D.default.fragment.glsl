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

layout(binding = 0) uniform sampler2D _2073;
layout(binding = 1) uniform sampler2D _2075;
layout(binding = 3) uniform samplerCube _2077;
layout(binding = 2) uniform sampler2D _2079;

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
        uint _876 = input_pushIndex * 128u;
        MeshPush _1013 = MeshPush(mat4(vec4(pushBlocks._member0[_876 / 4u], pushBlocks._member0[(_876 + 16u) / 4u], pushBlocks._member0[(_876 + 32u) / 4u], pushBlocks._member0[(_876 + 48u) / 4u]), vec4(pushBlocks._member0[(_876 + 4u) / 4u], pushBlocks._member0[(_876 + 20u) / 4u], pushBlocks._member0[(_876 + 36u) / 4u], pushBlocks._member0[(_876 + 52u) / 4u]), vec4(pushBlocks._member0[(_876 + 8u) / 4u], pushBlocks._member0[(_876 + 24u) / 4u], pushBlocks._member0[(_876 + 40u) / 4u], pushBlocks._member0[(_876 + 56u) / 4u]), vec4(pushBlocks._member0[(_876 + 12u) / 4u], pushBlocks._member0[(_876 + 28u) / 4u], pushBlocks._member0[(_876 + 44u) / 4u], pushBlocks._member0[(_876 + 60u) / 4u])), vec4(pushBlocks._member0[(_876 + 64u) / 4u], pushBlocks._member0[(_876 + 68u) / 4u], pushBlocks._member0[(_876 + 72u) / 4u], pushBlocks._member0[(_876 + 76u) / 4u]), vec4(pushBlocks._member0[(_876 + 80u) / 4u], pushBlocks._member0[(_876 + 84u) / 4u], pushBlocks._member0[(_876 + 88u) / 4u], pushBlocks._member0[(_876 + 92u) / 4u]), vec4(pushBlocks._member0[(_876 + 96u) / 4u], pushBlocks._member0[(_876 + 100u) / 4u], pushBlocks._member0[(_876 + 104u) / 4u], pushBlocks._member0[(_876 + 108u) / 4u]), vec4(pushBlocks._member0[(_876 + 112u) / 4u], pushBlocks._member0[(_876 + 116u) / 4u], pushBlocks._member0[(_876 + 120u) / 4u], pushBlocks._member0[(_876 + 124u) / 4u]));
        push = _1013;
        vec4 sampled = texture(_2073, input_diffuseUv);
        bool translucent = push.markerExposure.x < 0.0;
        bool _818;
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
        vec4 sampled_1 = texture(_2075, input_lightmapUv);
        vec3 _1054 = sampled_1.xyz;
        vec3 _1782;
        if (_1065)
        {
            _1782 = mix((pow(max(_1054, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1054 * 12.9200000762939453125, step(_1054, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1782 = _1054;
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
        bool _1116 = abs(push.markerExposure.x) > 0.5;
        if (_1116)
        {
            _818 = _1119;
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
        vec3 _1132 = sampled.xyz;
        vec3 _1800;
        if (_1065)
        {
            _1800 = mix((pow(max(_1132, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1132 * 12.9200000762939453125, step(_1132, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1800 = _1132;
        }
        vec3 base_1 = ((((_1800 * _1782) * lightmapGain) * input_color.xyz) * input_fade) * modelTint;
        if (_307)
        {
            bool _1818;
            if (push.markerExposure.x == 0.25)
            {
                _1818 = true;
            }
            else
            {
                _1818 = push.markerExposure.x == 0.375;
            }
            _818 = !_1818;
        }
        else
        {
            _818 = false;
        }
        vec3 base;
        if (_818)
        {
            vec4 sampled_2 = texture(_2077, normalize(input_reflection).xzy);
            vec3 _1170 = sampled_2.xyz;
            vec3 _1827;
            if (_1065)
            {
                _1827 = mix((pow(max(_1170, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1170 * 12.9200000762939453125, step(_1170, vec3(0.003130800090730190277099609375)));
            }
            else
            {
                _1827 = _1170;
            }
            base = base_1 + _1827;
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
        if (_1116)
        {
            if (push.normalKey0.w < (-0.5))
            {
                specularWeight = input_color.x;
            }
            else
            {
                specularWeight = 1.0;
            }
            vec3 _1221 = mix(push.normalKey2.xyz * specularWeight, base, vec3(input_fog));
            if (_1222)
            {
                vec3 _1224 = max(_1221, vec3(0.0));
                entryPointParam_fragmentMain = vec4(mix(pow(max((_1224 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1224 * vec3(0.077399380505084991455078125), step(_1224, vec3(0.040449999272823333740234375))) * push.markerExposure.y, alpha);
            }
            else
            {
                entryPointParam_fragmentMain = vec4(_1221, alpha);
            }
        }
        else
        {
            if (_1222)
            {
                vec3 _1260 = max(base, vec3(0.0));
                base = mix(pow(max((_1260 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1260 * vec3(0.077399380505084991455078125), step(_1260, vec3(0.040449999272823333740234375)));
            }
            vec3 _1268 = normalize(push.normalKey2.xyz);
            vec3 _1269 = normalize(vec3(0.550000011920928955078125, -0.20000000298023223876953125, -0.550000011920928955078125));
            vec2 _2042 = input_diffuseUv;
            vec3 _2044 = input_normal;
            vec3 _2046 = input_reflection;
            float roughness;
            float metallic;
            vec3 _1870;
            {
                roughness = 0.449999988079071044921875;
                metallic = 0.3499999940395355224609375;
                bool _1962;
                if (push.markerExposure.x == 0.25)
                {
                    _1962 = true;
                }
                else
                {
                    _1962 = push.markerExposure.x == 0.375;
                }
                if (!_1962)
                {
                    _1870 = normalize(_2044);
                }
                else
                {
                    vec4 _1892 = texture(_2079, _2042);
                    roughness = clamp(_1892.z, 0.119999997317790985107421875, 1.0);
                    metallic = _1892.w;
                    vec3 _1973 = dFdx(_2046);
                    vec3 _1976 = dFdy(_2046);
                    vec3 _1871;
                    if (dot(_2044, _2044) > 1.000000016862383526387164645044e-16)
                    {
                        _1871 = _2044;
                    }
                    else
                    {
                        _1871 = cross(_1973, _1976);
                    }
                    vec3 _1909 = _1871;
                    vec3 _1915 = _1909 * inversesqrt(max(dot(_1909, _1909), 1.0000000031710768509710513471353e-30));
                    if (dot(_1915, _2046) > 0.0)
                    {
                        _1871 = -_1915;
                    }
                    else
                    {
                        _1871 = _1915;
                    }
                    vec2 _2009 = dFdx(_2042);
                    vec2 _2012 = dFdy(_2042);
                    vec3 _1982 = cross(dFdy(_2046), _1871);
                    vec3 _1983 = cross(_1871, dFdx(_2046));
                    vec3 _1988 = (_1982 * _2009.x) + (_1983 * _2012.x);
                    vec3 _1993 = (_1982 * _2009.y) + (_1983 * _2012.y);
                    float _1998 = inversesqrt(max(max(dot(_1988, _1988), dot(_1993, _1993)), 9.9999999392252902907785028219223e-09));
                    vec3 _1999 = _1988 * _1998;
                    vec3 _2000 = _1993 * _1998;
                    float _1926 = dot(_1999, _1999);
                    float _1929 = dot(_2000, _2000);
                    vec2 _1936 = inversesqrt(max(vec2(_1926, _1929), vec2(max(1.000000016862383526387164645044e-16, max(_1926, _1929) * 9.9999999747524270787835121154785e-07))));
                    vec2 _1940 = (_1892.xy * 2.0) - vec2(1.0);
                    _1870 = normalize(((_1871 * sqrt(max(1.0 - dot(_1940, _1940), 9.9999997473787516355514526367188e-05))) + (_1999 * (_1940.x * _1936.x))) + (_2000 * (_1940.y * _1936.y)));
                }
            }
            vec3 keyColour = vec3(push.normalKey0.w, push.normalKey1.w, push.normalKey2.w);
            vec3 ambientColour = vec3(push.markerExposure.w, push.markerExposure.w, push.markerExposure.w);
            bool _2013;
            if (push.markerExposure.x == 0.25)
            {
                _2013 = true;
            }
            else
            {
                _2013 = push.markerExposure.x == 0.375;
            }
            if (_2013)
            {
                vec3 keyColour_1 = keyColour * (3.2000000476837158203125 / (3.2000000476837158203125 + max(push.normalKey0.w, max(push.normalKey1.w, push.normalKey2.w))));
                vec3 _1489 = normalize(-input_reflection);
                float _1491 = max(dot(_1870, _1489), 0.001000000047497451305389404296875);
                float _1494 = clamp(dot(_1870, _1268), 0.0, 1.0);
                vec3 h = _1268 + _1489;
                vec3 h_1 = h * inversesqrt(max(dot(h, h), 9.9999999392252902907785028219223e-09));
                float _1501 = clamp(dot(_1870, h_1), 0.0, 1.0);
                vec3 _1507 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                vec3 f = _1507 + ((vec3(1.0) - _1507) * pow(1.0 - clamp(dot(_1489, h_1), 0.0, 1.0), 5.0));
                float a = roughness * roughness;
                float a2 = a * a;
                float d = 1.0 + ((_1501 * _1501) * (a2 - 1.0));
                float _1526 = 1.0 - a2;
                vec3 diffuseTerm = base * (1.0 - metallic);
                if (push.markerExposure.x == 0.375)
                {
                    specularWeight = mix(0.07999999821186065673828125, 1.0, metallic);
                }
                else
                {
                    specularWeight = 1.0;
                }
                float _1566 = 1.39999997615814208984375 * a;
                vec3 fill = (ambientColour / (vec3(1.0) + ambientColour)) + (keyColour_1 * 0.319999992847442626953125);
                vec3 lit = (((keyColour_1 * _1494) * (((vec3(1.0) - f) * diffuseTerm) + ((f * specularWeight) * ((a2 * (0.5 / max(9.9999997473787516355514526367188e-05, (_1494 * sqrt(((_1491 * _1491) * _1526) + a2)) + (_1491 * sqrt(((_1494 * _1494) * _1526) + a2))))) / (d * d))))) + (diffuseTerm * (fill * (0.64999997615814208984375 + (0.3499999940395355224609375 * clamp(dot(_1870, _1269), 0.0, 1.0)))))) + (((((_1507 + ((max(vec3(1.0 - roughness), _1507) - _1507) * pow(1.0 - clamp(_1491, 0.0, 1.0), 5.0))) * specularWeight) * fill) * mix(vec3(0.3400000035762786865234375, 0.310000002384185791015625, 0.2800000011920928955078125), vec3(1.17999994754791259765625, 1.36000001430511474609375, 1.62000000476837158203125), vec3(smoothstep((-0.070000000298023223876953125) - _1566, 0.070000000298023223876953125 + _1566, reflect(-_1489, _1870).y)))) * (1.0 - (0.449999988079071044921875 * a)));
                entryPointParam_fragmentMain = vec4((lit * (1.0 / (1.0 + (0.449999988079071044921875 * max(lit.x, max(lit.y, lit.z)))))) * push.markerExposure.y, alpha);
            }
            else
            {
                vec3 _1635 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                float _1638 = max(dot(_1870, _1268), 0.0);
                float _1654 = exp2(1.0 + (11.0 * (1.0 - roughness)));
                float _1667 = pow(1.0 - clamp(abs(dot(_1870, vec3(0.0, 0.0, -1.0))), 0.0, 1.0), 4.0);
                vec3 _1688 = _1635 * keyColour;
                entryPointParam_fragmentMain = vec4((((((base * (1.0 - metallic)) * ((ambientColour + (keyColour * _1638)) + ((keyColour * 0.25) * max(dot(_1870, _1269), 0.0)))) + ((min(ambientColour, vec3(0.3499999940395355224609375)) * mix(0.550000011920928955078125, 1.0, clamp(0.5 + (0.5 * reflect(vec3(-0.0, -0.0, 1.0), _1870).y), 0.0, 1.0))) * (max(_1635, vec3(0.039999999105930328369140625)) + vec3(0.07500000298023223876953125 * _1667)))) + ((_1688 * ((pow(max(dot(_1870, normalize(_1268 + vec3(0.0, 0.0, -1.0))), 0.0), _1654) * (_1654 + 8.0)) * 0.039999999105930328369140625)) * _1638)) + (((_1688 * _1667) * 0.3499999940395355224609375) * (0.25 + metallic))) * push.markerExposure.y, alpha);
            }
        }
    }
}

