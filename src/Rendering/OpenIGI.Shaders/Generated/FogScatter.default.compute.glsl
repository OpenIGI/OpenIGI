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
layout(binding = 3) uniform sampler2D _5223;
layout(binding = 4) uniform sampler3D _5225;
layout(binding = 0) uniform sampler2DArray _5228;
layout(binding = 5) uniform sampler2DArray _5231;
layout(binding = 1) uniform sampler2D _5234;
layout(binding = 2) uniform sampler3D _5236;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    bool _4915 = false;
    bool _4836 = false;
    bool _4291 = false;
    bool _4202 = false;
    bool _3975 = false;
    {
        ivec3 _121 = ivec3(gl_GlobalInvocationID);
        if (!(any(greaterThanEqual(_121, ivec3(p.grid.xyz + vec3(0.5))))))
        {
            vec3 _2547 = fract((vec3(_121) + vec3(0.37000000476837158203125)) * 0.103100001811981201171875);
            vec3 _2553 = _2547 + vec3(dot(_2547, _2547.zyx + vec3(31.31999969482421875)));
            vec3 _2563 = fract((vec3(_121.yzx) + vec3(11.1000003814697265625)) * 0.103100001811981201171875);
            vec3 _2569 = _2563 + vec3(dot(_2563, _2563.zyx + vec3(31.31999969482421875)));
            vec3 _2579 = fract((vec3(_121.zxy) + vec3(23.700000762939453125)) * 0.103100001811981201171875);
            vec3 _2585 = _2579 + vec3(dot(_2579, _2579.zyx + vec3(31.31999969482421875)));
            vec3 _195 = fract(p.jitter.xyz + vec3(fract((_2553.x + _2553.y) * _2553.z), fract((_2569.x + _2569.y) * _2569.z), fract((_2585.x + _2585.y) * _2585.z)));
            vec2 _199 = vec2(_121.xy);
            float _206 = float(_121.z);
            float _2604 = (exp2((_206 + _195.z) / p.zParams.z) - p.zParams.y) / p.zParams.x;
            vec2 _2609 = (((_199 + _195.xy) / p.grid.xy) * 2.0) - vec2(1.0);
            vec3 _2622 = vec3((_2609.x * _2604) / p.unproject.x, ((-_2609.y) * _2604) / p.unproject.y, _2604);
            vec4 _259 = vec4(_2622, 0.0) * spvWorkaroundRowMajor(p.viewToWorld);
            vec3 world = _259.xyz;
            bool _2624;
            {
                if (p.shelter1.w < 0.5)
                {
                    _2624 = false;
                }
                else
                {
                    vec3 _2638 = world + p.cameraWorld.xyz;
                    ivec2 _2648 = ivec2(floor((_2638.xy - p.shelter0.xy) * p.shelter0.z));
                    int _2649 = _2648.x;
                    bool _2625;
                    if (_2649 < 0)
                    {
                        _2625 = true;
                    }
                    else
                    {
                        _2625 = _2648.y < 0;
                    }
                    if (_2625)
                    {
                        _2625 = true;
                    }
                    else
                    {
                        _2625 = _2649 >= int(p.shelter2.x);
                    }
                    if (_2625)
                    {
                        _2625 = true;
                    }
                    else
                    {
                        _2625 = _2648.y >= int(p.shelter2.y);
                    }
                    if (_2625)
                    {
                        _2624 = false;
                    }
                    else
                    {
                        vec4 _2681 = texelFetch(_5223, ivec3(_2648, 0).xy, 0);
                        float _2692 = floor((_2681.z * 255.0) + 0.5) + (floor((_2681.y * 255.0) + 0.5) * 256.0);
                        if (_2692 < 0.5)
                        {
                            _2624 = false;
                        }
                        else
                        {
                            float _2702 = p.shelter0.w + ((_2692 - 1.0) * p.shelter1.x);
                            float _2703 = _2638.z;
                            if (_2702 > (_2703 + p.shelter1.y))
                            {
                                _2625 = _2702 < (_2703 + p.shelter1.z);
                            }
                            else
                            {
                                _2625 = false;
                            }
                            _2624 = _2625;
                        }
                    }
                }
            }
            float _2719;
            {
                if (_2624)
                {
                    _2719 = 0.0;
                }
                else
                {
                    float _2752 = 1.0;
                    int _2753 = 0;
                    float _2754;
                    for (;;)
                    {
                        bool _2759_ladder_break = false;
                        {
                            if (!(_2753 < 8))
                            {
                                _2759_ladder_break = true;
                            }
                            else
                            {
                                if (p.volumeExtent.data[_2753].x <= 0.0)
                                {
                                    _2754 = _2752;
                                }
                                else
                                {
                                    vec3 _2782 = abs(world - p.volumeCentre.data[_2753].xyz);
                                    if (p.volumeCentre.data[_2753].w > 0.5)
                                    {
                                        _2754 = length(_2782) / max(p.volumeExtent.data[_2753].x, 0.001000000047497451305389404296875);
                                    }
                                    else
                                    {
                                        _2754 = max(_2782.x / max(p.volumeExtent.data[_2753].x, 0.001000000047497451305389404296875), max(_2782.y / max(p.volumeExtent.data[_2753].y, 0.001000000047497451305389404296875), _2782.z / max(p.volumeExtent.data[_2753].z, 0.001000000047497451305389404296875)));
                                    }
                                    _2754 = mix(_2752, p.volumeExtent.data[_2753].w, 1.0 - smoothstep(0.699999988079071044921875, 1.0, _2754));
                                }
                            }
                        }
                        if (_2759_ladder_break)
                        {
                            break;
                        }
                        _2752 = _2754;
                        _2753++;
                        continue;
                    }
                    float _2827;
                    {
                        if (p.dust.w <= 0.0)
                        {
                            _2827 = 1.0;
                        }
                        else
                        {
                            vec3 _2844 = world + (fract(p.cameraWorld.xyz * vec3(0.000244140625)) * 4096.0);
                            vec3 _2848 = vec3(0.60000002384185791015625, 0.25, 0.039999999105930328369140625) * p.phase.z;
                            vec3 _2851 = (_2844 + _2848) * vec3(0.0416666679084300994873046875);
                            vec3 _2868 = floor(_2851);
                            vec3 _2869 = fract(_2851);
                            vec3 _2874 = (_2869 * _2869) * (vec3(3.0) - (_2869 * 2.0));
                            vec3 _2903 = fract(_2868 * 0.103100001811981201171875);
                            vec3 _2909 = _2903 + vec3(dot(_2903, _2903.zyx + vec3(31.31999969482421875)));
                            vec3 _2919 = fract((_2868 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _2925 = _2919 + vec3(dot(_2919, _2919.zyx + vec3(31.31999969482421875)));
                            vec3 _2935 = fract((_2868 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _2941 = _2935 + vec3(dot(_2935, _2935.zyx + vec3(31.31999969482421875)));
                            vec3 _2951 = fract((_2868 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _2957 = _2951 + vec3(dot(_2951, _2951.zyx + vec3(31.31999969482421875)));
                            vec3 _2967 = fract((_2868 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _2973 = _2967 + vec3(dot(_2967, _2967.zyx + vec3(31.31999969482421875)));
                            vec3 _2983 = fract((_2868 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _2989 = _2983 + vec3(dot(_2983, _2983.zyx + vec3(31.31999969482421875)));
                            vec3 _2999 = fract((_2868 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3005 = _2999 + vec3(dot(_2999, _2999.zyx + vec3(31.31999969482421875)));
                            vec3 _3015 = fract((_2868 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3021 = _3015 + vec3(dot(_3015, _3015.zyx + vec3(31.31999969482421875)));
                            float _2890 = _2874.x;
                            float _2893 = _2874.y;
                            float _2853 = mix(mix(mix(fract((_2909.x + _2909.y) * _2909.z), fract((_2925.x + _2925.y) * _2925.z), _2890), mix(fract((_2941.x + _2941.y) * _2941.z), fract((_2957.x + _2957.y) * _2957.z), _2890), _2893), mix(mix(fract((_2973.x + _2973.y) * _2973.z), fract((_2989.x + _2989.y) * _2989.z), _2890), mix(fract((_3005.x + _3005.y) * _3005.z), fract((_3021.x + _3021.y) * _3021.z), _2890), _2893), _2874.z) * 0.699999988079071044921875;
                            vec3 _2857 = (_2844 + (_2848 * 1.7000000476837158203125)) * vec3(0.111111111938953399658203125);
                            vec3 _3030 = floor(_2857);
                            vec3 _3031 = fract(_2857);
                            vec3 _3036 = (_3031 * _3031) * (vec3(3.0) - (_3031 * 2.0));
                            vec3 _3065 = fract(_3030 * 0.103100001811981201171875);
                            vec3 _3071 = _3065 + vec3(dot(_3065, _3065.zyx + vec3(31.31999969482421875)));
                            vec3 _3081 = fract((_3030 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3087 = _3081 + vec3(dot(_3081, _3081.zyx + vec3(31.31999969482421875)));
                            vec3 _3097 = fract((_3030 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3103 = _3097 + vec3(dot(_3097, _3097.zyx + vec3(31.31999969482421875)));
                            vec3 _3113 = fract((_3030 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3119 = _3113 + vec3(dot(_3113, _3113.zyx + vec3(31.31999969482421875)));
                            vec3 _3129 = fract((_3030 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3135 = _3129 + vec3(dot(_3129, _3129.zyx + vec3(31.31999969482421875)));
                            vec3 _3145 = fract((_3030 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3151 = _3145 + vec3(dot(_3145, _3145.zyx + vec3(31.31999969482421875)));
                            vec3 _3161 = fract((_3030 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3167 = _3161 + vec3(dot(_3161, _3161.zyx + vec3(31.31999969482421875)));
                            vec3 _3177 = fract((_3030 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3183 = _3177 + vec3(dot(_3177, _3177.zyx + vec3(31.31999969482421875)));
                            float _3052 = _3036.x;
                            float _3055 = _3036.y;
                            float _2859 = mix(mix(mix(fract((_3071.x + _3071.y) * _3071.z), fract((_3087.x + _3087.y) * _3087.z), _3052), mix(fract((_3103.x + _3103.y) * _3103.z), fract((_3119.x + _3119.y) * _3119.z), _3052), _3055), mix(mix(fract((_3135.x + _3135.y) * _3135.z), fract((_3151.x + _3151.y) * _3151.z), _3052), mix(fract((_3167.x + _3167.y) * _3167.z), fract((_3183.x + _3183.y) * _3183.z), _3052), _3055), _3036.z) * 0.300000011920928955078125;
                            _2827 = mix(1.0, 0.300000011920928955078125 + (1.39999997615814208984375 * (_2853 + _2859)), p.dust.w);
                        }
                    }
                    float _3191;
                    {
                        if (p.gale.w <= 0.0)
                        {
                            _3191 = 1.0;
                        }
                        else
                        {
                            vec3 _3208 = world + (fract(p.cameraWorld.xyz * vec3(0.000244140625)) * 4096.0);
                            float _3213 = max(length(p.gale.xy), 0.5);
                            vec2 _3215 = p.gale.xy / vec2(_3213);
                            float _3223 = _3213 * p.phase.z;
                            vec2 _3224 = _3208.xy;
                            vec3 _3231 = vec3((dot(_3224, _3215) - _3223) * 0.3333333432674407958984375, dot(_3224, vec2(-_3215.y, _3215.x)), _3208.z * 1.5);
                            vec3 _3233 = _3231 * vec3(0.071428574621677398681640625);
                            vec3 _3264 = floor(_3233);
                            vec3 _3265 = fract(_3233);
                            vec3 _3270 = (_3265 * _3265) * (vec3(3.0) - (_3265 * 2.0));
                            vec3 _3299 = fract(_3264 * 0.103100001811981201171875);
                            vec3 _3305 = _3299 + vec3(dot(_3299, _3299.zyx + vec3(31.31999969482421875)));
                            vec3 _3315 = fract((_3264 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3321 = _3315 + vec3(dot(_3315, _3315.zyx + vec3(31.31999969482421875)));
                            vec3 _3331 = fract((_3264 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3337 = _3331 + vec3(dot(_3331, _3331.zyx + vec3(31.31999969482421875)));
                            vec3 _3347 = fract((_3264 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3353 = _3347 + vec3(dot(_3347, _3347.zyx + vec3(31.31999969482421875)));
                            vec3 _3363 = fract((_3264 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3369 = _3363 + vec3(dot(_3363, _3363.zyx + vec3(31.31999969482421875)));
                            vec3 _3379 = fract((_3264 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3385 = _3379 + vec3(dot(_3379, _3379.zyx + vec3(31.31999969482421875)));
                            vec3 _3395 = fract((_3264 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3401 = _3395 + vec3(dot(_3395, _3395.zyx + vec3(31.31999969482421875)));
                            vec3 _3411 = fract((_3264 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3417 = _3411 + vec3(dot(_3411, _3411.zyx + vec3(31.31999969482421875)));
                            float _3286 = _3270.x;
                            float _3289 = _3270.y;
                            float _3235 = mix(mix(mix(fract((_3305.x + _3305.y) * _3305.z), fract((_3321.x + _3321.y) * _3321.z), _3286), mix(fract((_3337.x + _3337.y) * _3337.z), fract((_3353.x + _3353.y) * _3353.z), _3286), _3289), mix(mix(fract((_3369.x + _3369.y) * _3369.z), fract((_3385.x + _3385.y) * _3385.z), _3286), mix(fract((_3401.x + _3401.y) * _3401.z), fract((_3417.x + _3417.y) * _3417.z), _3286), _3289), _3270.z) * 0.64999997615814208984375;
                            vec3 _3240 = (_3231 + vec3(_3223 * 0.4000000059604644775390625, 17.0, 3.0)) * vec3(0.20000000298023223876953125);
                            vec3 _3426 = floor(_3240);
                            vec3 _3427 = fract(_3240);
                            vec3 _3432 = (_3427 * _3427) * (vec3(3.0) - (_3427 * 2.0));
                            vec3 _3461 = fract(_3426 * 0.103100001811981201171875);
                            vec3 _3467 = _3461 + vec3(dot(_3461, _3461.zyx + vec3(31.31999969482421875)));
                            vec3 _3477 = fract((_3426 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3483 = _3477 + vec3(dot(_3477, _3477.zyx + vec3(31.31999969482421875)));
                            vec3 _3493 = fract((_3426 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3499 = _3493 + vec3(dot(_3493, _3493.zyx + vec3(31.31999969482421875)));
                            vec3 _3509 = fract((_3426 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3515 = _3509 + vec3(dot(_3509, _3509.zyx + vec3(31.31999969482421875)));
                            vec3 _3525 = fract((_3426 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3531 = _3525 + vec3(dot(_3525, _3525.zyx + vec3(31.31999969482421875)));
                            vec3 _3541 = fract((_3426 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3547 = _3541 + vec3(dot(_3541, _3541.zyx + vec3(31.31999969482421875)));
                            vec3 _3557 = fract((_3426 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3563 = _3557 + vec3(dot(_3557, _3557.zyx + vec3(31.31999969482421875)));
                            vec3 _3573 = fract((_3426 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3579 = _3573 + vec3(dot(_3573, _3573.zyx + vec3(31.31999969482421875)));
                            float _3448 = _3432.x;
                            float _3451 = _3432.y;
                            float _3242 = mix(mix(mix(fract((_3467.x + _3467.y) * _3467.z), fract((_3483.x + _3483.y) * _3483.z), _3448), mix(fract((_3499.x + _3499.y) * _3499.z), fract((_3515.x + _3515.y) * _3515.z), _3448), _3451), mix(mix(fract((_3531.x + _3531.y) * _3531.z), fract((_3547.x + _3547.y) * _3547.z), _3448), mix(fract((_3563.x + _3563.y) * _3563.z), fract((_3579.x + _3579.y) * _3579.z), _3448), _3451), _3432.z) * 0.3499999940395355224609375;
                            _3191 = mix(1.0, (0.25 + (1.89999997615814208984375 * smoothstep(0.25, 0.75, _3235 + _3242))) * (0.800000011920928955078125 + (0.60000002384185791015625 * exp(max(_259.z - p.medium.z, 0.0) * (-0.16666667163372039794921875)))), p.gale.w);
                        }
                    }
                    _2719 = max((((p.medium.x * mix(exp((-max(_259.z - p.medium.z, 0.0)) * p.medium.y), 1.0, p.march.x)) * _2752) * _2827) * _3191, 0.0);
                }
            }
            float _3587;
            {
                float _3594 = max(p.dust.y, 1.0);
                if (_2624)
                {
                    _3587 = max(p.dust.z, 0.0);
                }
                else
                {
                    float _3612;
                    {
                        if (p.dust.w <= 0.0)
                        {
                            _3612 = 1.0;
                        }
                        else
                        {
                            vec3 _3629 = world + (fract(p.cameraWorld.xyz * vec3(0.000244140625)) * 4096.0);
                            vec3 _3633 = vec3(0.60000002384185791015625, 0.25, 0.039999999105930328369140625) * p.phase.z;
                            vec3 _3636 = (_3629 + _3633) * vec3(0.0416666679084300994873046875);
                            vec3 _3653 = floor(_3636);
                            vec3 _3654 = fract(_3636);
                            vec3 _3659 = (_3654 * _3654) * (vec3(3.0) - (_3654 * 2.0));
                            vec3 _3688 = fract(_3653 * 0.103100001811981201171875);
                            vec3 _3694 = _3688 + vec3(dot(_3688, _3688.zyx + vec3(31.31999969482421875)));
                            vec3 _3704 = fract((_3653 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3710 = _3704 + vec3(dot(_3704, _3704.zyx + vec3(31.31999969482421875)));
                            vec3 _3720 = fract((_3653 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3726 = _3720 + vec3(dot(_3720, _3720.zyx + vec3(31.31999969482421875)));
                            vec3 _3736 = fract((_3653 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3742 = _3736 + vec3(dot(_3736, _3736.zyx + vec3(31.31999969482421875)));
                            vec3 _3752 = fract((_3653 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3758 = _3752 + vec3(dot(_3752, _3752.zyx + vec3(31.31999969482421875)));
                            vec3 _3768 = fract((_3653 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3774 = _3768 + vec3(dot(_3768, _3768.zyx + vec3(31.31999969482421875)));
                            vec3 _3784 = fract((_3653 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3790 = _3784 + vec3(dot(_3784, _3784.zyx + vec3(31.31999969482421875)));
                            vec3 _3800 = fract((_3653 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3806 = _3800 + vec3(dot(_3800, _3800.zyx + vec3(31.31999969482421875)));
                            float _3675 = _3659.x;
                            float _3678 = _3659.y;
                            float _3638 = mix(mix(mix(fract((_3694.x + _3694.y) * _3694.z), fract((_3710.x + _3710.y) * _3710.z), _3675), mix(fract((_3726.x + _3726.y) * _3726.z), fract((_3742.x + _3742.y) * _3742.z), _3675), _3678), mix(mix(fract((_3758.x + _3758.y) * _3758.z), fract((_3774.x + _3774.y) * _3774.z), _3675), mix(fract((_3790.x + _3790.y) * _3790.z), fract((_3806.x + _3806.y) * _3806.z), _3675), _3678), _3659.z) * 0.699999988079071044921875;
                            vec3 _3642 = (_3629 + (_3633 * 1.7000000476837158203125)) * vec3(0.111111111938953399658203125);
                            vec3 _3815 = floor(_3642);
                            vec3 _3816 = fract(_3642);
                            vec3 _3821 = (_3816 * _3816) * (vec3(3.0) - (_3816 * 2.0));
                            vec3 _3850 = fract(_3815 * 0.103100001811981201171875);
                            vec3 _3856 = _3850 + vec3(dot(_3850, _3850.zyx + vec3(31.31999969482421875)));
                            vec3 _3866 = fract((_3815 + vec3(1.0, 0.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3872 = _3866 + vec3(dot(_3866, _3866.zyx + vec3(31.31999969482421875)));
                            vec3 _3882 = fract((_3815 + vec3(0.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3888 = _3882 + vec3(dot(_3882, _3882.zyx + vec3(31.31999969482421875)));
                            vec3 _3898 = fract((_3815 + vec3(1.0, 1.0, 0.0)) * 0.103100001811981201171875);
                            vec3 _3904 = _3898 + vec3(dot(_3898, _3898.zyx + vec3(31.31999969482421875)));
                            vec3 _3914 = fract((_3815 + vec3(0.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3920 = _3914 + vec3(dot(_3914, _3914.zyx + vec3(31.31999969482421875)));
                            vec3 _3930 = fract((_3815 + vec3(1.0, 0.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3936 = _3930 + vec3(dot(_3930, _3930.zyx + vec3(31.31999969482421875)));
                            vec3 _3946 = fract((_3815 + vec3(0.0, 1.0, 1.0)) * 0.103100001811981201171875);
                            vec3 _3952 = _3946 + vec3(dot(_3946, _3946.zyx + vec3(31.31999969482421875)));
                            vec3 _3962 = fract((_3815 + vec3(1.0)) * 0.103100001811981201171875);
                            vec3 _3968 = _3962 + vec3(dot(_3962, _3962.zyx + vec3(31.31999969482421875)));
                            float _3837 = _3821.x;
                            float _3840 = _3821.y;
                            float _3644 = mix(mix(mix(fract((_3856.x + _3856.y) * _3856.z), fract((_3872.x + _3872.y) * _3872.z), _3837), mix(fract((_3888.x + _3888.y) * _3888.z), fract((_3904.x + _3904.y) * _3904.z), _3837), _3840), mix(mix(fract((_3920.x + _3920.y) * _3920.z), fract((_3936.x + _3936.y) * _3936.z), _3837), mix(fract((_3952.x + _3952.y) * _3952.z), fract((_3968.x + _3968.y) * _3968.z), _3837), _3840), _3821.z) * 0.300000011920928955078125;
                            _3612 = mix(1.0, 0.300000011920928955078125 + (1.39999997615814208984375 * (_3638 + _3644)), p.dust.w);
                        }
                    }
                    _3587 = max((p.dust.x * (1.0 - smoothstep(0.5 * _3594, _3594, _2604))) * _3612, 0.0);
                }
            }
            vec3 _736 = normalize(_2622);
            float _737 = _2719 + _3587;
            vec3 direct;
            if (_737 > 0.0)
            {
                _3975 = false;
                float _3976;
                {
                    int _3996 = int(p.albedo.w + 0.5);
                    if (_3996 <= 0)
                    {
                        _3975 = true;
                        _3976 = 1.0;
                    }
                    else
                    {
                        int _4002 = clamp(_3996 - 1, 0, 3);
                        float _3977;
                        if (p.cascadeSplits[_4002] > 0.0)
                        {
                            _3977 = clamp((_2622.z - (p.cascadeSplits[_4002] * 0.550000011920928955078125)) / max(p.cascadeSplits[_4002] * 0.449999988079071044921875, 0.001000000047497451305389404296875), 0.0, 1.0);
                        }
                        else
                        {
                            _3977 = 1.0;
                        }
                        float _3978;
                        if (_3977 > 0.0)
                        {
                            float _4174;
                            {
                                if (int(p.fieldMisc.x + 0.5) <= 0)
                                {
                                    _4174 = 1.0;
                                }
                                else
                                {
                                    vec3 _4194 = normalize((vec4(p.sun.xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz);
                                    _4202 = false;
                                    float _4203;
                                    {
                                        if (int(p.fieldMisc.x + 0.5) <= 0)
                                        {
                                            _4202 = true;
                                            _4203 = 1.0;
                                        }
                                        else
                                        {
                                            float _4245 = (p.fieldOrigin.data[0].w * float(int(p.fieldMisc.y + 0.5))) * float(1 << (int(p.fieldMisc.x + 0.5) - 1));
                                            int _4204 = 0;
                                            float _4205 = 0.0;
                                            bool _4206;
                                            bool _4207;
                                            float _4209;
                                            float _4292;
                                            bool _4294;
                                            for (;;)
                                            {
                                                if (_4204 < 64)
                                                {
                                                    _4206 = _4205 < _4245;
                                                }
                                                else
                                                {
                                                    _4206 = false;
                                                }
                                                if (!_4206)
                                                {
                                                    break;
                                                }
                                                vec3 _4262 = world + (_4194 * _4205);
                                                _4291 = false;
                                                {
                                                    _4207 = false;
                                                    _4209 = p.fieldOrigin.data[0].w;
                                                    int _4293 = 0;
                                                    for (;;)
                                                    {
                                                        bool _4305_ladder_break = false;
                                                        {
                                                            if (!(_4293 < int(p.fieldMisc.x + 0.5)))
                                                            {
                                                                _4305_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                vec3 _4323 = (_4262 - p.fieldOrigin.data[_4293].xyz) / vec3(p.fieldOrigin.data[_4293].w);
                                                                if (any(lessThan(_4323, vec3(0.5))))
                                                                {
                                                                    _4294 = true;
                                                                }
                                                                else
                                                                {
                                                                    _4294 = any(greaterThan(_4323, vec3(float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5)));
                                                                }
                                                                if (!(_4294))
                                                                {
                                                                    _4207 = true;
                                                                    _4209 = p.fieldOrigin.data[_4293].w;
                                                                    _4291 = true;
                                                                    _4292 = ((textureLod(_5225, vec3(_4323.x / float(int(p.fieldMisc.y + 0.5)), _4323.y / float(int(p.fieldMisc.y + 0.5)), ((float(_4293) * float(int(p.fieldMisc.y + 0.5))) + _4323.z) / float(int(p.fieldMisc.y + 0.5) * int(p.fieldMisc.x + 0.5))), 0.0).x * 2.0) - 1.0) * p.fieldRange[_4293];
                                                                    _4305_ladder_break = true;
                                                                }
                                                            }
                                                        }
                                                        if (_4305_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _4293++;
                                                        continue;
                                                    }
                                                    if (!(_4291))
                                                    {
                                                        _4291 = true;
                                                        _4292 = 1000000.0;
                                                    }
                                                }
                                                if (!_4207)
                                                {
                                                    _4202 = true;
                                                    _4203 = 1.0;
                                                    break;
                                                }
                                                if (_4292 < ((0.5 * _4209) * clamp(_4205 / max(2.0 * _4209, 9.9999999747524270787835121154785e-07), 0.0, 1.0)))
                                                {
                                                    _4202 = true;
                                                    _4203 = 0.0;
                                                    break;
                                                }
                                                _4204++;
                                                _4205 += max(_4292, _4209 * 0.25);
                                                continue;
                                            }
                                            if (!(_4202))
                                            {
                                                _4202 = true;
                                                _4203 = 1.0;
                                            }
                                        }
                                    }
                                    _4174 = _4203;
                                }
                            }
                            _3978 = _4174;
                        }
                        else
                        {
                            _3978 = 1.0;
                        }
                        if (_3977 >= 1.0)
                        {
                            _3975 = true;
                            _3976 = _3978;
                        }
                        else
                        {
                            int _3979 = 0;
                            bool _3980;
                            float _3988;
                            for (;;)
                            {
                                bool _4029_ladder_break = false;
                                {
                                    if (!(_3979 < 4))
                                    {
                                        _4029_ladder_break = true;
                                    }
                                    else
                                    {
                                        if (_3979 >= _3996)
                                        {
                                            _3980 = true;
                                        }
                                        else
                                        {
                                            _3980 = _2622.z > p.cascadeSplits[_3979];
                                        }
                                        if (!(_3980))
                                        {
                                            vec4 _4054 = vec4(world, 1.0) * spvWorkaroundRowMajor(p.cascade.data[_3979]);
                                            vec3 _4058 = _4054.xyz / vec3(_4054.w);
                                            if (!(any(greaterThan(abs(_4058.xy), vec2(1.0)))))
                                            {
                                                float _4078 = ((_4058.z * 0.5) + 0.5) - p.sunColour.w;
                                                uvec3 _4080 = uvec3(textureSize(_5228, 0));
                                                vec2 _4088 = vec2(float(_4080.x), float(_4080.y));
                                                vec2 _4091 = (vec2((_4058.x * 0.5) + 0.5, 0.5 - (_4058.y * 0.5)) * _4088) - vec2(0.5);
                                                ivec2 _4093 = ivec2(floor(_4091));
                                                vec2 _4094 = fract(_4091);
                                                int _3985 = 0;
                                                float _3984 = 0.0;
                                                for (;;)
                                                {
                                                    if (!(_3985 < 2))
                                                    {
                                                        break;
                                                    }
                                                    int _3987 = 0;
                                                    float _3986 = _3984;
                                                    for (;;)
                                                    {
                                                        if (!(_3987 < 2))
                                                        {
                                                            break;
                                                        }
                                                        if (_4078 <= texelFetch(_5228, ivec4(clamp(_4093 + ivec2(_3987, _3985), ivec2(0), ivec2(_4088) - ivec2(1)), _3979, 0).xyz, 0).x)
                                                        {
                                                            _3988 = 1.0;
                                                        }
                                                        else
                                                        {
                                                            _3988 = 0.0;
                                                        }
                                                        float _4130 = _4094.x;
                                                        int _4132 = _3987;
                                                        float _4137 = _4094.y;
                                                        _3987++;
                                                        _3986 += ((_3988 * mix(1.0 - _4130, _4130, float(_4132))) * mix(1.0 - _4137, _4137, float(_3985)));
                                                        continue;
                                                    }
                                                    _3985++;
                                                    _3984 = _3986;
                                                    continue;
                                                }
                                                _3975 = true;
                                                _3976 = mix(_3984, _3978, _3977);
                                                _4029_ladder_break = true;
                                            }
                                        }
                                    }
                                }
                                if (_4029_ladder_break)
                                {
                                    break;
                                }
                                _3979++;
                                continue;
                            }
                            if (!(_3975))
                            {
                                _3975 = true;
                                _3976 = _3978;
                            }
                        }
                    }
                }
                float _1338 = dot(_736, p.sun.xyz);
                float _4444 = p.medium.w * p.medium.w;
                float _4456 = p.phase.x * p.phase.x;
                int rankedLamp[4] = int[](-1, -1, -1, -1);
                vec3 rankedLight[4] = vec3[](vec3(0.0), vec3(0.0), vec3(0.0), vec3(0.0));
                float rankedLuminance[4] = float[](0.0, 0.0, 0.0, 0.0);
                int _1394 = min(int(round(p.camera.w)), 160);
                int i = 0;
                direct = ((p.sunColour.xyz * p.march.z) * mix(mix((1.0 - _4444) / (12.56637096405029296875 * pow(max((1.0 + _4444) - ((2.0 * p.medium.w) * _1338), 9.9999997473787516355514526367188e-05), 1.5)), (1.0 - _4456) / (12.56637096405029296875 * pow(max((1.0 + _4456) - ((2.0 * p.phase.x) * _1338), 9.9999997473787516355514526367188e-05), 1.5)), p.phase.y), 0.079577468335628509521484375, p.march.y)) * _3976;
                int r;
                bool _25;
                bool _26;
                float attenuation;
                bool _4467;
                bool _4468;
                float _4603;
                bool _4604;
                vec4 _4605;
                vec3 _4606;
                int _4607;
                int _4608;
                int _4609;
                bool _4610;
                bool _4611;
                vec4 _4612;
                vec3 _4613;
                vec2 _4614;
                float _4619;
                for (;;)
                {
                    bool _41_ladder_break = false;
                    {
                        if (!(i < _1394))
                        {
                            _41_ladder_break = true;
                        }
                        else
                        {
                            vec3 toLight = p.lampPosition.data[i].xyz - _2622;
                            float _1410 = dot(toLight, toLight);
                            if (p.lampPosition.data[i].w <= 0.0)
                            {
                                _25 = true;
                            }
                            else
                            {
                                _25 = _1410 >= (p.lampPosition.data[i].w * p.lampPosition.data[i].w);
                            }
                            if (!(_25))
                            {
                                {
                                    if (p.shelter1.w < 0.5)
                                    {
                                        _4467 = false;
                                    }
                                    else
                                    {
                                        vec3 _4481 = ((vec4(p.lampPosition.data[i].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz - vec3(0.0, 0.0, 1.0)) + p.cameraWorld.xyz;
                                        ivec2 _4491 = ivec2(floor((_4481.xy - p.shelter0.xy) * p.shelter0.z));
                                        int _4492 = _4491.x;
                                        if (_4492 < 0)
                                        {
                                            _4468 = true;
                                        }
                                        else
                                        {
                                            _4468 = _4491.y < 0;
                                        }
                                        if (_4468)
                                        {
                                            _4468 = true;
                                        }
                                        else
                                        {
                                            _4468 = _4492 >= int(p.shelter2.x);
                                        }
                                        if (_4468)
                                        {
                                            _4468 = true;
                                        }
                                        else
                                        {
                                            _4468 = _4491.y >= int(p.shelter2.y);
                                        }
                                        if (_4468)
                                        {
                                            _4467 = false;
                                        }
                                        else
                                        {
                                            vec4 _4524 = texelFetch(_5223, ivec3(_4491, 0).xy, 0);
                                            float _4535 = floor((_4524.z * 255.0) + 0.5) + (floor((_4524.y * 255.0) + 0.5) * 256.0);
                                            if (_4535 < 0.5)
                                            {
                                                _4467 = false;
                                            }
                                            else
                                            {
                                                float _4545 = p.shelter0.w + ((_4535 - 1.0) * p.shelter1.x);
                                                float _4546 = _4481.z;
                                                if (_4545 > (_4546 + p.shelter1.y))
                                                {
                                                    _4468 = _4545 < (_4546 + p.shelter1.z);
                                                }
                                                else
                                                {
                                                    _4468 = false;
                                                }
                                                _4467 = _4468;
                                            }
                                        }
                                    }
                                }
                                if (_4467)
                                {
                                    _26 = !_2624;
                                }
                                else
                                {
                                    _26 = false;
                                }
                                if (!(_26))
                                {
                                    float ratio = _1410 / (p.lampPosition.data[i].w * p.lampPosition.data[i].w);
                                    float _1443 = clamp(1.0 - (ratio * ratio), 0.0, 1.0);
                                    float attenuation_1 = (_1443 * _1443) / (_1410 + 1.0);
                                    vec3 direction = toLight / vec3(sqrt(max(_1410, 9.9999999392252902907785028219223e-09)));
                                    float _1459 = dot(p.lampDirection.data[i].xyz, p.lampDirection.data[i].xyz);
                                    if (_1459 > 0.25)
                                    {
                                        float _1462 = sqrt(_1459);
                                        float _1467 = max(dot(p.lampDirection.data[i].xyz / vec3(_1462), -direction), 0.0);
                                        float outer = _1462 - 1.0;
                                        if (_1462 >= 1.5)
                                        {
                                            attenuation = smoothstep(outer, mix(outer, 1.0, 0.4000000059604644775390625), _1467);
                                        }
                                        else
                                        {
                                            attenuation = _1467;
                                        }
                                        attenuation = attenuation_1 * attenuation;
                                    }
                                    else
                                    {
                                        attenuation = attenuation_1;
                                    }
                                    float _1495 = dot(_736, direction);
                                    float _4580 = p.medium.w * p.medium.w;
                                    float _4592 = p.phase.x * p.phase.x;
                                    vec3 lampLight = ((p.lampColour.data[i].xyz * p.lampColour.data[i].w) * attenuation) * mix(mix((1.0 - _4580) / (12.56637096405029296875 * pow(max((1.0 + _4580) - ((2.0 * p.medium.w) * _1495), 9.9999997473787516355514526367188e-05), 1.5)), (1.0 - _4592) / (12.56637096405029296875 * pow(max((1.0 + _4592) - ((2.0 * p.phase.x) * _1495), 9.9999997473787516355514526367188e-05), 1.5)), p.phase.y), 0.079577468335628509521484375, p.march.y);
                                    {
                                        if (i < 0)
                                        {
                                            _4604 = true;
                                        }
                                        else
                                        {
                                            _4604 = i >= 160;
                                        }
                                        if (_4604)
                                        {
                                            _4603 = -1.0;
                                        }
                                        else
                                        {
                                            int _4632 = i >> 2;
                                            int _4635 = i & 3;
                                            if (uFogLampMapParams.mapSlot.data[_4632][_4635] < 0)
                                            {
                                                _4603 = -1.0;
                                            }
                                            else
                                            {
                                                int _4641 = uFogLampMapParams.mapSlot.data[_4632][_4635] & 255;
                                                if ((uFogLampMapParams.mapSlot.data[_4632][_4635] & 256) != 0)
                                                {
                                                    _4604 = false;
                                                    _4605 = vec4(0.0, 0.0, 0.0, 1.0);
                                                    _4606 = vec3(0.0);
                                                    _4607 = 0;
                                                    _4608 = _4641;
                                                    for (;;)
                                                    {
                                                        if (_4607 < 6)
                                                        {
                                                            _4610 = !_4604;
                                                        }
                                                        else
                                                        {
                                                            _4610 = false;
                                                        }
                                                        if (!_4610)
                                                        {
                                                            break;
                                                        }
                                                        int _4682 = _4608 + _4607;
                                                        vec4 _4687 = vec4(world, 1.0) * spvWorkaroundRowMajor(uFogLampMapParams.mapMatrix.data[_4682]);
                                                        float _4688 = _4687.w;
                                                        if (_4688 > 9.9999997473787516355514526367188e-05)
                                                        {
                                                            vec3 _4693 = _4687.xyz / vec3(_4688);
                                                            if (all(lessThanEqual(abs(_4693.xy), vec2(1.0))))
                                                            {
                                                                _4611 = true;
                                                                _4612 = _4687;
                                                                _4613 = _4693;
                                                                _4609 = _4682;
                                                            }
                                                            else
                                                            {
                                                                _4611 = _4604;
                                                                _4612 = _4605;
                                                                _4613 = _4606;
                                                                _4609 = _4608;
                                                            }
                                                            _4604 = _4611;
                                                            _4605 = _4612;
                                                            _4606 = _4613;
                                                            _4608 = _4609;
                                                        }
                                                        _4607++;
                                                        continue;
                                                    }
                                                    if (!_4604)
                                                    {
                                                        _4603 = -1.0;
                                                    }
                                                    else
                                                    {
                                                        int _4723 = _4608 >> 1;
                                                        if ((_4608 & 1) != 0)
                                                        {
                                                            _4614 = uFogLampMapParams.mapDepth.data[_4723].zw;
                                                        }
                                                        else
                                                        {
                                                            _4614 = uFogLampMapParams.mapDepth.data[_4723].xy;
                                                        }
                                                        float _4740 = _4614.y / ((-1.0) - _4614.x);
                                                        if (_4605.w <= _4740)
                                                        {
                                                            _4603 = 1.0;
                                                        }
                                                        else
                                                        {
                                                            float _4755 = ((_4614.x + (_4614.y / max(max(_4605.w - (0.0500000007450580596923828125 + (0.00999999977648258209228515625 * _4605.w)), _4740 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5;
                                                            uvec3 _4757 = uvec3(textureSize(_5231, 0));
                                                            uint _4758 = _4757.x;
                                                            uint _4759 = _4757.y;
                                                            ivec2 _4779 = ivec2(floor((vec2((_4606.x * 0.5) + 0.5, 0.5 - (_4606.y * 0.5)) * vec2(float(_4758), float(_4759))) - vec2(0.5)));
                                                            ivec2 _4786 = ivec2(int(_4758) - 1, int(_4759) - 1);
                                                            _4607 = 0;
                                                            float _4618 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_4607 < 2))
                                                                {
                                                                    break;
                                                                }
                                                                _4609 = 0;
                                                                for (;;)
                                                                {
                                                                    if (!(_4609 < 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    if (texelFetch(_5231, ivec4(clamp(_4779 + ivec2(_4609, _4607), ivec2(0), _4786), _4608, 0).xyz, 0).x >= _4755)
                                                                    {
                                                                        _4619 = 0.25;
                                                                    }
                                                                    else
                                                                    {
                                                                        _4619 = 0.0;
                                                                    }
                                                                    _4609++;
                                                                    _4618 += _4619;
                                                                    continue;
                                                                }
                                                                _4607++;
                                                                continue;
                                                            }
                                                            _4603 = _4618;
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    vec4 _4650 = vec4(world, 1.0) * spvWorkaroundRowMajor(uFogLampMapParams.mapMatrix.data[_4641]);
                                                    float _4651 = _4650.w;
                                                    if (_4651 <= 9.9999997473787516355514526367188e-05)
                                                    {
                                                        _4603 = -1.0;
                                                    }
                                                    else
                                                    {
                                                        vec3 _4657 = _4650.xyz / vec3(_4651);
                                                        if (any(greaterThan(abs(_4657.xy), vec2(1.0))))
                                                        {
                                                            _4603 = -1.0;
                                                        }
                                                        else
                                                        {
                                                            _4605 = _4650;
                                                            _4606 = _4657;
                                                            _4608 = _4641;
                                                            int _4723 = _4608 >> 1;
                                                            if ((_4608 & 1) != 0)
                                                            {
                                                                _4614 = uFogLampMapParams.mapDepth.data[_4723].zw;
                                                            }
                                                            else
                                                            {
                                                                _4614 = uFogLampMapParams.mapDepth.data[_4723].xy;
                                                            }
                                                            float _4740 = _4614.y / ((-1.0) - _4614.x);
                                                            if (_4605.w <= _4740)
                                                            {
                                                                _4603 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                float _4755 = ((_4614.x + (_4614.y / max(max(_4605.w - (0.0500000007450580596923828125 + (0.00999999977648258209228515625 * _4605.w)), _4740 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5;
                                                                uvec3 _4757 = uvec3(textureSize(_5231, 0));
                                                                uint _4758 = _4757.x;
                                                                uint _4759 = _4757.y;
                                                                ivec2 _4779 = ivec2(floor((vec2((_4606.x * 0.5) + 0.5, 0.5 - (_4606.y * 0.5)) * vec2(float(_4758), float(_4759))) - vec2(0.5)));
                                                                ivec2 _4786 = ivec2(int(_4758) - 1, int(_4759) - 1);
                                                                _4607 = 0;
                                                                float _4618 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_4607 < 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    _4609 = 0;
                                                                    for (;;)
                                                                    {
                                                                        if (!(_4609 < 2))
                                                                        {
                                                                            break;
                                                                        }
                                                                        if (texelFetch(_5231, ivec4(clamp(_4779 + ivec2(_4609, _4607), ivec2(0), _4786), _4608, 0).xyz, 0).x >= _4755)
                                                                        {
                                                                            _4619 = 0.25;
                                                                        }
                                                                        else
                                                                        {
                                                                            _4619 = 0.0;
                                                                        }
                                                                        _4609++;
                                                                        _4618 += _4619;
                                                                        continue;
                                                                    }
                                                                    _4607++;
                                                                    continue;
                                                                }
                                                                _4603 = _4618;
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (_4603 >= 0.0)
                                    {
                                        direct += (lampLight * _4603);
                                    }
                                    else
                                    {
                                        float _1859 = dot(lampLight, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
                                        r = 2;
                                        int r_1 = 1;
                                        for (;;)
                                        {
                                            if (!(r_1 >= 0))
                                            {
                                                break;
                                            }
                                            if (_1859 > rankedLuminance[r_1])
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
                                                int _1895 = r_2 - 1;
                                                rankedLamp[r_2] = rankedLamp[_1895];
                                                rankedLight[r_2] = rankedLight[_1895];
                                                rankedLuminance[r_2] = rankedLuminance[_1895];
                                                r_2 = _1895;
                                                continue;
                                            }
                                            rankedLamp[r] = i;
                                            rankedLight[r] = lampLight;
                                            rankedLuminance[r] = _1859;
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
                float _4837;
                bool _4840;
                bool _4841;
                float _4843;
                float _4916;
                bool _4918;
                for (;;)
                {
                    if (!(r < 2))
                    {
                        break;
                    }
                    if (rankedLamp[r] >= 0)
                    {
                        _4836 = false;
                        {
                            if (int(p.fieldMisc.x + 0.5) <= 0)
                            {
                                _4836 = true;
                                _4837 = 1.0;
                            }
                            else
                            {
                                vec3 _4864 = (vec4(p.lampPosition.data[rankedLamp[r]].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz - world;
                                float _4865 = length(_4864);
                                float _4867 = _4865 - max(clamp(p.lampDirection.data[rankedLamp[r]].w * 0.5, 0.0500000007450580596923828125, 0.20000000298023223876953125), p.fieldOrigin.data[0].w);
                                if (_4867 <= 0.0)
                                {
                                    _4836 = true;
                                    _4837 = 1.0;
                                }
                                else
                                {
                                    vec3 _4872 = _4864 / vec3(_4865);
                                    int _4838 = 0;
                                    float _4839 = 0.0;
                                    for (;;)
                                    {
                                        if (_4838 < 48)
                                        {
                                            _4840 = _4839 < _4867;
                                        }
                                        else
                                        {
                                            _4840 = false;
                                        }
                                        if (!_4840)
                                        {
                                            break;
                                        }
                                        vec3 _4889 = world + (_4872 * _4839);
                                        _4915 = false;
                                        {
                                            _4841 = false;
                                            _4843 = p.fieldOrigin.data[0].w;
                                            int _4917 = 0;
                                            for (;;)
                                            {
                                                bool _4929_ladder_break = false;
                                                {
                                                    if (!(_4917 < int(p.fieldMisc.x + 0.5)))
                                                    {
                                                        _4929_ladder_break = true;
                                                    }
                                                    else
                                                    {
                                                        vec3 _4947 = (_4889 - p.fieldOrigin.data[_4917].xyz) / vec3(p.fieldOrigin.data[_4917].w);
                                                        if (any(lessThan(_4947, vec3(0.5))))
                                                        {
                                                            _4918 = true;
                                                        }
                                                        else
                                                        {
                                                            _4918 = any(greaterThan(_4947, vec3(float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5, float(int(p.fieldMisc.y + 0.5)) - 0.5)));
                                                        }
                                                        if (!(_4918))
                                                        {
                                                            _4841 = true;
                                                            _4843 = p.fieldOrigin.data[_4917].w;
                                                            _4915 = true;
                                                            _4916 = ((textureLod(_5225, vec3(_4947.x / float(int(p.fieldMisc.y + 0.5)), _4947.y / float(int(p.fieldMisc.y + 0.5)), ((float(_4917) * float(int(p.fieldMisc.y + 0.5))) + _4947.z) / float(int(p.fieldMisc.y + 0.5) * int(p.fieldMisc.x + 0.5))), 0.0).x * 2.0) - 1.0) * p.fieldRange[_4917];
                                                            _4929_ladder_break = true;
                                                        }
                                                    }
                                                }
                                                if (_4929_ladder_break)
                                                {
                                                    break;
                                                }
                                                _4917++;
                                                continue;
                                            }
                                            if (!(_4915))
                                            {
                                                _4915 = true;
                                                _4916 = 1000000.0;
                                            }
                                        }
                                        if (!_4841)
                                        {
                                            _4836 = true;
                                            _4837 = 1.0;
                                            break;
                                        }
                                        if (_4916 < ((0.5 * _4843) * clamp(_4839 / max(2.0 * _4843, 9.9999999747524270787835121154785e-07), 0.0, 1.0)))
                                        {
                                            _4836 = true;
                                            _4837 = 0.0;
                                            break;
                                        }
                                        _4838++;
                                        _4839 += max(_4916, _4843 * 0.25);
                                        continue;
                                    }
                                    if (!(_4836))
                                    {
                                        _4836 = true;
                                        _4837 = 1.0;
                                    }
                                }
                            }
                        }
                        sky = direct - (rankedLight[r] * (1.0 - _4837));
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
                    vec3 _2254 = (-(vec4(_736, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz) * p.medium.w;
                    vec4 _5051 = vec4(_2254, 1.0);
                    vec4 _5067 = _5051.xyzz * _5051.yzzx;
                    float _5085 = _2254.x;
                    float _5087 = _2254.y;
                    sky = max(vec3(0.0), (vec3(dot(texelFetch(_5234, ivec2(0), 0), _5051), dot(texelFetch(_5234, ivec2(1, 0), 0), _5051), dot(texelFetch(_5234, ivec2(2, 0), 0), _5051)) + vec3(dot(texelFetch(_5234, ivec2(3, 0), 0), _5067), dot(texelFetch(_5234, ivec2(4, 0), 0), _5067), dot(texelFetch(_5234, ivec2(5, 0), 0), _5067))) + (texelFetch(_5234, ivec2(6, 0), 0).xyz * ((_5085 * _5085) - (_5087 * _5087))));
                }
                else
                {
                    sky = p.ambient.xyz;
                }
                direct = ((max(direct, vec3(0.0)) * _737) + ((sky * p.march.w) * _2719)) * p.albedo.xyz;
            }
            else
            {
                direct = vec3(0.0);
            }
            vec4 result_1 = vec4(direct, _737);
            vec4 result;
            if (p.jitter.w > 0.5)
            {
                float _5106 = (exp2((_206 + 0.5) / p.zParams.z) - p.zParams.y) / p.zParams.x;
                vec2 _5111 = (((_199 + vec2(0.5)) / p.grid.xy) * 2.0) - vec2(1.0);
                vec3 historyUvw;
                bool _5126;
                {
                    historyUvw = vec3(0.0);
                    vec4 _5138 = vec4((vec4(vec3((_5111.x * _5106) / p.unproject.x, ((-_5111.y) * _5106) / p.unproject.y, _5106), 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz + p.camera.xyz, 0.0) * spvWorkaroundRowMajor(p.prevWorldToView);
                    float _5140 = _5138.z;
                    if (_5140 <= p.prevUnproject.z)
                    {
                        _5126 = false;
                    }
                    else
                    {
                        vec3 _5167 = vec3((vec2((_5138.x * p.prevUnproject.x) / _5140, ((-_5138.y) * p.prevUnproject.y) / _5140) * 0.5) + vec2(0.5), (p.zParams.z * log2(max((p.zParams.x * _5140) + p.zParams.y, 9.9999999747524270787835121154785e-07))) * p.zParams.w);
                        historyUvw = _5167;
                        bool _5127;
                        if (all(greaterThanEqual(_5167, vec3(0.0))))
                        {
                            _5127 = all(lessThanEqual(historyUvw, vec3(1.0)));
                        }
                        else
                        {
                            _5127 = false;
                        }
                        _5126 = _5127;
                    }
                }
                if (_5126)
                {
                    result = mix(result_1, textureLod(_5236, historyUvw, 0.0), vec4(p.grid.w));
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

