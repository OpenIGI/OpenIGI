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
const bool _1799 = (cSamplerDecodes != 0);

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

layout(binding = 0) uniform sampler2D _4410;
layout(binding = 2) uniform sampler2D _4412;
layout(binding = 1) uniform sampler2D _4414;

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
        vec2 _3059 = dFdx(input_diffuseUv);
        vec2 _3062 = dFdy(input_diffuseUv);
        vec2 _992 = fract(input_diffuseUv + vec2(0.397000014781951904296875, 0.612999975681304931640625));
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
            vec2 _1008 = primary;
            vec2 metres = input_surfacePosition.xy + _1008;
            vec2 p = metres * 0.02454369328916072845458984375;
            float broad = sin(dot(p, vec2(9.0, 13.0))) + (0.62999999523162841796875 * sin(dot(p, vec2(17.0, -7.0))));
            float fine = sin(dot(p, vec2(46.0, 31.0))) + (0.60000002384185791015625 * sin(dot(p, vec2(-27.0, 68.0))));
            if (groundTile)
            {
                vec2 page = input_diffuseUv - vec2(0.00390625);
                vec2 _1055 = sin(vec2(dot(p, vec2(3.0, -2.0)), dot(p, vec2(2.0, 5.0)))) * 0.01400000043213367462158203125;
                vec2 primary_1 = page + _1055;
                vec2 _3074 = vec2(dot(metres, vec2(3.0, 1.0)), dot(metres, vec2(-1.0, 3.0))) * 0.03125;
                vec2 _3075 = fract(_3074);
                vec2 _3080 = (_3075 * _3075) * (vec2(3.0) - (_3075 * 2.0));
                uvec2 _3086 = uvec2(ivec2(floor(_3074))) & uvec2(7u);
                uvec2 _3090 = (_3086 + uvec2(1u)) & uvec2(7u);
                uint _3091 = _3086.x;
                uint _3092 = _3090.x;
                uvec4 _3099 = uvec4(_3091, _3092, _3091, _3092) + (uvec4(256u) * uvec4(_3086.yy, _3090.yy));
                uvec4 _3104 = (_3099 ^ (_3099 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _3115 = (vec4(((_3104 ^ (_3104 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _3120 = mix(_3115.xz, _3115.yw, vec2(_3080.x));
                float _3124 = mix(_3120.x, _3120.y, _3080.y);
                vec2 _3136 = vec2(dot(metres, vec2(3.0, -2.0)), dot(metres, vec2(2.0, 3.0))) * 0.0625;
                vec2 _3137 = fract(_3136);
                vec2 _3142 = (_3137 * _3137) * (vec2(3.0) - (_3137 * 2.0));
                uvec2 _3148 = uvec2(ivec2(floor(_3136))) & uvec2(15u);
                uvec2 _3152 = (_3148 + uvec2(1u)) & uvec2(15u);
                uint _3153 = _3148.x;
                uint _3154 = _3152.x;
                uvec4 _3161 = uvec4(_3153, _3154, _3153, _3154) + (uvec4(256u) * uvec4(_3148.yy, _3152.yy));
                uvec4 _3166 = (_3161 ^ (_3161 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _3177 = (vec4(((_3166 ^ (_3166 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _3182 = mix(_3177.xz, _3177.yw, vec2(_3142.x));
                float _3186 = mix(_3182.x, _3182.y, _3142.y);
                vec2 _3198 = vec2(dot(metres, vec2(5.0, 3.0)), dot(metres, vec2(-3.0, 5.0))) * 0.125;
                vec2 _3199 = fract(_3198);
                vec2 _3204 = (_3199 * _3199) * (vec2(3.0) - (_3199 * 2.0));
                uvec2 _3210 = uvec2(ivec2(floor(_3198))) & uvec2(31u);
                uvec2 _3214 = (_3210 + uvec2(1u)) & uvec2(31u);
                uint _3215 = _3210.x;
                uint _3216 = _3214.x;
                uvec4 _3223 = uvec4(_3215, _3216, _3215, _3216) + (uvec4(256u) * uvec4(_3210.yy, _3214.yy));
                uvec4 _3228 = (_3223 ^ (_3223 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _3239 = (vec4(((_3228 ^ (_3228 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _3244 = mix(_3239.xz, _3239.yw, vec2(_3204.x));
                float _3248 = mix(_3244.x, _3244.y, _3204.y);
                vec3 modulation_1 = vec3(1.0) + (((vec3(0.14000000059604644775390625, 0.10999999940395355224609375, 0.085000000894069671630859375) * _3124) + (vec3(0.085000000894069671630859375, 0.115000002086162567138671875, 0.12999999523162841796875) * _3186)) + vec3(0.064999997615814208984375 * _3248));
                if (hdLandscape)
                {
                    grainWeight = 0.800000011920928955078125 * (1.0 - smoothstep(0.12999999523162841796875, 1.14999997615814208984375, 512.0 * max(length(_3059), length(_3062))));
                    modulation = modulation_1 + (((vec3(0.12999999523162841796875, 0.07999999821186065673828125, 0.039999999105930328369140625) * _3124) + (vec3(0.070000000298023223876953125, 0.1500000059604644775390625, 0.12999999523162841796875) * _3186)) + vec3(0.119999997317790985107421875 * _3248));
                }
                else
                {
                    grainWeight = 0.0;
                    modulation = modulation_1;
                }
                float _1201 = grainWeight;
                primary = primary_1;
                shifted = primary_1 + vec2(0.375, 0.625);
                grainWeight = smoothstep(-1.0, 1.0, ((_3124 + _3186) + (0.540000021457672119140625 * fine)) + (0.3499999940395355224609375 * _3248));
                grainWeight_1 = _1201;
                grainUv = (page * 6.0) + _1055;
            }
            else
            {
                primary = input_diffuseUv;
                shifted = _992;
                grainWeight = smoothstep(-1.14999997615814208984375, 1.14999997615814208984375, broad + (0.689999997615814208984375 * fine));
                grainWeight_1 = 0.0;
                grainUv = input_diffuseUv;
                modulation = vec3(1.0) + vec3((0.0379999987781047821044921875 * broad) + (0.01200000010430812835693359375 * fine));
            }
        }
        else
        {
            primary = input_diffuseUv;
            shifted = _992;
            grainWeight = 0.0;
            grainWeight_1 = 0.0;
            grainUv = input_diffuseUv;
            modulation = vec3(1.0);
        }
        vec4 diffuse;
        vec4 scanDetail;
        if (worldScan)
        {
            float _1234 = abs(push.normal2.z);
            vec2 _4318 = input_diffuseUv;
            vec2 _3259 = input_surfacePosition.xy + push.normal2.xy;
            vec2 _3261 = _3259 * (_1234 * 0.00390625);
            uint _3249;
            if (_1234 >= 64.0)
            {
                _3249 = 128u;
            }
            else
            {
                _3249 = 32u;
            }
            vec2 _3351 = dFdx(_3261);
            vec2 _3354 = dFdy(_3261);
            float _3268 = length(input_surfacePosition);
            float _3269 = smoothstep(5.0, 27.0, _3268);
            vec3 _4287;
            vec4 _4288;
            if (_3269 >= 1.0)
            {
                vec2 _3272 = _3261 * 0.25;
                vec2 _3273 = _3351 * 0.25;
                vec2 _3274 = _3354 * 0.25;
                uint _3276 = _3249 / 4u;
                vec2 _3362 = _3259 * (float(_3276) * 0.00390625);
                vec2 _3363 = fract(_3362);
                ivec2 _3365 = ivec2(floor(_3362));
                bool _3369 = (_3363.x + _3363.y) > 1.0;
                vec2 _3355;
                if (_3369)
                {
                    _3355 = vec2(1.0) - _3363;
                }
                else
                {
                    _3355 = _3363;
                }
                ivec2 _3356;
                if (_3369)
                {
                    _3356 = _3365 + ivec2(1);
                }
                else
                {
                    _3356 = _3365;
                }
                uvec2 _3469 = uvec2(_3356) & uvec2(_3276 - 1u);
                uint _3475 = (_3469.x + (256u * _3469.y)) + (65536u * _3276);
                uint _3478 = (_3475 ^ (_3475 >> 16u)) * 2146121005u;
                uint _3481 = (_3478 ^ (_3478 >> 15u)) * 2221713035u;
                uint _3483 = _3481 ^ (_3481 >> 16u);
                vec2 _3381 = _3272 + (vec2(float(_3483 & 65535u), float(_3483 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3496 = uvec2(_3365 + ivec2(1, 0)) & uvec2(_3276 - 1u);
                uint _3502 = (_3496.x + (256u * _3496.y)) + (65536u * _3276);
                uint _3505 = (_3502 ^ (_3502 >> 16u)) * 2146121005u;
                uint _3508 = (_3505 ^ (_3505 >> 15u)) * 2221713035u;
                uint _3510 = _3508 ^ (_3508 >> 16u);
                vec2 _3384 = _3272 + (vec2(float(_3510 & 65535u), float(_3510 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3523 = uvec2(_3365 + ivec2(0, 1)) & uvec2(_3276 - 1u);
                uint _3529 = (_3523.x + (256u * _3523.y)) + (65536u * _3276);
                uint _3532 = (_3529 ^ (_3529 >> 16u)) * 2146121005u;
                uint _3535 = (_3532 ^ (_3532 >> 15u)) * 2221713035u;
                uint _3537 = _3535 ^ (_3535 >> 16u);
                vec2 _3387 = _3272 + (vec2(float(_3537 & 65535u), float(_3537 >> 16u)) * vec2(1.52587890625e-05));
                if (_3369)
                {
                    _3355 = _3355.yx;
                }
                vec4 _3395 = textureGrad(_4410, _3381, _3273, _3274);
                vec4 _3400 = textureGrad(_4410, _3384, _3273, _3274);
                vec4 _3405 = textureGrad(_4410, _3387, _3273, _3274);
                vec3 _3547 = clamp(vec3((1.0 - _3355.x) - _3355.y, _3355), vec3(0.0), vec3(1.0));
                vec3 _3422 = _3547 * (_3547 * (vec3(0.25) + vec3(_3395.w, _3400.w, _3405.w)));
                vec3 _3429 = _3422 / vec3((_3422.x + _3422.y) + _3422.z);
                float _3432 = _3429.x;
                float _3435 = _3429.y;
                float _3439 = _3429.z;
                _4287 = ((_3395.xyz * _3432) + (_3400.xyz * _3435)) + (_3405.xyz * _3439);
                _4288 = ((textureGrad(_4412, _3381, _3273, _3274) * _3432) + (textureGrad(_4412, _3384, _3273, _3274) * _3435)) + (textureGrad(_4412, _3387, _3273, _3274) * _3439);
            }
            else
            {
                vec2 _3555 = _3259 * (float(_3249) * 0.00390625);
                vec2 _3556 = fract(_3555);
                ivec2 _3558 = ivec2(floor(_3555));
                bool _3562 = (_3556.x + _3556.y) > 1.0;
                vec2 _3548;
                if (_3562)
                {
                    _3548 = vec2(1.0) - _3556;
                }
                else
                {
                    _3548 = _3556;
                }
                ivec2 _3549;
                if (_3562)
                {
                    _3549 = _3558 + ivec2(1);
                }
                else
                {
                    _3549 = _3558;
                }
                uvec2 _3662 = uvec2(_3549) & uvec2(_3249 - 1u);
                uint _3668 = (_3662.x + (256u * _3662.y)) + (65536u * _3249);
                uint _3671 = (_3668 ^ (_3668 >> 16u)) * 2146121005u;
                uint _3674 = (_3671 ^ (_3671 >> 15u)) * 2221713035u;
                uint _3676 = _3674 ^ (_3674 >> 16u);
                vec2 _3574 = _3261 + (vec2(float(_3676 & 65535u), float(_3676 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3689 = uvec2(_3558 + ivec2(1, 0)) & uvec2(_3249 - 1u);
                uint _3695 = (_3689.x + (256u * _3689.y)) + (65536u * _3249);
                uint _3698 = (_3695 ^ (_3695 >> 16u)) * 2146121005u;
                uint _3701 = (_3698 ^ (_3698 >> 15u)) * 2221713035u;
                uint _3703 = _3701 ^ (_3701 >> 16u);
                vec2 _3577 = _3261 + (vec2(float(_3703 & 65535u), float(_3703 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3716 = uvec2(_3558 + ivec2(0, 1)) & uvec2(_3249 - 1u);
                uint _3722 = (_3716.x + (256u * _3716.y)) + (65536u * _3249);
                uint _3725 = (_3722 ^ (_3722 >> 16u)) * 2146121005u;
                uint _3728 = (_3725 ^ (_3725 >> 15u)) * 2221713035u;
                uint _3730 = _3728 ^ (_3728 >> 16u);
                vec2 _3580 = _3261 + (vec2(float(_3730 & 65535u), float(_3730 >> 16u)) * vec2(1.52587890625e-05));
                if (_3562)
                {
                    _3548 = _3548.yx;
                }
                vec4 _3588 = textureGrad(_4410, _3574, _3351, _3354);
                vec4 _3593 = textureGrad(_4410, _3577, _3351, _3354);
                vec4 _3598 = textureGrad(_4410, _3580, _3351, _3354);
                vec3 _3740 = clamp(vec3((1.0 - _3548.x) - _3548.y, _3548), vec3(0.0), vec3(1.0));
                vec3 _3615 = _3740 * (_3740 * (vec3(0.25) + vec3(_3588.w, _3593.w, _3598.w)));
                vec3 _3622 = _3615 / vec3((_3615.x + _3615.y) + _3615.z);
                float _3625 = _3622.x;
                float _3628 = _3622.y;
                float _3632 = _3622.z;
                _4287 = ((_3588.xyz * _3625) + (_3593.xyz * _3628)) + (_3598.xyz * _3632);
                _4288 = ((textureGrad(_4412, _3574, _3351, _3354) * _3625) + (textureGrad(_4412, _3577, _3351, _3354) * _3628)) + (textureGrad(_4412, _3580, _3351, _3354) * _3632);
                if (_3269 > 0.0)
                {
                    vec2 _3283 = _3261 * 0.25;
                    vec2 _3284 = _3351 * 0.25;
                    vec2 _3285 = _3354 * 0.25;
                    uint _3287 = _3249 / 4u;
                    vec2 _3748 = _3259 * (float(_3287) * 0.00390625);
                    vec2 _3749 = fract(_3748);
                    ivec2 _3751 = ivec2(floor(_3748));
                    bool _3755 = (_3749.x + _3749.y) > 1.0;
                    vec2 _3741;
                    if (_3755)
                    {
                        _3741 = vec2(1.0) - _3749;
                    }
                    else
                    {
                        _3741 = _3749;
                    }
                    ivec2 _3742;
                    if (_3755)
                    {
                        _3742 = _3751 + ivec2(1);
                    }
                    else
                    {
                        _3742 = _3751;
                    }
                    uvec2 _3855 = uvec2(_3742) & uvec2(_3287 - 1u);
                    uint _3861 = (_3855.x + (256u * _3855.y)) + (65536u * _3287);
                    uint _3864 = (_3861 ^ (_3861 >> 16u)) * 2146121005u;
                    uint _3867 = (_3864 ^ (_3864 >> 15u)) * 2221713035u;
                    uint _3869 = _3867 ^ (_3867 >> 16u);
                    vec2 _3767 = _3283 + (vec2(float(_3869 & 65535u), float(_3869 >> 16u)) * vec2(1.52587890625e-05));
                    uvec2 _3882 = uvec2(_3751 + ivec2(1, 0)) & uvec2(_3287 - 1u);
                    uint _3888 = (_3882.x + (256u * _3882.y)) + (65536u * _3287);
                    uint _3891 = (_3888 ^ (_3888 >> 16u)) * 2146121005u;
                    uint _3894 = (_3891 ^ (_3891 >> 15u)) * 2221713035u;
                    uint _3896 = _3894 ^ (_3894 >> 16u);
                    vec2 _3770 = _3283 + (vec2(float(_3896 & 65535u), float(_3896 >> 16u)) * vec2(1.52587890625e-05));
                    uvec2 _3909 = uvec2(_3751 + ivec2(0, 1)) & uvec2(_3287 - 1u);
                    uint _3915 = (_3909.x + (256u * _3909.y)) + (65536u * _3287);
                    uint _3918 = (_3915 ^ (_3915 >> 16u)) * 2146121005u;
                    uint _3921 = (_3918 ^ (_3918 >> 15u)) * 2221713035u;
                    uint _3923 = _3921 ^ (_3921 >> 16u);
                    vec2 _3773 = _3283 + (vec2(float(_3923 & 65535u), float(_3923 >> 16u)) * vec2(1.52587890625e-05));
                    if (_3755)
                    {
                        _3741 = _3741.yx;
                    }
                    vec4 _3781 = textureGrad(_4410, _3767, _3284, _3285);
                    vec4 _3786 = textureGrad(_4410, _3770, _3284, _3285);
                    vec4 _3791 = textureGrad(_4410, _3773, _3284, _3285);
                    vec3 _3933 = clamp(vec3((1.0 - _3741.x) - _3741.y, _3741), vec3(0.0), vec3(1.0));
                    vec3 _3808 = _3933 * (_3933 * (vec3(0.25) + vec3(_3781.w, _3786.w, _3791.w)));
                    vec3 _3815 = _3808 / vec3((_3808.x + _3808.y) + _3808.z);
                    float _3818 = _3815.x;
                    float _3821 = _3815.y;
                    float _3825 = _3815.z;
                    _4287 = mix(_4287, ((_3781.xyz * _3818) + (_3786.xyz * _3821)) + (_3791.xyz * _3825), vec3(_3269));
                    _4288 = mix(_4288, ((textureGrad(_4412, _3767, _3284, _3285) * _3818) + (textureGrad(_4412, _3770, _3284, _3285) * _3821)) + (textureGrad(_4412, _3773, _3284, _3285) * _3825), vec4(_3269));
                }
            }
            if (hdLandscape)
            {
                vec3 _3311 = textureGrad(_4414, _4318, dFdx(_4318), dFdy(_4318)).xyz;
                vec3 _3323 = textureLod(_4410, vec2(0.5), 10.0).xyz;
                _4287 = mix(_4287 * mix(vec3(1.0), clamp((mix(textureLod(_4414, _4318, 2.5).xyz, _3311, vec3(0.4000000059604644775390625)) + vec3(0.008000000379979610443115234375)) / (_3323 + vec3(0.008000000379979610443115234375)), vec3(0.119999997317790985107421875), vec3(4.5)), vec3(0.89999997615814208984375)), _3311 * mix(vec3(1.0), clamp((_4287 + vec3(0.0199999995529651641845703125)) / (_3323 + vec3(0.0199999995529651641845703125)), vec3(0.319999992847442626953125), vec3(2.400000095367431640625)), vec3(0.7599999904632568359375)), vec3(smoothstep(3.0, 16.0, _3268)));
            }
            diffuse = vec4(_4287, 1.0);
            scanDetail = _4288;
        }
        else
        {
            diffuse = textureGrad(_4410, primary, _3059, _3062);
            scanDetail = vec4(0.5, 0.5, 1.0, 1.0);
        }
        float amount;
        vec3 mixed;
        if (varyGround)
        {
            vec3 _1614 = vec3(grainWeight);
            vec3 _1615 = mix(diffuse.xyz, textureGrad(_4410, shifted, _3059, _3062).xyz, _1614);
            if (hdLandscape)
            {
                vec3 hd = textureGrad(_4414, input_diffuseUv, _3059, _3062).xyz;
                vec3 broad_1 = textureGrad(_4410, primary, _3059 * 24.0, _3062 * 24.0).xyz;
                if (grainWeight_1 > 0.0)
                {
                    vec2 _1638 = _3059 * 6.0;
                    vec2 _1639 = _3062 * 6.0;
                    mixed = mix(_1615, mix(textureGrad(_4410, grainUv, _1638, _1639).xyz, textureGrad(_4410, grainUv + vec2(0.375, 0.625), _1638, _1639).xyz, _1614), vec3(grainWeight_1));
                }
                else
                {
                    mixed = _1615;
                }
                mixed = max(mix(hd, broad_1, vec3(0.25)) + ((hd - textureGrad(_4414, input_diffuseUv, _3059 * 10.0, _3062 * 10.0).xyz) * 0.3400000035762786865234375), hd * 0.550000011920928955078125) * clamp(1.0 + (mix(3.25, 2.75, grainWeight_1) * (dot(mixed - broad_1, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) / (dot(mixed + broad_1, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) + 0.02500000037252902984619140625))), 0.23000000417232513427734375, 2.5);
            }
            else
            {
                mixed = _1615;
            }
            if (groundTile)
            {
                amount = 1.0 - (0.7799999713897705078125 * smoothstep(0.519999980926513671875, 0.819999992847442626953125, mixed.y));
            }
            else
            {
                amount = 1.0;
            }
            vec3 _1729 = mixed * (vec3(1.0) + ((modulation - vec3(1.0)) * amount));
            vec4 _4380 = diffuse;
            _4380.x = _1729.x;
            _4380.y = _1729.y;
            _4380.z = _1729.z;
            diffuse = _4380;
        }
        float alpha = diffuse.w * input_color.w;
        float _3942 = fwidth(alpha);
        bool authoredTerrain;
        if (push.normal2.w > 0.0)
        {
            authoredTerrain = _3942 > 0.00200000009499490261077880859375;
        }
        else
        {
            authoredTerrain = false;
        }
        if (authoredTerrain)
        {
            if (fract(sin(dot(gl_FragCoord.xy, vec2(12.98980045318603515625, 78.233001708984375)) + push.normal2.w) * 43758.546875) > clamp(((alpha - cAlphaReference) / _3942) + 0.5, 0.0, 1.0))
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
        vec3 _3943;
        if (_1799)
        {
            _3943 = diffuse.xyz;
        }
        else
        {
            _3943 = mix(pow(max((diffuse.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), diffuse.xyz * vec3(0.077399380505084991455078125), step(diffuse.xyz, vec3(0.040449999272823333740234375)));
        }
        vec3 albedo_1 = (_3943 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375)))) * input_fade;
        if (hdLandscape)
        {
            modulation = vec3(1.0);
        }
        else
        {
            vec4 sampled = texture(_4414, input_lightmapUv);
            vec3 _1845 = sampled.xyz;
            vec3 _3975;
            if (_1799)
            {
                _3975 = _1845;
            }
            else
            {
                _3975 = mix(pow(max((_1845 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1845 * vec3(0.077399380505084991455078125), step(_1845, vec3(0.040449999272823333740234375)));
            }
            modulation = _3975;
        }
        vec4 _4303;
        vec4 _4304;
        vec4 _4305;
        if (push.normal0.w > 3.5)
        {
            _4303 = vec4(0.0);
            _4304 = vec4(0.0);
            _4305 = vec4(0.0);
            vec3 _3995;
            if (_1799)
            {
                _3995 = diffuse.xyz;
            }
            else
            {
                _3995 = mix(pow(max((diffuse.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), diffuse.xyz * vec3(0.077399380505084991455078125), step(diffuse.xyz, vec3(0.040449999272823333740234375)));
            }
            entryPointParam_fragmentMain_baseColour = _4303;
            entryPointParam_fragmentMain_normal = _4304;
            entryPointParam_fragmentMain_material = _4305;
            entryPointParam_fragmentMain_baked = vec4(_3995 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375))), 1.0);
        }
        else
        {
            vec3 albedo;
            if (push.normal0.w > 2.5)
            {
                vec4 sampled_1 = texture(_4414, input_lightmapUv);
                vec3 _1900 = sampled_1.xyz;
                vec3 _4027;
                if (_1799)
                {
                    _4027 = _1900;
                }
                else
                {
                    _4027 = mix(pow(max((_1900 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1900 * vec3(0.077399380505084991455078125), step(_1900, vec3(0.040449999272823333740234375)));
                }
                mixed = vec3(push.material.w, push.material.w, push.material.w);
                albedo = albedo_1 * _4027;
            }
            else
            {
                mixed = modulation * push.material.w;
                albedo = albedo_1;
            }
            vec3 _1917 = normalize(input_worldNormal);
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
            bool mappedLeaf = push.normal0.w == (-2.75);
            bool foliage;
            if (push.normal0.w == (-1.25))
            {
                foliage = true;
            }
            else
            {
                foliage = mappedLeaf;
            }
            bool matte;
            if (push.normal0.w == (-1.25))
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
                    float _2083 = floor(push.material.y * (-0.015625));
                    vec2 repeatCount = vec2(_2083, (-push.material.y) - (64.0 * _2083));
                    vec2 micro = primary * repeatCount;
                    vec2 dx = _3059 * repeatCount;
                    vec2 dy = _3062 * repeatCount;
                    vec2 p_1 = primary * 6.283185482025146484375;
                    vec4 _2120 = mix(textureGrad(_4412, micro, dx, dy), textureGrad(_4412, micro + vec2(0.375, 0.625), dx, dy), vec4(smoothstep(-0.89999997615814208984375, 0.89999997615814208984375, sin(dot(p_1, vec2(3.0, 2.0))) + (0.699999988079071044921875 * sin(dot(p_1, vec2(-5.0, 7.0)))))));
                    vec4 _4387 = _2120;
                    _4387.w = 0.0;
                    detail = _4387;
                    albedo *= max(0.1500000059604644775390625, 1.0 + (((_2120.w * 2.0) - 1.0) * (1.0 - (0.550000011920928955078125 * smoothstep(0.3499999940395355224609375, 0.699999988079071044921875, albedo.y)))));
                }
                else
                {
                    if (!worldScan)
                    {
                        scanDetail = textureGrad(_4412, primary, _3059, _3062);
                    }
                    detail = scanDetail;
                }
                if (varyGround)
                {
                    vec4 _2162 = vec4(grainWeight);
                    detail = mix(detail, textureGrad(_4412, shifted, _3059, _3062), _2162);
                    if (grainWeight_1 > 0.0)
                    {
                        vec2 _2168 = _3059 * 6.0;
                        vec2 _2169 = _3062 * 6.0;
                        detail = mix(detail, mix(textureGrad(_4412, grainUv, _2168, _2169), textureGrad(_4412, grainUv + vec2(0.375, 0.625), _2168, _2169), _2162), vec4(grainWeight_1));
                    }
                }
                vec3 _2196 = vec3((detail.xy * 2.0) - vec2(1.0), 0.0);
                vec2 _2199 = _2196.xy;
                _2196.z = sqrt(max(1.0 - dot(_2199, _2199), 0.0));
                vec3 tangentNormal = _2196;
                if (worldScan)
                {
                    primary = input_surfacePosition.xy;
                }
                else
                {
                    primary = input_diffuseUv;
                }
                vec2 _4071 = dFdx(primary);
                vec2 _4074 = dFdy(primary);
                vec3 _4084 = cross(dFdy(input_surfacePosition), _1917);
                vec3 _4085 = cross(_1917, dFdx(input_surfacePosition));
                vec3 _4090 = (_4084 * _4071.x) + (_4085 * _4074.x);
                vec3 _4095 = (_4084 * _4071.y) + (_4085 * _4074.y);
                float _4100 = inversesqrt(max(max(dot(_4090, _4090), dot(_4095, _4095)), 9.9999999392252902907785028219223e-09));
                vec3 tangentAxis = _4090 * _4100;
                vec3 bitangentAxis = _4095 * _4100;
                if (authored)
                {
                    vec3 _2302 = tangentAxis;
                    float _2304 = dot(_2302, _2302);
                    float _2307 = dot(bitangentAxis, bitangentAxis);
                    vec2 _2316 = inversesqrt(max(vec2(_2304, _2307), vec2(max(1.000000016862383526387164645044e-16, max(_2304, _2307) * 9.9999999747524270787835121154785e-07))));
                    tangentAxis = _2302 * _2316.x;
                    bitangentAxis *= _2316.y;
                }
                vec3 lateral = (tangentAxis * tangentNormal.x) + (bitangentAxis * tangentNormal.y);
                if (groundTile)
                {
                    mapped = _1917 + (lateral * (inversesqrt(max((tangentNormal.z * tangentNormal.z) + (9.0 * dot(lateral, lateral)), 9.9999999747524270787835121154785e-07)) * push.material.y));
                }
                else
                {
                    mapped = lateral + (_1917 * tangentNormal.z);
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
                mapped = normalize(mix(_1917, mapped, vec3(detailStrength)));
            }
            else
            {
                mapped = _1917;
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
            vec3 _4105 = dFdx(mapped);
            vec3 _4108 = dFdy(mapped);
            float _2468 = amount;
            float _2475 = sqrt(min(1.0, (_2468 * _2468) + min((dot(_4105, _4105) + dot(_4108, _4108)) * 0.5, 0.180000007152557373046875)));
            _4303 = vec4(albedo, occlusion);
            float transmission;
            if (foliage)
            {
                transmission = clamp((6.0 * (diffuse.y - diffuse.x)) / max(diffuse.y, 0.001000000047497451305389404296875), 0.0, 1.0);
            }
            else
            {
                transmission = 0.0;
            }
            _4304 = vec4((normalize(mapped) * 0.5) + vec3(0.5), transmission);
            if (maskedFixture)
            {
                uint lo = uint((-1.0) - push.material.x);
                uint hi = uint(push.material.y);
                float _4123 = float(lo & 255u);
                vec3 _4116 = vec3(_4123, float((lo >> 8u) & 255u), float(lo >> 16u));
                float _4131 = float(hi & 255u);
                vec3 _4117 = vec3(_4131, float((hi >> 8u) & 255u), float(hi >> 16u));
                bool _4138 = _4123 > _4131;
                if (_4138)
                {
                    vec3 _4140 = _4116;
                    vec3 _4143 = _4117;
                    vec3 _4391 = _4140;
                    _4391.x = _4143.x;
                    _4116 = _4391;
                    _4143.x = _4140.x;
                    _4117 = _4143;
                }
                vec3 _4118;
                if (_4138)
                {
                    _4118 = input_diffuseUv.yxx;
                }
                else
                {
                    _4118 = input_diffuseUv.xyy;
                }
                vec3 _4154 = fract(_4118) * 255.0;
                float _4155 = _4154.x;
                bool _4119;
                if (_4155 >= _4116.x)
                {
                    _4119 = _4155 <= _4117.x;
                }
                else
                {
                    _4119 = false;
                }
                if (_4119)
                {
                    float _4167 = _4154.y;
                    if (_4167 >= _4116.y)
                    {
                        _4119 = _4167 <= _4117.y;
                    }
                    else
                    {
                        _4119 = false;
                    }
                    if (_4119)
                    {
                        _4119 = true;
                    }
                    else
                    {
                        float _4180 = _4154.z;
                        if (_4180 >= _4116.z)
                        {
                            _4119 = _4180 <= _4117.z;
                        }
                        else
                        {
                            _4119 = false;
                        }
                    }
                }
                else
                {
                    _4119 = false;
                }
                emits = _4119;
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
                    groundTile = true;
                }
                else
                {
                    groundTile = mappedLeaf;
                }
                if (groundTile)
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
                    grainWeight_1 = _2475;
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
                amount = _2475;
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
            _4305 = vec4(metallic, specular, max(amount, 0.015625), float(shadingModel) * 0.0039215688593685626983642578125);
            if (worldScan)
            {
                vec4 _4394 = _4303;
                _4394.w = _4394.w * input_fade;
                _4303 = _4394;
                vec4 _2762 = _4304;
                vec3 _2765 = _2762.xyz * input_fade;
                vec4 _4398 = _2762;
                _4398.x = _2765.x;
                _4398.y = _2765.y;
                _4398.z = _2765.z;
                _4304 = _4398;
                vec4 _2773 = _4305;
                vec3 _2776 = _2773.xyz * input_fade;
                vec4 _4404 = _2773;
                _4404.x = _2776.x;
                _4404.y = _2776.y;
                _4404.z = _2776.z;
                _4305 = _4404;
            }
            entryPointParam_fragmentMain_baseColour = _4303;
            entryPointParam_fragmentMain_normal = _4304;
            entryPointParam_fragmentMain_material = _4305;
            entryPointParam_fragmentMain_baked = vec4(mixed, 1.0);
        }
    }
}

