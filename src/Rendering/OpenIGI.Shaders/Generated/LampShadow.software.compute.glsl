#version 430
#extension GL_EXT_texture_shadow_lod : enable
#ifdef GL_EXT_texture_shadow_lod
#define spvShadowLod0(s, c) textureLod(s, c, 0.0)
#else
#define spvShadowLod0(s, c) textureGrad(s, c, vec2(0.0), vec2(0.0))
#endif
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

struct _Array_std140_vector_float_4_160
{
    vec4 data[160];
};

uniform vec2 _1784_comp[12] = vec2[](vec2(-0.3260000050067901611328125, -0.4059999883174896240234375), vec2(-0.839999973773956298828125, -0.07400000095367431640625), vec2(-0.69599997997283935546875, 0.4569999873638153076171875), vec2(-0.20299999415874481201171875, 0.620999991893768310546875), vec2(0.96200001239776611328125, -0.194999992847442626953125), vec2(0.472999989986419677734375, -0.4799999892711639404296875), vec2(0.518999993801116943359375, 0.767000019550323486328125), vec2(0.185000002384185791015625, -0.89300000667572021484375), vec2(0.507000029087066650390625, 0.064000003039836883544921875), vec2(0.89600002765655517578125, 0.412000000476837158203125), vec2(-0.3219999969005584716796875, -0.933000028133392333984375), vec2(-0.791999995708465576171875, -0.597999989986419677734375));

struct _Array_std140_vector_float_4_3840
{
    vec4 data[3840];
};

struct _Array_std140_vector_float_4_4
{
    vec4 data[4];
};

struct _Array_std140_matrix_float_4_4_240
{
    mat4 data[240];
};

struct _Array_std140_vector_float_4_120
{
    vec4 data[120];
};

struct _Array_std140_vector_int_4_40
{
    ivec4 data[40];
};

layout(binding = 0, std140) uniform Params_std140
{
    layout(row_major) mat4 viewToWorld;
    vec4 unproject;
    vec4 resolution;
    vec4 cameraFrame;
    vec4 sunLight;
    vec4 lampControl;
    vec4 lampSource;
    _Array_std140_vector_float_4_160 lampPositionRadius;
    _Array_std140_vector_float_4_160 lampColourIntensity;
    _Array_std140_vector_float_4_160 lampDirection;
    _Array_std140_vector_float_4_160 lampRect;
} p;

layout(binding = 0, std430) restrict readonly buffer StructuredBuffer
{
    uint _member0[];
} uLampGrid;

layout(binding = 1, std430) restrict readonly buffer uFieldRows
{
    vec4 _member0[];
} uFieldRows_1;

layout(binding = 2, std140) uniform CoarseParams_std140
{
    _Array_std140_vector_float_4_3840 record;
} c;

layout(binding = 1, std140) uniform FieldParams_std140
{
    _Array_std140_vector_float_4_4 origin;
    vec4 range;
    ivec4 levels;
    layout(row_major) _Array_std140_matrix_float_4_4_240 mapMatrix;
    _Array_std140_vector_float_4_120 mapDepth;
    _Array_std140_vector_int_4_40 mapSlot;
} f;

