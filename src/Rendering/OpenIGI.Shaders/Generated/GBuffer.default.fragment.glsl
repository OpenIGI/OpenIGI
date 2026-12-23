#version 430

#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _247 = (cClipYDown != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_0
#define SPIRV_CROSS_CONSTANT_ID_0 0.501960813999176025390625
#endif
const float cAlphaReference = SPIRV_CROSS_CONSTANT_ID_0;
#ifndef SPIRV_CROSS_CONSTANT_ID_66
#define SPIRV_CROSS_CONSTANT_ID_66 0
#endif
const int cSamplerDecodes = SPIRV_CROSS_CONSTANT_ID_66;
const bool _1567 = (cSamplerDecodes != 0);

layout(binding = 1, std140) uniform GBufferPush_std140
{
    layout(row_major) mat4 modelViewProjection;
    vec4 normal0;
    vec4 normal1;
    vec4 normal2;
    vec4 material;
} push;

layout(binding = 0, std140) uniform SurfaceSettings_std140
{
    vec4 surface;
} frame;

layout(binding = 0) uniform sampler2D _3696;
layout(binding = 2) uniform sampler2D _3698;
layout(binding = 1) uniform sampler2D _3700;

layout(location = 0) in vec2 input_diffuseUv;
layout(location = 5) in vec3 input_surfacePosition;
layout(location = 1) in vec2 input_lightmapUv;
layout(location = 2) in vec4 input_color;
layout(location = 3) in vec3 input_worldNormal;
layout(location = 4) in float input_fade;
layout(location = 0) out vec4 entryPointParam_fragmentMain_baseColour;
layout(location = 1) out vec4 entryPointParam_fragmentMain_normal;
layout(location = 2) out vec4 entryPointParam_fragmentMain_material;
layout(location = 3) out vec4 entryPointParam_fragmentMain_baked;

