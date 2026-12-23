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
layout(binding = 3) uniform sampler2D _5231;
layout(binding = 4) uniform sampler3D _5233;
layout(binding = 0) uniform sampler2DArray _5236;
layout(binding = 5) uniform sampler2DArray _5239;
layout(binding = 1) uniform sampler2D _5242;
layout(binding = 2) uniform sampler3D _5244;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    bool _4923 = false;
    bool _4844 = false;
    bool _4299 = false;
    bool _4210 = false;
    bool _3983 = false;
    {
        ivec3 _121 = ivec3(gl_GlobalInvocationID);
        if (!(any(greaterThanEqual(_121, ivec3(p.grid.xyz + vec3(0.5))))))
        {
            vec3 _2556 = fract((vec3(_121) + vec3(0.37000000476837158203125)) * 0.103100001811981201171875);
            vec3 _2562 = _2556 + vec3(dot(_2556, _2556.zyx + vec3(31.31999969482421875)));
            vec3 _2572 = fract((vec3(_121.yzx) + vec3(11.1000003814697265625)) * 0.103100001811981201171875);
            vec3 _2578 = _2572 + vec3(dot(_2572, _2572.zyx + vec3(31.31999969482421875)));
            vec3 _2588 = fract((vec3(_121.zxy) + vec3(23.700000762939453125)) * 0.103100001811981201171875);
            vec3 _2594 = _2588 + vec3(dot(_2588, _2588.zyx + vec3(31.31999969482421875)));
            vec3 _195 = fract(p.jitter.xyz + vec3(fract((_2562.x + _2562.y) * _2562.z), fract((_2578.x + _2578.y) * _2578.z), fract((_2594.x + _2594.y) * _2594.z)));
            vec2 _199 = vec2(_121.xy);
            float _206 = float(_121.z);
            float _2613 = (exp2((_206 + _195.z) / p.zParams.z) - p.zParams.y) / p.zParams.x;
            vec2 _2618 = (((_199 + _195.xy) / p.grid.xy) * 2.0) - vec2(1.0);
            vec3 _2631 = vec3((_2618.x * _2613) / p.unproject.x, ((-_2618.y) * _2613) / p.unproject.y, _2613);
            vec4 _259 = vec4(_2631, 0.0) * spvWorkaroundRowMajor(p.viewToWorld);
            vec3 world = _259.xyz;
            bool _2633;
            {
                if (p.shelter1.w < 0.5)
                {
                    _2633 = false;
                }
                else
                {
                    vec3 _2647 = world + p.cameraWorld.xyz;
                    ivec2 _2657 = ivec2(floor((_2647.xy - p.shelter0.xy) * p.shelter0.z));
                    int _2658 = _2657.x;
                    bool _2634;
                    if (_2658 < 0)
                    {
                        _2634 = true;
                    }
                    else
                    {
                        _2634 = _2657.y < 0;
                    }
                    if (_2634)
                    {
                        _2634 = true;
                    }
                    else
                    {
                        _2634 = _2658 >= int(p.shelter2.x);
                    }
                    if (_2634)
                    {
                        _2634 = true;
                    }
                    else
                    {
                        _2634 = _2657.y >= int(p.shelter2.y);
                    }
                    if (_2634)
                    {
                        _2633 = false;
                    }
                    else
                    {
                        vec4 _2690 = texelFetch(_5231, ivec3(_2657, 0).xy, 0);
                        float _2701 = floor((_2690.z * 255.0) + 0.5) + (floor((_2690.y * 255.0) + 0.5) * 256.0);
                        if (_2701 < 0.5)
                        {
                            _2633 = false;
                        }
                        else
                        {
                            float _2711 = p.shelter0.w + ((_2701 - 1.0) * p.shelter1.x);
                            float _2712 = _2647.z;
                            if (_2711 > (_2712 + p.shelter1.y))
                            {
                                _2634 = _2711 < (_2712 + p.shelter1.z);
                            }
                            else
                            {
                                _2634 = false;
                            }
                            _2633 = _2634;
                        }
                    }
                }
            }
            float _2728;
            {
                if (_2633)
                {
                    _2728 = 0.0;
                }
                else
                {
                    float _2761 = 1.0;
                    int _2762 = 0;
                    float _2763;
                    for (;;)
                    {
                        bool _2768_ladder_break = false;
                        {
                            if (!(_2762 < 8))
                            {
                                _2768_ladder_break = true;
                            }
                            else
                            {
                                if (p.volumeExtent.data[_2762].x <= 0.0)
                                {
                                    _2763 = _2761;
                                }
                                else
                                {
                                    vec3 _2791 = abs(world - p.volumeCentre.data[_2762].xyz);
                                    if (p.volumeCentre.data[_2762].w > 0.5)
                                    {
                                        _2763 = length(_2791) / max(p.volumeExtent.data[_2762].x, 0.001000000047497451305389404296875);
                                    }
                                    else
                                    {
                                        _2763 = max(_2791.x / max(p.volumeExtent.data[_2762].x, 0.001000000047497451305389404296875), max(_2791.y / max(p.volumeExtent.data[_2762].y, 0.001000000047497451305389404296875), _2791.z / max(p.volumeExtent.data[_2762].z, 0.001000000047497451305389404296875)));
                                    }
                                    _2763 = mix(_2761, p.volumeExtent.data[_2762].w, 1.0 - smoothstep(0.699999988079071044921875, 1.0, _2763));
                                }
                            }
                        }
                        if (_2768_ladder_break)
                        {
                            break;
                        }
                        _2761 = _2763;
                        _2762++;
                        continue;
                    }
                    float _2836;
                    {
                        if (p.dust.w <= 0.0)
                        {
                            _2836 = 1.0;
                        }
                        else
                        {
                            vec3 _2849 = world + p.cameraWorld.xyz;
                            vec3 _2853 = vec3(0.60000002384185791015625, 0.25, 0.039999999105930328369140625) * p.phase.z;
                            vec3 _2856 = (_2849 + _2853) * vec3(0.0416666679084300994873046875);
                            vec3 _2873 = floor(_2856);
                            vec3 _2874 = fract(_2856);
                            vec3 _2879 = (_2874 * _2874) * (vec3(3.0) - (_2874 * 2.0));
                            vec3 _2908 = fract(_2873 * 0.103100001811981201171875);
                            vec3 _2914 = _2908 + vec3(dot(_2908, _2908.zyx + vec3(31.31999969482421875)));
                            vec3 _2924 = fract((_2873 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _2930 = _2924 + vec3(dot(_2924, _2924.zyx + vec3(31.31999969482421875)));
                            vec3 _2940 = fract((_2873 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _2946 = _2940 + vec3(dot(_2940, _2940.zyx + vec3(31.31999969482421875)));
                            vec3 _2956 = fract((_2873 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _2962 = _2956 + vec3(dot(_2956, _2956.zyx + vec3(31.31999969482421875)));
                            vec3 _2972 = fract((_2873 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _2978 = _2972 + vec3(dot(_2972, _2972.zyx + vec3(31.31999969482421875)));
                            vec3 _2988 = fract((_2873 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _2994 = _2988 + vec3(dot(_2988, _2988.zyx + vec3(31.31999969482421875)));
                            vec3 _3004 = fract((_2873 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3010 = _3004 + vec3(dot(_3004, _3004.zyx + vec3(31.31999969482421875)));
                            vec3 _3020 = fract((_2873 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3026 = _3020 + vec3(dot(_3020, _3020.zyx + vec3(31.31999969482421875)));
                            float _2895 = _2879.x;
                            float _2898 = _2879.y;
                            float _2858 = mix(mix(mix(fract((_2914.x + _2914.y) * _2914.z), fract((_2930.x + _2930.y) * _2930.z), _2895), mix(fract((_2946.x + _2946.y) * _2946.z), fract((_2962.x + _2962.y) * _2962.z), _2895), _2898), mix(mix(fract((_2978.x + _2978.y) * _2978.z), fract((_2994.x + _2994.y) * _2994.z), _2895), mix(fract((_3010.x + _3010.y) * _3010.z), fract((_3026.x + _3026.y) * _3026.z), _2895), _2898), _2879.z) * 0.699999988079071044921875;
                            vec3 _2862 = (_2849 + (_2853 * 1.7000000476837158203125)) * vec3(0.111111111938953399658203125);
                            vec3 _3035 = floor(_2862);
                            vec3 _3036 = fract(_2862);
                            vec3 _3041 = (_3036 * _3036) * (vec3(3.0) - (_3036 * 2.0));
                            vec3 _3070 = fract(_3035 * 0.103100001811981201171875);
                            vec3 _3076 = _3070 + vec3(dot(_3070, _3070.zyx + vec3(31.31999969482421875)));
                            vec3 _3086 = fract((_3035 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3092 = _3086 + vec3(dot(_3086, _3086.zyx + vec3(31.31999969482421875)));
                            vec3 _3102 = fract((_3035 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3108 = _3102 + vec3(dot(_3102, _3102.zyx + vec3(31.31999969482421875)));
                            vec3 _3118 = fract((_3035 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3124 = _3118 + vec3(dot(_3118, _3118.zyx + vec3(31.31999969482421875)));
                            vec3 _3134 = fract((_3035 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3140 = _3134 + vec3(dot(_3134, _3134.zyx + vec3(31.31999969482421875)));
                            vec3 _3150 = fract((_3035 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3156 = _3150 + vec3(dot(_3150, _3150.zyx + vec3(31.31999969482421875)));
                            vec3 _3166 = fract((_3035 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3172 = _3166 + vec3(dot(_3166, _3166.zyx + vec3(31.31999969482421875)));
                            vec3 _3182 = fract((_3035 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3188 = _3182 + vec3(dot(_3182, _3182.zyx + vec3(31.31999969482421875)));
                            float _3057 = _3041.x;
                            float _3060 = _3041.y;
                            float _2864 = mix(mix(mix(fract((_3076.x + _3076.y) * _3076.z), fract((_3092.x + _3092.y) * _3092.z), _3057), mix(fract((_3108.x + _3108.y) * _3108.z), fract((_3124.x + _3124.y) * _3124.z), _3057), _3060), mix(mix(fract((_3140.x + _3140.y) * _3140.z), fract((_3156.x + _3156.y) * _3156.z), _3057), mix(fract((_3172.x + _3172.y) * _3172.z), fract((_3188.x + _3188.y) * _3188.z), _3057), _3060), _3041.z) * 0.300000011920928955078125;
                            _2836 = mix(1.0, 0.300000011920928955078125 + (1.39999997615814208984375 * (_2858 + _2864)), p.dust.w);
                        }
                    }
                    float _3196;
                    {
                        if (p.gale.w <= 0.0)
                        {
                            _3196 = 1.0;
                        }
                        else
                        {
                            vec3 _3214 = world + (fract(p.cameraWorld.xyz * vec3(0.000244140625)) * 4096.0);
                            float _3218 = length(p.gale.xy);
                            vec2 _3197;
                            if (_3218 > 9.9999997473787516355514526367188e-05)
                            {
                                _3197 = p.gale.xy / vec2(_3218);
                            }
                            else
                            {
                                _3197 = vec2(1.0, 0.0);
                            }
                            float _3234 = _3218 * p.phase.z;
                            vec2 _3235 = _3214.xy;
                            vec3 _3243 = vec3((dot(_3235, _3197) - _3234) * 0.3333333432674407958984375, dot(_3235, vec2(-_3197.y, _3197.x)), _3214.z * 1.5);
                            vec3 _3245 = _3243 * vec3(0.071428574621677398681640625);
                            vec3 _3276 = floor(_3245);
                            vec3 _3277 = fract(_3245);
                            vec3 _3282 = (_3277 * _3277) * (vec3(3.0) - (_3277 * 2.0));
                            vec3 _3311 = fract(_3276 * 0.103100001811981201171875);
                            vec3 _3317 = _3311 + vec3(dot(_3311, _3311.zyx + vec3(31.31999969482421875)));
                            vec3 _3327 = fract((_3276 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3333 = _3327 + vec3(dot(_3327, _3327.zyx + vec3(31.31999969482421875)));
                            vec3 _3343 = fract((_3276 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3349 = _3343 + vec3(dot(_3343, _3343.zyx + vec3(31.31999969482421875)));
                            vec3 _3359 = fract((_3276 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3365 = _3359 + vec3(dot(_3359, _3359.zyx + vec3(31.31999969482421875)));
                            vec3 _3375 = fract((_3276 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3381 = _3375 + vec3(dot(_3375, _3375.zyx + vec3(31.31999969482421875)));
                            vec3 _3391 = fract((_3276 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3397 = _3391 + vec3(dot(_3391, _3391.zyx + vec3(31.31999969482421875)));
                            vec3 _3407 = fract((_3276 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3413 = _3407 + vec3(dot(_3407, _3407.zyx + vec3(31.31999969482421875)));
                            vec3 _3423 = fract((_3276 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3429 = _3423 + vec3(dot(_3423, _3423.zyx + vec3(31.31999969482421875)));
                            float _3298 = _3282.x;
                            float _3301 = _3282.y;
                            float _3247 = mix(mix(mix(fract((_3317.x + _3317.y) * _3317.z), fract((_3333.x + _3333.y) * _3333.z), _3298), mix(fract((_3349.x + _3349.y) * _3349.z), fract((_3365.x + _3365.y) * _3365.z), _3298), _3301), mix(mix(fract((_3381.x + _3381.y) * _3381.z), fract((_3397.x + _3397.y) * _3397.z), _3298), mix(fract((_3413.x + _3413.y) * _3413.z), fract((_3429.x + _3429.y) * _3429.z), _3298), _3301), _3282.z) * 0.64999997615814208984375;
                            vec3 _3252 = (_3243 + vec3(_3234 * 0.4000000059604644775390625, 17.0, 3.0)) * vec3(0.20000000298023223876953125);
                            vec3 _3438 = floor(_3252);
                            vec3 _3439 = fract(_3252);
                            vec3 _3444 = (_3439 * _3439) * (vec3(3.0) - (_3439 * 2.0));
                            vec3 _3473 = fract(_3438 * 0.103100001811981201171875);
                            vec3 _3479 = _3473 + vec3(dot(_3473, _3473.zyx + vec3(31.31999969482421875)));
                            vec3 _3489 = fract((_3438 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3495 = _3489 + vec3(dot(_3489, _3489.zyx + vec3(31.31999969482421875)));
                            vec3 _3505 = fract((_3438 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3511 = _3505 + vec3(dot(_3505, _3505.zyx + vec3(31.31999969482421875)));
                            vec3 _3521 = fract((_3438 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3527 = _3521 + vec3(dot(_3521, _3521.zyx + vec3(31.31999969482421875)));
                            vec3 _3537 = fract((_3438 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3543 = _3537 + vec3(dot(_3537, _3537.zyx + vec3(31.31999969482421875)));
                            vec3 _3553 = fract((_3438 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3559 = _3553 + vec3(dot(_3553, _3553.zyx + vec3(31.31999969482421875)));
                            vec3 _3569 = fract((_3438 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3575 = _3569 + vec3(dot(_3569, _3569.zyx + vec3(31.31999969482421875)));
                            vec3 _3585 = fract((_3438 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3591 = _3585 + vec3(dot(_3585, _3585.zyx + vec3(31.31999969482421875)));
                            float _3460 = _3444.x;
                            float _3463 = _3444.y;
                            float _3254 = mix(mix(mix(fract((_3479.x + _3479.y) * _3479.z), fract((_3495.x + _3495.y) * _3495.z), _3460), mix(fract((_3511.x + _3511.y) * _3511.z), fract((_3527.x + _3527.y) * _3527.z), _3460), _3463), mix(mix(fract((_3543.x + _3543.y) * _3543.z), fract((_3559.x + _3559.y) * _3559.z), _3460), mix(fract((_3575.x + _3575.y) * _3575.z), fract((_3591.x + _3591.y) * _3591.z), _3460), _3463), _3444.z) * 0.3499999940395355224609375;
                            _3196 = mix(1.0, (0.25 + (1.89999997615814208984375 * smoothstep(0.25, 0.75, _3247 + _3254))) * (0.800000011920928955078125 + (0.60000002384185791015625 * exp(max(_259.z - p.medium.z, 0.0) * (-0.16666667163372039794921875)))), p.gale.w);
                        }
                    }
                    _2728 = max((((p.medium.x * mix(exp((-max(_259.z - p.medium.z, 0.0)) * p.medium.y), 1.0, p.march.x)) * _2761) * _2836) * _3196, 0.0);
                }
            }
            float _3599;
            {
                float _3606 = max(p.dust.y, 1.0);
                if (_2633)
                {
                    _3599 = max(p.dust.z, 0.0);
                }
                else
                {
                    float _3624;
                    {
                        if (p.dust.w <= 0.0)
                        {
                            _3624 = 1.0;
                        }
                        else
                        {
                            vec3 _3637 = world + p.cameraWorld.xyz;
                            vec3 _3641 = vec3(0.60000002384185791015625, 0.25, 0.039999999105930328369140625) * p.phase.z;
                            vec3 _3644 = (_3637 + _3641) * vec3(0.0416666679084300994873046875);
                            vec3 _3661 = floor(_3644);
                            vec3 _3662 = fract(_3644);
                            vec3 _3667 = (_3662 * _3662) * (vec3(3.0) - (_3662 * 2.0));
                            vec3 _3696 = fract(_3661 * 0.103100001811981201171875);
                            vec3 _3702 = _3696 + vec3(dot(_3696, _3696.zyx + vec3(31.31999969482421875)));
                            vec3 _3712 = fract((_3661 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3718 = _3712 + vec3(dot(_3712, _3712.zyx + vec3(31.31999969482421875)));
                            vec3 _3728 = fract((_3661 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3734 = _3728 + vec3(dot(_3728, _3728.zyx + vec3(31.31999969482421875)));
                            vec3 _3744 = fract((_3661 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3750 = _3744 + vec3(dot(_3744, _3744.zyx + vec3(31.31999969482421875)));
                            vec3 _3760 = fract((_3661 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3766 = _3760 + vec3(dot(_3760, _3760.zyx + vec3(31.31999969482421875)));
                            vec3 _3776 = fract((_3661 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3782 = _3776 + vec3(dot(_3776, _3776.zyx + vec3(31.31999969482421875)));
                            vec3 _3792 = fract((_3661 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3798 = _3792 + vec3(dot(_3792, _3792.zyx + vec3(31.31999969482421875)));
                            vec3 _3808 = fract((_3661 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3814 = _3808 + vec3(dot(_3808, _3808.zyx + vec3(31.31999969482421875)));
                            float _3683 = _3667.x;
                            float _3686 = _3667.y;
                            float _3646 = mix(mix(mix(fract((_3702.x + _3702.y) * _3702.z), fract((_3718.x + _3718.y) * _3718.z), _3683), mix(fract((_3734.x + _3734.y) * _3734.z), fract((_3750.x + _3750.y) * _3750.z), _3683), _3686), mix(mix(fract((_3766.x + _3766.y) * _3766.z), fract((_3782.x + _3782.y) * _3782.z), _3683), mix(fract((_3798.x + _3798.y) * _3798.z), fract((_3814.x + _3814.y) * _3814.z), _3683), _3686), _3667.z) * 0.699999988079071044921875;
                            vec3 _3650 = (_3637 + (_3641 * 1.7000000476837158203125)) * vec3(0.111111111938953399658203125);
                            vec3 _3823 = floor(_3650);
                            vec3 _3824 = fract(_3650);
                            vec3 _3829 = (_3824 * _3824) * (vec3(3.0) - (_3824 * 2.0));
                            vec3 _3858 = fract(_3823 * 0.103100001811981201171875);
                            vec3 _3864 = _3858 + vec3(dot(_3858, _3858.zyx + vec3(31.31999969482421875)));
                            vec3 _3874 = fract((_3823 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3880 = _3874 + vec3(dot(_3874, _3874.zyx + vec3(31.31999969482421875)));
                            vec3 _3890 = fract((_3823 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3896 = _3890 + vec3(dot(_3890, _3890.zyx + vec3(31.31999969482421875)));
                            vec3 _3906 = fract((_3823 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3912 = _3906 + vec3(dot(_3906, _3906.zyx + vec3(31.31999969482421875)));
                            vec3 _3922 = fract((_3823 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3928 = _3922 + vec3(dot(_3922, _3922.zyx + vec3(31.31999969482421875)));
                            vec3 _3938 = fract((_3823 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3944 = _3938 + vec3(dot(_3938, _3938.zyx + vec3(31.31999969482421875)));
                            vec3 _3954 = fract((_3823 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3960 = _3954 + vec3(dot(_3954, _3954.zyx + vec3(31.31999969482421875)));
                            vec3 _3970 = fract((_3823 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3976 = _3970 + vec3(dot(_3970, _3970.zyx + vec3(31.31999969482421875)));
                            float _3845 = _3829.x;
                            float _3848 = _3829.y;
                            float _3652 = mix(mix(mix(fract((_3864.x + _3864.y) * _3864.z), fract((_3880.x + _3880.y) * _3880.z), _3845), mix(fract((_3896.x + _3896.y) * _3896.z), fract((_3912.x + _3912.y) * _3912.z), _3845), _3848), mix(mix(fract((_3928.x + _3928.y) * _3928.z), fract((_3944.x + _3944.y) * _3944.z), _3845), mix(fract((_3960.x + _3960.y) * _3960.z), fract((_3976.x + _3976.y) * _3976.z), _3845), _3848), _3829.z) * 0.300000011920928955078125;
                            _3624 = mix(1.0, 0.300000011920928955078125 + (1.39999997615814208984375 * (_3646 + _3652)), p.dust.w);
                        }
                    }
                    _3599 = max((p.dust.x * (1.0 - smoothstep(0.5 * _3606, _3606, _2613))) * _3624, 0.0);
                }
            }
            vec3 _747 = normalize(_2631);
            float _748 = _2728 + _3599;
            vec3 direct;
            if (_748 > 0.0)
            {
                _3983 = false;
                float _3984;
                {
                    int _4004 = int(p.albedo.w + 0.5);
                    if (_4004 <= 0)
                    {
                        _3983 = true;
                        _3984 = 1.0;
                    }
                    else
                    {
                        int _4010 = clamp(_4004 - 1, 0, 3);
                        float _3985;
                        if (p.cascadeSplits[_4010] > 0.0)
                        {
                            _3985 = clamp((_2631.z - (p.cascadeSplits[_4010] * 0.550000011920928955078125)) / max(p.cascadeSplits[_4010] * 0.449999988079071044921875, 0.001000000047497451305389404296875), 0.0, 1.0);
                        }
                        else
                        {
                            _3985 = 1.0;
                        }
                        float _3986;
                        if (_3985 > 0.0)
                        {
                            float _4182;
                            {
                                if (int(p.fieldMisc.x + 0.5) <= 0)
                                {
                                    _4182 = 1.0;
                                }
                                else
                                {
                                    vec3 _4202 = normalize((vec4(p.sun.xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz);
                                    _4210 = false;
                                    float _4211;
                                    {
                                        if (int(p.fieldMisc.x + 0.5) <= 0)
                                        {
                                            _4210 = true;
                                            _4211 = 1.0;
                                        }
                                        else
                                        {
                                            float _4253 = (p.fieldOrigin.data[0].w * float(int(p.fieldMisc.y + 0.5))) * float(1 << (int(p.fieldMisc.x + 0.5) - 1));
                                            int _4212 = 0;
                                            float _4213 = 0.0;
                                            bool _4214;
                                            bool _4215;
                                            float _4217;
                                            float _4300;
                                            bool _4302;
                                            for (;;)
                                            {
                                                if (_4212 < 64)
                                                {
                                                    _4214 = _4213 < _4253;
                                                }
                                                else
                                                {
                                                    _4214 = false;
                                                }
                                                if (!_4214)
                                                {
                                                    break;
                                                }
                                                vec3 _4270 = world + (_4202 * _4213);
                                                _4299 = false;
                                                {
                                                    _4215 = false;
                                                    _4217 = p.fieldOrigin.data[0].w;
                                                    int _4301 = 0;
                                                    for (;;)
                                                    {
                                                        bool _4313_ladder_break = false;
                                                        {
                                                            if (!(_4301 < int(p.fieldMisc.x + 0.5)))
                                                            {
                                                                _4313_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                vec3 _4331 = (_4270 - p.fieldOrigin.data[_4301].xyz) / vec3(p.fieldOrigin.data[_4301].w);
                                                                if (any(lessThan(_4331, vec3(0.5))))
                                                                {
                                                                    _4302 = true;
                                                                }
                                                                else
                                                                {
                                                                    _4302 = any(greaterThan(_4331, vec3(float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5)));
                                                                }
                                                                if (!(_4302))
                                                                {
                                                                    _4215 = true;
                                                                    _4217 = p.fieldOrigin.data[_4301].w;
                                                                    _4299 = true;
                                                                    _4300 = ((textureLod(_5233, vec3(_4331.x / float(int(p.fieldMisc.y + 0.5)), _4331.y / float(int(p.fieldMisc.y + 0.5)), ((float(_4301) * float(int(p.fieldMisc.y + 0.5))) + _4331.z) / float(int(p.fieldMisc.y + 0.5) * int(p.fieldMisc.x + 0.5))), 0.0).x * 2.0) - 1.0) * p.fieldRange[_4301];
                                                                    _4313_ladder_break = true;
                                                                }
                                                            }
                                                        }
                                                        if (_4313_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _4301++;
                                                        continue;
                                                    }
                                                    if (!(_4299))
                                                    {
                                                        _4299 = true;
                                                        _4300 = 1000000.0;
                                                    }
                                                }
                                                if (!_4215)
                                                {
                                                    _4210 = true;
                                                    _4211 = 1.0;
                                                    break;
                                                }
                                                if (_4300 < ((0.5 * _4217) * clamp(_4213 / max(2.0 * _4217, 9.9999999747524270787835121154785e-07), 0.0, 1.0)))
                                                {
                                                    _4210 = true;
                                                    _4211 = 0.0;
                                                    break;
                                                }
                                                _4212++;
                                                _4213 += max(_4300, _4217 * 0.25);
                                                continue;
                                            }
                                            if (!(_4210))
                                            {
                                                _4210 = true;
                                                _4211 = 1.0;
                                            }
                                        }
                                    }
                                    _4182 = _4211;
                                }
                            }
                            _3986 = _4182;
                        }
                        else
                        {
                            _3986 = 1.0;
                        }
                        if (_3985 >= 1.0)
                        {
                            _3983 = true;
                            _3984 = _3986;
                        }
                        else
                        {
                            int _3987 = 0;
                            bool _3988;
                            float _3996;
                            for (;;)
                            {
                                bool _4037_ladder_break = false;
                                {
                                    if (!(_3987 < 4))
                                    {
                                        _4037_ladder_break = true;
                                    }
                                    else
                                    {
                                        if (_3987 >= _4004)
                                        {
                                            _3988 = true;
                                        }
                                        else
                                        {
                                            _3988 = _2631.z > p.cascadeSplits[_3987];
                                        }
                                        if (!(_3988))
                                        {
                                            vec4 _4062 = vec4(world, 1.0) * spvWorkaroundRowMajor(p.cascade.data[_3987]);
                                            vec3 _4066 = _4062.xyz / vec3(_4062.w);
                                            if (!(any(greaterThan(abs(_4066.xy), vec2(1.0)))))
                                            {
                                                float _4086 = ((_4066.z * 0.5) + 0.5) - p.sunColour.w;
                                                uvec3 _4088 = uvec3(textureSize(_5236, 0));
                                                vec2 _4096 = vec2(float(_4088.x), float(_4088.y));
                                                vec2 _4099 = (vec2((_4066.x * 0.5) + 0.5, 0.5 - (_4066.y * 0.5)) * _4096) - vec2(0.5);
                                                ivec2 _4101 = ivec2(floor(_4099));
                                                vec2 _4102 = fract(_4099);
                                                int _3993 = 0;
                                                float _3992 = 0.0;
                                                for (;;)
                                                {
                                                    if (!(_3993 < 2))
                                                    {
                                                        break;
                                                    }
                                                    int _3995 = 0;
                                                    float _3994 = _3992;
                                                    for (;;)
                                                    {
                                                        if (!(_3995 < 2))
                                                        {
                                                            break;
                                                        }
                                                        if (_4086 <= texelFetch(_5236, ivec4(clamp(_4101 + ivec2(_3995, _3993), ivec2(0), ivec2(_4096) - ivec2(1)), _3987, 0).xyz, 0).x)
                                                        {
                                                            _3996 = 1.0;
                                                        }
                                                        else
                                                        {
                                                            _3996 = 0.0;
                                                        }
                                                        float _4138 = _4102.x;
                                                        int _4140 = _3995;
                                                        float _4145 = _4102.y;
                                                        _3995++;
                                                        _3994 += ((_3996 * mix(1.0 - _4138, _4138, float(_4140))) * mix(1.0 - _4145, _4145, float(_3993)));
                                                        continue;
                                                    }
                                                    _3993++;
                                                    _3992 = _3994;
                                                    continue;
                                                }
                                                _3983 = true;
                                                _3984 = mix(_3992, _3986, _3985);
                                                _4037_ladder_break = true;
                                            }
                                        }
                                    }
                                }
                                if (_4037_ladder_break)
                                {
                                    break;
                                }
                                _3987++;
                                continue;
                            }
                            if (!(_3983))
                            {
                                _3983 = true;
                                _3984 = _3986;
                            }
                        }
                    }
                }
                float _1349 = dot(_747, p.sun.xyz);
                float _4452 = p.medium.w * p.medium.w;
                float _4464 = p.phase.x * p.phase.x;
                int rankedLamp[4] = int[](-1, -1, -1, -1);
                vec3 rankedLight[4] = vec3[](vec3(0.0), vec3(0.0), vec3(0.0), vec3(0.0));
                float rankedLuminance[4] = float[](0.0, 0.0, 0.0, 0.0);
                int _1404 = min(int(round(p.camera.w)), 160);
                int i = 0;
                direct = ((p.sunColour.xyz * p.march.z) * mix(mix((1.0 - _4452) / (12.56637096405029296875 * pow(max((1.0 + _4452) - ((2.0 * p.medium.w) * _1349), 9.9999997473787516355514526367188e-05), 1.5)), (1.0 - _4464) / (12.56637096405029296875 * pow(max((1.0 + _4464) - ((2.0 * p.phase.x) * _1349), 9.9999997473787516355514526367188e-05), 1.5)), p.phase.y), 0.079577468335628509521484375, p.march.y)) * _3984;
                int r;
                bool _25;
                bool _26;
                float attenuation;
                bool _4475;
                bool _4476;
                float _4611;
                bool _4612;
                vec4 _4613;
                vec3 _4614;
                int _4615;
                int _4616;
                int _4617;
                bool _4618;
                bool _4619;
                vec4 _4620;
                vec3 _4621;
                vec2 _4622;
                float _4627;
                for (;;)
                {
                    bool _41_ladder_break = false;
                    {
                        if (!(i < _1404))
                        {
                            _41_ladder_break = true;
                        }
                        else
                        {
                            vec3 toLight = p.lampPosition.data[i].xyz - _2631;
                            float _1420 = dot(toLight, toLight);
                            if (p.lampPosition.data[i].w <= 0.0)
                            {
                                _25 = true;
                            }
                            else
                            {
                                _25 = _1420 >= (p.lampPosition.data[i].w * p.lampPosition.data[i].w);
                            }
                            if (!(_25))
                            {
                                {
                                    if (p.shelter1.w < 0.5)
                                    {
                                        _4475 = false;
                                    }
                                    else
                                    {
                                        vec3 _4489 = ((vec4(p.lampPosition.data[i].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz - vec3(0.0, 0.0, 1.0)) + p.cameraWorld.xyz;
                                        ivec2 _4499 = ivec2(floor((_4489.xy - p.shelter0.xy) * p.shelter0.z));
                                        int _4500 = _4499.x;
                                        if (_4500 < 0)
                                        {
                                            _4476 = true;
                                        }
                                        else
                                        {
                                            _4476 = _4499.y < 0;
                                        }
                                        if (_4476)
                                        {
                                            _4476 = true;
                                        }
                                        else
                                        {
                                            _4476 = _4500 >= int(p.shelter2.x);
                                        }
                                        if (_4476)
                                        {
                                            _4476 = true;
                                        }
                                        else
                                        {
                                            _4476 = _4499.y >= int(p.shelter2.y);
                                        }
                                        if (_4476)
                                        {
                                            _4475 = false;
                                        }
                                        else
                                        {
                                            vec4 _4532 = texelFetch(_5231, ivec3(_4499, 0).xy, 0);
                                            float _4543 = floor((_4532.z * 255.0) + 0.5) + (floor((_4532.y * 255.0) + 0.5) * 256.0);
                                            if (_4543 < 0.5)
                                            {
                                                _4475 = false;
                                            }
                                            else
                                            {
                                                float _4553 = p.shelter0.w + ((_4543 - 1.0) * p.shelter1.x);
                                                float _4554 = _4489.z;
                                                if (_4553 > (_4554 + p.shelter1.y))
                                                {
                                                    _4476 = _4553 < (_4554 + p.shelter1.z);
                                                }
                                                else
                                                {
                                                    _4476 = false;
                                                }
                                                _4475 = _4476;
                                            }
                                        }
                                    }
                                }
                                if (_4475)
                                {
                                    _26 = !_2633;
                                }
                                else
                                {
                                    _26 = false;
                                }
                                if (!(_26))
                                {
                                    float ratio = _1420 / (p.lampPosition.data[i].w * p.lampPosition.data[i].w);
                                    float _1453 = clamp(1.0 - (ratio * ratio), 0.0, 1.0);
                                    float attenuation_1 = (_1453 * _1453) / (_1420 + 1.0);
                                    vec3 direction = toLight / vec3(sqrt(max(_1420, 9.9999999392252902907785028219223e-09)));
                                    float _1469 = dot(p.lampDirection.data[i].xyz, p.lampDirection.data[i].xyz);
                                    if (_1469 > 0.25)
                                    {
                                        float _1472 = sqrt(_1469);
                                        float _1477 = max(dot(p.lampDirection.data[i].xyz / vec3(_1472), -direction), 0.0);
                                        float outer = _1472 - 1.0;
                                        if (_1472 >= 1.5)
                                        {
                                            attenuation = smoothstep(outer, mix(outer, 1.0, 0.4000000059604644775390625), _1477);
                                        }
                                        else
                                        {
                                            attenuation = _1477;
                                        }
                                        attenuation = attenuation_1 * attenuation;
                                    }
                                    else
                                    {
                                        attenuation = attenuation_1;
                                    }
                                    float _1505 = dot(_747, direction);
                                    float _4588 = p.medium.w * p.medium.w;
                                    float _4600 = p.phase.x * p.phase.x;
                                    vec3 lampLight = ((p.lampColour.data[i].xyz * p.lampColour.data[i].w) * attenuation) * mix(mix((1.0 - _4588) / (12.56637096405029296875 * pow(max((1.0 + _4588) - ((2.0 * p.medium.w) * _1505), 9.9999997473787516355514526367188e-05), 1.5)), (1.0 - _4600) / (12.56637096405029296875 * pow(max((1.0 + _4600) - ((2.0 * p.phase.x) * _1505), 9.9999997473787516355514526367188e-05), 1.5)), p.phase.y), 0.079577468335628509521484375, p.march.y);
                                    {
                                        if (i < 0)
                                        {
                                            _4612 = true;
                                        }
                                        else
                                        {
                                            _4612 = i >= 160;
                                        }
                                        if (_4612)
                                        {
                                            _4611 = -1.0;
                                        }
                                        else
                                        {
                                            int _4640 = i >> 2;
                                            int _4643 = i & 3;
                                            if (uFogLampMapParams.mapSlot.data[_4640][_4643] < 0)
                                            {
                                                _4611 = -1.0;
                                            }
                                            else
                                            {
                                                int _4649 = uFogLampMapParams.mapSlot.data[_4640][_4643] & 255;
                                                if ((uFogLampMapParams.mapSlot.data[_4640][_4643] & 256) != 0)
                                                {
                                                    _4612 = false;
                                                    _4613 = vec4(0.0, 0.0, 0.0, 1.0);
                                                    _4614 = vec3(0.0);
                                                    _4615 = 0;
                                                    _4616 = _4649;
                                                    for (;;)
                                                    {
                                                        if (_4615 < 6)
                                                        {
                                                            _4618 = !_4612;
                                                        }
                                                        else
                                                        {
                                                            _4618 = false;
                                                        }
                                                        if (!_4618)
                                                        {
                                                            break;
                                                        }
                                                        int _4690 = _4616 + _4615;
                                                        vec4 _4695 = vec4(world, 1.0) * spvWorkaroundRowMajor(uFogLampMapParams.mapMatrix.data[_4690]);
                                                        float _4696 = _4695.w;
                                                        if (_4696 > 9.9999997473787516355514526367188e-05)
                                                        {
                                                            vec3 _4701 = _4695.xyz / vec3(_4696);
                                                            if (all(lessThanEqual(abs(_4701.xy), vec2(1.0))))
                                                            {
                                                                _4619 = true;
                                                                _4620 = _4695;
                                                                _4621 = _4701;
                                                                _4617 = _4690;
                                                            }
                                                            else
                                                            {
                                                                _4619 = _4612;
                                                                _4620 = _4613;
                                                                _4621 = _4614;
                                                                _4617 = _4616;
                                                            }
                                                            _4612 = _4619;
                                                            _4613 = _4620;
                                                            _4614 = _4621;
                                                            _4616 = _4617;
                                                        }
                                                        _4615++;
                                                        continue;
                                                    }
                                                    if (!_4612)
                                                    {
                                                        _4611 = -1.0;
                                                    }
                                                    else
                                                    {
                                                        int _4731 = _4616 >> 1;
                                                        if ((_4616 & 1) != 0)
                                                        {
                                                            _4622 = uFogLampMapParams.mapDepth.data[_4731].zw;
                                                        }
                                                        else
                                                        {
                                                            _4622 = uFogLampMapParams.mapDepth.data[_4731].xy;
                                                        }
                                                        float _4748 = _4622.y / ((-1.0) - _4622.x);
                                                        if (_4613.w <= _4748)
                                                        {
                                                            _4611 = 1.0;
                                                        }
                                                        else
                                                        {
                                                            float _4763 = ((_4622.x + (_4622.y / max(max(_4613.w - (0.0500000007450580596923828125 + (0.00999999977648258209228515625 * _4613.w)), _4748 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5;
                                                            uvec3 _4765 = uvec3(textureSize(_5239, 0));
                                                            uint _4766 = _4765.x;
                                                            uint _4767 = _4765.y;
                                                            ivec2 _4787 = ivec2(floor((vec2((_4614.x * 0.5) + 0.5, 0.5 - (_4614.y * 0.5)) * vec2(float(_4766), float(_4767))) - vec2(0.5)));
                                                            ivec2 _4794 = ivec2(int(_4766) - 1, int(_4767) - 1);
                                                            _4615 = 0;
                                                            float _4626 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_4615 < 2))
                                                                {
                                                                    break;
                                                                }
                                                                _4617 = 0;
                                                                for (;;)
                                                                {
                                                                    if (!(_4617 < 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    if (texelFetch(_5239, ivec4(clamp(_4787 + ivec2(_4617, _4615), ivec2(0), _4794), _4616, 0).xyz, 0).x >= _4763)
                                                                    {
                                                                        _4627 = 0.25;
                                                                    }
                                                                    else
                                                                    {
                                                                        _4627 = 0.0;
                                                                    }
                                                                    _4617++;
                                                                    _4626 += _4627;
                                                                    continue;
                                                                }
                                                                _4615++;
                                                                continue;
                                                            }
                                                            _4611 = _4626;
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    vec4 _4658 = vec4(world, 1.0) * spvWorkaroundRowMajor(uFogLampMapParams.mapMatrix.data[_4649]);
                                                    float _4659 = _4658.w;
                                                    if (_4659 <= 9.9999997473787516355514526367188e-05)
                                                    {
                                                        _4611 = -1.0;
                                                    }
                                                    else
                                                    {
                                                        vec3 _4665 = _4658.xyz / vec3(_4659);
                                                        if (any(greaterThan(abs(_4665.xy), vec2(1.0))))
                                                        {
                                                            _4611 = -1.0;
                                                        }
                                                        else
                                                        {
                                                            _4613 = _4658;
                                                            _4614 = _4665;
                                                            _4616 = _4649;
                                                            int _4731 = _4616 >> 1;
                                                            if ((_4616 & 1) != 0)
                                                            {
                                                                _4622 = uFogLampMapParams.mapDepth.data[_4731].zw;
                                                            }
                                                            else
                                                            {
                                                                _4622 = uFogLampMapParams.mapDepth.data[_4731].xy;
                                                            }
                                                            float _4748 = _4622.y / ((-1.0) - _4622.x);
                                                            if (_4613.w <= _4748)
                                                            {
                                                                _4611 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                float _4763 = ((_4622.x + (_4622.y / max(max(_4613.w - (0.0500000007450580596923828125 + (0.00999999977648258209228515625 * _4613.w)), _4748 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5;
                                                                uvec3 _4765 = uvec3(textureSize(_5239, 0));
                                                                uint _4766 = _4765.x;
                                                                uint _4767 = _4765.y;
                                                                ivec2 _4787 = ivec2(floor((vec2((_4614.x * 0.5) + 0.5, 0.5 - (_4614.y * 0.5)) * vec2(float(_4766), float(_4767))) - vec2(0.5)));
                                                                ivec2 _4794 = ivec2(int(_4766) - 1, int(_4767) - 1);
                                                                _4615 = 0;
                                                                float _4626 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_4615 < 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    _4617 = 0;
                                                                    for (;;)
                                                                    {
                                                                        if (!(_4617 < 2))
                                                                        {
                                                                            break;
                                                                        }
                                                                        if (texelFetch(_5239, ivec4(clamp(_4787 + ivec2(_4617, _4615), ivec2(0), _4794), _4616, 0).xyz, 0).x >= _4763)
                                                                        {
                                                                            _4627 = 0.25;
                                                                        }
                                                                        else
                                                                        {
                                                                            _4627 = 0.0;
                                                                        }
                                                                        _4617++;
                                                                        _4626 += _4627;
                                                                        continue;
                                                                    }
                                                                    _4615++;
                                                                    continue;
                                                                }
                                                                _4611 = _4626;
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (_4611 >= 0.0)
                                    {
                                        direct += (lampLight * _4611);
                                    }
                                    else
                                    {
                                        float _1868 = dot(lampLight, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
                                        r = 2;
                                        int r_1 = 1;
                                        for (;;)
                                        {
                                            if (!(r_1 >= 0))
                                            {
                                                break;
                                            }
                                            if (_1868 > rankedLuminance[r_1])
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
                                                int _1904 = r_2 - 1;
                                                rankedLamp[r_2] = rankedLamp[_1904];
                                                rankedLight[r_2] = rankedLight[_1904];
                                                rankedLuminance[r_2] = rankedLuminance[_1904];
                                                r_2 = _1904;
                                                continue;
                                            }
                                            rankedLamp[r] = i;
                                            rankedLight[r] = lampLight;
                                            rankedLuminance[r] = _1868;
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
                float _4845;
                bool _4848;
                bool _4849;
                float _4851;
                float _4924;
                bool _4926;
                for (;;)
                {
                    if (!(r < 2))
                    {
                        break;
                    }
                    if (rankedLamp[r] >= 0)
                    {
                        _4844 = false;
                        {
                            if (int(p.fieldMisc.x + 0.5) <= 0)
                            {
                                _4844 = true;
                                _4845 = 1.0;
                            }
                            else
                            {
                                vec3 _4872 = (vec4(p.lampPosition.data[rankedLamp[r]].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz - world;
                                float _4873 = length(_4872);
                                float _4875 = _4873 - max(clamp(p.lampDirection.data[rankedLamp[r]].w * 0.5, 0.0500000007450580596923828125, 0.20000000298023223876953125), p.fieldOrigin.data[0].w);
                                if (_4875 <= 0.0)
                                {
                                    _4844 = true;
                                    _4845 = 1.0;
                                }
                                else
                                {
                                    vec3 _4880 = _4872 / vec3(_4873);
                                    int _4846 = 0;
                                    float _4847 = 0.0;
                                    for (;;)
                                    {
                                        if (_4846 < 48)
                                        {
                                            _4848 = _4847 < _4875;
                                        }
                                        else
                                        {
                                            _4848 = false;
                                        }
                                        if (!_4848)
                                        {
                                            break;
                                        }
                                        vec3 _4897 = world + (_4880 * _4847);
                                        _4923 = false;
                                        {
                                            _4849 = false;
                                            _4851 = p.fieldOrigin.data[0].w;
                                            int _4925 = 0;
                                            for (;;)
                                            {
                                                bool _4937_ladder_break = false;
                                                {
                                                    if (!(_4925 < int(p.fieldMisc.x + 0.5)))
                                                    {
                                                        _4937_ladder_break = true;
                                                    }
                                                    else
                                                    {
                                                        vec3 _4955 = (_4897 - p.fieldOrigin.data[_4925].xyz) / vec3(p.fieldOrigin.data[_4925].w);
                                                        if (any(lessThan(_4955, vec3(0.5))))
                                                        {
                                                            _4926 = true;
                                                        }
                                                        else
                                                        {
                                                            _4926 = any(greaterThan(_4955, vec3(float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5)));
                                                        }
                                                        if (!(_4926))
                                                        {
                                                            _4849 = true;
                                                            _4851 = p.fieldOrigin.data[_4925].w;
                                                            _4923 = true;
                                                            _4924 = ((textureLod(_5233, vec3(_4955.x / float(int(p.fieldMisc.y + 0.5)), _4955.y / float(int(p.fieldMisc.y + 0.5)), ((float(_4925) * float(int(p.fieldMisc.y + 0.5))) + _4955.z) / float(int(p.fieldMisc.y + 0.5) * int(p.fieldMisc.x + 0.5))), 0.0).x * 2.0) - 1.0) * p.fieldRange[_4925];
                                                            _4937_ladder_break = true;
                                                        }
                                                    }
                                                }
                                                if (_4937_ladder_break)
                                                {
                                                    break;
                                                }
                                                _4925++;
                                                continue;
                                            }
                                            if (!(_4923))
                                            {
                                                _4923 = true;
                                                _4924 = 1000000.0;
                                            }
                                        }
                                        if (!_4849)
                                        {
                                            _4844 = true;
                                            _4845 = 1.0;
                                            break;
                                        }
                                        if (_4924 < ((0.5 * _4851) * clamp(_4847 / max(2.0 * _4851, 9.9999999747524270787835121154785e-07), 0.0, 1.0)))
                                        {
                                            _4844 = true;
                                            _4845 = 0.0;
                                            break;
                                        }
                                        _4846++;
                                        _4847 += max(_4924, _4851 * 0.25);
                                        continue;
                                    }
                                    if (!(_4844))
                                    {
                                        _4844 = true;
                                        _4845 = 1.0;
                                    }
                                }
                            }
                        }
                        sky = direct - (rankedLight[r] * (1.0 - _4845));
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
                    vec3 _2263 = (-(vec4(_747, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz) * p.medium.w;
                    vec4 _5059 = vec4(_2263, 1.0);
                    vec4 _5075 = _5059.xyzz * _5059.yzzx;
                    float _5093 = _2263.x;
                    float _5095 = _2263.y;
                    sky = max(vec3(0.0), (vec3(dot(texelFetch(_5242, ivec2(0), 0), _5059), dot(texelFetch(_5242, ivec2(1, 0), 0), _5059), dot(texelFetch(_5242, ivec2(2, 0), 0), _5059)) + vec3(dot(texelFetch(_5242, ivec2(3, 0), 0), _5075), dot(texelFetch(_5242, ivec2(4, 0), 0), _5075), dot(texelFetch(_5242, ivec2(5, 0), 0), _5075))) + (texelFetch(_5242, ivec2(6, 0), 0).xyz * ((_5093 * _5093) - (_5095 * _5095))));
                }
                else
                {
                    sky = p.ambient.xyz;
                }
                direct = ((max(direct, vec3(0.0)) * _748) + ((sky * p.march.w) * _2728)) * p.albedo.xyz;
            }
            else
            {
                direct = vec3(0.0);
            }
            vec4 result_1 = vec4(direct, _748);
            vec4 result;
            if (p.jitter.w > 0.5)
            {
                float _5114 = (exp2((_206 + 0.5) / p.zParams.z) - p.zParams.y) / p.zParams.x;
                vec2 _5119 = (((_199 + vec2(0.5)) / p.grid.xy) * 2.0) - vec2(1.0);
                vec3 historyUvw;
                bool _5134;
                {
                    historyUvw = vec3(0.0);
                    vec4 _5146 = vec4((vec4(vec3((_5119.x * _5114) / p.unproject.x, ((-_5119.y) * _5114) / p.unproject.y, _5114), 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz + p.camera.xyz, 0.0) * spvWorkaroundRowMajor(p.prevWorldToView);
                    float _5148 = _5146.z;
                    if (_5148 <= p.prevUnproject.z)
                    {
                        _5134 = false;
                    }
                    else
                    {
                        vec3 _5175 = vec3((vec2((_5146.x * p.prevUnproject.x) / _5148, ((-_5146.y) * p.prevUnproject.y) / _5148) * 0.5) + vec2(0.5), (p.zParams.z * log2(max((p.zParams.x * _5148) + p.zParams.y, 9.9999999747524270787835121154785e-07))) * p.zParams.w);
                        historyUvw = _5175;
                        bool _5135;
                        if (all(greaterThanEqual(_5175, vec3(0.0))))
                        {
                            _5135 = all(lessThanEqual(historyUvw, vec3(1.0)));
                        }
                        else
                        {
                            _5135 = false;
                        }
                        _5134 = _5135;
                    }
                }
                if (_5134)
                {
                    result = mix(result_1, textureLod(_5244, historyUvw, 0.0), vec4(p.grid.w));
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

