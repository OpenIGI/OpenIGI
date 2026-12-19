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

uniform vec2 _1789_comp[12] = vec2[](vec2(-0.3260000050067901611328125, -0.4059999883174896240234375), vec2(-0.839999973773956298828125, -0.07400000095367431640625), vec2(-0.69599997997283935546875, 0.4569999873638153076171875), vec2(-0.20299999415874481201171875, 0.620999991893768310546875), vec2(0.96200001239776611328125, -0.194999992847442626953125), vec2(0.472999989986419677734375, -0.4799999892711639404296875), vec2(0.518999993801116943359375, 0.767000019550323486328125), vec2(0.185000002384185791015625, -0.89300000667572021484375), vec2(0.507000029087066650390625, 0.064000003039836883544921875), vec2(0.89600002765655517578125, 0.412000000476837158203125), vec2(-0.3219999969005584716796875, -0.933000028133392333984375), vec2(-0.791999995708465576171875, -0.597999989986419677734375));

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
layout(binding = 0) uniform sampler2D _5095;
layout(binding = 1) uniform sampler2D _5097;
layout(binding = 3) uniform sampler2D _5100;
layout(binding = 4) uniform sampler2DArray _5103;
layout(binding = 5) uniform sampler2DArrayShadow _5105;
layout(binding = 6) uniform sampler2DArray _5108;
layout(binding = 2) uniform sampler3D _5110;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    bool _4855 = false;
    bool _4669 = false;
    bool _4483 = false;
    bool _4172 = false;
    {
        ivec2 _209 = ivec2(gl_GlobalInvocationID.xy);
        bool lampGridded;
        if (_209.x >= int(p.resolution.x))
        {
            lampGridded = true;
        }
        else
        {
            lampGridded = _209.y >= int(p.resolution.y);
        }
        if (!(lampGridded))
        {
            int lampCount = int(p.lampControl.x + 0.5);
            if (lampCount <= 0)
            {
                imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(1.0, 0.0, 0.0, 0.0));
            }
            else
            {
                vec2 uv = (vec2(_209) + vec2(0.5)) * p.resolution.zw;
                vec4 _3066 = textureLod(_5095, uv, 0.0);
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
                    vec3 _349 = normalize((textureLod(_5097, uv, 0.0).xyz * 2.0) - vec3(1.0));
                    float _362 = _3083.z;
                    float originLift = 0.07999999821186065673828125 + (0.0005000000237487256526947021484375 * _362);
                    vec3 _368 = ((vec4(_3083, 1.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz + p.cameraFrame.xyz) + (_349 * originLift);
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
                    float _500 = fract(pixelRandom.x + (frame * 0.61803400516510009765625));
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
                        pick[k] = fract(_500 + (float(k) * 0.5));
                        k++;
                        continue;
                    }
                    uint lampFirst = 0u;
                    uint lampListed = 0u;
                    uint lampCell;
                    bool _3226;
                    {
                        lampCell = 0u;
                        bool _3227;
                        if (uLampGrid._member0[0] == 0u)
                        {
                            _3227 = true;
                        }
                        else
                        {
                            _3227 = uLampGrid._member0[1] == 0u;
                        }
                        if (_3227)
                        {
                            _3226 = false;
                        }
                        else
                        {
                            float _3248 = uintBitsToFloat(uLampGrid._member0[3]);
                            int _3228;
                            if (_362 <= _3248)
                            {
                                _3228 = 0;
                            }
                            else
                            {
                                _3228 = int(floor(log2(_362 / _3248) * uintBitsToFloat(uLampGrid._member0[4])));
                            }
                            lampCell = (((uint(clamp(_3228, 0, int(uLampGrid._member0[2]) - 1)) * uLampGrid._member0[1]) + uint(clamp(int(floor(uv.y * uintBitsToFloat(uLampGrid._member0[6]))), 0, int(uLampGrid._member0[1]) - 1))) * uLampGrid._member0[0]) + uint(clamp(int(floor(uv.x * uintBitsToFloat(uLampGrid._member0[5]))), 0, int(uLampGrid._member0[0]) - 1));
                            _3226 = true;
                        }
                    }
                    if (_3226)
                    {
                        uint _3296 = lampCell * 32u;
                        uint _3297 = 8u + _3296;
                        lampListed = uLampGrid._member0[_3297];
                        lampFirst = _3296 + 9u;
                        lampGridded = uLampGrid._member0[_3297] != 4294967295u;
                    }
                    else
                    {
                        lampGridded = false;
                    }
                    if (lampGridded)
                    {
                        k = int(lampListed);
                    }
                    else
                    {
                        k = lampCount;
                    }
                    int n = 0;
                    float weightSum = 0.0;
                    float sunlit;
                    float visibleSum;
                    int i;
                    float _3310;
                    float _3331;
                    float _3360;
                    for (;;)
                    {
                        bool _86_ladder_break = false;
                        {
                            if (!(n < k))
                            {
                                _86_ladder_break = true;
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
                                vec3 toLightView = p.lampPositionRadius.data[i].xyz - _3083;
                                float _690 = dot(toLightView, toLightView);
                                {
                                    float _3314 = p.lampPositionRadius.data[i].w * p.lampPositionRadius.data[i].w;
                                    if (_690 >= _3314)
                                    {
                                        _3310 = 0.0;
                                    }
                                    else
                                    {
                                        float _3319 = _690 / max(_3314, 9.9999997473787516355514526367188e-05);
                                        float _3322 = clamp(1.0 - (_3319 * _3319), 0.0, 1.0);
                                        _3310 = _3322 * _3322;
                                    }
                                }
                                if (!(_3310 <= 0.0))
                                {
                                    vec3 toCentre = (vec4(toLightView, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz;
                                    vec3 centreDir = toCentre * inversesqrt(max(_690, 9.9999999392252902907785028219223e-09));
                                    if (dot(p.lampDirection.data[i].xyz, p.lampDirection.data[i].xyz) > 0.25)
                                    {
                                        vec3 _744 = (vec4(p.lampDirection.data[i].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz;
                                        float _3334 = length(_744);
                                        float _3340 = max(dot(_744 / vec3(max(_3334, 9.9999997473787516355514526367188e-05)), -centreDir), 0.0);
                                        if (_3334 >= 1.5)
                                        {
                                            float _3349 = _3334 - 1.0;
                                            _3331 = smoothstep(_3349, mix(_3349, 1.0, 0.4000000059604644775390625), _3340);
                                        }
                                        else
                                        {
                                            _3331 = _3340;
                                        }
                                        float window = _3310 * _3331;
                                        if (!(window <= 0.0))
                                        {
                                            sunlit = window;
                                            float _791 = clamp(p.lampDirection.data[i].w, 0.0500000007450580596923828125, 1.0);
                                            vec3 halfAxis = (vec4(p.lampRect.data[i].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz;
                                            if (dot(halfAxis, halfAxis) > 9.9999997473787516355514526367188e-05)
                                            {
                                                float _808 = clamp(p.lampRect.data[i].w, 0.0199999995529651641845703125, _791);
                                                {
                                                    vec3 _3364 = toCentre - halfAxis;
                                                    vec3 _3365 = toCentre + halfAxis;
                                                    float _3367 = max(dot(_3364, _3364), 9.9999999392252902907785028219223e-09);
                                                    float _3369 = max(dot(_3365, _3365), 9.9999999392252902907785028219223e-09);
                                                    float _3371 = max(dot(toCentre, toCentre), 9.9999999392252902907785028219223e-09);
                                                    float _3374 = dot(_349, _3364) * inversesqrt(_3367);
                                                    float _3377 = dot(_349, _3365) * inversesqrt(_3369);
                                                    if (max(_3374, _3377) <= 0.0)
                                                    {
                                                        _3360 = 0.0;
                                                    }
                                                    else
                                                    {
                                                        float _3382 = _808 * _808;
                                                        _3360 = max(max(clamp(_3374, 0.0, 1.0) / max(_3367, _3382), clamp(_3377, 0.0, 1.0) / max(_3369, _3382)), clamp(dot(_349, toCentre) * inversesqrt(_3371), 0.0, 1.0) / max(_3371, _3382));
                                                    }
                                                }
                                                visibleSum = _3360;
                                            }
                                            else
                                            {
                                                visibleSum = clamp(dot(_349, centreDir), 0.0, 1.0) / max(_690, _791 * _791);
                                            }
                                            float weight = ((2.0 * sunlit) * visibleSum) * dot(p.lampColourIntensity.data[i].xyz * p.lampColourIntensity.data[i].w, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
                                            if (!(weight <= 9.9999999747524270787835121154785e-07))
                                            {
                                                float weightSum_1 = weightSum + weight;
                                                float _898 = weight / max(weightSum_1, 9.9999999747524270787835121154785e-07);
                                                int k_1 = 0;
                                                for (;;)
                                                {
                                                    if (!(k_1 < 2))
                                                    {
                                                        break;
                                                    }
                                                    if (pick[k_1] < _898)
                                                    {
                                                        chosen[k_1] = i;
                                                        pick[k_1] /= max(_898, 9.9999999747524270787835121154785e-07);
                                                    }
                                                    else
                                                    {
                                                        pick[k_1] = (pick[k_1] - _898) / max(1.0 - _898, 9.9999999747524270787835121154785e-07);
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
                                        sunlit = _3310;
                                        float _791 = clamp(p.lampDirection.data[i].w, 0.0500000007450580596923828125, 1.0);
                                        vec3 halfAxis = (vec4(p.lampRect.data[i].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz;
                                        if (dot(halfAxis, halfAxis) > 9.9999997473787516355514526367188e-05)
                                        {
                                            float _808 = clamp(p.lampRect.data[i].w, 0.0199999995529651641845703125, _791);
                                            {
                                                vec3 _3364 = toCentre - halfAxis;
                                                vec3 _3365 = toCentre + halfAxis;
                                                float _3367 = max(dot(_3364, _3364), 9.9999999392252902907785028219223e-09);
                                                float _3369 = max(dot(_3365, _3365), 9.9999999392252902907785028219223e-09);
                                                float _3371 = max(dot(toCentre, toCentre), 9.9999999392252902907785028219223e-09);
                                                float _3374 = dot(_349, _3364) * inversesqrt(_3367);
                                                float _3377 = dot(_349, _3365) * inversesqrt(_3369);
                                                if (max(_3374, _3377) <= 0.0)
                                                {
                                                    _3360 = 0.0;
                                                }
                                                else
                                                {
                                                    float _3382 = _808 * _808;
                                                    _3360 = max(max(clamp(_3374, 0.0, 1.0) / max(_3367, _3382), clamp(_3377, 0.0, 1.0) / max(_3369, _3382)), clamp(dot(_349, toCentre) * inversesqrt(_3371), 0.0, 1.0) / max(_3371, _3382));
                                                }
                                            }
                                            visibleSum = _3360;
                                        }
                                        else
                                        {
                                            visibleSum = clamp(dot(_349, centreDir), 0.0, 1.0) / max(_690, _791 * _791);
                                        }
                                        float weight = ((2.0 * sunlit) * visibleSum) * dot(p.lampColourIntensity.data[i].xyz * p.lampColourIntensity.data[i].w, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
                                        if (!(weight <= 9.9999999747524270787835121154785e-07))
                                        {
                                            float weightSum_1 = weightSum + weight;
                                            float _898 = weight / max(weightSum_1, 9.9999999747524270787835121154785e-07);
                                            int k_1 = 0;
                                            for (;;)
                                            {
                                                if (!(k_1 < 2))
                                                {
                                                    break;
                                                }
                                                if (pick[k_1] < _898)
                                                {
                                                    chosen[k_1] = i;
                                                    pick[k_1] /= max(_898, 9.9999999747524270787835121154785e-07);
                                                }
                                                else
                                                {
                                                    pick[k_1] = (pick[k_1] - _898) / max(1.0 - _898, 9.9999999747524270787835121154785e-07);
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
                        if (_86_ladder_break)
                        {
                            break;
                        }
                        n++;
                        continue;
                    }
                    if (p.sunLight.w > 0.0)
                    {
                        lampGridded = weightSum > 0.0;
                    }
                    else
                    {
                        lampGridded = false;
                    }
                    if (lampGridded)
                    {
                        sunlit = (p.sunLight.w * max(dot(_349, p.sunLight.xyz), 0.0)) * clamp(texelFetch(_5100, ivec3(_209, 0).xy, 0).x, 0.0, 1.0);
                    }
                    else
                    {
                        sunlit = 0.0;
                    }
                    if (weightSum <= 0.0)
                    {
                        lampGridded = true;
                    }
                    else
                    {
                        lampGridded = weightSum < p.lampSource.w;
                    }
                    if (lampGridded)
                    {
                        lampGridded = true;
                    }
                    else
                    {
                        lampGridded = weightSum < (0.00999999977648258209228515625 * sunlit);
                    }
                    if (lampGridded)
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
                        bool _43;
                        vec3 up;
                        bool _45;
                        bool onRect;
                        float blocked_1;
                        float penumbraSum_1;
                        float t;
                        float mapped;
                        float sourceWidth;
                        float _3400;
                        float _3402;
                        vec3 _3403;
                        vec4 _3404;
                        mat4 _3405;
                        int _3406;
                        int _3407;
                        int _3408;
                        bool _3410;
                        bool _3411;
                        vec3 _3412;
                        vec4 _3413;
                        mat4 _3414;
                        float _3419;
                        vec2 _3786;
                        vec2 _3818;
                        float _3833;
                        float _3876;
                        float _3911;
                        bool _3912;
                        bool _4173;
                        bool _4176;
                        bool _4177;
                        bool _4178;
                        bool _4180;
                        bool _4185;
                        float _4186;
                        float _4187;
                        bool _4188;
                        float _4189;
                        float _4190;
                        bool _4191;
                        bool _4192;
                        bool _4193;
                        bool _4194;
                        bool _4195;
                        float _4484;
                        bool _4486;
                        float _4670;
                        bool _4672;
                        float _4856;
                        bool _4858;
                        for (;;)
                        {
                            bool _138_ladder_break = false;
                            {
                                if (!(k < 2))
                                {
                                    _138_ladder_break = true;
                                }
                                else
                                {
                                    vec3 lampCentre = (vec4(p.lampPositionRadius.data[chosen[k]].xyz, 1.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz + p.cameraFrame.xyz;
                                    float _1042 = clamp(p.lampDirection.data[chosen[k]].w, 0.0199999995529651641845703125, p.lampSource.x);
                                    if (dot(p.lampDirection.data[chosen[k]].xyz, p.lampDirection.data[chosen[k]].xyz) > 0.25)
                                    {
                                        vec3 _1052 = normalize((vec4(p.lampDirection.data[chosen[k]].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz);
                                        emitting = _1052 * 0.0199999995529651641845703125;
                                        axis = _1052;
                                    }
                                    else
                                    {
                                        emitting = vec3(0.0);
                                        axis = normalize(lampCentre - _368);
                                    }
                                    vec2 _1073 = fract(pixelRandom.yz + (vec2(0.75487768650054931640625, 0.56984031200408935546875) * ((frame * 2.0) + float(k))));
                                    bool _1081 = dot(emitting, emitting) > 0.0;
                                    if (_1081)
                                    {
                                        lampGridded = p.lampRect.data[chosen[k]].w > 0.0;
                                    }
                                    else
                                    {
                                        lampGridded = false;
                                    }
                                    if (lampGridded)
                                    {
                                        _43 = dot(p.lampRect.data[chosen[k]].xyz, p.lampRect.data[chosen[k]].xyz) > 0.0;
                                    }
                                    else
                                    {
                                        _43 = false;
                                    }
                                    if (_43)
                                    {
                                        vec3 halfLength = (vec4(p.lampRect.data[chosen[k]].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz;
                                        vec2 uv_1 = (_1073 * 2.0) - vec2(1.0);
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
                                        vec3 _1138 = normalize(cross(up, axis));
                                        float spread = sqrt(_1073.x) * _1042;
                                        float around = 6.283185482025146484375 * _1073.y;
                                        up = ((lampCentre + emitting) + (_1138 * (spread * cos(around)))) + (cross(axis, _1138) * (spread * sin(around)));
                                    }
                                    vec3 toTarget = up - _368;
                                    float _1161 = length(toTarget);
                                    if (_1081)
                                    {
                                        _45 = p.lampRect.data[chosen[k]].w > 0.0;
                                    }
                                    else
                                    {
                                        _45 = false;
                                    }
                                    if (_45)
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
                                        penumbra = clamp(_1042 * 0.5, 0.0500000007450580596923828125, 0.20000000298023223876953125);
                                    }
                                    if (_1161 <= (penumbra + 0.0199999995529651641845703125))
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
                                            weightSum = 2.0 * _1042;
                                        }
                                        {
                                            ivec4 _3401 = floatBitsToInt(uFieldRows_1._member0[1086 + (chosen[k] >> 2)]);
                                            int _3430 = chosen[k] & 3;
                                            if (_3401[_3430] < 0)
                                            {
                                                _3400 = -1.0;
                                            }
                                            else
                                            {
                                                int _3436 = _3401[_3430] & 255;
                                                int _3771 = _3436 * 4;
                                                mat4 _3785 = transpose(mat4(uFieldRows_1._member0[6 + _3771], uFieldRows_1._member0[_3771 + 7], uFieldRows_1._member0[_3771 + 8], uFieldRows_1._member0[_3771 + 9]));
                                                vec4 _3438 = vec4(_368 - p.cameraFrame.xyz, 1.0);
                                                vec4 _3439 = _3438 * _3785;
                                                if ((_3401[_3430] & 256) != 0)
                                                {
                                                    bool _3409 = false;
                                                    _3403 = vec3(0.0);
                                                    _3404 = _3439;
                                                    _3405 = _3785;
                                                    _3406 = 0;
                                                    _3407 = _3436;
                                                    for (;;)
                                                    {
                                                        if (_3406 < 6)
                                                        {
                                                            _3410 = !_3409;
                                                        }
                                                        else
                                                        {
                                                            _3410 = false;
                                                        }
                                                        if (!_3410)
                                                        {
                                                            break;
                                                        }
                                                        int _3496 = _3407 + _3406;
                                                        int _3803 = _3496 * 4;
                                                        mat4 _3817 = transpose(mat4(uFieldRows_1._member0[6 + _3803], uFieldRows_1._member0[_3803 + 7], uFieldRows_1._member0[_3803 + 8], uFieldRows_1._member0[_3803 + 9]));
                                                        vec4 _3498 = _3438 * _3817;
                                                        if (_3498.w > 9.9999997473787516355514526367188e-05)
                                                        {
                                                            vec3 _3504 = _3498.xyz / vec3(_3498.w);
                                                            if (all(lessThanEqual(abs(_3504.xy), vec2(1.0))))
                                                            {
                                                                _3411 = true;
                                                                _3412 = _3504;
                                                                _3413 = _3498;
                                                                _3414 = _3817;
                                                                _3408 = _3496;
                                                            }
                                                            else
                                                            {
                                                                _3411 = _3409;
                                                                _3412 = _3403;
                                                                _3413 = _3404;
                                                                _3414 = _3405;
                                                                _3408 = _3407;
                                                            }
                                                            _3409 = _3411;
                                                            _3403 = _3412;
                                                            _3404 = _3413;
                                                            _3405 = _3414;
                                                            _3407 = _3408;
                                                        }
                                                        _3406++;
                                                        continue;
                                                    }
                                                    if (!_3409)
                                                    {
                                                        _3400 = -2.0;
                                                    }
                                                    else
                                                    {
                                                        if (_3403.z < (-1.0))
                                                        {
                                                            _3400 = 1.0;
                                                        }
                                                        else
                                                        {
                                                            vec3 _3546 = vec3(_3405[0].xyz);
                                                            float _3548 = max(length(_3546), 0.001000000047497451305389404296875);
                                                            int _3822 = 966 + (_3407 >> 1);
                                                            if ((_3407 & 1) != 0)
                                                            {
                                                                _3818 = uFieldRows_1._member0[_3822].zw;
                                                            }
                                                            else
                                                            {
                                                                _3818 = uFieldRows_1._member0[_3822].xy;
                                                            }
                                                            float _3554 = _3818.y / ((-1.0) - _3818.x);
                                                            vec2 _3563 = vec2((_3403.x * 0.5) + 0.5, 0.5 - (_3403.y * 0.5));
                                                            uvec3 _3565 = uvec3(textureSize(_5103, 0));
                                                            uint _3566 = _3565.x;
                                                            float _3571 = float(max(_3566, 1u));
                                                            ivec2 _3577 = ivec2(int(_3566), int(_3565.y));
                                                            vec3 _3600 = vec3(dot(_3546, _349) / _3548, dot(vec3(_3405[1].xyz), _349) / _3548, dot(vec3(_3405[3].xyz), _349));
                                                            float _3601 = dot(_3600, vec3((_3403.x * _3404.w) / _3548, (_3403.y * _3404.w) / _3548, _3404.w));
                                                            float _3611 = (0.014999999664723873138427734375 + (0.0030000000260770320892333984375 * _3404.w)) + (1.5 * ((_3404.w * (2.0 / _3548)) / float(max(_3566, 1u))));
                                                            float _3612 = 2.0 / _3548;
                                                            float _3613 = weightSum / _3612;
                                                            float _3616 = max(_3404.w * 0.25, _3554 + 0.00999999977648258209228515625);
                                                            float _3625 = clamp(((_3613 * 0.5) * max(_3404.w - _3616, 0.0)) / (_3616 * _3404.w), 2.0 / _3571, 32.0 / _3571);
                                                            _3406 = -2;
                                                            _3402 = 0.0;
                                                            float _3418 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_3406 <= 2))
                                                                {
                                                                    break;
                                                                }
                                                                _3408 = -2;
                                                                _3419 = _3402;
                                                                float _3420 = _3418;
                                                                for (;;)
                                                                {
                                                                    if (!(_3408 <= 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3651 = _3563 + (vec2(float(_3408), float(_3406)) * (_3625 * 0.5));
                                                                    vec4 _3662 = texelFetch(_5103, ivec4(clamp(ivec2(_3651 * vec2(_3577)), ivec2(0), _3577 - ivec2(1)), _3407, 0).xyz, 0);
                                                                    float _3663 = _3662.x;
                                                                    float _3846 = dot(_3600, vec3(vec2((_3651.x * 2.0) - 1.0, 1.0 - (_3651.y * 2.0)) / vec2(_3548), 1.0));
                                                                    if (abs(_3846) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3833 = _3601 / _3846;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3833 = _3404.w;
                                                                    }
                                                                    float _3853 = 2.0 * ((length(_3651 - _3563) * _3612) * _3404.w);
                                                                    if (_3663 < (((_3818.x + (_3818.y / max(max(clamp(_3833, _3404.w - _3853, _3404.w + _3853) - _3611, _3554 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5))
                                                                    {
                                                                        _3419 += (_3818.y / min(((_3663 * 2.0) - 1.0) - _3818.x, -9.9999999747524270787835121154785e-07));
                                                                        _3420 += 1.0;
                                                                    }
                                                                    _3408++;
                                                                    continue;
                                                                }
                                                                _3406++;
                                                                _3402 = _3419;
                                                                _3418 = _3420;
                                                                continue;
                                                            }
                                                            if (_3418 <= 0.0)
                                                            {
                                                                _3400 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                float _3702 = max(_3402 / _3418, 0.0500000007450580596923828125);
                                                                float _3710 = clamp(((_3613 * max(_3404.w - _3702, 0.0)) / (_3702 * _3404.w)) * 0.5, 1.0 / _3571, 24.0 / _3571);
                                                                float _3717 = fract(52.98291778564453125 * fract(dot(_3563 * vec2(_3577), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                float _3718 = sin(_3717);
                                                                float _3719 = cos(_3717);
                                                                _3408 = 0;
                                                                _3419 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_3408 < 12))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3740 = vec2((_1789_comp[_3408].x * _3719) - (_1789_comp[_3408].y * _3718), (_1789_comp[_3408].x * _3718) + (_1789_comp[_3408].y * _3719)) * _3710;
                                                                    vec2 _3741 = _3563 + _3740;
                                                                    float _3889 = dot(_3600, vec3(vec2((_3741.x * 2.0) - 1.0, 1.0 - (_3741.y * 2.0)) / vec2(_3548), 1.0));
                                                                    if (abs(_3889) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3876 = _3601 / _3889;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3876 = _3404.w;
                                                                    }
                                                                    float _3896 = 2.0 * ((length(_3740) * _3612) * _3404.w);
                                                                    _3408++;
                                                                    _3419 += spvShadowLod0(_5105, vec4(vec3(_3741, float(_3407)), ((_3818.x + (_3818.y / max(max(clamp(_3876, _3404.w - _3896, _3404.w + _3896) - _3611, _3554 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5));
                                                                    continue;
                                                                }
                                                                _3400 = _3419 * 0.083333335816860198974609375;
                                                            }
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    int _3790 = 966 + (_3436 >> 1);
                                                    if ((_3401[_3430] & 1) != 0)
                                                    {
                                                        _3786 = uFieldRows_1._member0[_3790].zw;
                                                    }
                                                    else
                                                    {
                                                        _3786 = uFieldRows_1._member0[_3790].xy;
                                                    }
                                                    float _3447 = _3786.y / ((-1.0) - _3786.x);
                                                    if (_3439.w <= _3447)
                                                    {
                                                        _3400 = 1.0;
                                                    }
                                                    else
                                                    {
                                                        vec3 _3454 = _3439.xyz / vec3(_3439.w);
                                                        if (any(greaterThan(abs(_3454.xy), vec2(0.980000019073486328125))))
                                                        {
                                                            vec3 _3471 = vec3(_3439.xy / vec2(max(length(vec3(_3785[0].xyz)), 0.001000000047497451305389404296875)), _3439.w - _3447);
                                                            if (dot(_3471, _3471) < 2.25)
                                                            {
                                                                _3402 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                _3402 = -2.0;
                                                            }
                                                            _3400 = _3402;
                                                        }
                                                        else
                                                        {
                                                            _3404 = _3439;
                                                            _3405 = _3785;
                                                            _3403 = _3454;
                                                            _3407 = _3436;
                                                            vec3 _3546 = vec3(_3405[0].xyz);
                                                            float _3548 = max(length(_3546), 0.001000000047497451305389404296875);
                                                            int _3822 = 966 + (_3407 >> 1);
                                                            if ((_3407 & 1) != 0)
                                                            {
                                                                _3818 = uFieldRows_1._member0[_3822].zw;
                                                            }
                                                            else
                                                            {
                                                                _3818 = uFieldRows_1._member0[_3822].xy;
                                                            }
                                                            float _3554 = _3818.y / ((-1.0) - _3818.x);
                                                            vec2 _3563 = vec2((_3403.x * 0.5) + 0.5, 0.5 - (_3403.y * 0.5));
                                                            uvec3 _3565 = uvec3(textureSize(_5103, 0));
                                                            uint _3566 = _3565.x;
                                                            float _3571 = float(max(_3566, 1u));
                                                            ivec2 _3577 = ivec2(int(_3566), int(_3565.y));
                                                            vec3 _3600 = vec3(dot(_3546, _349) / _3548, dot(vec3(_3405[1].xyz), _349) / _3548, dot(vec3(_3405[3].xyz), _349));
                                                            float _3601 = dot(_3600, vec3((_3403.x * _3404.w) / _3548, (_3403.y * _3404.w) / _3548, _3404.w));
                                                            float _3611 = (0.014999999664723873138427734375 + (0.0030000000260770320892333984375 * _3404.w)) + (1.5 * ((_3404.w * (2.0 / _3548)) / float(max(_3566, 1u))));
                                                            float _3612 = 2.0 / _3548;
                                                            float _3613 = weightSum / _3612;
                                                            float _3616 = max(_3404.w * 0.25, _3554 + 0.00999999977648258209228515625);
                                                            float _3625 = clamp(((_3613 * 0.5) * max(_3404.w - _3616, 0.0)) / (_3616 * _3404.w), 2.0 / _3571, 32.0 / _3571);
                                                            _3406 = -2;
                                                            _3402 = 0.0;
                                                            float _3418 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_3406 <= 2))
                                                                {
                                                                    break;
                                                                }
                                                                _3408 = -2;
                                                                _3419 = _3402;
                                                                float _3420 = _3418;
                                                                for (;;)
                                                                {
                                                                    if (!(_3408 <= 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3651 = _3563 + (vec2(float(_3408), float(_3406)) * (_3625 * 0.5));
                                                                    vec4 _3662 = texelFetch(_5103, ivec4(clamp(ivec2(_3651 * vec2(_3577)), ivec2(0), _3577 - ivec2(1)), _3407, 0).xyz, 0);
                                                                    float _3663 = _3662.x;
                                                                    float _3846 = dot(_3600, vec3(vec2((_3651.x * 2.0) - 1.0, 1.0 - (_3651.y * 2.0)) / vec2(_3548), 1.0));
                                                                    if (abs(_3846) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3833 = _3601 / _3846;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3833 = _3404.w;
                                                                    }
                                                                    float _3853 = 2.0 * ((length(_3651 - _3563) * _3612) * _3404.w);
                                                                    if (_3663 < (((_3818.x + (_3818.y / max(max(clamp(_3833, _3404.w - _3853, _3404.w + _3853) - _3611, _3554 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5))
                                                                    {
                                                                        _3419 += (_3818.y / min(((_3663 * 2.0) - 1.0) - _3818.x, -9.9999999747524270787835121154785e-07));
                                                                        _3420 += 1.0;
                                                                    }
                                                                    _3408++;
                                                                    continue;
                                                                }
                                                                _3406++;
                                                                _3402 = _3419;
                                                                _3418 = _3420;
                                                                continue;
                                                            }
                                                            if (_3418 <= 0.0)
                                                            {
                                                                _3400 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                float _3702 = max(_3402 / _3418, 0.0500000007450580596923828125);
                                                                float _3710 = clamp(((_3613 * max(_3404.w - _3702, 0.0)) / (_3702 * _3404.w)) * 0.5, 1.0 / _3571, 24.0 / _3571);
                                                                float _3717 = fract(52.98291778564453125 * fract(dot(_3563 * vec2(_3577), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                float _3718 = sin(_3717);
                                                                float _3719 = cos(_3717);
                                                                _3408 = 0;
                                                                _3419 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_3408 < 12))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3740 = vec2((_1789_comp[_3408].x * _3719) - (_1789_comp[_3408].y * _3718), (_1789_comp[_3408].x * _3718) + (_1789_comp[_3408].y * _3719)) * _3710;
                                                                    vec2 _3741 = _3563 + _3740;
                                                                    float _3889 = dot(_3600, vec3(vec2((_3741.x * 2.0) - 1.0, 1.0 - (_3741.y * 2.0)) / vec2(_3548), 1.0));
                                                                    if (abs(_3889) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3876 = _3601 / _3889;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3876 = _3404.w;
                                                                    }
                                                                    float _3896 = 2.0 * ((length(_3740) * _3612) * _3404.w);
                                                                    _3408++;
                                                                    _3419 += spvShadowLod0(_5105, vec4(vec3(_3741, float(_3407)), ((_3818.x + (_3818.y / max(max(clamp(_3876, _3404.w - _3896, _3404.w + _3896) - _3611, _3554 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5));
                                                                    continue;
                                                                }
                                                                _3400 = _3419 * 0.083333335816860198974609375;
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        if (_3400 == (-1.0))
                                        {
                                            vec3 _1875 = _368 - p.cameraFrame.xyz;
                                            {
                                                if (chosen[k] < 0)
                                                {
                                                    _3912 = true;
                                                }
                                                else
                                                {
                                                    _3912 = chosen[k] >= 160;
                                                }
                                                if (_3912)
                                                {
                                                    _3911 = -1.0;
                                                }
                                                else
                                                {
                                                    int _3936 = chosen[k] * 6;
                                                    if (c.record.data[(chosen[k] * 24) + 3].z <= 0.0)
                                                    {
                                                        _3911 = -1.0;
                                                    }
                                                    else
                                                    {
                                                        uvec3 _3948 = uvec3(textureSize(_5108, 0));
                                                        uint _3913 = _3948.x;
                                                        uint _3914 = _3948.y;
                                                        float _3916 = 0.25;
                                                        int _3917 = 0;
                                                        for (;;)
                                                        {
                                                            if (!(_3917 < 6))
                                                            {
                                                                break;
                                                            }
                                                            int _3963 = ((_3936 + _3917) * 4) + 2;
                                                            _3916 = max(_3916, dot(c.record.data[_3963].xyz, _1875) + c.record.data[_3963].w);
                                                            _3917++;
                                                            continue;
                                                        }
                                                        vec3 _3987 = _1875 + (_349 * (0.0500000007450580596923828125 + (1.5 * ((_3916 * 2.0) / float(max(_3913, 1u))))));
                                                        float _3918 = -1000000015047466219876688855040.0;
                                                        int _3919 = _3936;
                                                        _3917 = 0;
                                                        for (;;)
                                                        {
                                                            if (!(_3917 < 6))
                                                            {
                                                                break;
                                                            }
                                                            int _3997 = _3936 + _3917;
                                                            int _3999 = (_3997 * 4) + 2;
                                                            float _4005 = dot(c.record.data[_3999].xyz, _3987) + c.record.data[_3999].w;
                                                            if (_4005 > _3918)
                                                            {
                                                                _3918 = _4005;
                                                                _3919 = _3997;
                                                            }
                                                            _3917++;
                                                            continue;
                                                        }
                                                        int _4017 = _3919 * 4;
                                                        int _4018 = _4017 + 3;
                                                        if (c.record.data[_4018].z <= 0.0)
                                                        {
                                                            _3911 = -1.0;
                                                        }
                                                        else
                                                        {
                                                            int _4027 = _4017 + 1;
                                                            if (_3918 <= (c.record.data[_4018].y / ((-1.0) - c.record.data[_4018].x)))
                                                            {
                                                                _3911 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                vec2 _4049 = vec2(dot(c.record.data[_4017].xyz, _3987) + c.record.data[_4017].w, dot(c.record.data[_4027].xyz, _3987) + c.record.data[_4027].w) / vec2(_3918);
                                                                ivec2 _4061 = ivec2(int(_3913), int(_3914));
                                                                float _4075 = (0.0500000007450580596923828125 + (0.004999999888241291046142578125 * _3918)) + (2.0 * ((_3918 * (2.0 / max(length(c.record.data[_4017].xyz), 0.001000000047497451305389404296875))) / float(max(_3913, 1u))));
                                                                int _4078 = int(c.record.data[_4018].w + 0.5);
                                                                vec2 _4082 = (vec2((_4049.x * 0.5) + 0.5, 0.5 - (_4049.y * 0.5)) * vec2(_4061)) - vec2(0.5);
                                                                vec2 _4083 = floor(_4082);
                                                                ivec2 _4086 = ivec2(_4083) - ivec2(1);
                                                                vec2 _4087 = _4082 - _4083;
                                                                int _3922 = 0;
                                                                float _3920 = 0.0;
                                                                float _3921 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_3922 < 4))
                                                                    {
                                                                        break;
                                                                    }
                                                                    int _3924 = 0;
                                                                    float _3923 = _3921;
                                                                    for (;;)
                                                                    {
                                                                        if (!(_3924 < 4))
                                                                        {
                                                                            break;
                                                                        }
                                                                        int _4106 = _3924;
                                                                        vec2 _4171 = clamp(vec2(1.0) - (abs(vec2(float(_4106) - 1.0, float(_3922) - 1.0) - _4087) * vec2(0.5)), vec2(0.0), vec2(1.0));
                                                                        float _4138 = _4171.x * _4171.y;
                                                                        if ((c.record.data[_4018].y / min(((texelFetch(_5108, ivec4(clamp(_4086 + ivec2(_4106, _3922), ivec2(0), _4061 - ivec2(1)), _4078, 0).xyz, 0).x * 2.0) - 1.0) - c.record.data[_4018].x, -9.9999999747524270787835121154785e-07)) >= (_3918 - _4075))
                                                                        {
                                                                            _3916 = _4138;
                                                                        }
                                                                        else
                                                                        {
                                                                            _3916 = 0.0;
                                                                        }
                                                                        _3924++;
                                                                        _3920 += _3916;
                                                                        _3923 += _4138;
                                                                        continue;
                                                                    }
                                                                    _3922++;
                                                                    _3921 = _3923;
                                                                    continue;
                                                                }
                                                                _3911 = _3920 / max(_3921, 9.9999997473787516355514526367188e-05);
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                            mapped = _3911;
                                        }
                                        else
                                        {
                                            mapped = _3400;
                                        }
                                        if (mapped >= 0.0)
                                        {
                                            if (mapped < 1.0)
                                            {
                                                float _2233 = 1.0 - mapped;
                                                blocked_1 = blocked + _2233;
                                                penumbraSum_1 = penumbraSum + (_2233 * 0.0500000007450580596923828125);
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
                                            vec3 rayDirection = toTarget / vec3(_1161);
                                            vec3 _2256 = _368 - p.cameraFrame.xyz;
                                            float _2258 = _1161 - penumbra;
                                            float _2260 = max(dot(rayDirection, _349), 0.0);
                                            if (_1081)
                                            {
                                                sunlit = dot(-rayDirection, axis);
                                            }
                                            else
                                            {
                                                sunlit = 0.0;
                                            }
                                            _4172 = false;
                                            {
                                                t = 0.0;
                                                float _4199 = min(_2258, 1.0);
                                                float _4174 = 0.0;
                                                int _4175 = 1;
                                                for (;;)
                                                {
                                                    if (!(_4175 <= 16))
                                                    {
                                                        break;
                                                    }
                                                    float _4211 = _4199 * (float(_4175) * 0.0625);
                                                    vec4 _4217 = spvWorkaroundRowMajor(p.viewToWorld) * vec4(_2256 + (rayDirection * _4211), 0.0);
                                                    float _4219 = _4217.z;
                                                    if (_4219 <= p.unproject.z)
                                                    {
                                                        break;
                                                    }
                                                    float _4452 = _4217.z;
                                                    vec2 _4463 = (vec2((_4217.x * p.unproject.x) / _4452, ((-_4217.y) * p.unproject.y) / _4452) * 0.5) + vec2(0.5);
                                                    if (any(lessThan(_4463, vec2(0.0))))
                                                    {
                                                        _4176 = true;
                                                    }
                                                    else
                                                    {
                                                        _4176 = any(greaterThan(_4463, vec2(1.0)));
                                                    }
                                                    if (_4176)
                                                    {
                                                        break;
                                                    }
                                                    vec4 _4468 = textureLod(_5095, _4463, 0.0);
                                                    float _4469 = _4468.x;
                                                    if (_4469 > 0.0)
                                                    {
                                                        float _4482 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _4469)) * (p.unproject.w - p.unproject.z)));
                                                        float _4243 = _4219 - _4482;
                                                        if (_4243 > 0.0199999995529651641845703125)
                                                        {
                                                            _4177 = _4243 < max(0.0500000007450580596923828125, 0.00999999977648258209228515625 * _4482);
                                                        }
                                                        else
                                                        {
                                                            _4177 = false;
                                                        }
                                                        if (_4177)
                                                        {
                                                            t = _4211;
                                                            _4172 = true;
                                                            _4173 = true;
                                                            break;
                                                        }
                                                    }
                                                    _4174 = _4211;
                                                    _4175++;
                                                    continue;
                                                }
                                                if (!(_4172))
                                                {
                                                    if (f.levels.x <= 0)
                                                    {
                                                        _4172 = true;
                                                        _4173 = false;
                                                    }
                                                    else
                                                    {
                                                        float _4274 = 0.5 * f.origin.data[0].w;
                                                        float _4276 = max(_4174, _4274);
                                                        float _4277 = _2258 - _4274;
                                                        vec3 _4279 = _2256 + (rayDirection * _4276);
                                                        _4483 = false;
                                                        {
                                                            _4178 = false;
                                                            int _4485 = 0;
                                                            for (;;)
                                                            {
                                                                bool _4497_ladder_break = false;
                                                                {
                                                                    if (!(_4485 < f.levels.x))
                                                                    {
                                                                        _4497_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _4513 = (_4279 - f.origin.data[_4485].xyz) / vec3(f.origin.data[_4485].w);
                                                                        float _4517 = float(f.levels.y) - 0.5;
                                                                        if (any(lessThan(_4513, vec3(0.5))))
                                                                        {
                                                                            _4486 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _4486 = any(greaterThan(_4513, vec3(_4517)));
                                                                        }
                                                                        if (!(_4486))
                                                                        {
                                                                            _4178 = true;
                                                                            float _4628 = ((textureLod(_5110, vec3(_4513.x / float(f.levels.y), _4513.y / float(f.levels.y), ((float(_4485) * float(f.levels.y)) + _4513.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4485];
                                                                            vec3 _4535 = min(_4513 - vec3(0.5), vec3(_4517) - _4513);
                                                                            float _4543 = clamp(1.0 - (min(_4535.x, min(_4535.y, _4535.z)) * 0.125), 0.0, 1.0);
                                                                            if (_4543 <= 0.0)
                                                                            {
                                                                                _4486 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4486 = (_4485 + 1) >= f.levels.x;
                                                                            }
                                                                            if (_4486)
                                                                            {
                                                                                _4483 = true;
                                                                                _4484 = _4628;
                                                                                _4497_ladder_break = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                int _4557 = _4485 + 1;
                                                                                vec3 _4564 = (_4279 - f.origin.data[_4557].xyz) / vec3(f.origin.data[_4557].w);
                                                                                if (any(lessThan(_4564, vec3(0.5))))
                                                                                {
                                                                                    _4486 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4486 = any(greaterThan(_4564, vec3(_4517)));
                                                                                }
                                                                                if (_4486)
                                                                                {
                                                                                    _4483 = true;
                                                                                    _4484 = _4628;
                                                                                    _4497_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4483 = true;
                                                                                    _4484 = mix(_4628, ((textureLod(_5110, vec3(_4564.x / float(f.levels.y), _4564.y / float(f.levels.y), ((float(_4557) * float(f.levels.y)) + _4564.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4557], _4543);
                                                                                    _4497_ladder_break = true;
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                if (_4497_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _4485++;
                                                                continue;
                                                            }
                                                            if (!(_4483))
                                                            {
                                                                _4483 = true;
                                                                _4484 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _4282 = _2256 + (rayDirection * _4277);
                                                        _4669 = false;
                                                        {
                                                            _4180 = false;
                                                            int _4671 = 0;
                                                            for (;;)
                                                            {
                                                                bool _4683_ladder_break = false;
                                                                {
                                                                    if (!(_4671 < f.levels.x))
                                                                    {
                                                                        _4683_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _4699 = (_4282 - f.origin.data[_4671].xyz) / vec3(f.origin.data[_4671].w);
                                                                        float _4703 = float(f.levels.y) - 0.5;
                                                                        if (any(lessThan(_4699, vec3(0.5))))
                                                                        {
                                                                            _4672 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _4672 = any(greaterThan(_4699, vec3(_4703)));
                                                                        }
                                                                        if (!(_4672))
                                                                        {
                                                                            _4180 = true;
                                                                            float _4814 = ((textureLod(_5110, vec3(_4699.x / float(f.levels.y), _4699.y / float(f.levels.y), ((float(_4671) * float(f.levels.y)) + _4699.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4671];
                                                                            vec3 _4721 = min(_4699 - vec3(0.5), vec3(_4703) - _4699);
                                                                            float _4729 = clamp(1.0 - (min(_4721.x, min(_4721.y, _4721.z)) * 0.125), 0.0, 1.0);
                                                                            if (_4729 <= 0.0)
                                                                            {
                                                                                _4672 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4672 = (_4671 + 1) >= f.levels.x;
                                                                            }
                                                                            if (_4672)
                                                                            {
                                                                                _4669 = true;
                                                                                _4670 = _4814;
                                                                                _4683_ladder_break = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                int _4743 = _4671 + 1;
                                                                                vec3 _4750 = (_4282 - f.origin.data[_4743].xyz) / vec3(f.origin.data[_4743].w);
                                                                                if (any(lessThan(_4750, vec3(0.5))))
                                                                                {
                                                                                    _4672 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4672 = any(greaterThan(_4750, vec3(_4703)));
                                                                                }
                                                                                if (_4672)
                                                                                {
                                                                                    _4669 = true;
                                                                                    _4670 = _4814;
                                                                                    _4683_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4669 = true;
                                                                                    _4670 = mix(_4814, ((textureLod(_5110, vec3(_4750.x / float(f.levels.y), _4750.y / float(f.levels.y), ((float(_4743) * float(f.levels.y)) + _4750.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4743], _4729);
                                                                                    _4683_ladder_break = true;
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                if (_4683_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _4671++;
                                                                continue;
                                                            }
                                                            if (!(_4669))
                                                            {
                                                                _4669 = true;
                                                                _4670 = 1000000.0;
                                                            }
                                                        }
                                                        _4176 = true;
                                                        float _4182 = 0.0;
                                                        int _4184 = 0;
                                                        float _4183 = _4276;
                                                        for (;;)
                                                        {
                                                            bool _4286_ladder_break = false;
                                                            {
                                                                if (_4184 < 64)
                                                                {
                                                                    _4177 = _4183 < _4277;
                                                                }
                                                                else
                                                                {
                                                                    _4177 = false;
                                                                }
                                                                if (!_4177)
                                                                {
                                                                    _4286_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _4300 = _2256 + (rayDirection * _4183);
                                                                    _4855 = false;
                                                                    {
                                                                        _4185 = false;
                                                                        _4186 = f.origin.data[0].w;
                                                                        int _4857 = 0;
                                                                        for (;;)
                                                                        {
                                                                            bool _4869_ladder_break = false;
                                                                            {
                                                                                if (!(_4857 < f.levels.x))
                                                                                {
                                                                                    _4869_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    vec3 _4885 = (_4300 - f.origin.data[_4857].xyz) / vec3(f.origin.data[_4857].w);
                                                                                    float _4889 = float(f.levels.y) - 0.5;
                                                                                    if (any(lessThan(_4885, vec3(0.5))))
                                                                                    {
                                                                                        _4858 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4858 = any(greaterThan(_4885, vec3(_4889)));
                                                                                    }
                                                                                    if (!(_4858))
                                                                                    {
                                                                                        _4185 = true;
                                                                                        float _5000 = ((textureLod(_5110, vec3(_4885.x / float(f.levels.y), _4885.y / float(f.levels.y), ((float(_4857) * float(f.levels.y)) + _4885.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4857];
                                                                                        _4186 = f.origin.data[_4857].w;
                                                                                        vec3 _4907 = min(_4885 - vec3(0.5), vec3(_4889) - _4885);
                                                                                        float _4915 = clamp(1.0 - (min(_4907.x, min(_4907.y, _4907.z)) * 0.125), 0.0, 1.0);
                                                                                        if (_4915 <= 0.0)
                                                                                        {
                                                                                            _4858 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _4858 = (_4857 + 1) >= f.levels.x;
                                                                                        }
                                                                                        if (_4858)
                                                                                        {
                                                                                            _4855 = true;
                                                                                            _4856 = _5000;
                                                                                            _4869_ladder_break = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            int _4929 = _4857 + 1;
                                                                                            vec3 _4936 = (_4300 - f.origin.data[_4929].xyz) / vec3(f.origin.data[_4929].w);
                                                                                            if (any(lessThan(_4936, vec3(0.5))))
                                                                                            {
                                                                                                _4858 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _4858 = any(greaterThan(_4936, vec3(_4889)));
                                                                                            }
                                                                                            if (_4858)
                                                                                            {
                                                                                                _4855 = true;
                                                                                                _4856 = _5000;
                                                                                                _4869_ladder_break = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _4186 = mix(f.origin.data[_4857].w, f.origin.data[_4929].w, _4915);
                                                                                                _4855 = true;
                                                                                                _4856 = mix(_5000, ((textureLod(_5110, vec3(_4936.x / float(f.levels.y), _4936.y / float(f.levels.y), ((float(_4929) * float(f.levels.y)) + _4936.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4929], _4915);
                                                                                                _4869_ladder_break = true;
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                            if (_4869_ladder_break)
                                                                            {
                                                                                break;
                                                                            }
                                                                            _4857++;
                                                                            continue;
                                                                        }
                                                                        if (!(_4855))
                                                                        {
                                                                            _4855 = true;
                                                                            _4856 = 1000000.0;
                                                                        }
                                                                    }
                                                                    if (!_4185)
                                                                    {
                                                                        _4172 = true;
                                                                        _4173 = false;
                                                                        _4286_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        if (_4176)
                                                                        {
                                                                            if (_4182 <= 0.0)
                                                                            {
                                                                                _4187 = _4183 + (1.5 * _4186);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4187 = _4182;
                                                                            }
                                                                            if (_4856 <= 0.0)
                                                                            {
                                                                                _4188 = _4183 < _4187;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4188 = false;
                                                                            }
                                                                            if (_4188)
                                                                            {
                                                                                _4183 += (_4186 * 0.25);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4188 = false;
                                                                                float _4345 = 0.25 * _4186;
                                                                                if (_4178)
                                                                                {
                                                                                    _4189 = _4484 + ((_4183 - _4276) * _2260);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4189 = originLift + (_4183 * _2260);
                                                                                }
                                                                                float _4358 = _1161 - _4183;
                                                                                bool _4359 = sunlit <= 0.0;
                                                                                if (_4359)
                                                                                {
                                                                                    _4190 = 1000000000.0;
                                                                                }
                                                                                else
                                                                                {
                                                                                    if (_4180)
                                                                                    {
                                                                                        _4174 = _4670 + ((_4277 - _4183) * sunlit);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4174 = _4358 * sunlit;
                                                                                    }
                                                                                    _4190 = _4174;
                                                                                }
                                                                                if (_4359)
                                                                                {
                                                                                    _4191 = _4358 < (1.5 * _4186);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4191 = false;
                                                                                }
                                                                                bool _4379 = _4856 < ((0.5 * _4186) * clamp(_4183 / (2.0 * _4186), 0.0, 1.0));
                                                                                if (_4379)
                                                                                {
                                                                                    if (_4191)
                                                                                    {
                                                                                        _4192 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4192 = _4856 >= (_4189 - _4345);
                                                                                    }
                                                                                    if (_4192)
                                                                                    {
                                                                                        _4193 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4193 = _4856 >= (_4190 - (0.25 * _4186));
                                                                                    }
                                                                                    _4192 = _4193;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4192 = false;
                                                                                }
                                                                                if (_4192)
                                                                                {
                                                                                    nearMiss = 1.0;
                                                                                }
                                                                                if (!_4191)
                                                                                {
                                                                                    _4193 = _4379;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4193 = false;
                                                                                }
                                                                                if (_4193)
                                                                                {
                                                                                    _4194 = _4856 < (_4189 - _4345);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4194 = false;
                                                                                }
                                                                                if (_4194)
                                                                                {
                                                                                    _4195 = _4856 < (_4190 - (0.25 * _4186));
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4195 = false;
                                                                                }
                                                                                if (_4195)
                                                                                {
                                                                                    t = _4183;
                                                                                    _4172 = true;
                                                                                    _4173 = true;
                                                                                    _4286_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4176 = _4188;
                                                                                    _4183 += max(_4856, _4186 * 0.25);
                                                                                }
                                                                            }
                                                                        }
                                                                        else
                                                                        {
                                                                            _4188 = _4176;
                                                                            _4187 = _4182;
                                                                            float _4345 = 0.25 * _4186;
                                                                            if (_4178)
                                                                            {
                                                                                _4189 = _4484 + ((_4183 - _4276) * _2260);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4189 = originLift + (_4183 * _2260);
                                                                            }
                                                                            float _4358 = _1161 - _4183;
                                                                            bool _4359 = sunlit <= 0.0;
                                                                            if (_4359)
                                                                            {
                                                                                _4190 = 1000000000.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                if (_4180)
                                                                                {
                                                                                    _4174 = _4670 + ((_4277 - _4183) * sunlit);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4174 = _4358 * sunlit;
                                                                                }
                                                                                _4190 = _4174;
                                                                            }
                                                                            if (_4359)
                                                                            {
                                                                                _4191 = _4358 < (1.5 * _4186);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4191 = false;
                                                                            }
                                                                            bool _4379 = _4856 < ((0.5 * _4186) * clamp(_4183 / (2.0 * _4186), 0.0, 1.0));
                                                                            if (_4379)
                                                                            {
                                                                                if (_4191)
                                                                                {
                                                                                    _4192 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4192 = _4856 >= (_4189 - _4345);
                                                                                }
                                                                                if (_4192)
                                                                                {
                                                                                    _4193 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4193 = _4856 >= (_4190 - (0.25 * _4186));
                                                                                }
                                                                                _4192 = _4193;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4192 = false;
                                                                            }
                                                                            if (_4192)
                                                                            {
                                                                                nearMiss = 1.0;
                                                                            }
                                                                            if (!_4191)
                                                                            {
                                                                                _4193 = _4379;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4193 = false;
                                                                            }
                                                                            if (_4193)
                                                                            {
                                                                                _4194 = _4856 < (_4189 - _4345);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4194 = false;
                                                                            }
                                                                            if (_4194)
                                                                            {
                                                                                _4195 = _4856 < (_4190 - (0.25 * _4186));
                                                                            }
                                                                            else
                                                                            {
                                                                                _4195 = false;
                                                                            }
                                                                            if (_4195)
                                                                            {
                                                                                t = _4183;
                                                                                _4172 = true;
                                                                                _4173 = true;
                                                                                _4286_ladder_break = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4176 = _4188;
                                                                                _4183 += max(_4856, _4186 * 0.25);
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                            if (_4286_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _4182 = _4187;
                                                            _4184++;
                                                            continue;
                                                        }
                                                        if (!(_4172))
                                                        {
                                                            _4172 = true;
                                                            _4173 = false;
                                                        }
                                                    }
                                                }
                                            }
                                            if (!_4173)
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
                                                    sourceWidth = 2.0 * _1042;
                                                }
                                                float _2933 = sourceWidth;
                                                sourceWidth = visibleSum;
                                                blocked_1 = blocked + 1.0;
                                                penumbraSum_1 = penumbraSum + ((_2933 * t) / max(_1161 - t, 0.0500000007450580596923828125));
                                            }
                                            visibleSum = sourceWidth;
                                            fieldRays += 1.0;
                                            nearMissSum += nearMiss;
                                        }
                                    }
                                }
                            }
                            if (_138_ladder_break)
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
                                    frame = _362;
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

