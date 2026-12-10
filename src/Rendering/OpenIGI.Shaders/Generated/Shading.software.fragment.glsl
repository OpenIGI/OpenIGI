#version 430
#extension GL_EXT_texture_shadow_lod : enable
#ifdef GL_EXT_texture_shadow_lod
#define spvShadowLod0(s, c) textureLod(s, c, 0.0)
#else
#define spvShadowLod0(s, c) textureGrad(s, c, vec2(0.0), vec2(0.0))
#endif
#if defined(GL_EXT_control_flow_attributes)
#extension GL_EXT_control_flow_attributes : require
#define SPIRV_CROSS_FLATTEN [[flatten]]
#define SPIRV_CROSS_BRANCH [[dont_flatten]]
#define SPIRV_CROSS_UNROLL [[unroll]]
#define SPIRV_CROSS_LOOP [[dont_unroll]]
#else
#define SPIRV_CROSS_FLATTEN
#define SPIRV_CROSS_BRANCH
#define SPIRV_CROSS_UNROLL
#define SPIRV_CROSS_LOOP
#endif

#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _57 = (cClipYDown != 0);

struct _Array_std140_matrix_float_4_4_4
{
    mat4 data[4];
};

struct FlashlightParams_std140
{
    vec4 position;
    vec4 axis;
    vec4 up;
    vec4 colour;
    vec4 cone;
    vec4 control;
};

uniform vec2 _4457_frag[12] = vec2[](vec2(-0.3260000050067901611328125, -0.4059999883174896240234375), vec2(-0.839999973773956298828125, -0.07400000095367431640625), vec2(-0.69599997997283935546875, 0.4569999873638153076171875), vec2(-0.20299999415874481201171875, 0.620999991893768310546875), vec2(0.96200001239776611328125, -0.194999992847442626953125), vec2(0.472999989986419677734375, -0.4799999892711639404296875), vec2(0.518999993801116943359375, 0.767000019550323486328125), vec2(0.185000002384185791015625, -0.89300000667572021484375), vec2(0.507000029087066650390625, 0.064000003039836883544921875), vec2(0.89600002765655517578125, 0.412000000476837158203125), vec2(-0.3219999969005584716796875, -0.933000028133392333984375), vec2(-0.791999995708465576171875, -0.597999989986419677734375));
uniform vec2 _5388_frag[4] = vec2[](vec2(0.0), vec2(0.430000007152557373046875, 0.709999978542327880859375), vec2(0.790000021457672119140625, 0.23999999463558197021484375), vec2(0.17000000178813934326171875, 0.4600000083446502685546875));

struct _Array_std140_vector_float_4_160
{
    vec4 data[160];
};

uvec3 _22225;
float _22226;

layout(binding = 0, std140) uniform Gi_std140
{
    vec4 unproject;
    vec4 probeOrigin;
    vec4 probeInvCount;
    vec4 probeMisc;
    vec4 probeSky;
    vec4 camera;
    vec4 giParams;
    layout(row_major) mat4 viewToWorld;
    vec4 cascadeSplits;
    vec4 shadowConfig;
    layout(row_major) _Array_std140_matrix_float_4_4_4 cascadeMatrix;
    vec4 wetness0;
    vec4 wetness1;
    vec4 shelterMap0;
    vec4 shelterMap1;
    vec4 shelterMap2;
    vec4 fog;
    FlashlightParams_std140 flashlight;
    vec4 snow0;
    vec4 snow1;
    vec4 snow2;
    vec4 snow3;
    vec4 snow4;
} gi;

layout(binding = 2, std140) uniform Light_std140
{
    vec4 sunDirectionModel;
    vec4 sunColourScale;
    vec4 ambient;
    vec4 sky;
    vec4 moon;
    vec4 stars;
} light;

layout(binding = 1, std140) uniform Lamps_std140
{
    vec4 control;
    vec4 source;
    _Array_std140_vector_float_4_160 positionRadius;
    _Array_std140_vector_float_4_160 colourIntensity;
    _Array_std140_vector_float_4_160 direction;
    _Array_std140_vector_float_4_160 rect;
} lamps;

layout(binding = 0, std430) restrict readonly buffer StructuredBuffer
{
    uint _member0[];
} uLampGrid;

layout(binding = 0) uniform sampler2D _22232;
layout(binding = 2) uniform sampler2D _22235;
layout(binding = 3) uniform sampler2D _22238;
layout(binding = 4) uniform sampler2D _22241;
layout(binding = 19) uniform sampler3D _22243;
layout(binding = 13) uniform sampler2D _22246;
layout(binding = 14) uniform sampler2D _22248;
layout(binding = 15) uniform sampler2D _22250;
layout(binding = 1) uniform sampler2D _22253;
layout(binding = 12) uniform sampler2D _22255;
layout(binding = 9) uniform sampler2D _22257;
layout(binding = 21) uniform sampler2D _22260;
layout(binding = 20) uniform sampler2D _22263;
layout(binding = 23) uniform sampler2D _22266;
layout(binding = 22) uniform sampler2D _22269;
layout(binding = 10) uniform sampler2DArray _22272;
layout(binding = 11) uniform sampler2DArrayShadow _22274;
layout(binding = 17) uniform sampler2D _22276;
layout(binding = 18) uniform sampler2D _22279;
layout(binding = 5) uniform sampler3D _22281;
layout(binding = 6) uniform sampler3D _22283;
layout(binding = 7) uniform sampler3D _22285;
layout(binding = 8) uniform sampler3D _22287;
layout(binding = 16) uniform sampler2D _22290;

