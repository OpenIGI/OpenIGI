#version 430
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

struct _Array_std140_vector_float_4_4
{
    vec4 data[4];
};

struct _Array_std140_vector_float_4_7
{
    vec4 data[7];
};

struct _Array_std140_float4
{
    float data[4];
};

float _10501;

layout(binding = 0, std140) uniform SLANG_ParameterGroup_Globals_std140
{
    _Array_std140_vector_float_4_4 uClipmapOrigin;
    _Array_std140_vector_float_4_7 uSkySh;
    vec4 uUnproject;
    vec4 uPrevUnproject;
    vec3 uViewToWorld0;
    vec3 uViewToWorld1;
    vec3 uViewToWorld2;
    vec3 uCameraToCache;
    vec3 uTraceOrigin;
    vec3 uPrevWorldToView0;
    vec3 uPrevWorldToView1;
    vec3 uPrevWorldToView2;
    vec3 uPrevCameraToCache;
    vec3 uColourWorldToView0;
    vec3 uColourWorldToView1;
    vec3 uColourWorldToView2;
    vec3 uColourCameraToCache;
    vec3 uAtlasSize;
    vec3 uLookupMin;
    vec3 uSkyColour;
    vec3 uGroundSun;
    _Array_std140_float4 uClipmapRange;
    int uShadowLevels;
    int uShadowResolution;
    int uLookupBuckets;
    float uLookupCell;
    int uScreenWidth;
    int uScreenHeight;
    int uProbeStep;
    float uMaxRayIntensity;
    int uScreenTraceSteps;
    float uScreenTraceDistance;
    float uScreenThickness;
    int uSkyShValid;
    float uBounceScale;
    int uDebugSource;
    vec4 uTerrainMap0;
    vec4 uTerrainMap1;
    vec4 uShelterMap0;
    vec4 uShelterMap1;
    vec4 uShelterMap2;
    int uHasHistory;
    int uFrameIndex;
    int uMaxAccumulated;
    int uHasVelocity;
    int uGatherPass;
} Globals;

layout(binding = 1, std430) restrict buffer RWStructuredBuffer
{
    ivec2 _member0[];
} uCells;

layout(binding = 2, std430) restrict buffer uCellPages
{
    int _member0[];
} uCellPages_1;

layout(binding = 0, std430) restrict readonly buffer StructuredBuffer
{
    vec4 _member0[];
} uPages;

layout(binding = 0, rgba16f) uniform restrict writeonly image2D uIndirect;
layout(binding = 1, rgba16f) uniform restrict writeonly image2D uPosition;
layout(binding = 5) uniform sampler2D _10506;
layout(binding = 6) uniform sampler2D _10508;
layout(binding = 8) uniform sampler2D _10511;
layout(binding = 9) uniform sampler2D _10513;
layout(binding = 3) uniform sampler3D _10515;
layout(binding = 12) uniform sampler2D _10518;
layout(binding = 0) uniform sampler2D _10521;
layout(binding = 1) uniform sampler2D _10523;
layout(binding = 2) uniform sampler2D _10525;
layout(binding = 4) uniform sampler2D _10527;
layout(binding = 13) uniform sampler2D _10530;
layout(binding = 10) uniform sampler2D _10533;
layout(binding = 11) uniform sampler2D _10535;
layout(binding = 7) uniform sampler2D _10538;