void main()
{
    {
        bool groundTile;
        if (push.normal0.w > 0.5)
        {
            groundTile = push.normal0.w < 2.5;
        }
        else
        {
            groundTile = false;
        }
        if (groundTile)
        {
            groundTile = push.material.x == (-2.0);
        }
        else
        {
            groundTile = false;
        }
        bool worldScan;
        if (groundTile)
        {
            worldScan = abs(push.normal2.z) >= 4.0;
        }
        else
        {
            worldScan = false;
        }
        bool hdLandscape;
        if (groundTile)
        {
            hdLandscape = push.normal2.z > 0.5;
        }
        else
        {
            hdLandscape = false;
        }
        bool varyGround;
        if (groundTile)
        {
            varyGround = !worldScan;
        }
        else
        {
            varyGround = false;
        }
        if (varyGround)
        {
            varyGround = true;
        }
        else
        {
            if (push.normal0.w == (-2.0))
            {
                varyGround = push.material.y == (-1.0);
            }
            else
            {
                varyGround = false;
            }
        }
        vec2 _2444 = dFdx(input_diffuseUv);
        vec2 _2447 = dFdy(input_diffuseUv);
        vec2 _750 = fract(input_diffuseUv + vec2(0.397000014781951904296875, 0.612999975681304931640625));
        vec2 primary;
        vec2 shifted;
        vec2 grainUv;
        float grainWeight;
        float grainWeight_1;
        vec3 modulation;
        if (varyGround)
        {
            if (groundTile)
            {
                primary = push.normal2.xy;
            }
            else
            {
                primary = vec2(0.0);
            }
            vec2 _766 = primary;
            vec2 metres = input_surfacePosition.xy + _766;
            vec2 p = metres * 0.02454369328916072845458984375;
            float broad = sin(dot(p, vec2(9.0, 13.0))) + (0.62999999523162841796875 * sin(dot(p, vec2(17.0, -7.0))));
            float fine = sin(dot(p, vec2(46.0, 31.0))) + (0.60000002384185791015625 * sin(dot(p, vec2(-27.0, 68.0))));
            if (groundTile)
            {
                vec2 page = input_diffuseUv - vec2(0.00390625);
                vec2 _814 = sin(vec2(dot(p, vec2(3.0, -2.0)), dot(p, vec2(2.0, 5.0)))) * 0.01400000043213367462158203125;
                vec2 primary_1 = page + _814;
                vec2 _2459 = vec2(dot(metres, vec2(3.0, 1.0)), dot(metres, vec2(-1.0, 3.0))) * 0.03125;
                vec2 _2460 = fract(_2459);
                vec2 _2465 = (_2460 * _2460) * (vec2(3.0) - (_2460 * 2.0));
                uvec2 _2471 = uvec2(ivec2(floor(_2459))) & uvec2(7u);
                uvec2 _2475 = (_2471 + uvec2(1u)) & uvec2(7u);
                uint _2476 = _2471.x;
                uint _2477 = _2475.x;
                uvec4 _2484 = uvec4(_2476, _2477, _2476, _2477) + (uvec4(256u) * uvec4(_2471.yy, _2475.yy));
                uvec4 _2489 = (_2484 ^ (_2484 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _2500 = (vec4(((_2489 ^ (_2489 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _2505 = mix(_2500.xz, _2500.yw, vec2(_2465.x));
                float _2509 = mix(_2505.x, _2505.y, _2465.y);
                vec2 _2521 = vec2(dot(metres, vec2(3.0, -2.0)), dot(metres, vec2(2.0, 3.0))) * 0.0625;
                vec2 _2522 = fract(_2521);
                vec2 _2527 = (_2522 * _2522) * (vec2(3.0) - (_2522 * 2.0));
                uvec2 _2533 = uvec2(ivec2(floor(_2521))) & uvec2(15u);
                uvec2 _2537 = (_2533 + uvec2(1u)) & uvec2(15u);
                uint _2538 = _2533.x;
                uint _2539 = _2537.x;
                uvec4 _2546 = uvec4(_2538, _2539, _2538, _2539) + (uvec4(256u) * uvec4(_2533.yy, _2537.yy));
                uvec4 _2551 = (_2546 ^ (_2546 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _2562 = (vec4(((_2551 ^ (_2551 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _2567 = mix(_2562.xz, _2562.yw, vec2(_2527.x));
                float _2571 = mix(_2567.x, _2567.y, _2527.y);
                vec2 _2583 = vec2(dot(metres, vec2(5.0, 3.0)), dot(metres, vec2(-3.0, 5.0))) * 0.125;
                vec2 _2584 = fract(_2583);
                vec2 _2589 = (_2584 * _2584) * (vec2(3.0) - (_2584 * 2.0));
                uvec2 _2595 = uvec2(ivec2(floor(_2583))) & uvec2(31u);
                uvec2 _2599 = (_2595 + uvec2(1u)) & uvec2(31u);
                uint _2600 = _2595.x;
                uint _2601 = _2599.x;
                uvec4 _2608 = uvec4(_2600, _2601, _2600, _2601) + (uvec4(256u) * uvec4(_2595.yy, _2599.yy));
                uvec4 _2613 = (_2608 ^ (_2608 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _2624 = (vec4(((_2613 ^ (_2613 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _2629 = mix(_2624.xz, _2624.yw, vec2(_2589.x));
                float _2633 = mix(_2629.x, _2629.y, _2589.y);
                vec3 modulation_1 = vec3(1.0) + (((vec3(0.14000000059604644775390625, 0.10999999940395355224609375, 0.085000000894069671630859375) * _2509) + (vec3(0.085000000894069671630859375, 0.115000002086162567138671875, 0.12999999523162841796875) * _2571)) + vec3(0.064999997615814208984375 * _2633));
                if (hdLandscape)
                {
                    grainWeight = 0.800000011920928955078125 * (1.0 - smoothstep(0.12999999523162841796875, 1.14999997615814208984375, 512.0 * max(length(_2444), length(_2447))));
                    modulation = modulation_1 + (((vec3(0.12999999523162841796875, 0.07999999821186065673828125, 0.039999999105930328369140625) * _2509) + (vec3(0.070000000298023223876953125, 0.1500000059604644775390625, 0.12999999523162841796875) * _2571)) + vec3(0.119999997317790985107421875 * _2633));
                }
                else
                {
                    grainWeight = 0.0;
                    modulation = modulation_1;
                }
                float _965 = grainWeight;
                primary = primary_1;
                shifted = primary_1 + vec2(0.375, 0.625);
                grainWeight = smoothstep(-1.0, 1.0, ((_2509 + _2571) + (0.540000021457672119140625 * fine)) + (0.3499999940395355224609375 * _2633));
                grainWeight_1 = _965;
                grainUv = (page * 6.0) + _814;
            }
            else
            {
                primary = input_diffuseUv;
                shifted = _750;
                grainWeight = smoothstep(-1.14999997615814208984375, 1.14999997615814208984375, broad + (0.689999997615814208984375 * fine));
                grainWeight_1 = 0.0;
                grainUv = input_diffuseUv;
                modulation = vec3(1.0) + vec3((0.0379999987781047821044921875 * broad) + (0.01200000010430812835693359375 * fine));
            }
        }
        else
        {
            primary = input_diffuseUv;
            shifted = _750;
            grainWeight = 0.0;
            grainWeight_1 = 0.0;
            grainUv = input_diffuseUv;
            modulation = vec3(1.0);
        }
        vec4 diffuse;
        vec4 scanDetail;
        if (worldScan)
        {
            float _999 = abs(push.normal2.z);
            vec2 _3622 = input_diffuseUv;
            vec2 _2644 = input_surfacePosition.xy + push.normal2.xy;
            vec2 _2646 = _2644 * (_999 * 0.00390625);
            uint _2634;
            if (_999 >= 64.0)
            {
                _2634 = 128u;
            }
            else
            {
                _2634 = 32u;
            }
            vec2 _2736 = dFdx(_2646);
            vec2 _2739 = dFdy(_2646);
            float _2653 = length(input_surfacePosition);
            float _2654 = smoothstep(5.0, 27.0, _2653);
            vec3 _3591;
            vec4 _3592;
            if (_2654 >= 1.0)
            {
                vec2 _2657 = _2646 * 0.25;
                vec2 _2658 = _2736 * 0.25;
                vec2 _2659 = _2739 * 0.25;
                uint _2661 = _2634 / 4u;
                vec2 _2747 = _2644 * (float(_2661) * 0.00390625);
                vec2 _2748 = fract(_2747);
                ivec2 _2750 = ivec2(floor(_2747));
                bool _2754 = (_2748.x + _2748.y) > 1.0;
                vec2 _2740;
                if (_2754)
                {
                    _2740 = vec2(1.0) - _2748;
                }
                else
                {
                    _2740 = _2748;
                }
                ivec2 _2741;
                if (_2754)
                {
                    _2741 = _2750 + ivec2(1);
                }
                else
                {
                    _2741 = _2750;
                }
                uvec2 _2854 = uvec2(_2741) & uvec2(_2661 - 1u);
                uint _2860 = (_2854.x + (256u * _2854.y)) + (65536u * _2661);
                uint _2863 = (_2860 ^ (_2860 >> 16u)) * 2146121005u;
                uint _2866 = (_2863 ^ (_2863 >> 15u)) * 2221713035u;
                uint _2868 = _2866 ^ (_2866 >> 16u);
                vec2 _2766 = _2657 + (vec2(float(_2868 & 65535u), float(_2868 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _2881 = uvec2(_2750 + ivec2(1, 0)) & uvec2(_2661 - 1u);
                uint _2887 = (_2881.x + (256u * _2881.y)) + (65536u * _2661);
                uint _2890 = (_2887 ^ (_2887 >> 16u)) * 2146121005u;
                uint _2893 = (_2890 ^ (_2890 >> 15u)) * 2221713035u;
                uint _2895 = _2893 ^ (_2893 >> 16u);
                vec2 _2769 = _2657 + (vec2(float(_2895 & 65535u), float(_2895 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _2908 = uvec2(_2750 + ivec2(0, 1)) & uvec2(_2661 - 1u);
                uint _2914 = (_2908.x + (256u * _2908.y)) + (65536u * _2661);
                uint _2917 = (_2914 ^ (_2914 >> 16u)) * 2146121005u;
                uint _2920 = (_2917 ^ (_2917 >> 15u)) * 2221713035u;
                uint _2922 = _2920 ^ (_2920 >> 16u);
                vec2 _2772 = _2657 + (vec2(float(_2922 & 65535u), float(_2922 >> 16u)) * vec2(1.52587890625e-05));
                if (_2754)
                {
                    _2740 = _2740.yx;
                }
                vec4 _2780 = textureGrad(_3696, _2766, _2658, _2659);
                vec4 _2785 = textureGrad(_3696, _2769, _2658, _2659);
                vec4 _2790 = textureGrad(_3696, _2772, _2658, _2659);
                vec3 _2932 = clamp(vec3((1.0 - _2740.x) - _2740.y, _2740), vec3(0.0), vec3(1.0));
                vec3 _2807 = _2932 * (_2932 * (vec3(0.25) + vec3(_2780.w, _2785.w, _2790.w)));
                vec3 _2814 = _2807 / vec3((_2807.x + _2807.y) + _2807.z);
                float _2817 = _2814.x;
                float _2820 = _2814.y;
                float _2824 = _2814.z;
                _3591 = ((_2780.xyz * _2817) + (_2785.xyz * _2820)) + (_2790.xyz * _2824);
                _3592 = ((textureGrad(_3698, _2766, _2658, _2659) * _2817) + (textureGrad(_3698, _2769, _2658, _2659) * _2820)) + (textureGrad(_3698, _2772, _2658, _2659) * _2824);
            }
            else
            {
                vec2 _2940 = _2644 * (float(_2634) * 0.00390625);
                vec2 _2941 = fract(_2940);
                ivec2 _2943 = ivec2(floor(_2940));
                bool _2947 = (_2941.x + _2941.y) > 1.0;
                vec2 _2933;
                if (_2947)
                {
                    _2933 = vec2(1.0) - _2941;
                }
                else
                {
                    _2933 = _2941;
                }
                ivec2 _2934;
                if (_2947)
                {
                    _2934 = _2943 + ivec2(1);
                }
                else
                {
                    _2934 = _2943;
                }
                uvec2 _3047 = uvec2(_2934) & uvec2(_2634 - 1u);
                uint _3053 = (_3047.x + (256u * _3047.y)) + (65536u * _2634);
                uint _3056 = (_3053 ^ (_3053 >> 16u)) * 2146121005u;
                uint _3059 = (_3056 ^ (_3056 >> 15u)) * 2221713035u;
                uint _3061 = _3059 ^ (_3059 >> 16u);
                vec2 _2959 = _2646 + (vec2(float(_3061 & 65535u), float(_3061 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3074 = uvec2(_2943 + ivec2(1, 0)) & uvec2(_2634 - 1u);
                uint _3080 = (_3074.x + (256u * _3074.y)) + (65536u * _2634);
                uint _3083 = (_3080 ^ (_3080 >> 16u)) * 2146121005u;
                uint _3086 = (_3083 ^ (_3083 >> 15u)) * 2221713035u;
                uint _3088 = _3086 ^ (_3086 >> 16u);
                vec2 _2962 = _2646 + (vec2(float(_3088 & 65535u), float(_3088 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3101 = uvec2(_2943 + ivec2(0, 1)) & uvec2(_2634 - 1u);
                uint _3107 = (_3101.x + (256u * _3101.y)) + (65536u * _2634);
                uint _3110 = (_3107 ^ (_3107 >> 16u)) * 2146121005u;
                uint _3113 = (_3110 ^ (_3110 >> 15u)) * 2221713035u;
                uint _3115 = _3113 ^ (_3113 >> 16u);
                vec2 _2965 = _2646 + (vec2(float(_3115 & 65535u), float(_3115 >> 16u)) * vec2(1.52587890625e-05));
                if (_2947)
                {
                    _2933 = _2933.yx;
                }
                vec4 _2973 = textureGrad(_3696, _2959, _2736, _2739);
                vec4 _2978 = textureGrad(_3696, _2962, _2736, _2739);
                vec4 _2983 = textureGrad(_3696, _2965, _2736, _2739);
                vec3 _3125 = clamp(vec3((1.0 - _2933.x) - _2933.y, _2933), vec3(0.0), vec3(1.0));
                vec3 _3000 = _3125 * (_3125 * (vec3(0.25) + vec3(_2973.w, _2978.w, _2983.w)));
                vec3 _3007 = _3000 / vec3((_3000.x + _3000.y) + _3000.z);
                float _3010 = _3007.x;
                float _3013 = _3007.y;
                float _3017 = _3007.z;
                _3591 = ((_2973.xyz * _3010) + (_2978.xyz * _3013)) + (_2983.xyz * _3017);
                _3592 = ((textureGrad(_3698, _2959, _2736, _2739) * _3010) + (textureGrad(_3698, _2962, _2736, _2739) * _3013)) + (textureGrad(_3698, _2965, _2736, _2739) * _3017);
                if (_2654 > 0.0)
                {
                    vec2 _2668 = _2646 * 0.25;
                    vec2 _2669 = _2736 * 0.25;
                    vec2 _2670 = _2739 * 0.25;
                    uint _2672 = _2634 / 4u;
                    vec2 _3133 = _2644 * (float(_2672) * 0.00390625);
                    vec2 _3134 = fract(_3133);
                    ivec2 _3136 = ivec2(floor(_3133));
                    bool _3140 = (_3134.x + _3134.y) > 1.0;
                    vec2 _3126;
                    if (_3140)
                    {
                        _3126 = vec2(1.0) - _3134;
                    }
                    else
                    {
                        _3126 = _3134;
                    }
                    ivec2 _3127;
                    if (_3140)
                    {
                        _3127 = _3136 + ivec2(1);
                    }
                    else
                    {
                        _3127 = _3136;
                    }
                    uvec2 _3240 = uvec2(_3127) & uvec2(_2672 - 1u);
                    uint _3246 = (_3240.x + (256u * _3240.y)) + (65536u * _2672);
                    uint _3249 = (_3246 ^ (_3246 >> 16u)) * 2146121005u;
                    uint _3252 = (_3249 ^ (_3249 >> 15u)) * 2221713035u;
                    uint _3254 = _3252 ^ (_3252 >> 16u);
                    vec2 _3152 = _2668 + (vec2(float(_3254 & 65535u), float(_3254 >> 16u)) * vec2(1.52587890625e-05));
                    uvec2 _3267 = uvec2(_3136 + ivec2(1, 0)) & uvec2(_2672 - 1u);
                    uint _3273 = (_3267.x + (256u * _3267.y)) + (65536u * _2672);
                    uint _3276 = (_3273 ^ (_3273 >> 16u)) * 2146121005u;
                    uint _3279 = (_3276 ^ (_3276 >> 15u)) * 2221713035u;
                    uint _3281 = _3279 ^ (_3279 >> 16u);
                    vec2 _3155 = _2668 + (vec2(float(_3281 & 65535u), float(_3281 >> 16u)) * vec2(1.52587890625e-05));
                    uvec2 _3294 = uvec2(_3136 + ivec2(0, 1)) & uvec2(_2672 - 1u);
                    uint _3300 = (_3294.x + (256u * _3294.y)) + (65536u * _2672);
                    uint _3303 = (_3300 ^ (_3300 >> 16u)) * 2146121005u;
                    uint _3306 = (_3303 ^ (_3303 >> 15u)) * 2221713035u;
                    uint _3308 = _3306 ^ (_3306 >> 16u);
                    vec2 _3158 = _2668 + (vec2(float(_3308 & 65535u), float(_3308 >> 16u)) * vec2(1.52587890625e-05));
                    if (_3140)
                    {
                        _3126 = _3126.yx;
                    }
                    vec4 _3166 = textureGrad(_3696, _3152, _2669, _2670);
                    vec4 _3171 = textureGrad(_3696, _3155, _2669, _2670);
                    vec4 _3176 = textureGrad(_3696, _3158, _2669, _2670);
                    vec3 _3318 = clamp(vec3((1.0 - _3126.x) - _3126.y, _3126), vec3(0.0), vec3(1.0));
                    vec3 _3193 = _3318 * (_3318 * (vec3(0.25) + vec3(_3166.w, _3171.w, _3176.w)));
                    vec3 _3200 = _3193 / vec3((_3193.x + _3193.y) + _3193.z);
                    float _3203 = _3200.x;
                    float _3206 = _3200.y;
                    float _3210 = _3200.z;
                    _3591 = mix(_3591, ((_3166.xyz * _3203) + (_3171.xyz * _3206)) + (_3176.xyz * _3210), vec3(_2654));
                    _3592 = mix(_3592, ((textureGrad(_3698, _3152, _2669, _2670) * _3203) + (textureGrad(_3698, _3155, _2669, _2670) * _3206)) + (textureGrad(_3698, _3158, _2669, _2670) * _3210), vec4(_2654));
                }
            }
            if (hdLandscape)
            {
                vec3 _2696 = textureGrad(_3700, _3622, dFdx(_3622), dFdy(_3622)).xyz;
                vec3 _2708 = textureLod(_3696, vec2(0.5), 10.0).xyz;
                _3591 = mix(_3591 * mix(vec3(1.0), clamp((mix(textureLod(_3700, _3622, 2.5).xyz, _2696, vec3(0.4000000059604644775390625)) + vec3(0.008000000379979610443115234375)) / (_2708 + vec3(0.008000000379979610443115234375)), vec3(0.119999997317790985107421875), vec3(4.5)), vec3(0.89999997615814208984375)), _2696 * mix(vec3(1.0), clamp((_3591 + vec3(0.0199999995529651641845703125)) / (_2708 + vec3(0.0199999995529651641845703125)), vec3(0.319999992847442626953125), vec3(2.400000095367431640625)), vec3(0.7599999904632568359375)), vec3(smoothstep(3.0, 16.0, _2653)));
            }
            diffuse = vec4(_3591, 1.0);
            scanDetail = _3592;
        }
        else
        {
            diffuse = textureGrad(_3696, primary, _2444, _2447);
            scanDetail = vec4(0.5, 0.5, 1.0, 1.0);
        }
        float amount;
        vec3 mixed;
        if (varyGround)
        {
            vec3 _1382 = vec3(grainWeight);
            vec3 _1383 = mix(diffuse.xyz, textureGrad(_3696, shifted, _2444, _2447).xyz, _1382);
            if (hdLandscape)
            {
                vec3 hd = textureGrad(_3700, input_diffuseUv, _2444, _2447).xyz;
                vec3 broad_1 = textureGrad(_3696, primary, _2444 * 24.0, _2447 * 24.0).xyz;
                if (grainWeight_1 > 0.0)
                {
                    vec2 _1406 = _2444 * 6.0;
                    vec2 _1407 = _2447 * 6.0;
                    mixed = mix(_1383, mix(textureGrad(_3696, grainUv, _1406, _1407).xyz, textureGrad(_3696, grainUv + vec2(0.375, 0.625), _1406, _1407).xyz, _1382), vec3(grainWeight_1));
                }
                else
                {
                    mixed = _1383;
                }
                mixed = max(mix(hd, broad_1, vec3(0.25)) + ((hd - textureGrad(_3700, input_diffuseUv, _2444 * 10.0, _2447 * 10.0).xyz) * 0.3400000035762786865234375), hd * 0.550000011920928955078125) * clamp(1.0 + (mix(3.25, 2.75, grainWeight_1) * (dot(mixed - broad_1, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) / (dot(mixed + broad_1, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) + 0.02500000037252902984619140625))), 0.23000000417232513427734375, 2.5);
            }
            else
            {
                mixed = _1383;
            }
            if (groundTile)
            {
                amount = 1.0 - (0.7799999713897705078125 * smoothstep(0.519999980926513671875, 0.819999992847442626953125, mixed.y));
            }
            else
            {
                amount = 1.0;
            }
            vec3 _1497 = mixed * (vec3(1.0) + ((modulation - vec3(1.0)) * amount));
            vec4 _3672 = diffuse;
            _3672.x = _1497.x;
            _3672.y = _1497.y;
            _3672.z = _1497.z;
            diffuse = _3672;
        }
        float alpha = diffuse.w * input_color.w;
        float _3327 = fwidth(alpha);
        if (push.normal2.w > 0.0)
        {
            groundTile = _3327 > 0.00200000009499490261077880859375;
        }
        else
        {
            groundTile = false;
        }
        if (groundTile)
        {
            if (fract(sin(dot(gl_FragCoord.xy, vec2(12.98980045318603515625, 78.233001708984375)) + push.normal2.w) * 43758.546875) > clamp(((alpha - cAlphaReference) / _3327) + 0.5, 0.0, 1.0))
            {
                discard;
            }
        }
        else
        {
            if (alpha < cAlphaReference)
            {
                discard;
            }
        }
        vec3 _3328;
        if (_1567)
        {
            _3328 = diffuse.xyz;
        }
        else
        {
            _3328 = mix(pow(max((diffuse.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), diffuse.xyz * vec3(0.077399380505084991455078125), step(diffuse.xyz, vec3(0.040449999272823333740234375)));
        }
        vec3 albedo_1 = (_3328 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375)))) * input_fade;
        if (hdLandscape)
        {
            modulation = vec3(1.0);
        }
        else
        {
            vec4 sampled = texture(_3700, input_lightmapUv);
            vec3 _1613 = sampled.xyz;
            vec3 _3360;
            if (_1567)
            {
                _3360 = _1613;
            }
            else
            {
                _3360 = mix(pow(max((_1613 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1613 * vec3(0.077399380505084991455078125), step(_1613, vec3(0.040449999272823333740234375)));
            }
            modulation = _3360;
        }
        vec4 _3607;
        vec4 _3608;
        vec4 _3609;
        if (push.normal0.w > 3.5)
        {
            _3607 = vec4(0.0);
            _3608 = vec4(0.0);
            _3609 = vec4(0.0);
            vec3 _3380;
            if (_1567)
            {
                _3380 = diffuse.xyz;
            }
            else
            {
                _3380 = mix(pow(max((diffuse.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), diffuse.xyz * vec3(0.077399380505084991455078125), step(diffuse.xyz, vec3(0.040449999272823333740234375)));
            }
            entryPointParam_fragmentMain_baseColour = _3607;
            entryPointParam_fragmentMain_normal = _3608;
            entryPointParam_fragmentMain_material = _3609;
            entryPointParam_fragmentMain_baked = vec4(_3380 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375))), 1.0);
        }
        else
        {
            vec3 albedo;
            if (push.normal0.w > 2.5)
            {
                vec4 sampled_1 = texture(_3700, input_lightmapUv);
                vec3 _1668 = sampled_1.xyz;
                vec3 _3412;
                if (_1567)
                {
                    _3412 = _1668;
                }
                else
                {
                    _3412 = mix(pow(max((_1668 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1668 * vec3(0.077399380505084991455078125), step(_1668, vec3(0.040449999272823333740234375)));
                }
                mixed = vec3(push.material.w, push.material.w, push.material.w);
                albedo = albedo_1 * _3412;
            }
            else
            {
                mixed = modulation * push.material.w;
                albedo = albedo_1;
            }
            vec3 _1685 = normalize(input_worldNormal);
            bool porous = push.normal0.w <= (-3.0);
            if (porous)
            {
                albedo *= ((-3.0) - push.normal0.w);
            }
            if (push.normal0.w > 0.5)
            {
                groundTile = push.normal0.w < 2.5;
            }
            else
            {
                groundTile = false;
            }
            bool authoredTerrain;
            if (groundTile)
            {
                authoredTerrain = push.material.x < 0.0;
            }
            else
            {
                authoredTerrain = false;
            }
            if (push.normal0.w < (-1.5))
            {
                groundTile = !porous;
            }
            else
            {
                groundTile = false;
            }
            bool authored;
            if (groundTile)
            {
                authored = true;
            }
            else
            {
                authored = authoredTerrain;
            }
            bool matte;
            if (push.normal0.w == (-1.0))
            {
                matte = true;
            }
            else
            {
                matte = push.normal0.w == (-2.5);
            }
            if (authored)
            {
                amount = 1.0;
            }
            else
            {
                amount = frame.surface.x;
            }
            float occlusion;
            float metallic;
            float metallic_1;
            vec3 normal;
            if (amount > 0.0)
            {
                vec4 detail;
                if (worldScan)
                {
                    detail = scanDetail;
                }
                else
                {
                    detail = textureGrad(_3698, primary, _2444, _2447);
                }
                if (varyGround)
                {
                    vec4 _1788 = vec4(grainWeight);
                    vec4 _1789 = detail;
                    vec4 _1790 = mix(_1789, textureGrad(_3698, shifted, _2444, _2447), _1788);
                    if (grainWeight_1 > 0.0)
                    {
                        vec2 _1794 = _2444 * 6.0;
                        vec2 _1795 = _2447 * 6.0;
                        detail = mix(_1790, mix(textureGrad(_3698, grainUv, _1794, _1795), textureGrad(_3698, grainUv + vec2(0.375, 0.625), _1794, _1795), _1788), vec4(grainWeight_1));
                    }
                    else
                    {
                        detail = _1790;
                    }
                }
                vec3 _1823 = vec3((detail.xy * 2.0) - vec2(1.0), 0.0);
                vec2 _1826 = _1823.xy;
                _1823.z = sqrt(max(1.0 - dot(_1826, _1826), 0.0));
                vec3 tangentNormal = _1823;
                if (hdLandscape)
                {
                    groundTile = !worldScan;
                }
                else
                {
                    groundTile = false;
                }
                if (groundTile)
                {
                    tangentNormal = normalize(vec3(tangentNormal.xy * 2.7999999523162841796875, tangentNormal.z));
                }
                if (worldScan)
                {
                    primary = input_surfacePosition.xy;
                }
                else
                {
                    primary = input_diffuseUv;
                }
                vec2 _3464 = dFdx(primary);
                vec2 _3467 = dFdy(primary);
                vec3 _3437 = cross(dFdy(input_surfacePosition), _1685);
                vec3 _3438 = cross(_1685, dFdx(input_surfacePosition));
                vec3 _3443 = (_3437 * _3464.x) + (_3438 * _3467.x);
                vec3 _3448 = (_3437 * _3464.y) + (_3438 * _3467.y);
                float _3453 = inversesqrt(max(max(dot(_3443, _3443), dot(_3448, _3448)), 9.9999999392252902907785028219223e-09));
                vec3 tangentAxis = _3443 * _3453;
                vec3 bitangentAxis = _3448 * _3453;
                if (authored)
                {
                    vec3 _1911 = tangentAxis;
                    float _1913 = dot(_1911, _1911);
                    float _1916 = dot(bitangentAxis, bitangentAxis);
                    vec2 _1925 = inversesqrt(max(vec2(_1913, _1916), vec2(max(1.000000016862383526387164645044e-16, max(_1913, _1916) * 9.9999999747524270787835121154785e-07))));
                    tangentAxis = _1911 * _1925.x;
                    bitangentAxis *= _1925.y;
                }
                if (authored)
                {
                    grainWeight = clamp(detail.z, 0.0199999995529651641845703125, 1.0);
                }
                else
                {
                    grainWeight = clamp(push.material.x * mix(1.0, detail.z * 2.0, clamp(frame.surface.x, 0.0, 1.0)), 0.0199999995529651641845703125, 1.0);
                }
                if (hdLandscape)
                {
                    groundTile = true;
                }
                else
                {
                    groundTile = worldScan;
                }
                if (groundTile)
                {
                    occlusion = detail.w;
                    metallic = 0.0;
                }
                else
                {
                    if (authored)
                    {
                        occlusion = 1.0;
                        metallic = detail.w;
                    }
                    else
                    {
                        occlusion = detail.w;
                        metallic = push.material.y;
                    }
                }
                float _1997 = occlusion;
                float _1998 = metallic;
                occlusion = grainWeight;
                normal = normalize(mix(_1685, ((tangentAxis * tangentNormal.x) + (bitangentAxis * tangentNormal.y)) + (_1685 * tangentNormal.z), vec3(amount)));
                metallic = _1997;
                metallic_1 = _1998;
            }
            else
            {
                occlusion = push.material.x;
                normal = _1685;
                metallic = 1.0;
                metallic_1 = push.material.y;
            }
            if (porous)
            {
                occlusion = max(occlusion, push.material.x);
            }
            else
            {
                if (frame.surface.y != 1.0)
                {
                    groundTile = !matte;
                }
                else
                {
                    groundTile = false;
                }
                if (groundTile)
                {
                    groundTile = !authored;
                }
                else
                {
                    groundTile = false;
                }
                if (groundTile)
                {
                    occlusion = min(occlusion * mix(1.0, frame.surface.y, smoothstep(0.550000011920928955078125, 0.85000002384185791015625, clamp(normal.z, 0.0, 1.0))), 1.0);
                }
            }
            vec3 _3470 = dFdx(normal);
            vec3 _3473 = dFdy(normal);
            float _2059 = occlusion;
            float _2067 = sqrt(min(1.0, (_2059 * _2059) + min((dot(_3470, _3470) + dot(_3473, _3473)) * 0.5, 0.180000007152557373046875)));
            _3607 = vec4(albedo, metallic);
            _3608 = vec4((normalize(normal) * 0.5) + vec3(0.5), 0.0);
            bool emits_1 = push.material.z > 0.0;
            if (emits_1)
            {
                groundTile = authored;
            }
            else
            {
                groundTile = false;
            }
            if (groundTile)
            {
                groundTile = !authoredTerrain;
            }
            else
            {
                groundTile = false;
            }
            if (groundTile)
            {
                groundTile = push.material.x < 0.0;
            }
            else
            {
                groundTile = false;
            }
            bool emits;
            if (groundTile)
            {
                uint lo = uint((-1.0) - push.material.x);
                uint hi = uint(push.material.y);
                vec3 _3500 = fract(input_diffuseUv).xyy * 255.0;
                float _3501 = _3500.x;
                bool _3481;
                if (_3501 >= float(lo & 255u))
                {
                    _3481 = _3501 <= float(hi & 255u);
                }
                else
                {
                    _3481 = false;
                }
                if (_3481)
                {
                    float _3509 = _3500.y;
                    if (_3509 >= float((lo >> 8u) & 255u))
                    {
                        _3481 = _3509 <= float((hi >> 8u) & 255u);
                    }
                    else
                    {
                        _3481 = false;
                    }
                    if (_3481)
                    {
                        _3481 = true;
                    }
                    else
                    {
                        float _3518 = _3500.z;
                        if (_3518 >= float(lo >> 16u))
                        {
                            _3481 = _3518 <= float(hi >> 16u);
                        }
                        else
                        {
                            _3481 = false;
                        }
                    }
                }
                else
                {
                    _3481 = false;
                }
                emits = _3481;
            }
            else
            {
                emits = emits_1;
            }
            int shadingModel;
            if (emits)
            {
                shadingModel = 0;
            }
            else
            {
                shadingModel = 1;
            }
            if (shadingModel == 0)
            {
                grainWeight = (128.0 + (clamp(push.material.z, 0.0625, 7.9375) * 16.0)) * 0.0039215688593685626983642578125;
            }
            else
            {
                if (porous)
                {
                    grainWeight = 0.2800000011920928955078125;
                }
                else
                {
                    grainWeight = 0.5;
                }
            }
            float specular;
            if (push.normal0.w > 0.5)
            {
                if (authoredTerrain)
                {
                    grainWeight = 0.2800000011920928955078125;
                }
                else
                {
                    grainWeight = 0.0;
                }
                if (authoredTerrain)
                {
                    grainWeight_1 = _2067;
                }
                else
                {
                    grainWeight_1 = 1.0;
                }
                specular = grainWeight;
                occlusion = grainWeight_1;
                shadingModel |= 32;
            }
            else
            {
                specular = grainWeight;
                occlusion = _2067;
            }
            if (matte)
            {
                groundTile = shadingModel == 1;
            }
            else
            {
                groundTile = false;
            }
            if (groundTile)
            {
                metallic_1 = 0.0;
                specular = 0.0;
                occlusion = 1.0;
                shadingModel |= 16;
            }
            _3609 = vec4(metallic_1, specular, max(occlusion, 0.015625), float(shadingModel) * 0.0039215688593685626983642578125);
            if (worldScan)
            {
                vec4 _3680 = _3607;
                _3680.w = _3680.w * input_fade;
                _3607 = _3680;
                vec4 _2312 = _3608;
                vec3 _2315 = _2312.xyz * input_fade;
                vec4 _3684 = _2312;
                _3684.x = _2315.x;
                _3684.y = _2315.y;
                _3684.z = _2315.z;
                _3608 = _3684;
                vec4 _2323 = _3609;
                vec3 _2326 = _2323.xyz * input_fade;
                vec4 _3690 = _2323;
                _3690.x = _2326.x;
                _3690.y = _2326.y;
                _3690.z = _2326.z;
                _3609 = _3690;
            }
            entryPointParam_fragmentMain_baseColour = _3607;
            entryPointParam_fragmentMain_normal = _3608;
            entryPointParam_fragmentMain_material = _3609;
            entryPointParam_fragmentMain_baked = vec4(mixed, 1.0);
        }
    }
}

