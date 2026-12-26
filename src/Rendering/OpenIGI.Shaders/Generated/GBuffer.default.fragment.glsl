#version 430

#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _447 = (cClipYDown != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_0
#define SPIRV_CROSS_CONSTANT_ID_0 0.501960813999176025390625
#endif
const float cAlphaReference = SPIRV_CROSS_CONSTANT_ID_0;
#ifndef SPIRV_CROSS_CONSTANT_ID_66
#define SPIRV_CROSS_CONSTANT_ID_66 0
#endif
const int cSamplerDecodes = SPIRV_CROSS_CONSTANT_ID_66;
const bool _1792 = (cSamplerDecodes != 0);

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

layout(binding = 0) uniform sampler2D _4296;
layout(binding = 2) uniform sampler2D _4298;
layout(binding = 1) uniform sampler2D _4300;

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
        bool tiledMesh;
        if (push.normal0.w == (-2.0))
        {
            tiledMesh = push.material.y <= (-65.0);
        }
        else
        {
            tiledMesh = false;
        }
        vec2 _2995 = dFdx(input_diffuseUv);
        vec2 _2998 = dFdy(input_diffuseUv);
        vec2 _985 = fract(input_diffuseUv + vec2(0.397000014781951904296875, 0.612999975681304931640625));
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
            vec2 _1001 = primary;
            vec2 metres = input_surfacePosition.xy + _1001;
            vec2 p = metres * 0.02454369328916072845458984375;
            float broad = sin(dot(p, vec2(9.0, 13.0))) + (0.62999999523162841796875 * sin(dot(p, vec2(17.0, -7.0))));
            float fine = sin(dot(p, vec2(46.0, 31.0))) + (0.60000002384185791015625 * sin(dot(p, vec2(-27.0, 68.0))));
            if (groundTile)
            {
                vec2 page = input_diffuseUv - vec2(0.00390625);
                vec2 _1048 = sin(vec2(dot(p, vec2(3.0, -2.0)), dot(p, vec2(2.0, 5.0)))) * 0.01400000043213367462158203125;
                vec2 primary_1 = page + _1048;
                vec2 _3010 = vec2(dot(metres, vec2(3.0, 1.0)), dot(metres, vec2(-1.0, 3.0))) * 0.03125;
                vec2 _3011 = fract(_3010);
                vec2 _3016 = (_3011 * _3011) * (vec2(3.0) - (_3011 * 2.0));
                uvec2 _3022 = uvec2(ivec2(floor(_3010))) & uvec2(7u);
                uvec2 _3026 = (_3022 + uvec2(1u)) & uvec2(7u);
                uint _3027 = _3022.x;
                uint _3028 = _3026.x;
                uvec4 _3035 = uvec4(_3027, _3028, _3027, _3028) + (uvec4(256u) * uvec4(_3022.yy, _3026.yy));
                uvec4 _3040 = (_3035 ^ (_3035 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _3051 = (vec4(((_3040 ^ (_3040 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _3056 = mix(_3051.xz, _3051.yw, vec2(_3016.x));
                float _3060 = mix(_3056.x, _3056.y, _3016.y);
                vec2 _3072 = vec2(dot(metres, vec2(3.0, -2.0)), dot(metres, vec2(2.0, 3.0))) * 0.0625;
                vec2 _3073 = fract(_3072);
                vec2 _3078 = (_3073 * _3073) * (vec2(3.0) - (_3073 * 2.0));
                uvec2 _3084 = uvec2(ivec2(floor(_3072))) & uvec2(15u);
                uvec2 _3088 = (_3084 + uvec2(1u)) & uvec2(15u);
                uint _3089 = _3084.x;
                uint _3090 = _3088.x;
                uvec4 _3097 = uvec4(_3089, _3090, _3089, _3090) + (uvec4(256u) * uvec4(_3084.yy, _3088.yy));
                uvec4 _3102 = (_3097 ^ (_3097 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _3113 = (vec4(((_3102 ^ (_3102 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _3118 = mix(_3113.xz, _3113.yw, vec2(_3078.x));
                float _3122 = mix(_3118.x, _3118.y, _3078.y);
                vec2 _3134 = vec2(dot(metres, vec2(5.0, 3.0)), dot(metres, vec2(-3.0, 5.0))) * 0.125;
                vec2 _3135 = fract(_3134);
                vec2 _3140 = (_3135 * _3135) * (vec2(3.0) - (_3135 * 2.0));
                uvec2 _3146 = uvec2(ivec2(floor(_3134))) & uvec2(31u);
                uvec2 _3150 = (_3146 + uvec2(1u)) & uvec2(31u);
                uint _3151 = _3146.x;
                uint _3152 = _3150.x;
                uvec4 _3159 = uvec4(_3151, _3152, _3151, _3152) + (uvec4(256u) * uvec4(_3146.yy, _3150.yy));
                uvec4 _3164 = (_3159 ^ (_3159 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _3175 = (vec4(((_3164 ^ (_3164 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _3180 = mix(_3175.xz, _3175.yw, vec2(_3140.x));
                float _3184 = mix(_3180.x, _3180.y, _3140.y);
                vec3 modulation_1 = vec3(1.0) + (((vec3(0.14000000059604644775390625, 0.10999999940395355224609375, 0.085000000894069671630859375) * _3060) + (vec3(0.085000000894069671630859375, 0.115000002086162567138671875, 0.12999999523162841796875) * _3122)) + vec3(0.064999997615814208984375 * _3184));
                if (hdLandscape)
                {
                    grainWeight = 0.800000011920928955078125 * (1.0 - smoothstep(0.12999999523162841796875, 1.14999997615814208984375, 512.0 * max(length(_2995), length(_2998))));
                    modulation = modulation_1 + (((vec3(0.12999999523162841796875, 0.07999999821186065673828125, 0.039999999105930328369140625) * _3060) + (vec3(0.070000000298023223876953125, 0.1500000059604644775390625, 0.12999999523162841796875) * _3122)) + vec3(0.119999997317790985107421875 * _3184));
                }
                else
                {
                    grainWeight = 0.0;
                    modulation = modulation_1;
                }
                float _1194 = grainWeight;
                primary = primary_1;
                shifted = primary_1 + vec2(0.375, 0.625);
                grainWeight = smoothstep(-1.0, 1.0, ((_3060 + _3122) + (0.540000021457672119140625 * fine)) + (0.3499999940395355224609375 * _3184));
                grainWeight_1 = _1194;
                grainUv = (page * 6.0) + _1048;
            }
            else
            {
                primary = input_diffuseUv;
                shifted = _985;
                grainWeight = smoothstep(-1.14999997615814208984375, 1.14999997615814208984375, broad + (0.689999997615814208984375 * fine));
                grainWeight_1 = 0.0;
                grainUv = input_diffuseUv;
                modulation = vec3(1.0) + vec3((0.0379999987781047821044921875 * broad) + (0.01200000010430812835693359375 * fine));
            }
        }
        else
        {
            primary = input_diffuseUv;
            shifted = _985;
            grainWeight = 0.0;
            grainWeight_1 = 0.0;
            grainUv = input_diffuseUv;
            modulation = vec3(1.0);
        }
        vec4 diffuse;
        vec4 scanDetail;
        if (worldScan)
        {
            float _1227 = abs(push.normal2.z);
            vec2 _4204 = input_diffuseUv;
            vec2 _3195 = input_surfacePosition.xy + push.normal2.xy;
            vec2 _3197 = _3195 * (_1227 * 0.00390625);
            uint _3185;
            if (_1227 >= 64.0)
            {
                _3185 = 128u;
            }
            else
            {
                _3185 = 32u;
            }
            vec2 _3287 = dFdx(_3197);
            vec2 _3290 = dFdy(_3197);
            float _3204 = length(input_surfacePosition);
            float _3205 = smoothstep(5.0, 27.0, _3204);
            vec3 _4173;
            vec4 _4174;
            if (_3205 >= 1.0)
            {
                vec2 _3208 = _3197 * 0.25;
                vec2 _3209 = _3287 * 0.25;
                vec2 _3210 = _3290 * 0.25;
                uint _3212 = _3185 / 4u;
                vec2 _3298 = _3195 * (float(_3212) * 0.00390625);
                vec2 _3299 = fract(_3298);
                ivec2 _3301 = ivec2(floor(_3298));
                bool _3305 = (_3299.x + _3299.y) > 1.0;
                vec2 _3291;
                if (_3305)
                {
                    _3291 = vec2(1.0) - _3299;
                }
                else
                {
                    _3291 = _3299;
                }
                ivec2 _3292;
                if (_3305)
                {
                    _3292 = _3301 + ivec2(1);
                }
                else
                {
                    _3292 = _3301;
                }
                uvec2 _3405 = uvec2(_3292) & uvec2(_3212 - 1u);
                uint _3411 = (_3405.x + (256u * _3405.y)) + (65536u * _3212);
                uint _3414 = (_3411 ^ (_3411 >> 16u)) * 2146121005u;
                uint _3417 = (_3414 ^ (_3414 >> 15u)) * 2221713035u;
                uint _3419 = _3417 ^ (_3417 >> 16u);
                vec2 _3317 = _3208 + (vec2(float(_3419 & 65535u), float(_3419 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3432 = uvec2(_3301 + ivec2(1, 0)) & uvec2(_3212 - 1u);
                uint _3438 = (_3432.x + (256u * _3432.y)) + (65536u * _3212);
                uint _3441 = (_3438 ^ (_3438 >> 16u)) * 2146121005u;
                uint _3444 = (_3441 ^ (_3441 >> 15u)) * 2221713035u;
                uint _3446 = _3444 ^ (_3444 >> 16u);
                vec2 _3320 = _3208 + (vec2(float(_3446 & 65535u), float(_3446 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3459 = uvec2(_3301 + ivec2(0, 1)) & uvec2(_3212 - 1u);
                uint _3465 = (_3459.x + (256u * _3459.y)) + (65536u * _3212);
                uint _3468 = (_3465 ^ (_3465 >> 16u)) * 2146121005u;
                uint _3471 = (_3468 ^ (_3468 >> 15u)) * 2221713035u;
                uint _3473 = _3471 ^ (_3471 >> 16u);
                vec2 _3323 = _3208 + (vec2(float(_3473 & 65535u), float(_3473 >> 16u)) * vec2(1.52587890625e-05));
                if (_3305)
                {
                    _3291 = _3291.yx;
                }
                vec4 _3331 = textureGrad(_4296, _3317, _3209, _3210);
                vec4 _3336 = textureGrad(_4296, _3320, _3209, _3210);
                vec4 _3341 = textureGrad(_4296, _3323, _3209, _3210);
                vec3 _3483 = clamp(vec3((1.0 - _3291.x) - _3291.y, _3291), vec3(0.0), vec3(1.0));
                vec3 _3358 = _3483 * (_3483 * (vec3(0.25) + vec3(_3331.w, _3336.w, _3341.w)));
                vec3 _3365 = _3358 / vec3((_3358.x + _3358.y) + _3358.z);
                float _3368 = _3365.x;
                float _3371 = _3365.y;
                float _3375 = _3365.z;
                _4173 = ((_3331.xyz * _3368) + (_3336.xyz * _3371)) + (_3341.xyz * _3375);
                _4174 = ((textureGrad(_4298, _3317, _3209, _3210) * _3368) + (textureGrad(_4298, _3320, _3209, _3210) * _3371)) + (textureGrad(_4298, _3323, _3209, _3210) * _3375);
            }
            else
            {
                vec2 _3491 = _3195 * (float(_3185) * 0.00390625);
                vec2 _3492 = fract(_3491);
                ivec2 _3494 = ivec2(floor(_3491));
                bool _3498 = (_3492.x + _3492.y) > 1.0;
                vec2 _3484;
                if (_3498)
                {
                    _3484 = vec2(1.0) - _3492;
                }
                else
                {
                    _3484 = _3492;
                }
                ivec2 _3485;
                if (_3498)
                {
                    _3485 = _3494 + ivec2(1);
                }
                else
                {
                    _3485 = _3494;
                }
                uvec2 _3598 = uvec2(_3485) & uvec2(_3185 - 1u);
                uint _3604 = (_3598.x + (256u * _3598.y)) + (65536u * _3185);
                uint _3607 = (_3604 ^ (_3604 >> 16u)) * 2146121005u;
                uint _3610 = (_3607 ^ (_3607 >> 15u)) * 2221713035u;
                uint _3612 = _3610 ^ (_3610 >> 16u);
                vec2 _3510 = _3197 + (vec2(float(_3612 & 65535u), float(_3612 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3625 = uvec2(_3494 + ivec2(1, 0)) & uvec2(_3185 - 1u);
                uint _3631 = (_3625.x + (256u * _3625.y)) + (65536u * _3185);
                uint _3634 = (_3631 ^ (_3631 >> 16u)) * 2146121005u;
                uint _3637 = (_3634 ^ (_3634 >> 15u)) * 2221713035u;
                uint _3639 = _3637 ^ (_3637 >> 16u);
                vec2 _3513 = _3197 + (vec2(float(_3639 & 65535u), float(_3639 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3652 = uvec2(_3494 + ivec2(0, 1)) & uvec2(_3185 - 1u);
                uint _3658 = (_3652.x + (256u * _3652.y)) + (65536u * _3185);
                uint _3661 = (_3658 ^ (_3658 >> 16u)) * 2146121005u;
                uint _3664 = (_3661 ^ (_3661 >> 15u)) * 2221713035u;
                uint _3666 = _3664 ^ (_3664 >> 16u);
                vec2 _3516 = _3197 + (vec2(float(_3666 & 65535u), float(_3666 >> 16u)) * vec2(1.52587890625e-05));
                if (_3498)
                {
                    _3484 = _3484.yx;
                }
                vec4 _3524 = textureGrad(_4296, _3510, _3287, _3290);
                vec4 _3529 = textureGrad(_4296, _3513, _3287, _3290);
                vec4 _3534 = textureGrad(_4296, _3516, _3287, _3290);
                vec3 _3676 = clamp(vec3((1.0 - _3484.x) - _3484.y, _3484), vec3(0.0), vec3(1.0));
                vec3 _3551 = _3676 * (_3676 * (vec3(0.25) + vec3(_3524.w, _3529.w, _3534.w)));
                vec3 _3558 = _3551 / vec3((_3551.x + _3551.y) + _3551.z);
                float _3561 = _3558.x;
                float _3564 = _3558.y;
                float _3568 = _3558.z;
                _4173 = ((_3524.xyz * _3561) + (_3529.xyz * _3564)) + (_3534.xyz * _3568);
                _4174 = ((textureGrad(_4298, _3510, _3287, _3290) * _3561) + (textureGrad(_4298, _3513, _3287, _3290) * _3564)) + (textureGrad(_4298, _3516, _3287, _3290) * _3568);
                if (_3205 > 0.0)
                {
                    vec2 _3219 = _3197 * 0.25;
                    vec2 _3220 = _3287 * 0.25;
                    vec2 _3221 = _3290 * 0.25;
                    uint _3223 = _3185 / 4u;
                    vec2 _3684 = _3195 * (float(_3223) * 0.00390625);
                    vec2 _3685 = fract(_3684);
                    ivec2 _3687 = ivec2(floor(_3684));
                    bool _3691 = (_3685.x + _3685.y) > 1.0;
                    vec2 _3677;
                    if (_3691)
                    {
                        _3677 = vec2(1.0) - _3685;
                    }
                    else
                    {
                        _3677 = _3685;
                    }
                    ivec2 _3678;
                    if (_3691)
                    {
                        _3678 = _3687 + ivec2(1);
                    }
                    else
                    {
                        _3678 = _3687;
                    }
                    uvec2 _3791 = uvec2(_3678) & uvec2(_3223 - 1u);
                    uint _3797 = (_3791.x + (256u * _3791.y)) + (65536u * _3223);
                    uint _3800 = (_3797 ^ (_3797 >> 16u)) * 2146121005u;
                    uint _3803 = (_3800 ^ (_3800 >> 15u)) * 2221713035u;
                    uint _3805 = _3803 ^ (_3803 >> 16u);
                    vec2 _3703 = _3219 + (vec2(float(_3805 & 65535u), float(_3805 >> 16u)) * vec2(1.52587890625e-05));
                    uvec2 _3818 = uvec2(_3687 + ivec2(1, 0)) & uvec2(_3223 - 1u);
                    uint _3824 = (_3818.x + (256u * _3818.y)) + (65536u * _3223);
                    uint _3827 = (_3824 ^ (_3824 >> 16u)) * 2146121005u;
                    uint _3830 = (_3827 ^ (_3827 >> 15u)) * 2221713035u;
                    uint _3832 = _3830 ^ (_3830 >> 16u);
                    vec2 _3706 = _3219 + (vec2(float(_3832 & 65535u), float(_3832 >> 16u)) * vec2(1.52587890625e-05));
                    uvec2 _3845 = uvec2(_3687 + ivec2(0, 1)) & uvec2(_3223 - 1u);
                    uint _3851 = (_3845.x + (256u * _3845.y)) + (65536u * _3223);
                    uint _3854 = (_3851 ^ (_3851 >> 16u)) * 2146121005u;
                    uint _3857 = (_3854 ^ (_3854 >> 15u)) * 2221713035u;
                    uint _3859 = _3857 ^ (_3857 >> 16u);
                    vec2 _3709 = _3219 + (vec2(float(_3859 & 65535u), float(_3859 >> 16u)) * vec2(1.52587890625e-05));
                    if (_3691)
                    {
                        _3677 = _3677.yx;
                    }
                    vec4 _3717 = textureGrad(_4296, _3703, _3220, _3221);
                    vec4 _3722 = textureGrad(_4296, _3706, _3220, _3221);
                    vec4 _3727 = textureGrad(_4296, _3709, _3220, _3221);
                    vec3 _3869 = clamp(vec3((1.0 - _3677.x) - _3677.y, _3677), vec3(0.0), vec3(1.0));
                    vec3 _3744 = _3869 * (_3869 * (vec3(0.25) + vec3(_3717.w, _3722.w, _3727.w)));
                    vec3 _3751 = _3744 / vec3((_3744.x + _3744.y) + _3744.z);
                    float _3754 = _3751.x;
                    float _3757 = _3751.y;
                    float _3761 = _3751.z;
                    _4173 = mix(_4173, ((_3717.xyz * _3754) + (_3722.xyz * _3757)) + (_3727.xyz * _3761), vec3(_3205));
                    _4174 = mix(_4174, ((textureGrad(_4298, _3703, _3220, _3221) * _3754) + (textureGrad(_4298, _3706, _3220, _3221) * _3757)) + (textureGrad(_4298, _3709, _3220, _3221) * _3761), vec4(_3205));
                }
            }
            if (hdLandscape)
            {
                vec3 _3247 = textureGrad(_4300, _4204, dFdx(_4204), dFdy(_4204)).xyz;
                vec3 _3259 = textureLod(_4296, vec2(0.5), 10.0).xyz;
                _4173 = mix(_4173 * mix(vec3(1.0), clamp((mix(textureLod(_4300, _4204, 2.5).xyz, _3247, vec3(0.4000000059604644775390625)) + vec3(0.008000000379979610443115234375)) / (_3259 + vec3(0.008000000379979610443115234375)), vec3(0.119999997317790985107421875), vec3(4.5)), vec3(0.89999997615814208984375)), _3247 * mix(vec3(1.0), clamp((_4173 + vec3(0.0199999995529651641845703125)) / (_3259 + vec3(0.0199999995529651641845703125)), vec3(0.319999992847442626953125), vec3(2.400000095367431640625)), vec3(0.7599999904632568359375)), vec3(smoothstep(3.0, 16.0, _3204)));
            }
            diffuse = vec4(_4173, 1.0);
            scanDetail = _4174;
        }
        else
        {
            diffuse = textureGrad(_4296, primary, _2995, _2998);
            scanDetail = vec4(0.5, 0.5, 1.0, 1.0);
        }
        float amount;
        vec3 mixed;
        if (varyGround)
        {
            vec3 _1607 = vec3(grainWeight);
            vec3 _1608 = mix(diffuse.xyz, textureGrad(_4296, shifted, _2995, _2998).xyz, _1607);
            if (hdLandscape)
            {
                vec3 hd = textureGrad(_4300, input_diffuseUv, _2995, _2998).xyz;
                vec3 broad_1 = textureGrad(_4296, primary, _2995 * 24.0, _2998 * 24.0).xyz;
                if (grainWeight_1 > 0.0)
                {
                    vec2 _1631 = _2995 * 6.0;
                    vec2 _1632 = _2998 * 6.0;
                    mixed = mix(_1608, mix(textureGrad(_4296, grainUv, _1631, _1632).xyz, textureGrad(_4296, grainUv + vec2(0.375, 0.625), _1631, _1632).xyz, _1607), vec3(grainWeight_1));
                }
                else
                {
                    mixed = _1608;
                }
                mixed = max(mix(hd, broad_1, vec3(0.25)) + ((hd - textureGrad(_4300, input_diffuseUv, _2995 * 10.0, _2998 * 10.0).xyz) * 0.3400000035762786865234375), hd * 0.550000011920928955078125) * clamp(1.0 + (mix(3.25, 2.75, grainWeight_1) * (dot(mixed - broad_1, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) / (dot(mixed + broad_1, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) + 0.02500000037252902984619140625))), 0.23000000417232513427734375, 2.5);
            }
            else
            {
                mixed = _1608;
            }
            if (groundTile)
            {
                amount = 1.0 - (0.7799999713897705078125 * smoothstep(0.519999980926513671875, 0.819999992847442626953125, mixed.y));
            }
            else
            {
                amount = 1.0;
            }
            vec3 _1722 = mixed * (vec3(1.0) + ((modulation - vec3(1.0)) * amount));
            vec4 _4266 = diffuse;
            _4266.x = _1722.x;
            _4266.y = _1722.y;
            _4266.z = _1722.z;
            diffuse = _4266;
        }
        float alpha = diffuse.w * input_color.w;
        float _3878 = fwidth(alpha);
        bool authoredTerrain;
        if (push.normal2.w > 0.0)
        {
            authoredTerrain = _3878 > 0.00200000009499490261077880859375;
        }
        else
        {
            authoredTerrain = false;
        }
        if (authoredTerrain)
        {
            if (fract(sin(dot(gl_FragCoord.xy, vec2(12.98980045318603515625, 78.233001708984375)) + push.normal2.w) * 43758.546875) > clamp(((alpha - cAlphaReference) / _3878) + 0.5, 0.0, 1.0))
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
        vec3 _3879;
        if (_1792)
        {
            _3879 = diffuse.xyz;
        }
        else
        {
            _3879 = mix(pow(max((diffuse.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), diffuse.xyz * vec3(0.077399380505084991455078125), step(diffuse.xyz, vec3(0.040449999272823333740234375)));
        }
        vec3 albedo_1 = (_3879 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375)))) * input_fade;
        if (hdLandscape)
        {
            modulation = vec3(1.0);
        }
        else
        {
            vec4 sampled = texture(_4300, input_lightmapUv);
            vec3 _1838 = sampled.xyz;
            vec3 _3911;
            if (_1792)
            {
                _3911 = _1838;
            }
            else
            {
                _3911 = mix(pow(max((_1838 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1838 * vec3(0.077399380505084991455078125), step(_1838, vec3(0.040449999272823333740234375)));
            }
            modulation = _3911;
        }
        vec4 _4189;
        vec4 _4190;
        vec4 _4191;
        if (push.normal0.w > 3.5)
        {
            _4189 = vec4(0.0);
            _4190 = vec4(0.0);
            _4191 = vec4(0.0);
            vec3 _3931;
            if (_1792)
            {
                _3931 = diffuse.xyz;
            }
            else
            {
                _3931 = mix(pow(max((diffuse.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), diffuse.xyz * vec3(0.077399380505084991455078125), step(diffuse.xyz, vec3(0.040449999272823333740234375)));
            }
            entryPointParam_fragmentMain_baseColour = _4189;
            entryPointParam_fragmentMain_normal = _4190;
            entryPointParam_fragmentMain_material = _4191;
            entryPointParam_fragmentMain_baked = vec4(_3931 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375))), 1.0);
        }
        else
        {
            vec3 albedo;
            if (push.normal0.w > 2.5)
            {
                vec4 sampled_1 = texture(_4300, input_lightmapUv);
                vec3 _1893 = sampled_1.xyz;
                vec3 _3963;
                if (_1792)
                {
                    _3963 = _1893;
                }
                else
                {
                    _3963 = mix(pow(max((_1893 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1893 * vec3(0.077399380505084991455078125), step(_1893, vec3(0.040449999272823333740234375)));
                }
                mixed = vec3(push.material.w, push.material.w, push.material.w);
                albedo = albedo_1 * _3963;
            }
            else
            {
                mixed = modulation * push.material.w;
                albedo = albedo_1;
            }
            vec3 _1910 = normalize(input_worldNormal);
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
            bool foliage = push.normal0.w == (-1.25);
            bool matte;
            if (foliage)
            {
                matte = true;
            }
            else
            {
                matte = push.normal0.w == (-1.375);
            }
            if (matte)
            {
                matte = true;
            }
            else
            {
                matte = push.normal0.w == (-1.0);
            }
            if (matte)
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
                if (tiledMesh)
                {
                    float _2064 = floor(push.material.y * (-0.015625));
                    vec2 repeatCount = vec2(_2064, (-push.material.y) - (64.0 * _2064));
                    vec2 micro = primary * repeatCount;
                    vec2 dx = _2995 * repeatCount;
                    vec2 dy = _2998 * repeatCount;
                    vec2 p_1 = primary * 6.283185482025146484375;
                    vec4 _2101 = mix(textureGrad(_4298, micro, dx, dy), textureGrad(_4298, micro + vec2(0.375, 0.625), dx, dy), vec4(smoothstep(-0.89999997615814208984375, 0.89999997615814208984375, sin(dot(p_1, vec2(3.0, 2.0))) + (0.699999988079071044921875 * sin(dot(p_1, vec2(-5.0, 7.0)))))));
                    vec4 _4273 = _2101;
                    _4273.w = 0.0;
                    detail = _4273;
                    albedo *= max(0.1500000059604644775390625, 1.0 + (((_2101.w * 2.0) - 1.0) * (1.0 - (0.550000011920928955078125 * smoothstep(0.3499999940395355224609375, 0.699999988079071044921875, albedo.y)))));
                }
                else
                {
                    if (!worldScan)
                    {
                        scanDetail = textureGrad(_4298, primary, _2995, _2998);
                    }
                    detail = scanDetail;
                }
                if (varyGround)
                {
                    vec4 _2143 = vec4(grainWeight);
                    detail = mix(detail, textureGrad(_4298, shifted, _2995, _2998), _2143);
                    if (grainWeight_1 > 0.0)
                    {
                        vec2 _2149 = _2995 * 6.0;
                        vec2 _2150 = _2998 * 6.0;
                        detail = mix(detail, mix(textureGrad(_4298, grainUv, _2149, _2150), textureGrad(_4298, grainUv + vec2(0.375, 0.625), _2149, _2150), _2143), vec4(grainWeight_1));
                    }
                }
                vec3 _2177 = vec3((detail.xy * 2.0) - vec2(1.0), 0.0);
                vec2 _2180 = _2177.xy;
                _2177.z = sqrt(max(1.0 - dot(_2180, _2180), 0.0));
                vec3 tangentNormal = _2177;
                if (worldScan)
                {
                    primary = input_surfacePosition.xy;
                }
                else
                {
                    primary = input_diffuseUv;
                }
                vec2 _4015 = dFdx(primary);
                vec2 _4018 = dFdy(primary);
                vec3 _3988 = cross(dFdy(input_surfacePosition), _1910);
                vec3 _3989 = cross(_1910, dFdx(input_surfacePosition));
                vec3 _3994 = (_3988 * _4015.x) + (_3989 * _4018.x);
                vec3 _3999 = (_3988 * _4015.y) + (_3989 * _4018.y);
                float _4004 = inversesqrt(max(max(dot(_3994, _3994), dot(_3999, _3999)), 9.9999999392252902907785028219223e-09));
                vec3 tangentAxis = _3994 * _4004;
                vec3 bitangentAxis = _3999 * _4004;
                if (authored)
                {
                    vec3 _2245 = tangentAxis;
                    float _2247 = dot(_2245, _2245);
                    float _2250 = dot(bitangentAxis, bitangentAxis);
                    vec2 _2259 = inversesqrt(max(vec2(_2247, _2250), vec2(max(1.000000016862383526387164645044e-16, max(_2247, _2250) * 9.9999999747524270787835121154785e-07))));
                    tangentAxis = _2245 * _2259.x;
                    bitangentAxis *= _2259.y;
                }
                vec3 lateral = (tangentAxis * tangentNormal.x) + (bitangentAxis * tangentNormal.y);
                if (groundTile)
                {
                    mapped = _1910 + (lateral * (inversesqrt(max((tangentNormal.z * tangentNormal.z) + (9.0 * dot(lateral, lateral)), 9.9999999747524270787835121154785e-07)) * push.material.y));
                }
                else
                {
                    mapped = lateral + (_1910 * tangentNormal.z);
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
                mapped = normalize(mix(_1910, mapped, vec3(detailStrength)));
            }
            else
            {
                mapped = _1910;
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
            vec3 _4021 = dFdx(mapped);
            vec3 _4024 = dFdy(mapped);
            float _2411 = amount;
            float _2418 = sqrt(min(1.0, (_2411 * _2411) + min((dot(_4021, _4021) + dot(_4024, _4024)) * 0.5, 0.180000007152557373046875)));
            _4189 = vec4(albedo, occlusion);
            float transmission;
            if (foliage)
            {
                transmission = clamp((6.0 * (diffuse.y - diffuse.x)) / max(diffuse.y, 0.001000000047497451305389404296875), 0.0, 1.0);
            }
            else
            {
                transmission = 0.0;
            }
            _4190 = vec4((normalize(mapped) * 0.5) + vec3(0.5), transmission);
            if (maskedFixture)
            {
                uint lo = uint((-1.0) - push.material.x);
                uint hi = uint(push.material.y);
                float _4039 = float(lo & 255u);
                vec3 _4032 = vec3(_4039, float((lo >> 8u) & 255u), float(lo >> 16u));
                float _4047 = float(hi & 255u);
                vec3 _4033 = vec3(_4047, float((hi >> 8u) & 255u), float(hi >> 16u));
                bool _4054 = _4039 > _4047;
                if (_4054)
                {
                    vec3 _4056 = _4032;
                    vec3 _4059 = _4033;
                    vec3 _4277 = _4056;
                    _4277.x = _4059.x;
                    _4032 = _4277;
                    _4059.x = _4056.x;
                    _4033 = _4059;
                }
                vec3 _4034;
                if (_4054)
                {
                    _4034 = input_diffuseUv.yxx;
                }
                else
                {
                    _4034 = input_diffuseUv.xyy;
                }
                vec3 _4070 = fract(_4034) * 255.0;
                float _4071 = _4070.x;
                bool _4035;
                if (_4071 >= _4032.x)
                {
                    _4035 = _4071 <= _4033.x;
                }
                else
                {
                    _4035 = false;
                }
                if (_4035)
                {
                    float _4083 = _4070.y;
                    if (_4083 >= _4032.y)
                    {
                        _4035 = _4083 <= _4033.y;
                    }
                    else
                    {
                        _4035 = false;
                    }
                    if (_4035)
                    {
                        _4035 = true;
                    }
                    else
                    {
                        float _4096 = _4070.z;
                        if (_4096 >= _4032.z)
                        {
                            _4035 = _4096 <= _4033.z;
                        }
                        else
                        {
                            _4035 = false;
                        }
                    }
                }
                else
                {
                    _4035 = false;
                }
                emits = _4035;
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
                    grainWeight_1 = _2418;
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
                amount = _2418;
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
            _4191 = vec4(metallic, specular, max(amount, 0.015625), float(shadingModel) * 0.0039215688593685626983642578125);
            if (worldScan)
            {
                vec4 _4280 = _4189;
                _4280.w = _4280.w * input_fade;
                _4189 = _4280;
                vec4 _2698 = _4190;
                vec3 _2701 = _2698.xyz * input_fade;
                vec4 _4284 = _2698;
                _4284.x = _2701.x;
                _4284.y = _2701.y;
                _4284.z = _2701.z;
                _4190 = _4284;
                vec4 _2709 = _4191;
                vec3 _2712 = _2709.xyz * input_fade;
                vec4 _4290 = _2709;
                _4290.x = _2712.x;
                _4290.y = _2712.y;
                _4290.z = _2712.z;
                _4191 = _4290;
            }
            entryPointParam_fragmentMain_baseColour = _4189;
            entryPointParam_fragmentMain_normal = _4190;
            entryPointParam_fragmentMain_material = _4191;
            entryPointParam_fragmentMain_baked = vec4(mixed, 1.0);
        }
    }
}