void main()
{
    bool _8120 = false;
    bool _8022 = false;
    bool _7924 = false;
    bool _7826 = false;
    bool _7728 = false;
    bool _7630 = false;
    bool _7532 = false;
    bool _6266 = false;
    bool _6156 = false;
    bool _6075 = false;
    {
        ivec2 _173 = ivec2(gl_GlobalInvocationID.xy);
        ivec2 grid = (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) + ivec2(Globals.uProbeStep - 1)) / ivec2(Globals.uProbeStep);
        bool ownMotion;
        if (_173.x >= grid.x)
        {
            ownMotion = true;
        }
        else
        {
            ownMotion = _173.y >= grid.y;
        }
        if (!(ownMotion))
        {
            vec3 world;
            vec3 viewPosition;
            vec3 worldNormal;
            bool _4616;
            {
                world = vec3(0.0);
                viewPosition = vec3(0.0);
                worldNormal = vec3(0.0, 0.0, 1.0);
                uint _4688 = uint(Globals.uFrameIndex);
                uint _4689 = _4688 & 7u;
                vec2 _4645 = (vec2(min(((_173 * ivec2(Globals.uProbeStep)) + min(ivec2(floor(((vec2(float(_4689), float((((_4688 & 1u) << uint(2)) | (_4688 & 2u)) | ((_4689 >> uint(2)) & 1u))) + vec2(0.5)) * vec2(0.125)) * float(Globals.uProbeStep))), ivec2(Globals.uProbeStep - 1))), (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) - ivec2(1)))) + vec2(0.5)) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                vec4 _4715 = textureLod(_10506, _4645, 0.0);
                float _4716 = _4715.x;
                if (_4716 <= 0.0)
                {
                    _4616 = false;
                }
                else
                {
                    float _4735 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * _4716)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                    vec2 _4738 = (_4645 * 2.0) - vec2(1.0);
                    vec3 _4750 = vec3((_4738.x * _4735) / Globals.uUnproject.x, ((-1.0) * (_4738.y * _4735)) / Globals.uUnproject.y, _4735);
                    viewPosition = _4750;
                    vec3 _4668 = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _4750.x)) + (Globals.uViewToWorld1 * _4750.y)) + (Globals.uViewToWorld2 * _4750.z);
                    world = _4668;
                    vec3 _4678 = normalize((textureLod(_10508, _4645, 0.0).xyz * 2.0) - vec3(1.0));
                    worldNormal = _4678;
                    vec3 _4752;
                    {
                        vec3 _4758 = -normalize(_4668 - Globals.uCameraToCache);
                        float _4759 = dot(_4678, _4758);
                        if (_4759 >= 0.0)
                        {
                            _4752 = _4678;
                        }
                        else
                        {
                            vec3 _4796;
                            {
                                vec2 _4810 = vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                                vec2 _4812 = vec2(_4810.x, 0.0);
                                vec2 _4813 = _4645 + _4812;
                                float _4895 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _4813, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4898 = (_4813 * 2.0) - vec2(1.0);
                                vec3 _4910 = vec3((_4898.x * _4895) / Globals.uUnproject.x, ((-1.0) * (_4898.y * _4895)) / Globals.uUnproject.y, _4895);
                                vec2 _4817 = _4645 - _4812;
                                float _4932 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _4817, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4935 = (_4817 * 2.0) - vec2(1.0);
                                vec3 _4947 = vec3((_4935.x * _4932) / Globals.uUnproject.x, ((-1.0) * (_4935.y * _4932)) / Globals.uUnproject.y, _4932);
                                vec2 _4822 = vec2(0.0, _4810.y);
                                vec2 _4823 = _4645 + _4822;
                                float _4969 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _4823, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4972 = (_4823 * 2.0) - vec2(1.0);
                                vec3 _4984 = vec3((_4972.x * _4969) / Globals.uUnproject.x, ((-1.0) * (_4972.y * _4969)) / Globals.uUnproject.y, _4969);
                                vec2 _4827 = _4645 - _4822;
                                float _5006 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _4827, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _5009 = (_4827 * 2.0) - vec2(1.0);
                                vec3 _5021 = vec3((_5009.x * _5006) / Globals.uUnproject.x, ((-1.0) * (_5009.y * _5006)) / Globals.uUnproject.y, _5006);
                                vec3 _4797;
                                if (abs(_4910.z - _4750.z) < abs(_4750.z - _4947.z))
                                {
                                    _4797 = _4910 - _4750;
                                }
                                else
                                {
                                    _4797 = _4750 - _4947;
                                }
                                vec3 _4798;
                                if (abs(_4984.z - _4750.z) < abs(_4750.z - _5021.z))
                                {
                                    _4798 = _4984 - _4750;
                                }
                                else
                                {
                                    _4798 = _4750 - _5021;
                                }
                                vec3 _4856 = _4797;
                                vec3 _4858 = cross(_4856, _4798);
                                float _4859 = dot(_4858, _4858);
                                if (_4859 <= 9.9999996826552253889678874634872e-21)
                                {
                                    _4796 = vec3(0.0);
                                }
                                else
                                {
                                    vec3 _4864 = _4858 * inversesqrt(_4859);
                                    if (dot(_4864, _4750) > 0.0)
                                    {
                                        _4797 = -_4864;
                                    }
                                    else
                                    {
                                        _4797 = _4864;
                                    }
                                    _4796 = _4797;
                                }
                            }
                            vec3 _4777 = ((Globals.uViewToWorld0 * _4796.x) + (Globals.uViewToWorld1 * _4796.y)) + (Globals.uViewToWorld2 * _4796.z);
                            bool _4753;
                            if (dot(_4777, _4777) < 0.5)
                            {
                                _4753 = true;
                            }
                            else
                            {
                                _4753 = dot(_4678, _4777) <= 0.0;
                            }
                            if (_4753)
                            {
                                _4752 = -_4678;
                            }
                            else
                            {
                                _4752 = normalize(_4678 - (_4758 * (2.0 * _4759)));
                            }
                        }
                    }
                    worldNormal = _4752;
                    _4616 = true;
                }
            }
            vec3 nMin;
            float nCount;
            if (Globals.uGatherPass == 0)
            {
                if (_4616)
                {
                    vec2 _5023;
                    {
                        if (Globals.uFrameIndex <= 0)
                        {
                            _5023 = vec2(0.5);
                        }
                        else
                        {
                            float _5038 = float(((uint(_173.x) * 73856093u) ^ (uint(_173.y) * 19349663u)) & 65535u);
                            uint _5041 = uint(Globals.uFrameIndex & 65535);
                            uint _5058 = (_5041 << 16u) | (_5041 >> 16u);
                            uint _5063 = ((_5058 & 1431655765u) << 1u) | ((_5058 & 2863311530u) >> 1u);
                            uint _5068 = ((_5063 & 858993459u) << 2u) | ((_5063 & 3435973836u) >> 2u);
                            uint _5073 = ((_5068 & 252645135u) << 4u) | ((_5068 & 4042322160u) >> 4u);
                            _5023 = fract(vec2(fract(float(_5041) * 0.61803400516510009765625), float(((_5073 & 16711935u) << 8u) | ((_5073 & 4278255360u) >> 8u)) * 2.3283064365386962890625e-10) + vec2(_5038 * 1.52587890625e-05, fract(_5038 * 2.4689239580766297876834869384766e-05)));
                        }
                    }
                    vec3 _5082;
                    {
                        vec3 _10368;
                        vec3 _10369;
                        vec3 _10370;
                        {
                            vec3 _10383 = worldNormal;
                            if (worldNormal.z < (-0.99999988079071044921875))
                            {
                                _10368 = vec3(0.0, -1.0, 0.0);
                                _10369 = vec3(-1.0, 0.0, 0.0);
                                _10370 = _10383;
                            }
                            else
                            {
                                float _5152 = 1.0 / (1.0 + worldNormal.z);
                                float _5154 = -worldNormal.x;
                                float _5157 = (_5154 * worldNormal.y) * _5152;
                                _10368 = vec3(1.0 - ((worldNormal.x * worldNormal.x) * _5152), _5157, _5154);
                                _10369 = vec3(_5157, 1.0 - ((worldNormal.y * worldNormal.y) * _5152), -worldNormal.y);
                                _10370 = _10383;
                            }
                        }
                        vec3 _10469 = _10368;
                        vec3 _10470 = _10369;
                        vec3 _10471 = _10370;
                        vec3 _10403 = vec3(dot(Globals.uViewToWorld0, worldNormal), dot(Globals.uViewToWorld1, worldNormal), dot(Globals.uViewToWorld2, worldNormal));
                        vec3 _10404 = world;
                        bool _5119;
                        if (Globals.uShadowLevels > 0)
                        {
                            _5119 = Globals.uLookupBuckets > 0;
                        }
                        else
                        {
                            _5119 = false;
                        }
                        if (!_5119)
                        {
                            _5082 = vec3(0.0);
                        }
                        else
                        {
                            vec3 _10409 = vec3(0.0);
                            float _10410 = 0.0;
                            vec3 _10411 = vec3(0.0);
                            float _10412 = 0.0;
                            vec3 _10413 = vec3(0.0);
                            float _10414 = 0.0;
                            float _10415 = 0.0;
                            int _5085 = 0;
                            int _5197;
                            vec3 _5198;
                            bool _5199;
                            vec3 _5200;
                            float _5201;
                            vec3 _5202;
                            float _5203;
                            bool _5204;
                            vec3 _5205;
                            vec2 _5207;
                            float _5209;
                            vec3 _5210;
                            vec3 _5211;
                            bool _5474;
                            bool _5475;
                            vec3 _5476;
                            float _5479;
                            bool _5480;
                            vec3 _6057;
                            float _6076;
                            bool _6079;
                            bool _6080;
                            float _6082;
                            float _6157;
                            bool _6159;
                            float _6267;
                            bool _6268;
                            float _6389;
                            bool _6414;
                            float _6452;
                            float _6477;
                            bool _6502;
                            float _6540;
                            bool _6570;
                            ivec2 _6575;
                            bool _6586;
                            bool _6587;
                            vec3 _6589[4];
                            float _6592;
                            ivec2 _6957;
                            vec3 _7054;
                            vec3 _7073;
                            vec3 _7125;
                            vec3 _7176;
                            bool _7195;
                            bool _7261;
                            float _7299;
                            bool _7324;
                            bool _7340;
                            bool _7406;
                            float _7444;
                            bool _7469;
                            vec3 _7485;
                            bool _7486;
                            float _7488;
                            vec3 _7492;
                            bool _7535;
                            float _7631;
                            bool _7633;
                            float _7729;
                            bool _7731;
                            float _7827;
                            bool _7829;
                            float _7925;
                            bool _7927;
                            float _8023;
                            bool _8025;
                            float _8121;
                            bool _8123;
                            bool _8223;
                            ivec2 _8228;
                            bool _8239;
                            bool _8240;
                            vec3 _8242[4];
                            float _8245;
                            ivec2 _8610;
                            bool _8712;
                            bool _8718;
                            ivec2 _8719;
                            bool _8723;
                            bool _8732;
                            bool _8733;
                            bool _8734;
                            bool _8735;
                            bool _8736;
                            ivec2 _8966;
                            vec3 _9063;
                            vec3 _9081;
                            vec3 _9099;
                            for (;;)
                            {
                                if (!(_5085 < 16))
                                {
                                    break;
                                }
                                vec3 _10280 = vec3(0.0);
                                float _10281 = 0.0;
                                vec3 _10282 = vec3(0.0);
                                float _10283 = 0.0;
                                bool _10284 = false;
                                bool _10285 = false;
                                bool _10286 = false;
                                vec2 _5235 = (vec2(float(_5085 - 4 * (_5085 / 4)), float(_5085 / 4)) + _5023) * vec2(0.25);
                                float _5237 = 6.283185482025146484375 * _5235.x;
                                float _5239 = sqrt(_5235.y);
                                float _5243 = sqrt(max(0.0, 1.0 - (_5239 * _5239)));
                                vec3 _5460 = ((_10469 * (_5243 * cos(_5237))) + (_10470 * (_5243 * sin(_5237)))) + (_10471 * _5239);
                                if (Globals.uScreenTraceSteps > 0)
                                {
                                    vec3 _5472 = vec3(dot(Globals.uViewToWorld0, _5460), dot(Globals.uViewToWorld1, _5460), dot(Globals.uViewToWorld2, _5460));
                                    {
                                        _5200 = vec3(0.0);
                                        if (Globals.uScreenTraceSteps <= 0)
                                        {
                                            _5475 = true;
                                        }
                                        else
                                        {
                                            _5475 = _5472.z == 0.0;
                                        }
                                        if (_5475)
                                        {
                                            _5474 = false;
                                        }
                                        else
                                        {
                                            vec3 _5498 = viewPosition + (_10403 * 0.0199999995529651641845703125);
                                            vec3 _5502 = _5498 + (_5472 * Globals.uScreenTraceDistance);
                                            if (_5502.z < (Globals.uUnproject.z + 0.00999999977648258209228515625))
                                            {
                                                _5476 = _5498 + (_5472 * (((Globals.uUnproject.z + 0.00999999977648258209228515625) - _5498.z) / _5472.z));
                                            }
                                            else
                                            {
                                                _5476 = _5502;
                                            }
                                            if (_5476.z <= Globals.uUnproject.z)
                                            {
                                                _5474 = false;
                                            }
                                            else
                                            {
                                                float _5865 = _5498.z;
                                                vec2 _5876 = (vec2((_5498.x * Globals.uUnproject.x) / _5865, ((-1.0) * (_5498.y * Globals.uUnproject.y)) / _5865) * 0.5) + vec2(0.5);
                                                vec2 _5531 = ((vec2((_5476.x * Globals.uUnproject.x) / _5476.z, ((-1.0) * (_5476.y * Globals.uUnproject.y)) / _5476.z) * 0.5) + vec2(0.5)) - _5876;
                                                int _5546 = int(clamp(length(_5531 / (vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight)))), 1.0, float(Globals.uScreenTraceSteps)));
                                                float _5548 = 1.0 / float(_5546);
                                                float _5565 = fract(52.98291778564453125 * fract(dot((_5876 * vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight))) + vec2(5.588237762451171875 * float(Globals.uFrameIndex & 63)), vec2(0.067110560834407806396484375, 0.005837149918079376220703125))));
                                                float _5477 = 0.0;
                                                int _5478 = 1;
                                                for (;;)
                                                {
                                                    if (!(_5478 <= 256))
                                                    {
                                                        _5479 = -1.0;
                                                        break;
                                                    }
                                                    if (_5478 > _5546)
                                                    {
                                                        _5479 = -1.0;
                                                        break;
                                                    }
                                                    float _5582 = _5548 * (float(_5478) + _5565);
                                                    if (_5582 > 1.0)
                                                    {
                                                        _5479 = -1.0;
                                                        break;
                                                    }
                                                    vec2 _5587 = _5876 + (_5531 * _5582);
                                                    if (any(lessThan(_5587, vec2(0.0))))
                                                    {
                                                        _5475 = true;
                                                    }
                                                    else
                                                    {
                                                        _5475 = any(greaterThan(_5587, vec2(1.0)));
                                                    }
                                                    if (_5475)
                                                    {
                                                        _5479 = -1.0;
                                                        break;
                                                    }
                                                    float _5598 = _5498.z;
                                                    float _5917 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _5587, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                    vec2 _5920 = (_5587 * 2.0) - vec2(1.0);
                                                    vec3 _5932 = vec3(_10501, _10501, _5917);
                                                    float _5606 = _5932.z;
                                                    float _5607 = (1.0 / mix(1.0 / _5598, 1.0 / _5476.z, _5582)) - _5606;
                                                    if (_5607 > 0.0)
                                                    {
                                                        _5480 = _5607 < (Globals.uScreenThickness + (_5606 * 0.0199999995529651641845703125));
                                                    }
                                                    else
                                                    {
                                                        _5480 = false;
                                                    }
                                                    if (_5480)
                                                    {
                                                        _5479 = _5477;
                                                        float _5481 = _5582;
                                                        int _5482 = 0;
                                                        for (;;)
                                                        {
                                                            if (!(_5482 < 4))
                                                            {
                                                                break;
                                                            }
                                                            float _5629 = _5481;
                                                            float _5631 = (_5479 + _5629) * 0.5;
                                                            vec2 _5637 = _5876 + (_5531 * _5631);
                                                            float _5954 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _5637, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                            vec2 _5957 = (_5637 * 2.0) - vec2(1.0);
                                                            if (((1.0 / mix(1.0 / _5598, 1.0 / _5476.z, _5631)) - vec3(_10501, _10501, _5954).z) > 0.0)
                                                            {
                                                                _5481 = _5631;
                                                            }
                                                            else
                                                            {
                                                                _5479 = _5631;
                                                            }
                                                            _5482++;
                                                            continue;
                                                        }
                                                        _5479 = _5481;
                                                        break;
                                                    }
                                                    _5477 = _5582;
                                                    _5478++;
                                                    continue;
                                                }
                                                if (_5479 <= 0.0)
                                                {
                                                    _5474 = false;
                                                }
                                                else
                                                {
                                                    vec2 _5667 = _5876 + (_5531 * _5479);
                                                    vec3 _5676 = (textureLod(_10508, _5667, 0.0).xyz * 2.0) - vec3(1.0);
                                                    vec3 _5981 = vec3(dot(Globals.uViewToWorld0, _5676), dot(Globals.uViewToWorld1, _5676), dot(Globals.uViewToWorld2, _5676));
                                                    if (dot(_5981, _5472) >= 0.0)
                                                    {
                                                        _5474 = false;
                                                    }
                                                    else
                                                    {
                                                        float _6003 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _5667, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                        vec2 _6006 = (_5667 * 2.0) - vec2(1.0);
                                                        vec3 _6018 = vec3((_6006.x * _6003) / Globals.uUnproject.x, ((-1.0) * (_6006.y * _6003)) / Globals.uUnproject.y, _6003);
                                                        vec3 _5701 = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _6018.x)) + (Globals.uViewToWorld1 * _6018.y)) + (Globals.uViewToWorld2 * _6018.z);
                                                        float _5704 = _5701.x;
                                                        float _5712 = _5701.y;
                                                        float _5720 = _5701.z;
                                                        vec3 _5725 = ((Globals.uColourWorldToView0 * (_5704 - Globals.uColourCameraToCache.x)) + (Globals.uColourWorldToView1 * (_5712 - Globals.uColourCameraToCache.y))) + (Globals.uColourWorldToView2 * (_5720 - Globals.uColourCameraToCache.z));
                                                        if (Globals.uHasHistory == 0)
                                                        {
                                                            _5475 = true;
                                                        }
                                                        else
                                                        {
                                                            _5475 = _5725.z <= Globals.uUnproject.z;
                                                        }
                                                        if (_5475)
                                                        {
                                                            _5474 = false;
                                                        }
                                                        else
                                                        {
                                                            float _6026 = _5725.z;
                                                            vec2 _6037 = (vec2((_5725.x * Globals.uUnproject.x) / _6026, ((-1.0) * (_5725.y * Globals.uUnproject.y)) / _6026) * 0.5) + vec2(0.5);
                                                            if (any(lessThan(_6037, vec2(0.0))))
                                                            {
                                                                _5475 = true;
                                                            }
                                                            else
                                                            {
                                                                _5475 = any(greaterThan(_6037, vec2(1.0)));
                                                            }
                                                            if (_5475)
                                                            {
                                                                _5474 = false;
                                                            }
                                                            else
                                                            {
                                                                vec3 _5770 = ((Globals.uPrevWorldToView0 * (_5704 - Globals.uPrevCameraToCache.x)) + (Globals.uPrevWorldToView1 * (_5712 - Globals.uPrevCameraToCache.y))) + (Globals.uPrevWorldToView2 * (_5720 - Globals.uPrevCameraToCache.z));
                                                                float _5771 = _5770.z;
                                                                if (_5771 <= Globals.uUnproject.z)
                                                                {
                                                                    _5474 = false;
                                                                }
                                                                else
                                                                {
                                                                    float _6045 = _5770.z;
                                                                    vec4 _5804 = texelFetch(_10511, ivec3(clamp(ivec2(((vec2((_5770.x * Globals.uUnproject.x) / _6045, ((-1.0) * (_5770.y * Globals.uUnproject.y)) / _6045) * 0.5) + vec2(0.5)) * vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight))) / ivec2(Globals.uProbeStep), ivec2(0), ((ivec2(Globals.uScreenWidth, Globals.uScreenHeight) + ivec2(Globals.uProbeStep - 1)) / ivec2(Globals.uProbeStep)) - ivec2(1)), 0).xy, 0);
                                                                    if (_5804.w <= 0.0)
                                                                    {
                                                                        _5475 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _5475 = abs(dot((_5804.xyz + Globals.uPrevCameraToCache) - _5701, normalize(((Globals.uViewToWorld0 * _5981.x) + (Globals.uViewToWorld1 * _5981.y)) + (Globals.uViewToWorld2 * _5981.z)))) > max(0.100000001490116119384765625, 2.0 * (((2.0 * _5771) * float(Globals.uProbeStep)) / (Globals.uUnproject.y * float(Globals.uScreenHeight))));
                                                                    }
                                                                    if (_5475)
                                                                    {
                                                                        _5474 = false;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec4 _5848 = textureLod(_10513, _6037, 0.0);
                                                                        if (_5848.w < 0.5)
                                                                        {
                                                                            _5474 = false;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec3 _5854 = _5848.xyz;
                                                                            float _6064 = max(_5848.x, max(_5848.y, _5848.z));
                                                                            if (_6064 > Globals.uMaxRayIntensity)
                                                                            {
                                                                                _6057 = _5854 * (Globals.uMaxRayIntensity / _6064);
                                                                            }
                                                                            else
                                                                            {
                                                                                _6057 = _5854;
                                                                            }
                                                                            _5200 = _6057;
                                                                            _5474 = true;
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (_5474)
                                    {
                                        _5197 = 1;
                                        _5198 = _5200;
                                    }
                                    else
                                    {
                                        _5197 = 0;
                                        _5198 = vec3(0.0);
                                    }
                                    _5199 = _5474;
                                }
                                else
                                {
                                    _5199 = false;
                                    _5197 = 0;
                                    _5198 = vec3(0.0);
                                }
                                if (!_5199)
                                {
                                    _6075 = false;
                                    {
                                        _5202 = _10404;
                                        if (Globals.uShadowLevels <= 0)
                                        {
                                            _6075 = true;
                                            _6076 = 1.0;
                                        }
                                        else
                                        {
                                            vec3 _6099 = _10404 + ((worldNormal * Globals.uClipmapOrigin.data[0].w) * 1.5);
                                            float _6110 = (Globals.uClipmapOrigin.data[0].w * float(Globals.uShadowResolution)) * float(1 << (Globals.uShadowLevels - 1));
                                            int _6077 = 0;
                                            float _6078 = 0.0;
                                            for (;;)
                                            {
                                                if (_6077 < 64)
                                                {
                                                    _6079 = _6078 < _6110;
                                                }
                                                else
                                                {
                                                    _6079 = false;
                                                }
                                                if (!_6079)
                                                {
                                                    break;
                                                }
                                                vec3 _6127 = _6099 + (_5460 * _6078);
                                                _6156 = false;
                                                {
                                                    _6080 = false;
                                                    _6082 = Globals.uClipmapOrigin.data[0].w;
                                                    int _6158 = 0;
                                                    for (;;)
                                                    {
                                                        bool _6170_ladder_break = false;
                                                        {
                                                            if (!(_6158 < Globals.uShadowLevels))
                                                            {
                                                                _6170_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                vec3 _6185 = (_6127 - Globals.uClipmapOrigin.data[_6158].xyz) / vec3(Globals.uClipmapOrigin.data[_6158].w);
                                                                if (any(lessThan(_6185, vec3(0.5))))
                                                                {
                                                                    _6159 = true;
                                                                }
                                                                else
                                                                {
                                                                    _6159 = any(greaterThan(_6185, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                }
                                                                if (!(_6159))
                                                                {
                                                                    _6080 = true;
                                                                    _6082 = Globals.uClipmapOrigin.data[_6158].w;
                                                                    _6156 = true;
                                                                    _6157 = ((textureLod(_10515, vec3(_6185.x / float(Globals.uShadowResolution), _6185.y / float(Globals.uShadowResolution), ((float(_6158) * float(Globals.uShadowResolution)) + _6185.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6158];
                                                                    _6170_ladder_break = true;
                                                                }
                                                            }
                                                        }
                                                        if (_6170_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _6158++;
                                                        continue;
                                                    }
                                                    if (!(_6156))
                                                    {
                                                        _6156 = true;
                                                        _6157 = 1000000.0;
                                                    }
                                                }
                                                if (!_6080)
                                                {
                                                    _6075 = true;
                                                    _6076 = 1.0;
                                                    break;
                                                }
                                                float _6261 = (0.5 * _6082) * clamp(_6078 / max(2.0 * _6082, 9.9999999747524270787835121154785e-07), 0.0, 1.0);
                                                float _6083 = max((_6078 + _6157) - _6261, 0.0);
                                                if (_6157 < _6261)
                                                {
                                                    _5202 = _6099 + (_5460 * _6083);
                                                    _6075 = true;
                                                    _6076 = 0.0;
                                                    break;
                                                }
                                                _6077++;
                                                _6078 += max(_6157, _6082 * 0.25);
                                                continue;
                                            }
                                            if (!(_6075))
                                            {
                                                _6075 = true;
                                                _6076 = 1.0;
                                            }
                                        }
                                    }
                                    bool _5268 = _6076 <= 0.5;
                                    vec3 _5270 = world + (worldNormal * 0.100000001490116119384765625);
                                    if (_5268)
                                    {
                                        _5203 = length(_5202 - world);
                                    }
                                    else
                                    {
                                        _5203 = 1000000015047466219876688855040.0;
                                    }
                                    vec3 _5279 = _5270 + Globals.uTraceOrigin;
                                    _6266 = false;
                                    {
                                        if (Globals.uTerrainMap0.w < 0.5)
                                        {
                                            _6268 = true;
                                        }
                                        else
                                        {
                                            _6268 = _5460.z > (-0.00999999977648258209228515625);
                                        }
                                        if (_6268)
                                        {
                                            _6268 = true;
                                        }
                                        else
                                        {
                                            _6268 = Globals.uTerrainMap0.z <= 0.0;
                                        }
                                        if (_6268)
                                        {
                                            _6266 = true;
                                            _6267 = -1.0;
                                        }
                                        else
                                        {
                                            float _6297 = 0.5 / Globals.uTerrainMap0.z;
                                            float _6269 = 0.0;
                                            int _6270 = 1;
                                            for (;;)
                                            {
                                                if (!(_6270 <= 64))
                                                {
                                                    break;
                                                }
                                                float _6309 = min(float(_6270) * _6297, 32.0);
                                                vec3 _6311 = _5279 + (_5460 * _6309);
                                                float _10256 = Globals.uTerrainMap1.z;
                                                float _10257 = Globals.uTerrainMap1.w;
                                                vec2 _10258 = Globals.uTerrainMap1.xy;
                                                ivec2 _6413 = ivec2(floor((_6311.xy - Globals.uTerrainMap0.xy) * Globals.uTerrainMap0.z));
                                                if (Globals.uTerrainMap0.w > 0.5)
                                                {
                                                    _6414 = _6413.x >= 0;
                                                }
                                                else
                                                {
                                                    _6414 = false;
                                                }
                                                if (_6414)
                                                {
                                                    _6414 = _6413.y >= 0;
                                                }
                                                else
                                                {
                                                    _6414 = false;
                                                }
                                                if (_6414)
                                                {
                                                    _6414 = _6413.x < int(_10258.x);
                                                }
                                                else
                                                {
                                                    _6414 = false;
                                                }
                                                if (_6414)
                                                {
                                                    _6414 = _6413.y < int(_10258.y);
                                                }
                                                else
                                                {
                                                    _6414 = false;
                                                }
                                                if (_6414)
                                                {
                                                    vec4 _6399 = texelFetch(_10518, ivec3(_6413, 0).xy, 0);
                                                    float _6464 = floor((_6399.z * 255.0) + 0.5) + (floor((_6399.y * 255.0) + 0.5) * 256.0);
                                                    if (_6464 < 0.5)
                                                    {
                                                        _6452 = -1000000015047466219876688855040.0;
                                                    }
                                                    else
                                                    {
                                                        _6452 = _10256 + ((_6464 - 1.0) * _10257);
                                                    }
                                                    _6389 = _6452;
                                                }
                                                else
                                                {
                                                    _6389 = -1000000015047466219876688855040.0;
                                                }
                                                if (_6311.z <= _6389)
                                                {
                                                    float _6272 = _6269;
                                                    float _6273 = _6309;
                                                    int _6274 = 0;
                                                    for (;;)
                                                    {
                                                        if (!(_6274 < 4))
                                                        {
                                                            break;
                                                        }
                                                        float _6327 = _6273;
                                                        float _6329 = (_6272 + _6327) * 0.5;
                                                        vec3 _6331 = _5279 + (_5460 * _6329);
                                                        float _10268 = Globals.uTerrainMap1.z;
                                                        float _10269 = Globals.uTerrainMap1.w;
                                                        vec2 _10270 = Globals.uTerrainMap1.xy;
                                                        ivec2 _6501 = ivec2(floor((_6331.xy - Globals.uTerrainMap0.xy) * Globals.uTerrainMap0.z));
                                                        if (Globals.uTerrainMap0.w > 0.5)
                                                        {
                                                            _6502 = _6501.x >= 0;
                                                        }
                                                        else
                                                        {
                                                            _6502 = false;
                                                        }
                                                        if (_6502)
                                                        {
                                                            _6502 = _6501.y >= 0;
                                                        }
                                                        else
                                                        {
                                                            _6502 = false;
                                                        }
                                                        if (_6502)
                                                        {
                                                            _6502 = _6501.x < int(_10270.x);
                                                        }
                                                        else
                                                        {
                                                            _6502 = false;
                                                        }
                                                        if (_6502)
                                                        {
                                                            _6502 = _6501.y < int(_10270.y);
                                                        }
                                                        else
                                                        {
                                                            _6502 = false;
                                                        }
                                                        if (_6502)
                                                        {
                                                            vec4 _6487 = texelFetch(_10518, ivec3(_6501, 0).xy, 0);
                                                            float _6552 = floor((_6487.z * 255.0) + 0.5) + (floor((_6487.y * 255.0) + 0.5) * 256.0);
                                                            if (_6552 < 0.5)
                                                            {
                                                                _6540 = -1000000015047466219876688855040.0;
                                                            }
                                                            else
                                                            {
                                                                _6540 = _10268 + ((_6552 - 1.0) * _10269);
                                                            }
                                                            _6477 = _6540;
                                                        }
                                                        else
                                                        {
                                                            _6477 = -1000000015047466219876688855040.0;
                                                        }
                                                        if (_6331.z <= _6477)
                                                        {
                                                            _6273 = _6329;
                                                        }
                                                        else
                                                        {
                                                            _6272 = _6329;
                                                        }
                                                        _6274++;
                                                        continue;
                                                    }
                                                    _6266 = true;
                                                    _6267 = _6273;
                                                    break;
                                                }
                                                if (_6309 >= 32.0)
                                                {
                                                    break;
                                                }
                                                if (_6309 >= _5203)
                                                {
                                                    break;
                                                }
                                                _6269 = _6309;
                                                _6270++;
                                                continue;
                                            }
                                            if (!(_6266))
                                            {
                                                _6266 = true;
                                                _6267 = -1.0;
                                            }
                                        }
                                    }
                                    if (_6267 >= 0.0)
                                    {
                                        if (!_5268)
                                        {
                                            _5204 = true;
                                        }
                                        else
                                        {
                                            _5204 = _5203 > _6267;
                                        }
                                    }
                                    else
                                    {
                                        _5204 = false;
                                    }
                                    if (_5204)
                                    {
                                        vec3 _5296 = _5270 + (_5460 * _6267);
                                        float _5302 = 0.5 * Globals.uClipmapOrigin.data[0].w;
                                        {
                                            _5205 = vec3(0.0);
                                            if (Globals.uLookupBuckets <= 0)
                                            {
                                                _6570 = false;
                                            }
                                            else
                                            {
                                                ivec3 _6609 = ivec3(floor((_5296 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                                int _6956 = int((((uint(_6609.x) * 2376512323u) ^ (uint(_6609.y) * 3625334849u)) ^ (uint(_6609.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                                uvec2 _6614 = uvec2(textureSize(_10521, 0));
                                                vec2 _6621 = vec2(float(_6614.x), float(_6614.y));
                                                int _6573 = 0;
                                                float _6574 = 0.0;
                                                for (;;)
                                                {
                                                    if (!(_6573 <= uCells._member0[Globals.uLookupBuckets].y))
                                                    {
                                                        break;
                                                    }
                                                    bool _6635 = _6573 == 0;
                                                    if (_6635)
                                                    {
                                                        _6575 = uCells._member0[_6956];
                                                    }
                                                    else
                                                    {
                                                        int _6961 = uCells._member0[Globals.uLookupBuckets].x + ((_6573 - 1) * 6);
                                                        float _6978 = intBitsToFloat(uCellPages_1._member0[_6961 + 3]) + _5302;
                                                        vec3 _6979 = _5296 - vec3(intBitsToFloat(uCellPages_1._member0[_6961]), intBitsToFloat(uCellPages_1._member0[_6961 + 1]), intBitsToFloat(uCellPages_1._member0[_6961 + 2]));
                                                        if (dot(_6979, _6979) > (_6978 * _6978))
                                                        {
                                                            _6957 = ivec2(0);
                                                        }
                                                        else
                                                        {
                                                            _6957 = ivec2(uCellPages_1._member0[_6961 + 4], uCellPages_1._member0[_6961 + 5]);
                                                        }
                                                        _6575 = _6957;
                                                    }
                                                    int _6576 = 0;
                                                    float _6577 = _6574;
                                                    for (;;)
                                                    {
                                                        bool _6646_ladder_break = false;
                                                        {
                                                            if (!(_6576 < _6575.y))
                                                            {
                                                                _6646_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                int _6657 = _6575.x + _6576;
                                                                int _6660 = uCellPages_1._member0[_6657] * 10;
                                                                if (!((uPages._member0[_6660 + 5].w > 0.5) == _6635))
                                                                {
                                                                    int _6669 = _6660 + 9;
                                                                    vec3 _6673 = _5296 - uPages._member0[_6669].xyz;
                                                                    float _6675 = uPages._member0[_6669].w + _5302;
                                                                    if (!(dot(_6673, _6673) > (_6675 * _6675)))
                                                                    {
                                                                        int _6995 = uCellPages_1._member0[_6657] * 10;
                                                                        vec4 _6584 = uPages._member0[_6995];
                                                                        vec4 _6585 = uPages._member0[_6995 + 1];
                                                                        int _7001 = _6995 + 2;
                                                                        int _7004 = _6995 + 3;
                                                                        int _7007 = _6995 + 4;
                                                                        int _7013 = _6995 + 6;
                                                                        int _7016 = _6995 + 7;
                                                                        int _7019 = _6995 + 8;
                                                                        vec3 _7026 = _5296 - vec3(uPages._member0[_7013].w, uPages._member0[_7016].w, uPages._member0[_7019].w);
                                                                        vec3 _7039 = vec3(dot(uPages._member0[_7013].xyz, _7026), dot(uPages._member0[_7016].xyz, _7026), dot(uPages._member0[_7019].xyz, _7026)) - uPages._member0[_7001].xyz;
                                                                        vec2 _7043 = max(vec2(uPages._member0[_7001].w, uPages._member0[_7004].w), vec2(9.9999999747524270787835121154785e-07));
                                                                        vec2 _6579 = _7043;
                                                                        vec2 _6578 = vec2(dot(_7039, uPages._member0[_7004].xyz), dot(_7039, uPages._member0[_7007].xyz)) / _7043;
                                                                        float _6580 = -dot(_7039, uPages._member0[_6995 + 5].xyz);
                                                                        float _6581 = uPages._member0[_7007].w;
                                                                        float _6684 = dot(uPages._member0[_6995 + 5].xyz, vec3(uPages._member0[_7013].z, uPages._member0[_7016].z, uPages._member0[_7019].z));
                                                                        if (!(_6684 < 0.100000001490116119384765625))
                                                                        {
                                                                            float _6689 = Globals.uClipmapOrigin.data[0].w * 0.25;
                                                                            vec2 _6692 = vec2(_6689) / _6579;
                                                                            if (abs(_6578.x) > (1.0 + _6692.x))
                                                                            {
                                                                                _6586 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _6586 = abs(_6578.y) > (1.0 + _6692.y);
                                                                            }
                                                                            if (!(_6586))
                                                                            {
                                                                                if (_6580 < (Globals.uClipmapOrigin.data[0].w * (-0.25)))
                                                                                {
                                                                                    _6587 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _6587 = _6580 > (_6581 + _6689);
                                                                                }
                                                                                if (!(_6587))
                                                                                {
                                                                                    vec2 _6736 = (_6585.xy + (((clamp(_6578, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _6585.zw)) - vec2(0.5);
                                                                                    vec2 _6737 = floor(_6736);
                                                                                    vec2 _6738 = _6736 - _6737;
                                                                                    vec2 _6744 = _6584.zw / max(_6585.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                                    float _6748 = _6580 / max(_6581, 9.9999999747524270787835121154785e-07);
                                                                                    float _6752 = _5302 / max(0.5 * _6581, 9.9999999747524270787835121154785e-07);
                                                                                    vec4 _6588 = vec4(0.0);
                                                                                    int _6591 = 0;
                                                                                    for (;;)
                                                                                    {
                                                                                        if (!(_6591 < 4))
                                                                                        {
                                                                                            break;
                                                                                        }
                                                                                        vec2 _6767 = vec2(float(_6591 & 1), float(_6591 >> 1));
                                                                                        vec2 _6770 = (_6737 + _6767) + vec2(0.5);
                                                                                        vec2 _6771 = _6770 / _6621;
                                                                                        if (textureLod(_10523, _6771, 0.0).w >= 0.5)
                                                                                        {
                                                                                            _6592 = 1.0;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _6592 = 0.0;
                                                                                        }
                                                                                        vec2 _6800 = mix(vec2(1.0) - _6738, _6738, _6767);
                                                                                        _6588[_6591] = ((_6800.x * _6800.y) * _6592) * (1.0 - clamp((abs(_6748 - textureLod(_10525, _6771, 0.0).x) - _6752) / (0.25 * _6752), 0.0, 1.0));
                                                                                        _6589[_6591] = textureLod(_10527, (floor(_6584.xy + ((_6770 - _6585.xy) * _6744)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                                        _6591++;
                                                                                        continue;
                                                                                    }
                                                                                    float _6847 = ((_6588.x + _6588.y) + _6588.z) + _6588.w;
                                                                                    float _6848 = (_6684 * _6684) * _6847;
                                                                                    if (!(_6848 <= 0.0))
                                                                                    {
                                                                                        _5205 += (max(((((_6589[0] * _6588.x) + (_6589[1] * _6588.y)) + (_6589[2] * _6588.z)) + (_6589[3] * _6588.w)) / vec3(_6847), vec3(0.0)) * _6848);
                                                                                        _6577 += _6848;
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                        if (_6646_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _6576++;
                                                        continue;
                                                    }
                                                    _6573++;
                                                    _6574 = _6577;
                                                    continue;
                                                }
                                                if (_6574 <= 0.0)
                                                {
                                                    _5205 = vec3(0.0);
                                                    _6570 = false;
                                                }
                                                else
                                                {
                                                    _5205 /= vec3(_6574);
                                                    _6570 = true;
                                                }
                                            }
                                        }
                                        if (_6570)
                                        {
                                            vec3 _5308 = _5205 * Globals.uBounceScale;
                                            float _7061 = max(_5308.x, max(_5308.y, _5308.z));
                                            if (_7061 > Globals.uMaxRayIntensity)
                                            {
                                                _7054 = _5308 * (Globals.uMaxRayIntensity / _7061);
                                            }
                                            else
                                            {
                                                _7054 = _5308;
                                            }
                                            _10280 = _7054;
                                            _10281 = 1.0;
                                            _10284 = true;
                                            _5199 = true;
                                            _5197 = 2;
                                            _5198 = _5308;
                                        }
                                        _5204 = false;
                                    }
                                    else
                                    {
                                        _5204 = _5268;
                                    }
                                    if (_5199)
                                    {
                                        _5201 = 1.0;
                                    }
                                    else
                                    {
                                        if (_5204)
                                        {
                                            float _5335 = 1.5 * Globals.uClipmapOrigin.data[0].w;
                                            vec3 _5348 = world + Globals.uTraceOrigin;
                                            {
                                                float _10154 = Globals.uShelterMap1.z;
                                                float _10155 = Globals.uShelterMap1.w;
                                                float _10156 = Globals.uShelterMap2.x;
                                                float _10157 = Globals.uShelterMap2.y;
                                                ivec2 _7260 = ivec2(floor((_5348.xy - Globals.uShelterMap0.xy) * Globals.uShelterMap0.z));
                                                vec2 _10200 = Globals.uShelterMap1.xy;
                                                if (Globals.uShelterMap0.w > 0.5)
                                                {
                                                    _7261 = _7260.x >= 0;
                                                }
                                                else
                                                {
                                                    _7261 = false;
                                                }
                                                if (_7261)
                                                {
                                                    _7261 = _7260.y >= 0;
                                                }
                                                else
                                                {
                                                    _7261 = false;
                                                }
                                                if (_7261)
                                                {
                                                    _7261 = _7260.x < int(_10200.x);
                                                }
                                                else
                                                {
                                                    _7261 = false;
                                                }
                                                if (_7261)
                                                {
                                                    _7261 = _7260.y < int(_10200.y);
                                                }
                                                else
                                                {
                                                    _7261 = false;
                                                }
                                                if (!_7261)
                                                {
                                                    _7195 = false;
                                                }
                                                else
                                                {
                                                    vec4 _7244 = texelFetch(_10530, ivec3(_7260, 0).xy, 0);
                                                    float _10204 = _10154;
                                                    float _10205 = _10155;
                                                    float _7311 = floor((_7244.z * 255.0) + 0.5) + (floor((_7244.y * 255.0) + 0.5) * 256.0);
                                                    if (_7311 < 0.5)
                                                    {
                                                        _7299 = -1000000015047466219876688855040.0;
                                                    }
                                                    else
                                                    {
                                                        _7299 = _10204 + ((_7311 - 1.0) * _10205);
                                                    }
                                                    float _7247 = _5348.z;
                                                    float _10209 = _10157;
                                                    if (_7299 > (_7247 + _10156))
                                                    {
                                                        _7324 = _7299 < (_7247 + _10209);
                                                    }
                                                    else
                                                    {
                                                        _7324 = false;
                                                    }
                                                    _7195 = _7324;
                                                }
                                            }
                                            if (!_7195)
                                            {
                                                vec3 _5355 = _5202 + Globals.uTraceOrigin;
                                                {
                                                    float _10092 = Globals.uShelterMap1.z;
                                                    float _10093 = Globals.uShelterMap1.w;
                                                    float _10094 = Globals.uShelterMap2.x;
                                                    float _10095 = Globals.uShelterMap2.y;
                                                    ivec2 _7405 = ivec2(floor((_5355.xy - Globals.uShelterMap0.xy) * Globals.uShelterMap0.z));
                                                    vec2 _10140 = Globals.uShelterMap1.xy;
                                                    if (Globals.uShelterMap0.w > 0.5)
                                                    {
                                                        _7406 = _7405.x >= 0;
                                                    }
                                                    else
                                                    {
                                                        _7406 = false;
                                                    }
                                                    if (_7406)
                                                    {
                                                        _7406 = _7405.y >= 0;
                                                    }
                                                    else
                                                    {
                                                        _7406 = false;
                                                    }
                                                    if (_7406)
                                                    {
                                                        _7406 = _7405.x < int(_10140.x);
                                                    }
                                                    else
                                                    {
                                                        _7406 = false;
                                                    }
                                                    if (_7406)
                                                    {
                                                        _7406 = _7405.y < int(_10140.y);
                                                    }
                                                    else
                                                    {
                                                        _7406 = false;
                                                    }
                                                    if (!_7406)
                                                    {
                                                        _7340 = false;
                                                    }
                                                    else
                                                    {
                                                        vec4 _7389 = texelFetch(_10530, ivec3(_7405, 0).xy, 0);
                                                        float _10144 = _10092;
                                                        float _10145 = _10093;
                                                        float _7456 = floor((_7389.z * 255.0) + 0.5) + (floor((_7389.y * 255.0) + 0.5) * 256.0);
                                                        if (_7456 < 0.5)
                                                        {
                                                            _7444 = -1000000015047466219876688855040.0;
                                                        }
                                                        else
                                                        {
                                                            _7444 = _10144 + ((_7456 - 1.0) * _10145);
                                                        }
                                                        float _7392 = _5355.z;
                                                        float _10149 = _10095;
                                                        if (_7444 > (_7392 + _10094))
                                                        {
                                                            _7469 = _7444 < (_7392 + _10149);
                                                        }
                                                        else
                                                        {
                                                            _7469 = false;
                                                        }
                                                        _7340 = _7469;
                                                    }
                                                }
                                                _5199 = _7340;
                                            }
                                            else
                                            {
                                                _5199 = false;
                                            }
                                            if (_5199)
                                            {
                                                _10283 += 1.0;
                                                _10286 = true;
                                                _5209 = 0.0;
                                            }
                                            else
                                            {
                                                _5209 = smoothstep(_5335, 2.0 * Globals.uClipmapOrigin.data[0].w, length(_5202 - world)) * smoothstep(0.75 * Globals.uClipmapOrigin.data[0].w, _5335, dot(_5202 - world, worldNormal));
                                            }
                                            if (_5209 > 0.0)
                                            {
                                                {
                                                    _7532 = false;
                                                    {
                                                        _7486 = false;
                                                        _7488 = Globals.uClipmapOrigin.data[0].w;
                                                        int _7534 = 0;
                                                        for (;;)
                                                        {
                                                            bool _7546_ladder_break = false;
                                                            {
                                                                if (!(_7534 < Globals.uShadowLevels))
                                                                {
                                                                    _7546_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _7561 = (_5202 - Globals.uClipmapOrigin.data[_7534].xyz) / vec3(Globals.uClipmapOrigin.data[_7534].w);
                                                                    if (any(lessThan(_7561, vec3(0.5))))
                                                                    {
                                                                        _7535 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _7535 = any(greaterThan(_7561, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                    }
                                                                    if (!(_7535))
                                                                    {
                                                                        _7486 = true;
                                                                        _7488 = Globals.uClipmapOrigin.data[_7534].w;
                                                                        _7532 = true;
                                                                        _7546_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_7546_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _7534++;
                                                            continue;
                                                        }
                                                        if (!(_7532))
                                                        {
                                                            _7532 = true;
                                                        }
                                                    }
                                                    if (!_7486)
                                                    {
                                                        _7485 = vec3(0.0);
                                                    }
                                                    else
                                                    {
                                                        float _7502 = 0.5 * _7488;
                                                        vec3 _7503 = vec3(_7502, 0.0, 0.0);
                                                        vec3 _7504 = _5202 + _7503;
                                                        _7630 = false;
                                                        {
                                                            int _7632 = 0;
                                                            for (;;)
                                                            {
                                                                bool _7644_ladder_break = false;
                                                                {
                                                                    if (!(_7632 < Globals.uShadowLevels))
                                                                    {
                                                                        _7644_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _7659 = (_7504 - Globals.uClipmapOrigin.data[_7632].xyz) / vec3(Globals.uClipmapOrigin.data[_7632].w);
                                                                        if (any(lessThan(_7659, vec3(0.5))))
                                                                        {
                                                                            _7633 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7633 = any(greaterThan(_7659, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_7633))
                                                                        {
                                                                            _7630 = true;
                                                                            _7631 = ((textureLod(_10515, vec3(_7659.x / float(Globals.uShadowResolution), _7659.y / float(Globals.uShadowResolution), ((float(_7632) * float(Globals.uShadowResolution)) + _7659.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7632];
                                                                            _7644_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_7644_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _7632++;
                                                                continue;
                                                            }
                                                            if (!(_7630))
                                                            {
                                                                _7630 = true;
                                                                _7631 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7506 = _5202 - _7503;
                                                        _7728 = false;
                                                        {
                                                            int _7730 = 0;
                                                            for (;;)
                                                            {
                                                                bool _7742_ladder_break = false;
                                                                {
                                                                    if (!(_7730 < Globals.uShadowLevels))
                                                                    {
                                                                        _7742_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _7757 = (_7506 - Globals.uClipmapOrigin.data[_7730].xyz) / vec3(Globals.uClipmapOrigin.data[_7730].w);
                                                                        if (any(lessThan(_7757, vec3(0.5))))
                                                                        {
                                                                            _7731 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7731 = any(greaterThan(_7757, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_7731))
                                                                        {
                                                                            _7728 = true;
                                                                            _7729 = ((textureLod(_10515, vec3(_7757.x / float(Globals.uShadowResolution), _7757.y / float(Globals.uShadowResolution), ((float(_7730) * float(Globals.uShadowResolution)) + _7757.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7730];
                                                                            _7742_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_7742_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _7730++;
                                                                continue;
                                                            }
                                                            if (!(_7728))
                                                            {
                                                                _7728 = true;
                                                                _7729 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7509 = vec3(0.0, _7502, 0.0);
                                                        vec3 _7510 = _5202 + _7509;
                                                        _7826 = false;
                                                        {
                                                            int _7828 = 0;
                                                            for (;;)
                                                            {
                                                                bool _7840_ladder_break = false;
                                                                {
                                                                    if (!(_7828 < Globals.uShadowLevels))
                                                                    {
                                                                        _7840_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _7855 = (_7510 - Globals.uClipmapOrigin.data[_7828].xyz) / vec3(Globals.uClipmapOrigin.data[_7828].w);
                                                                        if (any(lessThan(_7855, vec3(0.5))))
                                                                        {
                                                                            _7829 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7829 = any(greaterThan(_7855, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_7829))
                                                                        {
                                                                            _7826 = true;
                                                                            _7827 = ((textureLod(_10515, vec3(_7855.x / float(Globals.uShadowResolution), _7855.y / float(Globals.uShadowResolution), ((float(_7828) * float(Globals.uShadowResolution)) + _7855.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7828];
                                                                            _7840_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_7840_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _7828++;
                                                                continue;
                                                            }
                                                            if (!(_7826))
                                                            {
                                                                _7826 = true;
                                                                _7827 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7512 = _5202 - _7509;
                                                        _7924 = false;
                                                        {
                                                            int _7926 = 0;
                                                            for (;;)
                                                            {
                                                                bool _7938_ladder_break = false;
                                                                {
                                                                    if (!(_7926 < Globals.uShadowLevels))
                                                                    {
                                                                        _7938_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _7953 = (_7512 - Globals.uClipmapOrigin.data[_7926].xyz) / vec3(Globals.uClipmapOrigin.data[_7926].w);
                                                                        if (any(lessThan(_7953, vec3(0.5))))
                                                                        {
                                                                            _7927 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7927 = any(greaterThan(_7953, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_7927))
                                                                        {
                                                                            _7924 = true;
                                                                            _7925 = ((textureLod(_10515, vec3(_7953.x / float(Globals.uShadowResolution), _7953.y / float(Globals.uShadowResolution), ((float(_7926) * float(Globals.uShadowResolution)) + _7953.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7926];
                                                                            _7938_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_7938_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _7926++;
                                                                continue;
                                                            }
                                                            if (!(_7924))
                                                            {
                                                                _7924 = true;
                                                                _7925 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7515 = vec3(0.0, 0.0, _7502);
                                                        vec3 _7516 = _5202 + _7515;
                                                        _8022 = false;
                                                        {
                                                            int _8024 = 0;
                                                            for (;;)
                                                            {
                                                                bool _8036_ladder_break = false;
                                                                {
                                                                    if (!(_8024 < Globals.uShadowLevels))
                                                                    {
                                                                        _8036_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _8051 = (_7516 - Globals.uClipmapOrigin.data[_8024].xyz) / vec3(Globals.uClipmapOrigin.data[_8024].w);
                                                                        if (any(lessThan(_8051, vec3(0.5))))
                                                                        {
                                                                            _8025 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _8025 = any(greaterThan(_8051, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_8025))
                                                                        {
                                                                            _8022 = true;
                                                                            _8023 = ((textureLod(_10515, vec3(_8051.x / float(Globals.uShadowResolution), _8051.y / float(Globals.uShadowResolution), ((float(_8024) * float(Globals.uShadowResolution)) + _8051.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_8024];
                                                                            _8036_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_8036_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _8024++;
                                                                continue;
                                                            }
                                                            if (!(_8022))
                                                            {
                                                                _8022 = true;
                                                                _8023 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7518 = _5202 - _7515;
                                                        _8120 = false;
                                                        {
                                                            int _8122 = 0;
                                                            for (;;)
                                                            {
                                                                bool _8134_ladder_break = false;
                                                                {
                                                                    if (!(_8122 < Globals.uShadowLevels))
                                                                    {
                                                                        _8134_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _8149 = (_7518 - Globals.uClipmapOrigin.data[_8122].xyz) / vec3(Globals.uClipmapOrigin.data[_8122].w);
                                                                        if (any(lessThan(_8149, vec3(0.5))))
                                                                        {
                                                                            _8123 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _8123 = any(greaterThan(_8149, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_8123))
                                                                        {
                                                                            _8120 = true;
                                                                            _8121 = ((textureLod(_10515, vec3(_8149.x / float(Globals.uShadowResolution), _8149.y / float(Globals.uShadowResolution), ((float(_8122) * float(Globals.uShadowResolution)) + _8149.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_8122];
                                                                            _8134_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_8134_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _8122++;
                                                                continue;
                                                            }
                                                            if (!(_8120))
                                                            {
                                                                _8120 = true;
                                                                _8121 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7521 = vec3(_7631 - _7729, _7827 - _7925, _8023 - _8121);
                                                        float _7522 = dot(_7521, _7521);
                                                        if (_7522 < 1.0000000133514319600180897396058e-10)
                                                        {
                                                            _7492 = vec3(0.0);
                                                        }
                                                        else
                                                        {
                                                            _7492 = _7521 * inversesqrt(_7522);
                                                        }
                                                        _7485 = _7492;
                                                    }
                                                }
                                                if (dot(_7485, _5460) > 0.0)
                                                {
                                                    _5210 = -_7485;
                                                }
                                                else
                                                {
                                                    _5210 = _7485;
                                                }
                                            }
                                            else
                                            {
                                                _5210 = vec3(0.0);
                                            }
                                            if (_5209 <= 0.0)
                                            {
                                                _5201 = 0.0;
                                            }
                                            else
                                            {
                                                if (dot(_5210, _5210) > 0.5)
                                                {
                                                    float _5387 = 0.5 * Globals.uClipmapOrigin.data[0].w;
                                                    {
                                                        _5211 = vec3(0.0);
                                                        if (Globals.uLookupBuckets <= 0)
                                                        {
                                                            _8223 = false;
                                                        }
                                                        else
                                                        {
                                                            ivec3 _8262 = ivec3(floor((_5202 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                                            int _8609 = int((((uint(_8262.x) * 2376512323u) ^ (uint(_8262.y) * 3625334849u)) ^ (uint(_8262.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                                            uvec2 _8267 = uvec2(textureSize(_10521, 0));
                                                            vec2 _8274 = vec2(float(_8267.x), float(_8267.y));
                                                            int _8226 = 0;
                                                            float _8227 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_8226 <= uCells._member0[Globals.uLookupBuckets].y))
                                                                {
                                                                    break;
                                                                }
                                                                bool _8288 = _8226 == 0;
                                                                if (_8288)
                                                                {
                                                                    _8228 = uCells._member0[_8609];
                                                                }
                                                                else
                                                                {
                                                                    int _8614 = uCells._member0[Globals.uLookupBuckets].x + ((_8226 - 1) * 6);
                                                                    float _8631 = intBitsToFloat(uCellPages_1._member0[_8614 + 3]) + _5387;
                                                                    vec3 _8632 = _5202 - vec3(intBitsToFloat(uCellPages_1._member0[_8614]), intBitsToFloat(uCellPages_1._member0[_8614 + 1]), intBitsToFloat(uCellPages_1._member0[_8614 + 2]));
                                                                    if (dot(_8632, _8632) > (_8631 * _8631))
                                                                    {
                                                                        _8610 = ivec2(0);
                                                                    }
                                                                    else
                                                                    {
                                                                        _8610 = ivec2(uCellPages_1._member0[_8614 + 4], uCellPages_1._member0[_8614 + 5]);
                                                                    }
                                                                    _8228 = _8610;
                                                                }
                                                                int _8229 = 0;
                                                                float _8230 = _8227;
                                                                for (;;)
                                                                {
                                                                    bool _8299_ladder_break = false;
                                                                    {
                                                                        if (!(_8229 < _8228.y))
                                                                        {
                                                                            _8299_ladder_break = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            int _8310 = _8228.x + _8229;
                                                                            int _8313 = uCellPages_1._member0[_8310] * 10;
                                                                            if (!((uPages._member0[_8313 + 5].w > 0.5) == _8288))
                                                                            {
                                                                                int _8322 = _8313 + 9;
                                                                                vec3 _8326 = _5202 - uPages._member0[_8322].xyz;
                                                                                float _8328 = uPages._member0[_8322].w + _5387;
                                                                                if (!(dot(_8326, _8326) > (_8328 * _8328)))
                                                                                {
                                                                                    int _8648 = uCellPages_1._member0[_8310] * 10;
                                                                                    vec4 _8237 = uPages._member0[_8648];
                                                                                    vec4 _8238 = uPages._member0[_8648 + 1];
                                                                                    int _8654 = _8648 + 2;
                                                                                    int _8657 = _8648 + 3;
                                                                                    int _8660 = _8648 + 4;
                                                                                    int _8666 = _8648 + 6;
                                                                                    int _8669 = _8648 + 7;
                                                                                    int _8672 = _8648 + 8;
                                                                                    vec3 _8679 = _5202 - vec3(uPages._member0[_8666].w, uPages._member0[_8669].w, uPages._member0[_8672].w);
                                                                                    vec3 _8692 = vec3(dot(uPages._member0[_8666].xyz, _8679), dot(uPages._member0[_8669].xyz, _8679), dot(uPages._member0[_8672].xyz, _8679)) - uPages._member0[_8654].xyz;
                                                                                    vec2 _8696 = max(vec2(uPages._member0[_8654].w, uPages._member0[_8657].w), vec2(9.9999999747524270787835121154785e-07));
                                                                                    vec2 _8232 = _8696;
                                                                                    vec2 _8231 = vec2(dot(_8692, uPages._member0[_8657].xyz), dot(_8692, uPages._member0[_8660].xyz)) / _8696;
                                                                                    float _8233 = -dot(_8692, uPages._member0[_8648 + 5].xyz);
                                                                                    float _8234 = uPages._member0[_8660].w;
                                                                                    float _8337 = dot(uPages._member0[_8648 + 5].xyz, vec3(dot(uPages._member0[_8666].xyz, _5210), dot(uPages._member0[_8669].xyz, _5210), dot(uPages._member0[_8672].xyz, _5210)));
                                                                                    if (!(_8337 < 0.100000001490116119384765625))
                                                                                    {
                                                                                        float _8342 = Globals.uClipmapOrigin.data[0].w * 0.25;
                                                                                        vec2 _8345 = vec2(_8342) / _8232;
                                                                                        if (abs(_8231.x) > (1.0 + _8345.x))
                                                                                        {
                                                                                            _8239 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _8239 = abs(_8231.y) > (1.0 + _8345.y);
                                                                                        }
                                                                                        if (!(_8239))
                                                                                        {
                                                                                            if (_8233 < (Globals.uClipmapOrigin.data[0].w * (-0.25)))
                                                                                            {
                                                                                                _8240 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _8240 = _8233 > (_8234 + _8342);
                                                                                            }
                                                                                            if (!(_8240))
                                                                                            {
                                                                                                vec2 _8389 = (_8238.xy + (((clamp(_8231, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _8238.zw)) - vec2(0.5);
                                                                                                vec2 _8390 = floor(_8389);
                                                                                                vec2 _8391 = _8389 - _8390;
                                                                                                vec2 _8397 = _8237.zw / max(_8238.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                                                float _8401 = _8233 / max(_8234, 9.9999999747524270787835121154785e-07);
                                                                                                float _8405 = _5387 / max(0.5 * _8234, 9.9999999747524270787835121154785e-07);
                                                                                                vec4 _8241 = vec4(0.0);
                                                                                                int _8244 = 0;
                                                                                                for (;;)
                                                                                                {
                                                                                                    if (!(_8244 < 4))
                                                                                                    {
                                                                                                        break;
                                                                                                    }
                                                                                                    vec2 _8420 = vec2(float(_8244 & 1), float(_8244 >> 1));
                                                                                                    vec2 _8423 = (_8390 + _8420) + vec2(0.5);
                                                                                                    vec2 _8424 = _8423 / _8274;
                                                                                                    if (textureLod(_10523, _8424, 0.0).w >= 0.5)
                                                                                                    {
                                                                                                        _8245 = 1.0;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        _8245 = 0.0;
                                                                                                    }
                                                                                                    vec2 _8453 = mix(vec2(1.0) - _8391, _8391, _8420);
                                                                                                    _8241[_8244] = ((_8453.x * _8453.y) * _8245) * (1.0 - clamp((abs(_8401 - textureLod(_10525, _8424, 0.0).x) - _8405) / (0.25 * _8405), 0.0, 1.0));
                                                                                                    _8242[_8244] = textureLod(_10527, (floor(_8237.xy + ((_8423 - _8238.xy) * _8397)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                                                    _8244++;
                                                                                                    continue;
                                                                                                }
                                                                                                float _8500 = ((_8241.x + _8241.y) + _8241.z) + _8241.w;
                                                                                                float _8501 = (_8337 * _8337) * _8500;
                                                                                                if (!(_8501 <= 0.0))
                                                                                                {
                                                                                                    _5211 += (max(((((_8242[0] * _8241.x) + (_8242[1] * _8241.y)) + (_8242[2] * _8241.z)) + (_8242[3] * _8241.w)) / vec3(_8500), vec3(0.0)) * _8501);
                                                                                                    _8230 += _8501;
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                    if (_8299_ladder_break)
                                                                    {
                                                                        break;
                                                                    }
                                                                    _8229++;
                                                                    continue;
                                                                }
                                                                _8226++;
                                                                _8227 = _8230;
                                                                continue;
                                                            }
                                                            if (_8227 <= 0.0)
                                                            {
                                                                _5211 = vec3(0.0);
                                                                _8223 = false;
                                                            }
                                                            else
                                                            {
                                                                _5211 /= vec3(_8227);
                                                                _8223 = true;
                                                            }
                                                        }
                                                    }
                                                    _5199 = _8223;
                                                }
                                                else
                                                {
                                                    _5199 = false;
                                                }
                                                if (_5199)
                                                {
                                                    vec3 _5418 = _5211 * Globals.uBounceScale;
                                                    float _9088 = max(_5418.x, max(_5418.y, _5418.z));
                                                    if (_9088 > Globals.uMaxRayIntensity)
                                                    {
                                                        _9081 = _5418 * (Globals.uMaxRayIntensity / _9088);
                                                    }
                                                    else
                                                    {
                                                        _9081 = _5418;
                                                    }
                                                    _10280 = _9081;
                                                    _10281 = _5209;
                                                    _10284 = true;
                                                    _5197 = 2;
                                                    _5198 = _5418;
                                                    _5201 = _5209;
                                                }
                                                else
                                                {
                                                    {
                                                        _5207 = vec2(0.0);
                                                        float _5208 = 1000000000.0;
                                                        if (Globals.uLookupBuckets <= 0)
                                                        {
                                                            _8712 = false;
                                                        }
                                                        else
                                                        {
                                                            ivec3 _8753 = ivec3(floor((_5202 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                                            int _8965 = int((((uint(_8753.x) * 2376512323u) ^ (uint(_8753.y) * 3625334849u)) ^ (uint(_8753.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                                            uvec2 _8758 = uvec2(textureSize(_10521, 0));
                                                            vec2 _8765 = vec2(float(_8758.x), float(_8758.y));
                                                            bool _8715 = false;
                                                            bool _8716 = false;
                                                            int _8717 = 0;
                                                            for (;;)
                                                            {
                                                                if (_8717 <= uCells._member0[Globals.uLookupBuckets].y)
                                                                {
                                                                    _8718 = !_8715;
                                                                }
                                                                else
                                                                {
                                                                    _8718 = false;
                                                                }
                                                                if (!_8718)
                                                                {
                                                                    break;
                                                                }
                                                                bool _8785 = _8717 == 0;
                                                                if (_8785)
                                                                {
                                                                    _8719 = uCells._member0[_8965];
                                                                }
                                                                else
                                                                {
                                                                    int _8970 = uCells._member0[Globals.uLookupBuckets].x + ((_8717 - 1) * 6);
                                                                    float _8986 = intBitsToFloat(uCellPages_1._member0[_8970 + 3]);
                                                                    vec3 _8988 = _5202 - vec3(intBitsToFloat(uCellPages_1._member0[_8970]), intBitsToFloat(uCellPages_1._member0[_8970 + 1]), intBitsToFloat(uCellPages_1._member0[_8970 + 2]));
                                                                    if (dot(_8988, _8988) > (_8986 * _8986))
                                                                    {
                                                                        _8966 = ivec2(0);
                                                                    }
                                                                    else
                                                                    {
                                                                        _8966 = ivec2(uCellPages_1._member0[_8970 + 4], uCellPages_1._member0[_8970 + 5]);
                                                                    }
                                                                    _8719 = _8966;
                                                                }
                                                                bool _8720 = _8715;
                                                                bool _8721 = _8716;
                                                                int _8722 = 0;
                                                                for (;;)
                                                                {
                                                                    bool _8797_ladder_break = false;
                                                                    {
                                                                        if (_8722 < _8719.y)
                                                                        {
                                                                            _8723 = !_8720;
                                                                        }
                                                                        else
                                                                        {
                                                                            _8723 = false;
                                                                        }
                                                                        if (!_8723)
                                                                        {
                                                                            _8797_ladder_break = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            int _8814 = _8719.x + _8722;
                                                                            int _8817 = uCellPages_1._member0[_8814] * 10;
                                                                            if (!((uPages._member0[_8817 + 5].w > 0.5) == _8785))
                                                                            {
                                                                                int _8826 = _8817 + 9;
                                                                                vec3 _8830 = _5202 - uPages._member0[_8826].xyz;
                                                                                if (!(dot(_8830, _8830) > (uPages._member0[_8826].w * uPages._member0[_8826].w)))
                                                                                {
                                                                                    vec3 _8837 = -_5460;
                                                                                    int _9004 = uCellPages_1._member0[_8814] * 10;
                                                                                    vec4 _8730 = uPages._member0[_9004];
                                                                                    vec4 _8731 = uPages._member0[_9004 + 1];
                                                                                    int _9010 = _9004 + 2;
                                                                                    int _9013 = _9004 + 3;
                                                                                    int _9016 = _9004 + 4;
                                                                                    int _9022 = _9004 + 6;
                                                                                    int _9025 = _9004 + 7;
                                                                                    int _9028 = _9004 + 8;
                                                                                    vec3 _9035 = _5202 - vec3(uPages._member0[_9022].w, uPages._member0[_9025].w, uPages._member0[_9028].w);
                                                                                    vec3 _8729 = vec3(dot(uPages._member0[_9022].xyz, _8837), dot(uPages._member0[_9025].xyz, _8837), dot(uPages._member0[_9028].xyz, _8837));
                                                                                    vec3 _9048 = vec3(dot(uPages._member0[_9022].xyz, _9035), dot(uPages._member0[_9025].xyz, _9035), dot(uPages._member0[_9028].xyz, _9035)) - uPages._member0[_9010].xyz;
                                                                                    vec2 _9058 = vec2(dot(_9048, uPages._member0[_9013].xyz), dot(_9048, uPages._member0[_9016].xyz)) / max(vec2(uPages._member0[_9010].w, uPages._member0[_9013].w), vec2(9.9999999747524270787835121154785e-07));
                                                                                    vec2 _8724 = _9058;
                                                                                    float _8726 = -dot(_9048, uPages._member0[_9004 + 5].xyz);
                                                                                    float _8727 = uPages._member0[_9016].w;
                                                                                    vec3 _8728 = uPages._member0[_9004 + 5].xyz;
                                                                                    if (abs(_9058.x) > 1.0)
                                                                                    {
                                                                                        _8732 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _8732 = abs(_8724.y) > 1.0;
                                                                                    }
                                                                                    if (!(_8732))
                                                                                    {
                                                                                        if (dot(_5460, _5460) > 0.5)
                                                                                        {
                                                                                            _8733 = dot(_8728, _8729) < (-0.0500000007450580596923828125);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _8733 = false;
                                                                                        }
                                                                                        if (!(_8733))
                                                                                        {
                                                                                            if (_8726 < (-0.25))
                                                                                            {
                                                                                                _8734 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _8734 = _8726 > (_8727 + 0.25);
                                                                                            }
                                                                                            if (!(_8734))
                                                                                            {
                                                                                                vec2 _8881 = (_8724 * 0.5) + vec2(0.5);
                                                                                                vec2 _8888 = (_8731.xy + (_8881 * _8731.zw)) / _8765;
                                                                                                if (!(textureLod(_10523, _8888, 0.0).w < 0.5))
                                                                                                {
                                                                                                    float _8908 = abs((textureLod(_10525, _8888, 0.0).x * _8727) - _8726);
                                                                                                    if (_8908 < _5208)
                                                                                                    {
                                                                                                        _5208 = _8908;
                                                                                                        _5207 = (_8730.xy + (_8881 * _8730.zw)) / Globals.uAtlasSize.xy;
                                                                                                        _8735 = _8908 < 0.0199999995529651641845703125;
                                                                                                        _8736 = true;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        _8735 = _8720;
                                                                                                        _8736 = _8721;
                                                                                                    }
                                                                                                    _8720 = _8735;
                                                                                                    _8721 = _8736;
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                    if (_8797_ladder_break)
                                                                    {
                                                                        break;
                                                                    }
                                                                    _8722++;
                                                                    continue;
                                                                }
                                                                _8715 = _8720;
                                                                _8716 = _8721;
                                                                _8717++;
                                                                continue;
                                                            }
                                                            _8712 = _8716;
                                                        }
                                                    }
                                                    if (_8712)
                                                    {
                                                        vec3 _5409 = textureLod(_10527, _5207, 0.0).xyz * Globals.uBounceScale;
                                                        float _9070 = max(_5409.x, max(_5409.y, _5409.z));
                                                        if (_9070 > Globals.uMaxRayIntensity)
                                                        {
                                                            _9063 = _5409 * (Globals.uMaxRayIntensity / _9070);
                                                        }
                                                        else
                                                        {
                                                            _9063 = _5409;
                                                        }
                                                        _10280 = _9063;
                                                        _10281 = _5209;
                                                        _10284 = true;
                                                        _5197 = 2;
                                                        _5198 = _5409;
                                                        _5201 = _5209;
                                                    }
                                                    else
                                                    {
                                                        _10283 += _5209;
                                                        _10286 = true;
                                                        _5201 = 0.0;
                                                    }
                                                }
                                            }
                                        }
                                        else
                                        {
                                            if (_5460.z >= 0.0)
                                            {
                                                {
                                                    if (Globals.uSkyShValid == 0)
                                                    {
                                                        _7125 = Globals.uSkyColour;
                                                    }
                                                    else
                                                    {
                                                        vec4 _7136 = vec4(_5460, 1.0);
                                                        vec4 _7139 = _7136.xyzz * _7136.yzzx;
                                                        float _7165 = _5460.x;
                                                        float _7167 = _5460.y;
                                                        _7125 = max(vec3(0.0), (vec3(dot(Globals.uSkySh.data[0], _7136), dot(Globals.uSkySh.data[1], _7136), dot(Globals.uSkySh.data[2], _7136)) + vec3(dot(Globals.uSkySh.data[3], _7139), dot(Globals.uSkySh.data[4], _7139), dot(Globals.uSkySh.data[5], _7139))) + (Globals.uSkySh.data[6].xyz * ((_7165 * _7165) - (_7167 * _7167))));
                                                    }
                                                }
                                                _5198 = _7125;
                                            }
                                            else
                                            {
                                                {
                                                    if (Globals.uSkyShValid == 0)
                                                    {
                                                        _7073 = Globals.uSkyColour;
                                                    }
                                                    else
                                                    {
                                                        vec4 _7084 = vec4(vec3(0.0, 0.0, 1.0), 1.0);
                                                        vec4 _7087 = _7084.xyzz * _7084.yzzx;
                                                        _7073 = max(vec3(0.0), vec3(dot(Globals.uSkySh.data[0], _7084), dot(Globals.uSkySh.data[1], _7084), dot(Globals.uSkySh.data[2], _7084)) + vec3(dot(Globals.uSkySh.data[3], _7087), dot(Globals.uSkySh.data[4], _7087), dot(Globals.uSkySh.data[5], _7087)));
                                                    }
                                                }
                                                _5198 = (_7073 + Globals.uGroundSun) * 0.25;
                                            }
                                            float _7183 = max(_5198.x, max(_5198.y, _5198.z));
                                            if (_7183 > Globals.uMaxRayIntensity)
                                            {
                                                _7176 = _5198 * (Globals.uMaxRayIntensity / _7183);
                                            }
                                            else
                                            {
                                                _7176 = _5198;
                                            }
                                            _10282 = _7176;
                                            _10285 = true;
                                            _5197 = 3;
                                            _5201 = 1.0;
                                        }
                                    }
                                }
                                else
                                {
                                    _5201 = 1.0;
                                }
                                if (Globals.uDebugSource != 0)
                                {
                                    _5199 = _5197 != Globals.uDebugSource;
                                }
                                else
                                {
                                    _5199 = false;
                                }
                                if (_5199)
                                {
                                    _5198 = vec3(0.0);
                                }
                                float _9106 = max(_5198.x, max(_5198.y, _5198.z));
                                if (_9106 > Globals.uMaxRayIntensity)
                                {
                                    _9099 = _5198 * (Globals.uMaxRayIntensity / _9106);
                                }
                                else
                                {
                                    _9099 = _5198;
                                }
                                vec3 _10437 = _9099;
                                float _10438 = _5201;
                                vec3 _10439 = _10280;
                                float _10440 = _10281;
                                vec3 _10441 = _10282;
                                float _10442 = _10283;
                                bool _10444 = _10285;
                                bool _10445 = _10286;
                                if (_10284)
                                {
                                    _10411 += (_10439 * _10440);
                                    _10412 += _10440;
                                }
                                if (_10445)
                                {
                                    _10415 += _10442;
                                }
                                if (_10444)
                                {
                                    _10413 += _10441;
                                    _10414 += 1.0;
                                }
                                _10409 += (_10437 * _10438);
                                _10410 += _10438;
                                _5085++;
                                continue;
                            }
                            bool _9165;
                            if (_10415 > 0.0)
                            {
                                if (Globals.uDebugSource == 0)
                                {
                                    _9165 = true;
                                }
                                else
                                {
                                    _9165 = Globals.uDebugSource == 2;
                                }
                            }
                            else
                            {
                                _9165 = false;
                            }
                            vec3 _9166;
                            float _9167;
                            if (_9165)
                            {
                                if (_10412 > 0.0)
                                {
                                    _9166 = _10411 / vec3(_10412);
                                }
                                else
                                {
                                    if (_10414 > 0.0)
                                    {
                                        _9166 = _10413 / vec3(_10414);
                                    }
                                    else
                                    {
                                        vec3 _9226;
                                        {
                                            if (Globals.uSkyShValid == 0)
                                            {
                                                _9226 = Globals.uSkyColour;
                                            }
                                            else
                                            {
                                                vec4 _9237 = vec4(vec3(0.0, 0.0, 1.0), 1.0);
                                                vec4 _9240 = _9237.xyzz * _9237.yzzx;
                                                _9226 = max(vec3(0.0), vec3(dot(Globals.uSkySh.data[0], _9237), dot(Globals.uSkySh.data[1], _9237), dot(Globals.uSkySh.data[2], _9237)) + vec3(dot(Globals.uSkySh.data[3], _9240), dot(Globals.uSkySh.data[4], _9240), dot(Globals.uSkySh.data[5], _9240)));
                                            }
                                        }
                                        _9166 = _9226;
                                    }
                                    _9166 *= 0.25;
                                }
                                _9167 = _10410 + _10415;
                                _9166 = _10409 + (_9166 * _10415);
                            }
                            else
                            {
                                _9167 = _10410;
                                _9166 = _10409;
                            }
                            _5082 = max(_9166 * (3.1415927410125732421875 / max(_9167, 4.0)), vec3(0.0));
                        }
                    }
                    if (Globals.uDebugSource == 4)
                    {
                        vec3 _3966 = -worldNormal;
                        vec2 litFound;
                        bool _9282;
                        {
                            litFound = vec2(0.0);
                            float agreement = 1000000000.0;
                            if (Globals.uLookupBuckets <= 0)
                            {
                                _9282 = false;
                            }
                            else
                            {
                                ivec3 _9323 = ivec3(floor((world - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                int _9535 = int((((uint(_9323.x) * 2376512323u) ^ (uint(_9323.y) * 3625334849u)) ^ (uint(_9323.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                uvec2 _9328 = uvec2(textureSize(_10521, 0));
                                vec2 _9335 = vec2(float(_9328.x), float(_9328.y));
                                bool _9285 = false;
                                bool _9286 = false;
                                int _9287 = 0;
                                bool _9288;
                                ivec2 _9289;
                                bool _9293;
                                bool _9302;
                                bool _9303;
                                bool _9304;
                                bool _9305;
                                bool _9306;
                                ivec2 _9536;
                                for (;;)
                                {
                                    if (_9287 <= uCells._member0[Globals.uLookupBuckets].y)
                                    {
                                        _9288 = !_9285;
                                    }
                                    else
                                    {
                                        _9288 = false;
                                    }
                                    if (!_9288)
                                    {
                                        break;
                                    }
                                    bool _9355 = _9287 == 0;
                                    if (_9355)
                                    {
                                        _9289 = uCells._member0[_9535];
                                    }
                                    else
                                    {
                                        int _9540 = uCells._member0[Globals.uLookupBuckets].x + ((_9287 - 1) * 6);
                                        float _9556 = intBitsToFloat(uCellPages_1._member0[_9540 + 3]);
                                        vec3 _9558 = world - vec3(intBitsToFloat(uCellPages_1._member0[_9540]), intBitsToFloat(uCellPages_1._member0[_9540 + 1]), intBitsToFloat(uCellPages_1._member0[_9540 + 2]));
                                        if (dot(_9558, _9558) > (_9556 * _9556))
                                        {
                                            _9536 = ivec2(0);
                                        }
                                        else
                                        {
                                            _9536 = ivec2(uCellPages_1._member0[_9540 + 4], uCellPages_1._member0[_9540 + 5]);
                                        }
                                        _9289 = _9536;
                                    }
                                    bool _9290 = _9285;
                                    bool _9291 = _9286;
                                    int _9292 = 0;
                                    for (;;)
                                    {
                                        bool _9367_ladder_break = false;
                                        {
                                            if (_9292 < _9289.y)
                                            {
                                                _9293 = !_9290;
                                            }
                                            else
                                            {
                                                _9293 = false;
                                            }
                                            if (!_9293)
                                            {
                                                _9367_ladder_break = true;
                                            }
                                            else
                                            {
                                                int _9384 = _9289.x + _9292;
                                                int _9387 = uCellPages_1._member0[_9384] * 10;
                                                if (!((uPages._member0[_9387 + 5].w > 0.5) == _9355))
                                                {
                                                    int _9396 = _9387 + 9;
                                                    vec3 _9400 = world - uPages._member0[_9396].xyz;
                                                    if (!(dot(_9400, _9400) > (uPages._member0[_9396].w * uPages._member0[_9396].w)))
                                                    {
                                                        int _9574 = uCellPages_1._member0[_9384] * 10;
                                                        vec4 _9300 = uPages._member0[_9574];
                                                        vec4 _9301 = uPages._member0[_9574 + 1];
                                                        int _9580 = _9574 + 2;
                                                        int _9583 = _9574 + 3;
                                                        int _9586 = _9574 + 4;
                                                        int _9592 = _9574 + 6;
                                                        int _9595 = _9574 + 7;
                                                        int _9598 = _9574 + 8;
                                                        vec3 _9605 = world - vec3(uPages._member0[_9592].w, uPages._member0[_9595].w, uPages._member0[_9598].w);
                                                        vec3 _9299 = vec3(dot(uPages._member0[_9592].xyz, worldNormal), dot(uPages._member0[_9595].xyz, worldNormal), dot(uPages._member0[_9598].xyz, worldNormal));
                                                        vec3 _9618 = vec3(dot(uPages._member0[_9592].xyz, _9605), dot(uPages._member0[_9595].xyz, _9605), dot(uPages._member0[_9598].xyz, _9605)) - uPages._member0[_9580].xyz;
                                                        vec2 _9628 = vec2(dot(_9618, uPages._member0[_9583].xyz), dot(_9618, uPages._member0[_9586].xyz)) / max(vec2(uPages._member0[_9580].w, uPages._member0[_9583].w), vec2(9.9999999747524270787835121154785e-07));
                                                        vec2 _9294 = _9628;
                                                        float _9296 = -dot(_9618, uPages._member0[_9574 + 5].xyz);
                                                        float _9297 = uPages._member0[_9586].w;
                                                        vec3 _9298 = uPages._member0[_9574 + 5].xyz;
                                                        if (abs(_9628.x) > 1.0)
                                                        {
                                                            _9302 = true;
                                                        }
                                                        else
                                                        {
                                                            _9302 = abs(_9294.y) > 1.0;
                                                        }
                                                        if (!(_9302))
                                                        {
                                                            if (dot(_3966, _3966) > 0.5)
                                                            {
                                                                _9303 = dot(_9298, _9299) < (-0.0500000007450580596923828125);
                                                            }
                                                            else
                                                            {
                                                                _9303 = false;
                                                            }
                                                            if (!(_9303))
                                                            {
                                                                if (_9296 < (-0.25))
                                                                {
                                                                    _9304 = true;
                                                                }
                                                                else
                                                                {
                                                                    _9304 = _9296 > (_9297 + 0.25);
                                                                }
                                                                if (!(_9304))
                                                                {
                                                                    vec2 _9451 = (_9294 * 0.5) + vec2(0.5);
                                                                    vec2 _9458 = (_9301.xy + (_9451 * _9301.zw)) / _9335;
                                                                    if (!(textureLod(_10523, _9458, 0.0).w < 0.5))
                                                                    {
                                                                        float _9478 = abs((textureLod(_10525, _9458, 0.0).x * _9297) - _9296);
                                                                        if (_9478 < agreement)
                                                                        {
                                                                            agreement = _9478;
                                                                            litFound = (_9300.xy + (_9451 * _9300.zw)) / Globals.uAtlasSize.xy;
                                                                            _9305 = _9478 < 0.0199999995529651641845703125;
                                                                            _9306 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _9305 = _9290;
                                                                            _9306 = _9291;
                                                                        }
                                                                        _9290 = _9305;
                                                                        _9291 = _9306;
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        if (_9367_ladder_break)
                                        {
                                            break;
                                        }
                                        _9292++;
                                        continue;
                                    }
                                    _9285 = _9290;
                                    _9286 = _9291;
                                    _9287++;
                                    continue;
                                }
                                _9282 = _9286;
                            }
                        }
                        if (_9282)
                        {
                            nMin = textureLod(_10527, litFound, 0.0).xyz;
                        }
                        else
                        {
                            nMin = vec3(0.0);
                        }
                    }
                    else
                    {
                        nMin = _5082;
                    }
                }
                else
                {
                    nMin = vec3(0.0);
                }
                if (_4616)
                {
                    nCount = 1.0;
                }
                else
                {
                    nCount = 0.0;
                }
                imageStore(uIndirect, ivec2(gl_GlobalInvocationID.xy), vec4(nMin, nCount));
                vec4 _24;
                if (_4616)
                {
                    _24 = vec4(world - Globals.uCameraToCache, 1.0);
                }
                else
                {
                    _24 = vec4(0.0);
                }
                imageStore(uPosition, ivec2(gl_GlobalInvocationID.xy), _24);
            }
            else
            {
                if (!_4616)
                {
                    imageStore(uIndirect, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
                    imageStore(uPosition, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
                }
                else
                {
                    vec3 current = texelFetch(_10533, ivec3(_173, 0).xy, 0).xyz;
                    float _4037 = max(0.3499999940395355224609375, 0.0599999986588954925537109375 * length(viewPosition));
                    nMin = current;
                    vec3 nMax = current;
                    int dy = -1;
                    vec3 nSum = current;
                    nCount = 1.0;
                    bool _30;
                    bool _31;
                    vec3 historySum;
                    vec3 accumulated;
                    int t;
                    float frameSum;
                    float weightSum;
                    vec3 nMin_1;
                    vec3 nMax_1;
                    vec3 nWorld;
                    vec3 nNormal;
                    bool _43;
                    bool _44;
                    vec3 nSum_2;
                    bool _9634;
                    vec3 _9770;
                    bool _9771;
                    vec3 _9814;
                    vec3 _9815;
                    vec3 _9816;
                    for (;;)
                    {
                        if (!(dy <= 1))
                        {
                            break;
                        }
                        historySum = nMin;
                        accumulated = nMax;
                        t = -1;
                        vec3 nSum_1 = nSum;
                        frameSum = nCount;
                        for (;;)
                        {
                            bool _79_ladder_break = false;
                            {
                                if (!(t <= 1))
                                {
                                    _79_ladder_break = true;
                                }
                                else
                                {
                                    if (t == 0)
                                    {
                                        ownMotion = dy == 0;
                                    }
                                    else
                                    {
                                        ownMotion = false;
                                    }
                                    if (ownMotion)
                                    {
                                        nMin_1 = historySum;
                                        nMax_1 = accumulated;
                                    }
                                    else
                                    {
                                        ivec2 n = _173 + ivec2(t, dy);
                                        if (any(lessThan(n, ivec2(0))))
                                        {
                                            _30 = true;
                                        }
                                        else
                                        {
                                            _30 = any(greaterThanEqual(n, grid));
                                        }
                                        if (_30)
                                        {
                                            nMin_1 = historySum;
                                            nMax_1 = accumulated;
                                        }
                                        else
                                        {
                                            vec4 sampled = texelFetch(_10533, ivec3(n, 0).xy, 0);
                                            if (sampled.w > 0.5)
                                            {
                                                {
                                                    nWorld = vec3(0.0);
                                                    nNormal = vec3(0.0, 0.0, 1.0);
                                                    uint _9706 = uint(Globals.uFrameIndex);
                                                    uint _9707 = _9706 & 7u;
                                                    vec2 _9663 = (vec2(min(((n * ivec2(Globals.uProbeStep)) + min(ivec2(floor(((vec2(float(_9707), float((((_9706 & 1u) << uint(2)) | (_9706 & 2u)) | ((_9707 >> uint(2)) & 1u))) + vec2(0.5)) * vec2(0.125)) * float(Globals.uProbeStep))), ivec2(Globals.uProbeStep - 1))), (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) - ivec2(1)))) + vec2(0.5)) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                                                    vec4 _9733 = textureLod(_10506, _9663, 0.0);
                                                    float _9734 = _9733.x;
                                                    if (_9734 <= 0.0)
                                                    {
                                                        _9634 = false;
                                                    }
                                                    else
                                                    {
                                                        float _9753 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * _9734)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                        vec2 _9756 = (_9663 * 2.0) - vec2(1.0);
                                                        vec3 _9768 = vec3((_9756.x * _9753) / Globals.uUnproject.x, ((-1.0) * (_9756.y * _9753)) / Globals.uUnproject.y, _9753);
                                                        vec3 _9686 = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _9768.x)) + (Globals.uViewToWorld1 * _9768.y)) + (Globals.uViewToWorld2 * _9768.z);
                                                        nWorld = _9686;
                                                        vec3 _9696 = normalize((textureLod(_10508, _9663, 0.0).xyz * 2.0) - vec3(1.0));
                                                        nNormal = _9696;
                                                        {
                                                            vec3 _9776 = -normalize(_9686 - Globals.uCameraToCache);
                                                            float _9777 = dot(_9696, _9776);
                                                            if (_9777 >= 0.0)
                                                            {
                                                                _9770 = _9696;
                                                            }
                                                            else
                                                            {
                                                                {
                                                                    vec2 _9828 = vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                                                                    vec2 _9830 = vec2(_9828.x, 0.0);
                                                                    vec2 _9831 = _9663 + _9830;
                                                                    float _9913 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _9831, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                                    vec2 _9916 = (_9831 * 2.0) - vec2(1.0);
                                                                    vec3 _9928 = vec3((_9916.x * _9913) / Globals.uUnproject.x, ((-1.0) * (_9916.y * _9913)) / Globals.uUnproject.y, _9913);
                                                                    vec2 _9835 = _9663 - _9830;
                                                                    float _9950 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _9835, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                                    vec2 _9953 = (_9835 * 2.0) - vec2(1.0);
                                                                    vec3 _9965 = vec3((_9953.x * _9950) / Globals.uUnproject.x, ((-1.0) * (_9953.y * _9950)) / Globals.uUnproject.y, _9950);
                                                                    vec2 _9840 = vec2(0.0, _9828.y);
                                                                    vec2 _9841 = _9663 + _9840;
                                                                    float _9987 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _9841, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                                    vec2 _9990 = (_9841 * 2.0) - vec2(1.0);
                                                                    vec3 _10002 = vec3((_9990.x * _9987) / Globals.uUnproject.x, ((-1.0) * (_9990.y * _9987)) / Globals.uUnproject.y, _9987);
                                                                    vec2 _9845 = _9663 - _9840;
                                                                    float _10024 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10506, _9845, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                                    vec2 _10027 = (_9845 * 2.0) - vec2(1.0);
                                                                    vec3 _10039 = vec3((_10027.x * _10024) / Globals.uUnproject.x, ((-1.0) * (_10027.y * _10024)) / Globals.uUnproject.y, _10024);
                                                                    float _9850 = _9768.z;
                                                                    if (abs(_9928.z - _9850) < abs(_9850 - _9965.z))
                                                                    {
                                                                        _9815 = _9928 - _9768;
                                                                    }
                                                                    else
                                                                    {
                                                                        _9815 = _9768 - _9965;
                                                                    }
                                                                    if (abs(_10002.z - _9850) < abs(_9850 - _10039.z))
                                                                    {
                                                                        _9816 = _10002 - _9768;
                                                                    }
                                                                    else
                                                                    {
                                                                        _9816 = _9768 - _10039;
                                                                    }
                                                                    vec3 _9874 = _9815;
                                                                    vec3 _9876 = cross(_9874, _9816);
                                                                    float _9877 = dot(_9876, _9876);
                                                                    if (_9877 <= 9.9999996826552253889678874634872e-21)
                                                                    {
                                                                        _9814 = vec3(0.0);
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _9882 = _9876 * inversesqrt(_9877);
                                                                        if (dot(_9882, _9768) > 0.0)
                                                                        {
                                                                            _9815 = -_9882;
                                                                        }
                                                                        else
                                                                        {
                                                                            _9815 = _9882;
                                                                        }
                                                                        _9814 = _9815;
                                                                    }
                                                                }
                                                                vec3 _9795 = ((Globals.uViewToWorld0 * _9814.x) + (Globals.uViewToWorld1 * _9814.y)) + (Globals.uViewToWorld2 * _9814.z);
                                                                if (dot(_9795, _9795) < 0.5)
                                                                {
                                                                    _9771 = true;
                                                                }
                                                                else
                                                                {
                                                                    _9771 = dot(_9696, _9795) <= 0.0;
                                                                }
                                                                if (_9771)
                                                                {
                                                                    _9770 = -_9696;
                                                                }
                                                                else
                                                                {
                                                                    _9770 = normalize(_9696 - (_9776 * (2.0 * _9777)));
                                                                }
                                                            }
                                                        }
                                                        nNormal = _9770;
                                                        _9634 = true;
                                                    }
                                                }
                                                _31 = _9634;
                                            }
                                            else
                                            {
                                                _31 = false;
                                            }
                                            if (_31)
                                            {
                                                _43 = distance(nWorld, world) < _4037;
                                            }
                                            else
                                            {
                                                _43 = false;
                                            }
                                            if (_43)
                                            {
                                                _44 = dot(nNormal, worldNormal) > 0.800000011920928955078125;
                                            }
                                            else
                                            {
                                                _44 = false;
                                            }
                                            if (_44)
                                            {
                                                vec3 _4133 = sampled.xyz;
                                                nMin_1 = min(historySum, _4133);
                                                nMax_1 = max(accumulated, _4133);
                                                nSum_2 = nSum_1 + _4133;
                                                weightSum = frameSum + 1.0;
                                            }
                                            else
                                            {
                                                nMin_1 = historySum;
                                                nMax_1 = accumulated;
                                                nSum_2 = nSum_1;
                                                weightSum = frameSum;
                                            }
                                            nSum_1 = nSum_2;
                                            frameSum = weightSum;
                                        }
                                    }
                                }
                            }
                            if (_79_ladder_break)
                            {
                                break;
                            }
                            historySum = nMin_1;
                            accumulated = nMax_1;
                            t++;
                            continue;
                        }
                        nMin = historySum;
                        nMax = accumulated;
                        dy++;
                        nSum = nSum_1;
                        nCount = frameSum;
                        continue;
                    }
                    float _4187 = nCount;
                    vec3 est = nSum / vec3(_4187);
                    float frames;
                    if (Globals.uHasHistory != 0)
                    {
                        vec3 prevView = ((Globals.uPrevWorldToView0 * (world.x - Globals.uPrevCameraToCache.x)) + (Globals.uPrevWorldToView1 * (world.y - Globals.uPrevCameraToCache.y))) + (Globals.uPrevWorldToView2 * (world.z - Globals.uPrevCameraToCache.z));
                        float _4221 = prevView.z;
                        if (_4221 > 0.0)
                        {
                            vec2 prevUv_1 = (vec2((prevView.x * Globals.uPrevUnproject.x) / _4221, ((-1.0) * (prevView.y * Globals.uPrevUnproject.y)) / _4221) * 0.5) + vec2(0.5);
                            vec2 prevUv;
                            if (Globals.uHasVelocity != 0)
                            {
                                uint _10042 = uint(Globals.uFrameIndex);
                                uint _10043 = _10042 & 7u;
                                vec2 screen = vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                                vec2 probeUv = (vec2(min(((_173 * ivec2(Globals.uProbeStep)) + min(ivec2(floor(((vec2(float(_10043), float((((_10042 & 1u) << uint(2)) | (_10042 & 2u)) | ((_10043 >> uint(2)) & 1u))) + vec2(0.5)) * vec2(0.125)) * float(Globals.uProbeStep))), ivec2(Globals.uProbeStep - 1))), (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) - ivec2(1)))) + vec2(0.5)) / screen;
                                vec2 motion = textureLod(_10535, probeUv, 0.0).xy;
                                vec2 apart = (motion - (probeUv - prevUv_1)) * screen;
                                bool _4280 = dot(apart, apart) > 2.25;
                                if (_4280)
                                {
                                    prevUv = probeUv - motion;
                                }
                                else
                                {
                                    prevUv = prevUv_1;
                                }
                                ownMotion = _4280;
                            }
                            else
                            {
                                prevUv = prevUv_1;
                                ownMotion = false;
                            }
                            if (all(greaterThanEqual(prevUv, vec2(0.0))))
                            {
                                _30 = all(lessThanEqual(prevUv, vec2(1.0)));
                            }
                            else
                            {
                                _30 = false;
                            }
                            if (_30)
                            {
                                uint _10067 = uint(Globals.uFrameIndex - 1);
                                uint _10068 = _10067 & 7u;
                                vec2 tc = (((prevUv * vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight))) - vec2(min(ivec2(floor(((vec2(float(_10068), float((((_10067 & 1u) << uint(2)) | (_10067 & 2u)) | ((_10068 >> uint(2)) & 1u))) + vec2(0.5)) * vec2(0.125)) * float(Globals.uProbeStep))), ivec2(Globals.uProbeStep - 1)))) - vec2(0.5)) / vec2(float(Globals.uProbeStep));
                                vec2 _4328 = floor(tc);
                                vec2 _4329 = tc - _4328;
                                float _4342 = ((2.0 * viewPosition.z) * float(Globals.uProbeStep)) / (Globals.uUnproject.y * float(Globals.uScreenHeight));
                                t = 0;
                                historySum = vec3(0.0);
                                frameSum = 0.0;
                                weightSum = 0.0;
                                for (;;)
                                {
                                    bool _128_ladder_break = false;
                                    {
                                        if (!(t < 4))
                                        {
                                            _128_ladder_break = true;
                                        }
                                        else
                                        {
                                            int _4353 = t & 1;
                                            int _4355 = t >> 1;
                                            ivec2 tap = ivec2(_4328) + ivec2(_4353, _4355);
                                            if (any(lessThan(tap, ivec2(0))))
                                            {
                                                _30 = true;
                                            }
                                            else
                                            {
                                                _30 = any(greaterThanEqual(tap, grid));
                                            }
                                            if (!(_30))
                                            {
                                                ivec2 _4372 = ivec3(tap, 0).xy;
                                                vec4 sampled_1 = texelFetch(_10511, _4372, 0);
                                                if (!(sampled_1.w <= 0.0))
                                                {
                                                    if (!ownMotion)
                                                    {
                                                        _31 = abs(dot((sampled_1.xyz + Globals.uPrevCameraToCache) - world, worldNormal)) > max(0.0500000007450580596923828125, 0.5 * _4342);
                                                    }
                                                    else
                                                    {
                                                        _31 = false;
                                                    }
                                                    if (!(_31))
                                                    {
                                                        if (_4353 == 0)
                                                        {
                                                            nCount = 1.0 - _4329.x;
                                                        }
                                                        else
                                                        {
                                                            nCount = _4329.x;
                                                        }
                                                        if (_4355 == 0)
                                                        {
                                                            frames = 1.0 - _4329.y;
                                                        }
                                                        else
                                                        {
                                                            frames = _4329.y;
                                                        }
                                                        float w = nCount * frames;
                                                        vec4 sampled_2 = texelFetch(_10538, _4372, 0);
                                                        historySum += (sampled_2.xyz * w);
                                                        frameSum += (sampled_2.w * w);
                                                        weightSum += w;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (_128_ladder_break)
                                    {
                                        break;
                                    }
                                    t++;
                                    continue;
                                }
                                if (weightSum > 0.00999999977648258209228515625)
                                {
                                    vec3 windowCentre = (nMin + nMax) * 0.5;
                                    vec3 _4467 = ((((nMax - nMin) * 0.5) + (windowCentre * 0.25)) + vec3(0.001000000047497451305389404296875)) * 2.0;
                                    float _4479 = min((frameSum / weightSum) + 1.0, float(Globals.uMaxAccumulated));
                                    accumulated = mix(clamp(historySum / vec3(weightSum), windowCentre - _4467, windowCentre + _4467), est, vec3(1.0 / (1.0 + _4479)));
                                    frames = _4479;
                                }
                                else
                                {
                                    accumulated = est;
                                    frames = 0.0;
                                }
                            }
                            else
                            {
                                accumulated = est;
                                frames = 0.0;
                            }
                        }
                        else
                        {
                            accumulated = est;
                            frames = 0.0;
                        }
                    }
                    else
                    {
                        accumulated = est;
                        frames = 0.0;
                    }
                    if (Globals.uDebugSource == 4)
                    {
                        accumulated = current;
                        frames = 1.0;
                    }
                    imageStore(uIndirect, ivec2(gl_GlobalInvocationID.xy), vec4(accumulated, frames));
                    imageStore(uPosition, ivec2(gl_GlobalInvocationID.xy), vec4(world - Globals.uCameraToCache, 1.0));
                }
            }
        }
    }
}