layout(binding = 0, rgba16f) uniform restrict writeonly image2D uVisibility;
layout(binding = 0) uniform sampler2D _5109;
layout(binding = 1) uniform sampler2D _5111;
layout(binding = 3) uniform sampler2D _5114;
layout(binding = 4) uniform sampler2DArray _5117;
layout(binding = 5) uniform sampler2DArrayShadow _5119;
layout(binding = 6) uniform sampler2DArray _5122;
layout(binding = 2) uniform sampler3D _5124;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    bool _4869 = false;
    bool _4683 = false;
    bool _4497 = false;
    bool _4186 = false;
    {
        ivec2 _205 = ivec2(gl_GlobalInvocationID.xy);
        bool _7;
        if (_205.x >= int(p.resolution.x))
        {
            _7 = true;
        }
        else
        {
            _7 = _205.y >= int(p.resolution.y);
        }
        if (!(_7))
        {
            int lampCount = int(p.lampControl.x + 0.5);
            if (lampCount <= 0)
            {
                imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(1.0, 0.0, 0.0, 0.0));
            }
            else
            {
                vec2 uv = (vec2(_205) + vec2(0.5)) * p.resolution.zw;
                vec4 _3066 = textureLod(_5109, uv, 0.0);
                float _3067 = _3066.x;
                if (_3067 <= 0.0)
                {
                    imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(1.0, 0.0, 0.0, 0.0));
                }
                else
                {
                    float _3096 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _3067)) * (p.unproject.w - p.unproject.z)));
                    vec2 _3073 = (uv * 2.0) - vec2(1.0);
                    vec3 _3083 = vec3((_3073.x * _3096) / p.unproject.x, ((-_3073.y) * _3096) / p.unproject.y, _3096);
                    vec3 _345 = normalize((textureLod(_5111, uv, 0.0).xyz * 2.0) - vec3(1.0));
                    float _358 = _3083.z;
                    float originLift = 0.07999999821186065673828125 + (0.0005000000237487256526947021484375 * _358);
                    vec3 _364 = ((vec4(_3083, 1.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz + p.cameraFrame.xyz) + (_345 * originLift);
                    bool rawNoise = p.lampControl.w > 0.5;
                    float frame;
                    if (rawNoise)
                    {
                        frame = 0.0;
                    }
                    else
                    {
                        frame = float(uint(p.cameraFrame.w) % 65536u);
                    }
                    vec3 pixelRandom;
                    if (rawNoise)
                    {
                        uvec3 _3177 = (uvec3(gl_GlobalInvocationID.xy, uint(p.cameraFrame.w) ^ 1435814677u) * uvec3(1664525u)) + uvec3(1013904223u);
                        _3177.x = _3177.x + (_3177.y * _3177.z);
                        _3177.y = _3177.y + (_3177.z * _3177.x);
                        _3177.z = _3177.z + (_3177.x * _3177.y);
                        uvec3 _3204 = _3177 ^ (_3177 >> uvec3(16u));
                        _3204.x = _3204.x + (_3204.y * _3204.z);
                        _3204.y = _3204.y + (_3204.z * _3204.x);
                        _3204.z = _3204.z + (_3204.x * _3204.y);
                        pixelRandom = vec3(_3204 >> uvec3(8u)) * 5.9604644775390625e-08;
                    }
                    else
                    {
                        uvec3 _3112 = (uvec3(gl_GlobalInvocationID.xy, 2654435769u) * uvec3(1664525u)) + uvec3(1013904223u);
                        _3112.x = _3112.x + (_3112.y * _3112.z);
                        _3112.y = _3112.y + (_3112.z * _3112.x);
                        _3112.z = _3112.z + (_3112.x * _3112.y);
                        uvec3 _3139 = _3112 ^ (_3112 >> uvec3(16u));
                        _3139.x = _3139.x + (_3139.y * _3139.z);
                        _3139.y = _3139.y + (_3139.z * _3139.x);
                        _3139.z = _3139.z + (_3139.x * _3139.y);
                        pixelRandom = vec3(_3139 >> uvec3(8u)) * 5.9604644775390625e-08;
                    }
                    float _496 = fract(pixelRandom.x + (frame * 0.61803400516510009765625));
                    int k = 0;
                    int chosen[2];
                    float pick[2];
                    for (;;)
                    {
                        if (!(k < 2))
                        {
                            break;
                        }
                        chosen[k] = -1;
                        pick[k] = fract(_496 + (float(k) * 0.5));
                        k++;
                        continue;
                    }
                    uint lampFirst = 0u;
                    uint lampListed = 0u;
                    bool _3226;
                    {
                        uint _3227;
                        bool _3244;
                        {
                            _3227 = 0u;
                            bool _3245;
                            if (uLampGrid._member0[0] == 0u)
                            {
                                _3245 = true;
                            }
                            else
                            {
                                _3245 = uLampGrid._member0[1] == 0u;
                            }
                            if (_3245)
                            {
                                _3244 = false;
                            }
                            else
                            {
                                float _3266 = uintBitsToFloat(uLampGrid._member0[3]);
                                int _3246;
                                if (_358 <= _3266)
                                {
                                    _3246 = 0;
                                }
                                else
                                {
                                    _3246 = int(floor(log2(_358 / _3266) * uintBitsToFloat(uLampGrid._member0[4])));
                                }
                                _3227 = (((uint(clamp(_3246, 0, int(uLampGrid._member0[2]) - 1)) * uLampGrid._member0[1]) + uint(clamp(int(floor(uv.y * uintBitsToFloat(uLampGrid._member0[6]))), 0, int(uLampGrid._member0[1]) - 1))) * uLampGrid._member0[0]) + uint(clamp(int(floor(uv.x * uintBitsToFloat(uLampGrid._member0[5]))), 0, int(uLampGrid._member0[0]) - 1));
                                _3244 = true;
                            }
                        }
                        if (!_3244)
                        {
                            lampFirst = 0u;
                            lampListed = 0u;
                            _3226 = false;
                        }
                        else
                        {
                            uint _3236 = _3227 * 41u;
                            lampListed = uLampGrid._member0[8u + _3236];
                            lampFirst = _3236 + 9u;
                            _3226 = true;
                        }
                    }
                    if (_3226)
                    {
                        k = int(lampListed);
                    }
                    else
                    {
                        k = lampCount;
                    }
                    vec3 _652 = (spvWorkaroundRowMajor(p.viewToWorld) * vec4(_345, 0.0)).xyz;
                    int n = 0;
                    float weightSum = 0.0;
                    float sunlit;
                    float visibleSum;
                    int i;
                    float _3324;
                    float _3345;
                    float _3374;
                    for (;;)
                    {
                        bool _82_ladder_break = false;
                        {
                            if (!(n < k))
                            {
                                _82_ladder_break = true;
                            }
                            else
                            {
                                if (_3226)
                                {
                                    uint _662 = uint(n);
                                    i = int((uLampGrid._member0[lampFirst + (_662 >> 2u)] >> ((_662 & 3u) * 8u)) & 255u);
                                }
                                else
                                {
                                    i = n;
                                }
                                vec3 toLightView = p.lampPositionRadius.data[i].xyz - _3083;
                                float _697 = dot(toLightView, toLightView);
                                {
                                    float _3328 = p.lampPositionRadius.data[i].w * p.lampPositionRadius.data[i].w;
                                    if (_697 >= _3328)
                                    {
                                        _3324 = 0.0;
                                    }
                                    else
                                    {
                                        float _3333 = _697 / max(_3328, 9.9999997473787516355514526367188e-05);
                                        float _3336 = clamp(1.0 - (_3333 * _3333), 0.0, 1.0);
                                        _3324 = _3336 * _3336;
                                    }
                                }
                                if (!(_3324 <= 0.0))
                                {
                                    vec3 centreDir = toLightView * inversesqrt(max(_697, 9.9999999392252902907785028219223e-09));
                                    if (dot(p.lampDirection.data[i].xyz, p.lampDirection.data[i].xyz) > 0.25)
                                    {
                                        float _3348 = length(p.lampDirection.data[i].xyz);
                                        float _3354 = max(dot(p.lampDirection.data[i].xyz / vec3(max(_3348, 9.9999997473787516355514526367188e-05)), -centreDir), 0.0);
                                        if (_3348 >= 1.5)
                                        {
                                            float _3363 = _3348 - 1.0;
                                            _3345 = smoothstep(_3363, mix(_3363, 1.0, 0.4000000059604644775390625), _3354);
                                        }
                                        else
                                        {
                                            _3345 = _3354;
                                        }
                                        float window = _3324 * _3345;
                                        if (!(window <= 0.0))
                                        {
                                            sunlit = window;
                                            float _790 = clamp(p.lampDirection.data[i].w, 0.0500000007450580596923828125, 1.0);
                                            if (dot(p.lampRect.data[i].xyz, p.lampRect.data[i].xyz) > 9.9999997473787516355514526367188e-05)
                                            {
                                                float _803 = clamp(p.lampRect.data[i].w, 0.0199999995529651641845703125, _790);
                                                {
                                                    vec3 _3378 = toLightView - p.lampRect.data[i].xyz;
                                                    vec3 _3379 = toLightView + p.lampRect.data[i].xyz;
                                                    float _3381 = max(dot(_3378, _3378), 9.9999999392252902907785028219223e-09);
                                                    float _3383 = max(dot(_3379, _3379), 9.9999999392252902907785028219223e-09);
                                                    float _3385 = max(dot(toLightView, toLightView), 9.9999999392252902907785028219223e-09);
                                                    float _3388 = dot(_652, _3378) * inversesqrt(_3381);
                                                    float _3391 = dot(_652, _3379) * inversesqrt(_3383);
                                                    if (max(_3388, _3391) <= 0.0)
                                                    {
                                                        _3374 = 0.0;
                                                    }
                                                    else
                                                    {
                                                        float _3396 = _803 * _803;
                                                        _3374 = max(max(clamp(_3388, 0.0, 1.0) / max(_3381, _3396), clamp(_3391, 0.0, 1.0) / max(_3383, _3396)), clamp(dot(_652, toLightView) * inversesqrt(_3385), 0.0, 1.0) / max(_3385, _3396));
                                                    }
                                                }
                                                visibleSum = _3374;
                                            }
                                            else
                                            {
                                                visibleSum = clamp(dot(_652, centreDir), 0.0, 1.0) / max(_697, _790 * _790);
                                            }
                                            float weight = ((2.0 * sunlit) * visibleSum) * dot(p.lampColourIntensity.data[i].xyz * p.lampColourIntensity.data[i].w, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
                                            if (!(weight <= 9.9999999747524270787835121154785e-07))
                                            {
                                                float weightSum_1 = weightSum + weight;
                                                float _893 = weight / max(weightSum_1, 9.9999999747524270787835121154785e-07);
                                                int k_1 = 0;
                                                for (;;)
                                                {
                                                    if (!(k_1 < 2))
                                                    {
                                                        break;
                                                    }
                                                    if (pick[k_1] < _893)
                                                    {
                                                        chosen[k_1] = i;
                                                        pick[k_1] /= max(_893, 9.9999999747524270787835121154785e-07);
                                                    }
                                                    else
                                                    {
                                                        pick[k_1] = (pick[k_1] - _893) / max(1.0 - _893, 9.9999999747524270787835121154785e-07);
                                                    }
                                                    pick[k_1] = min(pick[k_1], 0.999999940395355224609375);
                                                    k_1++;
                                                    continue;
                                                }
                                                weightSum = weightSum_1;
                                            }
                                        }
                                    }
                                    else
                                    {
                                        sunlit = _3324;
                                        float _790 = clamp(p.lampDirection.data[i].w, 0.0500000007450580596923828125, 1.0);
                                        if (dot(p.lampRect.data[i].xyz, p.lampRect.data[i].xyz) > 9.9999997473787516355514526367188e-05)
                                        {
                                            float _803 = clamp(p.lampRect.data[i].w, 0.0199999995529651641845703125, _790);
                                            {
                                                vec3 _3378 = toLightView - p.lampRect.data[i].xyz;
                                                vec3 _3379 = toLightView + p.lampRect.data[i].xyz;
                                                float _3381 = max(dot(_3378, _3378), 9.9999999392252902907785028219223e-09);
                                                float _3383 = max(dot(_3379, _3379), 9.9999999392252902907785028219223e-09);
                                                float _3385 = max(dot(toLightView, toLightView), 9.9999999392252902907785028219223e-09);
                                                float _3388 = dot(_652, _3378) * inversesqrt(_3381);
                                                float _3391 = dot(_652, _3379) * inversesqrt(_3383);
                                                if (max(_3388, _3391) <= 0.0)
                                                {
                                                    _3374 = 0.0;
                                                }
                                                else
                                                {
                                                    float _3396 = _803 * _803;
                                                    _3374 = max(max(clamp(_3388, 0.0, 1.0) / max(_3381, _3396), clamp(_3391, 0.0, 1.0) / max(_3383, _3396)), clamp(dot(_652, toLightView) * inversesqrt(_3385), 0.0, 1.0) / max(_3385, _3396));
                                                }
                                            }
                                            visibleSum = _3374;
                                        }
                                        else
                                        {
                                            visibleSum = clamp(dot(_652, centreDir), 0.0, 1.0) / max(_697, _790 * _790);
                                        }
                                        float weight = ((2.0 * sunlit) * visibleSum) * dot(p.lampColourIntensity.data[i].xyz * p.lampColourIntensity.data[i].w, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
                                        if (!(weight <= 9.9999999747524270787835121154785e-07))
                                        {
                                            float weightSum_1 = weightSum + weight;
                                            float _893 = weight / max(weightSum_1, 9.9999999747524270787835121154785e-07);
                                            int k_1 = 0;
                                            for (;;)
                                            {
                                                if (!(k_1 < 2))
                                                {
                                                    break;
                                                }
                                                if (pick[k_1] < _893)
                                                {
                                                    chosen[k_1] = i;
                                                    pick[k_1] /= max(_893, 9.9999999747524270787835121154785e-07);
                                                }
                                                else
                                                {
                                                    pick[k_1] = (pick[k_1] - _893) / max(1.0 - _893, 9.9999999747524270787835121154785e-07);
                                                }
                                                pick[k_1] = min(pick[k_1], 0.999999940395355224609375);
                                                k_1++;
                                                continue;
                                            }
                                            weightSum = weightSum_1;
                                        }
                                    }
                                }
                            }
                        }
                        if (_82_ladder_break)
                        {
                            break;
                        }
                        n++;
                        continue;
                    }
                    if (p.sunLight.w > 0.0)
                    {
                        _7 = weightSum > 0.0;
                    }
                    else
                    {
                        _7 = false;
                    }
                    if (_7)
                    {
                        sunlit = (p.sunLight.w * max(dot(_345, p.sunLight.xyz), 0.0)) * clamp(texelFetch(_5114, ivec3(_205, 0).xy, 0).x, 0.0, 1.0);
                    }
                    else
                    {
                        sunlit = 0.0;
                    }
                    if (weightSum <= 0.0)
                    {
                        _7 = true;
                    }
                    else
                    {
                        _7 = weightSum < p.lampSource.w;
                    }
                    if (_7)
                    {
                        _7 = true;
                    }
                    else
                    {
                        _7 = weightSum < (0.00999999977648258209228515625 * sunlit);
                    }
                    if (_7)
                    {
                        imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(1.0, 0.0, 0.0, 0.0));
                    }
                    else
                    {
                        k = 0;
                        visibleSum = 0.0;
                        float mappedLitSum = 0.0;
                        float blocked = 0.0;
                        float penumbraSum = 0.0;
                        float fieldRays = 0.0;
                        float nearMissSum = 0.0;
                        float penumbra;
                        vec3 emitting;
                        vec3 axis;
                        bool _42;
                        vec3 up;
                        bool _44;
                        bool onRect;
                        float blocked_1;
                        float penumbraSum_1;
                        float t;
                        float mapped;
                        float sourceWidth;
                        float _3414;
                        float _3416;
                        vec3 _3417;
                        vec4 _3418;
                        mat4 _3419;
                        int _3420;
                        int _3421;
                        int _3422;
                        bool _3424;
                        bool _3425;
                        vec3 _3426;
                        vec4 _3427;
                        mat4 _3428;
                        float _3433;
                        vec2 _3800;
                        vec2 _3832;
                        float _3847;
                        float _3890;
                        float _3925;
                        bool _3926;
                        bool _4187;
                        bool _4190;
                        bool _4191;
                        bool _4192;
                        bool _4194;
                        bool _4199;
                        float _4200;
                        float _4201;
                        bool _4202;
                        float _4203;
                        float _4204;
                        bool _4205;
                        bool _4206;
                        bool _4207;
                        bool _4208;
                        bool _4209;
                        float _4498;
                        bool _4500;
                        float _4684;
                        bool _4686;
                        float _4870;
                        bool _4872;
                        for (;;)
                        {
                            bool _134_ladder_break = false;
                            {
                                if (!(k < 2))
                                {
                                    _134_ladder_break = true;
                                }
                                else
                                {
                                    vec3 lampCentre = (vec4(p.lampPositionRadius.data[chosen[k]].xyz, 1.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz + p.cameraFrame.xyz;
                                    float _1037 = clamp(p.lampDirection.data[chosen[k]].w, 0.0199999995529651641845703125, p.lampSource.x);
                                    if (dot(p.lampDirection.data[chosen[k]].xyz, p.lampDirection.data[chosen[k]].xyz) > 0.25)
                                    {
                                        vec3 _1047 = normalize((vec4(p.lampDirection.data[chosen[k]].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz);
                                        emitting = _1047 * 0.0199999995529651641845703125;
                                        axis = _1047;
                                    }
                                    else
                                    {
                                        emitting = vec3(0.0);
                                        axis = normalize(lampCentre - _364);
                                    }
                                    vec2 _1068 = fract(pixelRandom.yz + (vec2(0.75487768650054931640625, 0.56984031200408935546875) * ((frame * 2.0) + float(k))));
                                    bool _1076 = dot(emitting, emitting) > 0.0;
                                    if (_1076)
                                    {
                                        _7 = p.lampRect.data[chosen[k]].w > 0.0;
                                    }
                                    else
                                    {
                                        _7 = false;
                                    }
                                    if (_7)
                                    {
                                        _42 = dot(p.lampRect.data[chosen[k]].xyz, p.lampRect.data[chosen[k]].xyz) > 0.0;
                                    }
                                    else
                                    {
                                        _42 = false;
                                    }
                                    if (_42)
                                    {
                                        vec3 halfLength = (vec4(p.lampRect.data[chosen[k]].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz;
                                        vec2 uv_1 = (_1068 * 2.0) - vec2(1.0);
                                        up = ((lampCentre + emitting) + (halfLength * uv_1.x)) + ((normalize(cross(axis, halfLength)) * p.lampRect.data[chosen[k]].w) * uv_1.y);
                                    }
                                    else
                                    {
                                        if (abs(axis.z) < 0.89999997615814208984375)
                                        {
                                            up = vec3(0.0, 0.0, 1.0);
                                        }
                                        else
                                        {
                                            up = vec3(1.0, 0.0, 0.0);
                                        }
                                        vec3 _1133 = normalize(cross(up, axis));
                                        float spread = sqrt(_1068.x) * _1037;
                                        float around = 6.283185482025146484375 * _1068.y;
                                        up = ((lampCentre + emitting) + (_1133 * (spread * cos(around)))) + (cross(axis, _1133) * (spread * sin(around)));
                                    }
                                    vec3 toTarget = up - _364;
                                    float _1156 = length(toTarget);
                                    if (_1076)
                                    {
                                        _44 = p.lampRect.data[chosen[k]].w > 0.0;
                                    }
                                    else
                                    {
                                        _44 = false;
                                    }
                                    if (_44)
                                    {
                                        onRect = dot(p.lampRect.data[chosen[k]].xyz, p.lampRect.data[chosen[k]].xyz) > 0.0;
                                    }
                                    else
                                    {
                                        onRect = false;
                                    }
                                    if (onRect)
                                    {
                                        penumbra = 0.0500000007450580596923828125;
                                    }
                                    else
                                    {
                                        penumbra = clamp(_1037 * 0.5, 0.0500000007450580596923828125, 0.20000000298023223876953125);
                                    }
                                    if (_1156 <= (penumbra + 0.0199999995529651641845703125))
                                    {
                                        visibleSum += 1.0;
                                        blocked_1 = blocked;
                                        penumbraSum_1 = penumbraSum;
                                    }
                                    else
                                    {
                                        float nearMiss = 0.0;
                                        if (onRect)
                                        {
                                            weightSum = length(p.lampRect.data[chosen[k]].xyz) + p.lampRect.data[chosen[k]].w;
                                        }
                                        else
                                        {
                                            weightSum = 2.0 * _1037;
                                        }
                                        {
                                            ivec4 _3415 = floatBitsToInt(uFieldRows_1._member0[1086 + (chosen[k] >> 2)]);
                                            int _3444 = chosen[k] & 3;
                                            if (_3415[_3444] < 0)
                                            {
                                                _3414 = -1.0;
                                            }
                                            else
                                            {
                                                int _3450 = _3415[_3444] & 255;
                                                int _3785 = _3450 * 4;
                                                mat4 _3799 = transpose(mat4(uFieldRows_1._member0[6 + _3785], uFieldRows_1._member0[_3785 + 7], uFieldRows_1._member0[_3785 + 8], uFieldRows_1._member0[_3785 + 9]));
                                                vec4 _3452 = vec4(_364 - p.cameraFrame.xyz, 1.0);
                                                vec4 _3453 = _3452 * _3799;
                                                if ((_3415[_3444] & 256) != 0)
                                                {
                                                    bool _3423 = false;
                                                    _3417 = vec3(0.0);
                                                    _3418 = _3453;
                                                    _3419 = _3799;
                                                    _3420 = 0;
                                                    _3421 = _3450;
                                                    for (;;)
                                                    {
                                                        if (_3420 < 6)
                                                        {
                                                            _3424 = !_3423;
                                                        }
                                                        else
                                                        {
                                                            _3424 = false;
                                                        }
                                                        if (!_3424)
                                                        {
                                                            break;
                                                        }
                                                        int _3510 = _3421 + _3420;
                                                        int _3817 = _3510 * 4;
                                                        mat4 _3831 = transpose(mat4(uFieldRows_1._member0[6 + _3817], uFieldRows_1._member0[_3817 + 7], uFieldRows_1._member0[_3817 + 8], uFieldRows_1._member0[_3817 + 9]));
                                                        vec4 _3512 = _3452 * _3831;
                                                        if (_3512.w > 9.9999997473787516355514526367188e-05)
                                                        {
                                                            vec3 _3518 = _3512.xyz / vec3(_3512.w);
                                                            if (all(lessThanEqual(abs(_3518.xy), vec2(1.0))))
                                                            {
                                                                _3425 = true;
                                                                _3426 = _3518;
                                                                _3427 = _3512;
                                                                _3428 = _3831;
                                                                _3422 = _3510;
                                                            }
                                                            else
                                                            {
                                                                _3425 = _3423;
                                                                _3426 = _3417;
                                                                _3427 = _3418;
                                                                _3428 = _3419;
                                                                _3422 = _3421;
                                                            }
                                                            _3423 = _3425;
                                                            _3417 = _3426;
                                                            _3418 = _3427;
                                                            _3419 = _3428;
                                                            _3421 = _3422;
                                                        }
                                                        _3420++;
                                                        continue;
                                                    }
                                                    if (!_3423)
                                                    {
                                                        _3414 = -2.0;
                                                    }
                                                    else
                                                    {
                                                        if (_3417.z < (-1.0))
                                                        {
                                                            _3414 = 1.0;
                                                        }
                                                        else
                                                        {
                                                            vec3 _3560 = vec3(_3419[0].xyz);
                                                            float _3562 = max(length(_3560), 0.001000000047497451305389404296875);
                                                            int _3836 = 966 + (_3421 >> 1);
                                                            if ((_3421 & 1) != 0)
                                                            {
                                                                _3832 = uFieldRows_1._member0[_3836].zw;
                                                            }
                                                            else
                                                            {
                                                                _3832 = uFieldRows_1._member0[_3836].xy;
                                                            }
                                                            float _3568 = _3832.y / ((-1.0) - _3832.x);
                                                            vec2 _3577 = vec2((_3417.x * 0.5) + 0.5, 0.5 - (_3417.y * 0.5));
                                                            uvec3 _3579 = uvec3(textureSize(_5117, 0));
                                                            uint _3580 = _3579.x;
                                                            float _3585 = float(max(_3580, 1u));
                                                            ivec2 _3591 = ivec2(int(_3580), int(_3579.y));
                                                            vec3 _3614 = vec3(dot(_3560, _345) / _3562, dot(vec3(_3419[1].xyz), _345) / _3562, dot(vec3(_3419[3].xyz), _345));
                                                            float _3615 = dot(_3614, vec3((_3417.x * _3418.w) / _3562, (_3417.y * _3418.w) / _3562, _3418.w));
                                                            float _3625 = (0.014999999664723873138427734375 + (0.0030000000260770320892333984375 * _3418.w)) + (1.5 * ((_3418.w * (2.0 / _3562)) / float(max(_3580, 1u))));
                                                            float _3626 = 2.0 / _3562;
                                                            float _3627 = weightSum / _3626;
                                                            float _3630 = max(_3418.w * 0.25, _3568 + 0.00999999977648258209228515625);
                                                            float _3639 = clamp(((_3627 * 0.5) * max(_3418.w - _3630, 0.0)) / (_3630 * _3418.w), 2.0 / _3585, 32.0 / _3585);
                                                            _3420 = -2;
                                                            _3416 = 0.0;
                                                            float _3432 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_3420 <= 2))
                                                                {
                                                                    break;
                                                                }
                                                                _3422 = -2;
                                                                _3433 = _3416;
                                                                float _3434 = _3432;
                                                                for (;;)
                                                                {
                                                                    if (!(_3422 <= 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3665 = _3577 + (vec2(float(_3422), float(_3420)) * (_3639 * 0.5));
                                                                    vec4 _3676 = texelFetch(_5117, ivec4(clamp(ivec2(_3665 * vec2(_3591)), ivec2(0), _3591 - ivec2(1)), _3421, 0).xyz, 0);
                                                                    float _3677 = _3676.x;
                                                                    float _3860 = dot(_3614, vec3(vec2((_3665.x * 2.0) - 1.0, 1.0 - (_3665.y * 2.0)) / vec2(_3562), 1.0));
                                                                    if (abs(_3860) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3847 = _3615 / _3860;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3847 = _3418.w;
                                                                    }
                                                                    float _3867 = 2.0 * ((length(_3665 - _3577) * _3626) * _3418.w);
                                                                    if (_3677 < (((_3832.x + (_3832.y / max(max(clamp(_3847, _3418.w - _3867, _3418.w + _3867) - _3625, _3568 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5))
                                                                    {
                                                                        _3433 += (_3832.y / min(((_3677 * 2.0) - 1.0) - _3832.x, -9.9999999747524270787835121154785e-07));
                                                                        _3434 += 1.0;
                                                                    }
                                                                    _3422++;
                                                                    continue;
                                                                }
                                                                _3420++;
                                                                _3416 = _3433;
                                                                _3432 = _3434;
                                                                continue;
                                                            }
                                                            if (_3432 <= 0.0)
                                                            {
                                                                _3414 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                float _3716 = max(_3416 / _3432, 0.0500000007450580596923828125);
                                                                float _3724 = clamp(((_3627 * max(_3418.w - _3716, 0.0)) / (_3716 * _3418.w)) * 0.5, 1.0 / _3585, 24.0 / _3585);
                                                                float _3731 = fract(52.98291778564453125 * fract(dot(_3577 * vec2(_3591), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                float _3732 = sin(_3731);
                                                                float _3733 = cos(_3731);
                                                                _3422 = 0;
                                                                _3433 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_3422 < 12))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3754 = vec2((_1784_comp[_3422].x * _3733) - (_1784_comp[_3422].y * _3732), (_1784_comp[_3422].x * _3732) + (_1784_comp[_3422].y * _3733)) * _3724;
                                                                    vec2 _3755 = _3577 + _3754;
                                                                    float _3903 = dot(_3614, vec3(vec2((_3755.x * 2.0) - 1.0, 1.0 - (_3755.y * 2.0)) / vec2(_3562), 1.0));
                                                                    if (abs(_3903) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3890 = _3615 / _3903;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3890 = _3418.w;
                                                                    }
                                                                    float _3910 = 2.0 * ((length(_3754) * _3626) * _3418.w);
                                                                    _3422++;
                                                                    _3433 += spvShadowLod0(_5119, vec4(vec3(_3755, float(_3421)), ((_3832.x + (_3832.y / max(max(clamp(_3890, _3418.w - _3910, _3418.w + _3910) - _3625, _3568 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5));
                                                                    continue;
                                                                }
                                                                _3414 = _3433 * 0.083333335816860198974609375;
                                                            }
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    int _3804 = 966 + (_3450 >> 1);
                                                    if ((_3415[_3444] & 1) != 0)
                                                    {
                                                        _3800 = uFieldRows_1._member0[_3804].zw;
                                                    }
                                                    else
                                                    {
                                                        _3800 = uFieldRows_1._member0[_3804].xy;
                                                    }
                                                    float _3461 = _3800.y / ((-1.0) - _3800.x);
                                                    if (_3453.w <= _3461)
                                                    {
                                                        _3414 = 1.0;
                                                    }
                                                    else
                                                    {
                                                        vec3 _3468 = _3453.xyz / vec3(_3453.w);
                                                        if (any(greaterThan(abs(_3468.xy), vec2(0.980000019073486328125))))
                                                        {
                                                            vec3 _3485 = vec3(_3453.xy / vec2(max(length(vec3(_3799[0].xyz)), 0.001000000047497451305389404296875)), _3453.w - _3461);
                                                            if (dot(_3485, _3485) < 2.25)
                                                            {
                                                                _3416 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                _3416 = -2.0;
                                                            }
                                                            _3414 = _3416;
                                                        }
                                                        else
                                                        {
                                                            _3418 = _3453;
                                                            _3419 = _3799;
                                                            _3417 = _3468;
                                                            _3421 = _3450;
                                                            vec3 _3560 = vec3(_3419[0].xyz);
                                                            float _3562 = max(length(_3560), 0.001000000047497451305389404296875);
                                                            int _3836 = 966 + (_3421 >> 1);
                                                            if ((_3421 & 1) != 0)
                                                            {
                                                                _3832 = uFieldRows_1._member0[_3836].zw;
                                                            }
                                                            else
                                                            {
                                                                _3832 = uFieldRows_1._member0[_3836].xy;
                                                            }
                                                            float _3568 = _3832.y / ((-1.0) - _3832.x);
                                                            vec2 _3577 = vec2((_3417.x * 0.5) + 0.5, 0.5 - (_3417.y * 0.5));
                                                            uvec3 _3579 = uvec3(textureSize(_5117, 0));
                                                            uint _3580 = _3579.x;
                                                            float _3585 = float(max(_3580, 1u));
                                                            ivec2 _3591 = ivec2(int(_3580), int(_3579.y));
                                                            vec3 _3614 = vec3(dot(_3560, _345) / _3562, dot(vec3(_3419[1].xyz), _345) / _3562, dot(vec3(_3419[3].xyz), _345));
                                                            float _3615 = dot(_3614, vec3((_3417.x * _3418.w) / _3562, (_3417.y * _3418.w) / _3562, _3418.w));
                                                            float _3625 = (0.014999999664723873138427734375 + (0.0030000000260770320892333984375 * _3418.w)) + (1.5 * ((_3418.w * (2.0 / _3562)) / float(max(_3580, 1u))));
                                                            float _3626 = 2.0 / _3562;
                                                            float _3627 = weightSum / _3626;
                                                            float _3630 = max(_3418.w * 0.25, _3568 + 0.00999999977648258209228515625);
                                                            float _3639 = clamp(((_3627 * 0.5) * max(_3418.w - _3630, 0.0)) / (_3630 * _3418.w), 2.0 / _3585, 32.0 / _3585);
                                                            _3420 = -2;
                                                            _3416 = 0.0;
                                                            float _3432 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_3420 <= 2))
                                                                {
                                                                    break;
                                                                }
                                                                _3422 = -2;
                                                                _3433 = _3416;
                                                                float _3434 = _3432;
                                                                for (;;)
                                                                {
                                                                    if (!(_3422 <= 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3665 = _3577 + (vec2(float(_3422), float(_3420)) * (_3639 * 0.5));
                                                                    vec4 _3676 = texelFetch(_5117, ivec4(clamp(ivec2(_3665 * vec2(_3591)), ivec2(0), _3591 - ivec2(1)), _3421, 0).xyz, 0);
                                                                    float _3677 = _3676.x;
                                                                    float _3860 = dot(_3614, vec3(vec2((_3665.x * 2.0) - 1.0, 1.0 - (_3665.y * 2.0)) / vec2(_3562), 1.0));
                                                                    if (abs(_3860) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3847 = _3615 / _3860;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3847 = _3418.w;
                                                                    }
                                                                    float _3867 = 2.0 * ((length(_3665 - _3577) * _3626) * _3418.w);
                                                                    if (_3677 < (((_3832.x + (_3832.y / max(max(clamp(_3847, _3418.w - _3867, _3418.w + _3867) - _3625, _3568 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5))
                                                                    {
                                                                        _3433 += (_3832.y / min(((_3677 * 2.0) - 1.0) - _3832.x, -9.9999999747524270787835121154785e-07));
                                                                        _3434 += 1.0;
                                                                    }
                                                                    _3422++;
                                                                    continue;
                                                                }
                                                                _3420++;
                                                                _3416 = _3433;
                                                                _3432 = _3434;
                                                                continue;
                                                            }
                                                            if (_3432 <= 0.0)
                                                            {
                                                                _3414 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                float _3716 = max(_3416 / _3432, 0.0500000007450580596923828125);
                                                                float _3724 = clamp(((_3627 * max(_3418.w - _3716, 0.0)) / (_3716 * _3418.w)) * 0.5, 1.0 / _3585, 24.0 / _3585);
                                                                float _3731 = fract(52.98291778564453125 * fract(dot(_3577 * vec2(_3591), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                float _3732 = sin(_3731);
                                                                float _3733 = cos(_3731);
                                                                _3422 = 0;
                                                                _3433 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_3422 < 12))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3754 = vec2((_1784_comp[_3422].x * _3733) - (_1784_comp[_3422].y * _3732), (_1784_comp[_3422].x * _3732) + (_1784_comp[_3422].y * _3733)) * _3724;
                                                                    vec2 _3755 = _3577 + _3754;
                                                                    float _3903 = dot(_3614, vec3(vec2((_3755.x * 2.0) - 1.0, 1.0 - (_3755.y * 2.0)) / vec2(_3562), 1.0));
                                                                    if (abs(_3903) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3890 = _3615 / _3903;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3890 = _3418.w;
                                                                    }
                                                                    float _3910 = 2.0 * ((length(_3754) * _3626) * _3418.w);
                                                                    _3422++;
                                                                    _3433 += spvShadowLod0(_5119, vec4(vec3(_3755, float(_3421)), ((_3832.x + (_3832.y / max(max(clamp(_3890, _3418.w - _3910, _3418.w + _3910) - _3625, _3568 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5));
                                                                    continue;
                                                                }
                                                                _3414 = _3433 * 0.083333335816860198974609375;
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        if (_3414 == (-1.0))
                                        {
                                            vec3 _1870 = _364 - p.cameraFrame.xyz;
                                            {
                                                if (chosen[k] < 0)
                                                {
                                                    _3926 = true;
                                                }
                                                else
                                                {
                                                    _3926 = chosen[k] >= 160;
                                                }
                                                if (_3926)
                                                {
                                                    _3925 = -1.0;
                                                }
                                                else
                                                {
                                                    int _3950 = chosen[k] * 6;
                                                    if (c.record.data[(chosen[k] * 24) + 3].z <= 0.0)
                                                    {
                                                        _3925 = -1.0;
                                                    }
                                                    else
                                                    {
                                                        uvec3 _3962 = uvec3(textureSize(_5122, 0));
                                                        uint _3927 = _3962.x;
                                                        uint _3928 = _3962.y;
                                                        float _3930 = 0.25;
                                                        int _3931 = 0;
                                                        for (;;)
                                                        {
                                                            if (!(_3931 < 6))
                                                            {
                                                                break;
                                                            }
                                                            int _3977 = ((_3950 + _3931) * 4) + 2;
                                                            _3930 = max(_3930, dot(c.record.data[_3977].xyz, _1870) + c.record.data[_3977].w);
                                                            _3931++;
                                                            continue;
                                                        }
                                                        vec3 _4001 = _1870 + (_345 * (0.0500000007450580596923828125 + (1.5 * ((_3930 * 2.0) / float(max(_3927, 1u))))));
                                                        float _3932 = -1000000015047466219876688855040.0;
                                                        int _3933 = _3950;
                                                        _3931 = 0;
                                                        for (;;)
                                                        {
                                                            if (!(_3931 < 6))
                                                            {
                                                                break;
                                                            }
                                                            int _4011 = _3950 + _3931;
                                                            int _4013 = (_4011 * 4) + 2;
                                                            float _4019 = dot(c.record.data[_4013].xyz, _4001) + c.record.data[_4013].w;
                                                            if (_4019 > _3932)
                                                            {
                                                                _3932 = _4019;
                                                                _3933 = _4011;
                                                            }
                                                            _3931++;
                                                            continue;
                                                        }
                                                        int _4031 = _3933 * 4;
                                                        int _4032 = _4031 + 3;
                                                        if (c.record.data[_4032].z <= 0.0)
                                                        {
                                                            _3925 = -1.0;
                                                        }
                                                        else
                                                        {
                                                            int _4041 = _4031 + 1;
                                                            if (_3932 <= (c.record.data[_4032].y / ((-1.0) - c.record.data[_4032].x)))
                                                            {
                                                                _3925 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                vec2 _4063 = vec2(dot(c.record.data[_4031].xyz, _4001) + c.record.data[_4031].w, dot(c.record.data[_4041].xyz, _4001) + c.record.data[_4041].w) / vec2(_3932);
                                                                ivec2 _4075 = ivec2(int(_3927), int(_3928));
                                                                float _4089 = (0.0500000007450580596923828125 + (0.004999999888241291046142578125 * _3932)) + (2.0 * ((_3932 * (2.0 / max(length(c.record.data[_4031].xyz), 0.001000000047497451305389404296875))) / float(max(_3927, 1u))));
                                                                int _4092 = int(c.record.data[_4032].w + 0.5);
                                                                vec2 _4096 = (vec2((_4063.x * 0.5) + 0.5, 0.5 - (_4063.y * 0.5)) * vec2(_4075)) - vec2(0.5);
                                                                vec2 _4097 = floor(_4096);
                                                                ivec2 _4100 = ivec2(_4097) - ivec2(1);
                                                                vec2 _4101 = _4096 - _4097;
                                                                int _3936 = 0;
                                                                float _3934 = 0.0;
                                                                float _3935 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_3936 < 4))
                                                                    {
                                                                        break;
                                                                    }
                                                                    int _3938 = 0;
                                                                    float _3937 = _3935;
                                                                    for (;;)
                                                                    {
                                                                        if (!(_3938 < 4))
                                                                        {
                                                                            break;
                                                                        }
                                                                        int _4120 = _3938;
                                                                        vec2 _4185 = clamp(vec2(1.0) - (abs(vec2(float(_4120) - 1.0, float(_3936) - 1.0) - _4101) * vec2(0.5)), vec2(0.0), vec2(1.0));
                                                                        float _4152 = _4185.x * _4185.y;
                                                                        if ((c.record.data[_4032].y / min(((texelFetch(_5122, ivec4(clamp(_4100 + ivec2(_4120, _3936), ivec2(0), _4075 - ivec2(1)), _4092, 0).xyz, 0).x * 2.0) - 1.0) - c.record.data[_4032].x, -9.9999999747524270787835121154785e-07)) >= (_3932 - _4089))
                                                                        {
                                                                            _3930 = _4152;
                                                                        }
                                                                        else
                                                                        {
                                                                            _3930 = 0.0;
                                                                        }
                                                                        _3938++;
                                                                        _3934 += _3930;
                                                                        _3937 += _4152;
                                                                        continue;
                                                                    }
                                                                    _3936++;
                                                                    _3935 = _3937;
                                                                    continue;
                                                                }
                                                                _3925 = _3934 / max(_3935, 9.9999997473787516355514526367188e-05);
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                            mapped = _3925;
                                        }
                                        else
                                        {
                                            mapped = _3414;
                                        }
                                        if (mapped >= 0.0)
                                        {
                                            if (mapped < 1.0)
                                            {
                                                float _2228 = 1.0 - mapped;
                                                blocked_1 = blocked + _2228;
                                                penumbraSum_1 = penumbraSum + (_2228 * 0.0500000007450580596923828125);
                                            }
                                            else
                                            {
                                                blocked_1 = blocked;
                                                penumbraSum_1 = penumbraSum;
                                            }
                                            visibleSum += mapped;
                                            mappedLitSum += mapped;
                                        }
                                        else
                                        {
                                            vec3 rayDirection = toTarget / vec3(_1156);
                                            vec3 _2251 = _364 - p.cameraFrame.xyz;
                                            float _2253 = _1156 - penumbra;
                                            float _2255 = max(dot(rayDirection, _345), 0.0);
                                            if (_1076)
                                            {
                                                sunlit = dot(-rayDirection, axis);
                                            }
                                            else
                                            {
                                                sunlit = 0.0;
                                            }
                                            _4186 = false;
                                            {
                                                t = 0.0;
                                                float _4213 = min(_2253, 1.0);
                                                float _4188 = 0.0;
                                                int _4189 = 1;
                                                for (;;)
                                                {
                                                    if (!(_4189 <= 16))
                                                    {
                                                        break;
                                                    }
                                                    float _4225 = _4213 * (float(_4189) * 0.0625);
                                                    vec4 _4231 = spvWorkaroundRowMajor(p.viewToWorld) * vec4(_2251 + (rayDirection * _4225), 0.0);
                                                    float _4233 = _4231.z;
                                                    if (_4233 <= p.unproject.z)
                                                    {
                                                        break;
                                                    }
                                                    float _4466 = _4231.z;
                                                    vec2 _4477 = (vec2((_4231.x * p.unproject.x) / _4466, ((-_4231.y) * p.unproject.y) / _4466) * 0.5) + vec2(0.5);
                                                    if (any(lessThan(_4477, vec2(0.0))))
                                                    {
                                                        _4190 = true;
                                                    }
                                                    else
                                                    {
                                                        _4190 = any(greaterThan(_4477, vec2(1.0)));
                                                    }
                                                    if (_4190)
                                                    {
                                                        break;
                                                    }
                                                    vec4 _4482 = textureLod(_5109, _4477, 0.0);
                                                    float _4483 = _4482.x;
                                                    if (_4483 > 0.0)
                                                    {
                                                        float _4496 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _4483)) * (p.unproject.w - p.unproject.z)));
                                                        float _4257 = _4233 - _4496;
                                                        if (_4257 > 0.0199999995529651641845703125)
                                                        {
                                                            _4191 = _4257 < max(0.0500000007450580596923828125, 0.00999999977648258209228515625 * _4496);
                                                        }
                                                        else
                                                        {
                                                            _4191 = false;
                                                        }
                                                        if (_4191)
                                                        {
                                                            t = _4225;
                                                            _4186 = true;
                                                            _4187 = true;
                                                            break;
                                                        }
                                                    }
                                                    _4188 = _4225;
                                                    _4189++;
                                                    continue;
                                                }
                                                if (!(_4186))
                                                {
                                                    if (f.levels.x <= 0)
                                                    {
                                                        _4186 = true;
                                                        _4187 = false;
                                                    }
                                                    else
                                                    {
                                                        float _4288 = 0.5 * f.origin.data[0].w;
                                                        float _4290 = max(_4188, _4288);
                                                        float _4291 = _2253 - _4288;
                                                        vec3 _4293 = _2251 + (rayDirection * _4290);
                                                        _4497 = false;
                                                        {
                                                            _4192 = false;
                                                            int _4499 = 0;
                                                            for (;;)
                                                            {
                                                                bool _4511_ladder_break = false;
                                                                {
                                                                    if (!(_4499 < f.levels.x))
                                                                    {
                                                                        _4511_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _4527 = (_4293 - f.origin.data[_4499].xyz) / vec3(f.origin.data[_4499].w);
                                                                        float _4531 = float(f.levels.y) - 0.5;
                                                                        if (any(lessThan(_4527, vec3(0.5))))
                                                                        {
                                                                            _4500 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _4500 = any(greaterThan(_4527, vec3(_4531)));
                                                                        }
                                                                        if (!(_4500))
                                                                        {
                                                                            _4192 = true;
                                                                            float _4642 = ((textureLod(_5124, vec3(_4527.x / float(f.levels.y), _4527.y / float(f.levels.y), ((float(_4499) * float(f.levels.y)) + _4527.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4499];
                                                                            vec3 _4549 = min(_4527 - vec3(0.5), vec3(_4531) - _4527);
                                                                            float _4557 = clamp(1.0 - (min(_4549.x, min(_4549.y, _4549.z)) * 0.125), 0.0, 1.0);
                                                                            if (_4557 <= 0.0)
                                                                            {
                                                                                _4500 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4500 = (_4499 + 1) >= f.levels.x;
                                                                            }
                                                                            if (_4500)
                                                                            {
                                                                                _4497 = true;
                                                                                _4498 = _4642;
                                                                                _4511_ladder_break = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                int _4571 = _4499 + 1;
                                                                                vec3 _4578 = (_4293 - f.origin.data[_4571].xyz) / vec3(f.origin.data[_4571].w);
                                                                                if (any(lessThan(_4578, vec3(0.5))))
                                                                                {
                                                                                    _4500 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4500 = any(greaterThan(_4578, vec3(_4531)));
                                                                                }
                                                                                if (_4500)
                                                                                {
                                                                                    _4497 = true;
                                                                                    _4498 = _4642;
                                                                                    _4511_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4497 = true;
                                                                                    _4498 = mix(_4642, ((textureLod(_5124, vec3(_4578.x / float(f.levels.y), _4578.y / float(f.levels.y), ((float(_4571) * float(f.levels.y)) + _4578.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4571], _4557);
                                                                                    _4511_ladder_break = true;
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                if (_4511_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _4499++;
                                                                continue;
                                                            }
                                                            if (!(_4497))
                                                            {
                                                                _4497 = true;
                                                                _4498 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _4296 = _2251 + (rayDirection * _4291);
                                                        _4683 = false;
                                                        {
                                                            _4194 = false;
                                                            int _4685 = 0;
                                                            for (;;)
                                                            {
                                                                bool _4697_ladder_break = false;
                                                                {
                                                                    if (!(_4685 < f.levels.x))
                                                                    {
                                                                        _4697_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _4713 = (_4296 - f.origin.data[_4685].xyz) / vec3(f.origin.data[_4685].w);
                                                                        float _4717 = float(f.levels.y) - 0.5;
                                                                        if (any(lessThan(_4713, vec3(0.5))))
                                                                        {
                                                                            _4686 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _4686 = any(greaterThan(_4713, vec3(_4717)));
                                                                        }
                                                                        if (!(_4686))
                                                                        {
                                                                            _4194 = true;
                                                                            float _4828 = ((textureLod(_5124, vec3(_4713.x / float(f.levels.y), _4713.y / float(f.levels.y), ((float(_4685) * float(f.levels.y)) + _4713.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4685];
                                                                            vec3 _4735 = min(_4713 - vec3(0.5), vec3(_4717) - _4713);
                                                                            float _4743 = clamp(1.0 - (min(_4735.x, min(_4735.y, _4735.z)) * 0.125), 0.0, 1.0);
                                                                            if (_4743 <= 0.0)
                                                                            {
                                                                                _4686 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4686 = (_4685 + 1) >= f.levels.x;
                                                                            }
                                                                            if (_4686)
                                                                            {
                                                                                _4683 = true;
                                                                                _4684 = _4828;
                                                                                _4697_ladder_break = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                int _4757 = _4685 + 1;
                                                                                vec3 _4764 = (_4296 - f.origin.data[_4757].xyz) / vec3(f.origin.data[_4757].w);
                                                                                if (any(lessThan(_4764, vec3(0.5))))
                                                                                {
                                                                                    _4686 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4686 = any(greaterThan(_4764, vec3(_4717)));
                                                                                }
                                                                                if (_4686)
                                                                                {
                                                                                    _4683 = true;
                                                                                    _4684 = _4828;
                                                                                    _4697_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4683 = true;
                                                                                    _4684 = mix(_4828, ((textureLod(_5124, vec3(_4764.x / float(f.levels.y), _4764.y / float(f.levels.y), ((float(_4757) * float(f.levels.y)) + _4764.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4757], _4743);
                                                                                    _4697_ladder_break = true;
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                if (_4697_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _4685++;
                                                                continue;
                                                            }
                                                            if (!(_4683))
                                                            {
                                                                _4683 = true;
                                                                _4684 = 1000000.0;
                                                            }
                                                        }
                                                        _4190 = true;
                                                        float _4196 = 0.0;
                                                        int _4198 = 0;
                                                        float _4197 = _4290;
                                                        for (;;)
                                                        {
                                                            bool _4300_ladder_break = false;
                                                            {
                                                                if (_4198 < 64)
                                                                {
                                                                    _4191 = _4197 < _4291;
                                                                }
                                                                else
                                                                {
                                                                    _4191 = false;
                                                                }
                                                                if (!_4191)
                                                                {
                                                                    _4300_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _4314 = _2251 + (rayDirection * _4197);
                                                                    _4869 = false;
                                                                    {
                                                                        _4199 = false;
                                                                        _4200 = f.origin.data[0].w;
                                                                        int _4871 = 0;
                                                                        for (;;)
                                                                        {
                                                                            bool _4883_ladder_break = false;
                                                                            {
                                                                                if (!(_4871 < f.levels.x))
                                                                                {
                                                                                    _4883_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    vec3 _4899 = (_4314 - f.origin.data[_4871].xyz) / vec3(f.origin.data[_4871].w);
                                                                                    float _4903 = float(f.levels.y) - 0.5;
                                                                                    if (any(lessThan(_4899, vec3(0.5))))
                                                                                    {
                                                                                        _4872 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4872 = any(greaterThan(_4899, vec3(_4903)));
                                                                                    }
                                                                                    if (!(_4872))
                                                                                    {
                                                                                        _4199 = true;
                                                                                        float _5014 = ((textureLod(_5124, vec3(_4899.x / float(f.levels.y), _4899.y / float(f.levels.y), ((float(_4871) * float(f.levels.y)) + _4899.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4871];
                                                                                        _4200 = f.origin.data[_4871].w;
                                                                                        vec3 _4921 = min(_4899 - vec3(0.5), vec3(_4903) - _4899);
                                                                                        float _4929 = clamp(1.0 - (min(_4921.x, min(_4921.y, _4921.z)) * 0.125), 0.0, 1.0);
                                                                                        if (_4929 <= 0.0)
                                                                                        {
                                                                                            _4872 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _4872 = (_4871 + 1) >= f.levels.x;
                                                                                        }
                                                                                        if (_4872)
                                                                                        {
                                                                                            _4869 = true;
                                                                                            _4870 = _5014;
                                                                                            _4883_ladder_break = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            int _4943 = _4871 + 1;
                                                                                            vec3 _4950 = (_4314 - f.origin.data[_4943].xyz) / vec3(f.origin.data[_4943].w);
                                                                                            if (any(lessThan(_4950, vec3(0.5))))
                                                                                            {
                                                                                                _4872 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _4872 = any(greaterThan(_4950, vec3(_4903)));
                                                                                            }
                                                                                            if (_4872)
                                                                                            {
                                                                                                _4869 = true;
                                                                                                _4870 = _5014;
                                                                                                _4883_ladder_break = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _4200 = mix(f.origin.data[_4871].w, f.origin.data[_4943].w, _4929);
                                                                                                _4869 = true;
                                                                                                _4870 = mix(_5014, ((textureLod(_5124, vec3(_4950.x / float(f.levels.y), _4950.y / float(f.levels.y), ((float(_4943) * float(f.levels.y)) + _4950.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4943], _4929);
                                                                                                _4883_ladder_break = true;
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                            if (_4883_ladder_break)
                                                                            {
                                                                                break;
                                                                            }
                                                                            _4871++;
                                                                            continue;
                                                                        }
                                                                        if (!(_4869))
                                                                        {
                                                                            _4869 = true;
                                                                            _4870 = 1000000.0;
                                                                        }
                                                                    }
                                                                    if (!_4199)
                                                                    {
                                                                        _4186 = true;
                                                                        _4187 = false;
                                                                        _4300_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        if (_4190)
                                                                        {
                                                                            if (_4196 <= 0.0)
                                                                            {
                                                                                _4201 = _4197 + (1.5 * _4200);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4201 = _4196;
                                                                            }
                                                                            if (_4870 <= 0.0)
                                                                            {
                                                                                _4202 = _4197 < _4201;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4202 = false;
                                                                            }
                                                                            if (_4202)
                                                                            {
                                                                                _4197 += (_4200 * 0.25);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4202 = false;
                                                                                float _4359 = 0.25 * _4200;
                                                                                if (_4192)
                                                                                {
                                                                                    _4203 = _4498 + ((_4197 - _4290) * _2255);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4203 = originLift + (_4197 * _2255);
                                                                                }
                                                                                float _4372 = _1156 - _4197;
                                                                                bool _4373 = sunlit <= 0.0;
                                                                                if (_4373)
                                                                                {
                                                                                    _4204 = 1000000000.0;
                                                                                }
                                                                                else
                                                                                {
                                                                                    if (_4194)
                                                                                    {
                                                                                        _4188 = _4684 + ((_4291 - _4197) * sunlit);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4188 = _4372 * sunlit;
                                                                                    }
                                                                                    _4204 = _4188;
                                                                                }
                                                                                if (_4373)
                                                                                {
                                                                                    _4205 = _4372 < (1.5 * _4200);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4205 = false;
                                                                                }
                                                                                bool _4393 = _4870 < ((0.5 * _4200) * clamp(_4197 / (2.0 * _4200), 0.0, 1.0));
                                                                                if (_4393)
                                                                                {
                                                                                    if (_4205)
                                                                                    {
                                                                                        _4206 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4206 = _4870 >= (_4203 - _4359);
                                                                                    }
                                                                                    if (_4206)
                                                                                    {
                                                                                        _4207 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4207 = _4870 >= (_4204 - (0.25 * _4200));
                                                                                    }
                                                                                    _4206 = _4207;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4206 = false;
                                                                                }
                                                                                if (_4206)
                                                                                {
                                                                                    nearMiss = 1.0;
                                                                                }
                                                                                if (!_4205)
                                                                                {
                                                                                    _4207 = _4393;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4207 = false;
                                                                                }
                                                                                if (_4207)
                                                                                {
                                                                                    _4208 = _4870 < (_4203 - _4359);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4208 = false;
                                                                                }
                                                                                if (_4208)
                                                                                {
                                                                                    _4209 = _4870 < (_4204 - (0.25 * _4200));
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4209 = false;
                                                                                }
                                                                                if (_4209)
                                                                                {
                                                                                    t = _4197;
                                                                                    _4186 = true;
                                                                                    _4187 = true;
                                                                                    _4300_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4190 = _4202;
                                                                                    _4197 += max(_4870, _4200 * 0.25);
                                                                                }
                                                                            }
                                                                        }
                                                                        else
                                                                        {
                                                                            _4202 = _4190;
                                                                            _4201 = _4196;
                                                                            float _4359 = 0.25 * _4200;
                                                                            if (_4192)
                                                                            {
                                                                                _4203 = _4498 + ((_4197 - _4290) * _2255);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4203 = originLift + (_4197 * _2255);
                                                                            }
                                                                            float _4372 = _1156 - _4197;
                                                                            bool _4373 = sunlit <= 0.0;
                                                                            if (_4373)
                                                                            {
                                                                                _4204 = 1000000000.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                if (_4194)
                                                                                {
                                                                                    _4188 = _4684 + ((_4291 - _4197) * sunlit);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4188 = _4372 * sunlit;
                                                                                }
                                                                                _4204 = _4188;
                                                                            }
                                                                            if (_4373)
                                                                            {
                                                                                _4205 = _4372 < (1.5 * _4200);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4205 = false;
                                                                            }
                                                                            bool _4393 = _4870 < ((0.5 * _4200) * clamp(_4197 / (2.0 * _4200), 0.0, 1.0));
                                                                            if (_4393)
                                                                            {
                                                                                if (_4205)
                                                                                {
                                                                                    _4206 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4206 = _4870 >= (_4203 - _4359);
                                                                                }
                                                                                if (_4206)
                                                                                {
                                                                                    _4207 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4207 = _4870 >= (_4204 - (0.25 * _4200));
                                                                                }
                                                                                _4206 = _4207;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4206 = false;
                                                                            }
                                                                            if (_4206)
                                                                            {
                                                                                nearMiss = 1.0;
                                                                            }
                                                                            if (!_4205)
                                                                            {
                                                                                _4207 = _4393;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4207 = false;
                                                                            }
                                                                            if (_4207)
                                                                            {
                                                                                _4208 = _4870 < (_4203 - _4359);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4208 = false;
                                                                            }
                                                                            if (_4208)
                                                                            {
                                                                                _4209 = _4870 < (_4204 - (0.25 * _4200));
                                                                            }
                                                                            else
                                                                            {
                                                                                _4209 = false;
                                                                            }
                                                                            if (_4209)
                                                                            {
                                                                                t = _4197;
                                                                                _4186 = true;
                                                                                _4187 = true;
                                                                                _4300_ladder_break = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4190 = _4202;
                                                                                _4197 += max(_4870, _4200 * 0.25);
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                            if (_4300_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _4196 = _4201;
                                                            _4198++;
                                                            continue;
                                                        }
                                                        if (!(_4186))
                                                        {
                                                            _4186 = true;
                                                            _4187 = false;
                                                        }
                                                    }
                                                }
                                            }
                                            if (!_4187)
                                            {
                                                sourceWidth = visibleSum + 1.0;
                                                blocked_1 = blocked;
                                                penumbraSum_1 = penumbraSum;
                                            }
                                            else
                                            {
                                                if (onRect)
                                                {
                                                    sourceWidth = length(p.lampRect.data[chosen[k]].xyz) + p.lampRect.data[chosen[k]].w;
                                                }
                                                else
                                                {
                                                    sourceWidth = 2.0 * _1037;
                                                }
                                                float _2928 = sourceWidth;
                                                sourceWidth = visibleSum;
                                                blocked_1 = blocked + 1.0;
                                                penumbraSum_1 = penumbraSum + ((_2928 * t) / max(_1156 - t, 0.0500000007450580596923828125));
                                            }
                                            visibleSum = sourceWidth;
                                            fieldRays += 1.0;
                                            nearMissSum += nearMiss;
                                        }
                                    }
                                }
                            }
                            if (_134_ladder_break)
                            {
                                break;
                            }
                            k++;
                            blocked = blocked_1;
                            penumbraSum = penumbraSum_1;
                            continue;
                        }
                        if (blocked > 0.0)
                        {
                            penumbra = clamp(penumbraSum / blocked, 0.00200000009499490261077880859375, 1.0);
                        }
                        else
                        {
                            penumbra = 0.00200000009499490261077880859375;
                        }
                        if (f.levels.z == 2)
                        {
                            imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(mappedLitSum * 0.5, 0.00200000009499490261077880859375 + (fieldRays * 0.5), 0.0, 0.0));
                        }
                        else
                        {
                            if (f.levels.z != 0)
                            {
                                imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(blocked * 0.5, max(nearMissSum * 0.5, 0.00200000009499490261077880859375), 0.0, 0.0));
                            }
                            else
                            {
                                if (rawNoise)
                                {
                                    frame = _358;
                                }
                                else
                                {
                                    frame = 0.0;
                                }
                                imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(visibleSum * 0.5, penumbra, frame, 0.0));
                            }
                        }
                    }
                }
            }
        }
    }
}