#ifdef GL_ARB_shader_draw_parameters
#define SPIRV_Cross_BaseVertex gl_BaseVertexARB
#else
uniform int SPIRV_Cross_BaseVertex;
#endif
layout(location = 0) in vec2 input_uv;
layout(location = 0) out vec4 entryPointParam_fragmentMain;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    bool _16941 = false;
    bool _16244 = false;
    {
        float _7510 = fwidth(input_uv.x);
        vec4 _7518 = texelFetch(_22232, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0);
        vec3 albedo = _7518.xyz;
        vec4 _7527 = texelFetch(_22235, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0);
        vec3 baked = texelFetch(_22238, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0).xyz;
        vec4 _7547 = vec4(texelFetch(_22241, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0).x, 0.0, 0.0, 0.0);
        float depth = _7547.x;
        int debugView = int(light.ambient.w + 0.5);
        bool lampGridded;
        float buried;
        vec3 sunLight;
        vec3 lampLight;
        if (depth <= 0.0)
        {
            if (debugView != 0)
            {
                lampGridded = debugView != 11;
            }
            else
            {
                lampGridded = false;
            }
            if (lampGridded)
            {
                entryPointParam_fragmentMain = vec4(0.0, 0.0, 0.0, 1.0);
            }
            else
            {
                float _462 = clamp(light.sky.x, 0.0, 1.0);
                if (light.sky.w > 0.0)
                {
                    buried = light.sky.w;
                }
                else
                {
                    float _7553 = (_7527.y * 255.0) - 128.0;
                    float _7548;
                    if (_7553 > 0.5)
                    {
                        _7548 = _7553 * 0.0625;
                    }
                    else
                    {
                        _7548 = 1.0;
                    }
                    buried = _7548;
                }
                vec3 paintedSky = albedo * buried;
                if (light.stars.w < 0.5)
                {
                    vec3 _7561;
                    {
                        if (gi.fog.z <= 0.0)
                        {
                            _7561 = paintedSky;
                        }
                        else
                        {
                            vec4 _7591 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((gi.unproject.w * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                            _7561 = (paintedSky * _7591.w) + _7591.xyz;
                        }
                    }
                    sunLight = _7561;
                }
                else
                {
                    sunLight = paintedSky;
                }
                if (_462 >= 0.999000012874603271484375)
                {
                    entryPointParam_fragmentMain = vec4(sunLight, 1.0);
                }
                else
                {
                    vec2 ndc = (input_uv * 2.0) - vec2(1.0);
                    vec3 _594 = normalize((vec4(normalize(vec3(ndc.x / gi.unproject.x, (-ndc.y) / gi.unproject.y, 1.0)), 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz);
                    uint _7600 = uvec2(textureSize(_22246, 0)).y;
                    float _7622 = acos(clamp(sqrt(max(0.0, (gi.giParams.w * gi.giParams.w) - 40449600.0)) / gi.giParams.w, -1.0, 1.0));
                    float _7623 = 3.1415927410125732421875 - _7622;
                    float _7626 = acos(clamp(_594.z, -1.0, 1.0));
                    float _7612;
                    if (_7626 < _7623)
                    {
                        _7612 = (1.0 - sqrt(max(0.0, 1.0 - (_7626 / _7623)))) * 0.5;
                    }
                    else
                    {
                        _7612 = (sqrt(max(0.0, (_7626 - _7623) / max(_7622, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                    }
                    float _7646 = atan(_594.y, _594.x);
                    float _7613;
                    if (_7646 < 0.0)
                    {
                        _7613 = _7646 + 6.283185482025146484375;
                    }
                    else
                    {
                        _7613 = _7646;
                    }
                    vec2 _7655 = vec2(_7613 * 0.15915493667125701904296875, _7612);
                    float _7609 = float(_7600);
                    _7655.y = min(_7655.y, (floor(_7609 * 0.5) - 1.0) / max(_7609 - 1.0, 1.0));
                    uvec2 _7674 = uvec2(textureSize(_22246, 0));
                    vec2 _7681 = vec2(float(_7674.x), float(_7674.y));
                    float _738 = 2.0 * _7510;
                    float sunPixelAngle = _738 / max(gi.unproject.x, 9.9999997473787516355514526367188e-05);
                    vec3 _751 = normalize((vec4(light.sunDirectionModel.xyz, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz);
                    vec3 _7698;
                    {
                        float _7703 = dot(_594, _751);
                        bool _7699;
                        if (_7703 <= 0.999000012874603271484375)
                        {
                            _7699 = true;
                        }
                        else
                        {
                            _7699 = _751.z <= (-0.0199999995529651641845703125);
                        }
                        if (_7699)
                        {
                            _7698 = vec3(0.0);
                        }
                        else
                        {
                            float _7714 = acos(clamp(_7703, 0.0, 1.0));
                            float _7715 = max(0.0046799997799098491668701171875, sunPixelAngle);
                            float _7716 = sunPixelAngle * 0.5;
                            float _7720 = 1.0 - smoothstep(_7715 - _7716, _7715 + _7716, _7714);
                            if (_7720 <= 0.0)
                            {
                                _7698 = vec3(0.0);
                            }
                            else
                            {
                                float _7725 = clamp(_7714 / _7715, 0.0, 1.0);
                                _7698 = min((light.sunColourScale.xyz * light.sunColourScale.w) / vec3(max(6.283185482025146484375 * (1.0 - cos(_7715)), 9.9999999392252902907785028219223e-09)), vec3(4000.0)) * ((0.4000000059604644775390625 + (0.60000002384185791015625 * sqrt(max(1.0 - (_7725 * _7725), 0.0)))) * _7720);
                            }
                        }
                    }
                    vec3 background = textureLod(_22248, (_7655 * ((_7681 - vec2(1.0)) / _7681)) + (vec2(0.5) / _7681), 0.0).xyz + _7698;
                    if (light.stars.x > 0.0)
                    {
                        lampGridded = true;
                    }
                    else
                    {
                        lampGridded = light.moon.w > 0.0;
                    }
                    if (lampGridded)
                    {
                        float pixelAngle = _738 / max(gi.unproject.x, 9.9999997473787516355514526367188e-05);
                        vec3 _847 = normalize(light.moon.xyz);
                        vec3 _7744;
                        {
                            vec3 _7749 = vec3(0.0, 0.0, gi.giParams.w);
                            vec2 _7773;
                            {
                                float _7777 = dot(_594, _594);
                                float _7778 = dot(_7749, _594);
                                float _7786 = (4.0 * (_7778 * _7778)) - ((4.0 * _7777) * (dot(_7749, _7749) - 40449600.0));
                                if (_7786 < 0.0)
                                {
                                    _7773 = vec2(-1.0);
                                }
                                else
                                {
                                    float _7790 = sqrt(_7786);
                                    float _7791 = _7778 * (-2.0);
                                    float _7793 = 2.0 * _7777;
                                    _7773 = vec2((_7791 - _7790) / _7793, (_7791 + _7790) / _7793);
                                }
                            }
                            bool _7745;
                            if (_7773.x > 0.0)
                            {
                                _7745 = true;
                            }
                            else
                            {
                                _7745 = _7773.y > 0.0;
                            }
                            if (_7745)
                            {
                                _7744 = vec3(0.0);
                            }
                            else
                            {
                                float _7761 = _594.z;
                                float _7803 = gi.giParams.w * gi.giParams.w;
                                float _7806 = sqrt(max(0.0, _7803 - 40449600.0));
                                vec3 _7768 = textureLod(_22250, vec2((max(0.0, ((-gi.giParams.w) * _7761) + sqrt(max(0.0, (_7803 * ((_7761 * _7761) - 1.0)) + 41216400.0))) - (6420.0 - gi.giParams.w)) / ((-5544.3291015625) + (_7806 + gi.giParams.w)), _7806 * 0.001141981221735477447509765625), 0.0).xyz;
                                _7744 = _7768 * _7768;
                            }
                        }
                        float _7832 = clamp(1.0 - light.stars.y, 0.0, 1.0);
                        bool _7827;
                        if (light.stars.x > 0.0)
                        {
                            _7827 = _7832 > 0.0;
                        }
                        else
                        {
                            _7827 = false;
                        }
                        vec3 _7828;
                        if (_7827)
                        {
                            vec3 _7948 = _847 - (vec3(0.0, 0.62000000476837158203125, 0.785000026226043701171875) * dot(_847, vec3(0.0, 0.62000000476837158203125, 0.785000026226043701171875)));
                            float _7949 = length(_7948);
                            vec3 _7943;
                            if (_7949 > 9.9999997473787516355514526367188e-05)
                            {
                                _7943 = _7948 / vec3(_7949);
                            }
                            else
                            {
                                _7943 = vec3(1.0, 0.0, 0.0);
                            }
                            vec3 _7962 = vec3(dot(_594, _7943), dot(_594, cross(vec3(0.0, 0.62000000476837158203125, 0.785000026226043701171875), _7943)), dot(_594, vec3(0.0, 0.62000000476837158203125, 0.785000026226043701171875)));
                            float _7847 = 0.3499999940395355224609375 + (0.64999997615814208984375 * clamp(1.0 - (_594.z * 2.5), 0.0, 1.0));
                            vec3 _7964;
                            {
                                vec2 _7965;
                                uint _8033;
                                {
                                    vec3 _8039 = abs(_7962);
                                    float _8040 = _8039.x;
                                    float _8041 = _8039.y;
                                    bool _8034;
                                    if (_8040 >= _8041)
                                    {
                                        _8034 = _8040 >= _8039.z;
                                    }
                                    else
                                    {
                                        _8034 = false;
                                    }
                                    uint _8035;
                                    if (_8034)
                                    {
                                        _7965 = _7962.yz / vec2(_8040);
                                        if (_7962.x > 0.0)
                                        {
                                            _8035 = 0u;
                                        }
                                        else
                                        {
                                            _8035 = 1u;
                                        }
                                        _8033 = _8035;
                                    }
                                    else
                                    {
                                        float _8060 = _8039.z;
                                        if (_8041 >= _8060)
                                        {
                                            _7965 = _7962.xz / vec2(_8041);
                                            if (_7962.y > 0.0)
                                            {
                                                _8035 = 2u;
                                            }
                                            else
                                            {
                                                _8035 = 3u;
                                            }
                                            _8033 = _8035;
                                        }
                                        else
                                        {
                                            _7965 = _7962.xy / vec2(_8060);
                                            if (_7962.z > 0.0)
                                            {
                                                _8035 = 4u;
                                            }
                                            else
                                            {
                                                _8035 = 5u;
                                            }
                                            _8033 = _8035;
                                        }
                                    }
                                }
                                vec2 _7975 = floor(((_7965 * 0.5) + vec2(0.5)) * 55.0);
                                uvec3 _7982 = uvec3(uint(_7975.x), uint(_7975.y), (_8033 * 7919u) + 17u);
                                uvec3 _8095 = (_7982 * uvec3(1664525u)) + uvec3(1013904223u);
                                _8095.x = _8095.x + (_8095.y * _8095.z);
                                _8095.y = _8095.y + (_8095.z * _8095.x);
                                _8095.z = _8095.z + (_8095.x * _8095.y);
                                uvec3 _8122 = _8095 ^ (_8095 >> uvec3(16u));
                                _8122.x = _8122.x + (_8122.y * _8122.z);
                                _8122.y = _8122.y + (_8122.z * _8122.x);
                                _8122.z = _8122.z + (_8122.x * _8122.y);
                                vec3 _8088 = vec3(_8122) * 2.3283064365386962890625e-10;
                                if (_8088.z > 0.5)
                                {
                                    _7964 = vec3(0.0);
                                }
                                else
                                {
                                    uvec3 _8154 = ((_7982 + uvec3(101u, 211u, 307u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                    _8154.x = _8154.x + (_8154.y * _8154.z);
                                    _8154.y = _8154.y + (_8154.z * _8154.x);
                                    _8154.z = _8154.z + (_8154.x * _8154.y);
                                    uvec3 _8181 = _8154 ^ (_8154 >> uvec3(16u));
                                    _8181.x = _8181.x + (_8181.y * _8181.z);
                                    _8181.y = _8181.y + (_8181.z * _8181.x);
                                    _8181.z = _8181.z + (_8181.x * _8181.y);
                                    vec3 _8147 = vec3(_8181) * 2.3283064365386962890625e-10;
                                    vec2 _7999 = ((((_7975 + vec2(0.25)) + (_8088.xy * 0.5)) * vec2(0.01818181760609149932861328125)) - vec2(0.5)) * 2.0;
                                    vec3 _8202;
                                    if (_8033 == 0u)
                                    {
                                        _8202 = vec3(1.0, _7999);
                                    }
                                    else
                                    {
                                        if (_8033 == 1u)
                                        {
                                            _8202 = vec3(-1.0, _7999);
                                        }
                                        else
                                        {
                                            if (_8033 == 2u)
                                            {
                                                _8202 = vec3(_7999.x, 1.0, _7999.y);
                                            }
                                            else
                                            {
                                                if (_8033 == 3u)
                                                {
                                                    _8202 = vec3(_7999.x, -1.0, _7999.y);
                                                }
                                                else
                                                {
                                                    if (_8033 == 4u)
                                                    {
                                                        _8202 = vec3(_7999, 1.0);
                                                    }
                                                    else
                                                    {
                                                        _8202 = vec3(_7999, -1.0);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    float _8002 = length(_7962 - normalize(_8202));
                                    float _8004 = max(pixelAngle * 0.60000002384185791015625, 9.9999997473787516355514526367188e-06);
                                    float _8020 = _8147.z;
                                    vec3 _8246;
                                    {
                                        if (_8020 < 0.180000007152557373046875)
                                        {
                                            _8246 = vec3(0.7200000286102294921875, 0.819999992847442626953125, 1.0);
                                        }
                                        else
                                        {
                                            if (_8020 < 0.62000000476837158203125)
                                            {
                                                _8246 = vec3(0.949999988079071044921875, 0.959999978542327880859375, 1.0);
                                            }
                                            else
                                            {
                                                if (_8020 < 0.86000001430511474609375)
                                                {
                                                    _8246 = vec3(1.0, 0.920000016689300537109375, 0.7599999904632568359375);
                                                }
                                                else
                                                {
                                                    _8246 = vec3(1.0, 0.7599999904632568359375, 0.519999980926513671875);
                                                }
                                            }
                                        }
                                    }
                                    _7964 = _8246 * (((0.014999999664723873138427734375 + (0.98500001430511474609375 * pow(_8147.x, 12.0))) * (1.0 + ((_7847 * 0.449999988079071044921875) * sin((light.stars.z * (2.0 + (6.0 * _8147.y))) + (_8020 * 60.0))))) * exp((-(_8002 * _8002)) / ((2.0 * _8004) * _8004)));
                                }
                            }
                            vec3 _8262;
                            {
                                vec2 _8263;
                                uint _8331;
                                {
                                    vec3 _8337 = abs(_7962);
                                    float _8338 = _8337.x;
                                    float _8339 = _8337.y;
                                    bool _8332;
                                    if (_8338 >= _8339)
                                    {
                                        _8332 = _8338 >= _8337.z;
                                    }
                                    else
                                    {
                                        _8332 = false;
                                    }
                                    uint _8333;
                                    if (_8332)
                                    {
                                        _8263 = _7962.yz / vec2(_8338);
                                        if (_7962.x > 0.0)
                                        {
                                            _8333 = 0u;
                                        }
                                        else
                                        {
                                            _8333 = 1u;
                                        }
                                        _8331 = _8333;
                                    }
                                    else
                                    {
                                        float _8358 = _8337.z;
                                        if (_8339 >= _8358)
                                        {
                                            _8263 = _7962.xz / vec2(_8339);
                                            if (_7962.y > 0.0)
                                            {
                                                _8333 = 2u;
                                            }
                                            else
                                            {
                                                _8333 = 3u;
                                            }
                                            _8331 = _8333;
                                        }
                                        else
                                        {
                                            _8263 = _7962.xy / vec2(_8358);
                                            if (_7962.z > 0.0)
                                            {
                                                _8333 = 4u;
                                            }
                                            else
                                            {
                                                _8333 = 5u;
                                            }
                                            _8331 = _8333;
                                        }
                                    }
                                }
                                vec2 _8273 = floor(((_8263 * 0.5) + vec2(0.5)) * 150.0);
                                uvec3 _8280 = uvec3(uint(_8273.x), uint(_8273.y), (_8331 * 7919u) + 131u);
                                uvec3 _8393 = (_8280 * uvec3(1664525u)) + uvec3(1013904223u);
                                _8393.x = _8393.x + (_8393.y * _8393.z);
                                _8393.y = _8393.y + (_8393.z * _8393.x);
                                _8393.z = _8393.z + (_8393.x * _8393.y);
                                uvec3 _8420 = _8393 ^ (_8393 >> uvec3(16u));
                                _8420.x = _8420.x + (_8420.y * _8420.z);
                                _8420.y = _8420.y + (_8420.z * _8420.x);
                                _8420.z = _8420.z + (_8420.x * _8420.y);
                                vec3 _8386 = vec3(_8420) * 2.3283064365386962890625e-10;
                                if (_8386.z > 0.300000011920928955078125)
                                {
                                    _8262 = vec3(0.0);
                                }
                                else
                                {
                                    uvec3 _8452 = ((_8280 + uvec3(101u, 211u, 307u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                    _8452.x = _8452.x + (_8452.y * _8452.z);
                                    _8452.y = _8452.y + (_8452.z * _8452.x);
                                    _8452.z = _8452.z + (_8452.x * _8452.y);
                                    uvec3 _8479 = _8452 ^ (_8452 >> uvec3(16u));
                                    _8479.x = _8479.x + (_8479.y * _8479.z);
                                    _8479.y = _8479.y + (_8479.z * _8479.x);
                                    _8479.z = _8479.z + (_8479.x * _8479.y);
                                    vec3 _8445 = vec3(_8479) * 2.3283064365386962890625e-10;
                                    vec2 _8297 = ((((_8273 + vec2(0.25)) + (_8386.xy * 0.5)) * vec2(0.006666666828095912933349609375)) - vec2(0.5)) * 2.0;
                                    vec3 _8500;
                                    if (_8331 == 0u)
                                    {
                                        _8500 = vec3(1.0, _8297);
                                    }
                                    else
                                    {
                                        if (_8331 == 1u)
                                        {
                                            _8500 = vec3(-1.0, _8297);
                                        }
                                        else
                                        {
                                            if (_8331 == 2u)
                                            {
                                                _8500 = vec3(_8297.x, 1.0, _8297.y);
                                            }
                                            else
                                            {
                                                if (_8331 == 3u)
                                                {
                                                    _8500 = vec3(_8297.x, -1.0, _8297.y);
                                                }
                                                else
                                                {
                                                    if (_8331 == 4u)
                                                    {
                                                        _8500 = vec3(_8297, 1.0);
                                                    }
                                                    else
                                                    {
                                                        _8500 = vec3(_8297, -1.0);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    float _8300 = length(_7962 - normalize(_8500));
                                    float _8302 = max(pixelAngle * 0.60000002384185791015625, 9.9999997473787516355514526367188e-06);
                                    float _8318 = _8445.z;
                                    vec3 _8544;
                                    {
                                        if (_8318 < 0.180000007152557373046875)
                                        {
                                            _8544 = vec3(0.7200000286102294921875, 0.819999992847442626953125, 1.0);
                                        }
                                        else
                                        {
                                            if (_8318 < 0.62000000476837158203125)
                                            {
                                                _8544 = vec3(0.949999988079071044921875, 0.959999978542327880859375, 1.0);
                                            }
                                            else
                                            {
                                                if (_8318 < 0.86000001430511474609375)
                                                {
                                                    _8544 = vec3(1.0, 0.920000016689300537109375, 0.7599999904632568359375);
                                                }
                                                else
                                                {
                                                    _8544 = vec3(1.0, 0.7599999904632568359375, 0.519999980926513671875);
                                                }
                                            }
                                        }
                                    }
                                    _8262 = _8544 * (((0.014999999664723873138427734375 + (0.98500001430511474609375 * pow(_8445.x, 12.0))) * (1.0 + ((_7847 * 0.449999988079071044921875) * sin((light.stars.z * (2.0 + (6.0 * _8445.y))) + (_8318 * 60.0))))) * exp((-(_8300 * _8300)) / ((2.0 * _8302) * _8302)));
                                }
                            }
                            float _7853 = dot(_7962, normalize(vec3(0.4600000083446502685546875, -0.519999980926513671875, 0.7200000286102294921875)));
                            vec3 _7858 = _7962 * 9.0;
                            vec3 _8561 = floor(_7858);
                            vec3 _8562 = _7858 - _8561;
                            vec3 _8567 = (_8562 * _8562) * (vec3(3.0) - (_8562 * 2.0));
                            uvec3 _8570 = uvec3(ivec3(_8561) + ivec3(4096));
                            uvec3 _8615 = (_8570 * uvec3(1664525u)) + uvec3(1013904223u);
                            _8615.x = _8615.x + (_8615.y * _8615.z);
                            _8615.y = _8615.y + (_8615.z * _8615.x);
                            _8615.z = _8615.z + (_8615.x * _8615.y);
                            uvec3 _8642 = _8615 ^ (_8615 >> uvec3(16u));
                            uvec3 _21654;
                            _21654.x = _8642.x + (_8642.y * _8642.z);
                            uvec3 _21657 = _21654;
                            _21657.y = _21654.y + (_21654.z * _21654.x);
                            uvec3 _21660 = _21654;
                            _21660.z = _21654.z + (_21654.x * _21654.y);
                            uvec3 _8674 = ((_8570 + uvec3(1u, 0u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8674.x = _8674.x + (_8674.y * _8674.z);
                            _8674.y = _8674.y + (_8674.z * _8674.x);
                            _8674.z = _8674.z + (_8674.x * _8674.y);
                            uvec3 _8701 = _8674 ^ (_8674 >> uvec3(16u));
                            uvec3 _21672;
                            _21672.x = _8701.x + (_8701.y * _8701.z);
                            uvec3 _21675 = _21672;
                            _21675.y = _21672.y + (_21672.z * _21672.x);
                            uvec3 _21678 = _21672;
                            _21678.z = _21672.z + (_21672.x * _21672.y);
                            uvec3 _8733 = ((_8570 + uvec3(0u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8733.x = _8733.x + (_8733.y * _8733.z);
                            _8733.y = _8733.y + (_8733.z * _8733.x);
                            _8733.z = _8733.z + (_8733.x * _8733.y);
                            uvec3 _8760 = _8733 ^ (_8733 >> uvec3(16u));
                            uvec3 _21690;
                            _21690.x = _8760.x + (_8760.y * _8760.z);
                            uvec3 _21693 = _21690;
                            _21693.y = _21690.y + (_21690.z * _21690.x);
                            uvec3 _21696 = _21690;
                            _21696.z = _21690.z + (_21690.x * _21690.y);
                            uvec3 _8792 = ((_8570 + uvec3(1u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8792.x = _8792.x + (_8792.y * _8792.z);
                            _8792.y = _8792.y + (_8792.z * _8792.x);
                            _8792.z = _8792.z + (_8792.x * _8792.y);
                            uvec3 _8819 = _8792 ^ (_8792 >> uvec3(16u));
                            uvec3 _21708;
                            _21708.x = _8819.x + (_8819.y * _8819.z);
                            uvec3 _21711 = _21708;
                            _21711.y = _21708.y + (_21708.z * _21708.x);
                            uvec3 _21714 = _21708;
                            _21714.z = _21708.z + (_21708.x * _21708.y);
                            uvec3 _8851 = ((_8570 + uvec3(0u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8851.x = _8851.x + (_8851.y * _8851.z);
                            _8851.y = _8851.y + (_8851.z * _8851.x);
                            _8851.z = _8851.z + (_8851.x * _8851.y);
                            uvec3 _8878 = _8851 ^ (_8851 >> uvec3(16u));
                            uvec3 _21726;
                            _21726.x = _8878.x + (_8878.y * _8878.z);
                            uvec3 _21729 = _21726;
                            _21729.y = _21726.y + (_21726.z * _21726.x);
                            uvec3 _21732 = _21726;
                            _21732.z = _21726.z + (_21726.x * _21726.y);
                            uvec3 _8910 = ((_8570 + uvec3(1u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8910.x = _8910.x + (_8910.y * _8910.z);
                            _8910.y = _8910.y + (_8910.z * _8910.x);
                            _8910.z = _8910.z + (_8910.x * _8910.y);
                            uvec3 _8937 = _8910 ^ (_8910 >> uvec3(16u));
                            uvec3 _21744;
                            _21744.x = _8937.x + (_8937.y * _8937.z);
                            uvec3 _21747 = _21744;
                            _21747.y = _21744.y + (_21744.z * _21744.x);
                            uvec3 _21750 = _21744;
                            _21750.z = _21744.z + (_21744.x * _21744.y);
                            uvec3 _8969 = ((_8570 + uvec3(0u, 1u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8969.x = _8969.x + (_8969.y * _8969.z);
                            _8969.y = _8969.y + (_8969.z * _8969.x);
                            _8969.z = _8969.z + (_8969.x * _8969.y);
                            uvec3 _8996 = _8969 ^ (_8969 >> uvec3(16u));
                            uvec3 _21762;
                            _21762.x = _8996.x + (_8996.y * _8996.z);
                            uvec3 _21765 = _21762;
                            _21765.y = _21762.y + (_21762.z * _21762.x);
                            uvec3 _21768 = _21762;
                            _21768.z = _21762.z + (_21762.x * _21762.y);
                            uvec3 _9028 = ((_8570 + uvec3(1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9028.x = _9028.x + (_9028.y * _9028.z);
                            _9028.y = _9028.y + (_9028.z * _9028.x);
                            _9028.z = _9028.z + (_9028.x * _9028.y);
                            uvec3 _9055 = _9028 ^ (_9028 >> uvec3(16u));
                            uvec3 _21780;
                            _21780.x = _9055.x + (_9055.y * _9055.z);
                            uvec3 _21783 = _21780;
                            _21783.y = _21780.y + (_21780.z * _21780.x);
                            uvec3 _21786 = _21780;
                            _21786.z = _21780.z + (_21780.x * _21780.y);
                            float _8594 = _8567.x;
                            float _8599 = _8567.y;
                            vec3 _7861 = _7962 * 23.0;
                            vec3 _9078 = floor(_7861);
                            vec3 _9079 = _7861 - _9078;
                            vec3 _9084 = (_9079 * _9079) * (vec3(3.0) - (_9079 * 2.0));
                            uvec3 _9087 = uvec3(ivec3(_9078) + ivec3(4096));
                            uvec3 _9132 = (_9087 * uvec3(1664525u)) + uvec3(1013904223u);
                            _9132.x = _9132.x + (_9132.y * _9132.z);
                            _9132.y = _9132.y + (_9132.z * _9132.x);
                            _9132.z = _9132.z + (_9132.x * _9132.y);
                            uvec3 _9159 = _9132 ^ (_9132 >> uvec3(16u));
                            uvec3 _21798;
                            _21798.x = _9159.x + (_9159.y * _9159.z);
                            uvec3 _21801 = _21798;
                            _21801.y = _21798.y + (_21798.z * _21798.x);
                            uvec3 _21804 = _21798;
                            _21804.z = _21798.z + (_21798.x * _21798.y);
                            uvec3 _9191 = ((_9087 + uvec3(1u, 0u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9191.x = _9191.x + (_9191.y * _9191.z);
                            _9191.y = _9191.y + (_9191.z * _9191.x);
                            _9191.z = _9191.z + (_9191.x * _9191.y);
                            uvec3 _9218 = _9191 ^ (_9191 >> uvec3(16u));
                            uvec3 _21816;
                            _21816.x = _9218.x + (_9218.y * _9218.z);
                            uvec3 _21819 = _21816;
                            _21819.y = _21816.y + (_21816.z * _21816.x);
                            uvec3 _21822 = _21816;
                            _21822.z = _21816.z + (_21816.x * _21816.y);
                            uvec3 _9250 = ((_9087 + uvec3(0u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9250.x = _9250.x + (_9250.y * _9250.z);
                            _9250.y = _9250.y + (_9250.z * _9250.x);
                            _9250.z = _9250.z + (_9250.x * _9250.y);
                            uvec3 _9277 = _9250 ^ (_9250 >> uvec3(16u));
                            uvec3 _21834;
                            _21834.x = _9277.x + (_9277.y * _9277.z);
                            uvec3 _21837 = _21834;
                            _21837.y = _21834.y + (_21834.z * _21834.x);
                            uvec3 _21840 = _21834;
                            _21840.z = _21834.z + (_21834.x * _21834.y);
                            uvec3 _9309 = ((_9087 + uvec3(1u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9309.x = _9309.x + (_9309.y * _9309.z);
                            _9309.y = _9309.y + (_9309.z * _9309.x);
                            _9309.z = _9309.z + (_9309.x * _9309.y);
                            uvec3 _9336 = _9309 ^ (_9309 >> uvec3(16u));
                            uvec3 _21852;
                            _21852.x = _9336.x + (_9336.y * _9336.z);
                            uvec3 _21855 = _21852;
                            _21855.y = _21852.y + (_21852.z * _21852.x);
                            uvec3 _21858 = _21852;
                            _21858.z = _21852.z + (_21852.x * _21852.y);
                            uvec3 _9368 = ((_9087 + uvec3(0u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9368.x = _9368.x + (_9368.y * _9368.z);
                            _9368.y = _9368.y + (_9368.z * _9368.x);
                            _9368.z = _9368.z + (_9368.x * _9368.y);
                            uvec3 _9395 = _9368 ^ (_9368 >> uvec3(16u));
                            uvec3 _21870;
                            _21870.x = _9395.x + (_9395.y * _9395.z);
                            uvec3 _21873 = _21870;
                            _21873.y = _21870.y + (_21870.z * _21870.x);
                            uvec3 _21876 = _21870;
                            _21876.z = _21870.z + (_21870.x * _21870.y);
                            uvec3 _9427 = ((_9087 + uvec3(1u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9427.x = _9427.x + (_9427.y * _9427.z);
                            _9427.y = _9427.y + (_9427.z * _9427.x);
                            _9427.z = _9427.z + (_9427.x * _9427.y);
                            uvec3 _9454 = _9427 ^ (_9427 >> uvec3(16u));
                            uvec3 _21888;
                            _21888.x = _9454.x + (_9454.y * _9454.z);
                            uvec3 _21891 = _21888;
                            _21891.y = _21888.y + (_21888.z * _21888.x);
                            uvec3 _21894 = _21888;
                            _21894.z = _21888.z + (_21888.x * _21888.y);
                            uvec3 _9486 = ((_9087 + uvec3(0u, 1u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9486.x = _9486.x + (_9486.y * _9486.z);
                            _9486.y = _9486.y + (_9486.z * _9486.x);
                            _9486.z = _9486.z + (_9486.x * _9486.y);
                            uvec3 _9513 = _9486 ^ (_9486 >> uvec3(16u));
                            uvec3 _21906;
                            _21906.x = _9513.x + (_9513.y * _9513.z);
                            uvec3 _21909 = _21906;
                            _21909.y = _21906.y + (_21906.z * _21906.x);
                            uvec3 _21912 = _21906;
                            _21912.z = _21906.z + (_21906.x * _21906.y);
                            uvec3 _9545 = ((_9087 + uvec3(1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9545.x = _9545.x + (_9545.y * _9545.z);
                            _9545.y = _9545.y + (_9545.z * _9545.x);
                            _9545.z = _9545.z + (_9545.x * _9545.y);
                            uvec3 _9572 = _9545 ^ (_9545 >> uvec3(16u));
                            uvec3 _21924;
                            _21924.x = _9572.x + (_9572.y * _9572.z);
                            uvec3 _21927 = _21924;
                            _21927.y = _21924.y + (_21924.z * _21924.x);
                            uvec3 _21930 = _21924;
                            _21930.z = _21924.z + (_21924.x * _21924.y);
                            float _9111 = _9084.x;
                            float _9116 = _9084.y;
                            vec3 _7866 = (_7962 * 14.0) + vec3(3.099999904632568359375, 7.69999980926513671875, 1.2999999523162841796875);
                            vec3 _9595 = floor(_7866);
                            vec3 _9596 = _7866 - _9595;
                            vec3 _9601 = (_9596 * _9596) * (vec3(3.0) - (_9596 * 2.0));
                            uvec3 _9604 = uvec3(ivec3(_9595) + ivec3(4096));
                            uvec3 _9649 = (_9604 * uvec3(1664525u)) + uvec3(1013904223u);
                            _9649.x = _9649.x + (_9649.y * _9649.z);
                            _9649.y = _9649.y + (_9649.z * _9649.x);
                            _9649.z = _9649.z + (_9649.x * _9649.y);
                            uvec3 _9676 = _9649 ^ (_9649 >> uvec3(16u));
                            uvec3 _21942;
                            _21942.x = _9676.x + (_9676.y * _9676.z);
                            uvec3 _21945 = _21942;
                            _21945.y = _21942.y + (_21942.z * _21942.x);
                            uvec3 _21948 = _21942;
                            _21948.z = _21942.z + (_21942.x * _21942.y);
                            uvec3 _9708 = ((_9604 + uvec3(1u, 0u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9708.x = _9708.x + (_9708.y * _9708.z);
                            _9708.y = _9708.y + (_9708.z * _9708.x);
                            _9708.z = _9708.z + (_9708.x * _9708.y);
                            uvec3 _9735 = _9708 ^ (_9708 >> uvec3(16u));
                            uvec3 _21960;
                            _21960.x = _9735.x + (_9735.y * _9735.z);
                            uvec3 _21963 = _21960;
                            _21963.y = _21960.y + (_21960.z * _21960.x);
                            uvec3 _21966 = _21960;
                            _21966.z = _21960.z + (_21960.x * _21960.y);
                            uvec3 _9767 = ((_9604 + uvec3(0u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9767.x = _9767.x + (_9767.y * _9767.z);
                            _9767.y = _9767.y + (_9767.z * _9767.x);
                            _9767.z = _9767.z + (_9767.x * _9767.y);
                            uvec3 _9794 = _9767 ^ (_9767 >> uvec3(16u));
                            uvec3 _21978;
                            _21978.x = _9794.x + (_9794.y * _9794.z);
                            uvec3 _21981 = _21978;
                            _21981.y = _21978.y + (_21978.z * _21978.x);
                            uvec3 _21984 = _21978;
                            _21984.z = _21978.z + (_21978.x * _21978.y);
                            uvec3 _9826 = ((_9604 + uvec3(1u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9826.x = _9826.x + (_9826.y * _9826.z);
                            _9826.y = _9826.y + (_9826.z * _9826.x);
                            _9826.z = _9826.z + (_9826.x * _9826.y);
                            uvec3 _9853 = _9826 ^ (_9826 >> uvec3(16u));
                            uvec3 _21996;
                            _21996.x = _9853.x + (_9853.y * _9853.z);
                            uvec3 _21999 = _21996;
                            _21999.y = _21996.y + (_21996.z * _21996.x);
                            uvec3 _22002 = _21996;
                            _22002.z = _21996.z + (_21996.x * _21996.y);
                            uvec3 _9885 = ((_9604 + uvec3(0u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9885.x = _9885.x + (_9885.y * _9885.z);
                            _9885.y = _9885.y + (_9885.z * _9885.x);
                            _9885.z = _9885.z + (_9885.x * _9885.y);
                            uvec3 _9912 = _9885 ^ (_9885 >> uvec3(16u));
                            uvec3 _22014;
                            _22014.x = _9912.x + (_9912.y * _9912.z);
                            uvec3 _22017 = _22014;
                            _22017.y = _22014.y + (_22014.z * _22014.x);
                            uvec3 _22020 = _22014;
                            _22020.z = _22014.z + (_22014.x * _22014.y);
                            uvec3 _9944 = ((_9604 + uvec3(1u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9944.x = _9944.x + (_9944.y * _9944.z);
                            _9944.y = _9944.y + (_9944.z * _9944.x);
                            _9944.z = _9944.z + (_9944.x * _9944.y);
                            uvec3 _9971 = _9944 ^ (_9944 >> uvec3(16u));
                            uvec3 _22032;
                            _22032.x = _9971.x + (_9971.y * _9971.z);
                            uvec3 _22035 = _22032;
                            _22035.y = _22032.y + (_22032.z * _22032.x);
                            uvec3 _22038 = _22032;
                            _22038.z = _22032.z + (_22032.x * _22032.y);
                            uvec3 _10003 = ((_9604 + uvec3(0u, 1u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _10003.x = _10003.x + (_10003.y * _10003.z);
                            _10003.y = _10003.y + (_10003.z * _10003.x);
                            _10003.z = _10003.z + (_10003.x * _10003.y);
                            uvec3 _10030 = _10003 ^ (_10003 >> uvec3(16u));
                            uvec3 _22050;
                            _22050.x = _10030.x + (_10030.y * _10030.z);
                            uvec3 _22053 = _22050;
                            _22053.y = _22050.y + (_22050.z * _22050.x);
                            uvec3 _22056 = _22050;
                            _22056.z = _22050.z + (_22050.x * _22050.y);
                            uvec3 _10062 = ((_9604 + uvec3(1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _10062.x = _10062.x + (_10062.y * _10062.z);
                            _10062.y = _10062.y + (_10062.z * _10062.x);
                            _10062.z = _10062.z + (_10062.x * _10062.y);
                            uvec3 _10089 = _10062 ^ (_10062 >> uvec3(16u));
                            uvec3 _22068;
                            _22068.x = _10089.x + (_10089.y * _10089.z);
                            uvec3 _22071 = _22068;
                            _22071.y = _22068.y + (_22068.z * _22068.x);
                            uvec3 _22074 = _22068;
                            _22074.z = _22068.z + (_22068.x * _22068.y);
                            float _9628 = _9601.x;
                            float _9633 = _9601.y;
                            float _7869 = ((0.550000011920928955078125 * mix(mix(mix((vec3(_21654) * 2.3283064365386962890625e-10).x, (vec3(_21672) * 2.3283064365386962890625e-10).x, _8594), mix((vec3(_21690) * 2.3283064365386962890625e-10).x, (vec3(_21708) * 2.3283064365386962890625e-10).x, _8594), _8599), mix(mix((vec3(_21726) * 2.3283064365386962890625e-10).x, (vec3(_21744) * 2.3283064365386962890625e-10).x, _8594), mix((vec3(_21762) * 2.3283064365386962890625e-10).x, (vec3(_21780) * 2.3283064365386962890625e-10).x, _8594), _8599), _8567.z)) + (0.449999988079071044921875 * mix(mix(mix((vec3(_21798) * 2.3283064365386962890625e-10).x, (vec3(_21816) * 2.3283064365386962890625e-10).x, _9111), mix((vec3(_21834) * 2.3283064365386962890625e-10).x, (vec3(_21852) * 2.3283064365386962890625e-10).x, _9111), _9116), mix(mix((vec3(_21870) * 2.3283064365386962890625e-10).x, (vec3(_21888) * 2.3283064365386962890625e-10).x, _9111), mix((vec3(_21906) * 2.3283064365386962890625e-10).x, (vec3(_21924) * 2.3283064365386962890625e-10).x, _9111), _9116), _9084.z))) * 1.2999999523162841796875;
                            vec3 _7881 = (((_7964 + (_8262 * 0.119999997317790985107421875)) + (vec3(0.85000002384185791015625, 0.89999997615814208984375, 1.0) * (((exp((_7853 * _7853) * (-41.322315216064453125)) * clamp(_7869 - 0.25, 0.0, 1.0)) * (1.0 - (0.60000002384185791015625 * smoothstep(0.3499999940395355224609375, 0.75, mix(mix(mix((vec3(_21942) * 2.3283064365386962890625e-10).x, (vec3(_21960) * 2.3283064365386962890625e-10).x, _9628), mix((vec3(_21978) * 2.3283064365386962890625e-10).x, (vec3(_21996) * 2.3283064365386962890625e-10).x, _9628), _9633), mix(mix((vec3(_22014) * 2.3283064365386962890625e-10).x, (vec3(_22032) * 2.3283064365386962890625e-10).x, _9628), mix((vec3(_22050) * 2.3283064365386962890625e-10).x, (vec3(_22068) * 2.3283064365386962890625e-10).x, _9628), _9633), _9601.z))))) * 0.01200000010430812835693359375))) * light.stars.x) * (_7832 * _7832);
                            _7828 = _7881;
                        }
                        else
                        {
                            _7828 = vec3(0.0);
                        }
                        if (light.moon.w > 0.0)
                        {
                            float _7885 = dot(_594, _847);
                            float _7889 = sqrt(max(2.0 - (2.0 * _7885), 0.0));
                            float _7890 = max(pixelAngle, 0.0005249999812804162502288818359375);
                            float _7894 = 1.0 - smoothstep(0.010499999858438968658447265625 - _7890, 0.010499999858438968658447265625 + _7890, _7889);
                            if (_7894 > 0.0)
                            {
                                float _7898 = clamp(_7889 * 95.23809814453125, 0.0, 1.0);
                                vec3 _7909 = (((_594 - _847) * vec3(95.23809814453125)) * 1.60000002384185791015625) + vec3(11.0, 5.0, 2.0);
                                vec3 _10112 = floor(_7909);
                                vec3 _10113 = _7909 - _10112;
                                vec3 _10118 = (_10113 * _10113) * (vec3(3.0) - (_10113 * 2.0));
                                uvec3 _10121 = uvec3(ivec3(_10112) + ivec3(4096));
                                uvec3 _10166 = (_10121 * uvec3(1664525u)) + uvec3(1013904223u);
                                _10166.x = _10166.x + (_10166.y * _10166.z);
                                _10166.y = _10166.y + (_10166.z * _10166.x);
                                _10166.z = _10166.z + (_10166.x * _10166.y);
                                uvec3 _10193 = _10166 ^ (_10166 >> uvec3(16u));
                                uvec3 _22086;
                                _22086.x = _10193.x + (_10193.y * _10193.z);
                                uvec3 _22089 = _22086;
                                _22089.y = _22086.y + (_22086.z * _22086.x);
                                uvec3 _22092 = _22086;
                                _22092.z = _22086.z + (_22086.x * _22086.y);
                                uvec3 _10225 = ((_10121 + uvec3(1u, 0u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10225.x = _10225.x + (_10225.y * _10225.z);
                                _10225.y = _10225.y + (_10225.z * _10225.x);
                                _10225.z = _10225.z + (_10225.x * _10225.y);
                                uvec3 _10252 = _10225 ^ (_10225 >> uvec3(16u));
                                uvec3 _22104;
                                _22104.x = _10252.x + (_10252.y * _10252.z);
                                uvec3 _22107 = _22104;
                                _22107.y = _22104.y + (_22104.z * _22104.x);
                                uvec3 _22110 = _22104;
                                _22110.z = _22104.z + (_22104.x * _22104.y);
                                uvec3 _10284 = ((_10121 + uvec3(0u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10284.x = _10284.x + (_10284.y * _10284.z);
                                _10284.y = _10284.y + (_10284.z * _10284.x);
                                _10284.z = _10284.z + (_10284.x * _10284.y);
                                uvec3 _10311 = _10284 ^ (_10284 >> uvec3(16u));
                                uvec3 _22122;
                                _22122.x = _10311.x + (_10311.y * _10311.z);
                                uvec3 _22125 = _22122;
                                _22125.y = _22122.y + (_22122.z * _22122.x);
                                uvec3 _22128 = _22122;
                                _22128.z = _22122.z + (_22122.x * _22122.y);
                                uvec3 _10343 = ((_10121 + uvec3(1u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10343.x = _10343.x + (_10343.y * _10343.z);
                                _10343.y = _10343.y + (_10343.z * _10343.x);
                                _10343.z = _10343.z + (_10343.x * _10343.y);
                                uvec3 _10370 = _10343 ^ (_10343 >> uvec3(16u));
                                uvec3 _22140;
                                _22140.x = _10370.x + (_10370.y * _10370.z);
                                uvec3 _22143 = _22140;
                                _22143.y = _22140.y + (_22140.z * _22140.x);
                                uvec3 _22146 = _22140;
                                _22146.z = _22140.z + (_22140.x * _22140.y);
                                uvec3 _10402 = ((_10121 + uvec3(0u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10402.x = _10402.x + (_10402.y * _10402.z);
                                _10402.y = _10402.y + (_10402.z * _10402.x);
                                _10402.z = _10402.z + (_10402.x * _10402.y);
                                uvec3 _10429 = _10402 ^ (_10402 >> uvec3(16u));
                                uvec3 _22158;
                                _22158.x = _10429.x + (_10429.y * _10429.z);
                                uvec3 _22161 = _22158;
                                _22161.y = _22158.y + (_22158.z * _22158.x);
                                uvec3 _22164 = _22158;
                                _22164.z = _22158.z + (_22158.x * _22158.y);
                                uvec3 _10461 = ((_10121 + uvec3(1u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10461.x = _10461.x + (_10461.y * _10461.z);
                                _10461.y = _10461.y + (_10461.z * _10461.x);
                                _10461.z = _10461.z + (_10461.x * _10461.y);
                                uvec3 _10488 = _10461 ^ (_10461 >> uvec3(16u));
                                uvec3 _22176;
                                _22176.x = _10488.x + (_10488.y * _10488.z);
                                uvec3 _22179 = _22176;
                                _22179.y = _22176.y + (_22176.z * _22176.x);
                                uvec3 _22182 = _22176;
                                _22182.z = _22176.z + (_22176.x * _22176.y);
                                uvec3 _10520 = ((_10121 + uvec3(0u, 1u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10520.x = _10520.x + (_10520.y * _10520.z);
                                _10520.y = _10520.y + (_10520.z * _10520.x);
                                _10520.z = _10520.z + (_10520.x * _10520.y);
                                uvec3 _10547 = _10520 ^ (_10520 >> uvec3(16u));
                                uvec3 _22194;
                                _22194.x = _10547.x + (_10547.y * _10547.z);
                                uvec3 _22197 = _22194;
                                _22197.y = _22194.y + (_22194.z * _22194.x);
                                uvec3 _22200 = _22194;
                                _22200.z = _22194.z + (_22194.x * _22194.y);
                                uvec3 _10579 = ((_10121 + uvec3(1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10579.x = _10579.x + (_10579.y * _10579.z);
                                _10579.y = _10579.y + (_10579.z * _10579.x);
                                _10579.z = _10579.z + (_10579.x * _10579.y);
                                uvec3 _10606 = _10579 ^ (_10579 >> uvec3(16u));
                                uvec3 _22212;
                                _22212.x = _10606.x + (_10606.y * _10606.z);
                                uvec3 _22215 = _22212;
                                _22215.y = _22212.y + (_22212.z * _22212.x);
                                uvec3 _22218 = _22212;
                                _22218.z = _22212.z + (_22212.x * _22212.y);
                                float _10145 = _10118.x;
                                float _10150 = _10118.y;
                                vec3 _7921 = vec3(1.0, 0.980000019073486328125, 0.939999997615814208984375) * ((((light.moon.w * _7894) * (0.62000000476837158203125 + (0.37999999523162841796875 * sqrt(max(1.0 - (_7898 * _7898), 0.0))))) * (1.0 - (0.2800000011920928955078125 * smoothstep(0.449999988079071044921875, 0.800000011920928955078125, mix(mix(mix((vec3(_22086) * 2.3283064365386962890625e-10).x, (vec3(_22104) * 2.3283064365386962890625e-10).x, _10145), mix((vec3(_22122) * 2.3283064365386962890625e-10).x, (vec3(_22140) * 2.3283064365386962890625e-10).x, _10145), _10150), mix(mix((vec3(_22158) * 2.3283064365386962890625e-10).x, (vec3(_22176) * 2.3283064365386962890625e-10).x, _10145), mix((vec3(_22194) * 2.3283064365386962890625e-10).x, (vec3(_22212) * 2.3283064365386962890625e-10).x, _10145), _10150), _10118.z))))) * clamp(1.0 - (light.stars.y * 1.5), 0.0, 1.0));
                                _7828 += _7921;
                            }
                            float _7925 = clamp(_7885, 0.0, 1.0);
                            _7828 += ((vec3(0.819999992847442626953125, 0.87999999523162841796875, 1.0) * light.moon.w) * ((((pow(_7925, 6000.0) * 0.006000000052154064178466796875) * _7832) + (pow(_7925, 180.0) * 0.0003000000142492353916168212890625)) + ((pow(_7925, 18.0) * 0.000600000028498470783233642578125) * light.stars.y)));
                        }
                        lampLight = background + (_7828 * _7744);
                    }
                    else
                    {
                        lampLight = background;
                    }
                    vec3 _10628;
                    {
                        if (gi.fog.z <= 0.0)
                        {
                            _10628 = lampLight;
                        }
                        else
                        {
                            vec4 _10658 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((gi.unproject.w * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                            _10628 = (lampLight * _10658.w) + _10658.xyz;
                        }
                    }
                    entryPointParam_fragmentMain = vec4(mix(_10628, sunLight, vec3(_462)), 1.0);
                }
            }
        }
        else
        {
            vec4 _90;
            if ((int((_7527.w * 255.0) + 0.5) & 15) == 0)
            {
                if (debugView != 0)
                {
                    lampGridded = debugView != 11;
                }
                else
                {
                    lampGridded = false;
                }
                if (lampGridded)
                {
                    if (debugView == 1)
                    {
                        _90 = vec4(albedo, 1.0);
                    }
                    else
                    {
                        _90 = vec4(0.0, 0.0, 0.0, 1.0);
                    }
                    entryPointParam_fragmentMain = _90;
                }
                else
                {
                    float _10678 = (_7527.y * 255.0) - 128.0;
                    float _10673;
                    if (_10678 > 0.5)
                    {
                        _10673 = _10678 * 0.0625;
                    }
                    else
                    {
                        _10673 = 1.0;
                    }
                    vec3 _1651 = albedo * _10673;
                    float _10700 = ((2.0 * gi.unproject.z) * gi.unproject.w) / ((gi.unproject.w + gi.unproject.z) - ((1.0 - (2.0 * depth)) * (gi.unproject.w - gi.unproject.z)));
                    vec2 _10703 = (input_uv * 2.0) - vec2(1.0);
                    vec3 _10717;
                    {
                        if (gi.fog.z <= 0.0)
                        {
                            _10717 = _1651;
                        }
                        else
                        {
                            vec4 _10747 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((vec3(_22226, _22226, _10700).z * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                            _10717 = (_1651 * _10747.w) + _10747.xyz;
                        }
                    }
                    entryPointParam_fragmentMain = vec4(_10717, 1.0);
                }
            }
            else
            {
                vec3 normal = normalize((texelFetch(_22253, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0).xyz * 2.0) - vec3(1.0));
                int model = int(light.sunDirectionModel.w + 0.5);
                if (debugView == 1)
                {
                    entryPointParam_fragmentMain = vec4(albedo, 1.0);
                }
                else
                {
                    if (debugView == 2)
                    {
                        entryPointParam_fragmentMain = vec4((normal * 0.5) + vec3(0.5), 1.0);
                    }
                    else
                    {
                        if (debugView == 3)
                        {
                            float _10786 = ((2.0 * gi.unproject.z) * gi.unproject.w) / ((gi.unproject.w + gi.unproject.z) - ((1.0 - (2.0 * depth)) * (gi.unproject.w - gi.unproject.z)));
                            vec2 _10789 = (input_uv * 2.0) - vec2(1.0);
                            float _1749 = pow(clamp(vec3(_22226, _22226, _10786).z * 0.0024999999441206455230712890625, 0.0, 1.0), 0.4544999897480010986328125);
                            entryPointParam_fragmentMain = vec4(_1749, _1749, _1749, 1.0);
                        }
                        else
                        {
                            if (debugView == 4)
                            {
                                entryPointParam_fragmentMain = vec4(_7527.zxw, 1.0);
                            }
                            else
                            {
                                if (debugView == 6)
                                {
                                    entryPointParam_fragmentMain = vec4(baked, 1.0);
                                }
                                else
                                {
                                    if (debugView == 7)
                                    {
                                        entryPointParam_fragmentMain = vec4(textureLod(_22255, input_uv, 0.0).xxx, 1.0);
                                    }
                                    else
                                    {
                                        if (debugView == 8)
                                        {
                                            entryPointParam_fragmentMain = vec4(textureLod(_22257, input_uv, 0.0).xyz * gi.giParams.x, 1.0);
                                        }
                                        else
                                        {
                                            if (debugView == 18)
                                            {
                                                entryPointParam_fragmentMain = vec4(_7527.zzz, 1.0);
                                            }
                                            else
                                            {
                                                if (debugView == 19)
                                                {
                                                    entryPointParam_fragmentMain = vec4(_7527.xxx, 1.0);
                                                }
                                                else
                                                {
                                                    if (debugView == 20)
                                                    {
                                                        entryPointParam_fragmentMain = vec4(_7518.www, 1.0);
                                                    }
                                                    else
                                                    {
                                                        if (debugView == 11)
                                                        {
                                                            albedo = vec3(0.180000007152557373046875);
                                                        }
                                                        if (debugView == 28)
                                                        {
                                                            float _10803;
                                                            {
                                                                if (gi.flashlight.control.x <= 0.5)
                                                                {
                                                                    _10803 = 1.0;
                                                                }
                                                                else
                                                                {
                                                                    _10803 = clamp(texelFetch(_22260, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0).x, 0.0, 1.0);
                                                                }
                                                            }
                                                            entryPointParam_fragmentMain = vec4(_10803, _10803, _10803, 1.0);
                                                        }
                                                        else
                                                        {
                                                            float _10840 = ((2.0 * gi.unproject.z) * gi.unproject.w) / ((gi.unproject.w + gi.unproject.z) - ((1.0 - (2.0 * depth)) * (gi.unproject.w - gi.unproject.z)));
                                                            vec2 _10843 = (input_uv * 2.0) - vec2(1.0);
                                                            vec3 _10855 = vec3((_10843.x * _10840) / gi.unproject.x, ((-_10843.y) * _10840) / gi.unproject.y, _10840);
                                                            vec3 _1864 = normalize((vec4(light.sunDirectionModel.xyz, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz);
                                                            float _21460 = 0.0;
                                                            float _21461 = 1.0;
                                                            vec4 _1873 = vec4(_10855, 1.0);
                                                            vec4 _1874 = _1873 * spvWorkaroundRowMajor(gi.viewToWorld);
                                                            vec3 snowRelative = _1874.xyz;
                                                            if (gi.snow0.x > 0.0)
                                                            {
                                                                lampGridded = !((int((_7527.w * 255.0) + 0.5) & 16) != 0);
                                                            }
                                                            else
                                                            {
                                                                lampGridded = false;
                                                            }
                                                            if (lampGridded)
                                                            {
                                                                float _10875 = max(gi.snow0.x, 0.0);
                                                                float _10879 = max(gi.snow0.y, 0.0);
                                                                vec2 _21465 = gi.camera.xy;
                                                                float _21466 = _10875;
                                                                float _21252 = gi.shelterMap1.y;
                                                                float _21253 = gi.shelterMap1.z;
                                                                vec2 _21248 = gi.snow3.xy;
                                                                float _21249 = gi.snow3.z;
                                                                float _21250 = gi.snow3.w;
                                                                float _21251 = gi.snow1.z;
                                                                vec2 _21254 = vec2(gi.snow1.w, gi.snow1.w);
                                                                bool _11040;
                                                                if (gi.wetness1.w > 0.5)
                                                                {
                                                                    _11040 = gi.snow1.w > 0.0;
                                                                }
                                                                else
                                                                {
                                                                    _11040 = false;
                                                                }
                                                                float _11041;
                                                                if (_11040)
                                                                {
                                                                    _11041 = 1.0;
                                                                }
                                                                else
                                                                {
                                                                    _11041 = 0.0;
                                                                }
                                                                bool _10889;
                                                                vec2 _21298;
                                                                float _21299;
                                                                float _21300;
                                                                float _21301;
                                                                float _21302;
                                                                float _21303;
                                                                if (_11041 > 0.5)
                                                                {
                                                                    vec2 _10915 = ((_1874.xy + gi.camera.xy) - _21248) * _21249;
                                                                    if (all(greaterThan(_10915, vec2(2.0))))
                                                                    {
                                                                        _10889 = all(lessThan(_10915, _21254 - vec2(2.0)));
                                                                    }
                                                                    else
                                                                    {
                                                                        _10889 = false;
                                                                    }
                                                                    if (_10889)
                                                                    {
                                                                        _21298 = _21248;
                                                                        _21299 = _21249;
                                                                        _21300 = _21250;
                                                                        _21301 = _21251;
                                                                        _21302 = _21252;
                                                                        _21303 = _21253;
                                                                    }
                                                                    else
                                                                    {
                                                                        _21298 = gi.shelterMap0.xy;
                                                                        _21299 = gi.shelterMap0.z;
                                                                        _21300 = gi.shelterMap0.w;
                                                                        _21301 = gi.shelterMap1.x;
                                                                        _21302 = gi.shelterMap1.y;
                                                                        _21303 = gi.shelterMap1.z;
                                                                    }
                                                                }
                                                                else
                                                                {
                                                                    _21298 = gi.shelterMap0.xy;
                                                                    _21299 = gi.shelterMap0.z;
                                                                    _21300 = gi.shelterMap0.w;
                                                                    _21301 = gi.shelterMap1.x;
                                                                    _21302 = gi.shelterMap1.y;
                                                                    _21303 = gi.shelterMap1.z;
                                                                    _10889 = false;
                                                                }
                                                                float _10935 = 1.0 / max(_21299, 9.9999997473787516355514526367188e-05);
                                                                vec3 _10939 = snowRelative + vec3(normal.xy * 0.75, 0.0);
                                                                vec2 _11195 = vec2((0.800000011920928955078125 * _21465.x) - (0.60000002384185791015625 * _21465.y), (0.60000002384185791015625 * _21465.x) + (0.800000011920928955078125 * _21465.y)) * vec2(2.7027027606964111328125);
                                                                vec2 _11196 = floor(_11195);
                                                                float _11222 = _10939.x;
                                                                float _11225 = _10939.y;
                                                                vec2 _11203 = (vec2((0.800000011920928955078125 * _11222) - (0.60000002384185791015625 * _11225), (0.60000002384185791015625 * _11222) + (0.800000011920928955078125 * _11225)) * vec2(2.7027027606964111328125)) + (_11195 - _11196);
                                                                vec2 _11234 = floor(_11203);
                                                                vec2 _11235 = _11203 - _11234;
                                                                vec2 _11240 = (_11235 * _11235) * (vec2(3.0) - (_11235 * 2.0));
                                                                vec2 _11241 = _11234 + _11196;
                                                                uvec2 _11259 = uvec2(ivec2(_11241) + ivec2(1048576));
                                                                uint _11264 = (_11259.x * 73856093u) ^ (_11259.y * 19349663u);
                                                                uint _11267 = (_11264 ^ (_11264 >> uint(13))) * 1540483477u;
                                                                uvec2 _11278 = uvec2(ivec2(_11241 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _11283 = (_11278.x * 73856093u) ^ (_11278.y * 19349663u);
                                                                uint _11286 = (_11283 ^ (_11283 >> uint(13))) * 1540483477u;
                                                                uvec2 _11297 = uvec2(ivec2(_11241 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _11302 = (_11297.x * 73856093u) ^ (_11297.y * 19349663u);
                                                                uint _11305 = (_11302 ^ (_11302 >> uint(13))) * 1540483477u;
                                                                uvec2 _11316 = uvec2(ivec2(_11241 + vec2(1.0)) + ivec2(1048576));
                                                                uint _11321 = (_11316.x * 73856093u) ^ (_11316.y * 19349663u);
                                                                uint _11324 = (_11321 ^ (_11321 >> uint(13))) * 1540483477u;
                                                                float _11249 = _11240.x;
                                                                float _11253 = mix(mix(float((_11267 ^ (_11267 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11286 ^ (_11286 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11249), mix(float((_11305 ^ (_11305 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11324 ^ (_11324 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11249), _11240.y);
                                                                vec2 _11354 = _21465 * vec2(0.625);
                                                                vec2 _11355 = floor(_11354);
                                                                vec2 _11154 = ((vec2(_10939.xy) * vec2(0.625)) + (_11354 - _11355)) + vec2((_11253 - 0.5) * 0.449999988079071044921875);
                                                                vec2 _11393 = floor(_11154);
                                                                vec2 _11394 = _11154 - _11393;
                                                                vec2 _11399 = (_11394 * _11394) * (vec2(3.0) - (_11394 * 2.0));
                                                                vec2 _11400 = _11393 + _11355;
                                                                uvec2 _11418 = uvec2(ivec2(_11400) + ivec2(1048576));
                                                                uint _11423 = (_11418.x * 73856093u) ^ (_11418.y * 19349663u);
                                                                uint _11426 = (_11423 ^ (_11423 >> uint(13))) * 1540483477u;
                                                                uvec2 _11437 = uvec2(ivec2(_11400 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _11442 = (_11437.x * 73856093u) ^ (_11437.y * 19349663u);
                                                                uint _11445 = (_11442 ^ (_11442 >> uint(13))) * 1540483477u;
                                                                uvec2 _11456 = uvec2(ivec2(_11400 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _11461 = (_11456.x * 73856093u) ^ (_11456.y * 19349663u);
                                                                uint _11464 = (_11461 ^ (_11461 >> uint(13))) * 1540483477u;
                                                                uvec2 _11475 = uvec2(ivec2(_11400 + vec2(1.0)) + ivec2(1048576));
                                                                uint _11480 = (_11475.x * 73856093u) ^ (_11475.y * 19349663u);
                                                                uint _11483 = (_11480 ^ (_11480 >> uint(13))) * 1540483477u;
                                                                float _11408 = _11399.x;
                                                                float _11160 = mix(0.699999988079071044921875, 0.2800000011920928955078125, clamp(_21466, 0.0, 1.0));
                                                                vec2 _11540 = vec2((0.800000011920928955078125 * _21465.x) - (0.60000002384185791015625 * _21465.y), (0.60000002384185791015625 * _21465.x) + (0.800000011920928955078125 * _21465.y)) * vec2(2.7027027606964111328125);
                                                                vec2 _11541 = floor(_11540);
                                                                float _11567 = _10939.y;
                                                                float _11570 = _10939.x;
                                                                vec2 _11548 = (vec2((0.800000011920928955078125 * _11567) - (0.60000002384185791015625 * _11570), (0.60000002384185791015625 * _11567) + (0.800000011920928955078125 * _11570)) * vec2(2.7027027606964111328125)) + (_11540 - _11541);
                                                                vec2 _11579 = floor(_11548);
                                                                vec2 _11580 = _11548 - _11579;
                                                                vec2 _11585 = (_11580 * _11580) * (vec2(3.0) - (_11580 * 2.0));
                                                                vec2 _11586 = _11579 + _11541;
                                                                uvec2 _11604 = uvec2(ivec2(_11586) + ivec2(1048576));
                                                                uint _11609 = (_11604.x * 73856093u) ^ (_11604.y * 19349663u);
                                                                uint _11612 = (_11609 ^ (_11609 >> uint(13))) * 1540483477u;
                                                                uvec2 _11623 = uvec2(ivec2(_11586 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _11628 = (_11623.x * 73856093u) ^ (_11623.y * 19349663u);
                                                                uint _11631 = (_11628 ^ (_11628 >> uint(13))) * 1540483477u;
                                                                uvec2 _11642 = uvec2(ivec2(_11586 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _11647 = (_11642.x * 73856093u) ^ (_11642.y * 19349663u);
                                                                uint _11650 = (_11647 ^ (_11647 >> uint(13))) * 1540483477u;
                                                                uvec2 _11661 = uvec2(ivec2(_11586 + vec2(1.0)) + ivec2(1048576));
                                                                uint _11666 = (_11661.x * 73856093u) ^ (_11661.y * 19349663u);
                                                                uint _11669 = (_11666 ^ (_11666 >> uint(13))) * 1540483477u;
                                                                float _11594 = _11585.x;
                                                                float _11598 = mix(mix(float((_11612 ^ (_11612 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11631 ^ (_11631 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11594), mix(float((_11650 ^ (_11650 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11669 ^ (_11669 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11594), _11585.y);
                                                                vec2 _11699 = _21465 * vec2(0.625);
                                                                vec2 _11700 = floor(_11699);
                                                                vec2 _11499 = ((vec2(_10939.yx) * vec2(0.625)) + (_11699 - _11700)) + vec2((_11598 - 0.5) * 0.449999988079071044921875);
                                                                vec2 _11738 = floor(_11499);
                                                                vec2 _11739 = _11499 - _11738;
                                                                vec2 _11744 = (_11739 * _11739) * (vec2(3.0) - (_11739 * 2.0));
                                                                vec2 _11745 = _11738 + _11700;
                                                                uvec2 _11763 = uvec2(ivec2(_11745) + ivec2(1048576));
                                                                uint _11768 = (_11763.x * 73856093u) ^ (_11763.y * 19349663u);
                                                                uint _11771 = (_11768 ^ (_11768 >> uint(13))) * 1540483477u;
                                                                uvec2 _11782 = uvec2(ivec2(_11745 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _11787 = (_11782.x * 73856093u) ^ (_11782.y * 19349663u);
                                                                uint _11790 = (_11787 ^ (_11787 >> uint(13))) * 1540483477u;
                                                                uvec2 _11801 = uvec2(ivec2(_11745 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _11806 = (_11801.x * 73856093u) ^ (_11801.y * 19349663u);
                                                                uint _11809 = (_11806 ^ (_11806 >> uint(13))) * 1540483477u;
                                                                uvec2 _11820 = uvec2(ivec2(_11745 + vec2(1.0)) + ivec2(1048576));
                                                                uint _11825 = (_11820.x * 73856093u) ^ (_11820.y * 19349663u);
                                                                uint _11828 = (_11825 ^ (_11825 >> uint(13))) * 1540483477u;
                                                                float _11753 = _11744.x;
                                                                float _11505 = mix(0.699999988079071044921875, 0.2800000011920928955078125, clamp(_21466, 0.0, 1.0));
                                                                vec2 _10945 = vec2(clamp((mix(mix(float((_11426 ^ (_11426 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11445 ^ (_11445 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11408), mix(float((_11464 ^ (_11464 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11483 ^ (_11483 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11408), _11399.y) * (1.0 - _11160)) + (_11253 * _11160), 0.0, 1.0), clamp((mix(mix(float((_11771 ^ (_11771 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11790 ^ (_11790 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11753), mix(float((_11809 ^ (_11809 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11828 ^ (_11828 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11753), _11744.y) * (1.0 - _11505)) + (_11598 * _11505), 0.0, 1.0)) - vec2(0.5);
                                                                vec2 _10958 = ((((_10939.xy + (_10945 * _10935)) + gi.camera.xy) - _21298) * _21299) - vec2(0.5);
                                                                vec2 _10959 = floor(_10958);
                                                                vec2 _10960 = _10958 - _10959;
                                                                vec2 _10967 = (((_10959 + vec2(0.5)) * _10935) + _21298) - gi.camera.xy;
                                                                float _10891;
                                                                float _10892;
                                                                float _10893;
                                                                float _10894;
                                                                if (_10889)
                                                                {
                                                                    float _10998 = _10939.z;
                                                                    float _21386 = _21300;
                                                                    float _21387 = _21301;
                                                                    float _21388 = _21302;
                                                                    float _21389 = _21303;
                                                                    vec4 _12458 = texelFetch(_22266, ivec3(ivec2(floor(((vec3(_10967, _10998).xy + gi.camera.xy) - _21298) * _21299)), 0).xy, 0);
                                                                    float _12488 = floor((_12458.z * 255.0) + 0.5) + (floor((_12458.y * 255.0) + 0.5) * 256.0);
                                                                    float _12476;
                                                                    if (_12488 < 0.5)
                                                                    {
                                                                        _12476 = -1000000015047466219876688855040.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _12476 = _21386 + ((_12488 - 1.0) * _21387);
                                                                    }
                                                                    float _12464 = _10998 + gi.camera.z;
                                                                    bool _12501;
                                                                    if (_12476 > (_12464 + _21388))
                                                                    {
                                                                        _12501 = _12476 < (_12464 + _21389);
                                                                    }
                                                                    else
                                                                    {
                                                                        _12501 = false;
                                                                    }
                                                                    if (_12501)
                                                                    {
                                                                        _10891 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10891 = 0.0;
                                                                    }
                                                                    float _21398 = _21300;
                                                                    float _21399 = _21301;
                                                                    float _21400 = _21302;
                                                                    float _21401 = _21303;
                                                                    vec4 _12527 = texelFetch(_22266, ivec3(ivec2(floor(((vec3(_10967 + vec2(_10935, 0.0), _10998).xy + gi.camera.xy) - _21298) * _21299)), 0).xy, 0);
                                                                    float _12557 = floor((_12527.z * 255.0) + 0.5) + (floor((_12527.y * 255.0) + 0.5) * 256.0);
                                                                    float _12545;
                                                                    if (_12557 < 0.5)
                                                                    {
                                                                        _12545 = -1000000015047466219876688855040.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _12545 = _21398 + ((_12557 - 1.0) * _21399);
                                                                    }
                                                                    float _12533 = _10998 + gi.camera.z;
                                                                    bool _12570;
                                                                    if (_12545 > (_12533 + _21400))
                                                                    {
                                                                        _12570 = _12545 < (_12533 + _21401);
                                                                    }
                                                                    else
                                                                    {
                                                                        _12570 = false;
                                                                    }
                                                                    if (_12570)
                                                                    {
                                                                        _10892 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10892 = 0.0;
                                                                    }
                                                                    float _21410 = _21300;
                                                                    float _21411 = _21301;
                                                                    float _21412 = _21302;
                                                                    float _21413 = _21303;
                                                                    vec4 _12596 = texelFetch(_22266, ivec3(ivec2(floor(((vec3(_10967 + vec2(0.0, _10935), _10998).xy + gi.camera.xy) - _21298) * _21299)), 0).xy, 0);
                                                                    float _12626 = floor((_12596.z * 255.0) + 0.5) + (floor((_12596.y * 255.0) + 0.5) * 256.0);
                                                                    float _12614;
                                                                    if (_12626 < 0.5)
                                                                    {
                                                                        _12614 = -1000000015047466219876688855040.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _12614 = _21410 + ((_12626 - 1.0) * _21411);
                                                                    }
                                                                    float _12602 = _10998 + gi.camera.z;
                                                                    bool _12639;
                                                                    if (_12614 > (_12602 + _21412))
                                                                    {
                                                                        _12639 = _12614 < (_12602 + _21413);
                                                                    }
                                                                    else
                                                                    {
                                                                        _12639 = false;
                                                                    }
                                                                    if (_12639)
                                                                    {
                                                                        _10893 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10893 = 0.0;
                                                                    }
                                                                    float _21422 = _21300;
                                                                    float _21423 = _21301;
                                                                    float _21424 = _21302;
                                                                    float _21425 = _21303;
                                                                    vec4 _12665 = texelFetch(_22266, ivec3(ivec2(floor(((vec3(_10967 + vec2(_10935), _10998).xy + gi.camera.xy) - _21298) * _21299)), 0).xy, 0);
                                                                    float _12695 = floor((_12665.z * 255.0) + 0.5) + (floor((_12665.y * 255.0) + 0.5) * 256.0);
                                                                    float _12683;
                                                                    if (_12695 < 0.5)
                                                                    {
                                                                        _12683 = -1000000015047466219876688855040.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _12683 = _21422 + ((_12695 - 1.0) * _21423);
                                                                    }
                                                                    float _12671 = _10998 + gi.camera.z;
                                                                    bool _12708;
                                                                    if (_12683 > (_12671 + _21424))
                                                                    {
                                                                        _12708 = _12683 < (_12671 + _21425);
                                                                    }
                                                                    else
                                                                    {
                                                                        _12708 = false;
                                                                    }
                                                                    if (_12708)
                                                                    {
                                                                        _10894 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10894 = 0.0;
                                                                    }
                                                                }
                                                                else
                                                                {
                                                                    float _10970 = _10939.z;
                                                                    bool _11835;
                                                                    {
                                                                        ivec2 _11909 = ivec2(floor(((vec3(_10967, _10970).xy + gi.camera.xy) - gi.shelterMap0.xy) * gi.shelterMap0.z));
                                                                        vec2 _20914 = gi.shelterMap2.xy;
                                                                        bool _11910;
                                                                        if (gi.wetness1.w > 0.5)
                                                                        {
                                                                            _11910 = _11909.x >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _11910 = false;
                                                                        }
                                                                        if (_11910)
                                                                        {
                                                                            _11910 = _11909.y >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _11910 = false;
                                                                        }
                                                                        if (_11910)
                                                                        {
                                                                            _11910 = _11909.x < int(_20914.x);
                                                                        }
                                                                        else
                                                                        {
                                                                            _11910 = false;
                                                                        }
                                                                        if (_11910)
                                                                        {
                                                                            _11910 = _11909.y < int(_20914.y);
                                                                        }
                                                                        else
                                                                        {
                                                                            _11910 = false;
                                                                        }
                                                                        if (!_11910)
                                                                        {
                                                                            _11835 = false;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec4 _11857 = texelFetch(_22263, ivec3(_11909, 0).xy, 0);
                                                                            float _20918 = gi.shelterMap0.w;
                                                                            float _20919 = gi.shelterMap1.x;
                                                                            float _11960 = floor((_11857.z * 255.0) + 0.5) + (floor((_11857.y * 255.0) + 0.5) * 256.0);
                                                                            float _11948;
                                                                            if (_11960 < 0.5)
                                                                            {
                                                                                _11948 = -1000000015047466219876688855040.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _11948 = _20918 + ((_11960 - 1.0) * _20919);
                                                                            }
                                                                            float _11863 = _10970 + gi.camera.z;
                                                                            float _20923 = gi.shelterMap1.z;
                                                                            bool _11973;
                                                                            if (_11948 > (_11863 + gi.shelterMap1.y))
                                                                            {
                                                                                _11973 = _11948 < (_11863 + _20923);
                                                                            }
                                                                            else
                                                                            {
                                                                                _11973 = false;
                                                                            }
                                                                            _11835 = _11973;
                                                                        }
                                                                    }
                                                                    if (_11835)
                                                                    {
                                                                        _10891 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10891 = 0.0;
                                                                    }
                                                                    bool _11989;
                                                                    {
                                                                        ivec2 _12062 = ivec2(floor(((vec3(_10967 + vec2(_10935, 0.0), _10970).xy + gi.camera.xy) - gi.shelterMap0.xy) * gi.shelterMap0.z));
                                                                        vec2 _20856 = gi.shelterMap2.xy;
                                                                        bool _12063;
                                                                        if (gi.wetness1.w > 0.5)
                                                                        {
                                                                            _12063 = _12062.x >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12063 = false;
                                                                        }
                                                                        if (_12063)
                                                                        {
                                                                            _12063 = _12062.y >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12063 = false;
                                                                        }
                                                                        if (_12063)
                                                                        {
                                                                            _12063 = _12062.x < int(_20856.x);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12063 = false;
                                                                        }
                                                                        if (_12063)
                                                                        {
                                                                            _12063 = _12062.y < int(_20856.y);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12063 = false;
                                                                        }
                                                                        if (!_12063)
                                                                        {
                                                                            _11989 = false;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec4 _12011 = texelFetch(_22263, ivec3(_12062, 0).xy, 0);
                                                                            float _20860 = gi.shelterMap0.w;
                                                                            float _20861 = gi.shelterMap1.x;
                                                                            float _12113 = floor((_12011.z * 255.0) + 0.5) + (floor((_12011.y * 255.0) + 0.5) * 256.0);
                                                                            float _12101;
                                                                            if (_12113 < 0.5)
                                                                            {
                                                                                _12101 = -1000000015047466219876688855040.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _12101 = _20860 + ((_12113 - 1.0) * _20861);
                                                                            }
                                                                            float _12017 = _10970 + gi.camera.z;
                                                                            float _20865 = gi.shelterMap1.z;
                                                                            bool _12126;
                                                                            if (_12101 > (_12017 + gi.shelterMap1.y))
                                                                            {
                                                                                _12126 = _12101 < (_12017 + _20865);
                                                                            }
                                                                            else
                                                                            {
                                                                                _12126 = false;
                                                                            }
                                                                            _11989 = _12126;
                                                                        }
                                                                    }
                                                                    if (_11989)
                                                                    {
                                                                        _10892 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10892 = 0.0;
                                                                    }
                                                                    bool _12142;
                                                                    {
                                                                        ivec2 _12215 = ivec2(floor(((vec3(_10967 + vec2(0.0, _10935), _10970).xy + gi.camera.xy) - gi.shelterMap0.xy) * gi.shelterMap0.z));
                                                                        vec2 _20798 = gi.shelterMap2.xy;
                                                                        bool _12216;
                                                                        if (gi.wetness1.w > 0.5)
                                                                        {
                                                                            _12216 = _12215.x >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12216 = false;
                                                                        }
                                                                        if (_12216)
                                                                        {
                                                                            _12216 = _12215.y >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12216 = false;
                                                                        }
                                                                        if (_12216)
                                                                        {
                                                                            _12216 = _12215.x < int(_20798.x);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12216 = false;
                                                                        }
                                                                        if (_12216)
                                                                        {
                                                                            _12216 = _12215.y < int(_20798.y);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12216 = false;
                                                                        }
                                                                        if (!_12216)
                                                                        {
                                                                            _12142 = false;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec4 _12164 = texelFetch(_22263, ivec3(_12215, 0).xy, 0);
                                                                            float _20802 = gi.shelterMap0.w;
                                                                            float _20803 = gi.shelterMap1.x;
                                                                            float _12266 = floor((_12164.z * 255.0) + 0.5) + (floor((_12164.y * 255.0) + 0.5) * 256.0);
                                                                            float _12254;
                                                                            if (_12266 < 0.5)
                                                                            {
                                                                                _12254 = -1000000015047466219876688855040.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _12254 = _20802 + ((_12266 - 1.0) * _20803);
                                                                            }
                                                                            float _12170 = _10970 + gi.camera.z;
                                                                            float _20807 = gi.shelterMap1.z;
                                                                            bool _12279;
                                                                            if (_12254 > (_12170 + gi.shelterMap1.y))
                                                                            {
                                                                                _12279 = _12254 < (_12170 + _20807);
                                                                            }
                                                                            else
                                                                            {
                                                                                _12279 = false;
                                                                            }
                                                                            _12142 = _12279;
                                                                        }
                                                                    }
                                                                    if (_12142)
                                                                    {
                                                                        _10893 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10893 = 0.0;
                                                                    }
                                                                    bool _12295;
                                                                    {
                                                                        ivec2 _12368 = ivec2(floor(((vec3(_10967 + vec2(_10935), _10970).xy + gi.camera.xy) - gi.shelterMap0.xy) * gi.shelterMap0.z));
                                                                        vec2 _20740 = gi.shelterMap2.xy;
                                                                        bool _12369;
                                                                        if (gi.wetness1.w > 0.5)
                                                                        {
                                                                            _12369 = _12368.x >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12369 = false;
                                                                        }
                                                                        if (_12369)
                                                                        {
                                                                            _12369 = _12368.y >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12369 = false;
                                                                        }
                                                                        if (_12369)
                                                                        {
                                                                            _12369 = _12368.x < int(_20740.x);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12369 = false;
                                                                        }
                                                                        if (_12369)
                                                                        {
                                                                            _12369 = _12368.y < int(_20740.y);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12369 = false;
                                                                        }
                                                                        if (!_12369)
                                                                        {
                                                                            _12295 = false;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec4 _12317 = texelFetch(_22263, ivec3(_12368, 0).xy, 0);
                                                                            float _20744 = gi.shelterMap0.w;
                                                                            float _20745 = gi.shelterMap1.x;
                                                                            float _12419 = floor((_12317.z * 255.0) + 0.5) + (floor((_12317.y * 255.0) + 0.5) * 256.0);
                                                                            float _12407;
                                                                            if (_12419 < 0.5)
                                                                            {
                                                                                _12407 = -1000000015047466219876688855040.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _12407 = _20744 + ((_12419 - 1.0) * _20745);
                                                                            }
                                                                            float _12323 = _10970 + gi.camera.z;
                                                                            float _20749 = gi.shelterMap1.z;
                                                                            bool _12432;
                                                                            if (_12407 > (_12323 + gi.shelterMap1.y))
                                                                            {
                                                                                _12432 = _12407 < (_12323 + _20749);
                                                                            }
                                                                            else
                                                                            {
                                                                                _12432 = false;
                                                                            }
                                                                            _12295 = _12432;
                                                                        }
                                                                    }
                                                                    if (_12295)
                                                                    {
                                                                        _10894 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10894 = 0.0;
                                                                    }
                                                                }
                                                                float _11030 = _10960.x;
                                                                float open = 1.0 - mix(mix(_10891, _10892, _11030), mix(_10893, _10894, _11030), _10960.y);
                                                                if (open > 0.0)
                                                                {
                                                                    if (gi.snow4.x > 0.0)
                                                                    {
                                                                        buried = 0.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        float _12724;
                                                                        {
                                                                            bool _12725;
                                                                            if (_10879 <= 0.004999999888241291046142578125)
                                                                            {
                                                                                _12725 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _12725 = normal.z > 0.699999988079071044921875;
                                                                            }
                                                                            if (_12725)
                                                                            {
                                                                                _12724 = 0.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                float _12746 = length(normal.xy);
                                                                                if (_12746 < 0.3499999940395355224609375)
                                                                                {
                                                                                    _12724 = 0.0;
                                                                                }
                                                                                else
                                                                                {
                                                                                    vec2 _12751 = normal.xy / vec2(_12746);
                                                                                    uvec2 _12753 = uvec2(textureSize(_22232, 0));
                                                                                    uint _12726 = _12753.x;
                                                                                    uint _12727 = _12753.y;
                                                                                    mat3 _12765 = transpose(mat3(spvWorkaroundRowMajor(gi.viewToWorld)[0].xyz, spvWorkaroundRowMajor(gi.viewToWorld)[1].xyz, spvWorkaroundRowMajor(gi.viewToWorld)[2].xyz));
                                                                                    float _12766 = max(_10879, 0.039999999105930328369140625);
                                                                                    float _12728 = -1000000015047466219876688855040.0;
                                                                                    int _12729 = 1;
                                                                                    float _12730;
                                                                                    bool _12731;
                                                                                    bool _12732;
                                                                                    SPIRV_CROSS_UNROLL
                                                                                    for (;;)
                                                                                    {
                                                                                        bool _12769_ladder_break = false;
                                                                                        {
                                                                                            if (!(_12729 <= 4))
                                                                                            {
                                                                                                _12769_ladder_break = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                float _12778 = (_12766 * 0.75) * float(_12729);
                                                                                                vec3 _12782 = (snowRelative + vec3(_12751 * _12778, 0.0)) * _12765;
                                                                                                if (_12782.z <= gi.unproject.z)
                                                                                                {
                                                                                                    _12730 = _12728;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    vec2 _12805 = ((vec2(_12782.x * gi.unproject.x, (-_12782.y) * gi.unproject.y) / vec2(_12782.z)) * 0.5) + vec2(0.5);
                                                                                                    if (any(lessThanEqual(_12805, vec2(0.0))))
                                                                                                    {
                                                                                                        _12725 = true;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        _12725 = any(greaterThanEqual(_12805, vec2(1.0)));
                                                                                                    }
                                                                                                    if (_12725)
                                                                                                    {
                                                                                                        _12730 = _12728;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        ivec2 _12828 = ivec3(ivec2(_12805 * vec2(float(_12726), float(_12727))), 0).xy;
                                                                                                        float _12900 = ((2.0 * gi.unproject.z) * gi.unproject.w) / ((gi.unproject.w + gi.unproject.z) - ((1.0 - (2.0 * texelFetch(_22241, _12828, 0).x)) * (gi.unproject.w - gi.unproject.z)));
                                                                                                        vec2 _12903 = (_12805 * 2.0) - vec2(1.0);
                                                                                                        vec4 _12834 = vec4(vec3((_12903.x * _12900) / gi.unproject.x, ((-_12903.y) * _12900) / gi.unproject.y, _12900), 1.0) * spvWorkaroundRowMajor(gi.viewToWorld);
                                                                                                        if (normalize((texelFetch(_22253, _12828, 0).xyz * 2.0) - vec3(1.0)).z > 0.699999988079071044921875)
                                                                                                        {
                                                                                                            _12731 = _12834.z <= (_1874.z + 0.004999999888241291046142578125);
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            _12731 = false;
                                                                                                        }
                                                                                                        if (_12731)
                                                                                                        {
                                                                                                            _12732 = length(_12834.xy - _1874.xy) < ((_12778 * 2.0) + 0.0500000007450580596923828125);
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            _12732 = false;
                                                                                                        }
                                                                                                        if (_12732)
                                                                                                        {
                                                                                                            _12730 = max(_12728, _12834.z);
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            _12730 = _12728;
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                        if (_12769_ladder_break)
                                                                                        {
                                                                                            break;
                                                                                        }
                                                                                        _12728 = _12730;
                                                                                        _12729++;
                                                                                        continue;
                                                                                    }
                                                                                    _12724 = clamp(((_12728 + _10879) - _1874.z) / max(_10879 * 0.300000011920928955078125, 0.004999999888241291046142578125), 0.0, 1.0);
                                                                                }
                                                                            }
                                                                        }
                                                                        buried = _12724;
                                                                    }
                                                                    vec3 _2962 = normal;
                                                                    vec3 _2967 = normalize(mix(_2962, vec3(0.0, 0.0, 1.0), vec3(buried)));
                                                                    normal = _2967;
                                                                    vec2 _21469 = gi.camera.xy;
                                                                    float _21470 = _10875;
                                                                    vec2 _21471 = gi.snow0.zw;
                                                                    float _12924;
                                                                    {
                                                                        if (_21470 <= 0.0)
                                                                        {
                                                                            _12924 = 0.0;
                                                                        }
                                                                        else
                                                                        {
                                                                            float _12934 = dot(_2967, vec3(_21471, 1.0));
                                                                            vec2 _13018 = vec2((0.800000011920928955078125 * _21469.x) - (0.60000002384185791015625 * _21469.y), (0.60000002384185791015625 * _21469.x) + (0.800000011920928955078125 * _21469.y)) * vec2(2.7027027606964111328125);
                                                                            vec2 _13019 = floor(_13018);
                                                                            float _13045 = _1874.x;
                                                                            float _13048 = _1874.y;
                                                                            vec2 _13026 = (vec2((0.800000011920928955078125 * _13045) - (0.60000002384185791015625 * _13048), (0.60000002384185791015625 * _13045) + (0.800000011920928955078125 * _13048)) * vec2(2.7027027606964111328125)) + (_13018 - _13019);
                                                                            vec2 _13057 = floor(_13026);
                                                                            vec2 _13058 = _13026 - _13057;
                                                                            vec2 _13063 = (_13058 * _13058) * (vec2(3.0) - (_13058 * 2.0));
                                                                            vec2 _13064 = _13057 + _13019;
                                                                            uvec2 _13082 = uvec2(ivec2(_13064) + ivec2(1048576));
                                                                            uint _13087 = (_13082.x * 73856093u) ^ (_13082.y * 19349663u);
                                                                            uint _13090 = (_13087 ^ (_13087 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13101 = uvec2(ivec2(_13064 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                            uint _13106 = (_13101.x * 73856093u) ^ (_13101.y * 19349663u);
                                                                            uint _13109 = (_13106 ^ (_13106 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13120 = uvec2(ivec2(_13064 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                            uint _13125 = (_13120.x * 73856093u) ^ (_13120.y * 19349663u);
                                                                            uint _13128 = (_13125 ^ (_13125 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13139 = uvec2(ivec2(_13064 + vec2(1.0)) + ivec2(1048576));
                                                                            uint _13144 = (_13139.x * 73856093u) ^ (_13139.y * 19349663u);
                                                                            uint _13147 = (_13144 ^ (_13144 >> uint(13))) * 1540483477u;
                                                                            float _13072 = _13063.x;
                                                                            float _13076 = mix(mix(float((_13090 ^ (_13090 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13109 ^ (_13109 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13072), mix(float((_13128 ^ (_13128 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13147 ^ (_13147 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13072), _13063.y);
                                                                            vec2 _13177 = _21469 * vec2(0.625);
                                                                            vec2 _13178 = floor(_13177);
                                                                            vec2 _12977 = ((vec2(_1874.xy) * vec2(0.625)) + (_13177 - _13178)) + vec2((_13076 - 0.5) * 0.449999988079071044921875);
                                                                            vec2 _13216 = floor(_12977);
                                                                            vec2 _13217 = _12977 - _13216;
                                                                            vec2 _13222 = (_13217 * _13217) * (vec2(3.0) - (_13217 * 2.0));
                                                                            vec2 _13223 = _13216 + _13178;
                                                                            uvec2 _13241 = uvec2(ivec2(_13223) + ivec2(1048576));
                                                                            uint _13246 = (_13241.x * 73856093u) ^ (_13241.y * 19349663u);
                                                                            uint _13249 = (_13246 ^ (_13246 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13260 = uvec2(ivec2(_13223 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                            uint _13265 = (_13260.x * 73856093u) ^ (_13260.y * 19349663u);
                                                                            uint _13268 = (_13265 ^ (_13265 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13279 = uvec2(ivec2(_13223 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                            uint _13284 = (_13279.x * 73856093u) ^ (_13279.y * 19349663u);
                                                                            uint _13287 = (_13284 ^ (_13284 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13298 = uvec2(ivec2(_13223 + vec2(1.0)) + ivec2(1048576));
                                                                            uint _13303 = (_13298.x * 73856093u) ^ (_13298.y * 19349663u);
                                                                            uint _13306 = (_13303 ^ (_13303 >> uint(13))) * 1540483477u;
                                                                            float _13231 = _13222.x;
                                                                            float _12983 = mix(0.699999988079071044921875, 0.2800000011920928955078125, clamp(_21470, 0.0, 1.0));
                                                                            _12924 = max((clamp(((((clamp(_12934, 0.0, 1.0) - (1.0 - _21470)) * 2.5) - (clamp((mix(mix(float((_13249 ^ (_13249 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13268 ^ (_13268 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13231), mix(float((_13287 ^ (_13287 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13306 ^ (_13306 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13231), _13222.y) * (1.0 - _12983)) + (_13076 * _12983), 0.0, 1.0) * 3.0)) * mix(2.0, 10.0, clamp(_21470, 0.0, 1.0))) + 0.5, 0.0, 1.0) * clamp(_12934 * 7.5, 0.0, 1.0)) * mix(0.449999988079071044921875, 1.0, clamp(_21470 * 1.2000000476837158203125, 0.0, 1.0)), clamp((_21470 - 1.0) * 1.66666662693023681640625, 0.0, 1.0) * clamp((_12934 - 0.449999988079071044921875) * 4.0, 0.0, 1.0));
                                                                        }
                                                                    }
                                                                    buried = max(_12924, buried) * open;
                                                                }
                                                                else
                                                                {
                                                                    buried = 0.0;
                                                                }
                                                            }
                                                            else
                                                            {
                                                                buried = 0.0;
                                                            }
                                                            bool _3043 = buried > 0.0;
                                                            if (_3043)
                                                            {
                                                                vec2 _13407 = vec2((0.800000011920928955078125 * gi.camera.xy.x) - (0.60000002384185791015625 * gi.camera.xy.y), (0.60000002384185791015625 * gi.camera.xy.x) + (0.800000011920928955078125 * gi.camera.xy.y)) * vec2(4.545454502105712890625);
                                                                vec2 _13408 = floor(_13407);
                                                                float _13434 = _1874.x;
                                                                float _13437 = _1874.y;
                                                                vec2 _13415 = (vec2((0.800000011920928955078125 * _13434) - (0.60000002384185791015625 * _13437), (0.60000002384185791015625 * _13434) + (0.800000011920928955078125 * _13437)) * vec2(4.545454502105712890625)) + (_13407 - _13408);
                                                                vec2 _13446 = floor(_13415);
                                                                vec2 _13447 = _13415 - _13446;
                                                                vec2 _13452 = (_13447 * _13447) * (vec2(3.0) - (_13447 * 2.0));
                                                                vec2 _13453 = _13446 + _13408;
                                                                uvec2 _13471 = uvec2(ivec2(_13453) + ivec2(1048576));
                                                                uint _13476 = (_13471.x * 73856093u) ^ (_13471.y * 19349663u);
                                                                uint _13479 = (_13476 ^ (_13476 >> uint(13))) * 1540483477u;
                                                                uvec2 _13490 = uvec2(ivec2(_13453 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _13495 = (_13490.x * 73856093u) ^ (_13490.y * 19349663u);
                                                                uint _13498 = (_13495 ^ (_13495 >> uint(13))) * 1540483477u;
                                                                uvec2 _13509 = uvec2(ivec2(_13453 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _13514 = (_13509.x * 73856093u) ^ (_13509.y * 19349663u);
                                                                uint _13517 = (_13514 ^ (_13514 >> uint(13))) * 1540483477u;
                                                                uvec2 _13528 = uvec2(ivec2(_13453 + vec2(1.0)) + ivec2(1048576));
                                                                uint _13533 = (_13528.x * 73856093u) ^ (_13528.y * 19349663u);
                                                                uint _13536 = (_13533 ^ (_13533 >> uint(13))) * 1540483477u;
                                                                float _13461 = _13452.x;
                                                                float _13465 = mix(mix(float((_13479 ^ (_13479 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13498 ^ (_13498 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13461), mix(float((_13517 ^ (_13517 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13536 ^ (_13536 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13461), _13452.y);
                                                                vec3 _13366 = snowRelative + vec3(0.0500000007450580596923828125, 0.0, 0.0);
                                                                vec2 _13571 = vec2((0.800000011920928955078125 * gi.camera.xy.x) - (0.60000002384185791015625 * gi.camera.xy.y), (0.60000002384185791015625 * gi.camera.xy.x) + (0.800000011920928955078125 * gi.camera.xy.y)) * vec2(4.545454502105712890625);
                                                                vec2 _13572 = floor(_13571);
                                                                float _13598 = _13366.x;
                                                                float _13601 = _13366.y;
                                                                vec2 _13579 = (vec2((0.800000011920928955078125 * _13598) - (0.60000002384185791015625 * _13601), (0.60000002384185791015625 * _13598) + (0.800000011920928955078125 * _13601)) * vec2(4.545454502105712890625)) + (_13571 - _13572);
                                                                vec2 _13610 = floor(_13579);
                                                                vec2 _13611 = _13579 - _13610;
                                                                vec2 _13616 = (_13611 * _13611) * (vec2(3.0) - (_13611 * 2.0));
                                                                vec2 _13617 = _13610 + _13572;
                                                                uvec2 _13635 = uvec2(ivec2(_13617) + ivec2(1048576));
                                                                uint _13640 = (_13635.x * 73856093u) ^ (_13635.y * 19349663u);
                                                                uint _13643 = (_13640 ^ (_13640 >> uint(13))) * 1540483477u;
                                                                uvec2 _13654 = uvec2(ivec2(_13617 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _13659 = (_13654.x * 73856093u) ^ (_13654.y * 19349663u);
                                                                uint _13662 = (_13659 ^ (_13659 >> uint(13))) * 1540483477u;
                                                                uvec2 _13673 = uvec2(ivec2(_13617 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _13678 = (_13673.x * 73856093u) ^ (_13673.y * 19349663u);
                                                                uint _13681 = (_13678 ^ (_13678 >> uint(13))) * 1540483477u;
                                                                uvec2 _13692 = uvec2(ivec2(_13617 + vec2(1.0)) + ivec2(1048576));
                                                                uint _13697 = (_13692.x * 73856093u) ^ (_13692.y * 19349663u);
                                                                uint _13700 = (_13697 ^ (_13697 >> uint(13))) * 1540483477u;
                                                                float _13625 = _13616.x;
                                                                vec3 _13368 = snowRelative + vec3(0.0, 0.0500000007450580596923828125, 0.0);
                                                                vec2 _13735 = vec2((0.800000011920928955078125 * gi.camera.xy.x) - (0.60000002384185791015625 * gi.camera.xy.y), (0.60000002384185791015625 * gi.camera.xy.x) + (0.800000011920928955078125 * gi.camera.xy.y)) * vec2(4.545454502105712890625);
                                                                vec2 _13736 = floor(_13735);
                                                                float _13762 = _13368.x;
                                                                float _13765 = _13368.y;
                                                                vec2 _13743 = (vec2((0.800000011920928955078125 * _13762) - (0.60000002384185791015625 * _13765), (0.60000002384185791015625 * _13762) + (0.800000011920928955078125 * _13765)) * vec2(4.545454502105712890625)) + (_13735 - _13736);
                                                                vec2 _13774 = floor(_13743);
                                                                vec2 _13775 = _13743 - _13774;
                                                                vec2 _13780 = (_13775 * _13775) * (vec2(3.0) - (_13775 * 2.0));
                                                                vec2 _13781 = _13774 + _13736;
                                                                uvec2 _13799 = uvec2(ivec2(_13781) + ivec2(1048576));
                                                                uint _13804 = (_13799.x * 73856093u) ^ (_13799.y * 19349663u);
                                                                uint _13807 = (_13804 ^ (_13804 >> uint(13))) * 1540483477u;
                                                                uvec2 _13818 = uvec2(ivec2(_13781 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _13823 = (_13818.x * 73856093u) ^ (_13818.y * 19349663u);
                                                                uint _13826 = (_13823 ^ (_13823 >> uint(13))) * 1540483477u;
                                                                uvec2 _13837 = uvec2(ivec2(_13781 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _13842 = (_13837.x * 73856093u) ^ (_13837.y * 19349663u);
                                                                uint _13845 = (_13842 ^ (_13842 >> uint(13))) * 1540483477u;
                                                                uvec2 _13856 = uvec2(ivec2(_13781 + vec2(1.0)) + ivec2(1048576));
                                                                uint _13861 = (_13856.x * 73856093u) ^ (_13856.y * 19349663u);
                                                                uint _13864 = (_13861 ^ (_13861 >> uint(13))) * 1540483477u;
                                                                float _13789 = _13780.x;
                                                                vec2 _13374 = -(vec2(mix(mix(float((_13643 ^ (_13643 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13662 ^ (_13662 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13625), mix(float((_13681 ^ (_13681 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13700 ^ (_13700 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13625), _13616.y) - _13465, mix(mix(float((_13807 ^ (_13807 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13826 ^ (_13826 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13789), mix(float((_13845 ^ (_13845 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13864 ^ (_13864 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13789), _13780.y) - _13465) * 0.60000002384185791015625);
                                                                vec3 _3118 = vec3(buried);
                                                                vec3 _3120 = normalize(mix(normal, normalize(normalize(mix(normal, vec3(0.0, 0.0, 1.0), vec3((clamp((max(gi.snow0.x, 0.0) - 1.0) * 1.66666662693023681640625, 0.0, 1.0) * buried) * clamp((normal.z - 0.449999988079071044921875) * 4.0, 0.0, 1.0)))) + vec3(_13374, 0.0)), _3118));
                                                                vec3 _20339;
                                                                float _20340;
                                                                float _20341;
                                                                {
                                                                    vec3 _20355 = _3120;
                                                                    float _20356 = 0.0;
                                                                    float _20357 = 1.0;
                                                                    bool _13873;
                                                                    if (gi.snow2.w <= 0.0)
                                                                    {
                                                                        _13873 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _13873 = buried <= 0.00999999977648258209228515625;
                                                                    }
                                                                    if (_13873)
                                                                    {
                                                                        _13873 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _13873 = _3120.z < 0.60000002384185791015625;
                                                                    }
                                                                    if (_13873)
                                                                    {
                                                                        _20339 = _20355;
                                                                        _20340 = _20356;
                                                                        _20341 = _20357;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _13916 = snowRelative + gi.camera.xyz;
                                                                        bool _13922 = gi.snow4.x > 0.0;
                                                                        vec2 _13923 = _13916.xy;
                                                                        vec2 _13927 = abs(_13923 - gi.snow4.yz);
                                                                        float _13874;
                                                                        if (_13922)
                                                                        {
                                                                            _13874 = clamp((gi.snow4.w - max(_13927.x, _13927.y)) * 0.5, 0.0, 1.0);
                                                                        }
                                                                        else
                                                                        {
                                                                            _13874 = 0.0;
                                                                        }
                                                                        float _13940 = 1.0 - _13874;
                                                                        float _13875;
                                                                        if (_13922)
                                                                        {
                                                                            _13875 = 0.0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _13875 = 1.0;
                                                                        }
                                                                        float _13945 = _13875;
                                                                        float _13947 = _13916.z;
                                                                        vec2 _14138 = (_13923 / vec2(gi.snow2.z)) - vec2(0.5);
                                                                        ivec2 _14140 = ivec2(floor(_14138));
                                                                        vec2 _14142 = _14138 - vec2(_14140);
                                                                        vec4 _14205;
                                                                        {
                                                                            int _14213 = int(gi.snow2.w);
                                                                            ivec2 _14217 = _14140 - ivec2(gi.snow2.xy);
                                                                            bool _14206;
                                                                            if (any(lessThan(_14217, ivec2(0))))
                                                                            {
                                                                                _14206 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _14206 = any(greaterThanEqual(_14217, ivec2(_14213)));
                                                                            }
                                                                            if (_14206)
                                                                            {
                                                                                _14205 = vec4(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                _14205 = texelFetch(_22269, ivec3(((_14140 - ivec2(_14213) * (_14140 / ivec2(_14213))) + ivec2(_14213)) - ivec2(_14213) * (((_14140 - ivec2(_14213) * (_14140 / ivec2(_14213))) + ivec2(_14213)) / ivec2(_14213)), 0).xy, 0);
                                                                            }
                                                                        }
                                                                        ivec2 _14144 = _14140 + ivec2(1, 0);
                                                                        vec4 _14244;
                                                                        {
                                                                            int _14252 = int(gi.snow2.w);
                                                                            ivec2 _14256 = _14144 - ivec2(gi.snow2.xy);
                                                                            bool _14245;
                                                                            if (any(lessThan(_14256, ivec2(0))))
                                                                            {
                                                                                _14245 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _14245 = any(greaterThanEqual(_14256, ivec2(_14252)));
                                                                            }
                                                                            if (_14245)
                                                                            {
                                                                                _14244 = vec4(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                _14244 = texelFetch(_22269, ivec3(((_14144 - ivec2(_14252) * (_14144 / ivec2(_14252))) + ivec2(_14252)) - ivec2(_14252) * (((_14144 - ivec2(_14252) * (_14144 / ivec2(_14252))) + ivec2(_14252)) / ivec2(_14252)), 0).xy, 0);
                                                                            }
                                                                        }
                                                                        ivec2 _14146 = _14140 + ivec2(0, 1);
                                                                        vec4 _14283;
                                                                        {
                                                                            int _14291 = int(gi.snow2.w);
                                                                            ivec2 _14295 = _14146 - ivec2(gi.snow2.xy);
                                                                            bool _14284;
                                                                            if (any(lessThan(_14295, ivec2(0))))
                                                                            {
                                                                                _14284 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _14284 = any(greaterThanEqual(_14295, ivec2(_14291)));
                                                                            }
                                                                            if (_14284)
                                                                            {
                                                                                _14283 = vec4(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                _14283 = texelFetch(_22269, ivec3(((_14146 - ivec2(_14291) * (_14146 / ivec2(_14291))) + ivec2(_14291)) - ivec2(_14291) * (((_14146 - ivec2(_14291) * (_14146 / ivec2(_14291))) + ivec2(_14291)) / ivec2(_14291)), 0).xy, 0);
                                                                            }
                                                                        }
                                                                        ivec2 _14148 = _14140 + ivec2(1);
                                                                        vec4 _14322;
                                                                        {
                                                                            int _14330 = int(gi.snow2.w);
                                                                            ivec2 _14334 = _14148 - ivec2(gi.snow2.xy);
                                                                            bool _14323;
                                                                            if (any(lessThan(_14334, ivec2(0))))
                                                                            {
                                                                                _14323 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _14323 = any(greaterThanEqual(_14334, ivec2(_14330)));
                                                                            }
                                                                            if (_14323)
                                                                            {
                                                                                _14322 = vec4(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                _14322 = texelFetch(_22269, ivec3(((_14148 - ivec2(_14330) * (_14148 / ivec2(_14330))) + ivec2(_14330)) - ivec2(_14330) * (((_14148 - ivec2(_14330) * (_14148 / ivec2(_14330))) + ivec2(_14330)) / ivec2(_14330)), 0).xy, 0);
                                                                            }
                                                                        }
                                                                        vec4 _14171 = ((vec4(_14205.y, _14244.y, _14283.y, _14322.y) * 8.0) + vec4(_14205.z, _14244.z, _14283.z, _14322.z)) + vec4(gi.snow1.y);
                                                                        float _14364 = _13947 - _14171.x;
                                                                        float _14360;
                                                                        if (gi.snow4.x > 0.0)
                                                                        {
                                                                            _14360 = gi.snow0.y + 0.100000001490116119384765625;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14360 = 0.0;
                                                                        }
                                                                        float _14361;
                                                                        if (_14364 < 0.0)
                                                                        {
                                                                            _14361 = -_14364;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14361 = max(_14364 - _14360, 0.0);
                                                                        }
                                                                        float _14392 = _13947 - _14171.y;
                                                                        float _14388;
                                                                        if (gi.snow4.x > 0.0)
                                                                        {
                                                                            _14388 = gi.snow0.y + 0.100000001490116119384765625;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14388 = 0.0;
                                                                        }
                                                                        float _14389;
                                                                        if (_14392 < 0.0)
                                                                        {
                                                                            _14389 = -_14392;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14389 = max(_14392 - _14388, 0.0);
                                                                        }
                                                                        float _14420 = _13947 - _14171.z;
                                                                        float _14416;
                                                                        if (gi.snow4.x > 0.0)
                                                                        {
                                                                            _14416 = gi.snow0.y + 0.100000001490116119384765625;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14416 = 0.0;
                                                                        }
                                                                        float _14417;
                                                                        if (_14420 < 0.0)
                                                                        {
                                                                            _14417 = -_14420;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14417 = max(_14420 - _14416, 0.0);
                                                                        }
                                                                        float _14448 = _13947 - _14171.w;
                                                                        float _14444;
                                                                        if (gi.snow4.x > 0.0)
                                                                        {
                                                                            _14444 = gi.snow0.y + 0.100000001490116119384765625;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14444 = 0.0;
                                                                        }
                                                                        float _14445;
                                                                        if (_14448 < 0.0)
                                                                        {
                                                                            _14445 = -_14448;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14445 = max(_14448 - _14444, 0.0);
                                                                        }
                                                                        vec4 _14194 = clamp(vec4(_14205.x, _14244.x, _14283.x, _14322.x), vec4(_13940 * (-0.119999997317790985107421875)), vec4(1000.0 * _13945)) * (vec4(_14205.w, _14244.w, _14283.w, _14322.w) * vec4(clamp(2.0 - (_14361 * 2.5), 0.0, 1.0), clamp(2.0 - (_14389 * 2.5), 0.0, 1.0), clamp(2.0 - (_14417 * 2.5), 0.0, 1.0), clamp(2.0 - (_14445 * 2.5), 0.0, 1.0)));
                                                                        float _14197 = _14142.x;
                                                                        float _14203 = mix(mix(_14194.x, _14194.y, _14197), mix(_14194.z, _14194.w, _14197), _14142.y);
                                                                        vec2 _13876;
                                                                        int _13877;
                                                                        if (_14203 < (-0.00200000009499490261077880859375))
                                                                        {
                                                                            vec3 _13952 = normalize(snowRelative);
                                                                            vec2 _13958 = _13952.xy / vec2(max(-_13952.z, 0.25));
                                                                            _13876 = _13923;
                                                                            _13875 = 0.0;
                                                                            float _13878 = -_14203;
                                                                            _13877 = 0;
                                                                            vec2 _13885;
                                                                            vec2 _13886;
                                                                            vec4 _14547;
                                                                            bool _14548;
                                                                            vec4 _14586;
                                                                            bool _14587;
                                                                            vec4 _14625;
                                                                            bool _14626;
                                                                            vec4 _14664;
                                                                            bool _14665;
                                                                            float _14702;
                                                                            float _14703;
                                                                            float _14730;
                                                                            float _14731;
                                                                            float _14758;
                                                                            float _14759;
                                                                            float _14786;
                                                                            float _14787;
                                                                            vec4 _14889;
                                                                            bool _14890;
                                                                            vec4 _14928;
                                                                            bool _14929;
                                                                            vec4 _14967;
                                                                            bool _14968;
                                                                            vec4 _15006;
                                                                            bool _15007;
                                                                            float _15044;
                                                                            float _15045;
                                                                            float _15072;
                                                                            float _15073;
                                                                            float _15100;
                                                                            float _15101;
                                                                            float _15128;
                                                                            float _15129;
                                                                            SPIRV_CROSS_LOOP
                                                                            for (;;)
                                                                            {
                                                                                if (!(_13877 < 24))
                                                                                {
                                                                                    break;
                                                                                }
                                                                                vec2 _13969 = _13876;
                                                                                vec2 _13970 = _13969 + (_13958 * 0.00583333335816860198974609375);
                                                                                float _13971 = _13875;
                                                                                float _13972 = _13971 + 0.00583333335816860198974609375;
                                                                                vec2 _14480 = (_13970 / vec2(gi.snow2.z)) - vec2(0.5);
                                                                                ivec2 _14482 = ivec2(floor(_14480));
                                                                                vec2 _14484 = _14480 - vec2(_14482);
                                                                                {
                                                                                    int _14555 = int(gi.snow2.w);
                                                                                    ivec2 _14559 = _14482 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_14559, ivec2(0))))
                                                                                    {
                                                                                        _14548 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14548 = any(greaterThanEqual(_14559, ivec2(_14555)));
                                                                                    }
                                                                                    if (_14548)
                                                                                    {
                                                                                        _14547 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14547 = texelFetch(_22269, ivec3(((_14482 - ivec2(_14555) * (_14482 / ivec2(_14555))) + ivec2(_14555)) - ivec2(_14555) * (((_14482 - ivec2(_14555) * (_14482 / ivec2(_14555))) + ivec2(_14555)) / ivec2(_14555)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                ivec2 _14486 = _14482 + ivec2(1, 0);
                                                                                {
                                                                                    int _14594 = int(gi.snow2.w);
                                                                                    ivec2 _14598 = _14486 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_14598, ivec2(0))))
                                                                                    {
                                                                                        _14587 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14587 = any(greaterThanEqual(_14598, ivec2(_14594)));
                                                                                    }
                                                                                    if (_14587)
                                                                                    {
                                                                                        _14586 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14586 = texelFetch(_22269, ivec3(((_14486 - ivec2(_14594) * (_14486 / ivec2(_14594))) + ivec2(_14594)) - ivec2(_14594) * (((_14486 - ivec2(_14594) * (_14486 / ivec2(_14594))) + ivec2(_14594)) / ivec2(_14594)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                ivec2 _14488 = _14482 + ivec2(0, 1);
                                                                                {
                                                                                    int _14633 = int(gi.snow2.w);
                                                                                    ivec2 _14637 = _14488 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_14637, ivec2(0))))
                                                                                    {
                                                                                        _14626 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14626 = any(greaterThanEqual(_14637, ivec2(_14633)));
                                                                                    }
                                                                                    if (_14626)
                                                                                    {
                                                                                        _14625 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14625 = texelFetch(_22269, ivec3(((_14488 - ivec2(_14633) * (_14488 / ivec2(_14633))) + ivec2(_14633)) - ivec2(_14633) * (((_14488 - ivec2(_14633) * (_14488 / ivec2(_14633))) + ivec2(_14633)) / ivec2(_14633)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                ivec2 _14490 = _14482 + ivec2(1);
                                                                                {
                                                                                    int _14672 = int(gi.snow2.w);
                                                                                    ivec2 _14676 = _14490 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_14676, ivec2(0))))
                                                                                    {
                                                                                        _14665 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14665 = any(greaterThanEqual(_14676, ivec2(_14672)));
                                                                                    }
                                                                                    if (_14665)
                                                                                    {
                                                                                        _14664 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14664 = texelFetch(_22269, ivec3(((_14490 - ivec2(_14672) * (_14490 / ivec2(_14672))) + ivec2(_14672)) - ivec2(_14672) * (((_14490 - ivec2(_14672) * (_14490 / ivec2(_14672))) + ivec2(_14672)) / ivec2(_14672)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                vec4 _14513 = ((vec4(_14547.y, _14586.y, _14625.y, _14664.y) * 8.0) + vec4(_14547.z, _14586.z, _14625.z, _14664.z)) + vec4(gi.snow1.y);
                                                                                float _14706 = _13947 - _14513.x;
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _14702 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14702 = 0.0;
                                                                                }
                                                                                if (_14706 < 0.0)
                                                                                {
                                                                                    _14703 = -_14706;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14703 = max(_14706 - _14702, 0.0);
                                                                                }
                                                                                float _14734 = _13947 - _14513.y;
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _14730 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14730 = 0.0;
                                                                                }
                                                                                if (_14734 < 0.0)
                                                                                {
                                                                                    _14731 = -_14734;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14731 = max(_14734 - _14730, 0.0);
                                                                                }
                                                                                float _14762 = _13947 - _14513.z;
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _14758 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14758 = 0.0;
                                                                                }
                                                                                if (_14762 < 0.0)
                                                                                {
                                                                                    _14759 = -_14762;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14759 = max(_14762 - _14758, 0.0);
                                                                                }
                                                                                float _14790 = _13947 - _14513.w;
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _14786 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14786 = 0.0;
                                                                                }
                                                                                if (_14790 < 0.0)
                                                                                {
                                                                                    _14787 = -_14790;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14787 = max(_14790 - _14786, 0.0);
                                                                                }
                                                                                vec4 _14536 = clamp(vec4(_14547.x, _14586.x, _14625.x, _14664.x), vec4(_13940 * (-0.119999997317790985107421875)), vec4(1000.0 * _13945)) * (vec4(_14547.w, _14586.w, _14625.w, _14664.w) * vec4(clamp(2.0 - (_14703 * 2.5), 0.0, 1.0), clamp(2.0 - (_14731 * 2.5), 0.0, 1.0), clamp(2.0 - (_14759 * 2.5), 0.0, 1.0), clamp(2.0 - (_14787 * 2.5), 0.0, 1.0)));
                                                                                float _14539 = _14484.x;
                                                                                float _13975 = (-mix(mix(_14536.x, _14536.y, _14539), mix(_14536.z, _14536.w, _14539), _14484.y)) - _13972;
                                                                                if (_13975 <= 0.0)
                                                                                {
                                                                                    vec2 _13882 = _13876;
                                                                                    vec2 _13883 = _13970;
                                                                                    float _13879 = _13875;
                                                                                    float _13880 = _13972;
                                                                                    float _13881 = _13975;
                                                                                    int _13884 = 0;
                                                                                    SPIRV_CROSS_UNROLL
                                                                                    for (;;)
                                                                                    {
                                                                                        if (!(_13884 < 5))
                                                                                        {
                                                                                            break;
                                                                                        }
                                                                                        vec2 _13991 = (_13882 + _13883) * 0.5;
                                                                                        float _13992 = _13879;
                                                                                        float _13995 = (_13992 + _13880) * 0.5;
                                                                                        vec2 _14822 = (_13991 / vec2(gi.snow2.z)) - vec2(0.5);
                                                                                        ivec2 _14824 = ivec2(floor(_14822));
                                                                                        vec2 _14826 = _14822 - vec2(_14824);
                                                                                        {
                                                                                            int _14897 = int(gi.snow2.w);
                                                                                            ivec2 _14901 = _14824 - ivec2(gi.snow2.xy);
                                                                                            if (any(lessThan(_14901, ivec2(0))))
                                                                                            {
                                                                                                _14890 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14890 = any(greaterThanEqual(_14901, ivec2(_14897)));
                                                                                            }
                                                                                            if (_14890)
                                                                                            {
                                                                                                _14889 = vec4(0.0);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14889 = texelFetch(_22269, ivec3(((_14824 - ivec2(_14897) * (_14824 / ivec2(_14897))) + ivec2(_14897)) - ivec2(_14897) * (((_14824 - ivec2(_14897) * (_14824 / ivec2(_14897))) + ivec2(_14897)) / ivec2(_14897)), 0).xy, 0);
                                                                                            }
                                                                                        }
                                                                                        ivec2 _14828 = _14824 + ivec2(1, 0);
                                                                                        {
                                                                                            int _14936 = int(gi.snow2.w);
                                                                                            ivec2 _14940 = _14828 - ivec2(gi.snow2.xy);
                                                                                            if (any(lessThan(_14940, ivec2(0))))
                                                                                            {
                                                                                                _14929 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14929 = any(greaterThanEqual(_14940, ivec2(_14936)));
                                                                                            }
                                                                                            if (_14929)
                                                                                            {
                                                                                                _14928 = vec4(0.0);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14928 = texelFetch(_22269, ivec3(((_14828 - ivec2(_14936) * (_14828 / ivec2(_14936))) + ivec2(_14936)) - ivec2(_14936) * (((_14828 - ivec2(_14936) * (_14828 / ivec2(_14936))) + ivec2(_14936)) / ivec2(_14936)), 0).xy, 0);
                                                                                            }
                                                                                        }
                                                                                        ivec2 _14830 = _14824 + ivec2(0, 1);
                                                                                        {
                                                                                            int _14975 = int(gi.snow2.w);
                                                                                            ivec2 _14979 = _14830 - ivec2(gi.snow2.xy);
                                                                                            if (any(lessThan(_14979, ivec2(0))))
                                                                                            {
                                                                                                _14968 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14968 = any(greaterThanEqual(_14979, ivec2(_14975)));
                                                                                            }
                                                                                            if (_14968)
                                                                                            {
                                                                                                _14967 = vec4(0.0);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14967 = texelFetch(_22269, ivec3(((_14830 - ivec2(_14975) * (_14830 / ivec2(_14975))) + ivec2(_14975)) - ivec2(_14975) * (((_14830 - ivec2(_14975) * (_14830 / ivec2(_14975))) + ivec2(_14975)) / ivec2(_14975)), 0).xy, 0);
                                                                                            }
                                                                                        }
                                                                                        ivec2 _14832 = _14824 + ivec2(1);
                                                                                        {
                                                                                            int _15014 = int(gi.snow2.w);
                                                                                            ivec2 _15018 = _14832 - ivec2(gi.snow2.xy);
                                                                                            if (any(lessThan(_15018, ivec2(0))))
                                                                                            {
                                                                                                _15007 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _15007 = any(greaterThanEqual(_15018, ivec2(_15014)));
                                                                                            }
                                                                                            if (_15007)
                                                                                            {
                                                                                                _15006 = vec4(0.0);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _15006 = texelFetch(_22269, ivec3(((_14832 - ivec2(_15014) * (_14832 / ivec2(_15014))) + ivec2(_15014)) - ivec2(_15014) * (((_14832 - ivec2(_15014) * (_14832 / ivec2(_15014))) + ivec2(_15014)) / ivec2(_15014)), 0).xy, 0);
                                                                                            }
                                                                                        }
                                                                                        vec4 _14855 = ((vec4(_14889.y, _14928.y, _14967.y, _15006.y) * 8.0) + vec4(_14889.z, _14928.z, _14967.z, _15006.z)) + vec4(gi.snow1.y);
                                                                                        float _15048 = _13947 - _14855.x;
                                                                                        if (gi.snow4.x > 0.0)
                                                                                        {
                                                                                            _15044 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15044 = 0.0;
                                                                                        }
                                                                                        if (_15048 < 0.0)
                                                                                        {
                                                                                            _15045 = -_15048;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15045 = max(_15048 - _15044, 0.0);
                                                                                        }
                                                                                        float _15076 = _13947 - _14855.y;
                                                                                        if (gi.snow4.x > 0.0)
                                                                                        {
                                                                                            _15072 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15072 = 0.0;
                                                                                        }
                                                                                        if (_15076 < 0.0)
                                                                                        {
                                                                                            _15073 = -_15076;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15073 = max(_15076 - _15072, 0.0);
                                                                                        }
                                                                                        float _15104 = _13947 - _14855.z;
                                                                                        if (gi.snow4.x > 0.0)
                                                                                        {
                                                                                            _15100 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15100 = 0.0;
                                                                                        }
                                                                                        if (_15104 < 0.0)
                                                                                        {
                                                                                            _15101 = -_15104;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15101 = max(_15104 - _15100, 0.0);
                                                                                        }
                                                                                        float _15132 = _13947 - _14855.w;
                                                                                        if (gi.snow4.x > 0.0)
                                                                                        {
                                                                                            _15128 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15128 = 0.0;
                                                                                        }
                                                                                        if (_15132 < 0.0)
                                                                                        {
                                                                                            _15129 = -_15132;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15129 = max(_15132 - _15128, 0.0);
                                                                                        }
                                                                                        vec4 _14878 = clamp(vec4(_14889.x, _14928.x, _14967.x, _15006.x), vec4(_13940 * (-0.119999997317790985107421875)), vec4(1000.0 * _13945)) * (vec4(_14889.w, _14928.w, _14967.w, _15006.w) * vec4(clamp(2.0 - (_15045 * 2.5), 0.0, 1.0), clamp(2.0 - (_15073 * 2.5), 0.0, 1.0), clamp(2.0 - (_15101 * 2.5), 0.0, 1.0), clamp(2.0 - (_15129 * 2.5), 0.0, 1.0)));
                                                                                        float _14881 = _14826.x;
                                                                                        float _13998 = (-mix(mix(_14878.x, _14878.y, _14881), mix(_14878.z, _14878.w, _14881), _14826.y)) - _13995;
                                                                                        if (_13998 > 0.0)
                                                                                        {
                                                                                            _13885 = _13991;
                                                                                            _13886 = _13883;
                                                                                            _13879 = _13995;
                                                                                            _13878 = _13998;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _13885 = _13882;
                                                                                            _13886 = _13991;
                                                                                            _13880 = _13995;
                                                                                            _13881 = _13998;
                                                                                        }
                                                                                        _13882 = _13885;
                                                                                        _13883 = _13886;
                                                                                        _13884++;
                                                                                        continue;
                                                                                    }
                                                                                    _13876 = mix(_13882, _13883, vec2(_13878 / max(_13878 - _13881, 9.9999997473787516355514526367188e-06)));
                                                                                    break;
                                                                                }
                                                                                _13876 = _13970;
                                                                                _13875 = _13972;
                                                                                _13878 = _13975;
                                                                                _13877++;
                                                                                continue;
                                                                            }
                                                                        }
                                                                        else
                                                                        {
                                                                            _13876 = _13923;
                                                                        }
                                                                        vec2 _15171 = (_13876 / vec2(gi.snow2.z)) - vec2(0.5);
                                                                        ivec2 _15173 = ivec2(floor(_15171));
                                                                        vec2 _15175 = _15171 - vec2(_15173);
                                                                        vec2 _15177 = vec2(1.0) - _15175;
                                                                        float _15178 = _15177.x;
                                                                        float _15181 = _15175.x;
                                                                        float _15182 = 3.0 * _15181;
                                                                        float _15183 = _15182 * _15181;
                                                                        vec4 _15199 = vec4((_15178 * _15178) * _15178, (_15181 * (_15183 - (6.0 * _15181))) + 4.0, ((((((-3.0) * _15181) * _15181) * _15181) + _15183) + _15182) + 1.0, (_15181 * _15181) * _15181) * vec4(0.16666667163372039794921875);
                                                                        float _15200 = _15177.y;
                                                                        float _15203 = _15175.y;
                                                                        float _15204 = 3.0 * _15203;
                                                                        float _15205 = _15204 * _15203;
                                                                        vec4 _15156 = vec4((_15200 * _15200) * _15200, (_15203 * (_15205 - (6.0 * _15203))) + 4.0, ((((((-3.0) * _15203) * _15203) * _15203) + _15205) + _15204) + 1.0, (_15203 * _15203) * _15203) * vec4(0.16666667163372039794921875);
                                                                        vec4 _15234 = vec4(((-0.5) * _15178) * _15178, _15181 * ((1.5 * _15181) - 2.0), ((((-1.5) * _15181) * _15181) + _15181) + 0.5, (0.5 * _15181) * _15181);
                                                                        vec4 _15157 = vec4(((-0.5) * _15200) * _15200, _15203 * ((1.5 * _15203) - 2.0), ((((-1.5) * _15203) * _15203) + _15203) + 0.5, (0.5 * _15203) * _15203);
                                                                        vec2 _15158 = vec2(0.0);
                                                                        int _15159 = 0;
                                                                        vec4 _15161;
                                                                        vec4 _15333;
                                                                        bool _15334;
                                                                        float _15371;
                                                                        float _15372;
                                                                        SPIRV_CROSS_UNROLL
                                                                        for (;;)
                                                                        {
                                                                            if (!(_15159 < 4))
                                                                            {
                                                                                break;
                                                                            }
                                                                            int _15162 = 0;
                                                                            SPIRV_CROSS_UNROLL
                                                                            for (;;)
                                                                            {
                                                                                if (!(_15162 < 4))
                                                                                {
                                                                                    break;
                                                                                }
                                                                                ivec2 _15269 = _15173 + ivec2(_15162 - 1, _15159 - 1);
                                                                                {
                                                                                    int _15341 = int(gi.snow2.w);
                                                                                    ivec2 _15345 = _15269 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_15345, ivec2(0))))
                                                                                    {
                                                                                        _15334 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15334 = any(greaterThanEqual(_15345, ivec2(_15341)));
                                                                                    }
                                                                                    if (_15334)
                                                                                    {
                                                                                        _15333 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15333 = texelFetch(_22269, ivec3(((_15269 - ivec2(_15341) * (_15269 / ivec2(_15341))) + ivec2(_15341)) - ivec2(_15341) * (((_15269 - ivec2(_15341) * (_15269 / ivec2(_15341))) + ivec2(_15341)) / ivec2(_15341)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                float _15375 = _13947 - (((_15333.y * 8.0) + _15333.z) + gi.snow1.y);
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _15371 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _15371 = 0.0;
                                                                                }
                                                                                if (_15375 < 0.0)
                                                                                {
                                                                                    _15372 = -_15375;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _15372 = max(_15375 - _15371, 0.0);
                                                                                }
                                                                                _15161[_15162] = (clamp(_15333.x, _13940 * (-0.119999997317790985107421875), 1000.0 * _13945) * _15333.w) * clamp(2.0 - (_15372 * 2.5), 0.0, 1.0);
                                                                                _15162++;
                                                                                continue;
                                                                            }
                                                                            vec2 _22219 = _15158;
                                                                            _22219.x = _22219.x + (dot(_15234, _15161) * _15156[_15159]);
                                                                            _22219.y = _22219.y + (dot(_15199, _15161) * _15157[_15159]);
                                                                            _15158 = _22219;
                                                                            _15159++;
                                                                            continue;
                                                                        }
                                                                        vec2 _13887 = _15158 / vec2(gi.snow2.z);
                                                                        vec2 _15416 = (_13876 / vec2(gi.snow2.z)) - vec2(0.5);
                                                                        ivec2 _15418 = ivec2(floor(_15416));
                                                                        vec2 _15420 = _15416 - vec2(_15418);
                                                                        vec2 _15422 = vec2(1.0) - _15420;
                                                                        float _15423 = _15422.x;
                                                                        float _15426 = _15420.x;
                                                                        float _15427 = 3.0 * _15426;
                                                                        float _15428 = _15427 * _15426;
                                                                        vec4 _15444 = vec4((_15423 * _15423) * _15423, (_15426 * (_15428 - (6.0 * _15426))) + 4.0, ((((((-3.0) * _15426) * _15426) * _15426) + _15428) + _15427) + 1.0, (_15426 * _15426) * _15426) * vec4(0.16666667163372039794921875);
                                                                        float _15445 = _15422.y;
                                                                        float _15448 = _15420.y;
                                                                        float _15449 = 3.0 * _15448;
                                                                        float _15450 = _15449 * _15448;
                                                                        vec4 _15401 = vec4((_15445 * _15445) * _15445, (_15448 * (_15450 - (6.0 * _15448))) + 4.0, ((((((-3.0) * _15448) * _15448) * _15448) + _15450) + _15449) + 1.0, (_15448 * _15448) * _15448) * vec4(0.16666667163372039794921875);
                                                                        int _15404 = 0;
                                                                        float _15405 = 0.0;
                                                                        vec4 _15406;
                                                                        vec4 _15578;
                                                                        bool _15579;
                                                                        float _15616;
                                                                        float _15617;
                                                                        SPIRV_CROSS_UNROLL
                                                                        for (;;)
                                                                        {
                                                                            if (!(_15404 < 4))
                                                                            {
                                                                                break;
                                                                            }
                                                                            int _15407 = 0;
                                                                            SPIRV_CROSS_UNROLL
                                                                            for (;;)
                                                                            {
                                                                                if (!(_15407 < 4))
                                                                                {
                                                                                    break;
                                                                                }
                                                                                ivec2 _15514 = _15418 + ivec2(_15407 - 1, _15404 - 1);
                                                                                {
                                                                                    int _15586 = int(gi.snow2.w);
                                                                                    ivec2 _15590 = _15514 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_15590, ivec2(0))))
                                                                                    {
                                                                                        _15579 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15579 = any(greaterThanEqual(_15590, ivec2(_15586)));
                                                                                    }
                                                                                    if (_15579)
                                                                                    {
                                                                                        _15578 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15578 = texelFetch(_22269, ivec3(((_15514 - ivec2(_15586) * (_15514 / ivec2(_15586))) + ivec2(_15586)) - ivec2(_15586) * (((_15514 - ivec2(_15586) * (_15514 / ivec2(_15586))) + ivec2(_15586)) / ivec2(_15586)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                float _15620 = _13947 - (((_15578.y * 8.0) + _15578.z) + gi.snow1.y);
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _15616 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _15616 = 0.0;
                                                                                }
                                                                                if (_15620 < 0.0)
                                                                                {
                                                                                    _15617 = -_15620;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _15617 = max(_15620 - _15616, 0.0);
                                                                                }
                                                                                _15406[_15407] = (clamp(_15578.x, -100.0, 1000.0 * 1.0) * _15578.w) * clamp(2.0 - (_15617 * 2.5), 0.0, 1.0);
                                                                                _15407++;
                                                                                continue;
                                                                            }
                                                                            int _15544 = _15404;
                                                                            _15404++;
                                                                            _15405 += (dot(_15444, _15406) * _15401[_15544]);
                                                                            continue;
                                                                        }
                                                                        if (all(lessThan(abs(_13887), vec2(9.9999997473787516355514526367188e-05))))
                                                                        {
                                                                            _13873 = abs(_15405) < 9.9999997473787516355514526367188e-05;
                                                                        }
                                                                        else
                                                                        {
                                                                            _13873 = false;
                                                                        }
                                                                        if (_13873)
                                                                        {
                                                                            _20339 = _20355;
                                                                            _20340 = _20356;
                                                                            _20341 = _20357;
                                                                        }
                                                                        else
                                                                        {
                                                                            _20355 = normalize(mix(_3120, normalize(_3120 + vec3(-_13887, 0.0)), vec3(buried)));
                                                                            _20356 = clamp((-_15405) / max(0.100000001490116119384765625, gi.snow0.y * 0.60000002384185791015625), 0.0, 1.0) * buried;
                                                                            float _14067 = _1864.z;
                                                                            if (_14067 > 0.0199999995529651641845703125)
                                                                            {
                                                                                _13873 = _15405 < (-0.0040000001899898052215576171875);
                                                                            }
                                                                            else
                                                                            {
                                                                                _13873 = false;
                                                                            }
                                                                            if (_13873)
                                                                            {
                                                                                _13873 = _13874 < 1.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _13873 = false;
                                                                            }
                                                                            if (_13873)
                                                                            {
                                                                                vec2 _14081 = _1864.xy;
                                                                                float _14082 = length(_14081);
                                                                                vec2 _14085 = _14081 / vec2(max(_14082, 9.9999997473787516355514526367188e-05));
                                                                                float _14087 = _14067 / max(_14082, 9.9999997473787516355514526367188e-05);
                                                                                float _14090 = max(gi.snow2.z * 1.5, _15405 * (-0.3499999940395355224609375));
                                                                                _13875 = 1.0;
                                                                                _13877 = 1;
                                                                                vec4 _15719;
                                                                                bool _15720;
                                                                                vec4 _15758;
                                                                                bool _15759;
                                                                                vec4 _15797;
                                                                                bool _15798;
                                                                                vec4 _15836;
                                                                                bool _15837;
                                                                                float _15874;
                                                                                float _15875;
                                                                                float _15902;
                                                                                float _15903;
                                                                                float _15930;
                                                                                float _15931;
                                                                                float _15958;
                                                                                float _15959;
                                                                                SPIRV_CROSS_LOOP
                                                                                for (;;)
                                                                                {
                                                                                    if (!(_13877 <= 6))
                                                                                    {
                                                                                        break;
                                                                                    }
                                                                                    float _14101 = float(_13877) * _14090;
                                                                                    vec2 _15652 = ((_13876 + (_14085 * _14101)) / vec2(gi.snow2.z)) - vec2(0.5);
                                                                                    ivec2 _15654 = ivec2(floor(_15652));
                                                                                    vec2 _15656 = _15652 - vec2(_15654);
                                                                                    {
                                                                                        int _15727 = int(gi.snow2.w);
                                                                                        ivec2 _15731 = _15654 - ivec2(gi.snow2.xy);
                                                                                        if (any(lessThan(_15731, ivec2(0))))
                                                                                        {
                                                                                            _15720 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15720 = any(greaterThanEqual(_15731, ivec2(_15727)));
                                                                                        }
                                                                                        if (_15720)
                                                                                        {
                                                                                            _15719 = vec4(0.0);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15719 = texelFetch(_22269, ivec3(((_15654 - ivec2(_15727) * (_15654 / ivec2(_15727))) + ivec2(_15727)) - ivec2(_15727) * (((_15654 - ivec2(_15727) * (_15654 / ivec2(_15727))) + ivec2(_15727)) / ivec2(_15727)), 0).xy, 0);
                                                                                        }
                                                                                    }
                                                                                    ivec2 _15658 = _15654 + ivec2(1, 0);
                                                                                    {
                                                                                        int _15766 = int(gi.snow2.w);
                                                                                        ivec2 _15770 = _15658 - ivec2(gi.snow2.xy);
                                                                                        if (any(lessThan(_15770, ivec2(0))))
                                                                                        {
                                                                                            _15759 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15759 = any(greaterThanEqual(_15770, ivec2(_15766)));
                                                                                        }
                                                                                        if (_15759)
                                                                                        {
                                                                                            _15758 = vec4(0.0);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15758 = texelFetch(_22269, ivec3(((_15658 - ivec2(_15766) * (_15658 / ivec2(_15766))) + ivec2(_15766)) - ivec2(_15766) * (((_15658 - ivec2(_15766) * (_15658 / ivec2(_15766))) + ivec2(_15766)) / ivec2(_15766)), 0).xy, 0);
                                                                                        }
                                                                                    }
                                                                                    ivec2 _15660 = _15654 + ivec2(0, 1);
                                                                                    {
                                                                                        int _15805 = int(gi.snow2.w);
                                                                                        ivec2 _15809 = _15660 - ivec2(gi.snow2.xy);
                                                                                        if (any(lessThan(_15809, ivec2(0))))
                                                                                        {
                                                                                            _15798 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15798 = any(greaterThanEqual(_15809, ivec2(_15805)));
                                                                                        }
                                                                                        if (_15798)
                                                                                        {
                                                                                            _15797 = vec4(0.0);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15797 = texelFetch(_22269, ivec3(((_15660 - ivec2(_15805) * (_15660 / ivec2(_15805))) + ivec2(_15805)) - ivec2(_15805) * (((_15660 - ivec2(_15805) * (_15660 / ivec2(_15805))) + ivec2(_15805)) / ivec2(_15805)), 0).xy, 0);
                                                                                        }
                                                                                    }
                                                                                    ivec2 _15662 = _15654 + ivec2(1);
                                                                                    {
                                                                                        int _15844 = int(gi.snow2.w);
                                                                                        ivec2 _15848 = _15662 - ivec2(gi.snow2.xy);
                                                                                        if (any(lessThan(_15848, ivec2(0))))
                                                                                        {
                                                                                            _15837 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15837 = any(greaterThanEqual(_15848, ivec2(_15844)));
                                                                                        }
                                                                                        if (_15837)
                                                                                        {
                                                                                            _15836 = vec4(0.0);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15836 = texelFetch(_22269, ivec3(((_15662 - ivec2(_15844) * (_15662 / ivec2(_15844))) + ivec2(_15844)) - ivec2(_15844) * (((_15662 - ivec2(_15844) * (_15662 / ivec2(_15844))) + ivec2(_15844)) / ivec2(_15844)), 0).xy, 0);
                                                                                        }
                                                                                    }
                                                                                    vec4 _15685 = ((vec4(_15719.y, _15758.y, _15797.y, _15836.y) * 8.0) + vec4(_15719.z, _15758.z, _15797.z, _15836.z)) + vec4(gi.snow1.y);
                                                                                    float _15878 = _13947 - _15685.x;
                                                                                    if (gi.snow4.x > 0.0)
                                                                                    {
                                                                                        _15874 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15874 = 0.0;
                                                                                    }
                                                                                    if (_15878 < 0.0)
                                                                                    {
                                                                                        _15875 = -_15878;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15875 = max(_15878 - _15874, 0.0);
                                                                                    }
                                                                                    float _15906 = _13947 - _15685.y;
                                                                                    if (gi.snow4.x > 0.0)
                                                                                    {
                                                                                        _15902 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15902 = 0.0;
                                                                                    }
                                                                                    if (_15906 < 0.0)
                                                                                    {
                                                                                        _15903 = -_15906;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15903 = max(_15906 - _15902, 0.0);
                                                                                    }
                                                                                    float _15934 = _13947 - _15685.z;
                                                                                    if (gi.snow4.x > 0.0)
                                                                                    {
                                                                                        _15930 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15930 = 0.0;
                                                                                    }
                                                                                    if (_15934 < 0.0)
                                                                                    {
                                                                                        _15931 = -_15934;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15931 = max(_15934 - _15930, 0.0);
                                                                                    }
                                                                                    float _15962 = _13947 - _15685.w;
                                                                                    if (gi.snow4.x > 0.0)
                                                                                    {
                                                                                        _15958 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15958 = 0.0;
                                                                                    }
                                                                                    if (_15962 < 0.0)
                                                                                    {
                                                                                        _15959 = -_15962;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15959 = max(_15962 - _15958, 0.0);
                                                                                    }
                                                                                    vec4 _15708 = clamp(vec4(_15719.x, _15758.x, _15797.x, _15836.x), vec4(-100.0), vec4(1000.0 * 1.0)) * (vec4(_15719.w, _15758.w, _15797.w, _15836.w) * vec4(clamp(2.0 - (_15875 * 2.5), 0.0, 1.0), clamp(2.0 - (_15903 * 2.5), 0.0, 1.0), clamp(2.0 - (_15931 * 2.5), 0.0, 1.0), clamp(2.0 - (_15959 * 2.5), 0.0, 1.0)));
                                                                                    float _15711 = _15656.x;
                                                                                    _13875 = min(_13875, clamp((((_15405 + (_14087 * _14101)) - mix(mix(_15708.x, _15708.y, _15711), mix(_15708.z, _15708.w, _15711), _15656.y)) / (0.00999999977648258209228515625 + (_14101 * 0.039999999105930328369140625))) + 0.5, 0.0, 1.0));
                                                                                    _13877++;
                                                                                    continue;
                                                                                }
                                                                                _20357 = mix(1.0, mix(0.5, 1.0, _13875), buried * _13940);
                                                                            }
                                                                            _20339 = _20355;
                                                                            _20340 = _20356;
                                                                            _20341 = _20357;
                                                                        }
                                                                    }
                                                                }
                                                                _21460 = _20340;
                                                                _21461 = _20341;
                                                                normal = _20339;
                                                                albedo = mix(albedo, vec3(0.800000011920928955078125) * (1.0 - (0.0500000007450580596923828125 * _20340)), _3118);
                                                            }
                                                            float visibility;
                                                            if (debugView == 31)
                                                            {
                                                                if (gi.snow2.w > 0.0)
                                                                {
                                                                    visibility = 1.0;
                                                                }
                                                                else
                                                                {
                                                                    visibility = 0.0;
                                                                }
                                                                entryPointParam_fragmentMain = vec4(buried, buried * (1.0 - clamp(_21460 * 4.0, 0.0, 1.0)), buried * visibility, 1.0);
                                                            }
                                                            else
                                                            {
                                                                vec3 flashDir;
                                                                vec3 _15987;
                                                                {
                                                                    flashDir = vec3(0.0, 0.0, 1.0);
                                                                    if (!(gi.flashlight.position.w > 0.0))
                                                                    {
                                                                        _15987 = vec3(0.0);
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _15988;
                                                                        vec3 _16025;
                                                                        {
                                                                            vec3 _16035 = _10855 - gi.flashlight.position.xyz;
                                                                            float _16036 = dot(_16035, _16035);
                                                                            float _16038 = sqrt(max(_16036, 9.9999999392252902907785028219223e-09));
                                                                            float _15989 = _16038;
                                                                            _15988 = (-_16035) / vec3(_16038);
                                                                            bool _16026;
                                                                            if (gi.flashlight.position.w <= 0.0)
                                                                            {
                                                                                _16026 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _16026 = _15989 >= gi.flashlight.position.w;
                                                                            }
                                                                            if (_16026)
                                                                            {
                                                                                _16025 = vec3(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                vec3 _16053 = -_15988;
                                                                                float _16092;
                                                                                {
                                                                                    float _16102 = dot(gi.flashlight.axis.xyz, _16053);
                                                                                    bool _16093;
                                                                                    if (_16102 <= gi.flashlight.axis.w)
                                                                                    {
                                                                                        _16093 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _16093 = _16102 <= 0.0;
                                                                                    }
                                                                                    if (_16093)
                                                                                    {
                                                                                        _16092 = 0.0;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        float _16121 = (sqrt(max(1.0 - (_16102 * _16102), 0.0)) / _16102) / max(gi.flashlight.cone.x, 9.9999997473787516355514526367188e-05);
                                                                                        float _16133 = _16121 - 0.86000001430511474609375;
                                                                                        vec3 _16145 = cross(gi.flashlight.up.xyz, gi.flashlight.axis.xyz);
                                                                                        float _16146 = length(_16145);
                                                                                        vec3 _16094;
                                                                                        if (_16146 > 9.9999997473787516355514526367188e-05)
                                                                                        {
                                                                                            _16094 = _16145 / vec3(_16146);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _16094 = vec3(1.0, 0.0, 0.0);
                                                                                        }
                                                                                        float _16159 = atan(dot(_16053, cross(gi.flashlight.axis.xyz, _16094)), dot(_16053, _16094) + 9.9999999747524270787835121154785e-07);
                                                                                        _16092 = max(((((0.550000011920928955078125 * exp(-((_16121 * _16121) / max((0.300000011920928955078125 * gi.flashlight.cone.y) * gi.flashlight.cone.y, 9.9999997473787516355514526367188e-05)))) + (0.449999988079071044921875 * (1.0 - smoothstep(gi.flashlight.cone.y, 1.0, _16121)))) + (0.070000000298023223876953125 * exp((_16133 * _16133) * (-249.9999847412109375)))) * ((1.0 + ((0.04500000178813934326171875 * _16121) * sin((5.0 * _16159) + 1.2999999523162841796875))) + (0.02999999932944774627685546875 * sin((33.0 * _16121) + (2.0 * _16159))))) + ((1.0 - smoothstep(1.0, gi.flashlight.cone.z, _16121)) * gi.flashlight.cone.w), 0.0);
                                                                                    }
                                                                                }
                                                                                if (_16092 <= 0.0)
                                                                                {
                                                                                    _16025 = vec3(0.0);
                                                                                }
                                                                                else
                                                                                {
                                                                                    float _16059 = _16036 / (gi.flashlight.position.w * gi.flashlight.position.w);
                                                                                    float _16062 = clamp(1.0 - (_16059 * _16059), 0.0, 1.0);
                                                                                    if (true)
                                                                                    {
                                                                                        _16026 = _15989 > 5.0;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _16026 = false;
                                                                                    }
                                                                                    float _16027;
                                                                                    if (_16026)
                                                                                    {
                                                                                        _16027 = pow(_15989 * 0.20000000298023223876953125, gi.flashlight.control.z);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _16027 = 1.0;
                                                                                    }
                                                                                    _16025 = gi.flashlight.colour.xyz * (((_16092 * (_16062 * _16062)) * _16027) / max(_16036, gi.flashlight.colour.w));
                                                                                }
                                                                            }
                                                                        }
                                                                        if (all(lessThanEqual(_16025, vec3(0.0))))
                                                                        {
                                                                            _15987 = vec3(0.0);
                                                                        }
                                                                        else
                                                                        {
                                                                            vec3 _16008 = normalize((vec4(_15988, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz);
                                                                            flashDir = _16008;
                                                                            if (dot(normal, _16008) <= 0.0)
                                                                            {
                                                                                _15987 = vec3(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                float _16183;
                                                                                {
                                                                                    if (gi.flashlight.control.x <= 0.5)
                                                                                    {
                                                                                        _16183 = 1.0;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _16183 = clamp(texelFetch(_22260, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0).x, 0.0, 1.0);
                                                                                    }
                                                                                }
                                                                                _15987 = _16025 * _16183;
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                vec3 flashDiffuse = (albedo * _15987) * max(dot(normal, flashDir), 0.0);
                                                                if (model == 0)
                                                                {
                                                                    vec3 _4180 = (albedo * baked) + flashDiffuse;
                                                                    vec3 _16206;
                                                                    {
                                                                        if (gi.fog.z <= 0.0)
                                                                        {
                                                                            _16206 = _4180;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec4 _16236 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((_10855.z * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                            _16206 = (_4180 * _16236.w) + _16236.xyz;
                                                                        }
                                                                    }
                                                                    entryPointParam_fragmentMain = vec4(_16206, 1.0);
                                                                }
                                                                else
                                                                {
                                                                    float _4188 = max(dot(normal, _1864), 0.0);
                                                                    if (_4188 > 0.0)
                                                                    {
                                                                        lampGridded = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        lampGridded = debugView == 12;
                                                                    }
                                                                    if (lampGridded)
                                                                    {
                                                                        if (gi.probeMisc.w > 0.5)
                                                                        {
                                                                            visibility = textureLod(_22276, input_uv, 0.0).x;
                                                                        }
                                                                        else
                                                                        {
                                                                            _16244 = false;
                                                                            float _16245;
                                                                            {
                                                                                int _16258 = int(gi.shadowConfig.x + 0.5);
                                                                                if (_16258 <= 0)
                                                                                {
                                                                                    _16244 = true;
                                                                                    _16245 = 1.0;
                                                                                }
                                                                                else
                                                                                {
                                                                                    float _16265 = max(gi.probeSky.w, 1.0);
                                                                                    vec3 _16270 = (vec4(_10855, 1.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz;
                                                                                    int _16246 = 0;
                                                                                    bool _16247;
                                                                                    float _16248;
                                                                                    float _16249;
                                                                                    bool _16250;
                                                                                    float _16346;
                                                                                    float _16354;
                                                                                    float _16529;
                                                                                    int _16530;
                                                                                    float _16531;
                                                                                    float _16644;
                                                                                    float _16652;
                                                                                    float _16827;
                                                                                    int _16828;
                                                                                    float _16829;
                                                                                    for (;;)
                                                                                    {
                                                                                        bool _16273_ladder_break = false;
                                                                                        {
                                                                                            if (!(_16246 < 4))
                                                                                            {
                                                                                                _16273_ladder_break = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                if (_16246 >= _16258)
                                                                                                {
                                                                                                    _16273_ladder_break = true;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    float _16283 = _10855.z;
                                                                                                    if (!(_16283 > gi.cascadeSplits[_16246]))
                                                                                                    {
                                                                                                        {
                                                                                                            float _16380 = (2.0 * gi.shadowConfig.w) / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16246])[0].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16246])[1].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16246])[2].x)), 9.9999999747524270787835121154785e-07);
                                                                                                            float _16382 = 2.0 / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16246])[0].z, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16246])[1].z, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16246])[2].z)), 9.9999999747524270787835121154785e-07);
                                                                                                            vec4 _16389 = vec4(_16270 + (normal * (gi.shadowConfig.z * _16380)), 1.0) * spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16246]);
                                                                                                            vec3 _16393 = _16389.xyz / vec3(_16389.w);
                                                                                                            bool _16397 = all(lessThanEqual(abs(_16393.xy), vec2(1.0)));
                                                                                                            _16247 = _16397;
                                                                                                            if (!_16397)
                                                                                                            {
                                                                                                                _16346 = 1.0;
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                float _16408 = ((_16393.z * 0.5) + 0.5) - ((gi.shadowConfig.y * _16380) / _16382);
                                                                                                                float _16427 = max((_16265 * ((2.0 * gi.shadowConfig.w) / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[0].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[1].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[2].x)), 9.9999999747524270787835121154785e-07))) / max(_16380, 9.9999999747524270787835121154785e-07), 1.0);
                                                                                                                vec2 _16434 = vec2((_16393.x * 0.5) + 0.5, 0.5 - (_16393.y * 0.5));
                                                                                                                uvec3 _16436 = uvec3(textureSize(_22272, 0));
                                                                                                                ivec2 _16444 = ivec2(int(_16436.x), int(_16436.y));
                                                                                                                float _16447 = clamp(0.140399992465972900390625 / max(_16380, 9.9999999747524270787835121154785e-07), 2.0, 16.0);
                                                                                                                float _16450 = fract(52.98291778564453125 * fract(dot(gl_FragCoord.xy + vec2(7.0, 3.0), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                                                                float _16451 = sin(_16450);
                                                                                                                float _16452 = cos(_16450);
                                                                                                                int _16350 = 0;
                                                                                                                float _16351 = 0.0;
                                                                                                                float _16352 = 0.0;
                                                                                                                for (;;)
                                                                                                                {
                                                                                                                    if (!(_16350 < 12))
                                                                                                                    {
                                                                                                                        break;
                                                                                                                    }
                                                                                                                    vec4 _16487 = texelFetch(_22272, ivec4(clamp(ivec2((_16434 + (vec2((_4457_frag[_16350].x * _16452) - (_4457_frag[_16350].y * _16451), (_4457_frag[_16350].x * _16451) + (_4457_frag[_16350].y * _16452)) * (_16447 * gi.shadowConfig.w))) * vec2(_16444)), ivec2(0), _16444 - ivec2(1)), _16246, 0).xyz, 0);
                                                                                                                    float _16488 = _16487.x;
                                                                                                                    if (_16488 < _16408)
                                                                                                                    {
                                                                                                                        _16351 += (_16408 - _16488);
                                                                                                                        _16352 += 1.0;
                                                                                                                    }
                                                                                                                    _16350++;
                                                                                                                    continue;
                                                                                                                }
                                                                                                                if (_16352 > 0.0)
                                                                                                                {
                                                                                                                    _16354 = clamp(max(_16427, (((_16351 / _16352) * _16382) * 0.0046799997799098491668701171875) / max(_16380, 9.9999999747524270787835121154785e-07)), 1.0, 24.0);
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    _16354 = _16427;
                                                                                                                }
                                                                                                                vec3 _16517 = vec3(_16434, _16408);
                                                                                                                {
                                                                                                                    if (_16354 <= 1.5)
                                                                                                                    {
                                                                                                                        _16530 = -1;
                                                                                                                        _16531 = 0.0;
                                                                                                                        for (;;)
                                                                                                                        {
                                                                                                                            if (!(_16530 <= 1))
                                                                                                                            {
                                                                                                                                break;
                                                                                                                            }
                                                                                                                            int _16532 = -1;
                                                                                                                            for (;;)
                                                                                                                            {
                                                                                                                                if (!(_16532 <= 1))
                                                                                                                                {
                                                                                                                                    break;
                                                                                                                                }
                                                                                                                                int _16559 = _16532;
                                                                                                                                _16532++;
                                                                                                                                _16531 += spvShadowLod0(_22274, vec4(vec3(_16517.xy + (vec2(float(_16559), float(_16530)) * gi.shadowConfig.w), float(_16246)), _16408));
                                                                                                                                continue;
                                                                                                                            }
                                                                                                                            _16530++;
                                                                                                                            continue;
                                                                                                                        }
                                                                                                                        _16529 = _16531 * 0.111111111938953399658203125;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        float _16591 = fract(52.98291778564453125 * fract(dot(gl_FragCoord.xy, vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                                                                        float _16592 = sin(_16591);
                                                                                                                        float _16593 = cos(_16591);
                                                                                                                        float _16594 = _16354 * gi.shadowConfig.w;
                                                                                                                        _16530 = 0;
                                                                                                                        _16531 = 0.0;
                                                                                                                        for (;;)
                                                                                                                        {
                                                                                                                            if (!(_16530 < 12))
                                                                                                                            {
                                                                                                                                break;
                                                                                                                            }
                                                                                                                            int _16603 = _16530;
                                                                                                                            _16530++;
                                                                                                                            _16531 += spvShadowLod0(_22274, vec4(vec3(_16517.xy + (vec2((_4457_frag[_16603].x * _16593) - (_4457_frag[_16603].y * _16592), (_4457_frag[_16603].x * _16592) + (_4457_frag[_16603].y * _16593)) * _16594), float(_16246)), _16408));
                                                                                                                            continue;
                                                                                                                        }
                                                                                                                        _16529 = _16531 * 0.083333335816860198974609375;
                                                                                                                    }
                                                                                                                }
                                                                                                                _16346 = _16529;
                                                                                                            }
                                                                                                        }
                                                                                                        if (!(!_16247))
                                                                                                        {
                                                                                                            if (_16246 == 0)
                                                                                                            {
                                                                                                                _16248 = 0.0;
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                _16248 = gi.cascadeSplits[_16246 - 1];
                                                                                                            }
                                                                                                            float _16307 = _16248;
                                                                                                            float _16310 = max((gi.cascadeSplits[_16246] - _16307) * 0.100000001490116119384765625, 0.001000000047497451305389404296875);
                                                                                                            float _16315 = clamp((_16283 - (gi.cascadeSplits[_16246] - _16310)) / _16310, 0.0, 1.0);
                                                                                                            if (_16315 > 0.0)
                                                                                                            {
                                                                                                                int _16320 = _16246 + 1;
                                                                                                                if (_16320 < _16258)
                                                                                                                {
                                                                                                                    {
                                                                                                                        float _16678 = (2.0 * gi.shadowConfig.w) / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16320])[0].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16320])[1].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16320])[2].x)), 9.9999999747524270787835121154785e-07);
                                                                                                                        float _16680 = 2.0 / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16320])[0].z, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16320])[1].z, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16320])[2].z)), 9.9999999747524270787835121154785e-07);
                                                                                                                        vec4 _16687 = vec4(_16270 + (normal * (gi.shadowConfig.z * _16678)), 1.0) * spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16320]);
                                                                                                                        vec3 _16691 = _16687.xyz / vec3(_16687.w);
                                                                                                                        bool _16695 = all(lessThanEqual(abs(_16691.xy), vec2(1.0)));
                                                                                                                        _16250 = _16695;
                                                                                                                        if (!_16695)
                                                                                                                        {
                                                                                                                            _16644 = 1.0;
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            float _16706 = ((_16691.z * 0.5) + 0.5) - ((gi.shadowConfig.y * _16678) / _16680);
                                                                                                                            float _16725 = max((_16265 * ((2.0 * gi.shadowConfig.w) / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[0].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[1].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[2].x)), 9.9999999747524270787835121154785e-07))) / max(_16678, 9.9999999747524270787835121154785e-07), 1.0);
                                                                                                                            vec2 _16732 = vec2((_16691.x * 0.5) + 0.5, 0.5 - (_16691.y * 0.5));
                                                                                                                            uvec3 _16734 = uvec3(textureSize(_22272, 0));
                                                                                                                            ivec2 _16742 = ivec2(int(_16734.x), int(_16734.y));
                                                                                                                            float _16745 = clamp(0.140399992465972900390625 / max(_16678, 9.9999999747524270787835121154785e-07), 2.0, 16.0);
                                                                                                                            float _16748 = fract(52.98291778564453125 * fract(dot(gl_FragCoord.xy + vec2(7.0, 3.0), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                                                                            float _16749 = sin(_16748);
                                                                                                                            float _16750 = cos(_16748);
                                                                                                                            int _16648 = 0;
                                                                                                                            float _16649 = 0.0;
                                                                                                                            float _16650 = 0.0;
                                                                                                                            for (;;)
                                                                                                                            {
                                                                                                                                if (!(_16648 < 12))
                                                                                                                                {
                                                                                                                                    break;
                                                                                                                                }
                                                                                                                                vec4 _16785 = texelFetch(_22272, ivec4(clamp(ivec2((_16732 + (vec2((_4457_frag[_16648].x * _16750) - (_4457_frag[_16648].y * _16749), (_4457_frag[_16648].x * _16749) + (_4457_frag[_16648].y * _16750)) * (_16745 * gi.shadowConfig.w))) * vec2(_16742)), ivec2(0), _16742 - ivec2(1)), _16320, 0).xyz, 0);
                                                                                                                                float _16786 = _16785.x;
                                                                                                                                if (_16786 < _16706)
                                                                                                                                {
                                                                                                                                    _16649 += (_16706 - _16786);
                                                                                                                                    _16650 += 1.0;
                                                                                                                                }
                                                                                                                                _16648++;
                                                                                                                                continue;
                                                                                                                            }
                                                                                                                            if (_16650 > 0.0)
                                                                                                                            {
                                                                                                                                _16652 = clamp(max(_16725, (((_16649 / _16650) * _16680) * 0.0046799997799098491668701171875) / max(_16678, 9.9999999747524270787835121154785e-07)), 1.0, 24.0);
                                                                                                                            }
                                                                                                                            else
                                                                                                                            {
                                                                                                                                _16652 = _16725;
                                                                                                                            }
                                                                                                                            vec3 _16815 = vec3(_16732, _16706);
                                                                                                                            {
                                                                                                                                if (_16652 <= 1.5)
                                                                                                                                {
                                                                                                                                    _16828 = -1;
                                                                                                                                    _16829 = 0.0;
                                                                                                                                    for (;;)
                                                                                                                                    {
                                                                                                                                        if (!(_16828 <= 1))
                                                                                                                                        {
                                                                                                                                            break;
                                                                                                                                        }
                                                                                                                                        int _16830 = -1;
                                                                                                                                        for (;;)
                                                                                                                                        {
                                                                                                                                            if (!(_16830 <= 1))
                                                                                                                                            {
                                                                                                                                                break;
                                                                                                                                            }
                                                                                                                                            int _16857 = _16830;
                                                                                                                                            _16830++;
                                                                                                                                            _16829 += spvShadowLod0(_22274, vec4(vec3(_16815.xy + (vec2(float(_16857), float(_16828)) * gi.shadowConfig.w), float(_16320)), _16706));
                                                                                                                                            continue;
                                                                                                                                        }
                                                                                                                                        _16828++;
                                                                                                                                        continue;
                                                                                                                                    }
                                                                                                                                    _16827 = _16829 * 0.111111111938953399658203125;
                                                                                                                                }
                                                                                                                                else
                                                                                                                                {
                                                                                                                                    float _16889 = fract(52.98291778564453125 * fract(dot(gl_FragCoord.xy, vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                                                                                    float _16890 = sin(_16889);
                                                                                                                                    float _16891 = cos(_16889);
                                                                                                                                    float _16892 = _16652 * gi.shadowConfig.w;
                                                                                                                                    _16828 = 0;
                                                                                                                                    _16829 = 0.0;
                                                                                                                                    for (;;)
                                                                                                                                    {
                                                                                                                                        if (!(_16828 < 12))
                                                                                                                                        {
                                                                                                                                            break;
                                                                                                                                        }
                                                                                                                                        int _16901 = _16828;
                                                                                                                                        _16828++;
                                                                                                                                        _16829 += spvShadowLod0(_22274, vec4(vec3(_16815.xy + (vec2((_4457_frag[_16901].x * _16891) - (_4457_frag[_16901].y * _16890), (_4457_frag[_16901].x * _16890) + (_4457_frag[_16901].y * _16891)) * _16892), float(_16320)), _16706));
                                                                                                                                        continue;
                                                                                                                                    }
                                                                                                                                    _16827 = _16829 * 0.083333335816860198974609375;
                                                                                                                                }
                                                                                                                            }
                                                                                                                            _16644 = _16827;
                                                                                                                        }
                                                                                                                    }
                                                                                                                    if (_16250)
                                                                                                                    {
                                                                                                                        _16248 = _16644;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        _16248 = 1.0;
                                                                                                                    }
                                                                                                                    _16249 = _16248;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    _16249 = 1.0;
                                                                                                                }
                                                                                                                _16249 = mix(_16346, _16249, _16315);
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                _16249 = _16346;
                                                                                                            }
                                                                                                            _16244 = true;
                                                                                                            _16245 = _16249;
                                                                                                            _16273_ladder_break = true;
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                        if (_16273_ladder_break)
                                                                                        {
                                                                                            break;
                                                                                        }
                                                                                        _16246++;
                                                                                        continue;
                                                                                    }
                                                                                    if (!(_16244))
                                                                                    {
                                                                                        _16244 = true;
                                                                                        _16245 = 1.0;
                                                                                    }
                                                                                }
                                                                            }
                                                                            if (_16245 > 0.0)
                                                                            {
                                                                                lampGridded = gi.shadowConfig.x > 0.5;
                                                                            }
                                                                            else
                                                                            {
                                                                                lampGridded = false;
                                                                            }
                                                                            if (lampGridded)
                                                                            {
                                                                                vec4 _4776 = spvWorkaroundRowMajor(gi.viewToWorld) * vec4(_1864, 0.0);
                                                                                _16941 = false;
                                                                                float _16942;
                                                                                {
                                                                                    bool _16943;
                                                                                    if (gi.camera.w <= 0.0)
                                                                                    {
                                                                                        _16943 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _16943 = _4776.z <= (-0.999000012874603271484375);
                                                                                    }
                                                                                    if (_16943)
                                                                                    {
                                                                                        _16941 = true;
                                                                                        _16942 = 1.0;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        uvec2 _16962 = uvec2(textureSize(_22241, 0));
                                                                                        vec2 _16969 = vec2(float(_16962.x), float(_16962.y));
                                                                                        vec3 _16971 = _4776.xyz * (gi.camera.w * 0.083333335816860198974609375);
                                                                                        float _16976 = _10855.z;
                                                                                        float _16978 = max(0.300000011920928955078125, 0.0199999995529651641845703125 * _16976);
                                                                                        float _16980 = 0.00999999977648258209228515625 + (0.00200000009499490261077880859375 * _16976);
                                                                                        int _16946 = 0;
                                                                                        vec3 _16947 = _10855 + (_16971 * fract(52.98291778564453125 * fract(dot(gl_FragCoord.xy + vec2(17.0, 31.0), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))));
                                                                                        bool _16948;
                                                                                        for (;;)
                                                                                        {
                                                                                            vec3 _16990;
                                                                                            bool _16983_ladder_break = false;
                                                                                            {
                                                                                                if (!(_16946 < 12))
                                                                                                {
                                                                                                    _16983_ladder_break = true;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _16990 = _16947 + _16971;
                                                                                                    if (_16990.z <= gi.unproject.z)
                                                                                                    {
                                                                                                        _16983_ladder_break = true;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        vec2 _17012 = vec2(0.5 + (((0.5 * _16990.x) * gi.unproject.x) / _16990.z), 0.5 - (((0.5 * _16990.y) * gi.unproject.y) / _16990.z));
                                                                                                        if (any(lessThan(_17012, vec2(0.0))))
                                                                                                        {
                                                                                                            _16943 = true;
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            _16943 = any(greaterThan(_17012, vec2(1.0)));
                                                                                                        }
                                                                                                        if (_16943)
                                                                                                        {
                                                                                                            _16983_ladder_break = true;
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            vec4 _17028 = texelFetch(_22241, ivec3(ivec2(_17012 * _16969), 0).xy, 0);
                                                                                                            float _17029 = _17028.x;
                                                                                                            if (!(_17029 <= 0.0))
                                                                                                            {
                                                                                                                float _17034 = _16990.z - (((2.0 * gi.unproject.z) * gi.unproject.w) / ((gi.unproject.w + gi.unproject.z) - ((1.0 - (2.0 * _17029)) * (gi.unproject.w - gi.unproject.z))));
                                                                                                                if (_17034 > _16980)
                                                                                                                {
                                                                                                                    _16948 = _17034 < _16978;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    _16948 = false;
                                                                                                                }
                                                                                                                if (_16948)
                                                                                                                {
                                                                                                                    _16941 = true;
                                                                                                                    _16942 = float(_16946) * 0.083333335816860198974609375;
                                                                                                                    _16983_ladder_break = true;
                                                                                                                }
                                                                                                            }
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                            if (_16983_ladder_break)
                                                                                            {
                                                                                                break;
                                                                                            }
                                                                                            _16946++;
                                                                                            _16947 = _16990;
                                                                                            continue;
                                                                                        }
                                                                                        if (!(_16941))
                                                                                        {
                                                                                            _16941 = true;
                                                                                            _16942 = 1.0;
                                                                                        }
                                                                                    }
                                                                                }
                                                                                visibility = _16245 * _16942;
                                                                            }
                                                                            else
                                                                            {
                                                                                visibility = _16245;
                                                                            }
                                                                        }
                                                                    }
                                                                    else
                                                                    {
                                                                        visibility = 1.0;
                                                                    }
                                                                    float visibility_1 = visibility * _21461;
                                                                    if (debugView == 12)
                                                                    {
                                                                        entryPointParam_fragmentMain = vec4(visibility_1, visibility_1, visibility_1, 1.0);
                                                                    }
                                                                    else
                                                                    {
                                                                        if (model == 1)
                                                                        {
                                                                            if (light.sky.z > 0.5)
                                                                            {
                                                                                sunLight = vec3(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                sunLight = (light.sunColourScale.xyz * _4188) * visibility_1;
                                                                            }
                                                                            vec3 _4996 = ((albedo * (baked + sunLight)) * light.sunColourScale.w) + flashDiffuse;
                                                                            vec3 _17079;
                                                                            {
                                                                                if (gi.fog.z <= 0.0)
                                                                                {
                                                                                    _17079 = _4996;
                                                                                }
                                                                                else
                                                                                {
                                                                                    vec4 _17109 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((_10855.z * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                    _17079 = (_4996 * _17109.w) + _17109.xyz;
                                                                                }
                                                                            }
                                                                            entryPointParam_fragmentMain = vec4(_17079, 1.0);
                                                                        }
                                                                        else
                                                                        {
                                                                            float _5006 = buried;
                                                                            float _5007 = mix(_7527.x, 0.0, _5006);
                                                                            float _5009 = mix(_7527.y, 0.5, _5006);
                                                                            float roughness = mix(_7527.z, 0.88999998569488525390625, _5006);
                                                                            vec3 _5019 = normalize(-(vec4(_10855, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz);
                                                                            vec3 worldRayToPixel = -_5019;
                                                                            float waterMask = 0.0;
                                                                            float waterReflectance = 0.0;
                                                                            if (gi.wetness0.x > 0.0)
                                                                            {
                                                                                lampGridded = !((int((_7527.w * 255.0) + 0.5) & 16) != 0);
                                                                            }
                                                                            else
                                                                            {
                                                                                lampGridded = false;
                                                                            }
                                                                            float specularLevel;
                                                                            if (lampGridded)
                                                                            {
                                                                                vec3 _5041 = normal;
                                                                                vec4 _5061 = _1873 * spvWorkaroundRowMajor(gi.viewToWorld);
                                                                                {
                                                                                    waterMask = 0.0;
                                                                                    waterReflectance = 0.0;
                                                                                    float _17196 = max(gi.wetness0.x, 0.0);
                                                                                    bool _17134;
                                                                                    if (_17196 <= 0.0)
                                                                                    {
                                                                                        _17134 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        bool _17218;
                                                                                        {
                                                                                            ivec2 _17291 = ivec2(floor(((_5061.xy + gi.camera.xy) - gi.shelterMap0.xy) * gi.shelterMap0.z));
                                                                                            vec2 _20257 = gi.shelterMap2.xy;
                                                                                            bool _17292;
                                                                                            if (gi.wetness1.w > 0.5)
                                                                                            {
                                                                                                _17292 = _17291.x >= 0;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _17292 = false;
                                                                                            }
                                                                                            if (_17292)
                                                                                            {
                                                                                                _17292 = _17291.y >= 0;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _17292 = false;
                                                                                            }
                                                                                            if (_17292)
                                                                                            {
                                                                                                _17292 = _17291.x < int(_20257.x);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _17292 = false;
                                                                                            }
                                                                                            if (_17292)
                                                                                            {
                                                                                                _17292 = _17291.y < int(_20257.y);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _17292 = false;
                                                                                            }
                                                                                            if (!_17292)
                                                                                            {
                                                                                                _17218 = false;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                vec4 _17240 = texelFetch(_22263, ivec3(_17291, 0).xy, 0);
                                                                                                float _20261 = gi.shelterMap0.w;
                                                                                                float _20262 = gi.shelterMap1.x;
                                                                                                float _17342 = floor((_17240.z * 255.0) + 0.5) + (floor((_17240.y * 255.0) + 0.5) * 256.0);
                                                                                                float _17330;
                                                                                                if (_17342 < 0.5)
                                                                                                {
                                                                                                    _17330 = -1000000015047466219876688855040.0;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _17330 = _20261 + ((_17342 - 1.0) * _20262);
                                                                                                }
                                                                                                float _17246 = _5061.z + gi.camera.z;
                                                                                                float _20266 = gi.shelterMap1.z;
                                                                                                bool _17355;
                                                                                                if (_17330 > (_17246 + gi.shelterMap1.y))
                                                                                                {
                                                                                                    _17355 = _17330 < (_17246 + _20266);
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _17355 = false;
                                                                                                }
                                                                                                _17218 = _17355;
                                                                                            }
                                                                                        }
                                                                                        _17134 = _17218;
                                                                                    }
                                                                                    if (!(_17134))
                                                                                    {
                                                                                        vec3 _17151 = normal;
                                                                                        float _17375 = clamp((_17151.z * 0.5) + 0.5, 0.0, 1.0);
                                                                                        float _17398 = max(gi.wetness1.x, 0.0500000007450580596923828125);
                                                                                        float _17406 = _17398 * 0.4600000083446502685546875;
                                                                                        vec2 _17431 = vec2((0.800000011920928955078125 * gi.camera.xy.x) - (0.60000002384185791015625 * gi.camera.xy.y), (0.60000002384185791015625 * gi.camera.xy.x) + (0.800000011920928955078125 * gi.camera.xy.y)) / vec2(_17406);
                                                                                        vec2 _17432 = floor(_17431);
                                                                                        float _17458 = _5061.x;
                                                                                        float _17461 = _5061.y;
                                                                                        vec2 _17410 = ((vec2((0.800000011920928955078125 * _17458) - (0.60000002384185791015625 * _17461), (0.60000002384185791015625 * _17458) + (0.800000011920928955078125 * _17461)) / vec2(_17406)) + (_17431 - _17432)) + vec2(11.30000019073486328125);
                                                                                        vec2 _17470 = floor(_17410);
                                                                                        vec2 _17471 = _17410 - _17470;
                                                                                        vec2 _17476 = (_17471 * _17471) * (vec2(3.0) - (_17471 * 2.0));
                                                                                        vec2 _17477 = _17470 + _17432;
                                                                                        uvec2 _17495 = uvec2(ivec2(_17477) + ivec2(1048576));
                                                                                        uint _17500 = (_17495.x * 73856093u) ^ (_17495.y * 19349663u);
                                                                                        uint _17503 = (_17500 ^ (_17500 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17514 = uvec2(ivec2(_17477 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                        uint _17519 = (_17514.x * 73856093u) ^ (_17514.y * 19349663u);
                                                                                        uint _17522 = (_17519 ^ (_17519 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17533 = uvec2(ivec2(_17477 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                        uint _17538 = (_17533.x * 73856093u) ^ (_17533.y * 19349663u);
                                                                                        uint _17541 = (_17538 ^ (_17538 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17552 = uvec2(ivec2(_17477 + vec2(1.0)) + ivec2(1048576));
                                                                                        uint _17557 = (_17552.x * 73856093u) ^ (_17552.y * 19349663u);
                                                                                        uint _17560 = (_17557 ^ (_17557 >> uint(13))) * 1540483477u;
                                                                                        float _17485 = _17476.x;
                                                                                        float _17489 = mix(mix(float((_17503 ^ (_17503 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17522 ^ (_17522 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17485), mix(float((_17541 ^ (_17541 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17560 ^ (_17560 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17485), _17476.y);
                                                                                        vec2 _17576 = gi.camera.xy / vec2(_17398);
                                                                                        vec2 _17577 = floor(_17576);
                                                                                        vec2 _17418 = ((vec2(_5061.xy) / vec2(_17398)) + (_17576 - _17577)) + vec2((_17489 - 0.5) * 0.4000000059604644775390625);
                                                                                        vec2 _17615 = floor(_17418);
                                                                                        vec2 _17616 = _17418 - _17615;
                                                                                        vec2 _17621 = (_17616 * _17616) * (vec2(3.0) - (_17616 * 2.0));
                                                                                        vec2 _17622 = _17615 + _17577;
                                                                                        uvec2 _17640 = uvec2(ivec2(_17622) + ivec2(1048576));
                                                                                        uint _17645 = (_17640.x * 73856093u) ^ (_17640.y * 19349663u);
                                                                                        uint _17648 = (_17645 ^ (_17645 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17659 = uvec2(ivec2(_17622 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                        uint _17664 = (_17659.x * 73856093u) ^ (_17659.y * 19349663u);
                                                                                        uint _17667 = (_17664 ^ (_17664 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17678 = uvec2(ivec2(_17622 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                        uint _17683 = (_17678.x * 73856093u) ^ (_17678.y * 19349663u);
                                                                                        uint _17686 = (_17683 ^ (_17683 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17697 = uvec2(ivec2(_17622 + vec2(1.0)) + ivec2(1048576));
                                                                                        uint _17702 = (_17697.x * 73856093u) ^ (_17697.y * 19349663u);
                                                                                        uint _17705 = (_17702 ^ (_17702 >> uint(13))) * 1540483477u;
                                                                                        float _17630 = _17621.x;
                                                                                        float _17385 = clamp((_17196 * mix(0.25, 1.0, _17375 * _17375)) + (((clamp(((clamp(gi.wetness0.y, 0.0, 1.0) - ((mix(mix(float((_17648 ^ (_17648 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17667 ^ (_17667 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17630), mix(float((_17686 ^ (_17686 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17705 ^ (_17705 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17630), _17621.y) * 0.64999997615814208984375) + (_17489 * 0.3499999940395355224609375))) * 6.0) + 0.89999997615814208984375, 0.0, 1.0) * clamp((_17151.z - 0.977999985218048095703125) * 60.0, 0.0, 1.0)) * _17196) * 0.449999988079071044921875), 0.0, 1.0);
                                                                                        float _17731 = max(gi.wetness1.x, 0.0500000007450580596923828125);
                                                                                        float _17739 = _17731 * 0.4600000083446502685546875;
                                                                                        vec2 _17764 = vec2((0.800000011920928955078125 * gi.camera.xy.x) - (0.60000002384185791015625 * gi.camera.xy.y), (0.60000002384185791015625 * gi.camera.xy.x) + (0.800000011920928955078125 * gi.camera.xy.y)) / vec2(_17739);
                                                                                        vec2 _17765 = floor(_17764);
                                                                                        float _17791 = _5061.x;
                                                                                        float _17794 = _5061.y;
                                                                                        vec2 _17743 = ((vec2((0.800000011920928955078125 * _17791) - (0.60000002384185791015625 * _17794), (0.60000002384185791015625 * _17791) + (0.800000011920928955078125 * _17794)) / vec2(_17739)) + (_17764 - _17765)) + vec2(11.30000019073486328125);
                                                                                        vec2 _17803 = floor(_17743);
                                                                                        vec2 _17804 = _17743 - _17803;
                                                                                        vec2 _17809 = (_17804 * _17804) * (vec2(3.0) - (_17804 * 2.0));
                                                                                        vec2 _17810 = _17803 + _17765;
                                                                                        uvec2 _17828 = uvec2(ivec2(_17810) + ivec2(1048576));
                                                                                        uint _17833 = (_17828.x * 73856093u) ^ (_17828.y * 19349663u);
                                                                                        uint _17836 = (_17833 ^ (_17833 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17847 = uvec2(ivec2(_17810 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                        uint _17852 = (_17847.x * 73856093u) ^ (_17847.y * 19349663u);
                                                                                        uint _17855 = (_17852 ^ (_17852 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17866 = uvec2(ivec2(_17810 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                        uint _17871 = (_17866.x * 73856093u) ^ (_17866.y * 19349663u);
                                                                                        uint _17874 = (_17871 ^ (_17871 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17885 = uvec2(ivec2(_17810 + vec2(1.0)) + ivec2(1048576));
                                                                                        uint _17890 = (_17885.x * 73856093u) ^ (_17885.y * 19349663u);
                                                                                        uint _17893 = (_17890 ^ (_17890 >> uint(13))) * 1540483477u;
                                                                                        float _17818 = _17809.x;
                                                                                        float _17822 = mix(mix(float((_17836 ^ (_17836 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17855 ^ (_17855 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17818), mix(float((_17874 ^ (_17874 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17893 ^ (_17893 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17818), _17809.y);
                                                                                        vec2 _17909 = gi.camera.xy / vec2(_17731);
                                                                                        vec2 _17910 = floor(_17909);
                                                                                        vec2 _17751 = ((vec2(_5061.xy) / vec2(_17731)) + (_17909 - _17910)) + vec2((_17822 - 0.5) * 0.4000000059604644775390625);
                                                                                        vec2 _17948 = floor(_17751);
                                                                                        vec2 _17949 = _17751 - _17948;
                                                                                        vec2 _17954 = (_17949 * _17949) * (vec2(3.0) - (_17949 * 2.0));
                                                                                        vec2 _17955 = _17948 + _17910;
                                                                                        uvec2 _17973 = uvec2(ivec2(_17955) + ivec2(1048576));
                                                                                        uint _17978 = (_17973.x * 73856093u) ^ (_17973.y * 19349663u);
                                                                                        uint _17981 = (_17978 ^ (_17978 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17992 = uvec2(ivec2(_17955 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                        uint _17997 = (_17992.x * 73856093u) ^ (_17992.y * 19349663u);
                                                                                        uint _18000 = (_17997 ^ (_17997 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _18011 = uvec2(ivec2(_17955 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                        uint _18016 = (_18011.x * 73856093u) ^ (_18011.y * 19349663u);
                                                                                        uint _18019 = (_18016 ^ (_18016 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _18030 = uvec2(ivec2(_17955 + vec2(1.0)) + ivec2(1048576));
                                                                                        uint _18035 = (_18030.x * 73856093u) ^ (_18030.y * 19349663u);
                                                                                        uint _18038 = (_18035 ^ (_18035 >> uint(13))) * 1540483477u;
                                                                                        float _17963 = _17954.x;
                                                                                        float _17726 = (clamp((clamp(gi.wetness0.y, 0.0, 1.0) - ((mix(mix(float((_17981 ^ (_17981 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18000 ^ (_18000 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17963), mix(float((_18019 ^ (_18019 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18038 ^ (_18038 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17963), _17954.y) * 0.64999997615814208984375) + (_17822 * 0.3499999940395355224609375))) * 20.0, 0.0, 1.0) * clamp((_17151.z - 0.977999985218048095703125) * 60.0, 0.0, 1.0)) * _17196;
                                                                                        waterMask = _17726;
                                                                                        albedo *= mix(1.0, 0.60000002384185791015625, _17385);
                                                                                        roughness = mix(roughness, max(0.550000011920928955078125, roughness * 0.75), _17385);
                                                                                        if (!(_17726 <= 0.0))
                                                                                        {
                                                                                            vec3 _17166 = vec3(_17726);
                                                                                            albedo = mix(albedo, albedo * 0.300000011920928955078125, _17166);
                                                                                            vec2 _20327 = gi.camera.xy;
                                                                                            float _20330 = gi.wetness1.z;
                                                                                            float _18060 = max(gi.wetness1.y, 0.0199999995529651641845703125);
                                                                                            float _18063 = gi.wetness0.w * 0.60000002384185791015625;
                                                                                            int _18100 = 0;
                                                                                            vec2 _18101 = vec2(0.0);
                                                                                            vec2 _18204;
                                                                                            vec2 _18209;
                                                                                            SPIRV_CROSS_UNROLL
                                                                                            for (;;)
                                                                                            {
                                                                                                bool _18111_ladder_break = false;
                                                                                                {
                                                                                                    if (!(_18100 < 4))
                                                                                                    {
                                                                                                        _18111_ladder_break = true;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        vec4 _18102 = vec4(0.0, 0.2199999988079071044921875, 0.439999997615814208984375, 0.660000026226043701171875);
                                                                                                        float _18122 = clamp((gi.wetness0.z - _18102[_18100]) * 4.0, 0.0, 1.0);
                                                                                                        if (!(_18122 <= 0.0))
                                                                                                        {
                                                                                                            vec4 _18103 = vec4(0.519999980926513671875, 0.7400000095367431640625, 0.9700000286102294921875, 1.2799999713897705078125);
                                                                                                            float _18129 = _18060 * _18103[_18100];
                                                                                                            vec2 _18166 = _20327 / vec2(_18129);
                                                                                                            vec2 _18167 = floor(_18166);
                                                                                                            vec4 _18104 = vec4(0.959999978542327880859375, 0.810000002384185791015625, 0.88999998569488525390625, 0.7200000286102294921875);
                                                                                                            vec4 _18105 = vec4(0.0, 0.310000002384185791015625, 0.579999983310699462890625, 0.829999983310699462890625);
                                                                                                            float _18139 = fract((_18063 * _18104[_18100]) + _18105[_18100]);
                                                                                                            vec2 _18144 = ((vec2(_5061.xy) / vec2(_18129)) + (_18166 - _18167)) + _5388_frag[_18100];
                                                                                                            {
                                                                                                                if (_18122 <= 0.0)
                                                                                                                {
                                                                                                                    _18204 = vec2(0.0);
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    float _18217 = mix(0.20000000298023223876953125, 1.0, clamp(_18122, 0.0, 1.0));
                                                                                                                    vec2 _18220 = floor(_18144 - vec2(0.5));
                                                                                                                    int _18205 = 0;
                                                                                                                    vec2 _18206 = vec2(0.0);
                                                                                                                    for (;;)
                                                                                                                    {
                                                                                                                        if (!(_18205 < 2))
                                                                                                                        {
                                                                                                                            break;
                                                                                                                        }
                                                                                                                        int _18207 = 0;
                                                                                                                        vec2 _18208 = _18206;
                                                                                                                        for (;;)
                                                                                                                        {
                                                                                                                            bool _18232_ladder_break = false;
                                                                                                                            {
                                                                                                                                if (!(_18207 < 2))
                                                                                                                                {
                                                                                                                                    _18232_ladder_break = true;
                                                                                                                                }
                                                                                                                                else
                                                                                                                                {
                                                                                                                                    vec2 _18243 = _18220 + vec2(float(_18207), float(_18205));
                                                                                                                                    vec2 _18246 = _18144 - (_18243 + vec2(0.5));
                                                                                                                                    if (!(dot(_18246, _18246) > 0.608399927616119384765625))
                                                                                                                                    {
                                                                                                                                        uvec2 _18306 = uvec2(ivec2(_18243 + _18167) + ivec2(1048576));
                                                                                                                                        uint _18311 = (_18306.x * 73856093u) ^ (_18306.y * 19349663u);
                                                                                                                                        uint _18314 = (_18311 ^ (_18311 >> uint(13))) * 1540483477u;
                                                                                                                                        uint _18316 = _18314 ^ (_18314 >> uint(15));
                                                                                                                                        uint _18317 = _18316 * 668265261u;
                                                                                                                                        uint _18319 = _18317 ^ (_18317 >> uint(15));
                                                                                                                                        uint _18320 = _18319 * 2246822507u;
                                                                                                                                        vec3 _18330 = vec3(float(_18316 & 16777215u), float(_18319 & 16777215u), float((_18320 ^ (_18320 >> uint(13))) & 16777215u)) * 5.9604651880817982601001858711243e-08;
                                                                                                                                        float _18255 = fract(_18139 + _18330.x);
                                                                                                                                        vec2 _18260 = _18246 - ((_18330.yz - vec2(0.5)) * 0.5);
                                                                                                                                        float _18261 = length(_18260);
                                                                                                                                        if (_18261 > 9.9999997473787516355514526367188e-06)
                                                                                                                                        {
                                                                                                                                            _18209 = _18260 / vec2(_18261);
                                                                                                                                        }
                                                                                                                                        else
                                                                                                                                        {
                                                                                                                                            _18209 = vec2(0.0);
                                                                                                                                        }
                                                                                                                                        _18208 -= (_18209 * ((sin(3.1415927410125732421875 * clamp((_18255 - clamp(_18261 * 2.17391300201416015625, 0.0, 1.0)) * 24.0, 0.0, 4.0)) * clamp(_18217 - _18255, 0.0, 1.0)) * 0.449999988079071044921875));
                                                                                                                                    }
                                                                                                                                }
                                                                                                                            }
                                                                                                                            if (_18232_ladder_break)
                                                                                                                            {
                                                                                                                                break;
                                                                                                                            }
                                                                                                                            _18207++;
                                                                                                                            continue;
                                                                                                                        }
                                                                                                                        _18205++;
                                                                                                                        _18206 = _18208;
                                                                                                                        continue;
                                                                                                                    }
                                                                                                                    _18204 = _18206;
                                                                                                                }
                                                                                                            }
                                                                                                            _18101 += _18204;
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                                if (_18111_ladder_break)
                                                                                                {
                                                                                                    break;
                                                                                                }
                                                                                                _18100++;
                                                                                                continue;
                                                                                            }
                                                                                            vec2 _18358 = _20327 * vec2(0.5555555820465087890625);
                                                                                            vec2 _18359 = floor(_18358);
                                                                                            vec2 _18338 = ((vec2(_5061.xy) * vec2(0.5555555820465087890625)) + (_18358 - _18359)) + vec2(gi.wetness0.w * 0.07999999821186065673828125, gi.wetness0.w * 0.0500000007450580596923828125);
                                                                                            vec2 _18397 = floor(_18338);
                                                                                            vec2 _18398 = _18338 - _18397;
                                                                                            vec2 _18403 = (_18398 * _18398) * (vec2(3.0) - (_18398 * 2.0));
                                                                                            vec2 _18404 = _18397 + _18359;
                                                                                            uvec2 _18422 = uvec2(ivec2(_18404) + ivec2(1048576));
                                                                                            uint _18427 = (_18422.x * 73856093u) ^ (_18422.y * 19349663u);
                                                                                            uint _18430 = (_18427 ^ (_18427 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18441 = uvec2(ivec2(_18404 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                            uint _18446 = (_18441.x * 73856093u) ^ (_18441.y * 19349663u);
                                                                                            uint _18449 = (_18446 ^ (_18446 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18460 = uvec2(ivec2(_18404 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                            uint _18465 = (_18460.x * 73856093u) ^ (_18460.y * 19349663u);
                                                                                            uint _18468 = (_18465 ^ (_18465 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18479 = uvec2(ivec2(_18404 + vec2(1.0)) + ivec2(1048576));
                                                                                            uint _18484 = (_18479.x * 73856093u) ^ (_18479.y * 19349663u);
                                                                                            uint _18487 = (_18484 ^ (_18484 >> uint(13))) * 1540483477u;
                                                                                            float _18412 = _18403.x;
                                                                                            float _18416 = mix(mix(float((_18430 ^ (_18430 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18449 ^ (_18449 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18412), mix(float((_18468 ^ (_18468 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18487 ^ (_18487 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18412), _18403.y);
                                                                                            vec2 _18341 = _18338 + vec2(0.1500000059604644775390625, 0.0);
                                                                                            vec2 _18495 = floor(_18341);
                                                                                            vec2 _18496 = _18341 - _18495;
                                                                                            vec2 _18501 = (_18496 * _18496) * (vec2(3.0) - (_18496 * 2.0));
                                                                                            vec2 _18502 = _18495 + _18359;
                                                                                            uvec2 _18520 = uvec2(ivec2(_18502) + ivec2(1048576));
                                                                                            uint _18525 = (_18520.x * 73856093u) ^ (_18520.y * 19349663u);
                                                                                            uint _18528 = (_18525 ^ (_18525 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18539 = uvec2(ivec2(_18502 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                            uint _18544 = (_18539.x * 73856093u) ^ (_18539.y * 19349663u);
                                                                                            uint _18547 = (_18544 ^ (_18544 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18558 = uvec2(ivec2(_18502 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                            uint _18563 = (_18558.x * 73856093u) ^ (_18558.y * 19349663u);
                                                                                            uint _18566 = (_18563 ^ (_18563 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18577 = uvec2(ivec2(_18502 + vec2(1.0)) + ivec2(1048576));
                                                                                            uint _18582 = (_18577.x * 73856093u) ^ (_18577.y * 19349663u);
                                                                                            uint _18585 = (_18582 ^ (_18582 >> uint(13))) * 1540483477u;
                                                                                            vec2 _18344 = _18338 + vec2(0.0, 0.1500000059604644775390625);
                                                                                            vec2 _18593 = floor(_18344);
                                                                                            vec2 _18594 = _18344 - _18593;
                                                                                            vec2 _18599 = (_18594 * _18594) * (vec2(3.0) - (_18594 * 2.0));
                                                                                            vec2 _18600 = _18593 + _18359;
                                                                                            uvec2 _18618 = uvec2(ivec2(_18600) + ivec2(1048576));
                                                                                            uint _18623 = (_18618.x * 73856093u) ^ (_18618.y * 19349663u);
                                                                                            uint _18626 = (_18623 ^ (_18623 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18637 = uvec2(ivec2(_18600 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                            uint _18642 = (_18637.x * 73856093u) ^ (_18637.y * 19349663u);
                                                                                            uint _18645 = (_18642 ^ (_18642 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18656 = uvec2(ivec2(_18600 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                            uint _18661 = (_18656.x * 73856093u) ^ (_18656.y * 19349663u);
                                                                                            uint _18664 = (_18661 ^ (_18661 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18675 = uvec2(ivec2(_18600 + vec2(1.0)) + ivec2(1048576));
                                                                                            uint _18680 = (_18675.x * 73856093u) ^ (_18675.y * 19349663u);
                                                                                            uint _18683 = (_18680 ^ (_18680 >> uint(13))) * 1540483477u;
                                                                                            vec2 _18071 = (vec2(mix(mix(float((_18528 ^ (_18528 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18547 ^ (_18547 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18501.x), mix(float((_18566 ^ (_18566 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18585 ^ (_18585 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18501.x), _18501.y) - _18416, mix(mix(float((_18626 ^ (_18626 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18645 ^ (_18645 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18599.x), mix(float((_18664 ^ (_18664 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18683 ^ (_18683 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18599.x), _18599.y) - _18416) * _20330) * 1.60000002384185791015625;
                                                                                            vec2 _18072 = _18101 + _18071;
                                                                                            float _18075 = clamp(((abs((_7510 * 2.0) * _10855.z) / max(gi.unproject.x, 9.9999997473787516355514526367188e-05)) / max(max(dot(_5041, _5019), 0.001000000047497451305389404296875), 0.07999999821186065673828125)) / (_18060 * 0.5), 0.0, 1.0);
                                                                                            float _18077 = 1.0 - _18075;
                                                                                            vec3 _17169 = normal;
                                                                                            vec3 _17172 = normalize(mix(_17169, normalize(vec3(_18072 * _18077, 1.0)), _17166));
                                                                                            normal = _17172;
                                                                                            roughness = mix(roughness, clamp(((0.0500000007450580596923828125 + (0.2199999988079071044921875 * clamp(gi.wetness0.z, 0.0, 1.0))) + ((length(_18072) * _18077) * 0.100000001490116119384765625)) + (((0.20000000298023223876953125 * gi.wetness0.z) + (0.100000001490116119384765625 * _20330)) * _18075), 0.0500000007450580596923828125, 0.449999988079071044921875), _17726);
                                                                                            float _18693 = 1.0 - clamp(dot(_17172, _5019), 0.0, 1.0);
                                                                                            float _18694 = _18693 * _18693;
                                                                                            float _17180 = ((0.0199999995529651641845703125 + (((0.980000019073486328125 * _18694) * _18694) * _18693)) * _17726) * (1.0 - (0.75 * clamp(_17196 * 5.0, 0.0, 1.0)));
                                                                                            waterReflectance = _17180;
                                                                                            albedo *= (1.0 - _17180);
                                                                                        }
                                                                                    }
                                                                                }
                                                                                specularLevel = max(_5009, 0.5 * waterMask);
                                                                            }
                                                                            else
                                                                            {
                                                                                specularLevel = _5009;
                                                                            }
                                                                            if (debugView == 13)
                                                                            {
                                                                                entryPointParam_fragmentMain = vec4(waterMask, (normal.xy * 0.5) + vec2(0.5), 1.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                vec3 sunIlluminance = light.sunColourScale.xyz * light.sunColourScale.w;
                                                                                vec3 _18716 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                float _18717 = max(roughness, 0.0199999995529651641845703125);
                                                                                float _18718 = _18717 * _18717;
                                                                                float _18719 = _18718 * _18718;
                                                                                vec3 _18720 = _5019 + _1864;
                                                                                vec3 _18724 = _18720 * inversesqrt(max(dot(_18720, _18720), 9.9999999392252902907785028219223e-09));
                                                                                float _18726 = clamp(dot(normal, _18724), 0.0, 1.0);
                                                                                float _18730 = clamp(dot(normal, _1864), 0.0, 1.0);
                                                                                float _18734 = clamp(abs(dot(normal, _5019)) + 9.9999997473787516355514526367188e-06, 0.0, 1.0);
                                                                                float _18738 = ((_18726 * _18726) * (_18719 - 1.0)) + 1.0;
                                                                                vec3 surfaceDiffuse = (albedo * (1.0 - _5007)) * (_18730 * 0.3183098733425140380859375);
                                                                                vec3 surfaceSpecular = ((_18716 + ((vec3(clamp(50.0 * _18716.y, 0.0, 1.0)) - _18716) * pow(1.0 - clamp(dot(_5019, _18724), 0.0, 1.0), 5.0))) * ((_18719 / ((3.1415927410125732421875 * _18738) * _18738)) * (0.5 / max(mix((2.0 * _18730) * _18734, _18730 + _18734, _18718), 9.9999999747524270787835121154785e-07)))) * _18730;
                                                                                if (waterMask > 0.0)
                                                                                {
                                                                                    surfaceSpecular *= (1.0 - (waterMask * clamp(max(gi.wetness0.x, 0.0) * 5.0, 0.0, 1.0)));
                                                                                }
                                                                                vec3 sunLight_1 = ((surfaceDiffuse + surfaceSpecular) * sunIlluminance) * visibility_1;
                                                                                if (_3043)
                                                                                {
                                                                                    lampGridded = visibility_1 > 0.0;
                                                                                }
                                                                                else
                                                                                {
                                                                                    lampGridded = false;
                                                                                }
                                                                                if (lampGridded)
                                                                                {
                                                                                    vec2 _21481 = gi.camera.xy;
                                                                                    float _21482 = max(gi.snow1.x, 0.0);
                                                                                    float _18831;
                                                                                    {
                                                                                        bool _18832;
                                                                                        if (_21482 <= 0.0)
                                                                                        {
                                                                                            _18832 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _18832 = _1864.z <= 0.0;
                                                                                        }
                                                                                        if (_18832)
                                                                                        {
                                                                                            _18831 = 0.0;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            float _18850 = pow(clamp(dot(normal, _1864), 0.0, 1.0), 10.0);
                                                                                            if (_18850 <= 0.0)
                                                                                            {
                                                                                                _18831 = 0.0;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                vec2 _18895 = _21481 * vec2(40.0);
                                                                                                vec2 _18896 = floor(_18895);
                                                                                                uvec2 _18937 = uvec2(ivec2(floor((vec2(_1874.xy) * vec2(40.0)) + (_18895 - _18896)) + _18896) + ivec2(1048576));
                                                                                                uint _18942 = (_18937.x * 73856093u) ^ (_18937.y * 19349663u);
                                                                                                uint _18945 = (_18942 ^ (_18942 >> uint(13))) * 1540483477u;
                                                                                                float _18950 = float((_18945 ^ (_18945 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08;
                                                                                                uvec2 _18956 = uvec2(ivec2(floor(gl_FragCoord.xy) + vec2(4099.0, 7.0)) + ivec2(1048576));
                                                                                                uint _18961 = (_18956.x * 73856093u) ^ (_18956.y * 19349663u);
                                                                                                uint _18964 = (_18961 ^ (_18961 >> uint(13))) * 1540483477u;
                                                                                                _18831 = ((_18850 * ((_18950 * _18950) * _18950)) * (float((_18964 ^ (_18964 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08)) * _21482;
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                    sunLight = sunLight_1 + ((((sunIlluminance * visibility_1) * buried) * (1.0 - clamp(_21460 * 3.0, 0.0, 1.0))) * _18831);
                                                                                }
                                                                                else
                                                                                {
                                                                                    sunLight = sunLight_1;
                                                                                }
                                                                                if (_3043)
                                                                                {
                                                                                    sunLight += ((((mix(vec3(mix(1.0, pow(clamp((dot(normal, _1864) * 0.666666686534881591796875) + 0.3333333432674407958984375, 0.0, 1.0), 1.5) * 1.66666662693023681640625, 0.89999997615814208984375) * 0.15915493667125701904296875), vec3(1.0), vec3(pow(clamp(dot(_1864, -_5019), 0.0, 1.0), 12.0) * 0.3900000751018524169921875)) * vec3(0.1599999964237213134765625, 0.20000000298023223876953125, 0.2599999904632568359375)) * sunIlluminance) * visibility_1) * buried);
                                                                                }
                                                                                if (waterReflectance > 0.0)
                                                                                {
                                                                                    vec3 _5948 = normalize(reflect(worldRayToPixel, normal));
                                                                                    float _19005 = acos(clamp(sqrt(max(0.0, (gi.giParams.w * gi.giParams.w) - 40449600.0)) / gi.giParams.w, -1.0, 1.0));
                                                                                    float _19006 = 3.1415927410125732421875 - _19005;
                                                                                    float _19009 = acos(clamp(_5948.z, -1.0, 1.0));
                                                                                    float _18995;
                                                                                    if (_19009 < _19006)
                                                                                    {
                                                                                        _18995 = (1.0 - sqrt(max(0.0, 1.0 - (_19009 / _19006)))) * 0.5;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _18995 = (sqrt(max(0.0, (_19009 - _19006) / max(_19005, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                                                                    }
                                                                                    float _19029 = atan(_5948.y, _5948.x);
                                                                                    float _18996;
                                                                                    if (_19029 < 0.0)
                                                                                    {
                                                                                        _18996 = _19029 + 6.283185482025146484375;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _18996 = _19029;
                                                                                    }
                                                                                    uvec2 _19044 = uvec2(textureSize(_22246, 0));
                                                                                    vec2 _19051 = vec2(float(_19044.x), float(_19044.y));
                                                                                    sunLight += ((textureLod(_22248, (vec2(_18996 * 0.15915493667125701904296875, _18995) * ((_19051 - vec2(1.0)) / _19051)) + (vec2(0.5) / _19051), 0.0).xyz * waterReflectance) * clamp(_5948.z * 20.0, 0.0, 1.0));
                                                                                }
                                                                                float _5985 = _10855.z;
                                                                                uvec2 _19087 = uvec2(textureSize(_22253, 0));
                                                                                uint _19088 = _19087.x;
                                                                                uint _19072 = _19088;
                                                                                uint _19089 = _19087.y;
                                                                                uint _19073 = _19089;
                                                                                ivec2 _19096 = ivec2(int(_19088) - 1, int(_19089) - 1);
                                                                                uvec2 _19098 = uvec2(textureSize(_22279, 0));
                                                                                vec2 _19105 = vec2(float(_19098.x), float(_19098.y));
                                                                                vec2 _19108 = (input_uv * _19105) - vec2(0.5);
                                                                                vec2 _19109 = fract(_19108);
                                                                                ivec2 _19111 = ivec2(floor(_19108));
                                                                                ivec2 _19114 = ivec2(_19105) - ivec2(1);
                                                                                float _19115 = _19109.x;
                                                                                float _19116 = 1.0 - _19115;
                                                                                float _19117 = _19109.y;
                                                                                float _19118 = 1.0 - _19117;
                                                                                vec4 _19076 = vec4(_19116 * _19118, _19115 * _19118, _19116 * _19117, _19115 * _19117);
                                                                                float _19077 = 1000000015047466219876688855040.0;
                                                                                vec2 _19079 = vec2(1.0, 0.0);
                                                                                int _19081 = 0;
                                                                                vec2 _19080 = vec2(0.0);
                                                                                float _19078 = 0.0;
                                                                                vec2 _19082;
                                                                                float _19083;
                                                                                for (;;)
                                                                                {
                                                                                    bool _19126_ladder_break = false;
                                                                                    {
                                                                                        if (!(_19081 < 4))
                                                                                        {
                                                                                            _19126_ladder_break = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            ivec2 _19138 = clamp(_19111 + ivec2(_19081 & 1, _19081 >> 1), ivec2(0), _19114);
                                                                                            vec4 _19142 = texelFetch(_22279, ivec3(_19138, 0).xy, 0);
                                                                                            float _19144 = _19142.z;
                                                                                            if (!(_19144 <= 0.0))
                                                                                            {
                                                                                                float _19149 = abs(_19144 - _5985);
                                                                                                if (_19149 < _19077)
                                                                                                {
                                                                                                    _19083 = _19149;
                                                                                                    _19082 = _19142.xy;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _19083 = _19077;
                                                                                                    _19082 = _19079;
                                                                                                }
                                                                                                float _19177 = clamp(dot(normalize((texelFetch(_22253, ivec3(clamp(ivec2((vec2(_19138) + vec2(0.5)) * (vec2(float(_19072), float(_19073)) / _19105)), ivec2(0), _19096), 0).xy, 0).xyz * 2.0) - vec3(1.0)), normal), 0.0, 1.0);
                                                                                                float _19190 = ((((_19076[_19081] * exp2((-_19149) / max(0.02999999932944774627685546875 * _5985, 0.001000000047497451305389404296875))) * _19177) * _19177) * _19177) * _19177;
                                                                                                _19077 = _19083;
                                                                                                _19079 = _19082;
                                                                                                _19080 += (_19142.xy * _19190);
                                                                                                _19078 += _19190;
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                    if (_19126_ladder_break)
                                                                                    {
                                                                                        break;
                                                                                    }
                                                                                    _19081++;
                                                                                    continue;
                                                                                }
                                                                                if (_19078 > 9.9999997473787516355514526367188e-05)
                                                                                {
                                                                                    _19082 = _19080 / vec2(_19078);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _19082 = _19079;
                                                                                }
                                                                                vec3 _19219 = vec3(_19082, _22226);
                                                                                bool lampShadows = lamps.control.y > 0.5;
                                                                                float lampOcclusion;
                                                                                if (lampShadows)
                                                                                {
                                                                                    lampOcclusion = clamp(_19219.x, 0.0, 1.0);
                                                                                }
                                                                                else
                                                                                {
                                                                                    lampOcclusion = 1.0;
                                                                                }
                                                                                if (debugView == 29)
                                                                                {
                                                                                    float _6193 = _19219.y;
                                                                                    if (_6193 > 0.0040000001899898052215576171875)
                                                                                    {
                                                                                        buried = clamp(_6193, 0.0, 1.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        buried = 0.0;
                                                                                    }
                                                                                    entryPointParam_fragmentMain = vec4(clamp(_19219.x, 0.0, 1.0), buried, 0.0, 1.0);
                                                                                }
                                                                                else
                                                                                {
                                                                                    float trust;
                                                                                    if (debugView == 30)
                                                                                    {
                                                                                        float _6209 = clamp(_19219.x, 0.0, 1.0);
                                                                                        float _6210 = _19219.y;
                                                                                        if (_6210 > 0.0)
                                                                                        {
                                                                                            trust = clamp(_6210 - 0.00200000009499490261077880859375, 0.0, 1.0);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            trust = 0.0;
                                                                                        }
                                                                                        entryPointParam_fragmentMain = vec4(clamp((1.0 - _6209) - trust, 0.0, 1.0), _6209, trust, 1.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        if (debugView == 26)
                                                                                        {
                                                                                            if (lampShadows)
                                                                                            {
                                                                                                lampGridded = _19219.y <= 0.0;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                lampGridded = false;
                                                                                            }
                                                                                            if (lampGridded)
                                                                                            {
                                                                                                _90 = vec4(0.60000002384185791015625, 0.0, 0.0, 1.0);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _90 = vec4(lampOcclusion, lampOcclusion, lampOcclusion, 1.0);
                                                                                            }
                                                                                            entryPointParam_fragmentMain = _90;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            uint lampFirst = 0u;
                                                                                            uint lampListed = 0u;
                                                                                            uint lampCell;
                                                                                            bool _19228;
                                                                                            {
                                                                                                lampCell = 0u;
                                                                                                bool _19229;
                                                                                                if (uLampGrid._member0[0] == 0u)
                                                                                                {
                                                                                                    _19229 = true;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _19229 = uLampGrid._member0[1] == 0u;
                                                                                                }
                                                                                                if (_19229)
                                                                                                {
                                                                                                    _19228 = false;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    float _19250 = uintBitsToFloat(uLampGrid._member0[3]);
                                                                                                    int _19230;
                                                                                                    if (_5985 <= _19250)
                                                                                                    {
                                                                                                        _19230 = 0;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        _19230 = int(floor(log2(_5985 / _19250) * uintBitsToFloat(uLampGrid._member0[4])));
                                                                                                    }
                                                                                                    lampCell = (((uint(clamp(_19230, 0, int(uLampGrid._member0[2]) - 1)) * uLampGrid._member0[1]) + uint(clamp(int(floor(input_uv.y * uintBitsToFloat(uLampGrid._member0[6]))), 0, int(uLampGrid._member0[1]) - 1))) * uLampGrid._member0[0]) + uint(clamp(int(floor(input_uv.x * uintBitsToFloat(uLampGrid._member0[5]))), 0, int(uLampGrid._member0[0]) - 1));
                                                                                                    _19228 = true;
                                                                                                }
                                                                                            }
                                                                                            if (_19228)
                                                                                            {
                                                                                                uint _19298 = lampCell * 32u;
                                                                                                uint _19299 = 8u + _19298;
                                                                                                lampListed = uLampGrid._member0[_19299];
                                                                                                lampFirst = _19298 + 9u;
                                                                                                lampGridded = uLampGrid._member0[_19299] != 4294967295u;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                lampGridded = false;
                                                                                            }
                                                                                            int _120;
                                                                                            if (lampGridded)
                                                                                            {
                                                                                                _120 = int(lampListed);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _120 = int(lamps.control.x + 0.5);
                                                                                            }
                                                                                            int n = 0;
                                                                                            lampLight = vec3(0.0);
                                                                                            int i;
                                                                                            vec3 _19312;
                                                                                            float _19313;
                                                                                            float _19314;
                                                                                            float _19315;
                                                                                            vec3 _19316;
                                                                                            bool _19317;
                                                                                            float _19465;
                                                                                            float _19500;
                                                                                            float _19501;
                                                                                            float _19502;
                                                                                            for (;;)
                                                                                            {
                                                                                                bool _277_ladder_break = false;
                                                                                                {
                                                                                                    if (!(n < _120))
                                                                                                    {
                                                                                                        _277_ladder_break = true;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        if (lampGridded)
                                                                                                        {
                                                                                                            i = int(uLampGrid._member0[lampFirst + uint(n)]);
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            i = n;
                                                                                                        }
                                                                                                        {
                                                                                                            vec3 _19328 = lamps.positionRadius.data[i].xyz - _10855;
                                                                                                            float _19329 = dot(_19328, _19328);
                                                                                                            {
                                                                                                                float _19469 = lamps.positionRadius.data[i].w * lamps.positionRadius.data[i].w;
                                                                                                                if (_19329 >= _19469)
                                                                                                                {
                                                                                                                    _19465 = 0.0;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    float _19474 = _19329 / max(_19469, 9.9999997473787516355514526367188e-05);
                                                                                                                    float _19477 = clamp(1.0 - (_19474 * _19474), 0.0, 1.0);
                                                                                                                    _19465 = _19477 * _19477;
                                                                                                                }
                                                                                                            }
                                                                                                            if (_19465 <= 0.0)
                                                                                                            {
                                                                                                                _19312 = vec3(0.0);
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                vec3 _19339 = (vec4(_19328, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz;
                                                                                                                vec3 _19342 = _19339 * inversesqrt(max(_19329, 9.9999999392252902907785028219223e-09));
                                                                                                                if (dot(lamps.direction.data[i].xyz, lamps.direction.data[i].xyz) > 0.25)
                                                                                                                {
                                                                                                                    _19313 = _19465 * max(dot(normalize((vec4(lamps.direction.data[i].xyz, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz), -_19342), 0.0);
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    _19313 = _19465;
                                                                                                                }
                                                                                                                if (_19313 <= 0.0)
                                                                                                                {
                                                                                                                    _19312 = vec3(0.0);
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    float _19373 = clamp(lamps.direction.data[i].w, 0.0500000007450580596923828125, 1.0);
                                                                                                                    vec3 _19382 = (vec4(lamps.rect.data[i].xyz, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz;
                                                                                                                    if (dot(_19382, _19382) > 9.9999997473787516355514526367188e-05)
                                                                                                                    {
                                                                                                                        vec3 _19388 = _19339 - _19382;
                                                                                                                        vec3 _19389 = _19382 * 2.0;
                                                                                                                        {
                                                                                                                            float _19506 = dot(normal, _19388);
                                                                                                                            float _19507 = dot(normal, _19389);
                                                                                                                            if (abs(_19507) > 9.9999999747524270787835121154785e-07)
                                                                                                                            {
                                                                                                                                float _19516 = (-_19506) / _19507;
                                                                                                                                if (_19507 > 0.0)
                                                                                                                                {
                                                                                                                                    _19501 = 1.0;
                                                                                                                                    _19502 = max(0.0, _19516);
                                                                                                                                }
                                                                                                                                else
                                                                                                                                {
                                                                                                                                    _19501 = min(1.0, _19516);
                                                                                                                                    _19502 = 0.0;
                                                                                                                                }
                                                                                                                                if (_19501 <= _19502)
                                                                                                                                {
                                                                                                                                    _19500 = 0.0;
                                                                                                                                }
                                                                                                                                else
                                                                                                                                {
                                                                                                                                    float _19529 = dot(_19389, _19389);
                                                                                                                                    float _19530 = dot(_19388, _19389);
                                                                                                                                    float _19531 = dot(_19388, _19388);
                                                                                                                                    float _19534 = (_19529 * _19531) - (_19530 * _19530);
                                                                                                                                    if (_19534 <= ((9.9999997473787516355514526367188e-06 * _19529) * _19531))
                                                                                                                                    {
                                                                                                                                        vec3 _19544 = _19388 + (_19389 * (0.5 * (_19502 + _19501)));
                                                                                                                                        float _19546 = max(dot(_19544, _19544), 9.9999997473787516355514526367188e-05);
                                                                                                                                        _19500 = (clamp(dot(normal, _19544) * inversesqrt(_19546), 0.0, 1.0) / _19546) * (_19501 - _19502);
                                                                                                                                    }
                                                                                                                                    else
                                                                                                                                    {
                                                                                                                                        float _19558 = _19529 * _19502;
                                                                                                                                        float _19561 = 2.0 * _19530;
                                                                                                                                        float _19569 = _19529 * _19501;
                                                                                                                                        _19500 = max((((_19506 * (_19569 + _19530)) - (_19507 * ((_19530 * _19501) + _19531))) / (_19534 * sqrt(max(((_19569 * _19501) + (_19561 * _19501)) + _19531, 9.9999999392252902907785028219223e-09)))) - (((_19506 * (_19558 + _19530)) - (_19507 * ((_19530 * _19502) + _19531))) / (_19534 * sqrt(max(((_19558 * _19502) + (_19561 * _19502)) + _19531, 9.9999999392252902907785028219223e-09)))), 0.0);
                                                                                                                                    }
                                                                                                                                }
                                                                                                                            }
                                                                                                                            else
                                                                                                                            {
                                                                                                                                if (_19506 <= 0.0)
                                                                                                                                {
                                                                                                                                    _19500 = 0.0;
                                                                                                                                }
                                                                                                                                else
                                                                                                                                {
                                                                                                                                    _19501 = 1.0;
                                                                                                                                    _19502 = 0.0;
                                                                                                                                    if (_19501 <= _19502)
                                                                                                                                    {
                                                                                                                                        _19500 = 0.0;
                                                                                                                                    }
                                                                                                                                    else
                                                                                                                                    {
                                                                                                                                        float _19529 = dot(_19389, _19389);
                                                                                                                                        float _19530 = dot(_19388, _19389);
                                                                                                                                        float _19531 = dot(_19388, _19388);
                                                                                                                                        float _19534 = (_19529 * _19531) - (_19530 * _19530);
                                                                                                                                        if (_19534 <= ((9.9999997473787516355514526367188e-06 * _19529) * _19531))
                                                                                                                                        {
                                                                                                                                            vec3 _19544 = _19388 + (_19389 * (0.5 * (_19502 + _19501)));
                                                                                                                                            float _19546 = max(dot(_19544, _19544), 9.9999997473787516355514526367188e-05);
                                                                                                                                            _19500 = (clamp(dot(normal, _19544) * inversesqrt(_19546), 0.0, 1.0) / _19546) * (_19501 - _19502);
                                                                                                                                        }
                                                                                                                                        else
                                                                                                                                        {
                                                                                                                                            float _19558 = _19529 * _19502;
                                                                                                                                            float _19561 = 2.0 * _19530;
                                                                                                                                            float _19569 = _19529 * _19501;
                                                                                                                                            _19500 = max((((_19506 * (_19569 + _19530)) - (_19507 * ((_19530 * _19501) + _19531))) / (_19534 * sqrt(max(((_19569 * _19501) + (_19561 * _19501)) + _19531, 9.9999999392252902907785028219223e-09)))) - (((_19506 * (_19558 + _19530)) - (_19507 * ((_19530 * _19502) + _19531))) / (_19534 * sqrt(max(((_19558 * _19502) + (_19561 * _19502)) + _19531, 9.9999999392252902907785028219223e-09)))), 0.0);
                                                                                                                                        }
                                                                                                                                    }
                                                                                                                                }
                                                                                                                            }
                                                                                                                        }
                                                                                                                        vec3 _19392 = reflect(-_5019, normal);
                                                                                                                        float _19393 = dot(_19392, _19389);
                                                                                                                        float _19396 = dot(_19389, _19389) - (_19393 * _19393);
                                                                                                                        if (_19396 > 9.9999999747524270787835121154785e-07)
                                                                                                                        {
                                                                                                                            _19314 = ((dot(_19392, _19388) * _19393) - dot(_19388, _19389)) / _19396;
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            _19314 = 0.5;
                                                                                                                        }
                                                                                                                        _19316 = _19388 + (_19389 * clamp(_19314, 0.0, 1.0));
                                                                                                                        _19314 = _19500;
                                                                                                                        _19315 = clamp(lamps.rect.data[i].w, 0.0199999995529651641845703125, _19373);
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        _19316 = _19339;
                                                                                                                        _19314 = clamp(dot(normal, _19342), 0.0, 1.0) / max(_19329, _19373 * _19373);
                                                                                                                        _19315 = _19373;
                                                                                                                    }
                                                                                                                    float _19416 = max(dot(_19316, _19316), 9.9999999747524270787835121154785e-07);
                                                                                                                    vec3 _19419 = _19316 * inversesqrt(_19416);
                                                                                                                    if (_19314 <= 0.0)
                                                                                                                    {
                                                                                                                        _19317 = dot(normal, _19419) <= 0.0;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        _19317 = false;
                                                                                                                    }
                                                                                                                    if (_19317)
                                                                                                                    {
                                                                                                                        _19312 = vec3(0.0);
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        float _19435 = max(roughness, 0.0199999995529651641845703125) * max(roughness, 0.0199999995529651641845703125);
                                                                                                                        float _19441 = clamp(_19435 + (_19315 / (2.0 * sqrt(_19416))), 0.0, 1.0);
                                                                                                                        vec3 _19606 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                                                        float _19607 = max(sqrt(_19441), 0.0199999995529651641845703125);
                                                                                                                        float _19608 = _19607 * _19607;
                                                                                                                        float _19609 = _19608 * _19608;
                                                                                                                        vec3 _19610 = _5019 + _19419;
                                                                                                                        vec3 _19614 = _19610 * inversesqrt(max(dot(_19610, _19610), 9.9999999392252902907785028219223e-09));
                                                                                                                        float _19616 = clamp(dot(normal, _19614), 0.0, 1.0);
                                                                                                                        float _19620 = clamp(dot(normal, _19419), 0.0, 1.0);
                                                                                                                        float _19624 = clamp(abs(dot(normal, _5019)) + 9.9999997473787516355514526367188e-06, 0.0, 1.0);
                                                                                                                        float _19628 = ((_19616 * _19616) * (_19609 - 1.0)) + 1.0;
                                                                                                                        _19312 = ((lamps.colourIntensity.data[i].xyz * lamps.colourIntensity.data[i].w) * _19313) * (((albedo * (1.0 - _5007)) * _19314) + ((((((_19606 + ((vec3(clamp(50.0 * _19606.y, 0.0, 1.0)) - _19606) * pow(1.0 - clamp(dot(_5019, _19614), 0.0, 1.0), 5.0))) * ((_19609 / ((3.1415927410125732421875 * _19628) * _19628)) * (0.5 / max(mix((2.0 * _19620) * _19624, _19620 + _19624, _19608), 9.9999999747524270787835121154785e-07)))) * _19620) * ((_19435 / _19441) * (_19435 / _19441))) * (1.0 / max(_19416, _19315 * _19315))) * 3.1415927410125732421875));
                                                                                                                    }
                                                                                                                }
                                                                                                            }
                                                                                                        }
                                                                                                        vec3 lampTerm = _19312 * lampOcclusion;
                                                                                                        if (!(all(lessThanEqual(lampTerm, vec3(0.0)))))
                                                                                                        {
                                                                                                            sunLight += lampTerm;
                                                                                                            lampLight += lampTerm;
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                                if (_277_ladder_break)
                                                                                                {
                                                                                                    break;
                                                                                                }
                                                                                                n++;
                                                                                                continue;
                                                                                            }
                                                                                            if (debugView == 14)
                                                                                            {
                                                                                                entryPointParam_fragmentMain = vec4(lampLight, 1.0);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                vec3 flashLight;
                                                                                                if (any(greaterThan(_15987, vec3(0.0))))
                                                                                                {
                                                                                                    vec3 _19658 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                                    float _19659 = max(roughness, 0.0199999995529651641845703125);
                                                                                                    float _19660 = _19659 * _19659;
                                                                                                    float _19661 = _19660 * _19660;
                                                                                                    vec3 _19662 = _5019 + flashDir;
                                                                                                    vec3 _19666 = _19662 * inversesqrt(max(dot(_19662, _19662), 9.9999999392252902907785028219223e-09));
                                                                                                    float _19668 = clamp(dot(normal, _19666), 0.0, 1.0);
                                                                                                    float _19672 = clamp(dot(normal, flashDir), 0.0, 1.0);
                                                                                                    float _19676 = clamp(abs(dot(normal, _5019)) + 9.9999997473787516355514526367188e-06, 0.0, 1.0);
                                                                                                    float _19680 = ((_19668 * _19668) * (_19661 - 1.0)) + 1.0;
                                                                                                    vec3 flashLight_1 = ((((albedo * (1.0 - _5007)) * (_19672 * 0.3183098733425140380859375)) + (((_19658 + ((vec3(clamp(50.0 * _19658.y, 0.0, 1.0)) - _19658) * pow(1.0 - clamp(dot(_5019, _19666), 0.0, 1.0), 5.0))) * ((_19661 / ((3.1415927410125732421875 * _19680) * _19680)) * (0.5 / max(mix((2.0 * _19672) * _19676, _19672 + _19676, _19660), 9.9999999747524270787835121154785e-07)))) * _19672)) * _15987) * 3.1415927410125732421875;
                                                                                                    flashLight = flashLight_1;
                                                                                                    sunLight += flashLight_1;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    flashLight = vec3(0.0);
                                                                                                }
                                                                                                if (debugView == 27)
                                                                                                {
                                                                                                    entryPointParam_fragmentMain = vec4(flashLight, 1.0);
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    vec3 diffuseColour = albedo - (albedo * _5007);
                                                                                                    bool gathered = gi.giParams.x > 0.0;
                                                                                                    bool _6837 = !gathered;
                                                                                                    if (_6837)
                                                                                                    {
                                                                                                        lampGridded = true;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        lampGridded = debugView == 9;
                                                                                                    }
                                                                                                    if (lampGridded)
                                                                                                    {
                                                                                                        lampGridded = gi.probeOrigin.w > 0.5;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        lampGridded = false;
                                                                                                    }
                                                                                                    vec3 indirect;
                                                                                                    if (lampGridded)
                                                                                                    {
                                                                                                        vec3 worldPos = (_1873 * spvWorkaroundRowMajor(gi.viewToWorld)).xyz + gi.camera.xyz;
                                                                                                        vec3 grid = ((worldPos + (normal * gi.probeMisc.x)) - gi.probeOrigin.xyz) / vec3(gi.probeInvCount.w);
                                                                                                        vec3 uvw = (grid + vec3(0.5)) * gi.probeInvCount.xyz;
                                                                                                        if (all(greaterThanEqual(uvw, vec3(0.0))))
                                                                                                        {
                                                                                                            lampGridded = all(lessThanEqual(uvw, vec3(1.0)));
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            lampGridded = false;
                                                                                                        }
                                                                                                        if (lampGridded)
                                                                                                        {
                                                                                                            vec4 sh = vec4(1.0, normal);
                                                                                                            vec3 probeLight = vec3(max(dot(textureLod(_22281, uvw, 0.0), sh), 0.0), max(dot(textureLod(_22283, uvw, 0.0), sh), 0.0), max(dot(textureLod(_22285, uvw, 0.0), sh), 0.0));
                                                                                                            if (debugView == 9)
                                                                                                            {
                                                                                                                entryPointParam_fragmentMain = vec4(probeLight * gi.probeSky.xyz, 1.0);
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                vec4 sampled_3 = textureLod(_22287, uvw, 0.0);
                                                                                                                float _6948 = sampled_3.x;
                                                                                                                float _6951 = max(sampled_3.y - (_6948 * _6948), 9.9999997473787516355514526367188e-05);
                                                                                                                float _6960 = length(worldPos - (gi.probeOrigin.xyz + (round(grid) * gi.probeInvCount.w)));
                                                                                                                if (_6960 > _6948)
                                                                                                                {
                                                                                                                    float difference = _6960 - _6948;
                                                                                                                    float trust_1 = _6951 / (_6951 + (difference * difference));
                                                                                                                    trust = (trust_1 * trust_1) * trust_1;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    trust = 1.0;
                                                                                                                }
                                                                                                                indirect = mix(light.ambient.xyz, probeLight * gi.probeSky.xyz, vec3(trust * gi.probeMisc.y));
                                                                                                                if (debugView == 9)
                                                                                                                {
                                                                                                                    entryPointParam_fragmentMain = vec4(0.0, 0.0, 0.0, 1.0);
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    if (gathered)
                                                                                                                    {
                                                                                                                        indirect = textureLod(_22257, input_uv, 0.0).xyz * gi.giParams.x;
                                                                                                                    }
                                                                                                                    float ambientVisibility = _7518.w;
                                                                                                                    if (gi.giParams.z > 0.5)
                                                                                                                    {
                                                                                                                        trust = ambientVisibility * textureLod(_22255, input_uv, 0.0).x;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        trust = ambientVisibility;
                                                                                                                    }
                                                                                                                    float ambientVisibility_1 = clamp(trust + (buried * 0.5), 0.0, 1.0) * (1.0 - (0.20000000298023223876953125 * _21460));
                                                                                                                    vec3 indirect_1;
                                                                                                                    if (ambientVisibility_1 < 1.0)
                                                                                                                    {
                                                                                                                        vec3 _19721 = max(vec3(ambientVisibility_1), ((((((albedo * 2.040400028228759765625) - vec3(0.3323999941349029541015625)) * ambientVisibility_1) + (vec3(0.6417000293731689453125) - (albedo * 4.79510021209716796875))) * ambientVisibility_1) + ((albedo * 2.755199909210205078125) + vec3(0.69029998779296875))) * ambientVisibility_1);
                                                                                                                        if (gi.probeOrigin.w > 0.5)
                                                                                                                        {
                                                                                                                            lampGridded = _6837;
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            lampGridded = false;
                                                                                                                        }
                                                                                                                        if (lampGridded)
                                                                                                                        {
                                                                                                                            lampLight = mix(vec3(1.0), _19721, vec3(0.5));
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            lampLight = _19721;
                                                                                                                        }
                                                                                                                        indirect_1 = indirect * lampLight;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        indirect_1 = indirect;
                                                                                                                    }
                                                                                                                    float _7098 = clamp(dot(normal, _5019), 9.9999997473787516355514526367188e-05, 1.0);
                                                                                                                    vec3 _7104 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                                                    float _19724 = 1.0 - roughness;
                                                                                                                    float _19735 = 1.03999996185302734375 * (((min(_19724 * _19724, exp2((-9.27999973297119140625) * _7098)) * _19724) + 0.0425000004470348358154296875) - (0.0274999998509883880615234375 * roughness));
                                                                                                                    vec2 _19740 = vec2((1.03999996185302734375 - (0.572000026702880859375 * roughness)) - _19735, ((0.02199999988079071044921875 * roughness) - 0.039999999105930328369140625) + _19735);
                                                                                                                    vec3 ambientSpecular_1 = ((indirect * 0.3183098733425140380859375) * ((_7104 * _19740.x) + vec3(clamp(50.0 * _7104.y, 0.0, 1.0) * _19740.y))) * clamp((pow(_7098 + ambientVisibility_1, roughness * roughness) - 1.0) + ambientVisibility_1, 0.0, 1.0);
                                                                                                                    vec3 ambientSpecular;
                                                                                                                    if (gi.shelterMap2.z > 0.0)
                                                                                                                    {
                                                                                                                        ambientSpecular = ambientSpecular_1 * (1.0 - clamp((gi.shelterMap2.z - roughness) / max(gi.shelterMap2.z * 0.25, 0.001000000047497451305389404296875), 0.0, 1.0));
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        ambientSpecular = ambientSpecular_1;
                                                                                                                    }
                                                                                                                    vec3 ambientSpecular_2 = ambientSpecular * (1.0 - waterMask);
                                                                                                                    vec3 bakedShare = (albedo * baked) * (light.sky.y * light.sunColourScale.w);
                                                                                                                    if (gathered)
                                                                                                                    {
                                                                                                                        vec3 _19753 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                        float _19754 = dot(_1864, worldRayToPixel);
                                                                                                                        float _19781 = 1.6400001049041748046875 + (_19754 * (-1.60000002384185791015625));
                                                                                                                        vec3 _19769 = ((((((diffuseColour * 0.3183098733425140380859375) * indirect_1) + ambientSpecular_2) + sunLight) + bakedShare) * _19753) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19754 * _19754)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19781) * sqrt(max(_19781, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19753) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                        vec3 _19789;
                                                                                                                        {
                                                                                                                            if (gi.fog.z <= 0.0)
                                                                                                                            {
                                                                                                                                _19789 = _19769;
                                                                                                                            }
                                                                                                                            else
                                                                                                                            {
                                                                                                                                vec4 _19819 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                                _19789 = (_19769 * _19819.w) + _19819.xyz;
                                                                                                                            }
                                                                                                                        }
                                                                                                                        entryPointParam_fragmentMain = vec4(_19789, 1.0);
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        vec4 _19829 = vec4(normal, 1.0);
                                                                                                                        vec4 _19845 = _19829.xyzz * _19829.yzzx;
                                                                                                                        vec3 _19877 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                        float _19878 = dot(_1864, worldRayToPixel);
                                                                                                                        float _19905 = 1.6400001049041748046875 + (_19878 * (-1.60000002384185791015625));
                                                                                                                        vec3 _19893 = (((((((albedo * indirect_1) * light.sunColourScale.w) + (max(vec3(0.0), (vec3(dot(texelFetch(_22290, ivec2(0), 0), _19829), dot(texelFetch(_22290, ivec2(1, 0), 0), _19829), dot(texelFetch(_22290, ivec2(2, 0), 0), _19829)) + vec3(dot(texelFetch(_22290, ivec2(3, 0), 0), _19845), dot(texelFetch(_22290, ivec2(4, 0), 0), _19845), dot(texelFetch(_22290, ivec2(5, 0), 0), _19845))) + (texelFetch(_22290, ivec2(6, 0), 0).xyz * ((normal.x * normal.x) - (normal.y * normal.y)))) * diffuseColour)) + ambientSpecular_2) + sunLight) + bakedShare) * _19877) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19878 * _19878)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19905) * sqrt(max(_19905, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19877) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                        vec3 _19913;
                                                                                                                        {
                                                                                                                            if (gi.fog.z <= 0.0)
                                                                                                                            {
                                                                                                                                _19913 = _19893;
                                                                                                                            }
                                                                                                                            else
                                                                                                                            {
                                                                                                                                vec4 _19943 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                                _19913 = (_19893 * _19943.w) + _19943.xyz;
                                                                                                                            }
                                                                                                                        }
                                                                                                                        entryPointParam_fragmentMain = vec4(_19913, 1.0);
                                                                                                                    }
                                                                                                                }
                                                                                                            }
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            indirect = light.ambient.xyz;
                                                                                                            if (debugView == 9)
                                                                                                            {
                                                                                                                entryPointParam_fragmentMain = vec4(0.0, 0.0, 0.0, 1.0);
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                if (gathered)
                                                                                                                {
                                                                                                                    indirect = textureLod(_22257, input_uv, 0.0).xyz * gi.giParams.x;
                                                                                                                }
                                                                                                                float ambientVisibility = _7518.w;
                                                                                                                if (gi.giParams.z > 0.5)
                                                                                                                {
                                                                                                                    trust = ambientVisibility * textureLod(_22255, input_uv, 0.0).x;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    trust = ambientVisibility;
                                                                                                                }
                                                                                                                float ambientVisibility_1 = clamp(trust + (buried * 0.5), 0.0, 1.0) * (1.0 - (0.20000000298023223876953125 * _21460));
                                                                                                                vec3 indirect_1;
                                                                                                                if (ambientVisibility_1 < 1.0)
                                                                                                                {
                                                                                                                    vec3 _19721 = max(vec3(ambientVisibility_1), ((((((albedo * 2.040400028228759765625) - vec3(0.3323999941349029541015625)) * ambientVisibility_1) + (vec3(0.6417000293731689453125) - (albedo * 4.79510021209716796875))) * ambientVisibility_1) + ((albedo * 2.755199909210205078125) + vec3(0.69029998779296875))) * ambientVisibility_1);
                                                                                                                    if (gi.probeOrigin.w > 0.5)
                                                                                                                    {
                                                                                                                        lampGridded = _6837;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        lampGridded = false;
                                                                                                                    }
                                                                                                                    if (lampGridded)
                                                                                                                    {
                                                                                                                        lampLight = mix(vec3(1.0), _19721, vec3(0.5));
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        lampLight = _19721;
                                                                                                                    }
                                                                                                                    indirect_1 = indirect * lampLight;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    indirect_1 = indirect;
                                                                                                                }
                                                                                                                float _7098 = clamp(dot(normal, _5019), 9.9999997473787516355514526367188e-05, 1.0);
                                                                                                                vec3 _7104 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                                                float _19724 = 1.0 - roughness;
                                                                                                                float _19735 = 1.03999996185302734375 * (((min(_19724 * _19724, exp2((-9.27999973297119140625) * _7098)) * _19724) + 0.0425000004470348358154296875) - (0.0274999998509883880615234375 * roughness));
                                                                                                                vec2 _19740 = vec2((1.03999996185302734375 - (0.572000026702880859375 * roughness)) - _19735, ((0.02199999988079071044921875 * roughness) - 0.039999999105930328369140625) + _19735);
                                                                                                                vec3 ambientSpecular_1 = ((indirect * 0.3183098733425140380859375) * ((_7104 * _19740.x) + vec3(clamp(50.0 * _7104.y, 0.0, 1.0) * _19740.y))) * clamp((pow(_7098 + ambientVisibility_1, roughness * roughness) - 1.0) + ambientVisibility_1, 0.0, 1.0);
                                                                                                                vec3 ambientSpecular;
                                                                                                                if (gi.shelterMap2.z > 0.0)
                                                                                                                {
                                                                                                                    ambientSpecular = ambientSpecular_1 * (1.0 - clamp((gi.shelterMap2.z - roughness) / max(gi.shelterMap2.z * 0.25, 0.001000000047497451305389404296875), 0.0, 1.0));
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    ambientSpecular = ambientSpecular_1;
                                                                                                                }
                                                                                                                vec3 ambientSpecular_2 = ambientSpecular * (1.0 - waterMask);
                                                                                                                vec3 bakedShare = (albedo * baked) * (light.sky.y * light.sunColourScale.w);
                                                                                                                if (gathered)
                                                                                                                {
                                                                                                                    vec3 _19753 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                    float _19754 = dot(_1864, worldRayToPixel);
                                                                                                                    float _19781 = 1.6400001049041748046875 + (_19754 * (-1.60000002384185791015625));
                                                                                                                    vec3 _19769 = ((((((diffuseColour * 0.3183098733425140380859375) * indirect_1) + ambientSpecular_2) + sunLight) + bakedShare) * _19753) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19754 * _19754)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19781) * sqrt(max(_19781, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19753) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                    vec3 _19789;
                                                                                                                    {
                                                                                                                        if (gi.fog.z <= 0.0)
                                                                                                                        {
                                                                                                                            _19789 = _19769;
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            vec4 _19819 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                            _19789 = (_19769 * _19819.w) + _19819.xyz;
                                                                                                                        }
                                                                                                                    }
                                                                                                                    entryPointParam_fragmentMain = vec4(_19789, 1.0);
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    vec4 _19829 = vec4(normal, 1.0);
                                                                                                                    vec4 _19845 = _19829.xyzz * _19829.yzzx;
                                                                                                                    vec3 _19877 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                    float _19878 = dot(_1864, worldRayToPixel);
                                                                                                                    float _19905 = 1.6400001049041748046875 + (_19878 * (-1.60000002384185791015625));
                                                                                                                    vec3 _19893 = (((((((albedo * indirect_1) * light.sunColourScale.w) + (max(vec3(0.0), (vec3(dot(texelFetch(_22290, ivec2(0), 0), _19829), dot(texelFetch(_22290, ivec2(1, 0), 0), _19829), dot(texelFetch(_22290, ivec2(2, 0), 0), _19829)) + vec3(dot(texelFetch(_22290, ivec2(3, 0), 0), _19845), dot(texelFetch(_22290, ivec2(4, 0), 0), _19845), dot(texelFetch(_22290, ivec2(5, 0), 0), _19845))) + (texelFetch(_22290, ivec2(6, 0), 0).xyz * ((normal.x * normal.x) - (normal.y * normal.y)))) * diffuseColour)) + ambientSpecular_2) + sunLight) + bakedShare) * _19877) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19878 * _19878)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19905) * sqrt(max(_19905, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19877) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                    vec3 _19913;
                                                                                                                    {
                                                                                                                        if (gi.fog.z <= 0.0)
                                                                                                                        {
                                                                                                                            _19913 = _19893;
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            vec4 _19943 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                            _19913 = (_19893 * _19943.w) + _19943.xyz;
                                                                                                                        }
                                                                                                                    }
                                                                                                                    entryPointParam_fragmentMain = vec4(_19913, 1.0);
                                                                                                                }
                                                                                                            }
                                                                                                        }
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        indirect = light.ambient.xyz;
                                                                                                        if (debugView == 9)
                                                                                                        {
                                                                                                            entryPointParam_fragmentMain = vec4(0.0, 0.0, 0.0, 1.0);
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            if (gathered)
                                                                                                            {
                                                                                                                indirect = textureLod(_22257, input_uv, 0.0).xyz * gi.giParams.x;
                                                                                                            }
                                                                                                            float ambientVisibility = _7518.w;
                                                                                                            if (gi.giParams.z > 0.5)
                                                                                                            {
                                                                                                                trust = ambientVisibility * textureLod(_22255, input_uv, 0.0).x;
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                trust = ambientVisibility;
                                                                                                            }
                                                                                                            float ambientVisibility_1 = clamp(trust + (buried * 0.5), 0.0, 1.0) * (1.0 - (0.20000000298023223876953125 * _21460));
                                                                                                            vec3 indirect_1;
                                                                                                            if (ambientVisibility_1 < 1.0)
                                                                                                            {
                                                                                                                vec3 _19721 = max(vec3(ambientVisibility_1), ((((((albedo * 2.040400028228759765625) - vec3(0.3323999941349029541015625)) * ambientVisibility_1) + (vec3(0.6417000293731689453125) - (albedo * 4.79510021209716796875))) * ambientVisibility_1) + ((albedo * 2.755199909210205078125) + vec3(0.69029998779296875))) * ambientVisibility_1);
                                                                                                                if (gi.probeOrigin.w > 0.5)
                                                                                                                {
                                                                                                                    lampGridded = _6837;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    lampGridded = false;
                                                                                                                }
                                                                                                                if (lampGridded)
                                                                                                                {
                                                                                                                    lampLight = mix(vec3(1.0), _19721, vec3(0.5));
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    lampLight = _19721;
                                                                                                                }
                                                                                                                indirect_1 = indirect * lampLight;
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                indirect_1 = indirect;
                                                                                                            }
                                                                                                            float _7098 = clamp(dot(normal, _5019), 9.9999997473787516355514526367188e-05, 1.0);
                                                                                                            vec3 _7104 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                                            float _19724 = 1.0 - roughness;
                                                                                                            float _19735 = 1.03999996185302734375 * (((min(_19724 * _19724, exp2((-9.27999973297119140625) * _7098)) * _19724) + 0.0425000004470348358154296875) - (0.0274999998509883880615234375 * roughness));
                                                                                                            vec2 _19740 = vec2((1.03999996185302734375 - (0.572000026702880859375 * roughness)) - _19735, ((0.02199999988079071044921875 * roughness) - 0.039999999105930328369140625) + _19735);
                                                                                                            vec3 ambientSpecular_1 = ((indirect * 0.3183098733425140380859375) * ((_7104 * _19740.x) + vec3(clamp(50.0 * _7104.y, 0.0, 1.0) * _19740.y))) * clamp((pow(_7098 + ambientVisibility_1, roughness * roughness) - 1.0) + ambientVisibility_1, 0.0, 1.0);
                                                                                                            vec3 ambientSpecular;
                                                                                                            if (gi.shelterMap2.z > 0.0)
                                                                                                            {
                                                                                                                ambientSpecular = ambientSpecular_1 * (1.0 - clamp((gi.shelterMap2.z - roughness) / max(gi.shelterMap2.z * 0.25, 0.001000000047497451305389404296875), 0.0, 1.0));
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                ambientSpecular = ambientSpecular_1;
                                                                                                            }
                                                                                                            vec3 ambientSpecular_2 = ambientSpecular * (1.0 - waterMask);
                                                                                                            vec3 bakedShare = (albedo * baked) * (light.sky.y * light.sunColourScale.w);
                                                                                                            if (gathered)
                                                                                                            {
                                                                                                                vec3 _19753 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                float _19754 = dot(_1864, worldRayToPixel);
                                                                                                                float _19781 = 1.6400001049041748046875 + (_19754 * (-1.60000002384185791015625));
                                                                                                                vec3 _19769 = ((((((diffuseColour * 0.3183098733425140380859375) * indirect_1) + ambientSpecular_2) + sunLight) + bakedShare) * _19753) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19754 * _19754)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19781) * sqrt(max(_19781, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19753) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                vec3 _19789;
                                                                                                                {
                                                                                                                    if (gi.fog.z <= 0.0)
                                                                                                                    {
                                                                                                                        _19789 = _19769;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        vec4 _19819 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                        _19789 = (_19769 * _19819.w) + _19819.xyz;
                                                                                                                    }
                                                                                                                }
                                                                                                                entryPointParam_fragmentMain = vec4(_19789, 1.0);
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                vec4 _19829 = vec4(normal, 1.0);
                                                                                                                vec4 _19845 = _19829.xyzz * _19829.yzzx;
                                                                                                                vec3 _19877 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                float _19878 = dot(_1864, worldRayToPixel);
                                                                                                                float _19905 = 1.6400001049041748046875 + (_19878 * (-1.60000002384185791015625));
                                                                                                                vec3 _19893 = (((((((albedo * indirect_1) * light.sunColourScale.w) + (max(vec3(0.0), (vec3(dot(texelFetch(_22290, ivec2(0), 0), _19829), dot(texelFetch(_22290, ivec2(1, 0), 0), _19829), dot(texelFetch(_22290, ivec2(2, 0), 0), _19829)) + vec3(dot(texelFetch(_22290, ivec2(3, 0), 0), _19845), dot(texelFetch(_22290, ivec2(4, 0), 0), _19845), dot(texelFetch(_22290, ivec2(5, 0), 0), _19845))) + (texelFetch(_22290, ivec2(6, 0), 0).xyz * ((normal.x * normal.x) - (normal.y * normal.y)))) * diffuseColour)) + ambientSpecular_2) + sunLight) + bakedShare) * _19877) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19878 * _19878)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19905) * sqrt(max(_19905, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19877) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                vec3 _19913;
                                                                                                                {
                                                                                                                    if (gi.fog.z <= 0.0)
                                                                                                                    {
                                                                                                                        _19913 = _19893;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        vec4 _19943 = textureLod(_22243, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                        _19913 = (_19893 * _19943.w) + _19943.xyz;
                                                                                                                    }
                                                                                                                }
                                                                                                                entryPointParam_fragmentMain = vec4(_19913, 1.0);
                                                                                                            }
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}

