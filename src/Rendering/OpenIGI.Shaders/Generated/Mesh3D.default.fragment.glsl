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
const bool _1083 = (cSamplerDecodes != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_12
#define SPIRV_CROSS_CONSTANT_ID_12 0
#endif
const int cLinearScene = SPIRV_CROSS_CONSTANT_ID_12;
const bool _1137 = (cLinearScene == 0);
const bool _1240 = (cLinearScene != 0);

layout(binding = 0, std430) restrict readonly buffer StructuredBuffer
{
    float _member0[];
} pushBlocks;

layout(binding = 0) uniform sampler2D _2091;
layout(binding = 1) uniform sampler2D _2093;
layout(binding = 3) uniform samplerCube _2095;
layout(binding = 2) uniform sampler2D _2097;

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
        uint _881 = input_pushIndex * 128u;
        MeshPush _1018 = MeshPush(mat4(vec4(pushBlocks._member0[_881 / 4u], pushBlocks._member0[(_881 + 16u) / 4u], pushBlocks._member0[(_881 + 32u) / 4u], pushBlocks._member0[(_881 + 48u) / 4u]), vec4(pushBlocks._member0[(_881 + 4u) / 4u], pushBlocks._member0[(_881 + 20u) / 4u], pushBlocks._member0[(_881 + 36u) / 4u], pushBlocks._member0[(_881 + 52u) / 4u]), vec4(pushBlocks._member0[(_881 + 8u) / 4u], pushBlocks._member0[(_881 + 24u) / 4u], pushBlocks._member0[(_881 + 40u) / 4u], pushBlocks._member0[(_881 + 56u) / 4u]), vec4(pushBlocks._member0[(_881 + 12u) / 4u], pushBlocks._member0[(_881 + 28u) / 4u], pushBlocks._member0[(_881 + 44u) / 4u], pushBlocks._member0[(_881 + 60u) / 4u])), vec4(pushBlocks._member0[(_881 + 64u) / 4u], pushBlocks._member0[(_881 + 68u) / 4u], pushBlocks._member0[(_881 + 72u) / 4u], pushBlocks._member0[(_881 + 76u) / 4u]), vec4(pushBlocks._member0[(_881 + 80u) / 4u], pushBlocks._member0[(_881 + 84u) / 4u], pushBlocks._member0[(_881 + 88u) / 4u], pushBlocks._member0[(_881 + 92u) / 4u]), vec4(pushBlocks._member0[(_881 + 96u) / 4u], pushBlocks._member0[(_881 + 100u) / 4u], pushBlocks._member0[(_881 + 104u) / 4u], pushBlocks._member0[(_881 + 108u) / 4u]), vec4(pushBlocks._member0[(_881 + 112u) / 4u], pushBlocks._member0[(_881 + 116u) / 4u], pushBlocks._member0[(_881 + 120u) / 4u], pushBlocks._member0[(_881 + 124u) / 4u]));
        push = _1018;
        vec4 sampled = texture(_2091, input_diffuseUv);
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
        vec4 sampled_1 = texture(_2093, input_lightmapUv);
        vec3 _1072 = sampled_1.xyz;
        vec3 _1800;
        if (_1083)
        {
            _1800 = mix((pow(max(_1072, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1072 * 12.9200000762939453125, step(_1072, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1800 = _1072;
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
        bool _1134 = abs(push.markerExposure.x) > 0.5;
        if (_1134)
        {
            _818 = _1137;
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
        vec3 _1150 = sampled.xyz;
        vec3 _1818;
        if (_1083)
        {
            _1818 = mix((pow(max(_1150, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1150 * 12.9200000762939453125, step(_1150, vec3(0.003130800090730190277099609375)));
        }
        else
        {
            _1818 = _1150;
        }
        vec3 base_1 = ((((_1818 * _1800) * lightmapGain) * input_color.xyz) * input_fade) * modelTint;
        if (_307)
        {
            bool _1836;
            if (push.markerExposure.x == 0.25)
            {
                _1836 = true;
            }
            else
            {
                _1836 = push.markerExposure.x == 0.375;
            }
            _818 = !_1836;
        }
        else
        {
            _818 = false;
        }
        vec3 base;
        if (_818)
        {
            vec4 sampled_2 = texture(_2095, normalize(input_reflection).xzy);
            vec3 _1188 = sampled_2.xyz;
            vec3 _1845;
            if (_1083)
            {
                _1845 = mix((pow(max(_1188, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _1188 * 12.9200000762939453125, step(_1188, vec3(0.003130800090730190277099609375)));
            }
            else
            {
                _1845 = _1188;
            }
            base = base_1 + _1845;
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
        if (_1134)
        {
            if (push.normalKey0.w < (-0.5))
            {
                specularWeight = input_color.x;
            }
            else
            {
                specularWeight = 1.0;
            }
            vec3 _1239 = mix(push.normalKey2.xyz * specularWeight, base, vec3(input_fog));
            if (_1240)
            {
                vec3 _1242 = max(_1239, vec3(0.0));
                entryPointParam_fragmentMain = vec4(mix(pow(max((_1242 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1242 * vec3(0.077399380505084991455078125), step(_1242, vec3(0.040449999272823333740234375))) * push.markerExposure.y, alpha);
            }
            else
            {
                entryPointParam_fragmentMain = vec4(_1239, alpha);
            }
        }
        else
        {
            if (_1240)
            {
                vec3 _1278 = max(base, vec3(0.0));
                base = mix(pow(max((_1278 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1278 * vec3(0.077399380505084991455078125), step(_1278, vec3(0.040449999272823333740234375)));
            }
            vec3 _1286 = normalize(push.normalKey2.xyz);
            vec3 _1287 = normalize(vec3(0.550000011920928955078125, -0.20000000298023223876953125, -0.550000011920928955078125));
            vec2 _2060 = input_diffuseUv;
            vec3 _2062 = input_normal;
            vec3 _2064 = input_reflection;
            float roughness;
            float metallic;
            vec3 _1888;
            {
                roughness = 0.449999988079071044921875;
                metallic = 0.3499999940395355224609375;
                bool _1980;
                if (push.markerExposure.x == 0.25)
                {
                    _1980 = true;
                }
                else
                {
                    _1980 = push.markerExposure.x == 0.375;
                }
                if (!_1980)
                {
                    _1888 = normalize(_2062);
                }
                else
                {
                    vec4 _1910 = texture(_2097, _2060);
                    roughness = clamp(_1910.z, 0.119999997317790985107421875, 1.0);
                    metallic = _1910.w;
                    vec3 _1991 = dFdx(_2064);
                    vec3 _1994 = dFdy(_2064);
                    vec3 _1889;
                    if (dot(_2062, _2062) > 1.000000016862383526387164645044e-16)
                    {
                        _1889 = _2062;
                    }
                    else
                    {
                        _1889 = cross(_1991, _1994);
                    }
                    vec3 _1927 = _1889;
                    vec3 _1933 = _1927 * inversesqrt(max(dot(_1927, _1927), 1.0000000031710768509710513471353e-30));
                    if (dot(_1933, _2064) > 0.0)
                    {
                        _1889 = -_1933;
                    }
                    else
                    {
                        _1889 = _1933;
                    }
                    vec2 _2027 = dFdx(_2060);
                    vec2 _2030 = dFdy(_2060);
                    vec3 _2000 = cross(dFdy(_2064), _1889);
                    vec3 _2001 = cross(_1889, dFdx(_2064));
                    vec3 _2006 = (_2000 * _2027.x) + (_2001 * _2030.x);
                    vec3 _2011 = (_2000 * _2027.y) + (_2001 * _2030.y);
                    float _2016 = inversesqrt(max(max(dot(_2006, _2006), dot(_2011, _2011)), 9.9999999392252902907785028219223e-09));
                    vec3 _2017 = _2006 * _2016;
                    vec3 _2018 = _2011 * _2016;
                    float _1944 = dot(_2017, _2017);
                    float _1947 = dot(_2018, _2018);
                    vec2 _1954 = inversesqrt(max(vec2(_1944, _1947), vec2(max(1.000000016862383526387164645044e-16, max(_1944, _1947) * 9.9999999747524270787835121154785e-07))));
                    vec2 _1958 = (_1910.xy * 2.0) - vec2(1.0);
                    _1888 = normalize(((_1889 * sqrt(max(1.0 - dot(_1958, _1958), 9.9999997473787516355514526367188e-05))) + (_2017 * (_1958.x * _1954.x))) + (_2018 * (_1958.y * _1954.y)));
                }
            }
            vec3 keyColour = vec3(push.normalKey0.w, push.normalKey1.w, push.normalKey2.w);
            vec3 ambientColour = vec3(push.markerExposure.w, push.markerExposure.w, push.markerExposure.w);
            bool _2031;
            if (push.markerExposure.x == 0.25)
            {
                _2031 = true;
            }
            else
            {
                _2031 = push.markerExposure.x == 0.375;
            }
            if (_2031)
            {
                vec3 keyColour_1 = keyColour * (3.2000000476837158203125 / (3.2000000476837158203125 + max(push.normalKey0.w, max(push.normalKey1.w, push.normalKey2.w))));
                vec3 _1507 = normalize(-input_reflection);
                float _1509 = max(dot(_1888, _1507), 0.001000000047497451305389404296875);
                float _1512 = clamp(dot(_1888, _1286), 0.0, 1.0);
                vec3 h = _1286 + _1507;
                vec3 h_1 = h * inversesqrt(max(dot(h, h), 9.9999999392252902907785028219223e-09));
                float _1519 = clamp(dot(_1888, h_1), 0.0, 1.0);
                vec3 _1525 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                vec3 f = _1525 + ((vec3(1.0) - _1525) * pow(1.0 - clamp(dot(_1507, h_1), 0.0, 1.0), 5.0));
                float a = roughness * roughness;
                float a2 = a * a;
                float d = 1.0 + ((_1519 * _1519) * (a2 - 1.0));
                float _1544 = 1.0 - a2;
                vec3 diffuseTerm = base * (1.0 - metallic);
                if (push.markerExposure.x == 0.375)
                {
                    specularWeight = mix(0.07999999821186065673828125, 1.0, metallic);
                }
                else
                {
                    specularWeight = 1.0;
                }
                float _1584 = 1.39999997615814208984375 * a;
                vec3 fill = (ambientColour / (vec3(1.0) + ambientColour)) + (keyColour_1 * 0.319999992847442626953125);
                vec3 lit = (((keyColour_1 * _1512) * (((vec3(1.0) - f) * diffuseTerm) + ((f * specularWeight) * ((a2 * (0.5 / max(9.9999997473787516355514526367188e-05, (_1512 * sqrt(((_1509 * _1509) * _1544) + a2)) + (_1509 * sqrt(((_1512 * _1512) * _1544) + a2))))) / (d * d))))) + (diffuseTerm * (fill * (0.64999997615814208984375 + (0.3499999940395355224609375 * clamp(dot(_1888, _1287), 0.0, 1.0)))))) + (((((_1525 + ((max(vec3(1.0 - roughness), _1525) - _1525) * pow(1.0 - clamp(_1509, 0.0, 1.0), 5.0))) * specularWeight) * fill) * mix(vec3(0.3400000035762786865234375, 0.310000002384185791015625, 0.2800000011920928955078125), vec3(1.17999994754791259765625, 1.36000001430511474609375, 1.62000000476837158203125), vec3(smoothstep((-0.070000000298023223876953125) - _1584, 0.070000000298023223876953125 + _1584, reflect(-_1507, _1888).y)))) * (1.0 - (0.449999988079071044921875 * a)));
                entryPointParam_fragmentMain = vec4((lit * (1.0 / (1.0 + (0.449999988079071044921875 * max(lit.x, max(lit.y, lit.z)))))) * push.markerExposure.y, alpha);
            }
            else
            {
                vec3 _1653 = mix(vec3(0.039999999105930328369140625), base, vec3(metallic));
                float _1656 = max(dot(_1888, _1286), 0.0);
                float _1672 = exp2(1.0 + (11.0 * (1.0 - roughness)));
                float _1685 = pow(1.0 - clamp(abs(dot(_1888, vec3(0.0, 0.0, -1.0))), 0.0, 1.0), 4.0);
                vec3 _1706 = _1653 * keyColour;
                entryPointParam_fragmentMain = vec4((((((base * (1.0 - metallic)) * ((ambientColour + (keyColour * _1656)) + ((keyColour * 0.25) * max(dot(_1888, _1287), 0.0)))) + ((min(ambientColour, vec3(0.3499999940395355224609375)) * mix(0.550000011920928955078125, 1.0, clamp(0.5 + (0.5 * reflect(vec3(-0.0, -0.0, 1.0), _1888).y), 0.0, 1.0))) * (max(_1653, vec3(0.039999999105930328369140625)) + vec3(0.07500000298023223876953125 * _1685)))) + ((_1706 * ((pow(max(dot(_1888, normalize(_1286 + vec3(0.0, 0.0, -1.0))), 0.0), _1672) * (_1672 + 8.0)) * 0.039999999105930328369140625)) * _1656)) + (((_1706 * _1685) * 0.3499999940395355224609375) * (0.25 + metallic))) * push.markerExposure.y, alpha);
            }
        }
    }
}

