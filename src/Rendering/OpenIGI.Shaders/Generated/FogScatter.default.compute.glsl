#version 430
layout(local_size_x = 4, local_size_y = 4, local_size_z = 4) in;

struct _Array_std140_matrix_float_4_4_4
{
    mat4 data[4];
};

struct _Array_std140_vector_float_4_8
{
    vec4 data[8];
};

struct _Array_std140_vector_float_4_160
{
    vec4 data[160];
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

layout(binding = 0, std140) uniform FogParams_std140
{
    layout(row_major) mat4 viewToWorld;
    layout(row_major) mat4 prevWorldToView;
    layout(row_major) _Array_std140_matrix_float_4_4_4 cascade;
    vec4 cascadeSplits;
    vec4 grid;
    vec4 unproject;
    vec4 prevUnproject;
    vec4 zParams;
    vec4 medium;
    vec4 march;
    vec4 albedo;
    vec4 sun;
    vec4 sunColour;
    vec4 ambient;
    vec4 camera;
    vec4 jitter;
    vec4 cameraWorld;
    vec4 shelter0;
    vec4 shelter1;
    vec4 shelter2;
    _Array_std140_vector_float_4_8 volumeCentre;
    _Array_std140_vector_float_4_8 volumeExtent;
    _Array_std140_vector_float_4_160 lampPosition;
    _Array_std140_vector_float_4_160 lampColour;
    FlashlightParams_std140 flashlight;
    vec4 phase;
    vec4 dust;
    vec4 records;
    vec4 fieldMisc;
    _Array_std140_vector_float_4_4 fieldOrigin;
    vec4 fieldRange;
    _Array_std140_vector_float_4_160 lampDirection;
    vec4 gale;
} p;

layout(binding = 1, std140) uniform FogLampMapParams_std140
{
    _Array_std140_vector_float_4_4 origin;
    vec4 range;
    ivec4 levels;
    layout(row_major) _Array_std140_matrix_float_4_4_240 mapMatrix;
    _Array_std140_vector_float_4_120 mapDepth;
    _Array_std140_vector_int_4_40 mapSlot;
} uFogLampMapParams;

layout(binding = 0, rgba16f) uniform restrict writeonly image3D uScattering;
layout(binding = 3) uniform sampler2D _5208;
layout(binding = 4) uniform sampler3D _5210;
layout(binding = 0) uniform sampler2DArray _5213;
layout(binding = 5) uniform sampler2DArray _5216;
layout(binding = 1) uniform sampler2D _5219;
layout(binding = 2) uniform sampler3D _5221;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    bool _4900 = false;
    bool _4821 = false;
    bool _4276 = false;
    bool _4187 = false;
    bool _3960 = false;
    {
        ivec3 _118 = ivec3(gl_GlobalInvocationID);
        if (!(any(greaterThanEqual(_118, ivec3(p.grid.xyz + vec3(0.5))))))
        {
            vec3 _2532 = fract((vec3(_118) + vec3(0.37000000476837158203125)) * 0.103100001811981201171875);
            vec3 _2538 = _2532 + vec3(dot(_2532, _2532.zyx + vec3(31.31999969482421875)));
            vec3 _2548 = fract((vec3(_118.yzx) + vec3(11.1000003814697265625)) * 0.103100001811981201171875);
            vec3 _2554 = _2548 + vec3(dot(_2548, _2548.zyx + vec3(31.31999969482421875)));
            vec3 _2564 = fract((vec3(_118.zxy) + vec3(23.700000762939453125)) * 0.103100001811981201171875);
            vec3 _2570 = _2564 + vec3(dot(_2564, _2564.zyx + vec3(31.31999969482421875)));
            vec3 _192 = fract(p.jitter.xyz + vec3(fract((_2538.x + _2538.y) * _2538.z), fract((_2554.x + _2554.y) * _2554.z), fract((_2570.x + _2570.y) * _2570.z)));
            vec2 _196 = vec2(_118.xy);
            float _203 = float(_118.z);
            float _2589 = (exp2((_203 + _192.z) / p.zParams.z) - p.zParams.y) / p.zParams.x;
            vec2 _2594 = (((_196 + _192.xy) / p.grid.xy) * 2.0) - vec2(1.0);
            vec3 _2607 = vec3((_2594.x * _2589) / p.unproject.x, ((-_2594.y) * _2589) / p.unproject.y, _2589);
            vec4 _256 = vec4(_2607, 0.0) * spvWorkaroundRowMajor(p.viewToWorld);
            vec3 world = _256.xyz;
            bool _2609;
            {
                if (p.shelter1.w < 0.5)
                {
                    _2609 = false;
                }
                else
                {
                    vec3 _2623 = world + p.cameraWorld.xyz;
                    ivec2 _2633 = ivec2(floor((_2623.xy - p.shelter0.xy) * p.shelter0.z));
                    int _2634 = _2633.x;
                    bool _2610;
                    if (_2634 < 0)
                    {
                        _2610 = true;
                    }
                    else
                    {
                        _2610 = _2633.y < 0;
                    }
                    if (_2610)
                    {
                        _2610 = true;
                    }
                    else
                    {
                        _2610 = _2634 >= int(p.shelter2.x);
                    }
                    if (_2610)
                    {
                        _2610 = true;
                    }
                    else
                    {
                        _2610 = _2633.y >= int(p.shelter2.y);
                    }
                    if (_2610)
                    {
                        _2609 = false;
                    }
                    else
                    {
                        vec4 _2666 = texelFetch(_5208, ivec3(_2633, 0).xy, 0);
                        float _2677 = floor((_2666.z * 255.0) + 0.5) + (floor((_2666.y * 255.0) + 0.5) * 256.0);
                        if (_2677 < 0.5)
                        {
                            _2609 = false;
                        }
                        else
                        {
                            float _2687 = p.shelter0.w + ((_2677 - 1.0) * p.shelter1.x);
                            float _2688 = _2623.z;
                            if (_2687 > (_2688 + p.shelter1.y))
                            {
                                _2610 = _2687 < (_2688 + p.shelter1.z);
                            }
                            else
                            {
                                _2610 = false;
                            }
                            _2609 = _2610;
                        }
                    }
                }
            }
            float _2704;
            {
                if (_2609)
                {
                    _2704 = 0.0;
                }
                else
                {
                    float _2737 = 1.0;
                    int _2738 = 0;
                    float _2739;
                    for (;;)
                    {
                        bool _2744_ladder_break = false;
                        {
                            if (!(_2738 < 8))
                            {
                                _2744_ladder_break = true;
                            }
                            else
                            {
                                if (p.volumeExtent.data[_2738].x <= 0.0)
                                {
                                    _2739 = _2737;
                                }
                                else
                                {
                                    vec3 _2767 = abs(world - p.volumeCentre.data[_2738].xyz);
                                    if (p.volumeCentre.data[_2738].w > 0.5)
                                    {
                                        _2739 = length(_2767) / max(p.volumeExtent.data[_2738].x, 0.001000000047497451305389404296875);
                                    }
                                    else
                                    {
                                        _2739 = max(_2767.x / max(p.volumeExtent.data[_2738].x, 0.001000000047497451305389404296875), max(_2767.y / max(p.volumeExtent.data[_2738].y, 0.001000000047497451305389404296875), _2767.z / max(p.volumeExtent.data[_2738].z, 0.001000000047497451305389404296875)));
                                    }
                                    _2739 = mix(_2737, p.volumeExtent.data[_2738].w, 1.0 - smoothstep(0.699999988079071044921875, 1.0, _2739));
                                }
                            }
                        }
                        if (_2744_ladder_break)
                        {
                            break;
                        }
                        _2737 = _2739;
                        _2738++;
                        continue;
                    }
                    float _2812;
                    {
                        if (p.dust.w <= 0.0)
                        {
                            _2812 = 1.0;
                        }
                        else
                        {
                            vec3 _2829 = world + (fract(p.cameraWorld.xyz * vec3(0.000244140625)) * 4096.0);
                            vec3 _2833 = vec3(0.60000002384185791015625, 0.25, 0.039999999105930328369140625) * p.phase.z;
                            vec3 _2836 = (_2829 + _2833) * vec3(0.0416666679084300994873046875);
                            vec3 _2853 = floor(_2836);
                            vec3 _2854 = fract(_2836);
                            vec3 _2859 = (_2854 * _2854) * (vec3(3.0) - (_2854 * 2.0));
                            vec3 _2888 = fract(_2853 * 0.103100001811981201171875);
                            vec3 _2894 = _2888 + vec3(dot(_2888, _2888.zyx + vec3(31.31999969482421875)));
                            vec3 _2904 = fract((_2853 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _2910 = _2904 + vec3(dot(_2904, _2904.zyx + vec3(31.31999969482421875)));
                            vec3 _2920 = fract((_2853 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _2926 = _2920 + vec3(dot(_2920, _2920.zyx + vec3(31.31999969482421875)));
                            vec3 _2936 = fract((_2853 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _2942 = _2936 + vec3(dot(_2936, _2936.zyx + vec3(31.31999969482421875)));
                            vec3 _2952 = fract((_2853 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _2958 = _2952 + vec3(dot(_2952, _2952.zyx + vec3(31.31999969482421875)));
                            vec3 _2968 = fract((_2853 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _2974 = _2968 + vec3(dot(_2968, _2968.zyx + vec3(31.31999969482421875)));
                            vec3 _2984 = fract((_2853 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _2990 = _2984 + vec3(dot(_2984, _2984.zyx + vec3(31.31999969482421875)));
                            vec3 _3000 = fract((_2853 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3006 = _3000 + vec3(dot(_3000, _3000.zyx + vec3(31.31999969482421875)));
                            float _2875 = _2859.x;
                            float _2878 = _2859.y;
                            float _2838 = mix(mix(mix(fract((_2894.x + _2894.y) * _2894.z), fract((_2910.x + _2910.y) * _2910.z), _2875), mix(fract((_2926.x + _2926.y) * _2926.z), fract((_2942.x + _2942.y) * _2942.z), _2875), _2878), mix(mix(fract((_2958.x + _2958.y) * _2958.z), fract((_2974.x + _2974.y) * _2974.z), _2875), mix(fract((_2990.x + _2990.y) * _2990.z), fract((_3006.x + _3006.y) * _3006.z), _2875), _2878), _2859.z) * 0.699999988079071044921875;
                            vec3 _2842 = (_2829 + (_2833 * 1.7000000476837158203125)) * vec3(0.111111111938953399658203125);
                            vec3 _3015 = floor(_2842);
                            vec3 _3016 = fract(_2842);
                            vec3 _3021 = (_3016 * _3016) * (vec3(3.0) - (_3016 * 2.0));
                            vec3 _3050 = fract(_3015 * 0.103100001811981201171875);
                            vec3 _3056 = _3050 + vec3(dot(_3050, _3050.zyx + vec3(31.31999969482421875)));
                            vec3 _3066 = fract((_3015 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3072 = _3066 + vec3(dot(_3066, _3066.zyx + vec3(31.31999969482421875)));
                            vec3 _3082 = fract((_3015 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3088 = _3082 + vec3(dot(_3082, _3082.zyx + vec3(31.31999969482421875)));
                            vec3 _3098 = fract((_3015 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3104 = _3098 + vec3(dot(_3098, _3098.zyx + vec3(31.31999969482421875)));
                            vec3 _3114 = fract((_3015 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3120 = _3114 + vec3(dot(_3114, _3114.zyx + vec3(31.31999969482421875)));
                            vec3 _3130 = fract((_3015 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3136 = _3130 + vec3(dot(_3130, _3130.zyx + vec3(31.31999969482421875)));
                            vec3 _3146 = fract((_3015 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3152 = _3146 + vec3(dot(_3146, _3146.zyx + vec3(31.31999969482421875)));
                            vec3 _3162 = fract((_3015 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3168 = _3162 + vec3(dot(_3162, _3162.zyx + vec3(31.31999969482421875)));
                            float _3037 = _3021.x;
                            float _3040 = _3021.y;
                            float _2844 = mix(mix(mix(fract((_3056.x + _3056.y) * _3056.z), fract((_3072.x + _3072.y) * _3072.z), _3037), mix(fract((_3088.x + _3088.y) * _3088.z), fract((_3104.x + _3104.y) * _3104.z), _3037), _3040), mix(mix(fract((_3120.x + _3120.y) * _3120.z), fract((_3136.x + _3136.y) * _3136.z), _3037), mix(fract((_3152.x + _3152.y) * _3152.z), fract((_3168.x + _3168.y) * _3168.z), _3037), _3040), _3021.z) * 0.300000011920928955078125;
                            _2812 = mix(1.0, 0.300000011920928955078125 + (1.39999997615814208984375 * (_2838 + _2844)), p.dust.w);
                        }
                    }
                    float _3176;
                    {
                        if (p.gale.w <= 0.0)
                        {
                            _3176 = 1.0;
                        }
                        else
                        {
                            vec3 _3193 = world + (fract(p.cameraWorld.xyz * vec3(0.000244140625)) * 4096.0);
                            float _3198 = max(length(p.gale.xy), 0.5);
                            vec2 _3200 = p.gale.xy / vec2(_3198);
                            float _3208 = _3198 * p.phase.z;
                            vec2 _3209 = _3193.xy;
                            vec3 _3216 = vec3((dot(_3209, _3200) - _3208) * 0.3333333432674407958984375, dot(_3209, vec2(-_3200.y, _3200.x)), _3193.z * 1.5);
                            vec3 _3218 = _3216 * vec3(0.071428574621677398681640625);
                            vec3 _3249 = floor(_3218);
                            vec3 _3250 = fract(_3218);
                            vec3 _3255 = (_3250 * _3250) * (vec3(3.0) - (_3250 * 2.0));
                            vec3 _3284 = fract(_3249 * 0.103100001811981201171875);
                            vec3 _3290 = _3284 + vec3(dot(_3284, _3284.zyx + vec3(31.31999969482421875)));
                            vec3 _3300 = fract((_3249 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3306 = _3300 + vec3(dot(_3300, _3300.zyx + vec3(31.31999969482421875)));
                            vec3 _3316 = fract((_3249 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3322 = _3316 + vec3(dot(_3316, _3316.zyx + vec3(31.31999969482421875)));
                            vec3 _3332 = fract((_3249 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3338 = _3332 + vec3(dot(_3332, _3332.zyx + vec3(31.31999969482421875)));
                            vec3 _3348 = fract((_3249 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3354 = _3348 + vec3(dot(_3348, _3348.zyx + vec3(31.31999969482421875)));
                            vec3 _3364 = fract((_3249 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3370 = _3364 + vec3(dot(_3364, _3364.zyx + vec3(31.31999969482421875)));
                            vec3 _3380 = fract((_3249 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3386 = _3380 + vec3(dot(_3380, _3380.zyx + vec3(31.31999969482421875)));
                            vec3 _3396 = fract((_3249 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3402 = _3396 + vec3(dot(_3396, _3396.zyx + vec3(31.31999969482421875)));
                            float _3271 = _3255.x;
                            float _3274 = _3255.y;
                            float _3220 = mix(mix(mix(fract((_3290.x + _3290.y) * _3290.z), fract((_3306.x + _3306.y) * _3306.z), _3271), mix(fract((_3322.x + _3322.y) * _3322.z), fract((_3338.x + _3338.y) * _3338.z), _3271), _3274), mix(mix(fract((_3354.x + _3354.y) * _3354.z), fract((_3370.x + _3370.y) * _3370.z), _3271), mix(fract((_3386.x + _3386.y) * _3386.z), fract((_3402.x + _3402.y) * _3402.z), _3271), _3274), _3255.z) * 0.64999997615814208984375;
                            vec3 _3225 = (_3216 + vec3(_3208 * 0.4000000059604644775390625, 17.0, 3.0)) * vec3(0.20000000298023223876953125);
                            vec3 _3411 = floor(_3225);
                            vec3 _3412 = fract(_3225);
                            vec3 _3417 = (_3412 * _3412) * (vec3(3.0) - (_3412 * 2.0));
                            vec3 _3446 = fract(_3411 * 0.103100001811981201171875);
                            vec3 _3452 = _3446 + vec3(dot(_3446, _3446.zyx + vec3(31.31999969482421875)));
                            vec3 _3462 = fract((_3411 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3468 = _3462 + vec3(dot(_3462, _3462.zyx + vec3(31.31999969482421875)));
                            vec3 _3478 = fract((_3411 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3484 = _3478 + vec3(dot(_3478, _3478.zyx + vec3(31.31999969482421875)));
                            vec3 _3494 = fract((_3411 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3500 = _3494 + vec3(dot(_3494, _3494.zyx + vec3(31.31999969482421875)));
                            vec3 _3510 = fract((_3411 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3516 = _3510 + vec3(dot(_3510, _3510.zyx + vec3(31.31999969482421875)));
                            vec3 _3526 = fract((_3411 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3532 = _3526 + vec3(dot(_3526, _3526.zyx + vec3(31.31999969482421875)));
                            vec3 _3542 = fract((_3411 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3548 = _3542 + vec3(dot(_3542, _3542.zyx + vec3(31.31999969482421875)));
                            vec3 _3558 = fract((_3411 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3564 = _3558 + vec3(dot(_3558, _3558.zyx + vec3(31.31999969482421875)));
                            float _3433 = _3417.x;
                            float _3436 = _3417.y;
                            float _3227 = mix(mix(mix(fract((_3452.x + _3452.y) * _3452.z), fract((_3468.x + _3468.y) * _3468.z), _3433), mix(fract((_3484.x + _3484.y) * _3484.z), fract((_3500.x + _3500.y) * _3500.z), _3433), _3436), mix(mix(fract((_3516.x + _3516.y) * _3516.z), fract((_3532.x + _3532.y) * _3532.z), _3433), mix(fract((_3548.x + _3548.y) * _3548.z), fract((_3564.x + _3564.y) * _3564.z), _3433), _3436), _3417.z) * 0.3499999940395355224609375;
                            _3176 = mix(1.0, (0.25 + (1.89999997615814208984375 * smoothstep(0.25, 0.75, _3220 + _3227))) * (0.800000011920928955078125 + (0.60000002384185791015625 * exp(max(_256.z - p.medium.z, 0.0) * (-0.16666667163372039794921875)))), p.gale.w);
                        }
                    }
                    _2704 = max((((p.medium.x * mix(exp((-max(_256.z - p.medium.z, 0.0)) * p.medium.y), 1.0, p.march.x)) * _2737) * _2812) * _3176, 0.0);
                }
            }
            float _3572;
            {
                float _3579 = max(p.dust.y, 1.0);
                if (_2609)
                {
                    _3572 = max(p.dust.z, 0.0);
                }
                else
                {
                    float _3597;
                    {
                        if (p.dust.w <= 0.0)
                        {
                            _3597 = 1.0;
                        }
                        else
                        {
                            vec3 _3614 = world + (fract(p.cameraWorld.xyz * vec3(0.000244140625)) * 4096.0);
                            vec3 _3618 = vec3(0.60000002384185791015625, 0.25, 0.039999999105930328369140625) * p.phase.z;
                            vec3 _3621 = (_3614 + _3618) * vec3(0.0416666679084300994873046875);
                            vec3 _3638 = floor(_3621);
                            vec3 _3639 = fract(_3621);
                            vec3 _3644 = (_3639 * _3639) * (vec3(3.0) - (_3639 * 2.0));
                            vec3 _3673 = fract(_3638 * 0.103100001811981201171875);
                            vec3 _3679 = _3673 + vec3(dot(_3673, _3673.zyx + vec3(31.31999969482421875)));
                            vec3 _3689 = fract((_3638 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3695 = _3689 + vec3(dot(_3689, _3689.zyx + vec3(31.31999969482421875)));
                            vec3 _3705 = fract((_3638 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3711 = _3705 + vec3(dot(_3705, _3705.zyx + vec3(31.31999969482421875)));
                            vec3 _3721 = fract((_3638 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3727 = _3721 + vec3(dot(_3721, _3721.zyx + vec3(31.31999969482421875)));
                            vec3 _3737 = fract((_3638 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3743 = _3737 + vec3(dot(_3737, _3737.zyx + vec3(31.31999969482421875)));
                            vec3 _3753 = fract((_3638 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3759 = _3753 + vec3(dot(_3753, _3753.zyx + vec3(31.31999969482421875)));
                            vec3 _3769 = fract((_3638 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3775 = _3769 + vec3(dot(_3769, _3769.zyx + vec3(31.31999969482421875)));
                            vec3 _3785 = fract((_3638 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3791 = _3785 + vec3(dot(_3785, _3785.zyx + vec3(31.31999969482421875)));
                            float _3660 = _3644.x;
                            float _3663 = _3644.y;
                            float _3623 = mix(mix(mix(fract((_3679.x + _3679.y) * _3679.z), fract((_3695.x + _3695.y) * _3695.z), _3660), mix(fract((_3711.x + _3711.y) * _3711.z), fract((_3727.x + _3727.y) * _3727.z), _3660), _3663), mix(mix(fract((_3743.x + _3743.y) * _3743.z), fract((_3759.x + _3759.y) * _3759.z), _3660), mix(fract((_3775.x + _3775.y) * _3775.z), fract((_3791.x + _3791.y) * _3791.z), _3660), _3663), _3644.z) * 0.699999988079071044921875;
                            vec3 _3627 = (_3614 + (_3618 * 1.7000000476837158203125)) * vec3(0.111111111938953399658203125);
                            vec3 _3800 = floor(_3627);
                            vec3 _3801 = fract(_3627);
                            vec3 _3806 = (_3801 * _3801) * (vec3(3.0) - (_3801 * 2.0));
                            vec3 _3835 = fract(_3800 * 0.103100001811981201171875);
                            vec3 _3841 = _3835 + vec3(dot(_3835, _3835.zyx + vec3(31.31999969482421875)));
                            vec3 _3851 = fract((_3800 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3857 = _3851 + vec3(dot(_3851, _3851.zyx + vec3(31.31999969482421875)));
                            vec3 _3867 = fract((_3800 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3873 = _3867 + vec3(dot(_3867, _3867.zyx + vec3(31.31999969482421875)));
                            vec3 _3883 = fract((_3800 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3889 = _3883 + vec3(dot(_3883, _3883.zyx + vec3(31.31999969482421875)));
                            vec3 _3899 = fract((_3800 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3905 = _3899 + vec3(dot(_3899, _3899.zyx + vec3(31.31999969482421875)));
                            vec3 _3915 = fract((_3800 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3921 = _3915 + vec3(dot(_3915, _3915.zyx + vec3(31.31999969482421875)));
                            vec3 _3931 = fract((_3800 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3937 = _3931 + vec3(dot(_3931, _3931.zyx + vec3(31.31999969482421875)));
                            vec3 _3947 = fract((_3800 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3953 = _3947 + vec3(dot(_3947, _3947.zyx + vec3(31.31999969482421875)));
                            float _3822 = _3806.x;
                            float _3825 = _3806.y;
                            float _3629 = mix(mix(mix(fract((_3841.x + _3841.y) * _3841.z), fract((_3857.x + _3857.y) * _3857.z), _3822), mix(fract((_3873.x + _3873.y) * _3873.z), fract((_3889.x + _3889.y) * _3889.z), _3822), _3825), mix(mix(fract((_3905.x + _3905.y) * _3905.z), fract((_3921.x + _3921.y) * _3921.z), _3822), mix(fract((_3937.x + _3937.y) * _3937.z), fract((_3953.x + _3953.y) * _3953.z), _3822), _3825), _3806.z) * 0.300000011920928955078125;
                            _3597 = mix(1.0, 0.300000011920928955078125 + (1.39999997615814208984375 * (_3623 + _3629)), p.dust.w);
                        }
                    }
                    _3572 = max((p.dust.x * (1.0 - smoothstep(0.5 * _3579, _3579, _2589))) * _3597, 0.0);
                }
            }
            vec3 _733 = normalize(_2607);
            float _734 = _2704 + _3572;
            vec3 direct;
            if (_734 > 0.0)
            {
                _3960 = false;
                float _3961;
                {
                    int _3981 = int(p.albedo.w + 0.5);
                    if (_3981 <= 0)
                    {
                        _3960 = true;
                        _3961 = 1.0;
                    }
                    else
                    {
                        int _3987 = clamp(_3981 - 1, 0, 3);
                        float _3962;
                        if (p.cascadeSplits[_3987] > 0.0)
                        {
                            _3962 = clamp((_2607.z - (p.cascadeSplits[_3987] * 0.550000011920928955078125)) / max(p.cascadeSplits[_3987] * 0.449999988079071044921875, 0.001000000047497451305389404296875), 0.0, 1.0);
                        }
                        else
                        {
                            _3962 = 1.0;
                        }
                        float _3963;
                        if (_3962 > 0.0)
                        {
                            float _4159;
                            {
                                if (int(p.fieldMisc.x + 0.5) <= 0)
                                {
                                    _4159 = 1.0;
                                }
                                else
                                {
                                    vec3 _4179 = normalize((vec4(p.sun.xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz);
                                    _4187 = false;
                                    float _4188;
                                    {
                                        if (int(p.fieldMisc.x + 0.5) <= 0)
                                        {
                                            _4187 = true;
                                            _4188 = 1.0;
                                        }
                                        else
                                        {
                                            float _4230 = (p.fieldOrigin.data[0].w * float(int(p.fieldMisc.y + 0.5))) * float(1 << (int(p.fieldMisc.x + 0.5) - 1));
                                            int _4189 = 0;
                                            float _4190 = 0.0;
                                            bool _4191;
                                            bool _4192;
                                            float _4194;
                                            float _4277;
                                            bool _4279;
                                            for (;;)
                                            {
                                                if (_4189 < 64)
                                                {
                                                    _4191 = _4190 < _4230;
                                                }
                                                else
                                                {
                                                    _4191 = false;
                                                }
                                                if (!_4191)
                                                {
                                                    break;
                                                }
                                                vec3 _4247 = world + (_4179 * _4190);
                                                _4276 = false;
                                                {
                                                    _4192 = false;
                                                    _4194 = p.fieldOrigin.data[0].w;
                                                    int _4278 = 0;
                                                    for (;;)
                                                    {
                                                        bool _4290_ladder_break = false;
                                                        {
                                                            if (!(_4278 < int(p.fieldMisc.x + 0.5)))
                                                            {
                                                                _4290_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                vec3 _4308 = (_4247 - p.fieldOrigin.data[_4278].xyz) / vec3(p.fieldOrigin.data[_4278].w);
                                                                if (any(lessThan(_4308, vec3(0.5))))
                                                                {
                                                                    _4279 = true;
                                                                }
                                                                else
                                                                {
                                                                    _4279 = any(greaterThan(_4308, vec3(float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5)));
                                                                }
                                                                if (!(_4279))
                                                                {
                                                                    _4192 = true;
                                                                    _4194 = p.fieldOrigin.data[_4278].w;
                                                                    _4276 = true;
                                                                    _4277 = ((textureLod(_5210, vec3(_4308.x / float(int(p.fieldMisc.y + 0.5)), _4308.y / float(int(p.fieldMisc.y + 0.5)), ((float(_4278) * float(int(p.fieldMisc.y + 0.5))) + _4308.z) / float(int(p.fieldMisc.y + 0.5) * int(p.fieldMisc.x + 0.5))), 0.0).x * 2.0) - 1.0) * p.fieldRange[_4278];
                                                                    _4290_ladder_break = true;
                                                                }
                                                            }
                                                        }
                                                        if (_4290_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _4278++;
                                                        continue;
                                                    }
                                                    if (!(_4276))
                                                    {
                                                        _4276 = true;
                                                        _4277 = 1000000.0;
                                                    }
                                                }
                                                if (!_4192)
                                                {
                                                    _4187 = true;
                                                    _4188 = 1.0;
                                                    break;
                                                }
                                                if (_4277 < ((0.5 * _4194) * clamp(_4190 / max(2.0 * _4194, 9.9999999747524270787835121154785e-07), 0.0, 1.0)))
                                                {
                                                    _4187 = true;
                                                    _4188 = 0.0;
                                                    break;
                                                }
                                                _4189++;
                                                _4190 += max(_4277, _4194 * 0.25);
                                                continue;
                                            }
                                            if (!(_4187))
                                            {
                                                _4187 = true;
                                                _4188 = 1.0;
                                            }
                                        }
                                    }
                                    _4159 = _4188;
                                }
                            }
                            _3963 = _4159;
                        }
                        else
                        {
                            _3963 = 1.0;
                        }
                        if (_3962 >= 1.0)
                        {
                            _3960 = true;
                            _3961 = _3963;
                        }
                        else
                        {
                            int _3964 = 0;
                            bool _3965;
                            float _3973;
                            for (;;)
                            {
                                bool _4014_ladder_break = false;
                                {
                                    if (!(_3964 < 4))
                                    {
                                        _4014_ladder_break = true;
                                    }
                                    else
                                    {
                                        if (_3964 >= _3981)
                                        {
                                            _3965 = true;
                                        }
                                        else
                                        {
                                            _3965 = _2607.z > p.cascadeSplits[_3964];
                                        }
                                        if (!(_3965))
                                        {
                                            vec4 _4039 = vec4(world, 1.0) * spvWorkaroundRowMajor(p.cascade.data[_3964]);
                                            vec3 _4043 = _4039.xyz / vec3(_4039.w);
                                            if (!(any(greaterThan(abs(_4043.xy), vec2(1.0)))))
                                            {
                                                float _4063 = ((_4043.z * 0.5) + 0.5) - p.sunColour.w;
                                                uvec3 _4065 = uvec3(textureSize(_5213, 0));
                                                vec2 _4073 = vec2(float(_4065.x), float(_4065.y));
                                                vec2 _4076 = (vec2((_4043.x * 0.5) + 0.5, 0.5 - (_4043.y * 0.5)) * _4073) - vec2(0.5);
                                                ivec2 _4078 = ivec2(floor(_4076));
                                                vec2 _4079 = fract(_4076);
                                                int _3970 = 0;
                                                float _3969 = 0.0;
                                                for (;;)
                                                {
                                                    if (!(_3970 < 2))
                                                    {
                                                        break;
                                                    }
                                                    int _3972 = 0;
                                                    float _3971 = _3969;
                                                    for (;;)
                                                    {
                                                        if (!(_3972 < 2))
                                                        {
                                                            break;
                                                        }
                                                        if (_4063 <= texelFetch(_5213, ivec4(clamp(_4078 + ivec2(_3972, _3970), ivec2(0), ivec2(_4073) - ivec2(1)), _3964, 0).xyz, 0).x)
                                                        {
                                                            _3973 = 1.0;
                                                        }
                                                        else
                                                        {
                                                            _3973 = 0.0;
                                                        }
                                                        float _4115 = _4079.x;
                                                        int _4117 = _3972;
                                                        float _4122 = _4079.y;
                                                        _3972++;
                                                        _3971 += ((_3973 * mix(1.0 - _4115, _4115, float(_4117))) * mix(1.0 - _4122, _4122, float(_3970)));
                                                        continue;
                                                    }
                                                    _3970++;
                                                    _3969 = _3971;
                                                    continue;
                                                }
                                                _3960 = true;
                                                _3961 = mix(_3969, _3963, _3962);
                                                _4014_ladder_break = true;
                                            }
                                        }
                                    }
                                }
                                if (_4014_ladder_break)
                                {
                                    break;
                                }
                                _3964++;
                                continue;
                            }
                            if (!(_3960))
                            {
                                _3960 = true;
                                _3961 = _3963;
                            }
                        }
                    }
                }
                float _1335 = dot(_733, p.sun.xyz);
                float _4429 = p.medium.w * p.medium.w;
                float _4441 = p.phase.x * p.phase.x;
                int rankedLamp[4] = int[](-1, -1, -1, -1);
                vec3 rankedLight[4] = vec3[](vec3(0.0), vec3(0.0), vec3(0.0), vec3(0.0));
                float rankedLuminance[4] = float[](0.0, 0.0, 0.0, 0.0);
                int _1391 = min(int(round(p.camera.w)), 160);
                int i = 0;
                direct = ((p.sunColour.xyz * p.march.z) * mix(mix((1.0 - _4429) / (12.56637096405029296875 * pow(max((1.0 + _4429) - ((2.0 * p.medium.w) * _1335), 9.9999997473787516355514526367188e-05), 1.5)), (1.0 - _4441) / (12.56637096405029296875 * pow(max((1.0 + _4441) - ((2.0 * p.phase.x) * _1335), 9.9999997473787516355514526367188e-05), 1.5)), p.phase.y), 0.079577468335628509521484375, p.march.y)) * _3961;
                int r;
                bool _25;
                bool _26;
                float attenuation;
                bool _4452;
                bool _4453;
                float _4588;
                bool _4589;
                vec4 _4590;
                vec3 _4591;
                int _4592;
                int _4593;
                int _4594;
                bool _4595;
                bool _4596;
                vec4 _4597;
                vec3 _4598;
                vec2 _4599;
                float _4604;
                for (;;)
                {
                    bool _41_ladder_break = false;
                    {
                        if (!(i < _1391))
                        {
                            _41_ladder_break = true;
                        }
                        else
                        {
                            vec3 toLight = p.lampPosition.data[i].xyz - _2607;
                            float _1407 = dot(toLight, toLight);
                            if (p.lampPosition.data[i].w <= 0.0)
                            {
                                _25 = true;
                            }
                            else
                            {
                                _25 = _1407 >= (p.lampPosition.data[i].w * p.lampPosition.data[i].w);
                            }
                            if (!(_25))
                            {
                                {
                                    if (p.shelter1.w < 0.5)
                                    {
                                        _4452 = false;
                                    }
                                    else
                                    {
                                        vec3 _4466 = ((vec4(p.lampPosition.data[i].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz - vec3(0.0, 0.0, 1.0)) + p.cameraWorld.xyz;
                                        ivec2 _4476 = ivec2(floor((_4466.xy - p.shelter0.xy) * p.shelter0.z));
                                        int _4477 = _4476.x;
                                        if (_4477 < 0)
                                        {
                                            _4453 = true;
                                        }
                                        else
                                        {
                                            _4453 = _4476.y < 0;
                                        }
                                        if (_4453)
                                        {
                                            _4453 = true;
                                        }
                                        else
                                        {
                                            _4453 = _4477 >= int(p.shelter2.x);
                                        }
                                        if (_4453)
                                        {
                                            _4453 = true;
                                        }
                                        else
                                        {
                                            _4453 = _4476.y >= int(p.shelter2.y);
                                        }
                                        if (_4453)
                                        {
                                            _4452 = false;
                                        }
                                        else
                                        {
                                            vec4 _4509 = texelFetch(_5208, ivec3(_4476, 0).xy, 0);
                                            float _4520 = floor((_4509.z * 255.0) + 0.5) + (floor((_4509.y * 255.0) + 0.5) * 256.0);
                                            if (_4520 < 0.5)
                                            {
                                                _4452 = false;
                                            }
                                            else
                                            {
                                                float _4530 = p.shelter0.w + ((_4520 - 1.0) * p.shelter1.x);
                                                float _4531 = _4466.z;
                                                if (_4530 > (_4531 + p.shelter1.y))
                                                {
                                                    _4453 = _4530 < (_4531 + p.shelter1.z);
                                                }
                                                else
                                                {
                                                    _4453 = false;
                                                }
                                                _4452 = _4453;
                                            }
                                        }
                                    }
                                }
                                if (_4452)
                                {
                                    _26 = !_2609;
                                }
                                else
                                {
                                    _26 = false;
                                }
                                if (!(_26))
                                {
                                    float ratio = _1407 / (p.lampPosition.data[i].w * p.lampPosition.data[i].w);
                                    float _1440 = clamp(1.0 - (ratio * ratio), 0.0, 1.0);
                                    float attenuation_1 = (_1440 * _1440) / (_1407 + 1.0);
                                    vec3 direction = toLight / vec3(sqrt(max(_1407, 9.9999999392252902907785028219223e-09)));
                                    if (dot(p.lampDirection.data[i].xyz, p.lampDirection.data[i].xyz) > 0.25)
                                    {
                                        attenuation = attenuation_1 * max(dot(normalize(p.lampDirection.data[i].xyz), -direction), 0.0);
                                    }
                                    else
                                    {
                                        attenuation = attenuation_1;
                                    }
                                    float _1480 = dot(_733, direction);
                                    float _4565 = p.medium.w * p.medium.w;
                                    float _4577 = p.phase.x * p.phase.x;
                                    vec3 lampLight = ((p.lampColour.data[i].xyz * p.lampColour.data[i].w) * attenuation) * mix(mix((1.0 - _4565) / (12.56637096405029296875 * pow(max((1.0 + _4565) - ((2.0 * p.medium.w) * _1480), 9.9999997473787516355514526367188e-05), 1.5)), (1.0 - _4577) / (12.56637096405029296875 * pow(max((1.0 + _4577) - ((2.0 * p.phase.x) * _1480), 9.9999997473787516355514526367188e-05), 1.5)), p.phase.y), 0.079577468335628509521484375, p.march.y);
                                    {
                                        if (i < 0)
                                        {
                                            _4589 = true;
                                        }
                                        else
                                        {
                                            _4589 = i >= 160;
                                        }
                                        if (_4589)
                                        {
                                            _4588 = -1.0;
                                        }
                                        else
                                        {
                                            int _4617 = i >> 2;
                                            int _4620 = i & 3;
                                            if (uFogLampMapParams.mapSlot.data[_4617][_4620] < 0)
                                            {
                                                _4588 = -1.0;
                                            }
                                            else
                                            {
                                                int _4626 = uFogLampMapParams.mapSlot.data[_4617][_4620] & 255;
                                                if ((uFogLampMapParams.mapSlot.data[_4617][_4620] & 256) != 0)
                                                {
                                                    _4589 = false;
                                                    _4590 = vec4(0.0, 0.0, 0.0, 1.0);
                                                    _4591 = vec3(0.0);
                                                    _4592 = 0;
                                                    _4593 = _4626;
                                                    for (;;)
                                                    {
                                                        if (_4592 < 6)
                                                        {
                                                            _4595 = !_4589;
                                                        }
                                                        else
                                                        {
                                                            _4595 = false;
                                                        }
                                                        if (!_4595)
                                                        {
                                                            break;
                                                        }
                                                        int _4667 = _4593 + _4592;
                                                        vec4 _4672 = vec4(world, 1.0) * spvWorkaroundRowMajor(uFogLampMapParams.mapMatrix.data[_4667]);
                                                        float _4673 = _4672.w;
                                                        if (_4673 > 9.9999997473787516355514526367188e-05)
                                                        {
                                                            vec3 _4678 = _4672.xyz / vec3(_4673);
                                                            if (all(lessThanEqual(abs(_4678.xy), vec2(1.0))))
                                                            {
                                                                _4596 = true;
                                                                _4597 = _4672;
                                                                _4598 = _4678;
                                                                _4594 = _4667;
                                                            }
                                                            else
                                                            {
                                                                _4596 = _4589;
                                                                _4597 = _4590;
                                                                _4598 = _4591;
                                                                _4594 = _4593;
                                                            }
                                                            _4589 = _4596;
                                                            _4590 = _4597;
                                                            _4591 = _4598;
                                                            _4593 = _4594;
                                                        }
                                                        _4592++;
                                                        continue;
                                                    }
                                                    if (!_4589)
                                                    {
                                                        _4588 = -1.0;
                                                    }
                                                    else
                                                    {
                                                        int _4708 = _4593 >> 1;
                                                        if ((_4593 & 1) != 0)
                                                        {
                                                            _4599 = uFogLampMapParams.mapDepth.data[_4708].zw;
                                                        }
                                                        else
                                                        {
                                                            _4599 = uFogLampMapParams.mapDepth.data[_4708].xy;
                                                        }
                                                        float _4725 = _4599.y / ((-1.0) - _4599.x);
                                                        if (_4590.w <= _4725)
                                                        {
                                                            _4588 = 1.0;
                                                        }
                                                        else
                                                        {
                                                            float _4740 = ((_4599.x + (_4599.y / max(max(_4590.w - (0.0500000007450580596923828125 + (0.00999999977648258209228515625 * _4590.w)), _4725 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5;
                                                            uvec3 _4742 = uvec3(textureSize(_5216, 0));
                                                            uint _4743 = _4742.x;
                                                            uint _4744 = _4742.y;
                                                            ivec2 _4764 = ivec2(floor((vec2((_4591.x * 0.5) + 0.5, 0.5 - (_4591.y * 0.5)) * vec2(float(_4743), float(_4744))) - vec2(0.5)));
                                                            ivec2 _4771 = ivec2(int(_4743) - 1, int(_4744) - 1);
                                                            _4592 = 0;
                                                            float _4603 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_4592 < 2))
                                                                {
                                                                    break;
                                                                }
                                                                _4594 = 0;
                                                                for (;;)
                                                                {
                                                                    if (!(_4594 < 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    if (texelFetch(_5216, ivec4(clamp(_4764 + ivec2(_4594, _4592), ivec2(0), _4771), _4593, 0).xyz, 0).x >= _4740)
                                                                    {
                                                                        _4604 = 0.25;
                                                                    }
                                                                    else
                                                                    {
                                                                        _4604 = 0.0;
                                                                    }
                                                                    _4594++;
                                                                    _4603 += _4604;
                                                                    continue;
                                                                }
                                                                _4592++;
                                                                continue;
                                                            }
                                                            _4588 = _4603;
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    vec4 _4635 = vec4(world, 1.0) * spvWorkaroundRowMajor(uFogLampMapParams.mapMatrix.data[_4626]);
                                                    float _4636 = _4635.w;
                                                    if (_4636 <= 9.9999997473787516355514526367188e-05)
                                                    {
                                                        _4588 = -1.0;
                                                    }
                                                    else
                                                    {
                                                        vec3 _4642 = _4635.xyz / vec3(_4636);
                                                        if (any(greaterThan(abs(_4642.xy), vec2(1.0))))
                                                        {
                                                            _4588 = -1.0;
                                                        }
                                                        else
                                                        {
                                                            _4590 = _4635;
                                                            _4591 = _4642;
                                                            _4593 = _4626;
                                                            int _4708 = _4593 >> 1;
                                                            if ((_4593 & 1) != 0)
                                                            {
                                                                _4599 = uFogLampMapParams.mapDepth.data[_4708].zw;
                                                            }
                                                            else
                                                            {
                                                                _4599 = uFogLampMapParams.mapDepth.data[_4708].xy;
                                                            }
                                                            float _4725 = _4599.y / ((-1.0) - _4599.x);
                                                            if (_4590.w <= _4725)
                                                            {
                                                                _4588 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                float _4740 = ((_4599.x + (_4599.y / max(max(_4590.w - (0.0500000007450580596923828125 + (0.00999999977648258209228515625 * _4590.w)), _4725 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5;
                                                                uvec3 _4742 = uvec3(textureSize(_5216, 0));
                                                                uint _4743 = _4742.x;
                                                                uint _4744 = _4742.y;
                                                                ivec2 _4764 = ivec2(floor((vec2((_4591.x * 0.5) + 0.5, 0.5 - (_4591.y * 0.5)) * vec2(float(_4743), float(_4744))) - vec2(0.5)));
                                                                ivec2 _4771 = ivec2(int(_4743) - 1, int(_4744) - 1);
                                                                _4592 = 0;
                                                                float _4603 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_4592 < 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    _4594 = 0;
                                                                    for (;;)
                                                                    {
                                                                        if (!(_4594 < 2))
                                                                        {
                                                                            break;
                                                                        }
                                                                        if (texelFetch(_5216, ivec4(clamp(_4764 + ivec2(_4594, _4592), ivec2(0), _4771), _4593, 0).xyz, 0).x >= _4740)
                                                                        {
                                                                            _4604 = 0.25;
                                                                        }
                                                                        else
                                                                        {
                                                                            _4604 = 0.0;
                                                                        }
                                                                        _4594++;
                                                                        _4603 += _4604;
                                                                        continue;
                                                                    }
                                                                    _4592++;
                                                                    continue;
                                                                }
                                                                _4588 = _4603;
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (_4588 >= 0.0)
                                    {
                                        direct += (lampLight * _4588);
                                    }
                                    else
                                    {
                                        float _1844 = dot(lampLight, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
                                        r = 2;
                                        int r_1 = 1;
                                        for (;;)
                                        {
                                            if (!(r_1 >= 0))
                                            {
                                                break;
                                            }
                                            if (_1844 > rankedLuminance[r_1])
                                            {
                                                r = r_1;
                                            }
                                            r_1--;
                                            continue;
                                        }
                                        if (r < 2)
                                        {
                                            int r_2 = 1;
                                            for (;;)
                                            {
                                                if (!(r_2 > r))
                                                {
                                                    break;
                                                }
                                                int _1880 = r_2 - 1;
                                                rankedLamp[r_2] = rankedLamp[_1880];
                                                rankedLight[r_2] = rankedLight[_1880];
                                                rankedLuminance[r_2] = rankedLuminance[_1880];
                                                r_2 = _1880;
                                                continue;
                                            }
                                            rankedLamp[r] = i;
                                            rankedLight[r] = lampLight;
                                            rankedLuminance[r] = _1844;
                                        }
                                        direct += lampLight;
                                    }
                                }
                            }
                        }
                    }
                    if (_41_ladder_break)
                    {
                        break;
                    }
                    i++;
                    continue;
                }
                r = 0;
                vec3 sky;
                float _4822;
                bool _4825;
                bool _4826;
                float _4828;
                float _4901;
                bool _4903;
                for (;;)
                {
                    if (!(r < 2))
                    {
                        break;
                    }
                    if (rankedLamp[r] >= 0)
                    {
                        _4821 = false;
                        {
                            if (int(p.fieldMisc.x + 0.5) <= 0)
                            {
                                _4821 = true;
                                _4822 = 1.0;
                            }
                            else
                            {
                                vec3 _4849 = (vec4(p.lampPosition.data[rankedLamp[r]].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz - world;
                                float _4850 = length(_4849);
                                float _4852 = _4850 - max(clamp(p.lampDirection.data[rankedLamp[r]].w * 0.5, 0.0500000007450580596923828125, 0.20000000298023223876953125), p.fieldOrigin.data[0].w);
                                if (_4852 <= 0.0)
                                {
                                    _4821 = true;
                                    _4822 = 1.0;
                                }
                                else
                                {
                                    vec3 _4857 = _4849 / vec3(_4850);
                                    int _4823 = 0;
                                    float _4824 = 0.0;
                                    for (;;)
                                    {
                                        if (_4823 < 48)
                                        {
                                            _4825 = _4824 < _4852;
                                        }
                                        else
                                        {
                                            _4825 = false;
                                        }
                                        if (!_4825)
                                        {
                                            break;
                                        }
                                        vec3 _4874 = world + (_4857 * _4824);
                                        _4900 = false;
                                        {
                                            _4826 = false;
                                            _4828 = p.fieldOrigin.data[0].w;
                                            int _4902 = 0;
                                            for (;;)
                                            {
                                                bool _4914_ladder_break = false;
                                                {
                                                    if (!(_4902 < int(p.fieldMisc.x + 0.5)))
                                                    {
                                                        _4914_ladder_break = true;
                                                    }
                                                    else
                                                    {
                                                        vec3 _4932 = (_4874 - p.fieldOrigin.data[_4902].xyz) / vec3(p.fieldOrigin.data[_4902].w);
                                                        if (any(lessThan(_4932, vec3(0.5))))
                                                        {
                                                            _4903 = true;
                                                        }
                                                        else
                                                        {
                                                            _4903 = any(greaterThan(_4932, vec3(float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5)));
                                                        }
                                                        if (!(_4903))
                                                        {
                                                            _4826 = true;
                                                            _4828 = p.fieldOrigin.data[_4902].w;
                                                            _4900 = true;
                                                            _4901 = ((textureLod(_5210, vec3(_4932.x / float(int(p.fieldMisc.y + 0.5)), _4932.y / float(int(p.fieldMisc.y + 0.5)), ((float(_4902) * float(int(p.fieldMisc.y + 0.5))) + _4932.z) / float(int(p.fieldMisc.y + 0.5) * int(p.fieldMisc.x + 0.5))), 0.0).x * 2.0) - 1.0) * p.fieldRange[_4902];
                                                            _4914_ladder_break = true;
                                                        }
                                                    }
                                                }
                                                if (_4914_ladder_break)
                                                {
                                                    break;
                                                }
                                                _4902++;
                                                continue;
                                            }
                                            if (!(_4900))
                                            {
                                                _4900 = true;
                                                _4901 = 1000000.0;
                                            }
                                        }
                                        if (!_4826)
                                        {
                                            _4821 = true;
                                            _4822 = 1.0;
                                            break;
                                        }
                                        if (_4901 < ((0.5 * _4828) * clamp(_4824 / max(2.0 * _4828, 9.9999999747524270787835121154785e-07), 0.0, 1.0)))
                                        {
                                            _4821 = true;
                                            _4822 = 0.0;
                                            break;
                                        }
                                        _4823++;
                                        _4824 += max(_4901, _4828 * 0.25);
                                        continue;
                                    }
                                    if (!(_4821))
                                    {
                                        _4821 = true;
                                        _4822 = 1.0;
                                    }
                                }
                            }
                        }
                        sky = direct - (rankedLight[r] * (1.0 - _4822));
                    }
                    else
                    {
                        sky = direct;
                    }
                    r++;
                    direct = sky;
                    continue;
                }
                if (p.ambient.w > 0.5)
                {
                    vec3 _2239 = (-(vec4(_733, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz) * p.medium.w;
                    vec4 _5036 = vec4(_2239, 1.0);
                    vec4 _5052 = _5036.xyzz * _5036.yzzx;
                    float _5070 = _2239.x;
                    float _5072 = _2239.y;
                    sky = max(vec3(0.0), (vec3(dot(texelFetch(_5219, ivec2(0), 0), _5036), dot(texelFetch(_5219, ivec2(1, 0), 0), _5036), dot(texelFetch(_5219, ivec2(2, 0), 0), _5036)) + vec3(dot(texelFetch(_5219, ivec2(3, 0), 0), _5052), dot(texelFetch(_5219, ivec2(4, 0), 0), _5052), dot(texelFetch(_5219, ivec2(5, 0), 0), _5052))) + (texelFetch(_5219, ivec2(6, 0), 0).xyz * ((_5070 * _5070) - (_5072 * _5072))));
                }
                else
                {
                    sky = p.ambient.xyz;
                }
                direct = ((max(direct, vec3(0.0)) * _734) + ((sky * p.march.w) * _2704)) * p.albedo.xyz;
            }
            else
            {
                direct = vec3(0.0);
            }
            vec4 result_1 = vec4(direct, _734);
            vec4 result;
            if (p.jitter.w > 0.5)
            {
                float _5091 = (exp2((_203 + 0.5) / p.zParams.z) - p.zParams.y) / p.zParams.x;
                vec2 _5096 = (((_196 + vec2(0.5)) / p.grid.xy) * 2.0) - vec2(1.0);
                vec3 historyUvw;
                bool _5111;
                {
                    historyUvw = vec3(0.0);
                    vec4 _5123 = vec4((vec4(vec3((_5096.x * _5091) / p.unproject.x, ((-_5096.y) * _5091) / p.unproject.y, _5091), 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz + p.camera.xyz, 0.0) * spvWorkaroundRowMajor(p.prevWorldToView);
                    float _5125 = _5123.z;
                    if (_5125 <= p.prevUnproject.z)
                    {
                        _5111 = false;
                    }
                    else
                    {
                        vec3 _5152 = vec3((vec2((_5123.x * p.prevUnproject.x) / _5125, ((-_5123.y) * p.prevUnproject.y) / _5125) * 0.5) + vec2(0.5), (p.zParams.z * log2(max((p.zParams.x * _5125) + p.zParams.y, 9.9999999747524270787835121154785e-07))) * p.zParams.w);
                        historyUvw = _5152;
                        bool _5112;
                        if (all(greaterThanEqual(_5152, vec3(0.0))))
                        {
                            _5112 = all(lessThanEqual(historyUvw, vec3(1.0)));
                        }
                        else
                        {
                            _5112 = false;
                        }
                        _5111 = _5112;
                    }
                }
                if (_5111)
                {
                    result = mix(result_1, textureLod(_5221, historyUvw, 0.0), vec4(p.grid.w));
                }
                else
                {
                    result = result_1;
                }
            }
            else
            {
                result = result_1;
            }
            imageStore(uScattering, ivec3(gl_GlobalInvocationID), max(result, vec4(0.0)));
        }
    }
}

