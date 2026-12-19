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

uvec3 _22263;
float _22264;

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

layout(binding = 0) uniform sampler2D _22270;
layout(binding = 2) uniform sampler2D _22273;
layout(binding = 3) uniform sampler2D _22276;
layout(binding = 4) uniform sampler2D _22279;
layout(binding = 19) uniform sampler3D _22281;
layout(binding = 13) uniform sampler2D _22284;
layout(binding = 14) uniform sampler2D _22286;
layout(binding = 15) uniform sampler2D _22288;
layout(binding = 1) uniform sampler2D _22291;
layout(binding = 12) uniform sampler2D _22293;
layout(binding = 9) uniform sampler2D _22295;
layout(binding = 21) uniform sampler2D _22298;
layout(binding = 20) uniform sampler2D _22301;
layout(binding = 23) uniform sampler2D _22304;
layout(binding = 22) uniform sampler2D _22307;
layout(binding = 10) uniform sampler2DArray _22310;
layout(binding = 11) uniform sampler2DArrayShadow _22312;
layout(binding = 17) uniform sampler2D _22314;
layout(binding = 18) uniform sampler2D _22317;
layout(binding = 5) uniform sampler3D _22319;
layout(binding = 6) uniform sampler3D _22321;
layout(binding = 7) uniform sampler3D _22323;
layout(binding = 8) uniform sampler3D _22325;
layout(binding = 16) uniform sampler2D _22328;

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
    bool _16964 = false;
    bool _16267 = false;
    {
        float _7533 = fwidth(input_uv.x);
        vec4 _7541 = texelFetch(_22270, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0);
        vec3 albedo = _7541.xyz;
        vec4 _7550 = texelFetch(_22273, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0);
        vec3 baked = texelFetch(_22276, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0).xyz;
        vec4 _7570 = vec4(texelFetch(_22279, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0).x, 0.0, 0.0, 0.0);
        float depth = _7570.x;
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
                    float _7576 = (_7550.y * 255.0) - 128.0;
                    float _7571;
                    if (_7576 > 0.5)
                    {
                        _7571 = _7576 * 0.0625;
                    }
                    else
                    {
                        _7571 = 1.0;
                    }
                    buried = _7571;
                }
                vec3 paintedSky = albedo * buried;
                if (light.stars.w < 0.5)
                {
                    vec3 _7584;
                    {
                        if (gi.fog.z <= 0.0)
                        {
                            _7584 = paintedSky;
                        }
                        else
                        {
                            vec4 _7614 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((gi.unproject.w * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                            _7584 = (paintedSky * _7614.w) + _7614.xyz;
                        }
                    }
                    sunLight = _7584;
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
                    uint _7623 = uvec2(textureSize(_22284, 0)).y;
                    float _7645 = acos(clamp(sqrt(max(0.0, (gi.giParams.w * gi.giParams.w) - 40449600.0)) / gi.giParams.w, -1.0, 1.0));
                    float _7646 = 3.1415927410125732421875 - _7645;
                    float _7649 = acos(clamp(_594.z, -1.0, 1.0));
                    float _7635;
                    if (_7649 < _7646)
                    {
                        _7635 = (1.0 - sqrt(max(0.0, 1.0 - (_7649 / _7646)))) * 0.5;
                    }
                    else
                    {
                        _7635 = (sqrt(max(0.0, (_7649 - _7646) / max(_7645, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                    }
                    float _7669 = atan(_594.y, _594.x);
                    float _7636;
                    if (_7669 < 0.0)
                    {
                        _7636 = _7669 + 6.283185482025146484375;
                    }
                    else
                    {
                        _7636 = _7669;
                    }
                    vec2 _7678 = vec2(_7636 * 0.15915493667125701904296875, _7635);
                    float _7632 = float(_7623);
                    _7678.y = min(_7678.y, (floor(_7632 * 0.5) - 1.0) / max(_7632 - 1.0, 1.0));
                    uvec2 _7697 = uvec2(textureSize(_22284, 0));
                    vec2 _7704 = vec2(float(_7697.x), float(_7697.y));
                    float _738 = 2.0 * _7533;
                    float sunPixelAngle = _738 / max(gi.unproject.x, 9.9999997473787516355514526367188e-05);
                    vec3 _751 = normalize((vec4(light.sunDirectionModel.xyz, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz);
                    vec3 _7721;
                    {
                        float _7726 = dot(_594, _751);
                        bool _7722;
                        if (_7726 <= 0.999000012874603271484375)
                        {
                            _7722 = true;
                        }
                        else
                        {
                            _7722 = _751.z <= (-0.0199999995529651641845703125);
                        }
                        if (_7722)
                        {
                            _7721 = vec3(0.0);
                        }
                        else
                        {
                            float _7737 = acos(clamp(_7726, 0.0, 1.0));
                            float _7738 = max(0.0046799997799098491668701171875, sunPixelAngle);
                            float _7739 = sunPixelAngle * 0.5;
                            float _7743 = 1.0 - smoothstep(_7738 - _7739, _7738 + _7739, _7737);
                            if (_7743 <= 0.0)
                            {
                                _7721 = vec3(0.0);
                            }
                            else
                            {
                                float _7748 = clamp(_7737 / _7738, 0.0, 1.0);
                                _7721 = min((light.sunColourScale.xyz * light.sunColourScale.w) / vec3(max(6.283185482025146484375 * (1.0 - cos(_7738)), 9.9999999392252902907785028219223e-09)), vec3(4000.0)) * ((0.4000000059604644775390625 + (0.60000002384185791015625 * sqrt(max(1.0 - (_7748 * _7748), 0.0)))) * _7743);
                            }
                        }
                    }
                    vec3 background = textureLod(_22286, (_7678 * ((_7704 - vec2(1.0)) / _7704)) + (vec2(0.5) / _7704), 0.0).xyz + _7721;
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
                        vec3 _7767;
                        {
                            vec3 _7772 = vec3(0.0, 0.0, gi.giParams.w);
                            vec2 _7796;
                            {
                                float _7800 = dot(_594, _594);
                                float _7801 = dot(_7772, _594);
                                float _7809 = (4.0 * (_7801 * _7801)) - ((4.0 * _7800) * (dot(_7772, _7772) - 40449600.0));
                                if (_7809 < 0.0)
                                {
                                    _7796 = vec2(-1.0);
                                }
                                else
                                {
                                    float _7813 = sqrt(_7809);
                                    float _7814 = _7801 * (-2.0);
                                    float _7816 = 2.0 * _7800;
                                    _7796 = vec2((_7814 - _7813) / _7816, (_7814 + _7813) / _7816);
                                }
                            }
                            bool _7768;
                            if (_7796.x > 0.0)
                            {
                                _7768 = true;
                            }
                            else
                            {
                                _7768 = _7796.y > 0.0;
                            }
                            if (_7768)
                            {
                                _7767 = vec3(0.0);
                            }
                            else
                            {
                                float _7784 = _594.z;
                                float _7826 = gi.giParams.w * gi.giParams.w;
                                float _7829 = sqrt(max(0.0, _7826 - 40449600.0));
                                vec3 _7791 = textureLod(_22288, vec2((max(0.0, ((-gi.giParams.w) * _7784) + sqrt(max(0.0, (_7826 * ((_7784 * _7784) - 1.0)) + 41216400.0))) - (6420.0 - gi.giParams.w)) / ((-5544.3291015625) + (_7829 + gi.giParams.w)), _7829 * 0.001141981221735477447509765625), 0.0).xyz;
                                _7767 = _7791 * _7791;
                            }
                        }
                        float _7855 = clamp(1.0 - light.stars.y, 0.0, 1.0);
                        bool _7850;
                        if (light.stars.x > 0.0)
                        {
                            _7850 = _7855 > 0.0;
                        }
                        else
                        {
                            _7850 = false;
                        }
                        vec3 _7851;
                        if (_7850)
                        {
                            vec3 _7971 = _847 - (vec3(0.0, 0.62000000476837158203125, 0.785000026226043701171875) * dot(_847, vec3(0.0, 0.62000000476837158203125, 0.785000026226043701171875)));
                            float _7972 = length(_7971);
                            vec3 _7966;
                            if (_7972 > 9.9999997473787516355514526367188e-05)
                            {
                                _7966 = _7971 / vec3(_7972);
                            }
                            else
                            {
                                _7966 = vec3(1.0, 0.0, 0.0);
                            }
                            vec3 _7985 = vec3(dot(_594, _7966), dot(_594, cross(vec3(0.0, 0.62000000476837158203125, 0.785000026226043701171875), _7966)), dot(_594, vec3(0.0, 0.62000000476837158203125, 0.785000026226043701171875)));
                            float _7870 = 0.3499999940395355224609375 + (0.64999997615814208984375 * clamp(1.0 - (_594.z * 2.5), 0.0, 1.0));
                            vec3 _7987;
                            {
                                vec2 _7988;
                                uint _8056;
                                {
                                    vec3 _8062 = abs(_7985);
                                    float _8063 = _8062.x;
                                    float _8064 = _8062.y;
                                    bool _8057;
                                    if (_8063 >= _8064)
                                    {
                                        _8057 = _8063 >= _8062.z;
                                    }
                                    else
                                    {
                                        _8057 = false;
                                    }
                                    uint _8058;
                                    if (_8057)
                                    {
                                        _7988 = _7985.yz / vec2(_8063);
                                        if (_7985.x > 0.0)
                                        {
                                            _8058 = 0u;
                                        }
                                        else
                                        {
                                            _8058 = 1u;
                                        }
                                        _8056 = _8058;
                                    }
                                    else
                                    {
                                        float _8083 = _8062.z;
                                        if (_8064 >= _8083)
                                        {
                                            _7988 = _7985.xz / vec2(_8064);
                                            if (_7985.y > 0.0)
                                            {
                                                _8058 = 2u;
                                            }
                                            else
                                            {
                                                _8058 = 3u;
                                            }
                                            _8056 = _8058;
                                        }
                                        else
                                        {
                                            _7988 = _7985.xy / vec2(_8083);
                                            if (_7985.z > 0.0)
                                            {
                                                _8058 = 4u;
                                            }
                                            else
                                            {
                                                _8058 = 5u;
                                            }
                                            _8056 = _8058;
                                        }
                                    }
                                }
                                vec2 _7998 = floor(((_7988 * 0.5) + vec2(0.5)) * 55.0);
                                uvec3 _8005 = uvec3(uint(_7998.x), uint(_7998.y), (_8056 * 7919u) + 17u);
                                uvec3 _8118 = (_8005 * uvec3(1664525u)) + uvec3(1013904223u);
                                _8118.x = _8118.x + (_8118.y * _8118.z);
                                _8118.y = _8118.y + (_8118.z * _8118.x);
                                _8118.z = _8118.z + (_8118.x * _8118.y);
                                uvec3 _8145 = _8118 ^ (_8118 >> uvec3(16u));
                                _8145.x = _8145.x + (_8145.y * _8145.z);
                                _8145.y = _8145.y + (_8145.z * _8145.x);
                                _8145.z = _8145.z + (_8145.x * _8145.y);
                                vec3 _8111 = vec3(_8145) * 2.3283064365386962890625e-10;
                                if (_8111.z > 0.5)
                                {
                                    _7987 = vec3(0.0);
                                }
                                else
                                {
                                    uvec3 _8177 = ((_8005 + uvec3(101u, 211u, 307u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                    _8177.x = _8177.x + (_8177.y * _8177.z);
                                    _8177.y = _8177.y + (_8177.z * _8177.x);
                                    _8177.z = _8177.z + (_8177.x * _8177.y);
                                    uvec3 _8204 = _8177 ^ (_8177 >> uvec3(16u));
                                    _8204.x = _8204.x + (_8204.y * _8204.z);
                                    _8204.y = _8204.y + (_8204.z * _8204.x);
                                    _8204.z = _8204.z + (_8204.x * _8204.y);
                                    vec3 _8170 = vec3(_8204) * 2.3283064365386962890625e-10;
                                    vec2 _8022 = ((((_7998 + vec2(0.25)) + (_8111.xy * 0.5)) * vec2(0.01818181760609149932861328125)) - vec2(0.5)) * 2.0;
                                    vec3 _8225;
                                    if (_8056 == 0u)
                                    {
                                        _8225 = vec3(1.0, _8022);
                                    }
                                    else
                                    {
                                        if (_8056 == 1u)
                                        {
                                            _8225 = vec3(-1.0, _8022);
                                        }
                                        else
                                        {
                                            if (_8056 == 2u)
                                            {
                                                _8225 = vec3(_8022.x, 1.0, _8022.y);
                                            }
                                            else
                                            {
                                                if (_8056 == 3u)
                                                {
                                                    _8225 = vec3(_8022.x, -1.0, _8022.y);
                                                }
                                                else
                                                {
                                                    if (_8056 == 4u)
                                                    {
                                                        _8225 = vec3(_8022, 1.0);
                                                    }
                                                    else
                                                    {
                                                        _8225 = vec3(_8022, -1.0);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    float _8025 = length(_7985 - normalize(_8225));
                                    float _8027 = max(pixelAngle * 0.60000002384185791015625, 9.9999997473787516355514526367188e-06);
                                    float _8043 = _8170.z;
                                    vec3 _8269;
                                    {
                                        if (_8043 < 0.180000007152557373046875)
                                        {
                                            _8269 = vec3(0.7200000286102294921875, 0.819999992847442626953125, 1.0);
                                        }
                                        else
                                        {
                                            if (_8043 < 0.62000000476837158203125)
                                            {
                                                _8269 = vec3(0.949999988079071044921875, 0.959999978542327880859375, 1.0);
                                            }
                                            else
                                            {
                                                if (_8043 < 0.86000001430511474609375)
                                                {
                                                    _8269 = vec3(1.0, 0.920000016689300537109375, 0.7599999904632568359375);
                                                }
                                                else
                                                {
                                                    _8269 = vec3(1.0, 0.7599999904632568359375, 0.519999980926513671875);
                                                }
                                            }
                                        }
                                    }
                                    _7987 = _8269 * (((0.014999999664723873138427734375 + (0.98500001430511474609375 * pow(_8170.x, 12.0))) * (1.0 + ((_7870 * 0.449999988079071044921875) * sin((light.stars.z * (2.0 + (6.0 * _8170.y))) + (_8043 * 60.0))))) * exp((-(_8025 * _8025)) / ((2.0 * _8027) * _8027)));
                                }
                            }
                            vec3 _8285;
                            {
                                vec2 _8286;
                                uint _8354;
                                {
                                    vec3 _8360 = abs(_7985);
                                    float _8361 = _8360.x;
                                    float _8362 = _8360.y;
                                    bool _8355;
                                    if (_8361 >= _8362)
                                    {
                                        _8355 = _8361 >= _8360.z;
                                    }
                                    else
                                    {
                                        _8355 = false;
                                    }
                                    uint _8356;
                                    if (_8355)
                                    {
                                        _8286 = _7985.yz / vec2(_8361);
                                        if (_7985.x > 0.0)
                                        {
                                            _8356 = 0u;
                                        }
                                        else
                                        {
                                            _8356 = 1u;
                                        }
                                        _8354 = _8356;
                                    }
                                    else
                                    {
                                        float _8381 = _8360.z;
                                        if (_8362 >= _8381)
                                        {
                                            _8286 = _7985.xz / vec2(_8362);
                                            if (_7985.y > 0.0)
                                            {
                                                _8356 = 2u;
                                            }
                                            else
                                            {
                                                _8356 = 3u;
                                            }
                                            _8354 = _8356;
                                        }
                                        else
                                        {
                                            _8286 = _7985.xy / vec2(_8381);
                                            if (_7985.z > 0.0)
                                            {
                                                _8356 = 4u;
                                            }
                                            else
                                            {
                                                _8356 = 5u;
                                            }
                                            _8354 = _8356;
                                        }
                                    }
                                }
                                vec2 _8296 = floor(((_8286 * 0.5) + vec2(0.5)) * 150.0);
                                uvec3 _8303 = uvec3(uint(_8296.x), uint(_8296.y), (_8354 * 7919u) + 131u);
                                uvec3 _8416 = (_8303 * uvec3(1664525u)) + uvec3(1013904223u);
                                _8416.x = _8416.x + (_8416.y * _8416.z);
                                _8416.y = _8416.y + (_8416.z * _8416.x);
                                _8416.z = _8416.z + (_8416.x * _8416.y);
                                uvec3 _8443 = _8416 ^ (_8416 >> uvec3(16u));
                                _8443.x = _8443.x + (_8443.y * _8443.z);
                                _8443.y = _8443.y + (_8443.z * _8443.x);
                                _8443.z = _8443.z + (_8443.x * _8443.y);
                                vec3 _8409 = vec3(_8443) * 2.3283064365386962890625e-10;
                                if (_8409.z > 0.300000011920928955078125)
                                {
                                    _8285 = vec3(0.0);
                                }
                                else
                                {
                                    uvec3 _8475 = ((_8303 + uvec3(101u, 211u, 307u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                    _8475.x = _8475.x + (_8475.y * _8475.z);
                                    _8475.y = _8475.y + (_8475.z * _8475.x);
                                    _8475.z = _8475.z + (_8475.x * _8475.y);
                                    uvec3 _8502 = _8475 ^ (_8475 >> uvec3(16u));
                                    _8502.x = _8502.x + (_8502.y * _8502.z);
                                    _8502.y = _8502.y + (_8502.z * _8502.x);
                                    _8502.z = _8502.z + (_8502.x * _8502.y);
                                    vec3 _8468 = vec3(_8502) * 2.3283064365386962890625e-10;
                                    vec2 _8320 = ((((_8296 + vec2(0.25)) + (_8409.xy * 0.5)) * vec2(0.006666666828095912933349609375)) - vec2(0.5)) * 2.0;
                                    vec3 _8523;
                                    if (_8354 == 0u)
                                    {
                                        _8523 = vec3(1.0, _8320);
                                    }
                                    else
                                    {
                                        if (_8354 == 1u)
                                        {
                                            _8523 = vec3(-1.0, _8320);
                                        }
                                        else
                                        {
                                            if (_8354 == 2u)
                                            {
                                                _8523 = vec3(_8320.x, 1.0, _8320.y);
                                            }
                                            else
                                            {
                                                if (_8354 == 3u)
                                                {
                                                    _8523 = vec3(_8320.x, -1.0, _8320.y);
                                                }
                                                else
                                                {
                                                    if (_8354 == 4u)
                                                    {
                                                        _8523 = vec3(_8320, 1.0);
                                                    }
                                                    else
                                                    {
                                                        _8523 = vec3(_8320, -1.0);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    float _8323 = length(_7985 - normalize(_8523));
                                    float _8325 = max(pixelAngle * 0.60000002384185791015625, 9.9999997473787516355514526367188e-06);
                                    float _8341 = _8468.z;
                                    vec3 _8567;
                                    {
                                        if (_8341 < 0.180000007152557373046875)
                                        {
                                            _8567 = vec3(0.7200000286102294921875, 0.819999992847442626953125, 1.0);
                                        }
                                        else
                                        {
                                            if (_8341 < 0.62000000476837158203125)
                                            {
                                                _8567 = vec3(0.949999988079071044921875, 0.959999978542327880859375, 1.0);
                                            }
                                            else
                                            {
                                                if (_8341 < 0.86000001430511474609375)
                                                {
                                                    _8567 = vec3(1.0, 0.920000016689300537109375, 0.7599999904632568359375);
                                                }
                                                else
                                                {
                                                    _8567 = vec3(1.0, 0.7599999904632568359375, 0.519999980926513671875);
                                                }
                                            }
                                        }
                                    }
                                    _8285 = _8567 * (((0.014999999664723873138427734375 + (0.98500001430511474609375 * pow(_8468.x, 12.0))) * (1.0 + ((_7870 * 0.449999988079071044921875) * sin((light.stars.z * (2.0 + (6.0 * _8468.y))) + (_8341 * 60.0))))) * exp((-(_8323 * _8323)) / ((2.0 * _8325) * _8325)));
                                }
                            }
                            float _7876 = dot(_7985, normalize(vec3(0.4600000083446502685546875, -0.519999980926513671875, 0.7200000286102294921875)));
                            vec3 _7881 = _7985 * 9.0;
                            vec3 _8584 = floor(_7881);
                            vec3 _8585 = _7881 - _8584;
                            vec3 _8590 = (_8585 * _8585) * (vec3(3.0) - (_8585 * 2.0));
                            uvec3 _8593 = uvec3(ivec3(_8584) + ivec3(4096));
                            uvec3 _8638 = (_8593 * uvec3(1664525u)) + uvec3(1013904223u);
                            _8638.x = _8638.x + (_8638.y * _8638.z);
                            _8638.y = _8638.y + (_8638.z * _8638.x);
                            _8638.z = _8638.z + (_8638.x * _8638.y);
                            uvec3 _8665 = _8638 ^ (_8638 >> uvec3(16u));
                            uvec3 _21692;
                            _21692.x = _8665.x + (_8665.y * _8665.z);
                            uvec3 _21695 = _21692;
                            _21695.y = _21692.y + (_21692.z * _21692.x);
                            uvec3 _21698 = _21692;
                            _21698.z = _21692.z + (_21692.x * _21692.y);
                            uvec3 _8697 = ((_8593 + uvec3(1u, 0u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8697.x = _8697.x + (_8697.y * _8697.z);
                            _8697.y = _8697.y + (_8697.z * _8697.x);
                            _8697.z = _8697.z + (_8697.x * _8697.y);
                            uvec3 _8724 = _8697 ^ (_8697 >> uvec3(16u));
                            uvec3 _21710;
                            _21710.x = _8724.x + (_8724.y * _8724.z);
                            uvec3 _21713 = _21710;
                            _21713.y = _21710.y + (_21710.z * _21710.x);
                            uvec3 _21716 = _21710;
                            _21716.z = _21710.z + (_21710.x * _21710.y);
                            uvec3 _8756 = ((_8593 + uvec3(0u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8756.x = _8756.x + (_8756.y * _8756.z);
                            _8756.y = _8756.y + (_8756.z * _8756.x);
                            _8756.z = _8756.z + (_8756.x * _8756.y);
                            uvec3 _8783 = _8756 ^ (_8756 >> uvec3(16u));
                            uvec3 _21728;
                            _21728.x = _8783.x + (_8783.y * _8783.z);
                            uvec3 _21731 = _21728;
                            _21731.y = _21728.y + (_21728.z * _21728.x);
                            uvec3 _21734 = _21728;
                            _21734.z = _21728.z + (_21728.x * _21728.y);
                            uvec3 _8815 = ((_8593 + uvec3(1u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8815.x = _8815.x + (_8815.y * _8815.z);
                            _8815.y = _8815.y + (_8815.z * _8815.x);
                            _8815.z = _8815.z + (_8815.x * _8815.y);
                            uvec3 _8842 = _8815 ^ (_8815 >> uvec3(16u));
                            uvec3 _21746;
                            _21746.x = _8842.x + (_8842.y * _8842.z);
                            uvec3 _21749 = _21746;
                            _21749.y = _21746.y + (_21746.z * _21746.x);
                            uvec3 _21752 = _21746;
                            _21752.z = _21746.z + (_21746.x * _21746.y);
                            uvec3 _8874 = ((_8593 + uvec3(0u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8874.x = _8874.x + (_8874.y * _8874.z);
                            _8874.y = _8874.y + (_8874.z * _8874.x);
                            _8874.z = _8874.z + (_8874.x * _8874.y);
                            uvec3 _8901 = _8874 ^ (_8874 >> uvec3(16u));
                            uvec3 _21764;
                            _21764.x = _8901.x + (_8901.y * _8901.z);
                            uvec3 _21767 = _21764;
                            _21767.y = _21764.y + (_21764.z * _21764.x);
                            uvec3 _21770 = _21764;
                            _21770.z = _21764.z + (_21764.x * _21764.y);
                            uvec3 _8933 = ((_8593 + uvec3(1u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8933.x = _8933.x + (_8933.y * _8933.z);
                            _8933.y = _8933.y + (_8933.z * _8933.x);
                            _8933.z = _8933.z + (_8933.x * _8933.y);
                            uvec3 _8960 = _8933 ^ (_8933 >> uvec3(16u));
                            uvec3 _21782;
                            _21782.x = _8960.x + (_8960.y * _8960.z);
                            uvec3 _21785 = _21782;
                            _21785.y = _21782.y + (_21782.z * _21782.x);
                            uvec3 _21788 = _21782;
                            _21788.z = _21782.z + (_21782.x * _21782.y);
                            uvec3 _8992 = ((_8593 + uvec3(0u, 1u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _8992.x = _8992.x + (_8992.y * _8992.z);
                            _8992.y = _8992.y + (_8992.z * _8992.x);
                            _8992.z = _8992.z + (_8992.x * _8992.y);
                            uvec3 _9019 = _8992 ^ (_8992 >> uvec3(16u));
                            uvec3 _21800;
                            _21800.x = _9019.x + (_9019.y * _9019.z);
                            uvec3 _21803 = _21800;
                            _21803.y = _21800.y + (_21800.z * _21800.x);
                            uvec3 _21806 = _21800;
                            _21806.z = _21800.z + (_21800.x * _21800.y);
                            uvec3 _9051 = ((_8593 + uvec3(1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9051.x = _9051.x + (_9051.y * _9051.z);
                            _9051.y = _9051.y + (_9051.z * _9051.x);
                            _9051.z = _9051.z + (_9051.x * _9051.y);
                            uvec3 _9078 = _9051 ^ (_9051 >> uvec3(16u));
                            uvec3 _21818;
                            _21818.x = _9078.x + (_9078.y * _9078.z);
                            uvec3 _21821 = _21818;
                            _21821.y = _21818.y + (_21818.z * _21818.x);
                            uvec3 _21824 = _21818;
                            _21824.z = _21818.z + (_21818.x * _21818.y);
                            float _8617 = _8590.x;
                            float _8622 = _8590.y;
                            vec3 _7884 = _7985 * 23.0;
                            vec3 _9101 = floor(_7884);
                            vec3 _9102 = _7884 - _9101;
                            vec3 _9107 = (_9102 * _9102) * (vec3(3.0) - (_9102 * 2.0));
                            uvec3 _9110 = uvec3(ivec3(_9101) + ivec3(4096));
                            uvec3 _9155 = (_9110 * uvec3(1664525u)) + uvec3(1013904223u);
                            _9155.x = _9155.x + (_9155.y * _9155.z);
                            _9155.y = _9155.y + (_9155.z * _9155.x);
                            _9155.z = _9155.z + (_9155.x * _9155.y);
                            uvec3 _9182 = _9155 ^ (_9155 >> uvec3(16u));
                            uvec3 _21836;
                            _21836.x = _9182.x + (_9182.y * _9182.z);
                            uvec3 _21839 = _21836;
                            _21839.y = _21836.y + (_21836.z * _21836.x);
                            uvec3 _21842 = _21836;
                            _21842.z = _21836.z + (_21836.x * _21836.y);
                            uvec3 _9214 = ((_9110 + uvec3(1u, 0u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9214.x = _9214.x + (_9214.y * _9214.z);
                            _9214.y = _9214.y + (_9214.z * _9214.x);
                            _9214.z = _9214.z + (_9214.x * _9214.y);
                            uvec3 _9241 = _9214 ^ (_9214 >> uvec3(16u));
                            uvec3 _21854;
                            _21854.x = _9241.x + (_9241.y * _9241.z);
                            uvec3 _21857 = _21854;
                            _21857.y = _21854.y + (_21854.z * _21854.x);
                            uvec3 _21860 = _21854;
                            _21860.z = _21854.z + (_21854.x * _21854.y);
                            uvec3 _9273 = ((_9110 + uvec3(0u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9273.x = _9273.x + (_9273.y * _9273.z);
                            _9273.y = _9273.y + (_9273.z * _9273.x);
                            _9273.z = _9273.z + (_9273.x * _9273.y);
                            uvec3 _9300 = _9273 ^ (_9273 >> uvec3(16u));
                            uvec3 _21872;
                            _21872.x = _9300.x + (_9300.y * _9300.z);
                            uvec3 _21875 = _21872;
                            _21875.y = _21872.y + (_21872.z * _21872.x);
                            uvec3 _21878 = _21872;
                            _21878.z = _21872.z + (_21872.x * _21872.y);
                            uvec3 _9332 = ((_9110 + uvec3(1u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9332.x = _9332.x + (_9332.y * _9332.z);
                            _9332.y = _9332.y + (_9332.z * _9332.x);
                            _9332.z = _9332.z + (_9332.x * _9332.y);
                            uvec3 _9359 = _9332 ^ (_9332 >> uvec3(16u));
                            uvec3 _21890;
                            _21890.x = _9359.x + (_9359.y * _9359.z);
                            uvec3 _21893 = _21890;
                            _21893.y = _21890.y + (_21890.z * _21890.x);
                            uvec3 _21896 = _21890;
                            _21896.z = _21890.z + (_21890.x * _21890.y);
                            uvec3 _9391 = ((_9110 + uvec3(0u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9391.x = _9391.x + (_9391.y * _9391.z);
                            _9391.y = _9391.y + (_9391.z * _9391.x);
                            _9391.z = _9391.z + (_9391.x * _9391.y);
                            uvec3 _9418 = _9391 ^ (_9391 >> uvec3(16u));
                            uvec3 _21908;
                            _21908.x = _9418.x + (_9418.y * _9418.z);
                            uvec3 _21911 = _21908;
                            _21911.y = _21908.y + (_21908.z * _21908.x);
                            uvec3 _21914 = _21908;
                            _21914.z = _21908.z + (_21908.x * _21908.y);
                            uvec3 _9450 = ((_9110 + uvec3(1u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9450.x = _9450.x + (_9450.y * _9450.z);
                            _9450.y = _9450.y + (_9450.z * _9450.x);
                            _9450.z = _9450.z + (_9450.x * _9450.y);
                            uvec3 _9477 = _9450 ^ (_9450 >> uvec3(16u));
                            uvec3 _21926;
                            _21926.x = _9477.x + (_9477.y * _9477.z);
                            uvec3 _21929 = _21926;
                            _21929.y = _21926.y + (_21926.z * _21926.x);
                            uvec3 _21932 = _21926;
                            _21932.z = _21926.z + (_21926.x * _21926.y);
                            uvec3 _9509 = ((_9110 + uvec3(0u, 1u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9509.x = _9509.x + (_9509.y * _9509.z);
                            _9509.y = _9509.y + (_9509.z * _9509.x);
                            _9509.z = _9509.z + (_9509.x * _9509.y);
                            uvec3 _9536 = _9509 ^ (_9509 >> uvec3(16u));
                            uvec3 _21944;
                            _21944.x = _9536.x + (_9536.y * _9536.z);
                            uvec3 _21947 = _21944;
                            _21947.y = _21944.y + (_21944.z * _21944.x);
                            uvec3 _21950 = _21944;
                            _21950.z = _21944.z + (_21944.x * _21944.y);
                            uvec3 _9568 = ((_9110 + uvec3(1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9568.x = _9568.x + (_9568.y * _9568.z);
                            _9568.y = _9568.y + (_9568.z * _9568.x);
                            _9568.z = _9568.z + (_9568.x * _9568.y);
                            uvec3 _9595 = _9568 ^ (_9568 >> uvec3(16u));
                            uvec3 _21962;
                            _21962.x = _9595.x + (_9595.y * _9595.z);
                            uvec3 _21965 = _21962;
                            _21965.y = _21962.y + (_21962.z * _21962.x);
                            uvec3 _21968 = _21962;
                            _21968.z = _21962.z + (_21962.x * _21962.y);
                            float _9134 = _9107.x;
                            float _9139 = _9107.y;
                            vec3 _7889 = (_7985 * 14.0) + vec3(3.099999904632568359375, 7.69999980926513671875, 1.2999999523162841796875);
                            vec3 _9618 = floor(_7889);
                            vec3 _9619 = _7889 - _9618;
                            vec3 _9624 = (_9619 * _9619) * (vec3(3.0) - (_9619 * 2.0));
                            uvec3 _9627 = uvec3(ivec3(_9618) + ivec3(4096));
                            uvec3 _9672 = (_9627 * uvec3(1664525u)) + uvec3(1013904223u);
                            _9672.x = _9672.x + (_9672.y * _9672.z);
                            _9672.y = _9672.y + (_9672.z * _9672.x);
                            _9672.z = _9672.z + (_9672.x * _9672.y);
                            uvec3 _9699 = _9672 ^ (_9672 >> uvec3(16u));
                            uvec3 _21980;
                            _21980.x = _9699.x + (_9699.y * _9699.z);
                            uvec3 _21983 = _21980;
                            _21983.y = _21980.y + (_21980.z * _21980.x);
                            uvec3 _21986 = _21980;
                            _21986.z = _21980.z + (_21980.x * _21980.y);
                            uvec3 _9731 = ((_9627 + uvec3(1u, 0u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9731.x = _9731.x + (_9731.y * _9731.z);
                            _9731.y = _9731.y + (_9731.z * _9731.x);
                            _9731.z = _9731.z + (_9731.x * _9731.y);
                            uvec3 _9758 = _9731 ^ (_9731 >> uvec3(16u));
                            uvec3 _21998;
                            _21998.x = _9758.x + (_9758.y * _9758.z);
                            uvec3 _22001 = _21998;
                            _22001.y = _21998.y + (_21998.z * _21998.x);
                            uvec3 _22004 = _21998;
                            _22004.z = _21998.z + (_21998.x * _21998.y);
                            uvec3 _9790 = ((_9627 + uvec3(0u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9790.x = _9790.x + (_9790.y * _9790.z);
                            _9790.y = _9790.y + (_9790.z * _9790.x);
                            _9790.z = _9790.z + (_9790.x * _9790.y);
                            uvec3 _9817 = _9790 ^ (_9790 >> uvec3(16u));
                            uvec3 _22016;
                            _22016.x = _9817.x + (_9817.y * _9817.z);
                            uvec3 _22019 = _22016;
                            _22019.y = _22016.y + (_22016.z * _22016.x);
                            uvec3 _22022 = _22016;
                            _22022.z = _22016.z + (_22016.x * _22016.y);
                            uvec3 _9849 = ((_9627 + uvec3(1u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9849.x = _9849.x + (_9849.y * _9849.z);
                            _9849.y = _9849.y + (_9849.z * _9849.x);
                            _9849.z = _9849.z + (_9849.x * _9849.y);
                            uvec3 _9876 = _9849 ^ (_9849 >> uvec3(16u));
                            uvec3 _22034;
                            _22034.x = _9876.x + (_9876.y * _9876.z);
                            uvec3 _22037 = _22034;
                            _22037.y = _22034.y + (_22034.z * _22034.x);
                            uvec3 _22040 = _22034;
                            _22040.z = _22034.z + (_22034.x * _22034.y);
                            uvec3 _9908 = ((_9627 + uvec3(0u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9908.x = _9908.x + (_9908.y * _9908.z);
                            _9908.y = _9908.y + (_9908.z * _9908.x);
                            _9908.z = _9908.z + (_9908.x * _9908.y);
                            uvec3 _9935 = _9908 ^ (_9908 >> uvec3(16u));
                            uvec3 _22052;
                            _22052.x = _9935.x + (_9935.y * _9935.z);
                            uvec3 _22055 = _22052;
                            _22055.y = _22052.y + (_22052.z * _22052.x);
                            uvec3 _22058 = _22052;
                            _22058.z = _22052.z + (_22052.x * _22052.y);
                            uvec3 _9967 = ((_9627 + uvec3(1u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _9967.x = _9967.x + (_9967.y * _9967.z);
                            _9967.y = _9967.y + (_9967.z * _9967.x);
                            _9967.z = _9967.z + (_9967.x * _9967.y);
                            uvec3 _9994 = _9967 ^ (_9967 >> uvec3(16u));
                            uvec3 _22070;
                            _22070.x = _9994.x + (_9994.y * _9994.z);
                            uvec3 _22073 = _22070;
                            _22073.y = _22070.y + (_22070.z * _22070.x);
                            uvec3 _22076 = _22070;
                            _22076.z = _22070.z + (_22070.x * _22070.y);
                            uvec3 _10026 = ((_9627 + uvec3(0u, 1u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _10026.x = _10026.x + (_10026.y * _10026.z);
                            _10026.y = _10026.y + (_10026.z * _10026.x);
                            _10026.z = _10026.z + (_10026.x * _10026.y);
                            uvec3 _10053 = _10026 ^ (_10026 >> uvec3(16u));
                            uvec3 _22088;
                            _22088.x = _10053.x + (_10053.y * _10053.z);
                            uvec3 _22091 = _22088;
                            _22091.y = _22088.y + (_22088.z * _22088.x);
                            uvec3 _22094 = _22088;
                            _22094.z = _22088.z + (_22088.x * _22088.y);
                            uvec3 _10085 = ((_9627 + uvec3(1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                            _10085.x = _10085.x + (_10085.y * _10085.z);
                            _10085.y = _10085.y + (_10085.z * _10085.x);
                            _10085.z = _10085.z + (_10085.x * _10085.y);
                            uvec3 _10112 = _10085 ^ (_10085 >> uvec3(16u));
                            uvec3 _22106;
                            _22106.x = _10112.x + (_10112.y * _10112.z);
                            uvec3 _22109 = _22106;
                            _22109.y = _22106.y + (_22106.z * _22106.x);
                            uvec3 _22112 = _22106;
                            _22112.z = _22106.z + (_22106.x * _22106.y);
                            float _9651 = _9624.x;
                            float _9656 = _9624.y;
                            float _7892 = ((0.550000011920928955078125 * mix(mix(mix((vec3(_21692) * 2.3283064365386962890625e-10).x, (vec3(_21710) * 2.3283064365386962890625e-10).x, _8617), mix((vec3(_21728) * 2.3283064365386962890625e-10).x, (vec3(_21746) * 2.3283064365386962890625e-10).x, _8617), _8622), mix(mix((vec3(_21764) * 2.3283064365386962890625e-10).x, (vec3(_21782) * 2.3283064365386962890625e-10).x, _8617), mix((vec3(_21800) * 2.3283064365386962890625e-10).x, (vec3(_21818) * 2.3283064365386962890625e-10).x, _8617), _8622), _8590.z)) + (0.449999988079071044921875 * mix(mix(mix((vec3(_21836) * 2.3283064365386962890625e-10).x, (vec3(_21854) * 2.3283064365386962890625e-10).x, _9134), mix((vec3(_21872) * 2.3283064365386962890625e-10).x, (vec3(_21890) * 2.3283064365386962890625e-10).x, _9134), _9139), mix(mix((vec3(_21908) * 2.3283064365386962890625e-10).x, (vec3(_21926) * 2.3283064365386962890625e-10).x, _9134), mix((vec3(_21944) * 2.3283064365386962890625e-10).x, (vec3(_21962) * 2.3283064365386962890625e-10).x, _9134), _9139), _9107.z))) * 1.2999999523162841796875;
                            vec3 _7904 = (((_7987 + (_8285 * 0.119999997317790985107421875)) + (vec3(0.85000002384185791015625, 0.89999997615814208984375, 1.0) * (((exp((_7876 * _7876) * (-41.322315216064453125)) * clamp(_7892 - 0.25, 0.0, 1.0)) * (1.0 - (0.60000002384185791015625 * smoothstep(0.3499999940395355224609375, 0.75, mix(mix(mix((vec3(_21980) * 2.3283064365386962890625e-10).x, (vec3(_21998) * 2.3283064365386962890625e-10).x, _9651), mix((vec3(_22016) * 2.3283064365386962890625e-10).x, (vec3(_22034) * 2.3283064365386962890625e-10).x, _9651), _9656), mix(mix((vec3(_22052) * 2.3283064365386962890625e-10).x, (vec3(_22070) * 2.3283064365386962890625e-10).x, _9651), mix((vec3(_22088) * 2.3283064365386962890625e-10).x, (vec3(_22106) * 2.3283064365386962890625e-10).x, _9651), _9656), _9624.z))))) * 0.01200000010430812835693359375))) * light.stars.x) * (_7855 * _7855);
                            _7851 = _7904;
                        }
                        else
                        {
                            _7851 = vec3(0.0);
                        }
                        if (light.moon.w > 0.0)
                        {
                            float _7908 = dot(_594, _847);
                            float _7912 = sqrt(max(2.0 - (2.0 * _7908), 0.0));
                            float _7913 = max(pixelAngle, 0.0005249999812804162502288818359375);
                            float _7917 = 1.0 - smoothstep(0.010499999858438968658447265625 - _7913, 0.010499999858438968658447265625 + _7913, _7912);
                            if (_7917 > 0.0)
                            {
                                float _7921 = clamp(_7912 * 95.23809814453125, 0.0, 1.0);
                                vec3 _7932 = (((_594 - _847) * vec3(95.23809814453125)) * 1.60000002384185791015625) + vec3(11.0, 5.0, 2.0);
                                vec3 _10135 = floor(_7932);
                                vec3 _10136 = _7932 - _10135;
                                vec3 _10141 = (_10136 * _10136) * (vec3(3.0) - (_10136 * 2.0));
                                uvec3 _10144 = uvec3(ivec3(_10135) + ivec3(4096));
                                uvec3 _10189 = (_10144 * uvec3(1664525u)) + uvec3(1013904223u);
                                _10189.x = _10189.x + (_10189.y * _10189.z);
                                _10189.y = _10189.y + (_10189.z * _10189.x);
                                _10189.z = _10189.z + (_10189.x * _10189.y);
                                uvec3 _10216 = _10189 ^ (_10189 >> uvec3(16u));
                                uvec3 _22124;
                                _22124.x = _10216.x + (_10216.y * _10216.z);
                                uvec3 _22127 = _22124;
                                _22127.y = _22124.y + (_22124.z * _22124.x);
                                uvec3 _22130 = _22124;
                                _22130.z = _22124.z + (_22124.x * _22124.y);
                                uvec3 _10248 = ((_10144 + uvec3(1u, 0u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10248.x = _10248.x + (_10248.y * _10248.z);
                                _10248.y = _10248.y + (_10248.z * _10248.x);
                                _10248.z = _10248.z + (_10248.x * _10248.y);
                                uvec3 _10275 = _10248 ^ (_10248 >> uvec3(16u));
                                uvec3 _22142;
                                _22142.x = _10275.x + (_10275.y * _10275.z);
                                uvec3 _22145 = _22142;
                                _22145.y = _22142.y + (_22142.z * _22142.x);
                                uvec3 _22148 = _22142;
                                _22148.z = _22142.z + (_22142.x * _22142.y);
                                uvec3 _10307 = ((_10144 + uvec3(0u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10307.x = _10307.x + (_10307.y * _10307.z);
                                _10307.y = _10307.y + (_10307.z * _10307.x);
                                _10307.z = _10307.z + (_10307.x * _10307.y);
                                uvec3 _10334 = _10307 ^ (_10307 >> uvec3(16u));
                                uvec3 _22160;
                                _22160.x = _10334.x + (_10334.y * _10334.z);
                                uvec3 _22163 = _22160;
                                _22163.y = _22160.y + (_22160.z * _22160.x);
                                uvec3 _22166 = _22160;
                                _22166.z = _22160.z + (_22160.x * _22160.y);
                                uvec3 _10366 = ((_10144 + uvec3(1u, 1u, 0u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10366.x = _10366.x + (_10366.y * _10366.z);
                                _10366.y = _10366.y + (_10366.z * _10366.x);
                                _10366.z = _10366.z + (_10366.x * _10366.y);
                                uvec3 _10393 = _10366 ^ (_10366 >> uvec3(16u));
                                uvec3 _22178;
                                _22178.x = _10393.x + (_10393.y * _10393.z);
                                uvec3 _22181 = _22178;
                                _22181.y = _22178.y + (_22178.z * _22178.x);
                                uvec3 _22184 = _22178;
                                _22184.z = _22178.z + (_22178.x * _22178.y);
                                uvec3 _10425 = ((_10144 + uvec3(0u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10425.x = _10425.x + (_10425.y * _10425.z);
                                _10425.y = _10425.y + (_10425.z * _10425.x);
                                _10425.z = _10425.z + (_10425.x * _10425.y);
                                uvec3 _10452 = _10425 ^ (_10425 >> uvec3(16u));
                                uvec3 _22196;
                                _22196.x = _10452.x + (_10452.y * _10452.z);
                                uvec3 _22199 = _22196;
                                _22199.y = _22196.y + (_22196.z * _22196.x);
                                uvec3 _22202 = _22196;
                                _22202.z = _22196.z + (_22196.x * _22196.y);
                                uvec3 _10484 = ((_10144 + uvec3(1u, 0u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10484.x = _10484.x + (_10484.y * _10484.z);
                                _10484.y = _10484.y + (_10484.z * _10484.x);
                                _10484.z = _10484.z + (_10484.x * _10484.y);
                                uvec3 _10511 = _10484 ^ (_10484 >> uvec3(16u));
                                uvec3 _22214;
                                _22214.x = _10511.x + (_10511.y * _10511.z);
                                uvec3 _22217 = _22214;
                                _22217.y = _22214.y + (_22214.z * _22214.x);
                                uvec3 _22220 = _22214;
                                _22220.z = _22214.z + (_22214.x * _22214.y);
                                uvec3 _10543 = ((_10144 + uvec3(0u, 1u, 1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10543.x = _10543.x + (_10543.y * _10543.z);
                                _10543.y = _10543.y + (_10543.z * _10543.x);
                                _10543.z = _10543.z + (_10543.x * _10543.y);
                                uvec3 _10570 = _10543 ^ (_10543 >> uvec3(16u));
                                uvec3 _22232;
                                _22232.x = _10570.x + (_10570.y * _10570.z);
                                uvec3 _22235 = _22232;
                                _22235.y = _22232.y + (_22232.z * _22232.x);
                                uvec3 _22238 = _22232;
                                _22238.z = _22232.z + (_22232.x * _22232.y);
                                uvec3 _10602 = ((_10144 + uvec3(1u)) * uvec3(1664525u)) + uvec3(1013904223u);
                                _10602.x = _10602.x + (_10602.y * _10602.z);
                                _10602.y = _10602.y + (_10602.z * _10602.x);
                                _10602.z = _10602.z + (_10602.x * _10602.y);
                                uvec3 _10629 = _10602 ^ (_10602 >> uvec3(16u));
                                uvec3 _22250;
                                _22250.x = _10629.x + (_10629.y * _10629.z);
                                uvec3 _22253 = _22250;
                                _22253.y = _22250.y + (_22250.z * _22250.x);
                                uvec3 _22256 = _22250;
                                _22256.z = _22250.z + (_22250.x * _22250.y);
                                float _10168 = _10141.x;
                                float _10173 = _10141.y;
                                vec3 _7944 = vec3(1.0, 0.980000019073486328125, 0.939999997615814208984375) * ((((light.moon.w * _7917) * (0.62000000476837158203125 + (0.37999999523162841796875 * sqrt(max(1.0 - (_7921 * _7921), 0.0))))) * (1.0 - (0.2800000011920928955078125 * smoothstep(0.449999988079071044921875, 0.800000011920928955078125, mix(mix(mix((vec3(_22124) * 2.3283064365386962890625e-10).x, (vec3(_22142) * 2.3283064365386962890625e-10).x, _10168), mix((vec3(_22160) * 2.3283064365386962890625e-10).x, (vec3(_22178) * 2.3283064365386962890625e-10).x, _10168), _10173), mix(mix((vec3(_22196) * 2.3283064365386962890625e-10).x, (vec3(_22214) * 2.3283064365386962890625e-10).x, _10168), mix((vec3(_22232) * 2.3283064365386962890625e-10).x, (vec3(_22250) * 2.3283064365386962890625e-10).x, _10168), _10173), _10141.z))))) * clamp(1.0 - (light.stars.y * 1.5), 0.0, 1.0));
                                _7851 += _7944;
                            }
                            float _7948 = clamp(_7908, 0.0, 1.0);
                            _7851 += ((vec3(0.819999992847442626953125, 0.87999999523162841796875, 1.0) * light.moon.w) * ((((pow(_7948, 6000.0) * 0.006000000052154064178466796875) * _7855) + (pow(_7948, 180.0) * 0.0003000000142492353916168212890625)) + ((pow(_7948, 18.0) * 0.000600000028498470783233642578125) * light.stars.y)));
                        }
                        lampLight = background + (_7851 * _7767);
                    }
                    else
                    {
                        lampLight = background;
                    }
                    vec3 _10651;
                    {
                        if (gi.fog.z <= 0.0)
                        {
                            _10651 = lampLight;
                        }
                        else
                        {
                            vec4 _10681 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((gi.unproject.w * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                            _10651 = (lampLight * _10681.w) + _10681.xyz;
                        }
                    }
                    entryPointParam_fragmentMain = vec4(mix(_10651, sunLight, vec3(_462)), 1.0);
                }
            }
        }
        else
        {
            vec4 _90;
            if ((int((_7550.w * 255.0) + 0.5) & 15) == 0)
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
                    float _10701 = (_7550.y * 255.0) - 128.0;
                    float _10696;
                    if (_10701 > 0.5)
                    {
                        _10696 = _10701 * 0.0625;
                    }
                    else
                    {
                        _10696 = 1.0;
                    }
                    vec3 _1651 = albedo * _10696;
                    float _10723 = ((2.0 * gi.unproject.z) * gi.unproject.w) / ((gi.unproject.w + gi.unproject.z) - ((1.0 - (2.0 * depth)) * (gi.unproject.w - gi.unproject.z)));
                    vec2 _10726 = (input_uv * 2.0) - vec2(1.0);
                    vec3 _10740;
                    {
                        if (gi.fog.z <= 0.0)
                        {
                            _10740 = _1651;
                        }
                        else
                        {
                            vec4 _10770 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((vec3(_22264, _22264, _10723).z * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                            _10740 = (_1651 * _10770.w) + _10770.xyz;
                        }
                    }
                    entryPointParam_fragmentMain = vec4(_10740, 1.0);
                }
            }
            else
            {
                vec3 normal = normalize((texelFetch(_22291, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0).xyz * 2.0) - vec3(1.0));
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
                            float _10809 = ((2.0 * gi.unproject.z) * gi.unproject.w) / ((gi.unproject.w + gi.unproject.z) - ((1.0 - (2.0 * depth)) * (gi.unproject.w - gi.unproject.z)));
                            vec2 _10812 = (input_uv * 2.0) - vec2(1.0);
                            float _1749 = pow(clamp(vec3(_22264, _22264, _10809).z * 0.0024999999441206455230712890625, 0.0, 1.0), 0.4544999897480010986328125);
                            entryPointParam_fragmentMain = vec4(_1749, _1749, _1749, 1.0);
                        }
                        else
                        {
                            if (debugView == 4)
                            {
                                entryPointParam_fragmentMain = vec4(_7550.zxw, 1.0);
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
                                        entryPointParam_fragmentMain = vec4(textureLod(_22293, input_uv, 0.0).xxx, 1.0);
                                    }
                                    else
                                    {
                                        if (debugView == 8)
                                        {
                                            entryPointParam_fragmentMain = vec4(textureLod(_22295, input_uv, 0.0).xyz * gi.giParams.x, 1.0);
                                        }
                                        else
                                        {
                                            if (debugView == 18)
                                            {
                                                entryPointParam_fragmentMain = vec4(_7550.zzz, 1.0);
                                            }
                                            else
                                            {
                                                if (debugView == 19)
                                                {
                                                    entryPointParam_fragmentMain = vec4(_7550.xxx, 1.0);
                                                }
                                                else
                                                {
                                                    if (debugView == 20)
                                                    {
                                                        entryPointParam_fragmentMain = vec4(_7541.www, 1.0);
                                                    }
                                                    else
                                                    {
                                                        if (debugView == 11)
                                                        {
                                                            albedo = vec3(0.180000007152557373046875);
                                                        }
                                                        if (debugView == 28)
                                                        {
                                                            float _10826;
                                                            {
                                                                if (gi.flashlight.control.x <= 0.5)
                                                                {
                                                                    _10826 = 1.0;
                                                                }
                                                                else
                                                                {
                                                                    _10826 = clamp(texelFetch(_22298, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0).x, 0.0, 1.0);
                                                                }
                                                            }
                                                            entryPointParam_fragmentMain = vec4(_10826, _10826, _10826, 1.0);
                                                        }
                                                        else
                                                        {
                                                            float _10863 = ((2.0 * gi.unproject.z) * gi.unproject.w) / ((gi.unproject.w + gi.unproject.z) - ((1.0 - (2.0 * depth)) * (gi.unproject.w - gi.unproject.z)));
                                                            vec2 _10866 = (input_uv * 2.0) - vec2(1.0);
                                                            vec3 _10878 = vec3((_10866.x * _10863) / gi.unproject.x, ((-_10866.y) * _10863) / gi.unproject.y, _10863);
                                                            vec3 _1864 = normalize((vec4(light.sunDirectionModel.xyz, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz);
                                                            float _21498 = 0.0;
                                                            float _21499 = 1.0;
                                                            vec4 _1873 = vec4(_10878, 1.0);
                                                            vec4 _1874 = _1873 * spvWorkaroundRowMajor(gi.viewToWorld);
                                                            vec3 snowRelative = _1874.xyz;
                                                            if (gi.snow0.x > 0.0)
                                                            {
                                                                lampGridded = !((int((_7550.w * 255.0) + 0.5) & 16) != 0);
                                                            }
                                                            else
                                                            {
                                                                lampGridded = false;
                                                            }
                                                            if (lampGridded)
                                                            {
                                                                float _10898 = max(gi.snow0.x, 0.0);
                                                                float _10902 = max(gi.snow0.y, 0.0);
                                                                vec2 _21503 = gi.camera.xy;
                                                                float _21504 = _10898;
                                                                float _21290 = gi.shelterMap1.y;
                                                                float _21291 = gi.shelterMap1.z;
                                                                vec2 _21286 = gi.snow3.xy;
                                                                float _21287 = gi.snow3.z;
                                                                float _21288 = gi.snow3.w;
                                                                float _21289 = gi.snow1.z;
                                                                vec2 _21292 = vec2(gi.snow1.w, gi.snow1.w);
                                                                bool _11063;
                                                                if (gi.wetness1.w > 0.5)
                                                                {
                                                                    _11063 = gi.snow1.w > 0.0;
                                                                }
                                                                else
                                                                {
                                                                    _11063 = false;
                                                                }
                                                                float _11064;
                                                                if (_11063)
                                                                {
                                                                    _11064 = 1.0;
                                                                }
                                                                else
                                                                {
                                                                    _11064 = 0.0;
                                                                }
                                                                bool _10912;
                                                                vec2 _21336;
                                                                float _21337;
                                                                float _21338;
                                                                float _21339;
                                                                float _21340;
                                                                float _21341;
                                                                if (_11064 > 0.5)
                                                                {
                                                                    vec2 _10938 = ((_1874.xy + gi.camera.xy) - _21286) * _21287;
                                                                    if (all(greaterThan(_10938, vec2(2.0))))
                                                                    {
                                                                        _10912 = all(lessThan(_10938, _21292 - vec2(2.0)));
                                                                    }
                                                                    else
                                                                    {
                                                                        _10912 = false;
                                                                    }
                                                                    if (_10912)
                                                                    {
                                                                        _21336 = _21286;
                                                                        _21337 = _21287;
                                                                        _21338 = _21288;
                                                                        _21339 = _21289;
                                                                        _21340 = _21290;
                                                                        _21341 = _21291;
                                                                    }
                                                                    else
                                                                    {
                                                                        _21336 = gi.shelterMap0.xy;
                                                                        _21337 = gi.shelterMap0.z;
                                                                        _21338 = gi.shelterMap0.w;
                                                                        _21339 = gi.shelterMap1.x;
                                                                        _21340 = gi.shelterMap1.y;
                                                                        _21341 = gi.shelterMap1.z;
                                                                    }
                                                                }
                                                                else
                                                                {
                                                                    _21336 = gi.shelterMap0.xy;
                                                                    _21337 = gi.shelterMap0.z;
                                                                    _21338 = gi.shelterMap0.w;
                                                                    _21339 = gi.shelterMap1.x;
                                                                    _21340 = gi.shelterMap1.y;
                                                                    _21341 = gi.shelterMap1.z;
                                                                    _10912 = false;
                                                                }
                                                                float _10958 = 1.0 / max(_21337, 9.9999997473787516355514526367188e-05);
                                                                vec3 _10962 = snowRelative + vec3(normal.xy * 0.75, 0.0);
                                                                vec2 _11218 = vec2((0.800000011920928955078125 * _21503.x) - (0.60000002384185791015625 * _21503.y), (0.60000002384185791015625 * _21503.x) + (0.800000011920928955078125 * _21503.y)) * vec2(2.7027027606964111328125);
                                                                vec2 _11219 = floor(_11218);
                                                                float _11245 = _10962.x;
                                                                float _11248 = _10962.y;
                                                                vec2 _11226 = (vec2((0.800000011920928955078125 * _11245) - (0.60000002384185791015625 * _11248), (0.60000002384185791015625 * _11245) + (0.800000011920928955078125 * _11248)) * vec2(2.7027027606964111328125)) + (_11218 - _11219);
                                                                vec2 _11257 = floor(_11226);
                                                                vec2 _11258 = _11226 - _11257;
                                                                vec2 _11263 = (_11258 * _11258) * (vec2(3.0) - (_11258 * 2.0));
                                                                vec2 _11264 = _11257 + _11219;
                                                                uvec2 _11282 = uvec2(ivec2(_11264) + ivec2(1048576));
                                                                uint _11287 = (_11282.x * 73856093u) ^ (_11282.y * 19349663u);
                                                                uint _11290 = (_11287 ^ (_11287 >> uint(13))) * 1540483477u;
                                                                uvec2 _11301 = uvec2(ivec2(_11264 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _11306 = (_11301.x * 73856093u) ^ (_11301.y * 19349663u);
                                                                uint _11309 = (_11306 ^ (_11306 >> uint(13))) * 1540483477u;
                                                                uvec2 _11320 = uvec2(ivec2(_11264 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _11325 = (_11320.x * 73856093u) ^ (_11320.y * 19349663u);
                                                                uint _11328 = (_11325 ^ (_11325 >> uint(13))) * 1540483477u;
                                                                uvec2 _11339 = uvec2(ivec2(_11264 + vec2(1.0)) + ivec2(1048576));
                                                                uint _11344 = (_11339.x * 73856093u) ^ (_11339.y * 19349663u);
                                                                uint _11347 = (_11344 ^ (_11344 >> uint(13))) * 1540483477u;
                                                                float _11272 = _11263.x;
                                                                float _11276 = mix(mix(float((_11290 ^ (_11290 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11309 ^ (_11309 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11272), mix(float((_11328 ^ (_11328 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11347 ^ (_11347 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11272), _11263.y);
                                                                vec2 _11377 = _21503 * vec2(0.625);
                                                                vec2 _11378 = floor(_11377);
                                                                vec2 _11177 = ((vec2(_10962.xy) * vec2(0.625)) + (_11377 - _11378)) + vec2((_11276 - 0.5) * 0.449999988079071044921875);
                                                                vec2 _11416 = floor(_11177);
                                                                vec2 _11417 = _11177 - _11416;
                                                                vec2 _11422 = (_11417 * _11417) * (vec2(3.0) - (_11417 * 2.0));
                                                                vec2 _11423 = _11416 + _11378;
                                                                uvec2 _11441 = uvec2(ivec2(_11423) + ivec2(1048576));
                                                                uint _11446 = (_11441.x * 73856093u) ^ (_11441.y * 19349663u);
                                                                uint _11449 = (_11446 ^ (_11446 >> uint(13))) * 1540483477u;
                                                                uvec2 _11460 = uvec2(ivec2(_11423 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _11465 = (_11460.x * 73856093u) ^ (_11460.y * 19349663u);
                                                                uint _11468 = (_11465 ^ (_11465 >> uint(13))) * 1540483477u;
                                                                uvec2 _11479 = uvec2(ivec2(_11423 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _11484 = (_11479.x * 73856093u) ^ (_11479.y * 19349663u);
                                                                uint _11487 = (_11484 ^ (_11484 >> uint(13))) * 1540483477u;
                                                                uvec2 _11498 = uvec2(ivec2(_11423 + vec2(1.0)) + ivec2(1048576));
                                                                uint _11503 = (_11498.x * 73856093u) ^ (_11498.y * 19349663u);
                                                                uint _11506 = (_11503 ^ (_11503 >> uint(13))) * 1540483477u;
                                                                float _11431 = _11422.x;
                                                                float _11183 = mix(0.699999988079071044921875, 0.2800000011920928955078125, clamp(_21504, 0.0, 1.0));
                                                                vec2 _11563 = vec2((0.800000011920928955078125 * _21503.x) - (0.60000002384185791015625 * _21503.y), (0.60000002384185791015625 * _21503.x) + (0.800000011920928955078125 * _21503.y)) * vec2(2.7027027606964111328125);
                                                                vec2 _11564 = floor(_11563);
                                                                float _11590 = _10962.y;
                                                                float _11593 = _10962.x;
                                                                vec2 _11571 = (vec2((0.800000011920928955078125 * _11590) - (0.60000002384185791015625 * _11593), (0.60000002384185791015625 * _11590) + (0.800000011920928955078125 * _11593)) * vec2(2.7027027606964111328125)) + (_11563 - _11564);
                                                                vec2 _11602 = floor(_11571);
                                                                vec2 _11603 = _11571 - _11602;
                                                                vec2 _11608 = (_11603 * _11603) * (vec2(3.0) - (_11603 * 2.0));
                                                                vec2 _11609 = _11602 + _11564;
                                                                uvec2 _11627 = uvec2(ivec2(_11609) + ivec2(1048576));
                                                                uint _11632 = (_11627.x * 73856093u) ^ (_11627.y * 19349663u);
                                                                uint _11635 = (_11632 ^ (_11632 >> uint(13))) * 1540483477u;
                                                                uvec2 _11646 = uvec2(ivec2(_11609 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _11651 = (_11646.x * 73856093u) ^ (_11646.y * 19349663u);
                                                                uint _11654 = (_11651 ^ (_11651 >> uint(13))) * 1540483477u;
                                                                uvec2 _11665 = uvec2(ivec2(_11609 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _11670 = (_11665.x * 73856093u) ^ (_11665.y * 19349663u);
                                                                uint _11673 = (_11670 ^ (_11670 >> uint(13))) * 1540483477u;
                                                                uvec2 _11684 = uvec2(ivec2(_11609 + vec2(1.0)) + ivec2(1048576));
                                                                uint _11689 = (_11684.x * 73856093u) ^ (_11684.y * 19349663u);
                                                                uint _11692 = (_11689 ^ (_11689 >> uint(13))) * 1540483477u;
                                                                float _11617 = _11608.x;
                                                                float _11621 = mix(mix(float((_11635 ^ (_11635 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11654 ^ (_11654 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11617), mix(float((_11673 ^ (_11673 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11692 ^ (_11692 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11617), _11608.y);
                                                                vec2 _11722 = _21503 * vec2(0.625);
                                                                vec2 _11723 = floor(_11722);
                                                                vec2 _11522 = ((vec2(_10962.yx) * vec2(0.625)) + (_11722 - _11723)) + vec2((_11621 - 0.5) * 0.449999988079071044921875);
                                                                vec2 _11761 = floor(_11522);
                                                                vec2 _11762 = _11522 - _11761;
                                                                vec2 _11767 = (_11762 * _11762) * (vec2(3.0) - (_11762 * 2.0));
                                                                vec2 _11768 = _11761 + _11723;
                                                                uvec2 _11786 = uvec2(ivec2(_11768) + ivec2(1048576));
                                                                uint _11791 = (_11786.x * 73856093u) ^ (_11786.y * 19349663u);
                                                                uint _11794 = (_11791 ^ (_11791 >> uint(13))) * 1540483477u;
                                                                uvec2 _11805 = uvec2(ivec2(_11768 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _11810 = (_11805.x * 73856093u) ^ (_11805.y * 19349663u);
                                                                uint _11813 = (_11810 ^ (_11810 >> uint(13))) * 1540483477u;
                                                                uvec2 _11824 = uvec2(ivec2(_11768 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _11829 = (_11824.x * 73856093u) ^ (_11824.y * 19349663u);
                                                                uint _11832 = (_11829 ^ (_11829 >> uint(13))) * 1540483477u;
                                                                uvec2 _11843 = uvec2(ivec2(_11768 + vec2(1.0)) + ivec2(1048576));
                                                                uint _11848 = (_11843.x * 73856093u) ^ (_11843.y * 19349663u);
                                                                uint _11851 = (_11848 ^ (_11848 >> uint(13))) * 1540483477u;
                                                                float _11776 = _11767.x;
                                                                float _11528 = mix(0.699999988079071044921875, 0.2800000011920928955078125, clamp(_21504, 0.0, 1.0));
                                                                vec2 _10968 = vec2(clamp((mix(mix(float((_11449 ^ (_11449 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11468 ^ (_11468 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11431), mix(float((_11487 ^ (_11487 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11506 ^ (_11506 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11431), _11422.y) * (1.0 - _11183)) + (_11276 * _11183), 0.0, 1.0), clamp((mix(mix(float((_11794 ^ (_11794 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11813 ^ (_11813 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11776), mix(float((_11832 ^ (_11832 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_11851 ^ (_11851 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _11776), _11767.y) * (1.0 - _11528)) + (_11621 * _11528), 0.0, 1.0)) - vec2(0.5);
                                                                vec2 _10981 = ((((_10962.xy + (_10968 * _10958)) + gi.camera.xy) - _21336) * _21337) - vec2(0.5);
                                                                vec2 _10982 = floor(_10981);
                                                                vec2 _10983 = _10981 - _10982;
                                                                vec2 _10990 = (((_10982 + vec2(0.5)) * _10958) + _21336) - gi.camera.xy;
                                                                float _10914;
                                                                float _10915;
                                                                float _10916;
                                                                float _10917;
                                                                if (_10912)
                                                                {
                                                                    float _11021 = _10962.z;
                                                                    float _21424 = _21338;
                                                                    float _21425 = _21339;
                                                                    float _21426 = _21340;
                                                                    float _21427 = _21341;
                                                                    vec4 _12481 = texelFetch(_22304, ivec3(ivec2(floor(((vec3(_10990, _11021).xy + gi.camera.xy) - _21336) * _21337)), 0).xy, 0);
                                                                    float _12511 = floor((_12481.z * 255.0) + 0.5) + (floor((_12481.y * 255.0) + 0.5) * 256.0);
                                                                    float _12499;
                                                                    if (_12511 < 0.5)
                                                                    {
                                                                        _12499 = -1000000015047466219876688855040.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _12499 = _21424 + ((_12511 - 1.0) * _21425);
                                                                    }
                                                                    float _12487 = _11021 + gi.camera.z;
                                                                    bool _12524;
                                                                    if (_12499 > (_12487 + _21426))
                                                                    {
                                                                        _12524 = _12499 < (_12487 + _21427);
                                                                    }
                                                                    else
                                                                    {
                                                                        _12524 = false;
                                                                    }
                                                                    if (_12524)
                                                                    {
                                                                        _10914 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10914 = 0.0;
                                                                    }
                                                                    float _21436 = _21338;
                                                                    float _21437 = _21339;
                                                                    float _21438 = _21340;
                                                                    float _21439 = _21341;
                                                                    vec4 _12550 = texelFetch(_22304, ivec3(ivec2(floor(((vec3(_10990 + vec2(_10958, 0.0), _11021).xy + gi.camera.xy) - _21336) * _21337)), 0).xy, 0);
                                                                    float _12580 = floor((_12550.z * 255.0) + 0.5) + (floor((_12550.y * 255.0) + 0.5) * 256.0);
                                                                    float _12568;
                                                                    if (_12580 < 0.5)
                                                                    {
                                                                        _12568 = -1000000015047466219876688855040.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _12568 = _21436 + ((_12580 - 1.0) * _21437);
                                                                    }
                                                                    float _12556 = _11021 + gi.camera.z;
                                                                    bool _12593;
                                                                    if (_12568 > (_12556 + _21438))
                                                                    {
                                                                        _12593 = _12568 < (_12556 + _21439);
                                                                    }
                                                                    else
                                                                    {
                                                                        _12593 = false;
                                                                    }
                                                                    if (_12593)
                                                                    {
                                                                        _10915 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10915 = 0.0;
                                                                    }
                                                                    float _21448 = _21338;
                                                                    float _21449 = _21339;
                                                                    float _21450 = _21340;
                                                                    float _21451 = _21341;
                                                                    vec4 _12619 = texelFetch(_22304, ivec3(ivec2(floor(((vec3(_10990 + vec2(0.0, _10958), _11021).xy + gi.camera.xy) - _21336) * _21337)), 0).xy, 0);
                                                                    float _12649 = floor((_12619.z * 255.0) + 0.5) + (floor((_12619.y * 255.0) + 0.5) * 256.0);
                                                                    float _12637;
                                                                    if (_12649 < 0.5)
                                                                    {
                                                                        _12637 = -1000000015047466219876688855040.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _12637 = _21448 + ((_12649 - 1.0) * _21449);
                                                                    }
                                                                    float _12625 = _11021 + gi.camera.z;
                                                                    bool _12662;
                                                                    if (_12637 > (_12625 + _21450))
                                                                    {
                                                                        _12662 = _12637 < (_12625 + _21451);
                                                                    }
                                                                    else
                                                                    {
                                                                        _12662 = false;
                                                                    }
                                                                    if (_12662)
                                                                    {
                                                                        _10916 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10916 = 0.0;
                                                                    }
                                                                    float _21460 = _21338;
                                                                    float _21461 = _21339;
                                                                    float _21462 = _21340;
                                                                    float _21463 = _21341;
                                                                    vec4 _12688 = texelFetch(_22304, ivec3(ivec2(floor(((vec3(_10990 + vec2(_10958), _11021).xy + gi.camera.xy) - _21336) * _21337)), 0).xy, 0);
                                                                    float _12718 = floor((_12688.z * 255.0) + 0.5) + (floor((_12688.y * 255.0) + 0.5) * 256.0);
                                                                    float _12706;
                                                                    if (_12718 < 0.5)
                                                                    {
                                                                        _12706 = -1000000015047466219876688855040.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _12706 = _21460 + ((_12718 - 1.0) * _21461);
                                                                    }
                                                                    float _12694 = _11021 + gi.camera.z;
                                                                    bool _12731;
                                                                    if (_12706 > (_12694 + _21462))
                                                                    {
                                                                        _12731 = _12706 < (_12694 + _21463);
                                                                    }
                                                                    else
                                                                    {
                                                                        _12731 = false;
                                                                    }
                                                                    if (_12731)
                                                                    {
                                                                        _10917 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10917 = 0.0;
                                                                    }
                                                                }
                                                                else
                                                                {
                                                                    float _10993 = _10962.z;
                                                                    bool _11858;
                                                                    {
                                                                        ivec2 _11932 = ivec2(floor(((vec3(_10990, _10993).xy + gi.camera.xy) - gi.shelterMap0.xy) * gi.shelterMap0.z));
                                                                        vec2 _20952 = gi.shelterMap2.xy;
                                                                        bool _11933;
                                                                        if (gi.wetness1.w > 0.5)
                                                                        {
                                                                            _11933 = _11932.x >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _11933 = false;
                                                                        }
                                                                        if (_11933)
                                                                        {
                                                                            _11933 = _11932.y >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _11933 = false;
                                                                        }
                                                                        if (_11933)
                                                                        {
                                                                            _11933 = _11932.x < int(_20952.x);
                                                                        }
                                                                        else
                                                                        {
                                                                            _11933 = false;
                                                                        }
                                                                        if (_11933)
                                                                        {
                                                                            _11933 = _11932.y < int(_20952.y);
                                                                        }
                                                                        else
                                                                        {
                                                                            _11933 = false;
                                                                        }
                                                                        if (!_11933)
                                                                        {
                                                                            _11858 = false;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec4 _11880 = texelFetch(_22301, ivec3(_11932, 0).xy, 0);
                                                                            float _20956 = gi.shelterMap0.w;
                                                                            float _20957 = gi.shelterMap1.x;
                                                                            float _11983 = floor((_11880.z * 255.0) + 0.5) + (floor((_11880.y * 255.0) + 0.5) * 256.0);
                                                                            float _11971;
                                                                            if (_11983 < 0.5)
                                                                            {
                                                                                _11971 = -1000000015047466219876688855040.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _11971 = _20956 + ((_11983 - 1.0) * _20957);
                                                                            }
                                                                            float _11886 = _10993 + gi.camera.z;
                                                                            float _20961 = gi.shelterMap1.z;
                                                                            bool _11996;
                                                                            if (_11971 > (_11886 + gi.shelterMap1.y))
                                                                            {
                                                                                _11996 = _11971 < (_11886 + _20961);
                                                                            }
                                                                            else
                                                                            {
                                                                                _11996 = false;
                                                                            }
                                                                            _11858 = _11996;
                                                                        }
                                                                    }
                                                                    if (_11858)
                                                                    {
                                                                        _10914 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10914 = 0.0;
                                                                    }
                                                                    bool _12012;
                                                                    {
                                                                        ivec2 _12085 = ivec2(floor(((vec3(_10990 + vec2(_10958, 0.0), _10993).xy + gi.camera.xy) - gi.shelterMap0.xy) * gi.shelterMap0.z));
                                                                        vec2 _20894 = gi.shelterMap2.xy;
                                                                        bool _12086;
                                                                        if (gi.wetness1.w > 0.5)
                                                                        {
                                                                            _12086 = _12085.x >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12086 = false;
                                                                        }
                                                                        if (_12086)
                                                                        {
                                                                            _12086 = _12085.y >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12086 = false;
                                                                        }
                                                                        if (_12086)
                                                                        {
                                                                            _12086 = _12085.x < int(_20894.x);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12086 = false;
                                                                        }
                                                                        if (_12086)
                                                                        {
                                                                            _12086 = _12085.y < int(_20894.y);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12086 = false;
                                                                        }
                                                                        if (!_12086)
                                                                        {
                                                                            _12012 = false;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec4 _12034 = texelFetch(_22301, ivec3(_12085, 0).xy, 0);
                                                                            float _20898 = gi.shelterMap0.w;
                                                                            float _20899 = gi.shelterMap1.x;
                                                                            float _12136 = floor((_12034.z * 255.0) + 0.5) + (floor((_12034.y * 255.0) + 0.5) * 256.0);
                                                                            float _12124;
                                                                            if (_12136 < 0.5)
                                                                            {
                                                                                _12124 = -1000000015047466219876688855040.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _12124 = _20898 + ((_12136 - 1.0) * _20899);
                                                                            }
                                                                            float _12040 = _10993 + gi.camera.z;
                                                                            float _20903 = gi.shelterMap1.z;
                                                                            bool _12149;
                                                                            if (_12124 > (_12040 + gi.shelterMap1.y))
                                                                            {
                                                                                _12149 = _12124 < (_12040 + _20903);
                                                                            }
                                                                            else
                                                                            {
                                                                                _12149 = false;
                                                                            }
                                                                            _12012 = _12149;
                                                                        }
                                                                    }
                                                                    if (_12012)
                                                                    {
                                                                        _10915 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10915 = 0.0;
                                                                    }
                                                                    bool _12165;
                                                                    {
                                                                        ivec2 _12238 = ivec2(floor(((vec3(_10990 + vec2(0.0, _10958), _10993).xy + gi.camera.xy) - gi.shelterMap0.xy) * gi.shelterMap0.z));
                                                                        vec2 _20836 = gi.shelterMap2.xy;
                                                                        bool _12239;
                                                                        if (gi.wetness1.w > 0.5)
                                                                        {
                                                                            _12239 = _12238.x >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12239 = false;
                                                                        }
                                                                        if (_12239)
                                                                        {
                                                                            _12239 = _12238.y >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12239 = false;
                                                                        }
                                                                        if (_12239)
                                                                        {
                                                                            _12239 = _12238.x < int(_20836.x);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12239 = false;
                                                                        }
                                                                        if (_12239)
                                                                        {
                                                                            _12239 = _12238.y < int(_20836.y);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12239 = false;
                                                                        }
                                                                        if (!_12239)
                                                                        {
                                                                            _12165 = false;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec4 _12187 = texelFetch(_22301, ivec3(_12238, 0).xy, 0);
                                                                            float _20840 = gi.shelterMap0.w;
                                                                            float _20841 = gi.shelterMap1.x;
                                                                            float _12289 = floor((_12187.z * 255.0) + 0.5) + (floor((_12187.y * 255.0) + 0.5) * 256.0);
                                                                            float _12277;
                                                                            if (_12289 < 0.5)
                                                                            {
                                                                                _12277 = -1000000015047466219876688855040.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _12277 = _20840 + ((_12289 - 1.0) * _20841);
                                                                            }
                                                                            float _12193 = _10993 + gi.camera.z;
                                                                            float _20845 = gi.shelterMap1.z;
                                                                            bool _12302;
                                                                            if (_12277 > (_12193 + gi.shelterMap1.y))
                                                                            {
                                                                                _12302 = _12277 < (_12193 + _20845);
                                                                            }
                                                                            else
                                                                            {
                                                                                _12302 = false;
                                                                            }
                                                                            _12165 = _12302;
                                                                        }
                                                                    }
                                                                    if (_12165)
                                                                    {
                                                                        _10916 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10916 = 0.0;
                                                                    }
                                                                    bool _12318;
                                                                    {
                                                                        ivec2 _12391 = ivec2(floor(((vec3(_10990 + vec2(_10958), _10993).xy + gi.camera.xy) - gi.shelterMap0.xy) * gi.shelterMap0.z));
                                                                        vec2 _20778 = gi.shelterMap2.xy;
                                                                        bool _12392;
                                                                        if (gi.wetness1.w > 0.5)
                                                                        {
                                                                            _12392 = _12391.x >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12392 = false;
                                                                        }
                                                                        if (_12392)
                                                                        {
                                                                            _12392 = _12391.y >= 0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _12392 = false;
                                                                        }
                                                                        if (_12392)
                                                                        {
                                                                            _12392 = _12391.x < int(_20778.x);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12392 = false;
                                                                        }
                                                                        if (_12392)
                                                                        {
                                                                            _12392 = _12391.y < int(_20778.y);
                                                                        }
                                                                        else
                                                                        {
                                                                            _12392 = false;
                                                                        }
                                                                        if (!_12392)
                                                                        {
                                                                            _12318 = false;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec4 _12340 = texelFetch(_22301, ivec3(_12391, 0).xy, 0);
                                                                            float _20782 = gi.shelterMap0.w;
                                                                            float _20783 = gi.shelterMap1.x;
                                                                            float _12442 = floor((_12340.z * 255.0) + 0.5) + (floor((_12340.y * 255.0) + 0.5) * 256.0);
                                                                            float _12430;
                                                                            if (_12442 < 0.5)
                                                                            {
                                                                                _12430 = -1000000015047466219876688855040.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _12430 = _20782 + ((_12442 - 1.0) * _20783);
                                                                            }
                                                                            float _12346 = _10993 + gi.camera.z;
                                                                            float _20787 = gi.shelterMap1.z;
                                                                            bool _12455;
                                                                            if (_12430 > (_12346 + gi.shelterMap1.y))
                                                                            {
                                                                                _12455 = _12430 < (_12346 + _20787);
                                                                            }
                                                                            else
                                                                            {
                                                                                _12455 = false;
                                                                            }
                                                                            _12318 = _12455;
                                                                        }
                                                                    }
                                                                    if (_12318)
                                                                    {
                                                                        _10917 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _10917 = 0.0;
                                                                    }
                                                                }
                                                                float _11053 = _10983.x;
                                                                float open = 1.0 - mix(mix(_10914, _10915, _11053), mix(_10916, _10917, _11053), _10983.y);
                                                                if (open > 0.0)
                                                                {
                                                                    if (gi.snow4.x > 0.0)
                                                                    {
                                                                        buried = 0.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        float _12747;
                                                                        {
                                                                            bool _12748;
                                                                            if (_10902 <= 0.004999999888241291046142578125)
                                                                            {
                                                                                _12748 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _12748 = normal.z > 0.699999988079071044921875;
                                                                            }
                                                                            if (_12748)
                                                                            {
                                                                                _12747 = 0.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                float _12769 = length(normal.xy);
                                                                                if (_12769 < 0.3499999940395355224609375)
                                                                                {
                                                                                    _12747 = 0.0;
                                                                                }
                                                                                else
                                                                                {
                                                                                    vec2 _12774 = normal.xy / vec2(_12769);
                                                                                    uvec2 _12776 = uvec2(textureSize(_22270, 0));
                                                                                    uint _12749 = _12776.x;
                                                                                    uint _12750 = _12776.y;
                                                                                    mat3 _12788 = transpose(mat3(spvWorkaroundRowMajor(gi.viewToWorld)[0].xyz, spvWorkaroundRowMajor(gi.viewToWorld)[1].xyz, spvWorkaroundRowMajor(gi.viewToWorld)[2].xyz));
                                                                                    float _12789 = max(_10902, 0.039999999105930328369140625);
                                                                                    float _12751 = -1000000015047466219876688855040.0;
                                                                                    int _12752 = 1;
                                                                                    float _12753;
                                                                                    bool _12754;
                                                                                    bool _12755;
                                                                                    SPIRV_CROSS_UNROLL
                                                                                    for (;;)
                                                                                    {
                                                                                        bool _12792_ladder_break = false;
                                                                                        {
                                                                                            if (!(_12752 <= 4))
                                                                                            {
                                                                                                _12792_ladder_break = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                float _12801 = (_12789 * 0.75) * float(_12752);
                                                                                                vec3 _12805 = (snowRelative + vec3(_12774 * _12801, 0.0)) * _12788;
                                                                                                if (_12805.z <= gi.unproject.z)
                                                                                                {
                                                                                                    _12753 = _12751;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    vec2 _12828 = ((vec2(_12805.x * gi.unproject.x, (-_12805.y) * gi.unproject.y) / vec2(_12805.z)) * 0.5) + vec2(0.5);
                                                                                                    if (any(lessThanEqual(_12828, vec2(0.0))))
                                                                                                    {
                                                                                                        _12748 = true;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        _12748 = any(greaterThanEqual(_12828, vec2(1.0)));
                                                                                                    }
                                                                                                    if (_12748)
                                                                                                    {
                                                                                                        _12753 = _12751;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        ivec2 _12851 = ivec3(ivec2(_12828 * vec2(float(_12749), float(_12750))), 0).xy;
                                                                                                        float _12923 = ((2.0 * gi.unproject.z) * gi.unproject.w) / ((gi.unproject.w + gi.unproject.z) - ((1.0 - (2.0 * texelFetch(_22279, _12851, 0).x)) * (gi.unproject.w - gi.unproject.z)));
                                                                                                        vec2 _12926 = (_12828 * 2.0) - vec2(1.0);
                                                                                                        vec4 _12857 = vec4(vec3((_12926.x * _12923) / gi.unproject.x, ((-_12926.y) * _12923) / gi.unproject.y, _12923), 1.0) * spvWorkaroundRowMajor(gi.viewToWorld);
                                                                                                        if (normalize((texelFetch(_22291, _12851, 0).xyz * 2.0) - vec3(1.0)).z > 0.699999988079071044921875)
                                                                                                        {
                                                                                                            _12754 = _12857.z <= (_1874.z + 0.004999999888241291046142578125);
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            _12754 = false;
                                                                                                        }
                                                                                                        if (_12754)
                                                                                                        {
                                                                                                            _12755 = length(_12857.xy - _1874.xy) < ((_12801 * 2.0) + 0.0500000007450580596923828125);
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            _12755 = false;
                                                                                                        }
                                                                                                        if (_12755)
                                                                                                        {
                                                                                                            _12753 = max(_12751, _12857.z);
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            _12753 = _12751;
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                        if (_12792_ladder_break)
                                                                                        {
                                                                                            break;
                                                                                        }
                                                                                        _12751 = _12753;
                                                                                        _12752++;
                                                                                        continue;
                                                                                    }
                                                                                    _12747 = clamp(((_12751 + _10902) - _1874.z) / max(_10902 * 0.300000011920928955078125, 0.004999999888241291046142578125), 0.0, 1.0);
                                                                                }
                                                                            }
                                                                        }
                                                                        buried = _12747;
                                                                    }
                                                                    vec3 _2962 = normal;
                                                                    vec3 _2967 = normalize(mix(_2962, vec3(0.0, 0.0, 1.0), vec3(buried)));
                                                                    normal = _2967;
                                                                    vec2 _21507 = gi.camera.xy;
                                                                    float _21508 = _10898;
                                                                    vec2 _21509 = gi.snow0.zw;
                                                                    float _12947;
                                                                    {
                                                                        if (_21508 <= 0.0)
                                                                        {
                                                                            _12947 = 0.0;
                                                                        }
                                                                        else
                                                                        {
                                                                            float _12957 = dot(_2967, vec3(_21509, 1.0));
                                                                            vec2 _13041 = vec2((0.800000011920928955078125 * _21507.x) - (0.60000002384185791015625 * _21507.y), (0.60000002384185791015625 * _21507.x) + (0.800000011920928955078125 * _21507.y)) * vec2(2.7027027606964111328125);
                                                                            vec2 _13042 = floor(_13041);
                                                                            float _13068 = _1874.x;
                                                                            float _13071 = _1874.y;
                                                                            vec2 _13049 = (vec2((0.800000011920928955078125 * _13068) - (0.60000002384185791015625 * _13071), (0.60000002384185791015625 * _13068) + (0.800000011920928955078125 * _13071)) * vec2(2.7027027606964111328125)) + (_13041 - _13042);
                                                                            vec2 _13080 = floor(_13049);
                                                                            vec2 _13081 = _13049 - _13080;
                                                                            vec2 _13086 = (_13081 * _13081) * (vec2(3.0) - (_13081 * 2.0));
                                                                            vec2 _13087 = _13080 + _13042;
                                                                            uvec2 _13105 = uvec2(ivec2(_13087) + ivec2(1048576));
                                                                            uint _13110 = (_13105.x * 73856093u) ^ (_13105.y * 19349663u);
                                                                            uint _13113 = (_13110 ^ (_13110 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13124 = uvec2(ivec2(_13087 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                            uint _13129 = (_13124.x * 73856093u) ^ (_13124.y * 19349663u);
                                                                            uint _13132 = (_13129 ^ (_13129 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13143 = uvec2(ivec2(_13087 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                            uint _13148 = (_13143.x * 73856093u) ^ (_13143.y * 19349663u);
                                                                            uint _13151 = (_13148 ^ (_13148 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13162 = uvec2(ivec2(_13087 + vec2(1.0)) + ivec2(1048576));
                                                                            uint _13167 = (_13162.x * 73856093u) ^ (_13162.y * 19349663u);
                                                                            uint _13170 = (_13167 ^ (_13167 >> uint(13))) * 1540483477u;
                                                                            float _13095 = _13086.x;
                                                                            float _13099 = mix(mix(float((_13113 ^ (_13113 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13132 ^ (_13132 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13095), mix(float((_13151 ^ (_13151 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13170 ^ (_13170 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13095), _13086.y);
                                                                            vec2 _13200 = _21507 * vec2(0.625);
                                                                            vec2 _13201 = floor(_13200);
                                                                            vec2 _13000 = ((vec2(_1874.xy) * vec2(0.625)) + (_13200 - _13201)) + vec2((_13099 - 0.5) * 0.449999988079071044921875);
                                                                            vec2 _13239 = floor(_13000);
                                                                            vec2 _13240 = _13000 - _13239;
                                                                            vec2 _13245 = (_13240 * _13240) * (vec2(3.0) - (_13240 * 2.0));
                                                                            vec2 _13246 = _13239 + _13201;
                                                                            uvec2 _13264 = uvec2(ivec2(_13246) + ivec2(1048576));
                                                                            uint _13269 = (_13264.x * 73856093u) ^ (_13264.y * 19349663u);
                                                                            uint _13272 = (_13269 ^ (_13269 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13283 = uvec2(ivec2(_13246 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                            uint _13288 = (_13283.x * 73856093u) ^ (_13283.y * 19349663u);
                                                                            uint _13291 = (_13288 ^ (_13288 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13302 = uvec2(ivec2(_13246 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                            uint _13307 = (_13302.x * 73856093u) ^ (_13302.y * 19349663u);
                                                                            uint _13310 = (_13307 ^ (_13307 >> uint(13))) * 1540483477u;
                                                                            uvec2 _13321 = uvec2(ivec2(_13246 + vec2(1.0)) + ivec2(1048576));
                                                                            uint _13326 = (_13321.x * 73856093u) ^ (_13321.y * 19349663u);
                                                                            uint _13329 = (_13326 ^ (_13326 >> uint(13))) * 1540483477u;
                                                                            float _13254 = _13245.x;
                                                                            float _13006 = mix(0.699999988079071044921875, 0.2800000011920928955078125, clamp(_21508, 0.0, 1.0));
                                                                            _12947 = max((clamp(((((clamp(_12957, 0.0, 1.0) - (1.0 - _21508)) * 2.5) - (clamp((mix(mix(float((_13272 ^ (_13272 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13291 ^ (_13291 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13254), mix(float((_13310 ^ (_13310 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13329 ^ (_13329 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13254), _13245.y) * (1.0 - _13006)) + (_13099 * _13006), 0.0, 1.0) * 3.0)) * mix(2.0, 10.0, clamp(_21508, 0.0, 1.0))) + 0.5, 0.0, 1.0) * clamp(_12957 * 7.5, 0.0, 1.0)) * mix(0.449999988079071044921875, 1.0, clamp(_21508 * 1.2000000476837158203125, 0.0, 1.0)), clamp((_21508 - 1.0) * 1.66666662693023681640625, 0.0, 1.0) * clamp((_12957 - 0.449999988079071044921875) * 4.0, 0.0, 1.0));
                                                                        }
                                                                    }
                                                                    buried = max(_12947, buried) * open;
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
                                                                vec2 _13430 = vec2((0.800000011920928955078125 * gi.camera.xy.x) - (0.60000002384185791015625 * gi.camera.xy.y), (0.60000002384185791015625 * gi.camera.xy.x) + (0.800000011920928955078125 * gi.camera.xy.y)) * vec2(4.545454502105712890625);
                                                                vec2 _13431 = floor(_13430);
                                                                float _13457 = _1874.x;
                                                                float _13460 = _1874.y;
                                                                vec2 _13438 = (vec2((0.800000011920928955078125 * _13457) - (0.60000002384185791015625 * _13460), (0.60000002384185791015625 * _13457) + (0.800000011920928955078125 * _13460)) * vec2(4.545454502105712890625)) + (_13430 - _13431);
                                                                vec2 _13469 = floor(_13438);
                                                                vec2 _13470 = _13438 - _13469;
                                                                vec2 _13475 = (_13470 * _13470) * (vec2(3.0) - (_13470 * 2.0));
                                                                vec2 _13476 = _13469 + _13431;
                                                                uvec2 _13494 = uvec2(ivec2(_13476) + ivec2(1048576));
                                                                uint _13499 = (_13494.x * 73856093u) ^ (_13494.y * 19349663u);
                                                                uint _13502 = (_13499 ^ (_13499 >> uint(13))) * 1540483477u;
                                                                uvec2 _13513 = uvec2(ivec2(_13476 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _13518 = (_13513.x * 73856093u) ^ (_13513.y * 19349663u);
                                                                uint _13521 = (_13518 ^ (_13518 >> uint(13))) * 1540483477u;
                                                                uvec2 _13532 = uvec2(ivec2(_13476 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _13537 = (_13532.x * 73856093u) ^ (_13532.y * 19349663u);
                                                                uint _13540 = (_13537 ^ (_13537 >> uint(13))) * 1540483477u;
                                                                uvec2 _13551 = uvec2(ivec2(_13476 + vec2(1.0)) + ivec2(1048576));
                                                                uint _13556 = (_13551.x * 73856093u) ^ (_13551.y * 19349663u);
                                                                uint _13559 = (_13556 ^ (_13556 >> uint(13))) * 1540483477u;
                                                                float _13484 = _13475.x;
                                                                float _13488 = mix(mix(float((_13502 ^ (_13502 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13521 ^ (_13521 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13484), mix(float((_13540 ^ (_13540 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13559 ^ (_13559 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13484), _13475.y);
                                                                vec3 _13389 = snowRelative + vec3(0.0500000007450580596923828125, 0.0, 0.0);
                                                                vec2 _13594 = vec2((0.800000011920928955078125 * gi.camera.xy.x) - (0.60000002384185791015625 * gi.camera.xy.y), (0.60000002384185791015625 * gi.camera.xy.x) + (0.800000011920928955078125 * gi.camera.xy.y)) * vec2(4.545454502105712890625);
                                                                vec2 _13595 = floor(_13594);
                                                                float _13621 = _13389.x;
                                                                float _13624 = _13389.y;
                                                                vec2 _13602 = (vec2((0.800000011920928955078125 * _13621) - (0.60000002384185791015625 * _13624), (0.60000002384185791015625 * _13621) + (0.800000011920928955078125 * _13624)) * vec2(4.545454502105712890625)) + (_13594 - _13595);
                                                                vec2 _13633 = floor(_13602);
                                                                vec2 _13634 = _13602 - _13633;
                                                                vec2 _13639 = (_13634 * _13634) * (vec2(3.0) - (_13634 * 2.0));
                                                                vec2 _13640 = _13633 + _13595;
                                                                uvec2 _13658 = uvec2(ivec2(_13640) + ivec2(1048576));
                                                                uint _13663 = (_13658.x * 73856093u) ^ (_13658.y * 19349663u);
                                                                uint _13666 = (_13663 ^ (_13663 >> uint(13))) * 1540483477u;
                                                                uvec2 _13677 = uvec2(ivec2(_13640 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _13682 = (_13677.x * 73856093u) ^ (_13677.y * 19349663u);
                                                                uint _13685 = (_13682 ^ (_13682 >> uint(13))) * 1540483477u;
                                                                uvec2 _13696 = uvec2(ivec2(_13640 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _13701 = (_13696.x * 73856093u) ^ (_13696.y * 19349663u);
                                                                uint _13704 = (_13701 ^ (_13701 >> uint(13))) * 1540483477u;
                                                                uvec2 _13715 = uvec2(ivec2(_13640 + vec2(1.0)) + ivec2(1048576));
                                                                uint _13720 = (_13715.x * 73856093u) ^ (_13715.y * 19349663u);
                                                                uint _13723 = (_13720 ^ (_13720 >> uint(13))) * 1540483477u;
                                                                float _13648 = _13639.x;
                                                                vec3 _13391 = snowRelative + vec3(0.0, 0.0500000007450580596923828125, 0.0);
                                                                vec2 _13758 = vec2((0.800000011920928955078125 * gi.camera.xy.x) - (0.60000002384185791015625 * gi.camera.xy.y), (0.60000002384185791015625 * gi.camera.xy.x) + (0.800000011920928955078125 * gi.camera.xy.y)) * vec2(4.545454502105712890625);
                                                                vec2 _13759 = floor(_13758);
                                                                float _13785 = _13391.x;
                                                                float _13788 = _13391.y;
                                                                vec2 _13766 = (vec2((0.800000011920928955078125 * _13785) - (0.60000002384185791015625 * _13788), (0.60000002384185791015625 * _13785) + (0.800000011920928955078125 * _13788)) * vec2(4.545454502105712890625)) + (_13758 - _13759);
                                                                vec2 _13797 = floor(_13766);
                                                                vec2 _13798 = _13766 - _13797;
                                                                vec2 _13803 = (_13798 * _13798) * (vec2(3.0) - (_13798 * 2.0));
                                                                vec2 _13804 = _13797 + _13759;
                                                                uvec2 _13822 = uvec2(ivec2(_13804) + ivec2(1048576));
                                                                uint _13827 = (_13822.x * 73856093u) ^ (_13822.y * 19349663u);
                                                                uint _13830 = (_13827 ^ (_13827 >> uint(13))) * 1540483477u;
                                                                uvec2 _13841 = uvec2(ivec2(_13804 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                uint _13846 = (_13841.x * 73856093u) ^ (_13841.y * 19349663u);
                                                                uint _13849 = (_13846 ^ (_13846 >> uint(13))) * 1540483477u;
                                                                uvec2 _13860 = uvec2(ivec2(_13804 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                uint _13865 = (_13860.x * 73856093u) ^ (_13860.y * 19349663u);
                                                                uint _13868 = (_13865 ^ (_13865 >> uint(13))) * 1540483477u;
                                                                uvec2 _13879 = uvec2(ivec2(_13804 + vec2(1.0)) + ivec2(1048576));
                                                                uint _13884 = (_13879.x * 73856093u) ^ (_13879.y * 19349663u);
                                                                uint _13887 = (_13884 ^ (_13884 >> uint(13))) * 1540483477u;
                                                                float _13812 = _13803.x;
                                                                vec2 _13397 = -(vec2(mix(mix(float((_13666 ^ (_13666 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13685 ^ (_13685 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13648), mix(float((_13704 ^ (_13704 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13723 ^ (_13723 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13648), _13639.y) - _13488, mix(mix(float((_13830 ^ (_13830 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13849 ^ (_13849 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13812), mix(float((_13868 ^ (_13868 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_13887 ^ (_13887 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _13812), _13803.y) - _13488) * 0.60000002384185791015625);
                                                                vec3 _3118 = vec3(buried);
                                                                vec3 _3120 = normalize(mix(normal, normalize(normalize(mix(normal, vec3(0.0, 0.0, 1.0), vec3((clamp((max(gi.snow0.x, 0.0) - 1.0) * 1.66666662693023681640625, 0.0, 1.0) * buried) * clamp((normal.z - 0.449999988079071044921875) * 4.0, 0.0, 1.0)))) + vec3(_13397, 0.0)), _3118));
                                                                vec3 _20377;
                                                                float _20378;
                                                                float _20379;
                                                                {
                                                                    vec3 _20393 = _3120;
                                                                    float _20394 = 0.0;
                                                                    float _20395 = 1.0;
                                                                    bool _13896;
                                                                    if (gi.snow2.w <= 0.0)
                                                                    {
                                                                        _13896 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _13896 = buried <= 0.00999999977648258209228515625;
                                                                    }
                                                                    if (_13896)
                                                                    {
                                                                        _13896 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _13896 = _3120.z < 0.60000002384185791015625;
                                                                    }
                                                                    if (_13896)
                                                                    {
                                                                        _20377 = _20393;
                                                                        _20378 = _20394;
                                                                        _20379 = _20395;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _13939 = snowRelative + gi.camera.xyz;
                                                                        bool _13945 = gi.snow4.x > 0.0;
                                                                        vec2 _13946 = _13939.xy;
                                                                        vec2 _13950 = abs(_13946 - gi.snow4.yz);
                                                                        float _13897;
                                                                        if (_13945)
                                                                        {
                                                                            _13897 = clamp((gi.snow4.w - max(_13950.x, _13950.y)) * 0.5, 0.0, 1.0);
                                                                        }
                                                                        else
                                                                        {
                                                                            _13897 = 0.0;
                                                                        }
                                                                        float _13963 = 1.0 - _13897;
                                                                        float _13898;
                                                                        if (_13945)
                                                                        {
                                                                            _13898 = 0.0;
                                                                        }
                                                                        else
                                                                        {
                                                                            _13898 = 1.0;
                                                                        }
                                                                        float _13968 = _13898;
                                                                        float _13970 = _13939.z;
                                                                        vec2 _14161 = (_13946 / vec2(gi.snow2.z)) - vec2(0.5);
                                                                        ivec2 _14163 = ivec2(floor(_14161));
                                                                        vec2 _14165 = _14161 - vec2(_14163);
                                                                        vec4 _14228;
                                                                        {
                                                                            int _14236 = int(gi.snow2.w);
                                                                            ivec2 _14240 = _14163 - ivec2(gi.snow2.xy);
                                                                            bool _14229;
                                                                            if (any(lessThan(_14240, ivec2(0))))
                                                                            {
                                                                                _14229 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _14229 = any(greaterThanEqual(_14240, ivec2(_14236)));
                                                                            }
                                                                            if (_14229)
                                                                            {
                                                                                _14228 = vec4(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                _14228 = texelFetch(_22307, ivec3(((_14163 - ivec2(_14236) * (_14163 / ivec2(_14236))) + ivec2(_14236)) - ivec2(_14236) * (((_14163 - ivec2(_14236) * (_14163 / ivec2(_14236))) + ivec2(_14236)) / ivec2(_14236)), 0).xy, 0);
                                                                            }
                                                                        }
                                                                        ivec2 _14167 = _14163 + ivec2(1, 0);
                                                                        vec4 _14267;
                                                                        {
                                                                            int _14275 = int(gi.snow2.w);
                                                                            ivec2 _14279 = _14167 - ivec2(gi.snow2.xy);
                                                                            bool _14268;
                                                                            if (any(lessThan(_14279, ivec2(0))))
                                                                            {
                                                                                _14268 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _14268 = any(greaterThanEqual(_14279, ivec2(_14275)));
                                                                            }
                                                                            if (_14268)
                                                                            {
                                                                                _14267 = vec4(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                _14267 = texelFetch(_22307, ivec3(((_14167 - ivec2(_14275) * (_14167 / ivec2(_14275))) + ivec2(_14275)) - ivec2(_14275) * (((_14167 - ivec2(_14275) * (_14167 / ivec2(_14275))) + ivec2(_14275)) / ivec2(_14275)), 0).xy, 0);
                                                                            }
                                                                        }
                                                                        ivec2 _14169 = _14163 + ivec2(0, 1);
                                                                        vec4 _14306;
                                                                        {
                                                                            int _14314 = int(gi.snow2.w);
                                                                            ivec2 _14318 = _14169 - ivec2(gi.snow2.xy);
                                                                            bool _14307;
                                                                            if (any(lessThan(_14318, ivec2(0))))
                                                                            {
                                                                                _14307 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _14307 = any(greaterThanEqual(_14318, ivec2(_14314)));
                                                                            }
                                                                            if (_14307)
                                                                            {
                                                                                _14306 = vec4(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                _14306 = texelFetch(_22307, ivec3(((_14169 - ivec2(_14314) * (_14169 / ivec2(_14314))) + ivec2(_14314)) - ivec2(_14314) * (((_14169 - ivec2(_14314) * (_14169 / ivec2(_14314))) + ivec2(_14314)) / ivec2(_14314)), 0).xy, 0);
                                                                            }
                                                                        }
                                                                        ivec2 _14171 = _14163 + ivec2(1);
                                                                        vec4 _14345;
                                                                        {
                                                                            int _14353 = int(gi.snow2.w);
                                                                            ivec2 _14357 = _14171 - ivec2(gi.snow2.xy);
                                                                            bool _14346;
                                                                            if (any(lessThan(_14357, ivec2(0))))
                                                                            {
                                                                                _14346 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _14346 = any(greaterThanEqual(_14357, ivec2(_14353)));
                                                                            }
                                                                            if (_14346)
                                                                            {
                                                                                _14345 = vec4(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                _14345 = texelFetch(_22307, ivec3(((_14171 - ivec2(_14353) * (_14171 / ivec2(_14353))) + ivec2(_14353)) - ivec2(_14353) * (((_14171 - ivec2(_14353) * (_14171 / ivec2(_14353))) + ivec2(_14353)) / ivec2(_14353)), 0).xy, 0);
                                                                            }
                                                                        }
                                                                        vec4 _14194 = ((vec4(_14228.y, _14267.y, _14306.y, _14345.y) * 8.0) + vec4(_14228.z, _14267.z, _14306.z, _14345.z)) + vec4(gi.snow1.y);
                                                                        float _14387 = _13970 - _14194.x;
                                                                        float _14383;
                                                                        if (gi.snow4.x > 0.0)
                                                                        {
                                                                            _14383 = gi.snow0.y + 0.100000001490116119384765625;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14383 = 0.0;
                                                                        }
                                                                        float _14384;
                                                                        if (_14387 < 0.0)
                                                                        {
                                                                            _14384 = -_14387;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14384 = max(_14387 - _14383, 0.0);
                                                                        }
                                                                        float _14415 = _13970 - _14194.y;
                                                                        float _14411;
                                                                        if (gi.snow4.x > 0.0)
                                                                        {
                                                                            _14411 = gi.snow0.y + 0.100000001490116119384765625;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14411 = 0.0;
                                                                        }
                                                                        float _14412;
                                                                        if (_14415 < 0.0)
                                                                        {
                                                                            _14412 = -_14415;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14412 = max(_14415 - _14411, 0.0);
                                                                        }
                                                                        float _14443 = _13970 - _14194.z;
                                                                        float _14439;
                                                                        if (gi.snow4.x > 0.0)
                                                                        {
                                                                            _14439 = gi.snow0.y + 0.100000001490116119384765625;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14439 = 0.0;
                                                                        }
                                                                        float _14440;
                                                                        if (_14443 < 0.0)
                                                                        {
                                                                            _14440 = -_14443;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14440 = max(_14443 - _14439, 0.0);
                                                                        }
                                                                        float _14471 = _13970 - _14194.w;
                                                                        float _14467;
                                                                        if (gi.snow4.x > 0.0)
                                                                        {
                                                                            _14467 = gi.snow0.y + 0.100000001490116119384765625;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14467 = 0.0;
                                                                        }
                                                                        float _14468;
                                                                        if (_14471 < 0.0)
                                                                        {
                                                                            _14468 = -_14471;
                                                                        }
                                                                        else
                                                                        {
                                                                            _14468 = max(_14471 - _14467, 0.0);
                                                                        }
                                                                        vec4 _14217 = clamp(vec4(_14228.x, _14267.x, _14306.x, _14345.x), vec4(_13963 * (-0.119999997317790985107421875)), vec4(1000.0 * _13968)) * (vec4(_14228.w, _14267.w, _14306.w, _14345.w) * vec4(clamp(2.0 - (_14384 * 2.5), 0.0, 1.0), clamp(2.0 - (_14412 * 2.5), 0.0, 1.0), clamp(2.0 - (_14440 * 2.5), 0.0, 1.0), clamp(2.0 - (_14468 * 2.5), 0.0, 1.0)));
                                                                        float _14220 = _14165.x;
                                                                        float _14226 = mix(mix(_14217.x, _14217.y, _14220), mix(_14217.z, _14217.w, _14220), _14165.y);
                                                                        vec2 _13899;
                                                                        int _13900;
                                                                        if (_14226 < (-0.00200000009499490261077880859375))
                                                                        {
                                                                            vec3 _13975 = normalize(snowRelative);
                                                                            vec2 _13981 = _13975.xy / vec2(max(-_13975.z, 0.25));
                                                                            _13899 = _13946;
                                                                            _13898 = 0.0;
                                                                            float _13901 = -_14226;
                                                                            _13900 = 0;
                                                                            vec2 _13908;
                                                                            vec2 _13909;
                                                                            vec4 _14570;
                                                                            bool _14571;
                                                                            vec4 _14609;
                                                                            bool _14610;
                                                                            vec4 _14648;
                                                                            bool _14649;
                                                                            vec4 _14687;
                                                                            bool _14688;
                                                                            float _14725;
                                                                            float _14726;
                                                                            float _14753;
                                                                            float _14754;
                                                                            float _14781;
                                                                            float _14782;
                                                                            float _14809;
                                                                            float _14810;
                                                                            vec4 _14912;
                                                                            bool _14913;
                                                                            vec4 _14951;
                                                                            bool _14952;
                                                                            vec4 _14990;
                                                                            bool _14991;
                                                                            vec4 _15029;
                                                                            bool _15030;
                                                                            float _15067;
                                                                            float _15068;
                                                                            float _15095;
                                                                            float _15096;
                                                                            float _15123;
                                                                            float _15124;
                                                                            float _15151;
                                                                            float _15152;
                                                                            SPIRV_CROSS_LOOP
                                                                            for (;;)
                                                                            {
                                                                                if (!(_13900 < 24))
                                                                                {
                                                                                    break;
                                                                                }
                                                                                vec2 _13992 = _13899;
                                                                                vec2 _13993 = _13992 + (_13981 * 0.00583333335816860198974609375);
                                                                                float _13994 = _13898;
                                                                                float _13995 = _13994 + 0.00583333335816860198974609375;
                                                                                vec2 _14503 = (_13993 / vec2(gi.snow2.z)) - vec2(0.5);
                                                                                ivec2 _14505 = ivec2(floor(_14503));
                                                                                vec2 _14507 = _14503 - vec2(_14505);
                                                                                {
                                                                                    int _14578 = int(gi.snow2.w);
                                                                                    ivec2 _14582 = _14505 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_14582, ivec2(0))))
                                                                                    {
                                                                                        _14571 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14571 = any(greaterThanEqual(_14582, ivec2(_14578)));
                                                                                    }
                                                                                    if (_14571)
                                                                                    {
                                                                                        _14570 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14570 = texelFetch(_22307, ivec3(((_14505 - ivec2(_14578) * (_14505 / ivec2(_14578))) + ivec2(_14578)) - ivec2(_14578) * (((_14505 - ivec2(_14578) * (_14505 / ivec2(_14578))) + ivec2(_14578)) / ivec2(_14578)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                ivec2 _14509 = _14505 + ivec2(1, 0);
                                                                                {
                                                                                    int _14617 = int(gi.snow2.w);
                                                                                    ivec2 _14621 = _14509 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_14621, ivec2(0))))
                                                                                    {
                                                                                        _14610 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14610 = any(greaterThanEqual(_14621, ivec2(_14617)));
                                                                                    }
                                                                                    if (_14610)
                                                                                    {
                                                                                        _14609 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14609 = texelFetch(_22307, ivec3(((_14509 - ivec2(_14617) * (_14509 / ivec2(_14617))) + ivec2(_14617)) - ivec2(_14617) * (((_14509 - ivec2(_14617) * (_14509 / ivec2(_14617))) + ivec2(_14617)) / ivec2(_14617)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                ivec2 _14511 = _14505 + ivec2(0, 1);
                                                                                {
                                                                                    int _14656 = int(gi.snow2.w);
                                                                                    ivec2 _14660 = _14511 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_14660, ivec2(0))))
                                                                                    {
                                                                                        _14649 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14649 = any(greaterThanEqual(_14660, ivec2(_14656)));
                                                                                    }
                                                                                    if (_14649)
                                                                                    {
                                                                                        _14648 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14648 = texelFetch(_22307, ivec3(((_14511 - ivec2(_14656) * (_14511 / ivec2(_14656))) + ivec2(_14656)) - ivec2(_14656) * (((_14511 - ivec2(_14656) * (_14511 / ivec2(_14656))) + ivec2(_14656)) / ivec2(_14656)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                ivec2 _14513 = _14505 + ivec2(1);
                                                                                {
                                                                                    int _14695 = int(gi.snow2.w);
                                                                                    ivec2 _14699 = _14513 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_14699, ivec2(0))))
                                                                                    {
                                                                                        _14688 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14688 = any(greaterThanEqual(_14699, ivec2(_14695)));
                                                                                    }
                                                                                    if (_14688)
                                                                                    {
                                                                                        _14687 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _14687 = texelFetch(_22307, ivec3(((_14513 - ivec2(_14695) * (_14513 / ivec2(_14695))) + ivec2(_14695)) - ivec2(_14695) * (((_14513 - ivec2(_14695) * (_14513 / ivec2(_14695))) + ivec2(_14695)) / ivec2(_14695)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                vec4 _14536 = ((vec4(_14570.y, _14609.y, _14648.y, _14687.y) * 8.0) + vec4(_14570.z, _14609.z, _14648.z, _14687.z)) + vec4(gi.snow1.y);
                                                                                float _14729 = _13970 - _14536.x;
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _14725 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14725 = 0.0;
                                                                                }
                                                                                if (_14729 < 0.0)
                                                                                {
                                                                                    _14726 = -_14729;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14726 = max(_14729 - _14725, 0.0);
                                                                                }
                                                                                float _14757 = _13970 - _14536.y;
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _14753 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14753 = 0.0;
                                                                                }
                                                                                if (_14757 < 0.0)
                                                                                {
                                                                                    _14754 = -_14757;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14754 = max(_14757 - _14753, 0.0);
                                                                                }
                                                                                float _14785 = _13970 - _14536.z;
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _14781 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14781 = 0.0;
                                                                                }
                                                                                if (_14785 < 0.0)
                                                                                {
                                                                                    _14782 = -_14785;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14782 = max(_14785 - _14781, 0.0);
                                                                                }
                                                                                float _14813 = _13970 - _14536.w;
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _14809 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14809 = 0.0;
                                                                                }
                                                                                if (_14813 < 0.0)
                                                                                {
                                                                                    _14810 = -_14813;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _14810 = max(_14813 - _14809, 0.0);
                                                                                }
                                                                                vec4 _14559 = clamp(vec4(_14570.x, _14609.x, _14648.x, _14687.x), vec4(_13963 * (-0.119999997317790985107421875)), vec4(1000.0 * _13968)) * (vec4(_14570.w, _14609.w, _14648.w, _14687.w) * vec4(clamp(2.0 - (_14726 * 2.5), 0.0, 1.0), clamp(2.0 - (_14754 * 2.5), 0.0, 1.0), clamp(2.0 - (_14782 * 2.5), 0.0, 1.0), clamp(2.0 - (_14810 * 2.5), 0.0, 1.0)));
                                                                                float _14562 = _14507.x;
                                                                                float _13998 = (-mix(mix(_14559.x, _14559.y, _14562), mix(_14559.z, _14559.w, _14562), _14507.y)) - _13995;
                                                                                if (_13998 <= 0.0)
                                                                                {
                                                                                    vec2 _13905 = _13899;
                                                                                    vec2 _13906 = _13993;
                                                                                    float _13902 = _13898;
                                                                                    float _13903 = _13995;
                                                                                    float _13904 = _13998;
                                                                                    int _13907 = 0;
                                                                                    SPIRV_CROSS_UNROLL
                                                                                    for (;;)
                                                                                    {
                                                                                        if (!(_13907 < 5))
                                                                                        {
                                                                                            break;
                                                                                        }
                                                                                        vec2 _14014 = (_13905 + _13906) * 0.5;
                                                                                        float _14015 = _13902;
                                                                                        float _14018 = (_14015 + _13903) * 0.5;
                                                                                        vec2 _14845 = (_14014 / vec2(gi.snow2.z)) - vec2(0.5);
                                                                                        ivec2 _14847 = ivec2(floor(_14845));
                                                                                        vec2 _14849 = _14845 - vec2(_14847);
                                                                                        {
                                                                                            int _14920 = int(gi.snow2.w);
                                                                                            ivec2 _14924 = _14847 - ivec2(gi.snow2.xy);
                                                                                            if (any(lessThan(_14924, ivec2(0))))
                                                                                            {
                                                                                                _14913 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14913 = any(greaterThanEqual(_14924, ivec2(_14920)));
                                                                                            }
                                                                                            if (_14913)
                                                                                            {
                                                                                                _14912 = vec4(0.0);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14912 = texelFetch(_22307, ivec3(((_14847 - ivec2(_14920) * (_14847 / ivec2(_14920))) + ivec2(_14920)) - ivec2(_14920) * (((_14847 - ivec2(_14920) * (_14847 / ivec2(_14920))) + ivec2(_14920)) / ivec2(_14920)), 0).xy, 0);
                                                                                            }
                                                                                        }
                                                                                        ivec2 _14851 = _14847 + ivec2(1, 0);
                                                                                        {
                                                                                            int _14959 = int(gi.snow2.w);
                                                                                            ivec2 _14963 = _14851 - ivec2(gi.snow2.xy);
                                                                                            if (any(lessThan(_14963, ivec2(0))))
                                                                                            {
                                                                                                _14952 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14952 = any(greaterThanEqual(_14963, ivec2(_14959)));
                                                                                            }
                                                                                            if (_14952)
                                                                                            {
                                                                                                _14951 = vec4(0.0);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14951 = texelFetch(_22307, ivec3(((_14851 - ivec2(_14959) * (_14851 / ivec2(_14959))) + ivec2(_14959)) - ivec2(_14959) * (((_14851 - ivec2(_14959) * (_14851 / ivec2(_14959))) + ivec2(_14959)) / ivec2(_14959)), 0).xy, 0);
                                                                                            }
                                                                                        }
                                                                                        ivec2 _14853 = _14847 + ivec2(0, 1);
                                                                                        {
                                                                                            int _14998 = int(gi.snow2.w);
                                                                                            ivec2 _15002 = _14853 - ivec2(gi.snow2.xy);
                                                                                            if (any(lessThan(_15002, ivec2(0))))
                                                                                            {
                                                                                                _14991 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14991 = any(greaterThanEqual(_15002, ivec2(_14998)));
                                                                                            }
                                                                                            if (_14991)
                                                                                            {
                                                                                                _14990 = vec4(0.0);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _14990 = texelFetch(_22307, ivec3(((_14853 - ivec2(_14998) * (_14853 / ivec2(_14998))) + ivec2(_14998)) - ivec2(_14998) * (((_14853 - ivec2(_14998) * (_14853 / ivec2(_14998))) + ivec2(_14998)) / ivec2(_14998)), 0).xy, 0);
                                                                                            }
                                                                                        }
                                                                                        ivec2 _14855 = _14847 + ivec2(1);
                                                                                        {
                                                                                            int _15037 = int(gi.snow2.w);
                                                                                            ivec2 _15041 = _14855 - ivec2(gi.snow2.xy);
                                                                                            if (any(lessThan(_15041, ivec2(0))))
                                                                                            {
                                                                                                _15030 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _15030 = any(greaterThanEqual(_15041, ivec2(_15037)));
                                                                                            }
                                                                                            if (_15030)
                                                                                            {
                                                                                                _15029 = vec4(0.0);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _15029 = texelFetch(_22307, ivec3(((_14855 - ivec2(_15037) * (_14855 / ivec2(_15037))) + ivec2(_15037)) - ivec2(_15037) * (((_14855 - ivec2(_15037) * (_14855 / ivec2(_15037))) + ivec2(_15037)) / ivec2(_15037)), 0).xy, 0);
                                                                                            }
                                                                                        }
                                                                                        vec4 _14878 = ((vec4(_14912.y, _14951.y, _14990.y, _15029.y) * 8.0) + vec4(_14912.z, _14951.z, _14990.z, _15029.z)) + vec4(gi.snow1.y);
                                                                                        float _15071 = _13970 - _14878.x;
                                                                                        if (gi.snow4.x > 0.0)
                                                                                        {
                                                                                            _15067 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15067 = 0.0;
                                                                                        }
                                                                                        if (_15071 < 0.0)
                                                                                        {
                                                                                            _15068 = -_15071;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15068 = max(_15071 - _15067, 0.0);
                                                                                        }
                                                                                        float _15099 = _13970 - _14878.y;
                                                                                        if (gi.snow4.x > 0.0)
                                                                                        {
                                                                                            _15095 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15095 = 0.0;
                                                                                        }
                                                                                        if (_15099 < 0.0)
                                                                                        {
                                                                                            _15096 = -_15099;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15096 = max(_15099 - _15095, 0.0);
                                                                                        }
                                                                                        float _15127 = _13970 - _14878.z;
                                                                                        if (gi.snow4.x > 0.0)
                                                                                        {
                                                                                            _15123 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15123 = 0.0;
                                                                                        }
                                                                                        if (_15127 < 0.0)
                                                                                        {
                                                                                            _15124 = -_15127;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15124 = max(_15127 - _15123, 0.0);
                                                                                        }
                                                                                        float _15155 = _13970 - _14878.w;
                                                                                        if (gi.snow4.x > 0.0)
                                                                                        {
                                                                                            _15151 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15151 = 0.0;
                                                                                        }
                                                                                        if (_15155 < 0.0)
                                                                                        {
                                                                                            _15152 = -_15155;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15152 = max(_15155 - _15151, 0.0);
                                                                                        }
                                                                                        vec4 _14901 = clamp(vec4(_14912.x, _14951.x, _14990.x, _15029.x), vec4(_13963 * (-0.119999997317790985107421875)), vec4(1000.0 * _13968)) * (vec4(_14912.w, _14951.w, _14990.w, _15029.w) * vec4(clamp(2.0 - (_15068 * 2.5), 0.0, 1.0), clamp(2.0 - (_15096 * 2.5), 0.0, 1.0), clamp(2.0 - (_15124 * 2.5), 0.0, 1.0), clamp(2.0 - (_15152 * 2.5), 0.0, 1.0)));
                                                                                        float _14904 = _14849.x;
                                                                                        float _14021 = (-mix(mix(_14901.x, _14901.y, _14904), mix(_14901.z, _14901.w, _14904), _14849.y)) - _14018;
                                                                                        if (_14021 > 0.0)
                                                                                        {
                                                                                            _13908 = _14014;
                                                                                            _13909 = _13906;
                                                                                            _13902 = _14018;
                                                                                            _13901 = _14021;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _13908 = _13905;
                                                                                            _13909 = _14014;
                                                                                            _13903 = _14018;
                                                                                            _13904 = _14021;
                                                                                        }
                                                                                        _13905 = _13908;
                                                                                        _13906 = _13909;
                                                                                        _13907++;
                                                                                        continue;
                                                                                    }
                                                                                    _13899 = mix(_13905, _13906, vec2(_13901 / max(_13901 - _13904, 9.9999997473787516355514526367188e-06)));
                                                                                    break;
                                                                                }
                                                                                _13899 = _13993;
                                                                                _13898 = _13995;
                                                                                _13901 = _13998;
                                                                                _13900++;
                                                                                continue;
                                                                            }
                                                                        }
                                                                        else
                                                                        {
                                                                            _13899 = _13946;
                                                                        }
                                                                        vec2 _15194 = (_13899 / vec2(gi.snow2.z)) - vec2(0.5);
                                                                        ivec2 _15196 = ivec2(floor(_15194));
                                                                        vec2 _15198 = _15194 - vec2(_15196);
                                                                        vec2 _15200 = vec2(1.0) - _15198;
                                                                        float _15201 = _15200.x;
                                                                        float _15204 = _15198.x;
                                                                        float _15205 = 3.0 * _15204;
                                                                        float _15206 = _15205 * _15204;
                                                                        vec4 _15222 = vec4((_15201 * _15201) * _15201, (_15204 * (_15206 - (6.0 * _15204))) + 4.0, ((((((-3.0) * _15204) * _15204) * _15204) + _15206) + _15205) + 1.0, (_15204 * _15204) * _15204) * vec4(0.16666667163372039794921875);
                                                                        float _15223 = _15200.y;
                                                                        float _15226 = _15198.y;
                                                                        float _15227 = 3.0 * _15226;
                                                                        float _15228 = _15227 * _15226;
                                                                        vec4 _15179 = vec4((_15223 * _15223) * _15223, (_15226 * (_15228 - (6.0 * _15226))) + 4.0, ((((((-3.0) * _15226) * _15226) * _15226) + _15228) + _15227) + 1.0, (_15226 * _15226) * _15226) * vec4(0.16666667163372039794921875);
                                                                        vec4 _15257 = vec4(((-0.5) * _15201) * _15201, _15204 * ((1.5 * _15204) - 2.0), ((((-1.5) * _15204) * _15204) + _15204) + 0.5, (0.5 * _15204) * _15204);
                                                                        vec4 _15180 = vec4(((-0.5) * _15223) * _15223, _15226 * ((1.5 * _15226) - 2.0), ((((-1.5) * _15226) * _15226) + _15226) + 0.5, (0.5 * _15226) * _15226);
                                                                        vec2 _15181 = vec2(0.0);
                                                                        int _15182 = 0;
                                                                        vec4 _15184;
                                                                        vec4 _15356;
                                                                        bool _15357;
                                                                        float _15394;
                                                                        float _15395;
                                                                        SPIRV_CROSS_UNROLL
                                                                        for (;;)
                                                                        {
                                                                            if (!(_15182 < 4))
                                                                            {
                                                                                break;
                                                                            }
                                                                            int _15185 = 0;
                                                                            SPIRV_CROSS_UNROLL
                                                                            for (;;)
                                                                            {
                                                                                if (!(_15185 < 4))
                                                                                {
                                                                                    break;
                                                                                }
                                                                                ivec2 _15292 = _15196 + ivec2(_15185 - 1, _15182 - 1);
                                                                                {
                                                                                    int _15364 = int(gi.snow2.w);
                                                                                    ivec2 _15368 = _15292 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_15368, ivec2(0))))
                                                                                    {
                                                                                        _15357 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15357 = any(greaterThanEqual(_15368, ivec2(_15364)));
                                                                                    }
                                                                                    if (_15357)
                                                                                    {
                                                                                        _15356 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15356 = texelFetch(_22307, ivec3(((_15292 - ivec2(_15364) * (_15292 / ivec2(_15364))) + ivec2(_15364)) - ivec2(_15364) * (((_15292 - ivec2(_15364) * (_15292 / ivec2(_15364))) + ivec2(_15364)) / ivec2(_15364)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                float _15398 = _13970 - (((_15356.y * 8.0) + _15356.z) + gi.snow1.y);
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _15394 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _15394 = 0.0;
                                                                                }
                                                                                if (_15398 < 0.0)
                                                                                {
                                                                                    _15395 = -_15398;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _15395 = max(_15398 - _15394, 0.0);
                                                                                }
                                                                                _15184[_15185] = (clamp(_15356.x, _13963 * (-0.119999997317790985107421875), 1000.0 * _13968) * _15356.w) * clamp(2.0 - (_15395 * 2.5), 0.0, 1.0);
                                                                                _15185++;
                                                                                continue;
                                                                            }
                                                                            vec2 _22257 = _15181;
                                                                            _22257.x = _22257.x + (dot(_15257, _15184) * _15179[_15182]);
                                                                            _22257.y = _22257.y + (dot(_15222, _15184) * _15180[_15182]);
                                                                            _15181 = _22257;
                                                                            _15182++;
                                                                            continue;
                                                                        }
                                                                        vec2 _13910 = _15181 / vec2(gi.snow2.z);
                                                                        vec2 _15439 = (_13899 / vec2(gi.snow2.z)) - vec2(0.5);
                                                                        ivec2 _15441 = ivec2(floor(_15439));
                                                                        vec2 _15443 = _15439 - vec2(_15441);
                                                                        vec2 _15445 = vec2(1.0) - _15443;
                                                                        float _15446 = _15445.x;
                                                                        float _15449 = _15443.x;
                                                                        float _15450 = 3.0 * _15449;
                                                                        float _15451 = _15450 * _15449;
                                                                        vec4 _15467 = vec4((_15446 * _15446) * _15446, (_15449 * (_15451 - (6.0 * _15449))) + 4.0, ((((((-3.0) * _15449) * _15449) * _15449) + _15451) + _15450) + 1.0, (_15449 * _15449) * _15449) * vec4(0.16666667163372039794921875);
                                                                        float _15468 = _15445.y;
                                                                        float _15471 = _15443.y;
                                                                        float _15472 = 3.0 * _15471;
                                                                        float _15473 = _15472 * _15471;
                                                                        vec4 _15424 = vec4((_15468 * _15468) * _15468, (_15471 * (_15473 - (6.0 * _15471))) + 4.0, ((((((-3.0) * _15471) * _15471) * _15471) + _15473) + _15472) + 1.0, (_15471 * _15471) * _15471) * vec4(0.16666667163372039794921875);
                                                                        int _15427 = 0;
                                                                        float _15428 = 0.0;
                                                                        vec4 _15429;
                                                                        vec4 _15601;
                                                                        bool _15602;
                                                                        float _15639;
                                                                        float _15640;
                                                                        SPIRV_CROSS_UNROLL
                                                                        for (;;)
                                                                        {
                                                                            if (!(_15427 < 4))
                                                                            {
                                                                                break;
                                                                            }
                                                                            int _15430 = 0;
                                                                            SPIRV_CROSS_UNROLL
                                                                            for (;;)
                                                                            {
                                                                                if (!(_15430 < 4))
                                                                                {
                                                                                    break;
                                                                                }
                                                                                ivec2 _15537 = _15441 + ivec2(_15430 - 1, _15427 - 1);
                                                                                {
                                                                                    int _15609 = int(gi.snow2.w);
                                                                                    ivec2 _15613 = _15537 - ivec2(gi.snow2.xy);
                                                                                    if (any(lessThan(_15613, ivec2(0))))
                                                                                    {
                                                                                        _15602 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15602 = any(greaterThanEqual(_15613, ivec2(_15609)));
                                                                                    }
                                                                                    if (_15602)
                                                                                    {
                                                                                        _15601 = vec4(0.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15601 = texelFetch(_22307, ivec3(((_15537 - ivec2(_15609) * (_15537 / ivec2(_15609))) + ivec2(_15609)) - ivec2(_15609) * (((_15537 - ivec2(_15609) * (_15537 / ivec2(_15609))) + ivec2(_15609)) / ivec2(_15609)), 0).xy, 0);
                                                                                    }
                                                                                }
                                                                                float _15643 = _13970 - (((_15601.y * 8.0) + _15601.z) + gi.snow1.y);
                                                                                if (gi.snow4.x > 0.0)
                                                                                {
                                                                                    _15639 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _15639 = 0.0;
                                                                                }
                                                                                if (_15643 < 0.0)
                                                                                {
                                                                                    _15640 = -_15643;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _15640 = max(_15643 - _15639, 0.0);
                                                                                }
                                                                                _15429[_15430] = (clamp(_15601.x, -100.0, 1000.0 * 1.0) * _15601.w) * clamp(2.0 - (_15640 * 2.5), 0.0, 1.0);
                                                                                _15430++;
                                                                                continue;
                                                                            }
                                                                            int _15567 = _15427;
                                                                            _15427++;
                                                                            _15428 += (dot(_15467, _15429) * _15424[_15567]);
                                                                            continue;
                                                                        }
                                                                        if (all(lessThan(abs(_13910), vec2(9.9999997473787516355514526367188e-05))))
                                                                        {
                                                                            _13896 = abs(_15428) < 9.9999997473787516355514526367188e-05;
                                                                        }
                                                                        else
                                                                        {
                                                                            _13896 = false;
                                                                        }
                                                                        if (_13896)
                                                                        {
                                                                            _20377 = _20393;
                                                                            _20378 = _20394;
                                                                            _20379 = _20395;
                                                                        }
                                                                        else
                                                                        {
                                                                            _20393 = normalize(mix(_3120, normalize(_3120 + vec3(-_13910, 0.0)), vec3(buried)));
                                                                            _20394 = clamp((-_15428) / max(0.100000001490116119384765625, gi.snow0.y * 0.60000002384185791015625), 0.0, 1.0) * buried;
                                                                            float _14090 = _1864.z;
                                                                            if (_14090 > 0.0199999995529651641845703125)
                                                                            {
                                                                                _13896 = _15428 < (-0.0040000001899898052215576171875);
                                                                            }
                                                                            else
                                                                            {
                                                                                _13896 = false;
                                                                            }
                                                                            if (_13896)
                                                                            {
                                                                                _13896 = _13897 < 1.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                _13896 = false;
                                                                            }
                                                                            if (_13896)
                                                                            {
                                                                                vec2 _14104 = _1864.xy;
                                                                                float _14105 = length(_14104);
                                                                                vec2 _14108 = _14104 / vec2(max(_14105, 9.9999997473787516355514526367188e-05));
                                                                                float _14110 = _14090 / max(_14105, 9.9999997473787516355514526367188e-05);
                                                                                float _14113 = max(gi.snow2.z * 1.5, _15428 * (-0.3499999940395355224609375));
                                                                                _13898 = 1.0;
                                                                                _13900 = 1;
                                                                                vec4 _15742;
                                                                                bool _15743;
                                                                                vec4 _15781;
                                                                                bool _15782;
                                                                                vec4 _15820;
                                                                                bool _15821;
                                                                                vec4 _15859;
                                                                                bool _15860;
                                                                                float _15897;
                                                                                float _15898;
                                                                                float _15925;
                                                                                float _15926;
                                                                                float _15953;
                                                                                float _15954;
                                                                                float _15981;
                                                                                float _15982;
                                                                                SPIRV_CROSS_LOOP
                                                                                for (;;)
                                                                                {
                                                                                    if (!(_13900 <= 6))
                                                                                    {
                                                                                        break;
                                                                                    }
                                                                                    float _14124 = float(_13900) * _14113;
                                                                                    vec2 _15675 = ((_13899 + (_14108 * _14124)) / vec2(gi.snow2.z)) - vec2(0.5);
                                                                                    ivec2 _15677 = ivec2(floor(_15675));
                                                                                    vec2 _15679 = _15675 - vec2(_15677);
                                                                                    {
                                                                                        int _15750 = int(gi.snow2.w);
                                                                                        ivec2 _15754 = _15677 - ivec2(gi.snow2.xy);
                                                                                        if (any(lessThan(_15754, ivec2(0))))
                                                                                        {
                                                                                            _15743 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15743 = any(greaterThanEqual(_15754, ivec2(_15750)));
                                                                                        }
                                                                                        if (_15743)
                                                                                        {
                                                                                            _15742 = vec4(0.0);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15742 = texelFetch(_22307, ivec3(((_15677 - ivec2(_15750) * (_15677 / ivec2(_15750))) + ivec2(_15750)) - ivec2(_15750) * (((_15677 - ivec2(_15750) * (_15677 / ivec2(_15750))) + ivec2(_15750)) / ivec2(_15750)), 0).xy, 0);
                                                                                        }
                                                                                    }
                                                                                    ivec2 _15681 = _15677 + ivec2(1, 0);
                                                                                    {
                                                                                        int _15789 = int(gi.snow2.w);
                                                                                        ivec2 _15793 = _15681 - ivec2(gi.snow2.xy);
                                                                                        if (any(lessThan(_15793, ivec2(0))))
                                                                                        {
                                                                                            _15782 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15782 = any(greaterThanEqual(_15793, ivec2(_15789)));
                                                                                        }
                                                                                        if (_15782)
                                                                                        {
                                                                                            _15781 = vec4(0.0);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15781 = texelFetch(_22307, ivec3(((_15681 - ivec2(_15789) * (_15681 / ivec2(_15789))) + ivec2(_15789)) - ivec2(_15789) * (((_15681 - ivec2(_15789) * (_15681 / ivec2(_15789))) + ivec2(_15789)) / ivec2(_15789)), 0).xy, 0);
                                                                                        }
                                                                                    }
                                                                                    ivec2 _15683 = _15677 + ivec2(0, 1);
                                                                                    {
                                                                                        int _15828 = int(gi.snow2.w);
                                                                                        ivec2 _15832 = _15683 - ivec2(gi.snow2.xy);
                                                                                        if (any(lessThan(_15832, ivec2(0))))
                                                                                        {
                                                                                            _15821 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15821 = any(greaterThanEqual(_15832, ivec2(_15828)));
                                                                                        }
                                                                                        if (_15821)
                                                                                        {
                                                                                            _15820 = vec4(0.0);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15820 = texelFetch(_22307, ivec3(((_15683 - ivec2(_15828) * (_15683 / ivec2(_15828))) + ivec2(_15828)) - ivec2(_15828) * (((_15683 - ivec2(_15828) * (_15683 / ivec2(_15828))) + ivec2(_15828)) / ivec2(_15828)), 0).xy, 0);
                                                                                        }
                                                                                    }
                                                                                    ivec2 _15685 = _15677 + ivec2(1);
                                                                                    {
                                                                                        int _15867 = int(gi.snow2.w);
                                                                                        ivec2 _15871 = _15685 - ivec2(gi.snow2.xy);
                                                                                        if (any(lessThan(_15871, ivec2(0))))
                                                                                        {
                                                                                            _15860 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15860 = any(greaterThanEqual(_15871, ivec2(_15867)));
                                                                                        }
                                                                                        if (_15860)
                                                                                        {
                                                                                            _15859 = vec4(0.0);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _15859 = texelFetch(_22307, ivec3(((_15685 - ivec2(_15867) * (_15685 / ivec2(_15867))) + ivec2(_15867)) - ivec2(_15867) * (((_15685 - ivec2(_15867) * (_15685 / ivec2(_15867))) + ivec2(_15867)) / ivec2(_15867)), 0).xy, 0);
                                                                                        }
                                                                                    }
                                                                                    vec4 _15708 = ((vec4(_15742.y, _15781.y, _15820.y, _15859.y) * 8.0) + vec4(_15742.z, _15781.z, _15820.z, _15859.z)) + vec4(gi.snow1.y);
                                                                                    float _15901 = _13970 - _15708.x;
                                                                                    if (gi.snow4.x > 0.0)
                                                                                    {
                                                                                        _15897 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15897 = 0.0;
                                                                                    }
                                                                                    if (_15901 < 0.0)
                                                                                    {
                                                                                        _15898 = -_15901;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15898 = max(_15901 - _15897, 0.0);
                                                                                    }
                                                                                    float _15929 = _13970 - _15708.y;
                                                                                    if (gi.snow4.x > 0.0)
                                                                                    {
                                                                                        _15925 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15925 = 0.0;
                                                                                    }
                                                                                    if (_15929 < 0.0)
                                                                                    {
                                                                                        _15926 = -_15929;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15926 = max(_15929 - _15925, 0.0);
                                                                                    }
                                                                                    float _15957 = _13970 - _15708.z;
                                                                                    if (gi.snow4.x > 0.0)
                                                                                    {
                                                                                        _15953 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15953 = 0.0;
                                                                                    }
                                                                                    if (_15957 < 0.0)
                                                                                    {
                                                                                        _15954 = -_15957;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15954 = max(_15957 - _15953, 0.0);
                                                                                    }
                                                                                    float _15985 = _13970 - _15708.w;
                                                                                    if (gi.snow4.x > 0.0)
                                                                                    {
                                                                                        _15981 = gi.snow0.y + 0.100000001490116119384765625;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15981 = 0.0;
                                                                                    }
                                                                                    if (_15985 < 0.0)
                                                                                    {
                                                                                        _15982 = -_15985;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _15982 = max(_15985 - _15981, 0.0);
                                                                                    }
                                                                                    vec4 _15731 = clamp(vec4(_15742.x, _15781.x, _15820.x, _15859.x), vec4(-100.0), vec4(1000.0 * 1.0)) * (vec4(_15742.w, _15781.w, _15820.w, _15859.w) * vec4(clamp(2.0 - (_15898 * 2.5), 0.0, 1.0), clamp(2.0 - (_15926 * 2.5), 0.0, 1.0), clamp(2.0 - (_15954 * 2.5), 0.0, 1.0), clamp(2.0 - (_15982 * 2.5), 0.0, 1.0)));
                                                                                    float _15734 = _15679.x;
                                                                                    _13898 = min(_13898, clamp((((_15428 + (_14110 * _14124)) - mix(mix(_15731.x, _15731.y, _15734), mix(_15731.z, _15731.w, _15734), _15679.y)) / (0.00999999977648258209228515625 + (_14124 * 0.039999999105930328369140625))) + 0.5, 0.0, 1.0));
                                                                                    _13900++;
                                                                                    continue;
                                                                                }
                                                                                _20395 = mix(1.0, mix(0.5, 1.0, _13898), buried * _13963);
                                                                            }
                                                                            _20377 = _20393;
                                                                            _20378 = _20394;
                                                                            _20379 = _20395;
                                                                        }
                                                                    }
                                                                }
                                                                _21498 = _20378;
                                                                _21499 = _20379;
                                                                normal = _20377;
                                                                albedo = mix(albedo, vec3(0.800000011920928955078125) * (1.0 - (0.0500000007450580596923828125 * _20378)), _3118);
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
                                                                entryPointParam_fragmentMain = vec4(buried, buried * (1.0 - clamp(_21498 * 4.0, 0.0, 1.0)), buried * visibility, 1.0);
                                                            }
                                                            else
                                                            {
                                                                vec3 flashDir;
                                                                vec3 _16010;
                                                                {
                                                                    flashDir = vec3(0.0, 0.0, 1.0);
                                                                    if (!(gi.flashlight.position.w > 0.0))
                                                                    {
                                                                        _16010 = vec3(0.0);
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _16011;
                                                                        vec3 _16048;
                                                                        {
                                                                            vec3 _16058 = _10878 - gi.flashlight.position.xyz;
                                                                            float _16059 = dot(_16058, _16058);
                                                                            float _16061 = sqrt(max(_16059, 9.9999999392252902907785028219223e-09));
                                                                            float _16012 = _16061;
                                                                            _16011 = (-_16058) / vec3(_16061);
                                                                            bool _16049;
                                                                            if (gi.flashlight.position.w <= 0.0)
                                                                            {
                                                                                _16049 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _16049 = _16012 >= gi.flashlight.position.w;
                                                                            }
                                                                            if (_16049)
                                                                            {
                                                                                _16048 = vec3(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                vec3 _16076 = -_16011;
                                                                                float _16115;
                                                                                {
                                                                                    float _16125 = dot(gi.flashlight.axis.xyz, _16076);
                                                                                    bool _16116;
                                                                                    if (_16125 <= gi.flashlight.axis.w)
                                                                                    {
                                                                                        _16116 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _16116 = _16125 <= 0.0;
                                                                                    }
                                                                                    if (_16116)
                                                                                    {
                                                                                        _16115 = 0.0;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        float _16144 = (sqrt(max(1.0 - (_16125 * _16125), 0.0)) / _16125) / max(gi.flashlight.cone.x, 9.9999997473787516355514526367188e-05);
                                                                                        float _16156 = _16144 - 0.86000001430511474609375;
                                                                                        vec3 _16168 = cross(gi.flashlight.up.xyz, gi.flashlight.axis.xyz);
                                                                                        float _16169 = length(_16168);
                                                                                        vec3 _16117;
                                                                                        if (_16169 > 9.9999997473787516355514526367188e-05)
                                                                                        {
                                                                                            _16117 = _16168 / vec3(_16169);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _16117 = vec3(1.0, 0.0, 0.0);
                                                                                        }
                                                                                        float _16182 = atan(dot(_16076, cross(gi.flashlight.axis.xyz, _16117)), dot(_16076, _16117) + 9.9999999747524270787835121154785e-07);
                                                                                        _16115 = max(((((0.550000011920928955078125 * exp(-((_16144 * _16144) / max((0.300000011920928955078125 * gi.flashlight.cone.y) * gi.flashlight.cone.y, 9.9999997473787516355514526367188e-05)))) + (0.449999988079071044921875 * (1.0 - smoothstep(gi.flashlight.cone.y, 1.0, _16144)))) + (0.070000000298023223876953125 * exp((_16156 * _16156) * (-249.9999847412109375)))) * ((1.0 + ((0.04500000178813934326171875 * _16144) * sin((5.0 * _16182) + 1.2999999523162841796875))) + (0.02999999932944774627685546875 * sin((33.0 * _16144) + (2.0 * _16182))))) + ((1.0 - smoothstep(1.0, gi.flashlight.cone.z, _16144)) * gi.flashlight.cone.w), 0.0);
                                                                                    }
                                                                                }
                                                                                if (_16115 <= 0.0)
                                                                                {
                                                                                    _16048 = vec3(0.0);
                                                                                }
                                                                                else
                                                                                {
                                                                                    float _16082 = _16059 / (gi.flashlight.position.w * gi.flashlight.position.w);
                                                                                    float _16085 = clamp(1.0 - (_16082 * _16082), 0.0, 1.0);
                                                                                    if (true)
                                                                                    {
                                                                                        _16049 = _16012 > 5.0;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _16049 = false;
                                                                                    }
                                                                                    float _16050;
                                                                                    if (_16049)
                                                                                    {
                                                                                        _16050 = pow(_16012 * 0.20000000298023223876953125, gi.flashlight.control.z);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _16050 = 1.0;
                                                                                    }
                                                                                    _16048 = gi.flashlight.colour.xyz * (((_16115 * (_16085 * _16085)) * _16050) / max(_16059, gi.flashlight.colour.w));
                                                                                }
                                                                            }
                                                                        }
                                                                        if (all(lessThanEqual(_16048, vec3(0.0))))
                                                                        {
                                                                            _16010 = vec3(0.0);
                                                                        }
                                                                        else
                                                                        {
                                                                            vec3 _16031 = normalize((vec4(_16011, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz);
                                                                            flashDir = _16031;
                                                                            if (dot(normal, _16031) <= 0.0)
                                                                            {
                                                                                _16010 = vec3(0.0);
                                                                            }
                                                                            else
                                                                            {
                                                                                float _16206;
                                                                                {
                                                                                    if (gi.flashlight.control.x <= 0.5)
                                                                                    {
                                                                                        _16206 = 1.0;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _16206 = clamp(texelFetch(_22298, ivec3(ivec2(gl_FragCoord.xy), 0).xy, 0).x, 0.0, 1.0);
                                                                                    }
                                                                                }
                                                                                _16010 = _16048 * _16206;
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                vec3 flashDiffuse = (albedo * _16010) * max(dot(normal, flashDir), 0.0);
                                                                if (model == 0)
                                                                {
                                                                    vec3 _4180 = (albedo * baked) + flashDiffuse;
                                                                    vec3 _16229;
                                                                    {
                                                                        if (gi.fog.z <= 0.0)
                                                                        {
                                                                            _16229 = _4180;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec4 _16259 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((_10878.z * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                            _16229 = (_4180 * _16259.w) + _16259.xyz;
                                                                        }
                                                                    }
                                                                    entryPointParam_fragmentMain = vec4(_16229, 1.0);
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
                                                                            visibility = textureLod(_22314, input_uv, 0.0).x;
                                                                        }
                                                                        else
                                                                        {
                                                                            _16267 = false;
                                                                            float _16268;
                                                                            {
                                                                                int _16281 = int(gi.shadowConfig.x + 0.5);
                                                                                if (_16281 <= 0)
                                                                                {
                                                                                    _16267 = true;
                                                                                    _16268 = 1.0;
                                                                                }
                                                                                else
                                                                                {
                                                                                    float _16288 = max(gi.probeSky.w, 1.0);
                                                                                    vec3 _16293 = (vec4(_10878, 1.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz;
                                                                                    int _16269 = 0;
                                                                                    bool _16270;
                                                                                    float _16271;
                                                                                    float _16272;
                                                                                    bool _16273;
                                                                                    float _16369;
                                                                                    float _16377;
                                                                                    float _16552;
                                                                                    int _16553;
                                                                                    float _16554;
                                                                                    float _16667;
                                                                                    float _16675;
                                                                                    float _16850;
                                                                                    int _16851;
                                                                                    float _16852;
                                                                                    for (;;)
                                                                                    {
                                                                                        bool _16296_ladder_break = false;
                                                                                        {
                                                                                            if (!(_16269 < 4))
                                                                                            {
                                                                                                _16296_ladder_break = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                if (_16269 >= _16281)
                                                                                                {
                                                                                                    _16296_ladder_break = true;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    float _16306 = _10878.z;
                                                                                                    if (!(_16306 > gi.cascadeSplits[_16269]))
                                                                                                    {
                                                                                                        {
                                                                                                            float _16403 = (2.0 * gi.shadowConfig.w) / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16269])[0].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16269])[1].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16269])[2].x)), 9.9999999747524270787835121154785e-07);
                                                                                                            float _16405 = 2.0 / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16269])[0].z, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16269])[1].z, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16269])[2].z)), 9.9999999747524270787835121154785e-07);
                                                                                                            vec4 _16412 = vec4(_16293 + (normal * (gi.shadowConfig.z * _16403)), 1.0) * spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16269]);
                                                                                                            vec3 _16416 = _16412.xyz / vec3(_16412.w);
                                                                                                            bool _16420 = all(lessThanEqual(abs(_16416.xy), vec2(1.0)));
                                                                                                            _16270 = _16420;
                                                                                                            if (!_16420)
                                                                                                            {
                                                                                                                _16369 = 1.0;
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                float _16431 = ((_16416.z * 0.5) + 0.5) - ((gi.shadowConfig.y * _16403) / _16405);
                                                                                                                float _16450 = max((_16288 * ((2.0 * gi.shadowConfig.w) / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[0].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[1].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[2].x)), 9.9999999747524270787835121154785e-07))) / max(_16403, 9.9999999747524270787835121154785e-07), 1.0);
                                                                                                                vec2 _16457 = vec2((_16416.x * 0.5) + 0.5, 0.5 - (_16416.y * 0.5));
                                                                                                                uvec3 _16459 = uvec3(textureSize(_22310, 0));
                                                                                                                ivec2 _16467 = ivec2(int(_16459.x), int(_16459.y));
                                                                                                                float _16470 = clamp(0.140399992465972900390625 / max(_16403, 9.9999999747524270787835121154785e-07), 2.0, 16.0);
                                                                                                                float _16473 = fract(52.98291778564453125 * fract(dot(gl_FragCoord.xy + vec2(7.0, 3.0), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                                                                float _16474 = sin(_16473);
                                                                                                                float _16475 = cos(_16473);
                                                                                                                int _16373 = 0;
                                                                                                                float _16374 = 0.0;
                                                                                                                float _16375 = 0.0;
                                                                                                                for (;;)
                                                                                                                {
                                                                                                                    if (!(_16373 < 12))
                                                                                                                    {
                                                                                                                        break;
                                                                                                                    }
                                                                                                                    vec4 _16510 = texelFetch(_22310, ivec4(clamp(ivec2((_16457 + (vec2((_4457_frag[_16373].x * _16475) - (_4457_frag[_16373].y * _16474), (_4457_frag[_16373].x * _16474) + (_4457_frag[_16373].y * _16475)) * (_16470 * gi.shadowConfig.w))) * vec2(_16467)), ivec2(0), _16467 - ivec2(1)), _16269, 0).xyz, 0);
                                                                                                                    float _16511 = _16510.x;
                                                                                                                    if (_16511 < _16431)
                                                                                                                    {
                                                                                                                        _16374 += (_16431 - _16511);
                                                                                                                        _16375 += 1.0;
                                                                                                                    }
                                                                                                                    _16373++;
                                                                                                                    continue;
                                                                                                                }
                                                                                                                if (_16375 > 0.0)
                                                                                                                {
                                                                                                                    _16377 = clamp(max(_16450, (((_16374 / _16375) * _16405) * 0.0046799997799098491668701171875) / max(_16403, 9.9999999747524270787835121154785e-07)), 1.0, 24.0);
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    _16377 = _16450;
                                                                                                                }
                                                                                                                vec3 _16540 = vec3(_16457, _16431);
                                                                                                                {
                                                                                                                    if (_16377 <= 1.5)
                                                                                                                    {
                                                                                                                        _16553 = -1;
                                                                                                                        _16554 = 0.0;
                                                                                                                        for (;;)
                                                                                                                        {
                                                                                                                            if (!(_16553 <= 1))
                                                                                                                            {
                                                                                                                                break;
                                                                                                                            }
                                                                                                                            int _16555 = -1;
                                                                                                                            for (;;)
                                                                                                                            {
                                                                                                                                if (!(_16555 <= 1))
                                                                                                                                {
                                                                                                                                    break;
                                                                                                                                }
                                                                                                                                int _16582 = _16555;
                                                                                                                                _16555++;
                                                                                                                                _16554 += spvShadowLod0(_22312, vec4(vec3(_16540.xy + (vec2(float(_16582), float(_16553)) * gi.shadowConfig.w), float(_16269)), _16431));
                                                                                                                                continue;
                                                                                                                            }
                                                                                                                            _16553++;
                                                                                                                            continue;
                                                                                                                        }
                                                                                                                        _16552 = _16554 * 0.111111111938953399658203125;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        float _16614 = fract(52.98291778564453125 * fract(dot(gl_FragCoord.xy, vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                                                                        float _16615 = sin(_16614);
                                                                                                                        float _16616 = cos(_16614);
                                                                                                                        float _16617 = _16377 * gi.shadowConfig.w;
                                                                                                                        _16553 = 0;
                                                                                                                        _16554 = 0.0;
                                                                                                                        for (;;)
                                                                                                                        {
                                                                                                                            if (!(_16553 < 12))
                                                                                                                            {
                                                                                                                                break;
                                                                                                                            }
                                                                                                                            int _16626 = _16553;
                                                                                                                            _16553++;
                                                                                                                            _16554 += spvShadowLod0(_22312, vec4(vec3(_16540.xy + (vec2((_4457_frag[_16626].x * _16616) - (_4457_frag[_16626].y * _16615), (_4457_frag[_16626].x * _16615) + (_4457_frag[_16626].y * _16616)) * _16617), float(_16269)), _16431));
                                                                                                                            continue;
                                                                                                                        }
                                                                                                                        _16552 = _16554 * 0.083333335816860198974609375;
                                                                                                                    }
                                                                                                                }
                                                                                                                _16369 = _16552;
                                                                                                            }
                                                                                                        }
                                                                                                        if (!(!_16270))
                                                                                                        {
                                                                                                            if (_16269 == 0)
                                                                                                            {
                                                                                                                _16271 = 0.0;
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                _16271 = gi.cascadeSplits[_16269 - 1];
                                                                                                            }
                                                                                                            float _16330 = _16271;
                                                                                                            float _16333 = max((gi.cascadeSplits[_16269] - _16330) * 0.100000001490116119384765625, 0.001000000047497451305389404296875);
                                                                                                            float _16338 = clamp((_16306 - (gi.cascadeSplits[_16269] - _16333)) / _16333, 0.0, 1.0);
                                                                                                            if (_16338 > 0.0)
                                                                                                            {
                                                                                                                int _16343 = _16269 + 1;
                                                                                                                if (_16343 < _16281)
                                                                                                                {
                                                                                                                    {
                                                                                                                        float _16701 = (2.0 * gi.shadowConfig.w) / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16343])[0].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16343])[1].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16343])[2].x)), 9.9999999747524270787835121154785e-07);
                                                                                                                        float _16703 = 2.0 / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16343])[0].z, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16343])[1].z, spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16343])[2].z)), 9.9999999747524270787835121154785e-07);
                                                                                                                        vec4 _16710 = vec4(_16293 + (normal * (gi.shadowConfig.z * _16701)), 1.0) * spvWorkaroundRowMajor(gi.cascadeMatrix.data[_16343]);
                                                                                                                        vec3 _16714 = _16710.xyz / vec3(_16710.w);
                                                                                                                        bool _16718 = all(lessThanEqual(abs(_16714.xy), vec2(1.0)));
                                                                                                                        _16273 = _16718;
                                                                                                                        if (!_16718)
                                                                                                                        {
                                                                                                                            _16667 = 1.0;
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            float _16729 = ((_16714.z * 0.5) + 0.5) - ((gi.shadowConfig.y * _16701) / _16703);
                                                                                                                            float _16748 = max((_16288 * ((2.0 * gi.shadowConfig.w) / max(length(vec3(spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[0].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[1].x, spvWorkaroundRowMajor(gi.cascadeMatrix.data[0])[2].x)), 9.9999999747524270787835121154785e-07))) / max(_16701, 9.9999999747524270787835121154785e-07), 1.0);
                                                                                                                            vec2 _16755 = vec2((_16714.x * 0.5) + 0.5, 0.5 - (_16714.y * 0.5));
                                                                                                                            uvec3 _16757 = uvec3(textureSize(_22310, 0));
                                                                                                                            ivec2 _16765 = ivec2(int(_16757.x), int(_16757.y));
                                                                                                                            float _16768 = clamp(0.140399992465972900390625 / max(_16701, 9.9999999747524270787835121154785e-07), 2.0, 16.0);
                                                                                                                            float _16771 = fract(52.98291778564453125 * fract(dot(gl_FragCoord.xy + vec2(7.0, 3.0), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                                                                            float _16772 = sin(_16771);
                                                                                                                            float _16773 = cos(_16771);
                                                                                                                            int _16671 = 0;
                                                                                                                            float _16672 = 0.0;
                                                                                                                            float _16673 = 0.0;
                                                                                                                            for (;;)
                                                                                                                            {
                                                                                                                                if (!(_16671 < 12))
                                                                                                                                {
                                                                                                                                    break;
                                                                                                                                }
                                                                                                                                vec4 _16808 = texelFetch(_22310, ivec4(clamp(ivec2((_16755 + (vec2((_4457_frag[_16671].x * _16773) - (_4457_frag[_16671].y * _16772), (_4457_frag[_16671].x * _16772) + (_4457_frag[_16671].y * _16773)) * (_16768 * gi.shadowConfig.w))) * vec2(_16765)), ivec2(0), _16765 - ivec2(1)), _16343, 0).xyz, 0);
                                                                                                                                float _16809 = _16808.x;
                                                                                                                                if (_16809 < _16729)
                                                                                                                                {
                                                                                                                                    _16672 += (_16729 - _16809);
                                                                                                                                    _16673 += 1.0;
                                                                                                                                }
                                                                                                                                _16671++;
                                                                                                                                continue;
                                                                                                                            }
                                                                                                                            if (_16673 > 0.0)
                                                                                                                            {
                                                                                                                                _16675 = clamp(max(_16748, (((_16672 / _16673) * _16703) * 0.0046799997799098491668701171875) / max(_16701, 9.9999999747524270787835121154785e-07)), 1.0, 24.0);
                                                                                                                            }
                                                                                                                            else
                                                                                                                            {
                                                                                                                                _16675 = _16748;
                                                                                                                            }
                                                                                                                            vec3 _16838 = vec3(_16755, _16729);
                                                                                                                            {
                                                                                                                                if (_16675 <= 1.5)
                                                                                                                                {
                                                                                                                                    _16851 = -1;
                                                                                                                                    _16852 = 0.0;
                                                                                                                                    for (;;)
                                                                                                                                    {
                                                                                                                                        if (!(_16851 <= 1))
                                                                                                                                        {
                                                                                                                                            break;
                                                                                                                                        }
                                                                                                                                        int _16853 = -1;
                                                                                                                                        for (;;)
                                                                                                                                        {
                                                                                                                                            if (!(_16853 <= 1))
                                                                                                                                            {
                                                                                                                                                break;
                                                                                                                                            }
                                                                                                                                            int _16880 = _16853;
                                                                                                                                            _16853++;
                                                                                                                                            _16852 += spvShadowLod0(_22312, vec4(vec3(_16838.xy + (vec2(float(_16880), float(_16851)) * gi.shadowConfig.w), float(_16343)), _16729));
                                                                                                                                            continue;
                                                                                                                                        }
                                                                                                                                        _16851++;
                                                                                                                                        continue;
                                                                                                                                    }
                                                                                                                                    _16850 = _16852 * 0.111111111938953399658203125;
                                                                                                                                }
                                                                                                                                else
                                                                                                                                {
                                                                                                                                    float _16912 = fract(52.98291778564453125 * fract(dot(gl_FragCoord.xy, vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                                                                                    float _16913 = sin(_16912);
                                                                                                                                    float _16914 = cos(_16912);
                                                                                                                                    float _16915 = _16675 * gi.shadowConfig.w;
                                                                                                                                    _16851 = 0;
                                                                                                                                    _16852 = 0.0;
                                                                                                                                    for (;;)
                                                                                                                                    {
                                                                                                                                        if (!(_16851 < 12))
                                                                                                                                        {
                                                                                                                                            break;
                                                                                                                                        }
                                                                                                                                        int _16924 = _16851;
                                                                                                                                        _16851++;
                                                                                                                                        _16852 += spvShadowLod0(_22312, vec4(vec3(_16838.xy + (vec2((_4457_frag[_16924].x * _16914) - (_4457_frag[_16924].y * _16913), (_4457_frag[_16924].x * _16913) + (_4457_frag[_16924].y * _16914)) * _16915), float(_16343)), _16729));
                                                                                                                                        continue;
                                                                                                                                    }
                                                                                                                                    _16850 = _16852 * 0.083333335816860198974609375;
                                                                                                                                }
                                                                                                                            }
                                                                                                                            _16667 = _16850;
                                                                                                                        }
                                                                                                                    }
                                                                                                                    if (_16273)
                                                                                                                    {
                                                                                                                        _16271 = _16667;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        _16271 = 1.0;
                                                                                                                    }
                                                                                                                    _16272 = _16271;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    _16272 = 1.0;
                                                                                                                }
                                                                                                                _16272 = mix(_16369, _16272, _16338);
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                _16272 = _16369;
                                                                                                            }
                                                                                                            _16267 = true;
                                                                                                            _16268 = _16272;
                                                                                                            _16296_ladder_break = true;
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                        if (_16296_ladder_break)
                                                                                        {
                                                                                            break;
                                                                                        }
                                                                                        _16269++;
                                                                                        continue;
                                                                                    }
                                                                                    if (!(_16267))
                                                                                    {
                                                                                        _16267 = true;
                                                                                        _16268 = 1.0;
                                                                                    }
                                                                                }
                                                                            }
                                                                            if (_16268 > 0.0)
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
                                                                                _16964 = false;
                                                                                float _16965;
                                                                                {
                                                                                    bool _16966;
                                                                                    if (gi.camera.w <= 0.0)
                                                                                    {
                                                                                        _16966 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _16966 = _4776.z <= (-0.999000012874603271484375);
                                                                                    }
                                                                                    if (_16966)
                                                                                    {
                                                                                        _16964 = true;
                                                                                        _16965 = 1.0;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        uvec2 _16985 = uvec2(textureSize(_22279, 0));
                                                                                        vec2 _16992 = vec2(float(_16985.x), float(_16985.y));
                                                                                        vec3 _16994 = _4776.xyz * (gi.camera.w * 0.083333335816860198974609375);
                                                                                        float _16999 = _10878.z;
                                                                                        float _17001 = max(0.300000011920928955078125, 0.0199999995529651641845703125 * _16999);
                                                                                        float _17003 = 0.00999999977648258209228515625 + (0.00200000009499490261077880859375 * _16999);
                                                                                        int _16969 = 0;
                                                                                        vec3 _16970 = _10878 + (_16994 * fract(52.98291778564453125 * fract(dot(gl_FragCoord.xy + vec2(17.0, 31.0), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))));
                                                                                        bool _16971;
                                                                                        for (;;)
                                                                                        {
                                                                                            vec3 _17013;
                                                                                            bool _17006_ladder_break = false;
                                                                                            {
                                                                                                if (!(_16969 < 12))
                                                                                                {
                                                                                                    _17006_ladder_break = true;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _17013 = _16970 + _16994;
                                                                                                    if (_17013.z <= gi.unproject.z)
                                                                                                    {
                                                                                                        _17006_ladder_break = true;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        vec2 _17035 = vec2(0.5 + (((0.5 * _17013.x) * gi.unproject.x) / _17013.z), 0.5 - (((0.5 * _17013.y) * gi.unproject.y) / _17013.z));
                                                                                                        if (any(lessThan(_17035, vec2(0.0))))
                                                                                                        {
                                                                                                            _16966 = true;
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            _16966 = any(greaterThan(_17035, vec2(1.0)));
                                                                                                        }
                                                                                                        if (_16966)
                                                                                                        {
                                                                                                            _17006_ladder_break = true;
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            vec4 _17051 = texelFetch(_22279, ivec3(ivec2(_17035 * _16992), 0).xy, 0);
                                                                                                            float _17052 = _17051.x;
                                                                                                            if (!(_17052 <= 0.0))
                                                                                                            {
                                                                                                                float _17057 = _17013.z - (((2.0 * gi.unproject.z) * gi.unproject.w) / ((gi.unproject.w + gi.unproject.z) - ((1.0 - (2.0 * _17052)) * (gi.unproject.w - gi.unproject.z))));
                                                                                                                if (_17057 > _17003)
                                                                                                                {
                                                                                                                    _16971 = _17057 < _17001;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    _16971 = false;
                                                                                                                }
                                                                                                                if (_16971)
                                                                                                                {
                                                                                                                    _16964 = true;
                                                                                                                    _16965 = float(_16969) * 0.083333335816860198974609375;
                                                                                                                    _17006_ladder_break = true;
                                                                                                                }
                                                                                                            }
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                            if (_17006_ladder_break)
                                                                                            {
                                                                                                break;
                                                                                            }
                                                                                            _16969++;
                                                                                            _16970 = _17013;
                                                                                            continue;
                                                                                        }
                                                                                        if (!(_16964))
                                                                                        {
                                                                                            _16964 = true;
                                                                                            _16965 = 1.0;
                                                                                        }
                                                                                    }
                                                                                }
                                                                                visibility = _16268 * _16965;
                                                                            }
                                                                            else
                                                                            {
                                                                                visibility = _16268;
                                                                            }
                                                                        }
                                                                    }
                                                                    else
                                                                    {
                                                                        visibility = 1.0;
                                                                    }
                                                                    float visibility_1 = visibility * _21499;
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
                                                                            vec3 _17102;
                                                                            {
                                                                                if (gi.fog.z <= 0.0)
                                                                                {
                                                                                    _17102 = _4996;
                                                                                }
                                                                                else
                                                                                {
                                                                                    vec4 _17132 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((_10878.z * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                    _17102 = (_4996 * _17132.w) + _17132.xyz;
                                                                                }
                                                                            }
                                                                            entryPointParam_fragmentMain = vec4(_17102, 1.0);
                                                                        }
                                                                        else
                                                                        {
                                                                            float _5006 = buried;
                                                                            float _5007 = mix(_7550.x, 0.0, _5006);
                                                                            float _5009 = mix(_7550.y, 0.5, _5006);
                                                                            float roughness = mix(_7550.z, 0.88999998569488525390625, _5006);
                                                                            vec3 _5019 = normalize(-(vec4(_10878, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz);
                                                                            vec3 worldRayToPixel = -_5019;
                                                                            float waterMask = 0.0;
                                                                            float waterReflectance = 0.0;
                                                                            if (gi.wetness0.x > 0.0)
                                                                            {
                                                                                lampGridded = !((int((_7550.w * 255.0) + 0.5) & 16) != 0);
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
                                                                                    float _17219 = max(gi.wetness0.x, 0.0);
                                                                                    bool _17157;
                                                                                    if (_17219 <= 0.0)
                                                                                    {
                                                                                        _17157 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        bool _17241;
                                                                                        {
                                                                                            ivec2 _17314 = ivec2(floor(((_5061.xy + gi.camera.xy) - gi.shelterMap0.xy) * gi.shelterMap0.z));
                                                                                            vec2 _20295 = gi.shelterMap2.xy;
                                                                                            bool _17315;
                                                                                            if (gi.wetness1.w > 0.5)
                                                                                            {
                                                                                                _17315 = _17314.x >= 0;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _17315 = false;
                                                                                            }
                                                                                            if (_17315)
                                                                                            {
                                                                                                _17315 = _17314.y >= 0;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _17315 = false;
                                                                                            }
                                                                                            if (_17315)
                                                                                            {
                                                                                                _17315 = _17314.x < int(_20295.x);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _17315 = false;
                                                                                            }
                                                                                            if (_17315)
                                                                                            {
                                                                                                _17315 = _17314.y < int(_20295.y);
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _17315 = false;
                                                                                            }
                                                                                            if (!_17315)
                                                                                            {
                                                                                                _17241 = false;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                vec4 _17263 = texelFetch(_22301, ivec3(_17314, 0).xy, 0);
                                                                                                float _20299 = gi.shelterMap0.w;
                                                                                                float _20300 = gi.shelterMap1.x;
                                                                                                float _17365 = floor((_17263.z * 255.0) + 0.5) + (floor((_17263.y * 255.0) + 0.5) * 256.0);
                                                                                                float _17353;
                                                                                                if (_17365 < 0.5)
                                                                                                {
                                                                                                    _17353 = -1000000015047466219876688855040.0;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _17353 = _20299 + ((_17365 - 1.0) * _20300);
                                                                                                }
                                                                                                float _17269 = _5061.z + gi.camera.z;
                                                                                                float _20304 = gi.shelterMap1.z;
                                                                                                bool _17378;
                                                                                                if (_17353 > (_17269 + gi.shelterMap1.y))
                                                                                                {
                                                                                                    _17378 = _17353 < (_17269 + _20304);
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _17378 = false;
                                                                                                }
                                                                                                _17241 = _17378;
                                                                                            }
                                                                                        }
                                                                                        _17157 = _17241;
                                                                                    }
                                                                                    if (!(_17157))
                                                                                    {
                                                                                        vec3 _17174 = normal;
                                                                                        float _17398 = clamp((_17174.z * 0.5) + 0.5, 0.0, 1.0);
                                                                                        float _17421 = max(gi.wetness1.x, 0.0500000007450580596923828125);
                                                                                        float _17429 = _17421 * 0.4600000083446502685546875;
                                                                                        vec2 _17454 = vec2((0.800000011920928955078125 * gi.camera.xy.x) - (0.60000002384185791015625 * gi.camera.xy.y), (0.60000002384185791015625 * gi.camera.xy.x) + (0.800000011920928955078125 * gi.camera.xy.y)) / vec2(_17429);
                                                                                        vec2 _17455 = floor(_17454);
                                                                                        float _17481 = _5061.x;
                                                                                        float _17484 = _5061.y;
                                                                                        vec2 _17433 = ((vec2((0.800000011920928955078125 * _17481) - (0.60000002384185791015625 * _17484), (0.60000002384185791015625 * _17481) + (0.800000011920928955078125 * _17484)) / vec2(_17429)) + (_17454 - _17455)) + vec2(11.30000019073486328125);
                                                                                        vec2 _17493 = floor(_17433);
                                                                                        vec2 _17494 = _17433 - _17493;
                                                                                        vec2 _17499 = (_17494 * _17494) * (vec2(3.0) - (_17494 * 2.0));
                                                                                        vec2 _17500 = _17493 + _17455;
                                                                                        uvec2 _17518 = uvec2(ivec2(_17500) + ivec2(1048576));
                                                                                        uint _17523 = (_17518.x * 73856093u) ^ (_17518.y * 19349663u);
                                                                                        uint _17526 = (_17523 ^ (_17523 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17537 = uvec2(ivec2(_17500 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                        uint _17542 = (_17537.x * 73856093u) ^ (_17537.y * 19349663u);
                                                                                        uint _17545 = (_17542 ^ (_17542 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17556 = uvec2(ivec2(_17500 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                        uint _17561 = (_17556.x * 73856093u) ^ (_17556.y * 19349663u);
                                                                                        uint _17564 = (_17561 ^ (_17561 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17575 = uvec2(ivec2(_17500 + vec2(1.0)) + ivec2(1048576));
                                                                                        uint _17580 = (_17575.x * 73856093u) ^ (_17575.y * 19349663u);
                                                                                        uint _17583 = (_17580 ^ (_17580 >> uint(13))) * 1540483477u;
                                                                                        float _17508 = _17499.x;
                                                                                        float _17512 = mix(mix(float((_17526 ^ (_17526 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17545 ^ (_17545 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17508), mix(float((_17564 ^ (_17564 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17583 ^ (_17583 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17508), _17499.y);
                                                                                        vec2 _17599 = gi.camera.xy / vec2(_17421);
                                                                                        vec2 _17600 = floor(_17599);
                                                                                        vec2 _17441 = ((vec2(_5061.xy) / vec2(_17421)) + (_17599 - _17600)) + vec2((_17512 - 0.5) * 0.4000000059604644775390625);
                                                                                        vec2 _17638 = floor(_17441);
                                                                                        vec2 _17639 = _17441 - _17638;
                                                                                        vec2 _17644 = (_17639 * _17639) * (vec2(3.0) - (_17639 * 2.0));
                                                                                        vec2 _17645 = _17638 + _17600;
                                                                                        uvec2 _17663 = uvec2(ivec2(_17645) + ivec2(1048576));
                                                                                        uint _17668 = (_17663.x * 73856093u) ^ (_17663.y * 19349663u);
                                                                                        uint _17671 = (_17668 ^ (_17668 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17682 = uvec2(ivec2(_17645 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                        uint _17687 = (_17682.x * 73856093u) ^ (_17682.y * 19349663u);
                                                                                        uint _17690 = (_17687 ^ (_17687 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17701 = uvec2(ivec2(_17645 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                        uint _17706 = (_17701.x * 73856093u) ^ (_17701.y * 19349663u);
                                                                                        uint _17709 = (_17706 ^ (_17706 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17720 = uvec2(ivec2(_17645 + vec2(1.0)) + ivec2(1048576));
                                                                                        uint _17725 = (_17720.x * 73856093u) ^ (_17720.y * 19349663u);
                                                                                        uint _17728 = (_17725 ^ (_17725 >> uint(13))) * 1540483477u;
                                                                                        float _17653 = _17644.x;
                                                                                        float _17408 = clamp((_17219 * mix(0.25, 1.0, _17398 * _17398)) + (((clamp(((clamp(gi.wetness0.y, 0.0, 1.0) - ((mix(mix(float((_17671 ^ (_17671 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17690 ^ (_17690 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17653), mix(float((_17709 ^ (_17709 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17728 ^ (_17728 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17653), _17644.y) * 0.64999997615814208984375) + (_17512 * 0.3499999940395355224609375))) * 6.0) + 0.89999997615814208984375, 0.0, 1.0) * clamp((_17174.z - 0.977999985218048095703125) * 60.0, 0.0, 1.0)) * _17219) * 0.449999988079071044921875), 0.0, 1.0);
                                                                                        float _17754 = max(gi.wetness1.x, 0.0500000007450580596923828125);
                                                                                        float _17762 = _17754 * 0.4600000083446502685546875;
                                                                                        vec2 _17787 = vec2((0.800000011920928955078125 * gi.camera.xy.x) - (0.60000002384185791015625 * gi.camera.xy.y), (0.60000002384185791015625 * gi.camera.xy.x) + (0.800000011920928955078125 * gi.camera.xy.y)) / vec2(_17762);
                                                                                        vec2 _17788 = floor(_17787);
                                                                                        float _17814 = _5061.x;
                                                                                        float _17817 = _5061.y;
                                                                                        vec2 _17766 = ((vec2((0.800000011920928955078125 * _17814) - (0.60000002384185791015625 * _17817), (0.60000002384185791015625 * _17814) + (0.800000011920928955078125 * _17817)) / vec2(_17762)) + (_17787 - _17788)) + vec2(11.30000019073486328125);
                                                                                        vec2 _17826 = floor(_17766);
                                                                                        vec2 _17827 = _17766 - _17826;
                                                                                        vec2 _17832 = (_17827 * _17827) * (vec2(3.0) - (_17827 * 2.0));
                                                                                        vec2 _17833 = _17826 + _17788;
                                                                                        uvec2 _17851 = uvec2(ivec2(_17833) + ivec2(1048576));
                                                                                        uint _17856 = (_17851.x * 73856093u) ^ (_17851.y * 19349663u);
                                                                                        uint _17859 = (_17856 ^ (_17856 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17870 = uvec2(ivec2(_17833 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                        uint _17875 = (_17870.x * 73856093u) ^ (_17870.y * 19349663u);
                                                                                        uint _17878 = (_17875 ^ (_17875 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17889 = uvec2(ivec2(_17833 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                        uint _17894 = (_17889.x * 73856093u) ^ (_17889.y * 19349663u);
                                                                                        uint _17897 = (_17894 ^ (_17894 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _17908 = uvec2(ivec2(_17833 + vec2(1.0)) + ivec2(1048576));
                                                                                        uint _17913 = (_17908.x * 73856093u) ^ (_17908.y * 19349663u);
                                                                                        uint _17916 = (_17913 ^ (_17913 >> uint(13))) * 1540483477u;
                                                                                        float _17841 = _17832.x;
                                                                                        float _17845 = mix(mix(float((_17859 ^ (_17859 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17878 ^ (_17878 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17841), mix(float((_17897 ^ (_17897 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_17916 ^ (_17916 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17841), _17832.y);
                                                                                        vec2 _17932 = gi.camera.xy / vec2(_17754);
                                                                                        vec2 _17933 = floor(_17932);
                                                                                        vec2 _17774 = ((vec2(_5061.xy) / vec2(_17754)) + (_17932 - _17933)) + vec2((_17845 - 0.5) * 0.4000000059604644775390625);
                                                                                        vec2 _17971 = floor(_17774);
                                                                                        vec2 _17972 = _17774 - _17971;
                                                                                        vec2 _17977 = (_17972 * _17972) * (vec2(3.0) - (_17972 * 2.0));
                                                                                        vec2 _17978 = _17971 + _17933;
                                                                                        uvec2 _17996 = uvec2(ivec2(_17978) + ivec2(1048576));
                                                                                        uint _18001 = (_17996.x * 73856093u) ^ (_17996.y * 19349663u);
                                                                                        uint _18004 = (_18001 ^ (_18001 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _18015 = uvec2(ivec2(_17978 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                        uint _18020 = (_18015.x * 73856093u) ^ (_18015.y * 19349663u);
                                                                                        uint _18023 = (_18020 ^ (_18020 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _18034 = uvec2(ivec2(_17978 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                        uint _18039 = (_18034.x * 73856093u) ^ (_18034.y * 19349663u);
                                                                                        uint _18042 = (_18039 ^ (_18039 >> uint(13))) * 1540483477u;
                                                                                        uvec2 _18053 = uvec2(ivec2(_17978 + vec2(1.0)) + ivec2(1048576));
                                                                                        uint _18058 = (_18053.x * 73856093u) ^ (_18053.y * 19349663u);
                                                                                        uint _18061 = (_18058 ^ (_18058 >> uint(13))) * 1540483477u;
                                                                                        float _17986 = _17977.x;
                                                                                        float _17749 = (clamp((clamp(gi.wetness0.y, 0.0, 1.0) - ((mix(mix(float((_18004 ^ (_18004 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18023 ^ (_18023 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17986), mix(float((_18042 ^ (_18042 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18061 ^ (_18061 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _17986), _17977.y) * 0.64999997615814208984375) + (_17845 * 0.3499999940395355224609375))) * 20.0, 0.0, 1.0) * clamp((_17174.z - 0.977999985218048095703125) * 60.0, 0.0, 1.0)) * _17219;
                                                                                        waterMask = _17749;
                                                                                        albedo *= mix(1.0, 0.60000002384185791015625, _17408);
                                                                                        roughness = mix(roughness, max(0.550000011920928955078125, roughness * 0.75), _17408);
                                                                                        if (!(_17749 <= 0.0))
                                                                                        {
                                                                                            vec3 _17189 = vec3(_17749);
                                                                                            albedo = mix(albedo, albedo * 0.300000011920928955078125, _17189);
                                                                                            vec2 _20365 = gi.camera.xy;
                                                                                            float _20368 = gi.wetness1.z;
                                                                                            float _18083 = max(gi.wetness1.y, 0.0199999995529651641845703125);
                                                                                            float _18086 = gi.wetness0.w * 0.60000002384185791015625;
                                                                                            int _18123 = 0;
                                                                                            vec2 _18124 = vec2(0.0);
                                                                                            vec2 _18227;
                                                                                            vec2 _18232;
                                                                                            SPIRV_CROSS_UNROLL
                                                                                            for (;;)
                                                                                            {
                                                                                                bool _18134_ladder_break = false;
                                                                                                {
                                                                                                    if (!(_18123 < 4))
                                                                                                    {
                                                                                                        _18134_ladder_break = true;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        vec4 _18125 = vec4(0.0, 0.2199999988079071044921875, 0.439999997615814208984375, 0.660000026226043701171875);
                                                                                                        float _18145 = clamp((gi.wetness0.z - _18125[_18123]) * 4.0, 0.0, 1.0);
                                                                                                        if (!(_18145 <= 0.0))
                                                                                                        {
                                                                                                            vec4 _18126 = vec4(0.519999980926513671875, 0.7400000095367431640625, 0.9700000286102294921875, 1.2799999713897705078125);
                                                                                                            float _18152 = _18083 * _18126[_18123];
                                                                                                            vec2 _18189 = _20365 / vec2(_18152);
                                                                                                            vec2 _18190 = floor(_18189);
                                                                                                            vec4 _18127 = vec4(0.959999978542327880859375, 0.810000002384185791015625, 0.88999998569488525390625, 0.7200000286102294921875);
                                                                                                            vec4 _18128 = vec4(0.0, 0.310000002384185791015625, 0.579999983310699462890625, 0.829999983310699462890625);
                                                                                                            float _18162 = fract((_18086 * _18127[_18123]) + _18128[_18123]);
                                                                                                            vec2 _18167 = ((vec2(_5061.xy) / vec2(_18152)) + (_18189 - _18190)) + _5388_frag[_18123];
                                                                                                            {
                                                                                                                if (_18145 <= 0.0)
                                                                                                                {
                                                                                                                    _18227 = vec2(0.0);
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    float _18240 = mix(0.20000000298023223876953125, 1.0, clamp(_18145, 0.0, 1.0));
                                                                                                                    vec2 _18243 = floor(_18167 - vec2(0.5));
                                                                                                                    int _18228 = 0;
                                                                                                                    vec2 _18229 = vec2(0.0);
                                                                                                                    for (;;)
                                                                                                                    {
                                                                                                                        if (!(_18228 < 2))
                                                                                                                        {
                                                                                                                            break;
                                                                                                                        }
                                                                                                                        int _18230 = 0;
                                                                                                                        vec2 _18231 = _18229;
                                                                                                                        for (;;)
                                                                                                                        {
                                                                                                                            bool _18255_ladder_break = false;
                                                                                                                            {
                                                                                                                                if (!(_18230 < 2))
                                                                                                                                {
                                                                                                                                    _18255_ladder_break = true;
                                                                                                                                }
                                                                                                                                else
                                                                                                                                {
                                                                                                                                    vec2 _18266 = _18243 + vec2(float(_18230), float(_18228));
                                                                                                                                    vec2 _18269 = _18167 - (_18266 + vec2(0.5));
                                                                                                                                    if (!(dot(_18269, _18269) > 0.608399927616119384765625))
                                                                                                                                    {
                                                                                                                                        uvec2 _18329 = uvec2(ivec2(_18266 + _18190) + ivec2(1048576));
                                                                                                                                        uint _18334 = (_18329.x * 73856093u) ^ (_18329.y * 19349663u);
                                                                                                                                        uint _18337 = (_18334 ^ (_18334 >> uint(13))) * 1540483477u;
                                                                                                                                        uint _18339 = _18337 ^ (_18337 >> uint(15));
                                                                                                                                        uint _18340 = _18339 * 668265261u;
                                                                                                                                        uint _18342 = _18340 ^ (_18340 >> uint(15));
                                                                                                                                        uint _18343 = _18342 * 2246822507u;
                                                                                                                                        vec3 _18353 = vec3(float(_18339 & 16777215u), float(_18342 & 16777215u), float((_18343 ^ (_18343 >> uint(13))) & 16777215u)) * 5.9604651880817982601001858711243e-08;
                                                                                                                                        float _18278 = fract(_18162 + _18353.x);
                                                                                                                                        vec2 _18283 = _18269 - ((_18353.yz - vec2(0.5)) * 0.5);
                                                                                                                                        float _18284 = length(_18283);
                                                                                                                                        if (_18284 > 9.9999997473787516355514526367188e-06)
                                                                                                                                        {
                                                                                                                                            _18232 = _18283 / vec2(_18284);
                                                                                                                                        }
                                                                                                                                        else
                                                                                                                                        {
                                                                                                                                            _18232 = vec2(0.0);
                                                                                                                                        }
                                                                                                                                        _18231 -= (_18232 * ((sin(3.1415927410125732421875 * clamp((_18278 - clamp(_18284 * 2.17391300201416015625, 0.0, 1.0)) * 24.0, 0.0, 4.0)) * clamp(_18240 - _18278, 0.0, 1.0)) * 0.449999988079071044921875));
                                                                                                                                    }
                                                                                                                                }
                                                                                                                            }
                                                                                                                            if (_18255_ladder_break)
                                                                                                                            {
                                                                                                                                break;
                                                                                                                            }
                                                                                                                            _18230++;
                                                                                                                            continue;
                                                                                                                        }
                                                                                                                        _18228++;
                                                                                                                        _18229 = _18231;
                                                                                                                        continue;
                                                                                                                    }
                                                                                                                    _18227 = _18229;
                                                                                                                }
                                                                                                            }
                                                                                                            _18124 += _18227;
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                                if (_18134_ladder_break)
                                                                                                {
                                                                                                    break;
                                                                                                }
                                                                                                _18123++;
                                                                                                continue;
                                                                                            }
                                                                                            vec2 _18381 = _20365 * vec2(0.5555555820465087890625);
                                                                                            vec2 _18382 = floor(_18381);
                                                                                            vec2 _18361 = ((vec2(_5061.xy) * vec2(0.5555555820465087890625)) + (_18381 - _18382)) + vec2(gi.wetness0.w * 0.07999999821186065673828125, gi.wetness0.w * 0.0500000007450580596923828125);
                                                                                            vec2 _18420 = floor(_18361);
                                                                                            vec2 _18421 = _18361 - _18420;
                                                                                            vec2 _18426 = (_18421 * _18421) * (vec2(3.0) - (_18421 * 2.0));
                                                                                            vec2 _18427 = _18420 + _18382;
                                                                                            uvec2 _18445 = uvec2(ivec2(_18427) + ivec2(1048576));
                                                                                            uint _18450 = (_18445.x * 73856093u) ^ (_18445.y * 19349663u);
                                                                                            uint _18453 = (_18450 ^ (_18450 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18464 = uvec2(ivec2(_18427 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                            uint _18469 = (_18464.x * 73856093u) ^ (_18464.y * 19349663u);
                                                                                            uint _18472 = (_18469 ^ (_18469 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18483 = uvec2(ivec2(_18427 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                            uint _18488 = (_18483.x * 73856093u) ^ (_18483.y * 19349663u);
                                                                                            uint _18491 = (_18488 ^ (_18488 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18502 = uvec2(ivec2(_18427 + vec2(1.0)) + ivec2(1048576));
                                                                                            uint _18507 = (_18502.x * 73856093u) ^ (_18502.y * 19349663u);
                                                                                            uint _18510 = (_18507 ^ (_18507 >> uint(13))) * 1540483477u;
                                                                                            float _18435 = _18426.x;
                                                                                            float _18439 = mix(mix(float((_18453 ^ (_18453 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18472 ^ (_18472 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18435), mix(float((_18491 ^ (_18491 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18510 ^ (_18510 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18435), _18426.y);
                                                                                            vec2 _18364 = _18361 + vec2(0.1500000059604644775390625, 0.0);
                                                                                            vec2 _18518 = floor(_18364);
                                                                                            vec2 _18519 = _18364 - _18518;
                                                                                            vec2 _18524 = (_18519 * _18519) * (vec2(3.0) - (_18519 * 2.0));
                                                                                            vec2 _18525 = _18518 + _18382;
                                                                                            uvec2 _18543 = uvec2(ivec2(_18525) + ivec2(1048576));
                                                                                            uint _18548 = (_18543.x * 73856093u) ^ (_18543.y * 19349663u);
                                                                                            uint _18551 = (_18548 ^ (_18548 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18562 = uvec2(ivec2(_18525 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                            uint _18567 = (_18562.x * 73856093u) ^ (_18562.y * 19349663u);
                                                                                            uint _18570 = (_18567 ^ (_18567 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18581 = uvec2(ivec2(_18525 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                            uint _18586 = (_18581.x * 73856093u) ^ (_18581.y * 19349663u);
                                                                                            uint _18589 = (_18586 ^ (_18586 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18600 = uvec2(ivec2(_18525 + vec2(1.0)) + ivec2(1048576));
                                                                                            uint _18605 = (_18600.x * 73856093u) ^ (_18600.y * 19349663u);
                                                                                            uint _18608 = (_18605 ^ (_18605 >> uint(13))) * 1540483477u;
                                                                                            vec2 _18367 = _18361 + vec2(0.0, 0.1500000059604644775390625);
                                                                                            vec2 _18616 = floor(_18367);
                                                                                            vec2 _18617 = _18367 - _18616;
                                                                                            vec2 _18622 = (_18617 * _18617) * (vec2(3.0) - (_18617 * 2.0));
                                                                                            vec2 _18623 = _18616 + _18382;
                                                                                            uvec2 _18641 = uvec2(ivec2(_18623) + ivec2(1048576));
                                                                                            uint _18646 = (_18641.x * 73856093u) ^ (_18641.y * 19349663u);
                                                                                            uint _18649 = (_18646 ^ (_18646 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18660 = uvec2(ivec2(_18623 + vec2(1.0, 0.0)) + ivec2(1048576));
                                                                                            uint _18665 = (_18660.x * 73856093u) ^ (_18660.y * 19349663u);
                                                                                            uint _18668 = (_18665 ^ (_18665 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18679 = uvec2(ivec2(_18623 + vec2(0.0, 1.0)) + ivec2(1048576));
                                                                                            uint _18684 = (_18679.x * 73856093u) ^ (_18679.y * 19349663u);
                                                                                            uint _18687 = (_18684 ^ (_18684 >> uint(13))) * 1540483477u;
                                                                                            uvec2 _18698 = uvec2(ivec2(_18623 + vec2(1.0)) + ivec2(1048576));
                                                                                            uint _18703 = (_18698.x * 73856093u) ^ (_18698.y * 19349663u);
                                                                                            uint _18706 = (_18703 ^ (_18703 >> uint(13))) * 1540483477u;
                                                                                            vec2 _18094 = (vec2(mix(mix(float((_18551 ^ (_18551 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18570 ^ (_18570 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18524.x), mix(float((_18589 ^ (_18589 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18608 ^ (_18608 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18524.x), _18524.y) - _18439, mix(mix(float((_18649 ^ (_18649 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18668 ^ (_18668 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18622.x), mix(float((_18687 ^ (_18687 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_18706 ^ (_18706 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _18622.x), _18622.y) - _18439) * _20368) * 1.60000002384185791015625;
                                                                                            vec2 _18095 = _18124 + _18094;
                                                                                            float _18098 = clamp(((abs((_7533 * 2.0) * _10878.z) / max(gi.unproject.x, 9.9999997473787516355514526367188e-05)) / max(max(dot(_5041, _5019), 0.001000000047497451305389404296875), 0.07999999821186065673828125)) / (_18083 * 0.5), 0.0, 1.0);
                                                                                            float _18100 = 1.0 - _18098;
                                                                                            vec3 _17192 = normal;
                                                                                            vec3 _17195 = normalize(mix(_17192, normalize(vec3(_18095 * _18100, 1.0)), _17189));
                                                                                            normal = _17195;
                                                                                            roughness = mix(roughness, clamp(((0.0500000007450580596923828125 + (0.2199999988079071044921875 * clamp(gi.wetness0.z, 0.0, 1.0))) + ((length(_18095) * _18100) * 0.100000001490116119384765625)) + (((0.20000000298023223876953125 * gi.wetness0.z) + (0.100000001490116119384765625 * _20368)) * _18098), 0.0500000007450580596923828125, 0.449999988079071044921875), _17749);
                                                                                            float _18716 = 1.0 - clamp(dot(_17195, _5019), 0.0, 1.0);
                                                                                            float _18717 = _18716 * _18716;
                                                                                            float _17203 = ((0.0199999995529651641845703125 + (((0.980000019073486328125 * _18717) * _18717) * _18716)) * _17749) * (1.0 - (0.75 * clamp(_17219 * 5.0, 0.0, 1.0)));
                                                                                            waterReflectance = _17203;
                                                                                            albedo *= (1.0 - _17203);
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
                                                                                vec3 _18739 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                float _18740 = max(roughness, 0.0199999995529651641845703125);
                                                                                float _18741 = _18740 * _18740;
                                                                                float _18742 = _18741 * _18741;
                                                                                vec3 _18743 = _5019 + _1864;
                                                                                vec3 _18747 = _18743 * inversesqrt(max(dot(_18743, _18743), 9.9999999392252902907785028219223e-09));
                                                                                float _18749 = clamp(dot(normal, _18747), 0.0, 1.0);
                                                                                float _18753 = clamp(dot(normal, _1864), 0.0, 1.0);
                                                                                float _18757 = clamp(abs(dot(normal, _5019)) + 9.9999997473787516355514526367188e-06, 0.0, 1.0);
                                                                                float _18761 = ((_18749 * _18749) * (_18742 - 1.0)) + 1.0;
                                                                                vec3 surfaceDiffuse = (albedo * (1.0 - _5007)) * (_18753 * 0.3183098733425140380859375);
                                                                                vec3 surfaceSpecular = ((_18739 + ((vec3(clamp(50.0 * _18739.y, 0.0, 1.0)) - _18739) * pow(1.0 - clamp(dot(_5019, _18747), 0.0, 1.0), 5.0))) * ((_18742 / ((3.1415927410125732421875 * _18761) * _18761)) * (0.5 / max(mix((2.0 * _18753) * _18757, _18753 + _18757, _18741), 9.9999999747524270787835121154785e-07)))) * _18753;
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
                                                                                    vec2 _21519 = gi.camera.xy;
                                                                                    float _21520 = max(gi.snow1.x, 0.0);
                                                                                    float _18854;
                                                                                    {
                                                                                        bool _18855;
                                                                                        if (_21520 <= 0.0)
                                                                                        {
                                                                                            _18855 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _18855 = _1864.z <= 0.0;
                                                                                        }
                                                                                        if (_18855)
                                                                                        {
                                                                                            _18854 = 0.0;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            float _18873 = pow(clamp(dot(normal, _1864), 0.0, 1.0), 10.0);
                                                                                            if (_18873 <= 0.0)
                                                                                            {
                                                                                                _18854 = 0.0;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                vec2 _18918 = _21519 * vec2(40.0);
                                                                                                vec2 _18919 = floor(_18918);
                                                                                                uvec2 _18960 = uvec2(ivec2(floor((vec2(_1874.xy) * vec2(40.0)) + (_18918 - _18919)) + _18919) + ivec2(1048576));
                                                                                                uint _18965 = (_18960.x * 73856093u) ^ (_18960.y * 19349663u);
                                                                                                uint _18968 = (_18965 ^ (_18965 >> uint(13))) * 1540483477u;
                                                                                                float _18973 = float((_18968 ^ (_18968 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08;
                                                                                                uvec2 _18979 = uvec2(ivec2(floor(gl_FragCoord.xy) + vec2(4099.0, 7.0)) + ivec2(1048576));
                                                                                                uint _18984 = (_18979.x * 73856093u) ^ (_18979.y * 19349663u);
                                                                                                uint _18987 = (_18984 ^ (_18984 >> uint(13))) * 1540483477u;
                                                                                                _18854 = ((_18873 * ((_18973 * _18973) * _18973)) * (float((_18987 ^ (_18987 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08)) * _21520;
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                    sunLight = sunLight_1 + ((((sunIlluminance * visibility_1) * buried) * (1.0 - clamp(_21498 * 3.0, 0.0, 1.0))) * _18854);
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
                                                                                    float _19028 = acos(clamp(sqrt(max(0.0, (gi.giParams.w * gi.giParams.w) - 40449600.0)) / gi.giParams.w, -1.0, 1.0));
                                                                                    float _19029 = 3.1415927410125732421875 - _19028;
                                                                                    float _19032 = acos(clamp(_5948.z, -1.0, 1.0));
                                                                                    float _19018;
                                                                                    if (_19032 < _19029)
                                                                                    {
                                                                                        _19018 = (1.0 - sqrt(max(0.0, 1.0 - (_19032 / _19029)))) * 0.5;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _19018 = (sqrt(max(0.0, (_19032 - _19029) / max(_19028, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                                                                    }
                                                                                    float _19052 = atan(_5948.y, _5948.x);
                                                                                    float _19019;
                                                                                    if (_19052 < 0.0)
                                                                                    {
                                                                                        _19019 = _19052 + 6.283185482025146484375;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _19019 = _19052;
                                                                                    }
                                                                                    uvec2 _19067 = uvec2(textureSize(_22284, 0));
                                                                                    vec2 _19074 = vec2(float(_19067.x), float(_19067.y));
                                                                                    sunLight += ((textureLod(_22286, (vec2(_19019 * 0.15915493667125701904296875, _19018) * ((_19074 - vec2(1.0)) / _19074)) + (vec2(0.5) / _19074), 0.0).xyz * waterReflectance) * clamp(_5948.z * 20.0, 0.0, 1.0));
                                                                                }
                                                                                float _5985 = _10878.z;
                                                                                uvec2 _19110 = uvec2(textureSize(_22291, 0));
                                                                                uint _19111 = _19110.x;
                                                                                uint _19095 = _19111;
                                                                                uint _19112 = _19110.y;
                                                                                uint _19096 = _19112;
                                                                                ivec2 _19119 = ivec2(int(_19111) - 1, int(_19112) - 1);
                                                                                uvec2 _19121 = uvec2(textureSize(_22317, 0));
                                                                                vec2 _19128 = vec2(float(_19121.x), float(_19121.y));
                                                                                vec2 _19131 = (input_uv * _19128) - vec2(0.5);
                                                                                vec2 _19132 = fract(_19131);
                                                                                ivec2 _19134 = ivec2(floor(_19131));
                                                                                ivec2 _19137 = ivec2(_19128) - ivec2(1);
                                                                                float _19138 = _19132.x;
                                                                                float _19139 = 1.0 - _19138;
                                                                                float _19140 = _19132.y;
                                                                                float _19141 = 1.0 - _19140;
                                                                                vec4 _19099 = vec4(_19139 * _19141, _19138 * _19141, _19139 * _19140, _19138 * _19140);
                                                                                float _19100 = 1000000015047466219876688855040.0;
                                                                                vec2 _19102 = vec2(1.0, 0.0);
                                                                                int _19104 = 0;
                                                                                vec2 _19103 = vec2(0.0);
                                                                                float _19101 = 0.0;
                                                                                vec2 _19105;
                                                                                float _19106;
                                                                                for (;;)
                                                                                {
                                                                                    bool _19149_ladder_break = false;
                                                                                    {
                                                                                        if (!(_19104 < 4))
                                                                                        {
                                                                                            _19149_ladder_break = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            ivec2 _19161 = clamp(_19134 + ivec2(_19104 & 1, _19104 >> 1), ivec2(0), _19137);
                                                                                            vec4 _19165 = texelFetch(_22317, ivec3(_19161, 0).xy, 0);
                                                                                            float _19167 = _19165.z;
                                                                                            if (!(_19167 <= 0.0))
                                                                                            {
                                                                                                float _19172 = abs(_19167 - _5985);
                                                                                                if (_19172 < _19100)
                                                                                                {
                                                                                                    _19106 = _19172;
                                                                                                    _19105 = _19165.xy;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _19106 = _19100;
                                                                                                    _19105 = _19102;
                                                                                                }
                                                                                                float _19200 = clamp(dot(normalize((texelFetch(_22291, ivec3(clamp(ivec2((vec2(_19161) + vec2(0.5)) * (vec2(float(_19095), float(_19096)) / _19128)), ivec2(0), _19119), 0).xy, 0).xyz * 2.0) - vec3(1.0)), normal), 0.0, 1.0);
                                                                                                float _19213 = ((((_19099[_19104] * exp2((-_19172) / max(0.02999999932944774627685546875 * _5985, 0.001000000047497451305389404296875))) * _19200) * _19200) * _19200) * _19200;
                                                                                                _19100 = _19106;
                                                                                                _19102 = _19105;
                                                                                                _19103 += (_19165.xy * _19213);
                                                                                                _19101 += _19213;
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                    if (_19149_ladder_break)
                                                                                    {
                                                                                        break;
                                                                                    }
                                                                                    _19104++;
                                                                                    continue;
                                                                                }
                                                                                if (_19101 > 9.9999997473787516355514526367188e-05)
                                                                                {
                                                                                    _19105 = _19103 / vec2(_19101);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _19105 = _19102;
                                                                                }
                                                                                vec3 _19242 = vec3(_19105, _22264);
                                                                                bool lampShadows = lamps.control.y > 0.5;
                                                                                float lampOcclusion;
                                                                                if (lampShadows)
                                                                                {
                                                                                    lampOcclusion = clamp(_19242.x, 0.0, 1.0);
                                                                                }
                                                                                else
                                                                                {
                                                                                    lampOcclusion = 1.0;
                                                                                }
                                                                                if (debugView == 29)
                                                                                {
                                                                                    float _6193 = _19242.y;
                                                                                    if (_6193 > 0.0040000001899898052215576171875)
                                                                                    {
                                                                                        buried = clamp(_6193, 0.0, 1.0);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        buried = 0.0;
                                                                                    }
                                                                                    entryPointParam_fragmentMain = vec4(clamp(_19242.x, 0.0, 1.0), buried, 0.0, 1.0);
                                                                                }
                                                                                else
                                                                                {
                                                                                    float trust;
                                                                                    if (debugView == 30)
                                                                                    {
                                                                                        float _6209 = clamp(_19242.x, 0.0, 1.0);
                                                                                        float _6210 = _19242.y;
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
                                                                                                lampGridded = _19242.y <= 0.0;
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
                                                                                            bool _19251;
                                                                                            {
                                                                                                lampCell = 0u;
                                                                                                bool _19252;
                                                                                                if (uLampGrid._member0[0] == 0u)
                                                                                                {
                                                                                                    _19252 = true;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _19252 = uLampGrid._member0[1] == 0u;
                                                                                                }
                                                                                                if (_19252)
                                                                                                {
                                                                                                    _19251 = false;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    float _19273 = uintBitsToFloat(uLampGrid._member0[3]);
                                                                                                    int _19253;
                                                                                                    if (_5985 <= _19273)
                                                                                                    {
                                                                                                        _19253 = 0;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        _19253 = int(floor(log2(_5985 / _19273) * uintBitsToFloat(uLampGrid._member0[4])));
                                                                                                    }
                                                                                                    lampCell = (((uint(clamp(_19253, 0, int(uLampGrid._member0[2]) - 1)) * uLampGrid._member0[1]) + uint(clamp(int(floor(input_uv.y * uintBitsToFloat(uLampGrid._member0[6]))), 0, int(uLampGrid._member0[1]) - 1))) * uLampGrid._member0[0]) + uint(clamp(int(floor(input_uv.x * uintBitsToFloat(uLampGrid._member0[5]))), 0, int(uLampGrid._member0[0]) - 1));
                                                                                                    _19251 = true;
                                                                                                }
                                                                                            }
                                                                                            if (_19251)
                                                                                            {
                                                                                                uint _19321 = lampCell * 32u;
                                                                                                uint _19322 = 8u + _19321;
                                                                                                lampListed = uLampGrid._member0[_19322];
                                                                                                lampFirst = _19321 + 9u;
                                                                                                lampGridded = uLampGrid._member0[_19322] != 4294967295u;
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
                                                                                            vec3 _19335;
                                                                                            float _19336;
                                                                                            float _19337;
                                                                                            float _19338;
                                                                                            vec3 _19339;
                                                                                            bool _19340;
                                                                                            float _19488;
                                                                                            float _19509;
                                                                                            float _19538;
                                                                                            float _19539;
                                                                                            float _19540;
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
                                                                                                            vec3 _19351 = lamps.positionRadius.data[i].xyz - _10878;
                                                                                                            float _19352 = dot(_19351, _19351);
                                                                                                            {
                                                                                                                float _19492 = lamps.positionRadius.data[i].w * lamps.positionRadius.data[i].w;
                                                                                                                if (_19352 >= _19492)
                                                                                                                {
                                                                                                                    _19488 = 0.0;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    float _19497 = _19352 / max(_19492, 9.9999997473787516355514526367188e-05);
                                                                                                                    float _19500 = clamp(1.0 - (_19497 * _19497), 0.0, 1.0);
                                                                                                                    _19488 = _19500 * _19500;
                                                                                                                }
                                                                                                            }
                                                                                                            if (_19488 <= 0.0)
                                                                                                            {
                                                                                                                _19335 = vec3(0.0);
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                vec3 _19362 = (vec4(_19351, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz;
                                                                                                                vec3 _19365 = _19362 * inversesqrt(max(_19352, 9.9999999392252902907785028219223e-09));
                                                                                                                if (dot(lamps.direction.data[i].xyz, lamps.direction.data[i].xyz) > 0.25)
                                                                                                                {
                                                                                                                    vec3 _19377 = (vec4(lamps.direction.data[i].xyz, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz;
                                                                                                                    float _19512 = length(_19377);
                                                                                                                    float _19518 = max(dot(_19377 / vec3(max(_19512, 9.9999997473787516355514526367188e-05)), -_19365), 0.0);
                                                                                                                    if (_19512 >= 1.5)
                                                                                                                    {
                                                                                                                        float _19527 = _19512 - 1.0;
                                                                                                                        _19509 = smoothstep(_19527, mix(_19527, 1.0, 0.4000000059604644775390625), _19518);
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        _19509 = _19518;
                                                                                                                    }
                                                                                                                    _19336 = _19488 * _19509;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    _19336 = _19488;
                                                                                                                }
                                                                                                                if (_19336 <= 0.0)
                                                                                                                {
                                                                                                                    _19335 = vec3(0.0);
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    float _19396 = clamp(lamps.direction.data[i].w, 0.0500000007450580596923828125, 1.0);
                                                                                                                    vec3 _19405 = (vec4(lamps.rect.data[i].xyz, 0.0) * spvWorkaroundRowMajor(gi.viewToWorld)).xyz;
                                                                                                                    if (dot(_19405, _19405) > 9.9999997473787516355514526367188e-05)
                                                                                                                    {
                                                                                                                        vec3 _19411 = _19362 - _19405;
                                                                                                                        vec3 _19412 = _19405 * 2.0;
                                                                                                                        {
                                                                                                                            float _19544 = dot(normal, _19411);
                                                                                                                            float _19545 = dot(normal, _19412);
                                                                                                                            if (abs(_19545) > 9.9999999747524270787835121154785e-07)
                                                                                                                            {
                                                                                                                                float _19554 = (-_19544) / _19545;
                                                                                                                                if (_19545 > 0.0)
                                                                                                                                {
                                                                                                                                    _19539 = 1.0;
                                                                                                                                    _19540 = max(0.0, _19554);
                                                                                                                                }
                                                                                                                                else
                                                                                                                                {
                                                                                                                                    _19539 = min(1.0, _19554);
                                                                                                                                    _19540 = 0.0;
                                                                                                                                }
                                                                                                                                if (_19539 <= _19540)
                                                                                                                                {
                                                                                                                                    _19538 = 0.0;
                                                                                                                                }
                                                                                                                                else
                                                                                                                                {
                                                                                                                                    float _19567 = dot(_19412, _19412);
                                                                                                                                    float _19568 = dot(_19411, _19412);
                                                                                                                                    float _19569 = dot(_19411, _19411);
                                                                                                                                    float _19572 = (_19567 * _19569) - (_19568 * _19568);
                                                                                                                                    if (_19572 <= ((9.9999997473787516355514526367188e-06 * _19567) * _19569))
                                                                                                                                    {
                                                                                                                                        vec3 _19582 = _19411 + (_19412 * (0.5 * (_19540 + _19539)));
                                                                                                                                        float _19584 = max(dot(_19582, _19582), 9.9999997473787516355514526367188e-05);
                                                                                                                                        _19538 = (clamp(dot(normal, _19582) * inversesqrt(_19584), 0.0, 1.0) / _19584) * (_19539 - _19540);
                                                                                                                                    }
                                                                                                                                    else
                                                                                                                                    {
                                                                                                                                        float _19596 = _19567 * _19540;
                                                                                                                                        float _19599 = 2.0 * _19568;
                                                                                                                                        float _19607 = _19567 * _19539;
                                                                                                                                        _19538 = max((((_19544 * (_19607 + _19568)) - (_19545 * ((_19568 * _19539) + _19569))) / (_19572 * sqrt(max(((_19607 * _19539) + (_19599 * _19539)) + _19569, 9.9999999392252902907785028219223e-09)))) - (((_19544 * (_19596 + _19568)) - (_19545 * ((_19568 * _19540) + _19569))) / (_19572 * sqrt(max(((_19596 * _19540) + (_19599 * _19540)) + _19569, 9.9999999392252902907785028219223e-09)))), 0.0);
                                                                                                                                    }
                                                                                                                                }
                                                                                                                            }
                                                                                                                            else
                                                                                                                            {
                                                                                                                                if (_19544 <= 0.0)
                                                                                                                                {
                                                                                                                                    _19538 = 0.0;
                                                                                                                                }
                                                                                                                                else
                                                                                                                                {
                                                                                                                                    _19539 = 1.0;
                                                                                                                                    _19540 = 0.0;
                                                                                                                                    if (_19539 <= _19540)
                                                                                                                                    {
                                                                                                                                        _19538 = 0.0;
                                                                                                                                    }
                                                                                                                                    else
                                                                                                                                    {
                                                                                                                                        float _19567 = dot(_19412, _19412);
                                                                                                                                        float _19568 = dot(_19411, _19412);
                                                                                                                                        float _19569 = dot(_19411, _19411);
                                                                                                                                        float _19572 = (_19567 * _19569) - (_19568 * _19568);
                                                                                                                                        if (_19572 <= ((9.9999997473787516355514526367188e-06 * _19567) * _19569))
                                                                                                                                        {
                                                                                                                                            vec3 _19582 = _19411 + (_19412 * (0.5 * (_19540 + _19539)));
                                                                                                                                            float _19584 = max(dot(_19582, _19582), 9.9999997473787516355514526367188e-05);
                                                                                                                                            _19538 = (clamp(dot(normal, _19582) * inversesqrt(_19584), 0.0, 1.0) / _19584) * (_19539 - _19540);
                                                                                                                                        }
                                                                                                                                        else
                                                                                                                                        {
                                                                                                                                            float _19596 = _19567 * _19540;
                                                                                                                                            float _19599 = 2.0 * _19568;
                                                                                                                                            float _19607 = _19567 * _19539;
                                                                                                                                            _19538 = max((((_19544 * (_19607 + _19568)) - (_19545 * ((_19568 * _19539) + _19569))) / (_19572 * sqrt(max(((_19607 * _19539) + (_19599 * _19539)) + _19569, 9.9999999392252902907785028219223e-09)))) - (((_19544 * (_19596 + _19568)) - (_19545 * ((_19568 * _19540) + _19569))) / (_19572 * sqrt(max(((_19596 * _19540) + (_19599 * _19540)) + _19569, 9.9999999392252902907785028219223e-09)))), 0.0);
                                                                                                                                        }
                                                                                                                                    }
                                                                                                                                }
                                                                                                                            }
                                                                                                                        }
                                                                                                                        vec3 _19415 = reflect(-_5019, normal);
                                                                                                                        float _19416 = dot(_19415, _19412);
                                                                                                                        float _19419 = dot(_19412, _19412) - (_19416 * _19416);
                                                                                                                        if (_19419 > 9.9999999747524270787835121154785e-07)
                                                                                                                        {
                                                                                                                            _19337 = ((dot(_19415, _19411) * _19416) - dot(_19411, _19412)) / _19419;
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            _19337 = 0.5;
                                                                                                                        }
                                                                                                                        _19339 = _19411 + (_19412 * clamp(_19337, 0.0, 1.0));
                                                                                                                        _19337 = _19538;
                                                                                                                        _19338 = clamp(lamps.rect.data[i].w, 0.0199999995529651641845703125, _19396);
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        _19339 = _19362;
                                                                                                                        _19337 = clamp(dot(normal, _19365), 0.0, 1.0) / max(_19352, _19396 * _19396);
                                                                                                                        _19338 = _19396;
                                                                                                                    }
                                                                                                                    float _19439 = max(dot(_19339, _19339), 9.9999999747524270787835121154785e-07);
                                                                                                                    vec3 _19442 = _19339 * inversesqrt(_19439);
                                                                                                                    if (_19337 <= 0.0)
                                                                                                                    {
                                                                                                                        _19340 = dot(normal, _19442) <= 0.0;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        _19340 = false;
                                                                                                                    }
                                                                                                                    if (_19340)
                                                                                                                    {
                                                                                                                        _19335 = vec3(0.0);
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        float _19458 = max(roughness, 0.0199999995529651641845703125) * max(roughness, 0.0199999995529651641845703125);
                                                                                                                        float _19464 = clamp(_19458 + (_19338 / (2.0 * sqrt(_19439))), 0.0, 1.0);
                                                                                                                        vec3 _19644 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                                                        float _19645 = max(sqrt(_19464), 0.0199999995529651641845703125);
                                                                                                                        float _19646 = _19645 * _19645;
                                                                                                                        float _19647 = _19646 * _19646;
                                                                                                                        vec3 _19648 = _5019 + _19442;
                                                                                                                        vec3 _19652 = _19648 * inversesqrt(max(dot(_19648, _19648), 9.9999999392252902907785028219223e-09));
                                                                                                                        float _19654 = clamp(dot(normal, _19652), 0.0, 1.0);
                                                                                                                        float _19658 = clamp(dot(normal, _19442), 0.0, 1.0);
                                                                                                                        float _19662 = clamp(abs(dot(normal, _5019)) + 9.9999997473787516355514526367188e-06, 0.0, 1.0);
                                                                                                                        float _19666 = ((_19654 * _19654) * (_19647 - 1.0)) + 1.0;
                                                                                                                        _19335 = ((lamps.colourIntensity.data[i].xyz * lamps.colourIntensity.data[i].w) * _19336) * (((albedo * (1.0 - _5007)) * _19337) + ((((((_19644 + ((vec3(clamp(50.0 * _19644.y, 0.0, 1.0)) - _19644) * pow(1.0 - clamp(dot(_5019, _19652), 0.0, 1.0), 5.0))) * ((_19647 / ((3.1415927410125732421875 * _19666) * _19666)) * (0.5 / max(mix((2.0 * _19658) * _19662, _19658 + _19662, _19646), 9.9999999747524270787835121154785e-07)))) * _19658) * ((_19458 / _19464) * (_19458 / _19464))) * (1.0 / max(_19439, _19338 * _19338))) * 3.1415927410125732421875));
                                                                                                                    }
                                                                                                                }
                                                                                                            }
                                                                                                        }
                                                                                                        vec3 lampTerm = _19335 * lampOcclusion;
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
                                                                                                if (any(greaterThan(_16010, vec3(0.0))))
                                                                                                {
                                                                                                    vec3 _19696 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                                    float _19697 = max(roughness, 0.0199999995529651641845703125);
                                                                                                    float _19698 = _19697 * _19697;
                                                                                                    float _19699 = _19698 * _19698;
                                                                                                    vec3 _19700 = _5019 + flashDir;
                                                                                                    vec3 _19704 = _19700 * inversesqrt(max(dot(_19700, _19700), 9.9999999392252902907785028219223e-09));
                                                                                                    float _19706 = clamp(dot(normal, _19704), 0.0, 1.0);
                                                                                                    float _19710 = clamp(dot(normal, flashDir), 0.0, 1.0);
                                                                                                    float _19714 = clamp(abs(dot(normal, _5019)) + 9.9999997473787516355514526367188e-06, 0.0, 1.0);
                                                                                                    float _19718 = ((_19706 * _19706) * (_19699 - 1.0)) + 1.0;
                                                                                                    vec3 flashLight_1 = ((((albedo * (1.0 - _5007)) * (_19710 * 0.3183098733425140380859375)) + (((_19696 + ((vec3(clamp(50.0 * _19696.y, 0.0, 1.0)) - _19696) * pow(1.0 - clamp(dot(_5019, _19704), 0.0, 1.0), 5.0))) * ((_19699 / ((3.1415927410125732421875 * _19718) * _19718)) * (0.5 / max(mix((2.0 * _19710) * _19714, _19710 + _19714, _19698), 9.9999999747524270787835121154785e-07)))) * _19710)) * _16010) * 3.1415927410125732421875;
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
                                                                                                    bool _6860 = !gathered;
                                                                                                    if (_6860)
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
                                                                                                            vec3 probeLight = vec3(max(dot(textureLod(_22319, uvw, 0.0), sh), 0.0), max(dot(textureLod(_22321, uvw, 0.0), sh), 0.0), max(dot(textureLod(_22323, uvw, 0.0), sh), 0.0));
                                                                                                            if (debugView == 9)
                                                                                                            {
                                                                                                                entryPointParam_fragmentMain = vec4(probeLight * gi.probeSky.xyz, 1.0);
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                vec4 sampled_3 = textureLod(_22325, uvw, 0.0);
                                                                                                                float _6971 = sampled_3.x;
                                                                                                                float _6974 = max(sampled_3.y - (_6971 * _6971), 9.9999997473787516355514526367188e-05);
                                                                                                                float _6983 = length(worldPos - (gi.probeOrigin.xyz + (round(grid) * gi.probeInvCount.w)));
                                                                                                                if (_6983 > _6971)
                                                                                                                {
                                                                                                                    float difference = _6983 - _6971;
                                                                                                                    float trust_1 = _6974 / (_6974 + (difference * difference));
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
                                                                                                                        indirect = textureLod(_22295, input_uv, 0.0).xyz * gi.giParams.x;
                                                                                                                    }
                                                                                                                    float ambientVisibility = _7541.w;
                                                                                                                    if (gi.giParams.z > 0.5)
                                                                                                                    {
                                                                                                                        trust = ambientVisibility * textureLod(_22293, input_uv, 0.0).x;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        trust = ambientVisibility;
                                                                                                                    }
                                                                                                                    float ambientVisibility_1 = clamp(trust + (buried * 0.5), 0.0, 1.0) * (1.0 - (0.20000000298023223876953125 * _21498));
                                                                                                                    vec3 indirect_1;
                                                                                                                    if (ambientVisibility_1 < 1.0)
                                                                                                                    {
                                                                                                                        vec3 _19759 = max(vec3(ambientVisibility_1), ((((((albedo * 2.040400028228759765625) - vec3(0.3323999941349029541015625)) * ambientVisibility_1) + (vec3(0.6417000293731689453125) - (albedo * 4.79510021209716796875))) * ambientVisibility_1) + ((albedo * 2.755199909210205078125) + vec3(0.69029998779296875))) * ambientVisibility_1);
                                                                                                                        if (gi.probeOrigin.w > 0.5)
                                                                                                                        {
                                                                                                                            lampGridded = _6860;
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            lampGridded = false;
                                                                                                                        }
                                                                                                                        if (lampGridded)
                                                                                                                        {
                                                                                                                            lampLight = mix(vec3(1.0), _19759, vec3(0.5));
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            lampLight = _19759;
                                                                                                                        }
                                                                                                                        indirect_1 = indirect * lampLight;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        indirect_1 = indirect;
                                                                                                                    }
                                                                                                                    float _7121 = clamp(dot(normal, _5019), 9.9999997473787516355514526367188e-05, 1.0);
                                                                                                                    vec3 _7127 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                                                    float _19762 = 1.0 - roughness;
                                                                                                                    float _19773 = 1.03999996185302734375 * (((min(_19762 * _19762, exp2((-9.27999973297119140625) * _7121)) * _19762) + 0.0425000004470348358154296875) - (0.0274999998509883880615234375 * roughness));
                                                                                                                    vec2 _19778 = vec2((1.03999996185302734375 - (0.572000026702880859375 * roughness)) - _19773, ((0.02199999988079071044921875 * roughness) - 0.039999999105930328369140625) + _19773);
                                                                                                                    vec3 ambientSpecular_1 = ((indirect * 0.3183098733425140380859375) * ((_7127 * _19778.x) + vec3(clamp(50.0 * _7127.y, 0.0, 1.0) * _19778.y))) * clamp((pow(_7121 + ambientVisibility_1, roughness * roughness) - 1.0) + ambientVisibility_1, 0.0, 1.0);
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
                                                                                                                        vec3 _19791 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                        float _19792 = dot(_1864, worldRayToPixel);
                                                                                                                        float _19819 = 1.6400001049041748046875 + (_19792 * (-1.60000002384185791015625));
                                                                                                                        vec3 _19807 = ((((((diffuseColour * 0.3183098733425140380859375) * indirect_1) + ambientSpecular_2) + sunLight) + bakedShare) * _19791) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19792 * _19792)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19819) * sqrt(max(_19819, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19791) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                        vec3 _19827;
                                                                                                                        {
                                                                                                                            if (gi.fog.z <= 0.0)
                                                                                                                            {
                                                                                                                                _19827 = _19807;
                                                                                                                            }
                                                                                                                            else
                                                                                                                            {
                                                                                                                                vec4 _19857 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                                _19827 = (_19807 * _19857.w) + _19857.xyz;
                                                                                                                            }
                                                                                                                        }
                                                                                                                        entryPointParam_fragmentMain = vec4(_19827, 1.0);
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        vec4 _19867 = vec4(normal, 1.0);
                                                                                                                        vec4 _19883 = _19867.xyzz * _19867.yzzx;
                                                                                                                        vec3 _19915 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                        float _19916 = dot(_1864, worldRayToPixel);
                                                                                                                        float _19943 = 1.6400001049041748046875 + (_19916 * (-1.60000002384185791015625));
                                                                                                                        vec3 _19931 = (((((((albedo * indirect_1) * light.sunColourScale.w) + (max(vec3(0.0), (vec3(dot(texelFetch(_22328, ivec2(0), 0), _19867), dot(texelFetch(_22328, ivec2(1, 0), 0), _19867), dot(texelFetch(_22328, ivec2(2, 0), 0), _19867)) + vec3(dot(texelFetch(_22328, ivec2(3, 0), 0), _19883), dot(texelFetch(_22328, ivec2(4, 0), 0), _19883), dot(texelFetch(_22328, ivec2(5, 0), 0), _19883))) + (texelFetch(_22328, ivec2(6, 0), 0).xyz * ((normal.x * normal.x) - (normal.y * normal.y)))) * diffuseColour)) + ambientSpecular_2) + sunLight) + bakedShare) * _19915) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19916 * _19916)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19943) * sqrt(max(_19943, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19915) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                        vec3 _19951;
                                                                                                                        {
                                                                                                                            if (gi.fog.z <= 0.0)
                                                                                                                            {
                                                                                                                                _19951 = _19931;
                                                                                                                            }
                                                                                                                            else
                                                                                                                            {
                                                                                                                                vec4 _19981 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                                _19951 = (_19931 * _19981.w) + _19981.xyz;
                                                                                                                            }
                                                                                                                        }
                                                                                                                        entryPointParam_fragmentMain = vec4(_19951, 1.0);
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
                                                                                                                    indirect = textureLod(_22295, input_uv, 0.0).xyz * gi.giParams.x;
                                                                                                                }
                                                                                                                float ambientVisibility = _7541.w;
                                                                                                                if (gi.giParams.z > 0.5)
                                                                                                                {
                                                                                                                    trust = ambientVisibility * textureLod(_22293, input_uv, 0.0).x;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    trust = ambientVisibility;
                                                                                                                }
                                                                                                                float ambientVisibility_1 = clamp(trust + (buried * 0.5), 0.0, 1.0) * (1.0 - (0.20000000298023223876953125 * _21498));
                                                                                                                vec3 indirect_1;
                                                                                                                if (ambientVisibility_1 < 1.0)
                                                                                                                {
                                                                                                                    vec3 _19759 = max(vec3(ambientVisibility_1), ((((((albedo * 2.040400028228759765625) - vec3(0.3323999941349029541015625)) * ambientVisibility_1) + (vec3(0.6417000293731689453125) - (albedo * 4.79510021209716796875))) * ambientVisibility_1) + ((albedo * 2.755199909210205078125) + vec3(0.69029998779296875))) * ambientVisibility_1);
                                                                                                                    if (gi.probeOrigin.w > 0.5)
                                                                                                                    {
                                                                                                                        lampGridded = _6860;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        lampGridded = false;
                                                                                                                    }
                                                                                                                    if (lampGridded)
                                                                                                                    {
                                                                                                                        lampLight = mix(vec3(1.0), _19759, vec3(0.5));
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        lampLight = _19759;
                                                                                                                    }
                                                                                                                    indirect_1 = indirect * lampLight;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    indirect_1 = indirect;
                                                                                                                }
                                                                                                                float _7121 = clamp(dot(normal, _5019), 9.9999997473787516355514526367188e-05, 1.0);
                                                                                                                vec3 _7127 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                                                float _19762 = 1.0 - roughness;
                                                                                                                float _19773 = 1.03999996185302734375 * (((min(_19762 * _19762, exp2((-9.27999973297119140625) * _7121)) * _19762) + 0.0425000004470348358154296875) - (0.0274999998509883880615234375 * roughness));
                                                                                                                vec2 _19778 = vec2((1.03999996185302734375 - (0.572000026702880859375 * roughness)) - _19773, ((0.02199999988079071044921875 * roughness) - 0.039999999105930328369140625) + _19773);
                                                                                                                vec3 ambientSpecular_1 = ((indirect * 0.3183098733425140380859375) * ((_7127 * _19778.x) + vec3(clamp(50.0 * _7127.y, 0.0, 1.0) * _19778.y))) * clamp((pow(_7121 + ambientVisibility_1, roughness * roughness) - 1.0) + ambientVisibility_1, 0.0, 1.0);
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
                                                                                                                    vec3 _19791 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                    float _19792 = dot(_1864, worldRayToPixel);
                                                                                                                    float _19819 = 1.6400001049041748046875 + (_19792 * (-1.60000002384185791015625));
                                                                                                                    vec3 _19807 = ((((((diffuseColour * 0.3183098733425140380859375) * indirect_1) + ambientSpecular_2) + sunLight) + bakedShare) * _19791) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19792 * _19792)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19819) * sqrt(max(_19819, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19791) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                    vec3 _19827;
                                                                                                                    {
                                                                                                                        if (gi.fog.z <= 0.0)
                                                                                                                        {
                                                                                                                            _19827 = _19807;
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            vec4 _19857 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                            _19827 = (_19807 * _19857.w) + _19857.xyz;
                                                                                                                        }
                                                                                                                    }
                                                                                                                    entryPointParam_fragmentMain = vec4(_19827, 1.0);
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    vec4 _19867 = vec4(normal, 1.0);
                                                                                                                    vec4 _19883 = _19867.xyzz * _19867.yzzx;
                                                                                                                    vec3 _19915 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                    float _19916 = dot(_1864, worldRayToPixel);
                                                                                                                    float _19943 = 1.6400001049041748046875 + (_19916 * (-1.60000002384185791015625));
                                                                                                                    vec3 _19931 = (((((((albedo * indirect_1) * light.sunColourScale.w) + (max(vec3(0.0), (vec3(dot(texelFetch(_22328, ivec2(0), 0), _19867), dot(texelFetch(_22328, ivec2(1, 0), 0), _19867), dot(texelFetch(_22328, ivec2(2, 0), 0), _19867)) + vec3(dot(texelFetch(_22328, ivec2(3, 0), 0), _19883), dot(texelFetch(_22328, ivec2(4, 0), 0), _19883), dot(texelFetch(_22328, ivec2(5, 0), 0), _19883))) + (texelFetch(_22328, ivec2(6, 0), 0).xyz * ((normal.x * normal.x) - (normal.y * normal.y)))) * diffuseColour)) + ambientSpecular_2) + sunLight) + bakedShare) * _19915) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19916 * _19916)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19943) * sqrt(max(_19943, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19915) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                    vec3 _19951;
                                                                                                                    {
                                                                                                                        if (gi.fog.z <= 0.0)
                                                                                                                        {
                                                                                                                            _19951 = _19931;
                                                                                                                        }
                                                                                                                        else
                                                                                                                        {
                                                                                                                            vec4 _19981 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                            _19951 = (_19931 * _19981.w) + _19981.xyz;
                                                                                                                        }
                                                                                                                    }
                                                                                                                    entryPointParam_fragmentMain = vec4(_19951, 1.0);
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
                                                                                                                indirect = textureLod(_22295, input_uv, 0.0).xyz * gi.giParams.x;
                                                                                                            }
                                                                                                            float ambientVisibility = _7541.w;
                                                                                                            if (gi.giParams.z > 0.5)
                                                                                                            {
                                                                                                                trust = ambientVisibility * textureLod(_22293, input_uv, 0.0).x;
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                trust = ambientVisibility;
                                                                                                            }
                                                                                                            float ambientVisibility_1 = clamp(trust + (buried * 0.5), 0.0, 1.0) * (1.0 - (0.20000000298023223876953125 * _21498));
                                                                                                            vec3 indirect_1;
                                                                                                            if (ambientVisibility_1 < 1.0)
                                                                                                            {
                                                                                                                vec3 _19759 = max(vec3(ambientVisibility_1), ((((((albedo * 2.040400028228759765625) - vec3(0.3323999941349029541015625)) * ambientVisibility_1) + (vec3(0.6417000293731689453125) - (albedo * 4.79510021209716796875))) * ambientVisibility_1) + ((albedo * 2.755199909210205078125) + vec3(0.69029998779296875))) * ambientVisibility_1);
                                                                                                                if (gi.probeOrigin.w > 0.5)
                                                                                                                {
                                                                                                                    lampGridded = _6860;
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    lampGridded = false;
                                                                                                                }
                                                                                                                if (lampGridded)
                                                                                                                {
                                                                                                                    lampLight = mix(vec3(1.0), _19759, vec3(0.5));
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    lampLight = _19759;
                                                                                                                }
                                                                                                                indirect_1 = indirect * lampLight;
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                indirect_1 = indirect;
                                                                                                            }
                                                                                                            float _7121 = clamp(dot(normal, _5019), 9.9999997473787516355514526367188e-05, 1.0);
                                                                                                            vec3 _7127 = mix(vec3(0.07999999821186065673828125 * specularLevel), albedo, vec3(_5007));
                                                                                                            float _19762 = 1.0 - roughness;
                                                                                                            float _19773 = 1.03999996185302734375 * (((min(_19762 * _19762, exp2((-9.27999973297119140625) * _7121)) * _19762) + 0.0425000004470348358154296875) - (0.0274999998509883880615234375 * roughness));
                                                                                                            vec2 _19778 = vec2((1.03999996185302734375 - (0.572000026702880859375 * roughness)) - _19773, ((0.02199999988079071044921875 * roughness) - 0.039999999105930328369140625) + _19773);
                                                                                                            vec3 ambientSpecular_1 = ((indirect * 0.3183098733425140380859375) * ((_7127 * _19778.x) + vec3(clamp(50.0 * _7127.y, 0.0, 1.0) * _19778.y))) * clamp((pow(_7121 + ambientVisibility_1, roughness * roughness) - 1.0) + ambientVisibility_1, 0.0, 1.0);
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
                                                                                                                vec3 _19791 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                float _19792 = dot(_1864, worldRayToPixel);
                                                                                                                float _19819 = 1.6400001049041748046875 + (_19792 * (-1.60000002384185791015625));
                                                                                                                vec3 _19807 = ((((((diffuseColour * 0.3183098733425140380859375) * indirect_1) + ambientSpecular_2) + sunLight) + bakedShare) * _19791) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19792 * _19792)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19819) * sqrt(max(_19819, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19791) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                vec3 _19827;
                                                                                                                {
                                                                                                                    if (gi.fog.z <= 0.0)
                                                                                                                    {
                                                                                                                        _19827 = _19807;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        vec4 _19857 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                        _19827 = (_19807 * _19857.w) + _19857.xyz;
                                                                                                                    }
                                                                                                                }
                                                                                                                entryPointParam_fragmentMain = vec4(_19827, 1.0);
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                vec4 _19867 = vec4(normal, 1.0);
                                                                                                                vec4 _19883 = _19867.xyzz * _19867.yzzx;
                                                                                                                vec3 _19915 = exp(vec3(-0.01024200022220611572265625, -0.01799800060689449310302734375, -0.03754000365734100341796875) * (_5985 * 0.001000000047497451305389404296875));
                                                                                                                float _19916 = dot(_1864, worldRayToPixel);
                                                                                                                float _19943 = 1.6400001049041748046875 + (_19916 * (-1.60000002384185791015625));
                                                                                                                vec3 _19931 = (((((((albedo * indirect_1) * light.sunColourScale.w) + (max(vec3(0.0), (vec3(dot(texelFetch(_22328, ivec2(0), 0), _19867), dot(texelFetch(_22328, ivec2(1, 0), 0), _19867), dot(texelFetch(_22328, ivec2(2, 0), 0), _19867)) + vec3(dot(texelFetch(_22328, ivec2(3, 0), 0), _19883), dot(texelFetch(_22328, ivec2(4, 0), 0), _19883), dot(texelFetch(_22328, ivec2(5, 0), 0), _19883))) + (texelFetch(_22328, ivec2(6, 0), 0).xyz * ((normal.x * normal.x) - (normal.y * normal.y)))) * diffuseColour)) + ambientSpecular_2) + sunLight) + bakedShare) * _19915) + ((((vec3(0.00580199994146823883056640625, 0.0135580003261566162109375, 0.033100001513957977294921875) * (0.0596831031143665313720703125 * (1.0 + (_19916 * _19916)))) + vec3(0.0039960001595318317413330078125 * (0.359999954700469970703125 / ((12.56637096405029296875 * _19943) * sqrt(max(_19943, 9.9999999392252902907785028219223e-09)))))) * sunIlluminance) * ((vec3(1.0) - _19915) * vec3(97.637176513671875, 55.561725616455078125, 26.6382503509521484375)));
                                                                                                                vec3 _19951;
                                                                                                                {
                                                                                                                    if (gi.fog.z <= 0.0)
                                                                                                                    {
                                                                                                                        _19951 = _19931;
                                                                                                                    }
                                                                                                                    else
                                                                                                                    {
                                                                                                                        vec4 _19981 = textureLod(_22281, vec3(input_uv, clamp(((log2(max((_5985 * gi.fog.x) + gi.fog.y, 9.9999999747524270787835121154785e-07)) * gi.fog.z) - 1.0) * gi.fog.w, 0.0, 1.0)), 0.0);
                                                                                                                        _19951 = (_19931 * _19981.w) + _19981.xyz;
                                                                                                                    }
                                                                                                                }
                                                                                                                entryPointParam_fragmentMain = vec4(_19951, 1.0);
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

