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

layout(binding = 0) uniform sampler2D _4322;
layout(binding = 2) uniform sampler2D _4324;
layout(binding = 1) uniform sampler2D _4326;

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
        vec2 _3021 = dFdx(input_diffuseUv);
        vec2 _3024 = dFdy(input_diffuseUv);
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
                vec2 _3036 = vec2(dot(metres, vec2(3.0, 1.0)), dot(metres, vec2(-1.0, 3.0))) * 0.03125;
                vec2 _3037 = fract(_3036);
                vec2 _3042 = (_3037 * _3037) * (vec2(3.0) - (_3037 * 2.0));
                uvec2 _3048 = uvec2(ivec2(floor(_3036))) & uvec2(7u);
                uvec2 _3052 = (_3048 + uvec2(1u)) & uvec2(7u);
                uint _3053 = _3048.x;
                uint _3054 = _3052.x;
                uvec4 _3061 = uvec4(_3053, _3054, _3053, _3054) + (uvec4(256u) * uvec4(_3048.yy, _3052.yy));
                uvec4 _3066 = (_3061 ^ (_3061 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _3077 = (vec4(((_3066 ^ (_3066 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _3082 = mix(_3077.xz, _3077.yw, vec2(_3042.x));
                float _3086 = mix(_3082.x, _3082.y, _3042.y);
                vec2 _3098 = vec2(dot(metres, vec2(3.0, -2.0)), dot(metres, vec2(2.0, 3.0))) * 0.0625;
                vec2 _3099 = fract(_3098);
                vec2 _3104 = (_3099 * _3099) * (vec2(3.0) - (_3099 * 2.0));
                uvec2 _3110 = uvec2(ivec2(floor(_3098))) & uvec2(15u);
                uvec2 _3114 = (_3110 + uvec2(1u)) & uvec2(15u);
                uint _3115 = _3110.x;
                uint _3116 = _3114.x;
                uvec4 _3123 = uvec4(_3115, _3116, _3115, _3116) + (uvec4(256u) * uvec4(_3110.yy, _3114.yy));
                uvec4 _3128 = (_3123 ^ (_3123 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _3139 = (vec4(((_3128 ^ (_3128 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _3144 = mix(_3139.xz, _3139.yw, vec2(_3104.x));
                float _3148 = mix(_3144.x, _3144.y, _3104.y);
                vec2 _3160 = vec2(dot(metres, vec2(5.0, 3.0)), dot(metres, vec2(-3.0, 5.0))) * 0.125;
                vec2 _3161 = fract(_3160);
                vec2 _3166 = (_3161 * _3161) * (vec2(3.0) - (_3161 * 2.0));
                uvec2 _3172 = uvec2(ivec2(floor(_3160))) & uvec2(31u);
                uvec2 _3176 = (_3172 + uvec2(1u)) & uvec2(31u);
                uint _3177 = _3172.x;
                uint _3178 = _3176.x;
                uvec4 _3185 = uvec4(_3177, _3178, _3177, _3178) + (uvec4(256u) * uvec4(_3172.yy, _3176.yy));
                uvec4 _3190 = (_3185 ^ (_3185 >> uvec4(8u))) * uvec4(2146121005u);
                vec4 _3201 = (vec4(((_3190 ^ (_3190 >> uvec4(15u))) * uvec4(2221713035u)) >> uvec4(8u)) * 1.1920928955078125e-07) - vec4(1.0);
                vec2 _3206 = mix(_3201.xz, _3201.yw, vec2(_3166.x));
                float _3210 = mix(_3206.x, _3206.y, _3166.y);
                vec3 modulation_1 = vec3(1.0) + (((vec3(0.14000000059604644775390625, 0.10999999940395355224609375, 0.085000000894069671630859375) * _3086) + (vec3(0.085000000894069671630859375, 0.115000002086162567138671875, 0.12999999523162841796875) * _3148)) + vec3(0.064999997615814208984375 * _3210));
                if (hdLandscape)
                {
                    grainWeight = 0.800000011920928955078125 * (1.0 - smoothstep(0.12999999523162841796875, 1.14999997615814208984375, 512.0 * max(length(_3021), length(_3024))));
                    modulation = modulation_1 + (((vec3(0.12999999523162841796875, 0.07999999821186065673828125, 0.039999999105930328369140625) * _3086) + (vec3(0.070000000298023223876953125, 0.1500000059604644775390625, 0.12999999523162841796875) * _3148)) + vec3(0.119999997317790985107421875 * _3210));
                }
                else
                {
                    grainWeight = 0.0;
                    modulation = modulation_1;
                }
                float _1201 = grainWeight;
                primary = primary_1;
                shifted = primary_1 + vec2(0.375, 0.625);
                grainWeight = smoothstep(-1.0, 1.0, ((_3086 + _3148) + (0.540000021457672119140625 * fine)) + (0.3499999940395355224609375 * _3210));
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
            vec2 _4230 = input_diffuseUv;
            vec2 _3221 = input_surfacePosition.xy + push.normal2.xy;
            vec2 _3223 = _3221 * (_1234 * 0.00390625);
            uint _3211;
            if (_1234 >= 64.0)
            {
                _3211 = 128u;
            }
            else
            {
                _3211 = 32u;
            }
            vec2 _3313 = dFdx(_3223);
            vec2 _3316 = dFdy(_3223);
            float _3230 = length(input_surfacePosition);
            float _3231 = smoothstep(5.0, 27.0, _3230);
            vec3 _4199;
            vec4 _4200;
            if (_3231 >= 1.0)
            {
                vec2 _3234 = _3223 * 0.25;
                vec2 _3235 = _3313 * 0.25;
                vec2 _3236 = _3316 * 0.25;
                uint _3238 = _3211 / 4u;
                vec2 _3324 = _3221 * (float(_3238) * 0.00390625);
                vec2 _3325 = fract(_3324);
                ivec2 _3327 = ivec2(floor(_3324));
                bool _3331 = (_3325.x + _3325.y) > 1.0;
                vec2 _3317;
                if (_3331)
                {
                    _3317 = vec2(1.0) - _3325;
                }
                else
                {
                    _3317 = _3325;
                }
                ivec2 _3318;
                if (_3331)
                {
                    _3318 = _3327 + ivec2(1);
                }
                else
                {
                    _3318 = _3327;
                }
                uvec2 _3431 = uvec2(_3318) & uvec2(_3238 - 1u);
                uint _3437 = (_3431.x + (256u * _3431.y)) + (65536u * _3238);
                uint _3440 = (_3437 ^ (_3437 >> 16u)) * 2146121005u;
                uint _3443 = (_3440 ^ (_3440 >> 15u)) * 2221713035u;
                uint _3445 = _3443 ^ (_3443 >> 16u);
                vec2 _3343 = _3234 + (vec2(float(_3445 & 65535u), float(_3445 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3458 = uvec2(_3327 + ivec2(1, 0)) & uvec2(_3238 - 1u);
                uint _3464 = (_3458.x + (256u * _3458.y)) + (65536u * _3238);
                uint _3467 = (_3464 ^ (_3464 >> 16u)) * 2146121005u;
                uint _3470 = (_3467 ^ (_3467 >> 15u)) * 2221713035u;
                uint _3472 = _3470 ^ (_3470 >> 16u);
                vec2 _3346 = _3234 + (vec2(float(_3472 & 65535u), float(_3472 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3485 = uvec2(_3327 + ivec2(0, 1)) & uvec2(_3238 - 1u);
                uint _3491 = (_3485.x + (256u * _3485.y)) + (65536u * _3238);
                uint _3494 = (_3491 ^ (_3491 >> 16u)) * 2146121005u;
                uint _3497 = (_3494 ^ (_3494 >> 15u)) * 2221713035u;
                uint _3499 = _3497 ^ (_3497 >> 16u);
                vec2 _3349 = _3234 + (vec2(float(_3499 & 65535u), float(_3499 >> 16u)) * vec2(1.52587890625e-05));
                if (_3331)
                {
                    _3317 = _3317.yx;
                }
                vec4 _3357 = textureGrad(_4322, _3343, _3235, _3236);
                vec4 _3362 = textureGrad(_4322, _3346, _3235, _3236);
                vec4 _3367 = textureGrad(_4322, _3349, _3235, _3236);
                vec3 _3509 = clamp(vec3((1.0 - _3317.x) - _3317.y, _3317), vec3(0.0), vec3(1.0));
                vec3 _3384 = _3509 * (_3509 * (vec3(0.25) + vec3(_3357.w, _3362.w, _3367.w)));
                vec3 _3391 = _3384 / vec3((_3384.x + _3384.y) + _3384.z);
                float _3394 = _3391.x;
                float _3397 = _3391.y;
                float _3401 = _3391.z;
                _4199 = ((_3357.xyz * _3394) + (_3362.xyz * _3397)) + (_3367.xyz * _3401);
                _4200 = ((textureGrad(_4324, _3343, _3235, _3236) * _3394) + (textureGrad(_4324, _3346, _3235, _3236) * _3397)) + (textureGrad(_4324, _3349, _3235, _3236) * _3401);
            }
            else
            {
                vec2 _3517 = _3221 * (float(_3211) * 0.00390625);
                vec2 _3518 = fract(_3517);
                ivec2 _3520 = ivec2(floor(_3517));
                bool _3524 = (_3518.x + _3518.y) > 1.0;
                vec2 _3510;
                if (_3524)
                {
                    _3510 = vec2(1.0) - _3518;
                }
                else
                {
                    _3510 = _3518;
                }
                ivec2 _3511;
                if (_3524)
                {
                    _3511 = _3520 + ivec2(1);
                }
                else
                {
                    _3511 = _3520;
                }
                uvec2 _3624 = uvec2(_3511) & uvec2(_3211 - 1u);
                uint _3630 = (_3624.x + (256u * _3624.y)) + (65536u * _3211);
                uint _3633 = (_3630 ^ (_3630 >> 16u)) * 2146121005u;
                uint _3636 = (_3633 ^ (_3633 >> 15u)) * 2221713035u;
                uint _3638 = _3636 ^ (_3636 >> 16u);
                vec2 _3536 = _3223 + (vec2(float(_3638 & 65535u), float(_3638 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3651 = uvec2(_3520 + ivec2(1, 0)) & uvec2(_3211 - 1u);
                uint _3657 = (_3651.x + (256u * _3651.y)) + (65536u * _3211);
                uint _3660 = (_3657 ^ (_3657 >> 16u)) * 2146121005u;
                uint _3663 = (_3660 ^ (_3660 >> 15u)) * 2221713035u;
                uint _3665 = _3663 ^ (_3663 >> 16u);
                vec2 _3539 = _3223 + (vec2(float(_3665 & 65535u), float(_3665 >> 16u)) * vec2(1.52587890625e-05));
                uvec2 _3678 = uvec2(_3520 + ivec2(0, 1)) & uvec2(_3211 - 1u);
                uint _3684 = (_3678.x + (256u * _3678.y)) + (65536u * _3211);
                uint _3687 = (_3684 ^ (_3684 >> 16u)) * 2146121005u;
                uint _3690 = (_3687 ^ (_3687 >> 15u)) * 2221713035u;
                uint _3692 = _3690 ^ (_3690 >> 16u);
                vec2 _3542 = _3223 + (vec2(float(_3692 & 65535u), float(_3692 >> 16u)) * vec2(1.52587890625e-05));
                if (_3524)
                {
                    _3510 = _3510.yx;
                }
                vec4 _3550 = textureGrad(_4322, _3536, _3313, _3316);
                vec4 _3555 = textureGrad(_4322, _3539, _3313, _3316);
                vec4 _3560 = textureGrad(_4322, _3542, _3313, _3316);
                vec3 _3702 = clamp(vec3((1.0 - _3510.x) - _3510.y, _3510), vec3(0.0), vec3(1.0));
                vec3 _3577 = _3702 * (_3702 * (vec3(0.25) + vec3(_3550.w, _3555.w, _3560.w)));
                vec3 _3584 = _3577 / vec3((_3577.x + _3577.y) + _3577.z);
                float _3587 = _3584.x;
                float _3590 = _3584.y;
                float _3594 = _3584.z;
                _4199 = ((_3550.xyz * _3587) + (_3555.xyz * _3590)) + (_3560.xyz * _3594);
                _4200 = ((textureGrad(_4324, _3536, _3313, _3316) * _3587) + (textureGrad(_4324, _3539, _3313, _3316) * _3590)) + (textureGrad(_4324, _3542, _3313, _3316) * _3594);
                if (_3231 > 0.0)
                {
                    vec2 _3245 = _3223 * 0.25;
                    vec2 _3246 = _3313 * 0.25;
                    vec2 _3247 = _3316 * 0.25;
                    uint _3249 = _3211 / 4u;
                    vec2 _3710 = _3221 * (float(_3249) * 0.00390625);
                    vec2 _3711 = fract(_3710);
                    ivec2 _3713 = ivec2(floor(_3710));
                    bool _3717 = (_3711.x + _3711.y) > 1.0;
                    vec2 _3703;
                    if (_3717)
                    {
                        _3703 = vec2(1.0) - _3711;
                    }
                    else
                    {
                        _3703 = _3711;
                    }
                    ivec2 _3704;
                    if (_3717)
                    {
                        _3704 = _3713 + ivec2(1);
                    }
                    else
                    {
                        _3704 = _3713;
                    }
                    uvec2 _3817 = uvec2(_3704) & uvec2(_3249 - 1u);
                    uint _3823 = (_3817.x + (256u * _3817.y)) + (65536u * _3249);
                    uint _3826 = (_3823 ^ (_3823 >> 16u)) * 2146121005u;
                    uint _3829 = (_3826 ^ (_3826 >> 15u)) * 2221713035u;
                    uint _3831 = _3829 ^ (_3829 >> 16u);
                    vec2 _3729 = _3245 + (vec2(float(_3831 & 65535u), float(_3831 >> 16u)) * vec2(1.52587890625e-05));
                    uvec2 _3844 = uvec2(_3713 + ivec2(1, 0)) & uvec2(_3249 - 1u);
                    uint _3850 = (_3844.x + (256u * _3844.y)) + (65536u * _3249);
                    uint _3853 = (_3850 ^ (_3850 >> 16u)) * 2146121005u;
                    uint _3856 = (_3853 ^ (_3853 >> 15u)) * 2221713035u;
                    uint _3858 = _3856 ^ (_3856 >> 16u);
                    vec2 _3732 = _3245 + (vec2(float(_3858 & 65535u), float(_3858 >> 16u)) * vec2(1.52587890625e-05));
                    uvec2 _3871 = uvec2(_3713 + ivec2(0, 1)) & uvec2(_3249 - 1u);
                    uint _3877 = (_3871.x + (256u * _3871.y)) + (65536u * _3249);
                    uint _3880 = (_3877 ^ (_3877 >> 16u)) * 2146121005u;
                    uint _3883 = (_3880 ^ (_3880 >> 15u)) * 2221713035u;
                    uint _3885 = _3883 ^ (_3883 >> 16u);
                    vec2 _3735 = _3245 + (vec2(float(_3885 & 65535u), float(_3885 >> 16u)) * vec2(1.52587890625e-05));
                    if (_3717)
                    {
                        _3703 = _3703.yx;
                    }
                    vec4 _3743 = textureGrad(_4322, _3729, _3246, _3247);
                    vec4 _3748 = textureGrad(_4322, _3732, _3246, _3247);
                    vec4 _3753 = textureGrad(_4322, _3735, _3246, _3247);
                    vec3 _3895 = clamp(vec3((1.0 - _3703.x) - _3703.y, _3703), vec3(0.0), vec3(1.0));
                    vec3 _3770 = _3895 * (_3895 * (vec3(0.25) + vec3(_3743.w, _3748.w, _3753.w)));
                    vec3 _3777 = _3770 / vec3((_3770.x + _3770.y) + _3770.z);
                    float _3780 = _3777.x;
                    float _3783 = _3777.y;
                    float _3787 = _3777.z;
                    _4199 = mix(_4199, ((_3743.xyz * _3780) + (_3748.xyz * _3783)) + (_3753.xyz * _3787), vec3(_3231));
                    _4200 = mix(_4200, ((textureGrad(_4324, _3729, _3246, _3247) * _3780) + (textureGrad(_4324, _3732, _3246, _3247) * _3783)) + (textureGrad(_4324, _3735, _3246, _3247) * _3787), vec4(_3231));
                }
            }
            if (hdLandscape)
            {
                vec3 _3273 = textureGrad(_4326, _4230, dFdx(_4230), dFdy(_4230)).xyz;
                vec3 _3285 = textureLod(_4322, vec2(0.5), 10.0).xyz;
                _4199 = mix(_4199 * mix(vec3(1.0), clamp((mix(textureLod(_4326, _4230, 2.5).xyz, _3273, vec3(0.4000000059604644775390625)) + vec3(0.008000000379979610443115234375)) / (_3285 + vec3(0.008000000379979610443115234375)), vec3(0.119999997317790985107421875), vec3(4.5)), vec3(0.89999997615814208984375)), _3273 * mix(vec3(1.0), clamp((_4199 + vec3(0.0199999995529651641845703125)) / (_3285 + vec3(0.0199999995529651641845703125)), vec3(0.319999992847442626953125), vec3(2.400000095367431640625)), vec3(0.7599999904632568359375)), vec3(smoothstep(3.0, 16.0, _3230)));
            }
            diffuse = vec4(_4199, 1.0);
            scanDetail = _4200;
        }
        else
        {
            diffuse = textureGrad(_4322, primary, _3021, _3024);
            scanDetail = vec4(0.5, 0.5, 1.0, 1.0);
        }
        float amount;
        vec3 mixed;
        if (varyGround)
        {
            vec3 _1614 = vec3(grainWeight);
            vec3 _1615 = mix(diffuse.xyz, textureGrad(_4322, shifted, _3021, _3024).xyz, _1614);
            if (hdLandscape)
            {
                vec3 hd = textureGrad(_4326, input_diffuseUv, _3021, _3024).xyz;
                vec3 broad_1 = textureGrad(_4322, primary, _3021 * 24.0, _3024 * 24.0).xyz;
                if (grainWeight_1 > 0.0)
                {
                    vec2 _1638 = _3021 * 6.0;
                    vec2 _1639 = _3024 * 6.0;
                    mixed = mix(_1615, mix(textureGrad(_4322, grainUv, _1638, _1639).xyz, textureGrad(_4322, grainUv + vec2(0.375, 0.625), _1638, _1639).xyz, _1614), vec3(grainWeight_1));
                }
                else
                {
                    mixed = _1615;
                }
                mixed = max(mix(hd, broad_1, vec3(0.25)) + ((hd - textureGrad(_4326, input_diffuseUv, _3021 * 10.0, _3024 * 10.0).xyz) * 0.3400000035762786865234375), hd * 0.550000011920928955078125) * clamp(1.0 + (mix(3.25, 2.75, grainWeight_1) * (dot(mixed - broad_1, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) / (dot(mixed + broad_1, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) + 0.02500000037252902984619140625))), 0.23000000417232513427734375, 2.5);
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
            vec4 _4292 = diffuse;
            _4292.x = _1729.x;
            _4292.y = _1729.y;
            _4292.z = _1729.z;
            diffuse = _4292;
        }
        float alpha = diffuse.w * input_color.w;
        float _3904 = fwidth(alpha);
        bool authoredTerrain;
        if (push.normal2.w > 0.0)
        {
            authoredTerrain = _3904 > 0.00200000009499490261077880859375;
        }
        else
        {
            authoredTerrain = false;
        }
        if (authoredTerrain)
        {
            if (fract(sin(dot(gl_FragCoord.xy, vec2(12.98980045318603515625, 78.233001708984375)) + push.normal2.w) * 43758.546875) > clamp(((alpha - cAlphaReference) / _3904) + 0.5, 0.0, 1.0))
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
        vec3 _3905;
        if (_1799)
        {
            _3905 = diffuse.xyz;
        }
        else
        {
            _3905 = mix(pow(max((diffuse.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), diffuse.xyz * vec3(0.077399380505084991455078125), step(diffuse.xyz, vec3(0.040449999272823333740234375)));
        }
        vec3 albedo_1 = (_3905 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375)))) * input_fade;
        if (hdLandscape)
        {
            modulation = vec3(1.0);
        }
        else
        {
            vec4 sampled = texture(_4326, input_lightmapUv);
            vec3 _1845 = sampled.xyz;
            vec3 _3937;
            if (_1799)
            {
                _3937 = _1845;
            }
            else
            {
                _3937 = mix(pow(max((_1845 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1845 * vec3(0.077399380505084991455078125), step(_1845, vec3(0.040449999272823333740234375)));
            }
            modulation = _3937;
        }
        vec4 _4215;
        vec4 _4216;
        vec4 _4217;
        if (push.normal0.w > 3.5)
        {
            _4215 = vec4(0.0);
            _4216 = vec4(0.0);
            _4217 = vec4(0.0);
            vec3 _3957;
            if (_1799)
            {
                _3957 = diffuse.xyz;
            }
            else
            {
                _3957 = mix(pow(max((diffuse.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), diffuse.xyz * vec3(0.077399380505084991455078125), step(diffuse.xyz, vec3(0.040449999272823333740234375)));
            }
            entryPointParam_fragmentMain_baseColour = _4215;
            entryPointParam_fragmentMain_normal = _4216;
            entryPointParam_fragmentMain_material = _4217;
            entryPointParam_fragmentMain_baked = vec4(_3957 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375))), 1.0);
        }
        else
        {
            vec3 albedo;
            if (push.normal0.w > 2.5)
            {
                vec4 sampled_1 = texture(_4326, input_lightmapUv);
                vec3 _1900 = sampled_1.xyz;
                vec3 _3989;
                if (_1799)
                {
                    _3989 = _1900;
                }
                else
                {
                    _3989 = mix(pow(max((_1900 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _1900 * vec3(0.077399380505084991455078125), step(_1900, vec3(0.040449999272823333740234375)));
                }
                mixed = vec3(push.material.w, push.material.w, push.material.w);
                albedo = albedo_1 * _3989;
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
                    vec2 dx = _3021 * repeatCount;
                    vec2 dy = _3024 * repeatCount;
                    vec2 p_1 = primary * 6.283185482025146484375;
                    vec4 _2120 = mix(textureGrad(_4324, micro, dx, dy), textureGrad(_4324, micro + vec2(0.375, 0.625), dx, dy), vec4(smoothstep(-0.89999997615814208984375, 0.89999997615814208984375, sin(dot(p_1, vec2(3.0, 2.0))) + (0.699999988079071044921875 * sin(dot(p_1, vec2(-5.0, 7.0)))))));
                    vec4 _4299 = _2120;
                    _4299.w = 0.0;
                    detail = _4299;
                    albedo *= max(0.1500000059604644775390625, 1.0 + (((_2120.w * 2.0) - 1.0) * (1.0 - (0.550000011920928955078125 * smoothstep(0.3499999940395355224609375, 0.699999988079071044921875, albedo.y)))));
                }
                else
                {
                    if (!worldScan)
                    {
                        scanDetail = textureGrad(_4324, primary, _3021, _3024);
                    }
                    detail = scanDetail;
                }
                if (varyGround)
                {
                    vec4 _2162 = vec4(grainWeight);
                    detail = mix(detail, textureGrad(_4324, shifted, _3021, _3024), _2162);
                    if (grainWeight_1 > 0.0)
                    {
                        vec2 _2168 = _3021 * 6.0;
                        vec2 _2169 = _3024 * 6.0;
                        detail = mix(detail, mix(textureGrad(_4324, grainUv, _2168, _2169), textureGrad(_4324, grainUv + vec2(0.375, 0.625), _2168, _2169), _2162), vec4(grainWeight_1));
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
                vec2 _4041 = dFdx(primary);
                vec2 _4044 = dFdy(primary);
                vec3 _4014 = cross(dFdy(input_surfacePosition), _1917);
                vec3 _4015 = cross(_1917, dFdx(input_surfacePosition));
                vec3 _4020 = (_4014 * _4041.x) + (_4015 * _4044.x);
                vec3 _4025 = (_4014 * _4041.y) + (_4015 * _4044.y);
                float _4030 = inversesqrt(max(max(dot(_4020, _4020), dot(_4025, _4025)), 9.9999999392252902907785028219223e-09));
                vec3 tangentAxis = _4020 * _4030;
                vec3 bitangentAxis = _4025 * _4030;
                if (authored)
                {
                    vec3 _2264 = tangentAxis;
                    float _2266 = dot(_2264, _2264);
                    float _2269 = dot(bitangentAxis, bitangentAxis);
                    vec2 _2278 = inversesqrt(max(vec2(_2266, _2269), vec2(max(1.000000016862383526387164645044e-16, max(_2266, _2269) * 9.9999999747524270787835121154785e-07))));
                    tangentAxis = _2264 * _2278.x;
                    bitangentAxis *= _2278.y;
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
            vec3 _4047 = dFdx(mapped);
            vec3 _4050 = dFdy(mapped);
            float _2430 = amount;
            float _2437 = sqrt(min(1.0, (_2430 * _2430) + min((dot(_4047, _4047) + dot(_4050, _4050)) * 0.5, 0.180000007152557373046875)));
            _4215 = vec4(albedo, occlusion);
            float transmission;
            if (foliage)
            {
                transmission = clamp((6.0 * (diffuse.y - diffuse.x)) / max(diffuse.y, 0.001000000047497451305389404296875), 0.0, 1.0);
            }
            else
            {
                transmission = 0.0;
            }
            _4216 = vec4((normalize(mapped) * 0.5) + vec3(0.5), transmission);
            if (maskedFixture)
            {
                uint lo = uint((-1.0) - push.material.x);
                uint hi = uint(push.material.y);
                float _4065 = float(lo & 255u);
                vec3 _4058 = vec3(_4065, float((lo >> 8u) & 255u), float(lo >> 16u));
                float _4073 = float(hi & 255u);
                vec3 _4059 = vec3(_4073, float((hi >> 8u) & 255u), float(hi >> 16u));
                bool _4080 = _4065 > _4073;
                if (_4080)
                {
                    vec3 _4082 = _4058;
                    vec3 _4085 = _4059;
                    vec3 _4303 = _4082;
                    _4303.x = _4085.x;
                    _4058 = _4303;
                    _4085.x = _4082.x;
                    _4059 = _4085;
                }
                vec3 _4060;
                if (_4080)
                {
                    _4060 = input_diffuseUv.yxx;
                }
                else
                {
                    _4060 = input_diffuseUv.xyy;
                }
                vec3 _4096 = fract(_4060) * 255.0;
                float _4097 = _4096.x;
                bool _4061;
                if (_4097 >= _4058.x)
                {
                    _4061 = _4097 <= _4059.x;
                }
                else
                {
                    _4061 = false;
                }
                if (_4061)
                {
                    float _4109 = _4096.y;
                    if (_4109 >= _4058.y)
                    {
                        _4061 = _4109 <= _4059.y;
                    }
                    else
                    {
                        _4061 = false;
                    }
                    if (_4061)
                    {
                        _4061 = true;
                    }
                    else
                    {
                        float _4122 = _4096.z;
                        if (_4122 >= _4058.z)
                        {
                            _4061 = _4122 <= _4059.z;
                        }
                        else
                        {
                            _4061 = false;
                        }
                    }
                }
                else
                {
                    _4061 = false;
                }
                emits = _4061;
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
                    grainWeight_1 = _2437;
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
                amount = _2437;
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
            _4217 = vec4(metallic, specular, max(amount, 0.015625), float(shadingModel) * 0.0039215688593685626983642578125);
            if (worldScan)
            {
                vec4 _4306 = _4215;
                _4306.w = _4306.w * input_fade;
                _4215 = _4306;
                vec4 _2724 = _4216;
                vec3 _2727 = _2724.xyz * input_fade;
                vec4 _4310 = _2724;
                _4310.x = _2727.x;
                _4310.y = _2727.y;
                _4310.z = _2727.z;
                _4216 = _4310;
                vec4 _2735 = _4217;
                vec3 _2738 = _2735.xyz * input_fade;
                vec4 _4316 = _2735;
                _4316.x = _2738.x;
                _4316.y = _2738.y;
                _4316.z = _2738.z;
                _4217 = _4316;
            }
            entryPointParam_fragmentMain_baseColour = _4215;
            entryPointParam_fragmentMain_normal = _4216;
            entryPointParam_fragmentMain_material = _4217;
            entryPointParam_fragmentMain_baked = vec4(mixed, 1.0);
        }
    }
}

