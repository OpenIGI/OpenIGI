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
const bool _1569 = (cSamplerDecodes != 0);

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

layout(binding = 0) uniform sampler2D _3795;
layout(binding = 2) uniform sampler2D _3797;
layout(binding = 1) uniform sampler2D _3799;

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
        vec2 _2508 = dFdx(input_diffuseUv);
        vec2 _2511 = dFdy(input_diffuseUv);
        vec2 _752 = fract(input_diffuseUv + vec2(0.397000014781951904296875, 0.612999975681304931640625));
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
            vec2 _768 = primary;
            vec2 metres = input_surfacePosition.xy + _768;
            vec2 p = metres * 0.02454369328916072845458984375;
            float broad = sin(dot(p, vec2(9.0, 13.0))) + (0.62999999523162841796875 * sin(dot(p, vec2(17.0, -7.0))));
            float fine = sin(dot(p, vec2(46.0, 31.0))) + (0.60000002384185791015625 * sin(dot(p, vec2(-27.0, 68.0))));
            if (groundTile)
            {
                vec2 page = input_diffuseUv - vec2(0.00390625);
                vec2 _816 = sin(vec2(dot(p, vec2(3.0, -2.0)), dot(p, vec2(2.0, 5.0)))) * 0.01400000043213367462158203125;
                vec2 primary_1 = page + _816;
                vec2 _2523 = vec2(dot(metres, vec2(3.0, 1.0)), dot(metres, vec2(-1.0, 3.0))) * 0.03125;
                vec2 _2524 = fract(_2523);
                vec2 _2529 = (_2524 * _2524) * (vec2(3.0) - (_2524 * 2.0));
                uvec2 _2535 = uvec2(ivec2(floor(_2523))) & uvec2(7u);
                uvec2 _2539 = (_2535 + uvec2(1u)) & uvec2(7u);
                uint _2540 = _2535.x;
                uint _2541 = _2539.x;
                uvec4 _2548 = uvec4(_2540, _2541, _2540, _2541) + (uvec4(256u) * uvec4(_2535.yy, _2539.yy));
                uvec4 _2553 = (_2548 ^ (_2548 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _2564 = (vec4(((_2553 ^ (_2553 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _2569 = mix(_2564.xz, _2564.yw, vec2(_2529.x));
                float _2573 = mix(_2569.x, _2569.y, _2529.y);
                vec2 _2585 = vec2(dot(metres, vec2(3.0, -2.0)), dot(metres, vec2(2.0, 3.0))) * 0.0625;
                vec2 _2586 = fract(_2585);
                vec2 _2591 = (_2586 * _2586) * (vec2(3.0) - (_2586 * 2.0));
                uvec2 _2597 = uvec2(ivec2(floor(_2585))) & uvec2(15u);
                uvec2 _2601 = (_2597 + uvec2(1u)) & uvec2(15u);
                uint _2602 = _2597.x;
                uint _2603 = _2601.x;
                uvec4 _2610 = uvec4(_2602, _2603, _2602, _2603) + (uvec4(256u) * uvec4(_2597.yy, _2601.yy));
                uvec4 _2615 = (_2610 ^ (_2610 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _2626 = (vec4(((_2615 ^ (_2615 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _2631 = mix(_2626.xz, _2626.yw, vec2(_2591.x));
                float _2635 = mix(_2631.x, _2631.y, _2591.y);
                vec2 _2647 = vec2(dot(metres, vec2(5.0, 3.0)), dot(metres, vec2(-3.0, 5.0))) * 0.125;
                vec2 _2648 = fract(_2647);
                vec2 _2653 = (_2648 * _2648) * (vec2(3.0) - (_2648 * 2.0));
                uvec2 _2659 = uvec2(ivec2(floor(_2647))) & uvec2(31u);
                uvec2 _2663 = (_2659 + uvec2(1u)) & uvec2(31u);
                uint _2664 = _2659.x;
                uint _2665 = _2663.x;
                uvec4 _2672 = uvec4(_2664, _2665, _2664, _2665) + (uvec4(256u) * uvec4(_2659.yy, _2663.yy));
                uvec4 _2677 = (_2672 ^ (_2672 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _2688 = (vec4(((_2677 ^ (_2677 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _2693 = mix(_2688.xz, _2688.yw, vec2(_2653.x));
                float _2697 = mix(_2693.x, _2693.y, _2653.y);
                vec3 modulation_1 = vec3(1.0) + (((vec3(0.14000000059604644775390625, 0.10999999940395355224609375, 0.085000000894069671630859375) * _2573) + (vec3(0.085000000894069671630859375, 0.115000002086162567138671875, 0.12999999523162841796875) * _2635)) + vec3(0.064999997615814208984375 * _2697));
                if (hdLandscape)
                {
                    grainWeight = 0.800000011920928955078125 * (1.0 - smoothstep(0.12999999523162841796875, 1.14999997615814208984375, 512.0 * max(length(_2508), length(_2511))));
                    modulation = modulation_1 + (((vec3(0.12999999523162841796875, 0.07999999821186065673828125, 0.039999999105930328369140625) * _2573) + (vec3(0.070000000298023223876953125, 0.1500000059604644775390625, 0.12999999523162841796875) * _2635)) + vec3(0.119999997317790985107421875 * _2697));
                }
                else
                {
                    grainWeight = 0.0;
                    modulation = modulation_1;
                }
                float _967 = grainWeight;
                primary = primary_1;
                shifted = primary_1 + vec2(0.375, 0.625);
                grainWeight = smoothstep(-1.0, 1.0, ((_2573 + _2635) + (0.540000021457672119140625 * fine)) + (0.3499999940395355224609375 * _2697));
                grainWeight_1 = _967;
                grainUv = (page * 6.0) + _816;
            }
            else
            {
                primary = input_diffuseUv;
                shifted = _752;
                grainWeight = smoothstep(-1.14999997615814208984375, 1.14999997615814208984375, broad + (0.689999997615814208984375 * fine));
                grainWeight_1 = 0.0;
                grainUv = input_diffuseUv;
                modulation = vec3(1.0) + vec3((0.0379999987781047821044921875 * broad) + (0.01200000010430812835693359375 * fine));
            }
        }
        else
        {
            primary = input_diffuseUv;
            shifted = _752;
            grainWeight = 0.0;
            grainWeight_1 = 0.0;
            grainUv = input_diffuseUv;
            modulation = vec3(1.0);
        }
        vec4 diffuse;
        vec4 scanDetail;
        if (worldScan)
        {
            float _1001 = abs(push.normal2.z);
            vec2 _3717 = input_diffuseUv;
            vec2 _2708 = input_surfacePosition.xy + push.normal2.xy;
            vec2 _2710 = _2708 * (_1001 * 0.00390625);
            uint _2698;
            if (_1001 >= 64.0)
            {
                _2698 = 128u;
            }
            else
            {
                _2698 = 32u;
            }
            vec2 _2800 = dFdx(_2710);
            vec2 _2803 = dFdy(_2710);
            float _2717 = length(input_surfacePosition);
            float _2718 = smoothstep(5.0, 27.0, _2717);
            vec3 _3686;
            vec4 _3687;
            if (_2718 >= 1.0)
            {
                vec2 _2721 = _2710 * 0.25;
                vec2 _2722 = _2800 * 0.25;
                vec2 _2723 = _2803 * 0.25;
                uint _2725 = _2698 / 4u;
                vec2 _2811 = _2708 * (float(_2725) * 0.00390625);
                vec2 _2812 = fract(_2811);
                ivec2 _2814 = ivec2(floor(_2811));
                bool _2818 = (_2812.x + _2812.y) > 1.0;
                vec2 _2804;
                if (_2818)
                {
                    _2804 = vec2(1.0) - _2812;
                }
                else
                {
                    _2804 = _2812;
                }
                ivec2 _2805;
                if (_2818)
                {
                    _2805 = _2814 + ivec2(1);
                }
                else
                {
                    _2805 = _2814;
                }
                uvec2 _2918 = uvec2(_2805) & uvec2(_2725 - 1u);
                uint _2924 = (_2918.x + (256u * _2918.y)) + (65536u * _2725);
                uint _2927 = (_2924 ^ (_2924 >> 16u)) * 2146121005u;
                uint _2930 = (_2927 ^ (_2927 >> 15u)) * 2221713035u;
                uint _2932 = _2930 ^ (_2930 >> 16u);
                vec2 _2830 = _2721 + (vec2(float(_2932 & 65535u), float(_2932 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _2945 = uvec2(_2814 + ivec2(1, 0)) & uvec2(_2725 - 1u);
                uint _2951 = (_2945.x + (256u * _2945.y)) + (65536u * _2725);
                uint _2954 = (_2951 ^ (_2951 >> 16u)) * 2146121005u;
                uint _2957 = (_2954 ^ (_2954 >> 15u)) * 2221713035u;
                uint _2959 = _2957 ^ (_2957 >> 16u);
                vec2 _2833 = _2721 + (vec2(float(_2959 & 65535u), float(_2959 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _2972 = uvec2(_2814 + ivec2(0, 1)) & uvec2(_2725 - 1u);
                uint _2978 = (_2972.x + (256u * _2972.y)) + (65536u * _2725);
                uint _2981 = (_2978 ^ (_2978 >> 16u)) * 2146121005u;
                uint _2984 = (_2981 ^ (_2981 >> 15u)) * 2221713035u;
                uint _2986 = _2984 ^ (_2984 >> 16u);
                vec2 _2836 = _2721 + (vec2(float(_2986 & 65535u), float(_2986 >> 16u)) * vec2(1.52587890625e-05));
                if (_2818)
                {
                    _2804 = _2804.yx;
                }
                vec4 _2844 = textureGrad(_3795, _2830, _2722, _2723);
                vec4 _2849 = textureGrad(_3795, _2833, _2722, _2723);
                vec4 _2854 = textureGrad(_3795, _2836, _2722, _2723);
                vec3 _2996 = clamp(vec3((1.0 - _2804.x) - _2804.y, _2804), vec3(0.0), vec3(1.0));
                vec3 _2871 = _2996 * (_2996 * (vec3(0.25) + vec3(_2844.w, _2849.w, _2854.w)));
                vec3 _2878 = _2871 / vec3((_2871.x + _2871.y) + _2871.z);
                float _2881 = _2878.x;
                float _2884 = _2878.y;
                float _2888 = _2878.z;
                _3686 = ((_2844.xyz * _2881) + (_2849.xyz * _2884)) + (_2854.xyz * _2888);
                _3687 = ((textureGrad(_3797, _2830, _2722, _2723) * _2881) + (textureGrad(_3797, _2833, _2722, _2723) * _2884)) + (textureGrad(_3797, _2836, _2722, _2723) * _2888);
            }
            else
            {
                vec2 _3004 = _2708 * (float(_2698) * 0.00390625);
                vec2 _3005 = fract(_3004);
                ivec2 _3007 = ivec2(floor(_3004));
                bool _3011 = (_3005.x + _3005.y) > 1.0;
                vec2 _2997;
                if (_3011)
                {
                    _2997 = vec2(1.0) - _3005;
                }
                else
                {
                    _2997 = _3005;
                }
                ivec2 _2998;
                if (_3011)
                {
                    _2998 = _3007 + ivec2(1);
                }
                else
                {
                    _2998 = _3007;
                }
                uvec2 _3111 = uvec2(_2998) & uvec2(_2698 - 1u);
                uint _3117 = (_3111.x + (256u * _3111.y)) + (65536u * _2698);
                uint _3120 = (_3117 ^ (_3117 >> 16u)) * 2146121005u;
                uint _3123 = (_3120 ^ (_3120 >> 15u)) * 2221713035u;
                uint _3125 = _3123 ^ (_3123 >> 16u);
                vec2 _3023 = _2710 + (vec2(float(_3125 & 65535u), float(_3125 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3138 = uvec2(_3007 + ivec2(1, 0)) & uvec2(_2698 - 1u);
                uint _3144 = (_3138.x + (256u * _3138.y)) + (65536u * _2698);
                uint _3147 = (_3144 ^ (_3144 >> 16u)) * 2146121005u;
                uint _3150 = (_3147 ^ (_3147 >> 15u)) * 2221713035u;
                uint _3152 = _3150 ^ (_3150 >> 16u);
                vec2 _3026 = _2710 + (vec2(float(_3152 & 65535u), float(_3152 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3165 = uvec2(_3007 + ivec2(0, 1)) & uvec2(_2698 - 1u);
                uint _3171 = (_3165.x + (256u * _3165.y)) + (65536u * _2698);
                uint _3174 = (_3171 ^ (_3171 >> 16u)) * 2146121005u;
                uint _3177 = (_3174 ^ (_3174 >> 15u)) * 2221713035u;
                uint _3179 = _3177 ^ (_3177 >> 16u);
                vec2 _3029 = _2710 + (vec2(float(_3179 & 65535u), float(_3179 >> 16u)) * vec2(1.52587890625e-05));
                if (_3011)
                {
                    _2997 = _2997.yx;
                }
                vec4 _3037 = textureGrad(_3795, _3023, _2800, _2803);
                vec4 _3042 = textureGrad(_3795, _3026, _2800, _2803);
                vec4 _3047 = textureGrad(_3795, _3029, _2800, _2803);
                vec3 _3189 = clamp(vec3((1.0 - _2997.x) - _2997.y, _2997), vec3(0.0), vec3(1.0));
                vec3 _3064 = _3189 * (_3189 * (vec3(0.25) + vec3(_3037.w, _3042.w, _3047.w)));
                vec3 _3071 = _3064 / vec3((_3064.x + _3064.y) + _3064.z);
                float _3074 = _3071.x;
                float _3077 = _3071.y;
                float _3081 = _3071.z;
                _3686 = ((_3037.xyz * _3074) + (_3042.xyz * _3077)) + (_3047.xyz * _3081);
                _3687 = ((textureGrad(_3797, _3023, _2800, _2803) * _3074) + (textureGrad(_3797, _3026, _2800, _2803) * _3077)) + (textureGrad(_3797, _3029, _2800, _2803) * _3081);
                if (_2718 > 0.0)
                {
                    vec2 _2732 = _2710 * 0.25;
                    vec2 _2733 = _2800 * 0.25;
                    vec2 _2734 = _2803 * 0.25;
                    uint _2736 = _2698 / 4u;
                    vec2 _3197 = _2708 * (float(_2736) * 0.00390625);
                    vec2 _3198 = fract(_3197);
                    ivec2 _3200 = ivec2(floor(_3197));
                    bool _3204 = (_3198.x + _3198.y) > 1.0;
                    vec2 _3190;
                    if (_3204)
                    {
                        _3190 = vec2(1.0) - _3198;
                    }
                    else
                    {
                        _3190 = _3198;
                    }
                    ivec2 _3191;
                    if (_3204)
                    {
                        _3191 = _3200 + ivec2(1);
                    }
                    else
                    {
                        _3191 = _3200;
                    }
                    uvec2 _3304 = uvec2(_3191) & uvec2(_2736 - 1u);
                    uint _3310 = (_3304.x + (256u * _3304.y)) + (65536u * _2736);
                    uint _3313 = (_3310 ^ (_3310 >> 16u)) * 2146121005u;
                    uint _3316 = (_3313 ^ (_3313 >> 15u)) * 2221713035u;
                    uint _3318 = _3316 ^ (_3316 >> 16u);
                    vec2 _3216 = _2732 + (vec2(float(_3318 & 65535u), float(_3318 >> 16u)) * vec2(1.52587890625e-05));
                    uvec2 _3331 = uvec2(_3200 + ivec2(1, 0)) & uvec2(_2736 - 1u);
                    uint _3337 = (_3331.x + (256u * _3331.y)) + (65536u * _2736);
                    uint _3340 = (_3337 ^ (_3337 >> 16u)) * 2146121005u;
                    uint _3343 = (_3340 ^ (_3340 >> 15u)) * 2221713035u;
                    uint _3345 = _3343 ^ (_3343 >> 16u);
                    vec2 _3219 = _2732 + (vec2(float(_3345 & 65535u), float(_3345 >> 16u)) * vec2(1.52587890625e-05));
                    uvec2 _3358 = uvec2(_3200 + ivec2(0, 1)) & uvec2(_2736 - 1u);
                    uint _3364 = (_3358.x + (256u * _3358.y)) + (65536u * _2736);
                    uint _3367 = (_3364 ^ (_3364 >> 16u)) * 2146121005u;
                    uint _3370 = (_3367 ^ (_3367 >> 15u)) * 2221713035u;
                    uint _3372 = _3370 ^ (_3370 >> 16u);
                    vec2 _3222 = _2732 + (vec2(float(_3372 & 65535u), float(_3372 >> 16u)) * vec2(1.52587890625e-05));
                    if (_3204)
                    {
                        _3190 = _3190.yx;
                    }
                    vec4 _3230 = textureGrad(_3795, _3216, _2733, _2734);
                    vec4 _3235 = textureGrad(_3795, _3219, _2733, _2734);
                    vec4 _3240 = textureGrad(_3795, _3222, _2733, _2734);
                    vec3 _3382 = clamp(vec3((1.0 - _3190.x) - _3190.y, _3190), vec3(0.0), vec3(1.0));
                    vec3 _3257 = _3382 * (_3382 * (vec3(0.25) + vec3(_3230.w, _3235.w, _3240.w)));
                    vec3 _3264 = _3257 / vec3((_3257.x + _3257.y) + _3257.z);
                    float _3267 = _3264.x;
                    float _3270 = _3264.y;
                    float _3274 = _3264.z;
                    _3686 = mix(_3686, ((_3230.xyz * _3267) + (_3235.xyz * _3270)) + (_3240.xyz * _3274), vec3(_2718));
                    _3687 = mix(_3687, ((textureGrad(_3797, _3216, _2733, _2734) * _3267) + (textureGrad(_3797, _3219, _2733, _2734) * _3270)) + (textureGrad(_3797, _3222, _2733, _2734) * _3274), vec4(_2718));
                }
            }
            if (hdLandscape)
            {
                vec3 _2760 = textureGrad(_3799, _3717, dFdx(_3717), dFdy(_3717)).xyz;
                vec3 _2772 = textureLod(_3795, vec2(0.5), 10.0).xyz;
                _3686 = mix(_3686 * mix(vec3(1.0), clamp((mix(textureLod(_3799, _3717, 2.5).xyz, _2760, vec3(0.4000000059604644775390625)) + vec3(0.008000000379979610443115234375)) / (_2772 + vec3(0.008000000379979610443115234375)), vec3(0.119999997317790985107421875), vec3(4.5)), vec3(0.89999997615814208984375)), _2760 * mix(vec3(1.0), clamp((_3686 + vec3(0.0199999995529651641845703125)) / (_2772 + vec3(0.0199999995529651641845703125)), vec3(0.319999992847442626953125), vec3(2.400000095367431640625)), vec3(0.7599999904632568359375)), vec3(smoothstep(3.0, 16.0, _2717)));
            }
            diffuse = vec4(_3686, 1.0);
            scanDetail = _3687;
        }
        else
        {
            diffuse = textureGrad(_3795, primary, _2508, _2511);
            scanDetail = vec4(0.5, 0.5, 1.0, 1.0);
        }
        float amount;
        vec3 mixed;
        if (varyGround)
        {
            vec3 _1384 = vec3(grainWeight);
            vec3 _1385 = mix(diffuse.xyz, textureGrad(_3795, shifted, _2508, _2511).xyz, _1384);
            if (hdLandscape)
            {
                vec3 hd = textureGrad(_3799, input_diffuseUv, _2508, _2511).xyz;
                vec3 broad_1 = textureGrad(_3795, primary, _2508 * 24.0, _2511 * 24.0).xyz;
                if (grainWeight_1 > 0.0)
                {
                    vec2 _1408 = _2508 * 6.0;
                    vec2 _1409 = _2511 * 6.0;
                    mixed = mix(_1385, mix(textureGrad(_3795, grainUv, _1408, _1409).xyz, textureGrad(_3795, grainUv + vec2(0.375, 0.625), _1408, _1409).xyz, _1384), vec3(grainWeight_1));
                }
                else
                {
                    mixed = _1385;
                }
                mixed = max(mix(hd, broad_1, vec3(0.25)) + ((hd - textureGrad(_3799, input_diffuseUv, _2508 * 10.0, _2511 * 10.0).xyz) * 0.3400000035762786865234375), hd * 0.550000011920928955078125) * clamp(1.0 + (mix(3.25, 2.75, grainWeight_1) * (dot(mixed - broad_1, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) / (dot(mixed + broad_1, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) + 0.02500000037252902984619140625))), 0.23000000417232513427734375, 2.5);
            }
            else
            {
                mixed = _1385;
            }
            if (groundTile)
            {
                amount = 1.0 - (0.7799999713897705078125 * smoothstep(0.519999980926513671875, 0.819999992847442626953125, mixed.y));
            }
            else
            {
                amount = 1.0;
            }
            vec3 _1499 = mixed * (vec3(1.0) + ((modulation - vec3(1.0)) * amount));
            vec4 _3767 = diffuse;
            _3767.x = _1499.x;
            _3767.y = _1499.y;
            _3767.z = _1499.z;
            diffuse = _3767;
        }
        float alpha = diffuse.w * input_color.w;
        float _3391 = fwidth(alpha);
        bool authoredTerrain;
        if (push.normal2.w > 0.0)
        {
            authoredTerrain = _3391 > 0.00200000009499490261077880859375;
        }
        else
        {
            authoredTerrain = false;
        }
        if (authoredTerrain)
        {
            if (fract(sin(dot(gl_FragCoord.xy, vec2(12.98980045318603515625, 78.233001708984375)) + push.normal2.w) * 43758.546875) > clamp(((alpha - cAlphaReference) / _3391) + 0.5, 0.0, 1.0))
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
        vec3 _3392;
        if (_1569)
        {
            _3392 = diffuse.xyz;
        }
        else
        {
            _3392 = mix(pow(max((diffuse.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), diffuse.xyz * vec3(0.077399380505084991455078125), step(diffuse.xyz, vec3(0.040449999272823333740234375)));
        }
        vec3 albedo_1 = (_3392 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375)))) * input_fade;
        if (hdLandscape)
        {
            modulation = vec3(1.0);
        }
        else
        {
            vec4 sampled = texture(_3799, input_lightmapUv);
            vec3 _1615 = sampled.xyz;
            vec3 _3424;
            if (_1569)
            {
                _3424 = _1615;
            }
            else
            {
                _3424 = mix(pow(max((_1615 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1615 * vec3(0.077399380505084991455078125), step(_1615, vec3(0.040449999272823333740234375)));
            }
            modulation = _3424;
        }
        vec4 _3702;
        vec4 _3703;
        vec4 _3704;
        if (push.normal0.w > 3.5)
        {
            _3702 = vec4(0.0);
            _3703 = vec4(0.0);
            _3704 = vec4(0.0);
            vec3 _3444;
            if (_1569)
            {
                _3444 = diffuse.xyz;
            }
            else
            {
                _3444 = mix(pow(max((diffuse.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), diffuse.xyz * vec3(0.077399380505084991455078125), step(diffuse.xyz, vec3(0.040449999272823333740234375)));
            }
            entryPointParam_fragmentMain_baseColour = _3702;
            entryPointParam_fragmentMain_normal = _3703;
            entryPointParam_fragmentMain_material = _3704;
            entryPointParam_fragmentMain_baked = vec4(_3444 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375))), 1.0);
        }
        else
        {
            vec3 albedo;
            if (push.normal0.w > 2.5)
            {
                vec4 sampled_1 = texture(_3799, input_lightmapUv);
                vec3 _1670 = sampled_1.xyz;
                vec3 _3476;
                if (_1569)
                {
                    _3476 = _1670;
                }
                else
                {
                    _3476 = mix(pow(max((_1670 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1670 * vec3(0.077399380505084991455078125), step(_1670, vec3(0.040449999272823333740234375)));
                }
                mixed = vec3(push.material.w, push.material.w, push.material.w);
                albedo = albedo_1 * _3476;
            }
            else
            {
                mixed = modulation * push.material.w;
                albedo = albedo_1;
            }
            vec3 _1687 = normalize(input_worldNormal);
            bool porous = push.normal0.w <= (-3.0);
            if (porous)
            {
                albedo *= ((-3.0) - push.normal0.w);
            }
            if (push.normal0.w > 0.5)
            {
                authoredTerrain = push.normal0.w < 2.5;
            }
            else
            {
                authoredTerrain = false;
            }
            if (authoredTerrain)
            {
                authoredTerrain = push.material.x < 0.0;
            }
            else
            {
                authoredTerrain = false;
            }
            bool authored;
            if (push.normal0.w < (-1.5))
            {
                authored = !porous;
            }
            else
            {
                authored = false;
            }
            if (authored)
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
            bool maskedFixture;
            if (!authoredTerrain)
            {
                maskedFixture = push.material.x < 0.0;
            }
            else
            {
                maskedFixture = false;
            }
            if (maskedFixture)
            {
                maskedFixture = push.material.z > 0.0;
            }
            else
            {
                maskedFixture = false;
            }
            bool emits;
            if (maskedFixture)
            {
                emits = !authored;
            }
            else
            {
                emits = false;
            }
            float metallic;
            if (emits)
            {
                uint finish = uint(push.normal0.w * 131072.0);
                amount = float(finish & 255u) * 0.0039215688593685626983642578125;
                metallic = float((finish >> 8u) & 255u) * 0.0039215688593685626983642578125;
            }
            else
            {
                amount = push.material.x;
                metallic = push.material.y;
            }
            float detailStrength;
            if (authored)
            {
                detailStrength = 1.0;
            }
            else
            {
                detailStrength = frame.surface.x;
            }
            float occlusion;
            vec3 mapped;
            if (detailStrength > 0.0)
            {
                vec4 detail;
                if (worldScan)
                {
                    detail = scanDetail;
                }
                else
                {
                    detail = textureGrad(_3797, primary, _2508, _2511);
                }
                if (varyGround)
                {
                    vec4 _1838 = vec4(grainWeight);
                    vec4 _1839 = detail;
                    vec4 _1840 = mix(_1839, textureGrad(_3797, shifted, _2508, _2511), _1838);
                    if (grainWeight_1 > 0.0)
                    {
                        vec2 _1844 = _2508 * 6.0;
                        vec2 _1845 = _2511 * 6.0;
                        detail = mix(_1840, mix(textureGrad(_3797, grainUv, _1844, _1845), textureGrad(_3797, grainUv + vec2(0.375, 0.625), _1844, _1845), _1838), vec4(grainWeight_1));
                    }
                    else
                    {
                        detail = _1840;
                    }
                }
                vec3 _1873 = vec3((detail.xy * 2.0) - vec2(1.0), 0.0);
                vec2 _1876 = _1873.xy;
                _1873.z = sqrt(max(1.0 - dot(_1876, _1876), 0.0));
                vec3 tangentNormal = _1873;
                if (worldScan)
                {
                    primary = input_surfacePosition.xy;
                }
                else
                {
                    primary = input_diffuseUv;
                }
                vec2 _3528 = dFdx(primary);
                vec2 _3531 = dFdy(primary);
                vec3 _3501 = cross(dFdy(input_surfacePosition), _1687);
                vec3 _3502 = cross(_1687, dFdx(input_surfacePosition));
                vec3 _3507 = (_3501 * _3528.x) + (_3502 * _3531.x);
                vec3 _3512 = (_3501 * _3528.y) + (_3502 * _3531.y);
                float _3517 = inversesqrt(max(max(dot(_3507, _3507), dot(_3512, _3512)), 9.9999999392252902907785028219223e-09));
                vec3 tangentAxis = _3507 * _3517;
                vec3 bitangentAxis = _3512 * _3517;
                if (authored)
                {
                    vec3 _1941 = tangentAxis;
                    float _1943 = dot(_1941, _1941);
                    float _1946 = dot(bitangentAxis, bitangentAxis);
                    vec2 _1955 = inversesqrt(max(vec2(_1943, _1946), vec2(max(1.000000016862383526387164645044e-16, max(_1943, _1946) * 9.9999999747524270787835121154785e-07))));
                    tangentAxis = _1941 * _1955.x;
                    bitangentAxis *= _1955.y;
                }
                vec3 lateral = (tangentAxis * tangentNormal.x) + (bitangentAxis * tangentNormal.y);
                if (groundTile)
                {
                    mapped = _1687 + (lateral * (inversesqrt(max((tangentNormal.z * tangentNormal.z) + (9.0 * dot(lateral, lateral)), 9.9999999747524270787835121154785e-07)) * push.material.y));
                }
                else
                {
                    mapped = lateral + (_1687 * tangentNormal.z);
                }
                if (authored)
                {
                    grainWeight = clamp(detail.z, 0.0199999995529651641845703125, 1.0);
                }
                else
                {
                    grainWeight = clamp(amount * mix(1.0, detail.z * 2.0, clamp(frame.surface.x, 0.0, 1.0)), 0.0199999995529651641845703125, 1.0);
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
                    }
                }
                amount = grainWeight;
                mapped = normalize(mix(_1687, mapped, vec3(detailStrength)));
            }
            else
            {
                mapped = _1687;
                occlusion = 1.0;
            }
            if (porous)
            {
                amount = max(amount, push.material.x);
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
                    amount = min(amount * mix(1.0, frame.surface.y, smoothstep(0.550000011920928955078125, 0.85000002384185791015625, clamp(mapped.z, 0.0, 1.0))), 1.0);
                }
            }
            vec3 _3534 = dFdx(mapped);
            vec3 _3537 = dFdy(mapped);
            float _2105 = amount;
            float _2113 = sqrt(min(1.0, (_2105 * _2105) + min((dot(_3534, _3534) + dot(_3537, _3537)) * 0.5, 0.180000007152557373046875)));
            _3702 = vec4(albedo, occlusion);
            _3703 = vec4((normalize(mapped) * 0.5) + vec3(0.5), 0.0);
            if (maskedFixture)
            {
                uint lo = uint((-1.0) - push.material.x);
                uint hi = uint(push.material.y);
                float _3552 = float(lo & 255u);
                vec3 _3545 = vec3(_3552, float((lo >> 8u) & 255u), float(lo >> 16u));
                float _3560 = float(hi & 255u);
                vec3 _3546 = vec3(_3560, float((hi >> 8u) & 255u), float(hi >> 16u));
                bool _3567 = _3552 > _3560;
                if (_3567)
                {
                    vec3 _3569 = _3545;
                    vec3 _3572 = _3546;
                    vec3 _3776 = _3569;
                    _3776.x = _3572.x;
                    _3545 = _3776;
                    _3572.x = _3569.x;
                    _3546 = _3572;
                }
                vec3 _3547;
                if (_3567)
                {
                    _3547 = input_diffuseUv.yxx;
                }
                else
                {
                    _3547 = input_diffuseUv.xyy;
                }
                vec3 _3583 = fract(_3547) * 255.0;
                float _3584 = _3583.x;
                bool _3548;
                if (_3584 >= _3545.x)
                {
                    _3548 = _3584 <= _3546.x;
                }
                else
                {
                    _3548 = false;
                }
                if (_3548)
                {
                    float _3596 = _3583.y;
                    if (_3596 >= _3545.y)
                    {
                        _3548 = _3596 <= _3546.y;
                    }
                    else
                    {
                        _3548 = false;
                    }
                    if (_3548)
                    {
                        _3548 = true;
                    }
                    else
                    {
                        float _3609 = _3583.z;
                        if (_3609 >= _3545.z)
                        {
                            _3548 = _3609 <= _3546.z;
                        }
                        else
                        {
                            _3548 = false;
                        }
                    }
                }
                else
                {
                    _3548 = false;
                }
                emits = _3548;
            }
            else
            {
                emits = push.material.z > 0.0;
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
                    grainWeight_1 = _2113;
                }
                else
                {
                    grainWeight_1 = 1.0;
                }
                specular = grainWeight;
                amount = grainWeight_1;
                shadingModel |= 32;
            }
            else
            {
                specular = grainWeight;
                amount = _2113;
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
                metallic = 0.0;
                specular = 0.0;
                amount = 1.0;
                shadingModel |= 16;
            }
            _3704 = vec4(metallic, specular, max(amount, 0.015625), float(shadingModel) * 0.0039215688593685626983642578125);
            if (worldScan)
            {
                vec4 _3779 = _3702;
                _3779.w = _3779.w * input_fade;
                _3702 = _3779;
                vec4 _2376 = _3703;
                vec3 _2379 = _2376.xyz * input_fade;
                vec4 _3783 = _2376;
                _3783.x = _2379.x;
                _3783.y = _2379.y;
                _3783.z = _2379.z;
                _3703 = _3783;
                vec4 _2387 = _3704;
                vec3 _2390 = _2387.xyz * input_fade;
                vec4 _3789 = _2387;
                _3789.x = _2390.x;
                _3789.y = _2390.y;
                _3789.z = _2390.z;
                _3704 = _3789;
            }
            entryPointParam_fragmentMain_baseColour = _3702;
            entryPointParam_fragmentMain_normal = _3703;
            entryPointParam_fragmentMain_material = _3704;
            entryPointParam_fragmentMain_baked = vec4(mixed, 1.0);
        }
    }
}

