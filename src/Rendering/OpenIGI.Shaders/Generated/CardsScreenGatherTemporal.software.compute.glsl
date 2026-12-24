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

float _10342;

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
layout(binding = 5) uniform sampler2D _10347;
layout(binding = 6) uniform sampler2D _10349;
layout(binding = 8) uniform sampler2D _10352;
layout(binding = 9) uniform sampler2D _10354;
layout(binding = 3) uniform sampler3D _10356;
layout(binding = 12) uniform sampler2D _10359;
layout(binding = 0) uniform sampler2D _10362;
layout(binding = 1) uniform sampler2D _10364;
layout(binding = 2) uniform sampler2D _10366;
layout(binding = 4) uniform sampler2D _10368;
layout(binding = 13) uniform sampler2D _10371;
layout(binding = 10) uniform sampler2D _10374;
layout(binding = 11) uniform sampler2D _10376;
layout(binding = 7) uniform sampler2D _10379;

void main()
{
    bool _8006 = false;
    bool _7908 = false;
    bool _7810 = false;
    bool _7712 = false;
    bool _7614 = false;
    bool _7516 = false;
    bool _7418 = false;
    bool _6152 = false;
    bool _6042 = false;
    bool _5961 = false;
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
            bool _4552;
            {
                world = vec3(0.0);
                viewPosition = vec3(0.0);
                worldNormal = vec3(0.0, 0.0, 1.0);
                vec2 _4581 = (vec2(min(((_173 * ivec2(Globals.uProbeStep)) + max(ivec2(0), (ivec2(Globals.uProbeStep / 2, Globals.uProbeStep / 2) - ivec2(Globals.uFrameIndex & 1, (Globals.uFrameIndex >> 1) & 1)))), (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) - ivec2(1)))) + vec2(0.5)) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                vec4 _4637 = textureLod(_10347, _4581, 0.0);
                float _4638 = _4637.x;
                if (_4638 <= 0.0)
                {
                    _4552 = false;
                }
                else
                {
                    float _4657 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * _4638)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                    vec2 _4660 = (_4581 * 2.0) - vec2(1.0);
                    vec3 _4672 = vec3((_4660.x * _4657) / Globals.uUnproject.x, ((-1.0) * (_4660.y * _4657)) / Globals.uUnproject.y, _4657);
                    viewPosition = _4672;
                    vec3 _4604 = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _4672.x)) + (Globals.uViewToWorld1 * _4672.y)) + (Globals.uViewToWorld2 * _4672.z);
                    world = _4604;
                    vec3 _4614 = normalize((textureLod(_10349, _4581, 0.0).xyz * 2.0) - vec3(1.0));
                    worldNormal = _4614;
                    vec3 _4674;
                    {
                        vec3 _4680 = -normalize(_4604 - Globals.uCameraToCache);
                        float _4681 = dot(_4614, _4680);
                        if (_4681 >= 0.0)
                        {
                            _4674 = _4614;
                        }
                        else
                        {
                            vec3 _4718;
                            {
                                vec2 _4732 = vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                                vec2 _4734 = vec2(_4732.x, 0.0);
                                vec2 _4735 = _4581 + _4734;
                                float _4817 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _4735, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4820 = (_4735 * 2.0) - vec2(1.0);
                                vec3 _4832 = vec3((_4820.x * _4817) / Globals.uUnproject.x, ((-1.0) * (_4820.y * _4817)) / Globals.uUnproject.y, _4817);
                                vec2 _4739 = _4581 - _4734;
                                float _4854 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _4739, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4857 = (_4739 * 2.0) - vec2(1.0);
                                vec3 _4869 = vec3((_4857.x * _4854) / Globals.uUnproject.x, ((-1.0) * (_4857.y * _4854)) / Globals.uUnproject.y, _4854);
                                vec2 _4744 = vec2(0.0, _4732.y);
                                vec2 _4745 = _4581 + _4744;
                                float _4891 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _4745, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4894 = (_4745 * 2.0) - vec2(1.0);
                                vec3 _4906 = vec3((_4894.x * _4891) / Globals.uUnproject.x, ((-1.0) * (_4894.y * _4891)) / Globals.uUnproject.y, _4891);
                                vec2 _4749 = _4581 - _4744;
                                float _4928 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _4749, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4931 = (_4749 * 2.0) - vec2(1.0);
                                vec3 _4943 = vec3((_4931.x * _4928) / Globals.uUnproject.x, ((-1.0) * (_4931.y * _4928)) / Globals.uUnproject.y, _4928);
                                vec3 _4719;
                                if (abs(_4832.z - _4672.z) < abs(_4672.z - _4869.z))
                                {
                                    _4719 = _4832 - _4672;
                                }
                                else
                                {
                                    _4719 = _4672 - _4869;
                                }
                                vec3 _4720;
                                if (abs(_4906.z - _4672.z) < abs(_4672.z - _4943.z))
                                {
                                    _4720 = _4906 - _4672;
                                }
                                else
                                {
                                    _4720 = _4672 - _4943;
                                }
                                vec3 _4778 = _4719;
                                vec3 _4780 = cross(_4778, _4720);
                                float _4781 = dot(_4780, _4780);
                                if (_4781 <= 9.9999996826552253889678874634872e-21)
                                {
                                    _4718 = vec3(0.0);
                                }
                                else
                                {
                                    vec3 _4786 = _4780 * inversesqrt(_4781);
                                    if (dot(_4786, _4672) > 0.0)
                                    {
                                        _4719 = -_4786;
                                    }
                                    else
                                    {
                                        _4719 = _4786;
                                    }
                                    _4718 = _4719;
                                }
                            }
                            vec3 _4699 = ((Globals.uViewToWorld0 * _4718.x) + (Globals.uViewToWorld1 * _4718.y)) + (Globals.uViewToWorld2 * _4718.z);
                            bool _4675;
                            if (dot(_4699, _4699) < 0.5)
                            {
                                _4675 = true;
                            }
                            else
                            {
                                _4675 = dot(_4614, _4699) <= 0.0;
                            }
                            if (_4675)
                            {
                                _4674 = -_4614;
                            }
                            else
                            {
                                _4674 = normalize(_4614 - (_4680 * (2.0 * _4681)));
                            }
                        }
                    }
                    worldNormal = _4674;
                    _4552 = true;
                }
            }
            vec3 nMin;
            float nCount;
            if (Globals.uGatherPass == 0)
            {
                if (_4552)
                {
                    vec2 _4946 = vec2(_173);
                    uint _4951 = uint(Globals.uFrameIndex) & 3u;
                    vec2 _4961 = fract((vec2(dot(_4946, vec2(0.75487768650054931640625, 0.56984031200408935546875)), dot(_4946, vec2(-0.56984031200408935546875, 0.75487768650054931640625))) + vec2(0.125)) + (vec2(float(_4951), float((_4951 * 3u) & 3u)) * 0.25));
                    vec3 _4963;
                    {
                        vec3 _10212;
                        vec3 _10213;
                        vec3 _10214;
                        {
                            vec3 _10227 = worldNormal;
                            if (worldNormal.z < (-0.99999988079071044921875))
                            {
                                _10212 = vec3(0.0, -1.0, 0.0);
                                _10213 = vec3(-1.0, 0.0, 0.0);
                                _10214 = _10227;
                            }
                            else
                            {
                                float _5033 = 1.0 / (1.0 + worldNormal.z);
                                float _5035 = -worldNormal.x;
                                float _5038 = (_5035 * worldNormal.y) * _5033;
                                _10212 = vec3(1.0 - ((worldNormal.x * worldNormal.x) * _5033), _5038, _5035);
                                _10213 = vec3(_5038, 1.0 - ((worldNormal.y * worldNormal.y) * _5033), -worldNormal.y);
                                _10214 = _10227;
                            }
                        }
                        vec3 _10313 = _10212;
                        vec3 _10314 = _10213;
                        vec3 _10315 = _10214;
                        vec3 _10247 = vec3(dot(Globals.uViewToWorld0, worldNormal), dot(Globals.uViewToWorld1, worldNormal), dot(Globals.uViewToWorld2, worldNormal));
                        vec3 _10248 = world;
                        bool _5000;
                        if (Globals.uShadowLevels > 0)
                        {
                            _5000 = Globals.uLookupBuckets > 0;
                        }
                        else
                        {
                            _5000 = false;
                        }
                        if (!_5000)
                        {
                            _4963 = vec3(0.0);
                        }
                        else
                        {
                            vec3 _10253 = vec3(0.0);
                            float _10254 = 0.0;
                            vec3 _10255 = vec3(0.0);
                            float _10256 = 0.0;
                            vec3 _10257 = vec3(0.0);
                            float _10258 = 0.0;
                            float _10259 = 0.0;
                            int _4966 = 0;
                            int _5078;
                            vec3 _5079;
                            bool _5080;
                            vec3 _5081;
                            float _5082;
                            vec3 _5083;
                            float _5084;
                            bool _5085;
                            vec3 _5086;
                            vec2 _5088;
                            float _5090;
                            vec3 _5091;
                            vec3 _5092;
                            bool _5360;
                            bool _5361;
                            vec3 _5362;
                            float _5365;
                            bool _5366;
                            vec3 _5943;
                            float _5962;
                            bool _5965;
                            bool _5966;
                            float _5968;
                            float _6043;
                            bool _6045;
                            float _6153;
                            bool _6154;
                            float _6275;
                            bool _6300;
                            float _6338;
                            float _6363;
                            bool _6388;
                            float _6426;
                            bool _6456;
                            ivec2 _6461;
                            bool _6472;
                            bool _6473;
                            vec3 _6475[4];
                            float _6478;
                            ivec2 _6843;
                            vec3 _6940;
                            vec3 _6959;
                            vec3 _7011;
                            vec3 _7062;
                            bool _7081;
                            bool _7147;
                            float _7185;
                            bool _7210;
                            bool _7226;
                            bool _7292;
                            float _7330;
                            bool _7355;
                            vec3 _7371;
                            bool _7372;
                            float _7374;
                            vec3 _7378;
                            bool _7421;
                            float _7517;
                            bool _7519;
                            float _7615;
                            bool _7617;
                            float _7713;
                            bool _7715;
                            float _7811;
                            bool _7813;
                            float _7909;
                            bool _7911;
                            float _8007;
                            bool _8009;
                            bool _8109;
                            ivec2 _8114;
                            bool _8125;
                            bool _8126;
                            vec3 _8128[4];
                            float _8131;
                            ivec2 _8496;
                            bool _8598;
                            bool _8604;
                            ivec2 _8605;
                            bool _8609;
                            bool _8618;
                            bool _8619;
                            bool _8620;
                            bool _8621;
                            bool _8622;
                            ivec2 _8852;
                            vec3 _8949;
                            vec3 _8967;
                            vec3 _8985;
                            for (;;)
                            {
                                if (!(_4966 < 16))
                                {
                                    break;
                                }
                                vec3 _10124 = vec3(0.0);
                                float _10125 = 0.0;
                                vec3 _10126 = vec3(0.0);
                                float _10127 = 0.0;
                                bool _10128 = false;
                                bool _10129 = false;
                                bool _10130 = false;
                                float _5110 = float(_4966 - 4 * (_4966 / 4));
                                float _5112 = float(_4966 / 4);
                                vec2 _5121 = (vec2(_5110, _5112) + fract(_4961 + (vec2(_5112, _5110) * vec2(0.25)))) * vec2(0.25);
                                float _5123 = 6.283185482025146484375 * _5121.x;
                                float _5125 = sqrt(_5121.y);
                                float _5129 = sqrt(max(0.0, 1.0 - (_5125 * _5125)));
                                vec3 _5346 = ((_10313 * (_5129 * cos(_5123))) + (_10314 * (_5129 * sin(_5123)))) + (_10315 * _5125);
                                if (Globals.uScreenTraceSteps > 0)
                                {
                                    vec3 _5358 = vec3(dot(Globals.uViewToWorld0, _5346), dot(Globals.uViewToWorld1, _5346), dot(Globals.uViewToWorld2, _5346));
                                    {
                                        _5081 = vec3(0.0);
                                        if (Globals.uScreenTraceSteps <= 0)
                                        {
                                            _5361 = true;
                                        }
                                        else
                                        {
                                            _5361 = _5358.z == 0.0;
                                        }
                                        if (_5361)
                                        {
                                            _5360 = false;
                                        }
                                        else
                                        {
                                            vec3 _5384 = viewPosition + (_10247 * 0.0199999995529651641845703125);
                                            vec3 _5388 = _5384 + (_5358 * Globals.uScreenTraceDistance);
                                            if (_5388.z < (Globals.uUnproject.z + 0.00999999977648258209228515625))
                                            {
                                                _5362 = _5384 + (_5358 * (((Globals.uUnproject.z + 0.00999999977648258209228515625) - _5384.z) / _5358.z));
                                            }
                                            else
                                            {
                                                _5362 = _5388;
                                            }
                                            if (_5362.z <= Globals.uUnproject.z)
                                            {
                                                _5360 = false;
                                            }
                                            else
                                            {
                                                float _5751 = _5384.z;
                                                vec2 _5762 = (vec2((_5384.x * Globals.uUnproject.x) / _5751, ((-1.0) * (_5384.y * Globals.uUnproject.y)) / _5751) * 0.5) + vec2(0.5);
                                                vec2 _5417 = ((vec2((_5362.x * Globals.uUnproject.x) / _5362.z, ((-1.0) * (_5362.y * Globals.uUnproject.y)) / _5362.z) * 0.5) + vec2(0.5)) - _5762;
                                                int _5432 = int(clamp(length(_5417 / (vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight)))), 1.0, float(Globals.uScreenTraceSteps)));
                                                float _5434 = 1.0 / float(_5432);
                                                float _5451 = fract(52.98291778564453125 * fract(dot((_5762 * vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight))) + vec2(5.588237762451171875 * float(Globals.uFrameIndex & 3)), vec2(0.067110560834407806396484375, 0.005837149918079376220703125))));
                                                float _5363 = 0.0;
                                                int _5364 = 1;
                                                for (;;)
                                                {
                                                    if (!(_5364 <= 256))
                                                    {
                                                        _5365 = -1.0;
                                                        break;
                                                    }
                                                    if (_5364 > _5432)
                                                    {
                                                        _5365 = -1.0;
                                                        break;
                                                    }
                                                    float _5468 = _5434 * (float(_5364) + _5451);
                                                    if (_5468 > 1.0)
                                                    {
                                                        _5365 = -1.0;
                                                        break;
                                                    }
                                                    vec2 _5473 = _5762 + (_5417 * _5468);
                                                    if (any(lessThan(_5473, vec2(0.0))))
                                                    {
                                                        _5361 = true;
                                                    }
                                                    else
                                                    {
                                                        _5361 = any(greaterThan(_5473, vec2(1.0)));
                                                    }
                                                    if (_5361)
                                                    {
                                                        _5365 = -1.0;
                                                        break;
                                                    }
                                                    float _5484 = _5384.z;
                                                    float _5803 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _5473, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                    vec2 _5806 = (_5473 * 2.0) - vec2(1.0);
                                                    vec3 _5818 = vec3(_10342, _10342, _5803);
                                                    float _5492 = _5818.z;
                                                    float _5493 = (1.0 / mix(1.0 / _5484, 1.0 / _5362.z, _5468)) - _5492;
                                                    if (_5493 > 0.0)
                                                    {
                                                        _5366 = _5493 < (Globals.uScreenThickness + (_5492 * 0.0199999995529651641845703125));
                                                    }
                                                    else
                                                    {
                                                        _5366 = false;
                                                    }
                                                    if (_5366)
                                                    {
                                                        _5365 = _5363;
                                                        float _5367 = _5468;
                                                        int _5368 = 0;
                                                        for (;;)
                                                        {
                                                            if (!(_5368 < 4))
                                                            {
                                                                break;
                                                            }
                                                            float _5515 = _5367;
                                                            float _5517 = (_5365 + _5515) * 0.5;
                                                            vec2 _5523 = _5762 + (_5417 * _5517);
                                                            float _5840 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _5523, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                            vec2 _5843 = (_5523 * 2.0) - vec2(1.0);
                                                            if (((1.0 / mix(1.0 / _5484, 1.0 / _5362.z, _5517)) - vec3(_10342, _10342, _5840).z) > 0.0)
                                                            {
                                                                _5367 = _5517;
                                                            }
                                                            else
                                                            {
                                                                _5365 = _5517;
                                                            }
                                                            _5368++;
                                                            continue;
                                                        }
                                                        _5365 = _5367;
                                                        break;
                                                    }
                                                    _5363 = _5468;
                                                    _5364++;
                                                    continue;
                                                }
                                                if (_5365 <= 0.0)
                                                {
                                                    _5360 = false;
                                                }
                                                else
                                                {
                                                    vec2 _5553 = _5762 + (_5417 * _5365);
                                                    vec3 _5562 = (textureLod(_10349, _5553, 0.0).xyz * 2.0) - vec3(1.0);
                                                    vec3 _5867 = vec3(dot(Globals.uViewToWorld0, _5562), dot(Globals.uViewToWorld1, _5562), dot(Globals.uViewToWorld2, _5562));
                                                    if (dot(_5867, _5358) >= 0.0)
                                                    {
                                                        _5360 = false;
                                                    }
                                                    else
                                                    {
                                                        float _5889 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _5553, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                        vec2 _5892 = (_5553 * 2.0) - vec2(1.0);
                                                        vec3 _5904 = vec3((_5892.x * _5889) / Globals.uUnproject.x, ((-1.0) * (_5892.y * _5889)) / Globals.uUnproject.y, _5889);
                                                        vec3 _5587 = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _5904.x)) + (Globals.uViewToWorld1 * _5904.y)) + (Globals.uViewToWorld2 * _5904.z);
                                                        float _5590 = _5587.x;
                                                        float _5598 = _5587.y;
                                                        float _5606 = _5587.z;
                                                        vec3 _5611 = ((Globals.uColourWorldToView0 * (_5590 - Globals.uColourCameraToCache.x)) + (Globals.uColourWorldToView1 * (_5598 - Globals.uColourCameraToCache.y))) + (Globals.uColourWorldToView2 * (_5606 - Globals.uColourCameraToCache.z));
                                                        if (Globals.uHasHistory == 0)
                                                        {
                                                            _5361 = true;
                                                        }
                                                        else
                                                        {
                                                            _5361 = _5611.z <= Globals.uUnproject.z;
                                                        }
                                                        if (_5361)
                                                        {
                                                            _5360 = false;
                                                        }
                                                        else
                                                        {
                                                            float _5912 = _5611.z;
                                                            vec2 _5923 = (vec2((_5611.x * Globals.uUnproject.x) / _5912, ((-1.0) * (_5611.y * Globals.uUnproject.y)) / _5912) * 0.5) + vec2(0.5);
                                                            if (any(lessThan(_5923, vec2(0.0))))
                                                            {
                                                                _5361 = true;
                                                            }
                                                            else
                                                            {
                                                                _5361 = any(greaterThan(_5923, vec2(1.0)));
                                                            }
                                                            if (_5361)
                                                            {
                                                                _5360 = false;
                                                            }
                                                            else
                                                            {
                                                                vec3 _5656 = ((Globals.uPrevWorldToView0 * (_5590 - Globals.uPrevCameraToCache.x)) + (Globals.uPrevWorldToView1 * (_5598 - Globals.uPrevCameraToCache.y))) + (Globals.uPrevWorldToView2 * (_5606 - Globals.uPrevCameraToCache.z));
                                                                float _5657 = _5656.z;
                                                                if (_5657 <= Globals.uUnproject.z)
                                                                {
                                                                    _5360 = false;
                                                                }
                                                                else
                                                                {
                                                                    float _5931 = _5656.z;
                                                                    vec4 _5690 = texelFetch(_10352, ivec3(clamp(ivec2(((vec2((_5656.x * Globals.uUnproject.x) / _5931, ((-1.0) * (_5656.y * Globals.uUnproject.y)) / _5931) * 0.5) + vec2(0.5)) * vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight))) / ivec2(Globals.uProbeStep), ivec2(0), ((ivec2(Globals.uScreenWidth, Globals.uScreenHeight) + ivec2(Globals.uProbeStep - 1)) / ivec2(Globals.uProbeStep)) - ivec2(1)), 0).xy, 0);
                                                                    if (_5690.w <= 0.0)
                                                                    {
                                                                        _5361 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _5361 = abs(dot((_5690.xyz + Globals.uPrevCameraToCache) - _5587, normalize(((Globals.uViewToWorld0 * _5867.x) + (Globals.uViewToWorld1 * _5867.y)) + (Globals.uViewToWorld2 * _5867.z)))) > max(0.100000001490116119384765625, 2.0 * (((2.0 * _5657) * float(Globals.uProbeStep)) / (Globals.uUnproject.y * float(Globals.uScreenHeight))));
                                                                    }
                                                                    if (_5361)
                                                                    {
                                                                        _5360 = false;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec4 _5734 = textureLod(_10354, _5923, 0.0);
                                                                        if (_5734.w < 0.5)
                                                                        {
                                                                            _5360 = false;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec3 _5740 = _5734.xyz;
                                                                            float _5950 = max(_5734.x, max(_5734.y, _5734.z));
                                                                            if (_5950 > Globals.uMaxRayIntensity)
                                                                            {
                                                                                _5943 = _5740 * (Globals.uMaxRayIntensity / _5950);
                                                                            }
                                                                            else
                                                                            {
                                                                                _5943 = _5740;
                                                                            }
                                                                            _5081 = _5943;
                                                                            _5360 = true;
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
                                    if (_5360)
                                    {
                                        _5078 = 1;
                                        _5079 = _5081;
                                    }
                                    else
                                    {
                                        _5078 = 0;
                                        _5079 = vec3(0.0);
                                    }
                                    _5080 = _5360;
                                }
                                else
                                {
                                    _5080 = false;
                                    _5078 = 0;
                                    _5079 = vec3(0.0);
                                }
                                if (!_5080)
                                {
                                    _5961 = false;
                                    {
                                        _5083 = _10248;
                                        if (Globals.uShadowLevels <= 0)
                                        {
                                            _5961 = true;
                                            _5962 = 1.0;
                                        }
                                        else
                                        {
                                            vec3 _5985 = _10248 + ((worldNormal * Globals.uClipmapOrigin.data[0].w) * 1.5);
                                            float _5996 = (Globals.uClipmapOrigin.data[0].w * float(Globals.uShadowResolution)) * float(1 << (Globals.uShadowLevels - 1));
                                            int _5963 = 0;
                                            float _5964 = 0.0;
                                            for (;;)
                                            {
                                                if (_5963 < 64)
                                                {
                                                    _5965 = _5964 < _5996;
                                                }
                                                else
                                                {
                                                    _5965 = false;
                                                }
                                                if (!_5965)
                                                {
                                                    break;
                                                }
                                                vec3 _6013 = _5985 + (_5346 * _5964);
                                                _6042 = false;
                                                {
                                                    _5966 = false;
                                                    _5968 = Globals.uClipmapOrigin.data[0].w;
                                                    int _6044 = 0;
                                                    for (;;)
                                                    {
                                                        bool _6056_ladder_break = false;
                                                        {
                                                            if (!(_6044 < Globals.uShadowLevels))
                                                            {
                                                                _6056_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                vec3 _6071 = (_6013 - Globals.uClipmapOrigin.data[_6044].xyz) / vec3(Globals.uClipmapOrigin.data[_6044].w);
                                                                if (any(lessThan(_6071, vec3(0.5))))
                                                                {
                                                                    _6045 = true;
                                                                }
                                                                else
                                                                {
                                                                    _6045 = any(greaterThan(_6071, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                }
                                                                if (!(_6045))
                                                                {
                                                                    _5966 = true;
                                                                    _5968 = Globals.uClipmapOrigin.data[_6044].w;
                                                                    _6042 = true;
                                                                    _6043 = ((textureLod(_10356, vec3(_6071.x / float(Globals.uShadowResolution), _6071.y / float(Globals.uShadowResolution), ((float(_6044) * float(Globals.uShadowResolution)) + _6071.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6044];
                                                                    _6056_ladder_break = true;
                                                                }
                                                            }
                                                        }
                                                        if (_6056_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _6044++;
                                                        continue;
                                                    }
                                                    if (!(_6042))
                                                    {
                                                        _6042 = true;
                                                        _6043 = 1000000.0;
                                                    }
                                                }
                                                if (!_5966)
                                                {
                                                    _5961 = true;
                                                    _5962 = 1.0;
                                                    break;
                                                }
                                                float _6147 = (0.5 * _5968) * clamp(_5964 / max(2.0 * _5968, 9.9999999747524270787835121154785e-07), 0.0, 1.0);
                                                float _5969 = max((_5964 + _6043) - _6147, 0.0);
                                                if (_6043 < _6147)
                                                {
                                                    _5083 = _5985 + (_5346 * _5969);
                                                    _5961 = true;
                                                    _5962 = 0.0;
                                                    break;
                                                }
                                                _5963++;
                                                _5964 += max(_6043, _5968 * 0.25);
                                                continue;
                                            }
                                            if (!(_5961))
                                            {
                                                _5961 = true;
                                                _5962 = 1.0;
                                            }
                                        }
                                    }
                                    bool _5154 = _5962 <= 0.5;
                                    vec3 _5156 = world + (worldNormal * 0.100000001490116119384765625);
                                    if (_5154)
                                    {
                                        _5084 = length(_5083 - world);
                                    }
                                    else
                                    {
                                        _5084 = 1000000015047466219876688855040.0;
                                    }
                                    vec3 _5165 = _5156 + Globals.uTraceOrigin;
                                    _6152 = false;
                                    {
                                        if (Globals.uTerrainMap0.w < 0.5)
                                        {
                                            _6154 = true;
                                        }
                                        else
                                        {
                                            _6154 = _5346.z > (-0.00999999977648258209228515625);
                                        }
                                        if (_6154)
                                        {
                                            _6154 = true;
                                        }
                                        else
                                        {
                                            _6154 = Globals.uTerrainMap0.z <= 0.0;
                                        }
                                        if (_6154)
                                        {
                                            _6152 = true;
                                            _6153 = -1.0;
                                        }
                                        else
                                        {
                                            float _6183 = 0.5 / Globals.uTerrainMap0.z;
                                            float _6155 = 0.0;
                                            int _6156 = 1;
                                            for (;;)
                                            {
                                                if (!(_6156 <= 64))
                                                {
                                                    break;
                                                }
                                                float _6195 = min(float(_6156) * _6183, 32.0);
                                                vec3 _6197 = _5165 + (_5346 * _6195);
                                                float _10100 = Globals.uTerrainMap1.z;
                                                float _10101 = Globals.uTerrainMap1.w;
                                                vec2 _10102 = Globals.uTerrainMap1.xy;
                                                ivec2 _6299 = ivec2(floor((_6197.xy - Globals.uTerrainMap0.xy) * Globals.uTerrainMap0.z));
                                                if (Globals.uTerrainMap0.w > 0.5)
                                                {
                                                    _6300 = _6299.x >= 0;
                                                }
                                                else
                                                {
                                                    _6300 = false;
                                                }
                                                if (_6300)
                                                {
                                                    _6300 = _6299.y >= 0;
                                                }
                                                else
                                                {
                                                    _6300 = false;
                                                }
                                                if (_6300)
                                                {
                                                    _6300 = _6299.x < int(_10102.x);
                                                }
                                                else
                                                {
                                                    _6300 = false;
                                                }
                                                if (_6300)
                                                {
                                                    _6300 = _6299.y < int(_10102.y);
                                                }
                                                else
                                                {
                                                    _6300 = false;
                                                }
                                                if (_6300)
                                                {
                                                    vec4 _6285 = texelFetch(_10359, ivec3(_6299, 0).xy, 0);
                                                    float _6350 = floor((_6285.z * 255.0) + 0.5) + (floor((_6285.y * 255.0) + 0.5) * 256.0);
                                                    if (_6350 < 0.5)
                                                    {
                                                        _6338 = -1000000015047466219876688855040.0;
                                                    }
                                                    else
                                                    {
                                                        _6338 = _10100 + ((_6350 - 1.0) * _10101);
                                                    }
                                                    _6275 = _6338;
                                                }
                                                else
                                                {
                                                    _6275 = -1000000015047466219876688855040.0;
                                                }
                                                if (_6197.z <= _6275)
                                                {
                                                    float _6158 = _6155;
                                                    float _6159 = _6195;
                                                    int _6160 = 0;
                                                    for (;;)
                                                    {
                                                        if (!(_6160 < 4))
                                                        {
                                                            break;
                                                        }
                                                        float _6213 = _6159;
                                                        float _6215 = (_6158 + _6213) * 0.5;
                                                        vec3 _6217 = _5165 + (_5346 * _6215);
                                                        float _10112 = Globals.uTerrainMap1.z;
                                                        float _10113 = Globals.uTerrainMap1.w;
                                                        vec2 _10114 = Globals.uTerrainMap1.xy;
                                                        ivec2 _6387 = ivec2(floor((_6217.xy - Globals.uTerrainMap0.xy) * Globals.uTerrainMap0.z));
                                                        if (Globals.uTerrainMap0.w > 0.5)
                                                        {
                                                            _6388 = _6387.x >= 0;
                                                        }
                                                        else
                                                        {
                                                            _6388 = false;
                                                        }
                                                        if (_6388)
                                                        {
                                                            _6388 = _6387.y >= 0;
                                                        }
                                                        else
                                                        {
                                                            _6388 = false;
                                                        }
                                                        if (_6388)
                                                        {
                                                            _6388 = _6387.x < int(_10114.x);
                                                        }
                                                        else
                                                        {
                                                            _6388 = false;
                                                        }
                                                        if (_6388)
                                                        {
                                                            _6388 = _6387.y < int(_10114.y);
                                                        }
                                                        else
                                                        {
                                                            _6388 = false;
                                                        }
                                                        if (_6388)
                                                        {
                                                            vec4 _6373 = texelFetch(_10359, ivec3(_6387, 0).xy, 0);
                                                            float _6438 = floor((_6373.z * 255.0) + 0.5) + (floor((_6373.y * 255.0) + 0.5) * 256.0);
                                                            if (_6438 < 0.5)
                                                            {
                                                                _6426 = -1000000015047466219876688855040.0;
                                                            }
                                                            else
                                                            {
                                                                _6426 = _10112 + ((_6438 - 1.0) * _10113);
                                                            }
                                                            _6363 = _6426;
                                                        }
                                                        else
                                                        {
                                                            _6363 = -1000000015047466219876688855040.0;
                                                        }
                                                        if (_6217.z <= _6363)
                                                        {
                                                            _6159 = _6215;
                                                        }
                                                        else
                                                        {
                                                            _6158 = _6215;
                                                        }
                                                        _6160++;
                                                        continue;
                                                    }
                                                    _6152 = true;
                                                    _6153 = _6159;
                                                    break;
                                                }
                                                if (_6195 >= 32.0)
                                                {
                                                    break;
                                                }
                                                if (_6195 >= _5084)
                                                {
                                                    break;
                                                }
                                                _6155 = _6195;
                                                _6156++;
                                                continue;
                                            }
                                            if (!(_6152))
                                            {
                                                _6152 = true;
                                                _6153 = -1.0;
                                            }
                                        }
                                    }
                                    if (_6153 >= 0.0)
                                    {
                                        if (!_5154)
                                        {
                                            _5085 = true;
                                        }
                                        else
                                        {
                                            _5085 = _5084 > _6153;
                                        }
                                    }
                                    else
                                    {
                                        _5085 = false;
                                    }
                                    if (_5085)
                                    {
                                        vec3 _5182 = _5156 + (_5346 * _6153);
                                        float _5188 = 0.5 * Globals.uClipmapOrigin.data[0].w;
                                        {
                                            _5086 = vec3(0.0);
                                            if (Globals.uLookupBuckets <= 0)
                                            {
                                                _6456 = false;
                                            }
                                            else
                                            {
                                                ivec3 _6495 = ivec3(floor((_5182 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                                int _6842 = int((((uint(_6495.x) * 2376512323u) ^ (uint(_6495.y) * 3625334849u)) ^ (uint(_6495.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                                uvec2 _6500 = uvec2(textureSize(_10362, 0));
                                                vec2 _6507 = vec2(float(_6500.x), float(_6500.y));
                                                int _6459 = 0;
                                                float _6460 = 0.0;
                                                for (;;)
                                                {
                                                    if (!(_6459 <= uCells._member0[Globals.uLookupBuckets].y))
                                                    {
                                                        break;
                                                    }
                                                    bool _6521 = _6459 == 0;
                                                    if (_6521)
                                                    {
                                                        _6461 = uCells._member0[_6842];
                                                    }
                                                    else
                                                    {
                                                        int _6847 = uCells._member0[Globals.uLookupBuckets].x + ((_6459 - 1) * 6);
                                                        float _6864 = intBitsToFloat(uCellPages_1._member0[_6847 + 3]) + _5188;
                                                        vec3 _6865 = _5182 - vec3(intBitsToFloat(uCellPages_1._member0[_6847]), intBitsToFloat(uCellPages_1._member0[_6847 + 1]), intBitsToFloat(uCellPages_1._member0[_6847 + 2]));
                                                        if (dot(_6865, _6865) > (_6864 * _6864))
                                                        {
                                                            _6843 = ivec2(0);
                                                        }
                                                        else
                                                        {
                                                            _6843 = ivec2(uCellPages_1._member0[_6847 + 4], uCellPages_1._member0[_6847 + 5]);
                                                        }
                                                        _6461 = _6843;
                                                    }
                                                    int _6462 = 0;
                                                    float _6463 = _6460;
                                                    for (;;)
                                                    {
                                                        bool _6532_ladder_break = false;
                                                        {
                                                            if (!(_6462 < _6461.y))
                                                            {
                                                                _6532_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                int _6543 = _6461.x + _6462;
                                                                int _6546 = uCellPages_1._member0[_6543] * 10;
                                                                if (!((uPages._member0[_6546 + 5].w > 0.5) == _6521))
                                                                {
                                                                    int _6555 = _6546 + 9;
                                                                    vec3 _6559 = _5182 - uPages._member0[_6555].xyz;
                                                                    float _6561 = uPages._member0[_6555].w + _5188;
                                                                    if (!(dot(_6559, _6559) > (_6561 * _6561)))
                                                                    {
                                                                        int _6881 = uCellPages_1._member0[_6543] * 10;
                                                                        vec4 _6470 = uPages._member0[_6881];
                                                                        vec4 _6471 = uPages._member0[_6881 + 1];
                                                                        int _6887 = _6881 + 2;
                                                                        int _6890 = _6881 + 3;
                                                                        int _6893 = _6881 + 4;
                                                                        int _6899 = _6881 + 6;
                                                                        int _6902 = _6881 + 7;
                                                                        int _6905 = _6881 + 8;
                                                                        vec3 _6912 = _5182 - vec3(uPages._member0[_6899].w, uPages._member0[_6902].w, uPages._member0[_6905].w);
                                                                        vec3 _6925 = vec3(dot(uPages._member0[_6899].xyz, _6912), dot(uPages._member0[_6902].xyz, _6912), dot(uPages._member0[_6905].xyz, _6912)) - uPages._member0[_6887].xyz;
                                                                        vec2 _6929 = max(vec2(uPages._member0[_6887].w, uPages._member0[_6890].w), vec2(9.9999999747524270787835121154785e-07));
                                                                        vec2 _6465 = _6929;
                                                                        vec2 _6464 = vec2(dot(_6925, uPages._member0[_6890].xyz), dot(_6925, uPages._member0[_6893].xyz)) / _6929;
                                                                        float _6466 = -dot(_6925, uPages._member0[_6881 + 5].xyz);
                                                                        float _6467 = uPages._member0[_6893].w;
                                                                        float _6570 = dot(uPages._member0[_6881 + 5].xyz, vec3(uPages._member0[_6899].z, uPages._member0[_6902].z, uPages._member0[_6905].z));
                                                                        if (!(_6570 < 0.100000001490116119384765625))
                                                                        {
                                                                            float _6575 = Globals.uClipmapOrigin.data[0].w * 0.25;
                                                                            vec2 _6578 = vec2(_6575) / _6465;
                                                                            if (abs(_6464.x) > (1.0 + _6578.x))
                                                                            {
                                                                                _6472 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _6472 = abs(_6464.y) > (1.0 + _6578.y);
                                                                            }
                                                                            if (!(_6472))
                                                                            {
                                                                                if (_6466 < (Globals.uClipmapOrigin.data[0].w * (-0.25)))
                                                                                {
                                                                                    _6473 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _6473 = _6466 > (_6467 + _6575);
                                                                                }
                                                                                if (!(_6473))
                                                                                {
                                                                                    vec2 _6622 = (_6471.xy + (((clamp(_6464, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _6471.zw)) - vec2(0.5);
                                                                                    vec2 _6623 = floor(_6622);
                                                                                    vec2 _6624 = _6622 - _6623;
                                                                                    vec2 _6630 = _6470.zw / max(_6471.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                                    float _6634 = _6466 / max(_6467, 9.9999999747524270787835121154785e-07);
                                                                                    float _6638 = _5188 / max(0.5 * _6467, 9.9999999747524270787835121154785e-07);
                                                                                    vec4 _6474 = vec4(0.0);
                                                                                    int _6477 = 0;
                                                                                    for (;;)
                                                                                    {
                                                                                        if (!(_6477 < 4))
                                                                                        {
                                                                                            break;
                                                                                        }
                                                                                        vec2 _6653 = vec2(float(_6477 & 1), float(_6477 >> 1));
                                                                                        vec2 _6656 = (_6623 + _6653) + vec2(0.5);
                                                                                        vec2 _6657 = _6656 / _6507;
                                                                                        if (textureLod(_10364, _6657, 0.0).w >= 0.5)
                                                                                        {
                                                                                            _6478 = 1.0;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _6478 = 0.0;
                                                                                        }
                                                                                        vec2 _6686 = mix(vec2(1.0) - _6624, _6624, _6653);
                                                                                        _6474[_6477] = ((_6686.x * _6686.y) * _6478) * (1.0 - clamp((abs(_6634 - textureLod(_10366, _6657, 0.0).x) - _6638) / (0.25 * _6638), 0.0, 1.0));
                                                                                        _6475[_6477] = textureLod(_10368, (floor(_6470.xy + ((_6656 - _6471.xy) * _6630)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                                        _6477++;
                                                                                        continue;
                                                                                    }
                                                                                    float _6733 = ((_6474.x + _6474.y) + _6474.z) + _6474.w;
                                                                                    float _6734 = (_6570 * _6570) * _6733;
                                                                                    if (!(_6734 <= 0.0))
                                                                                    {
                                                                                        _5086 += (max(((((_6475[0] * _6474.x) + (_6475[1] * _6474.y)) + (_6475[2] * _6474.z)) + (_6475[3] * _6474.w)) / vec3(_6733), vec3(0.0)) * _6734);
                                                                                        _6463 += _6734;
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                        if (_6532_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _6462++;
                                                        continue;
                                                    }
                                                    _6459++;
                                                    _6460 = _6463;
                                                    continue;
                                                }
                                                if (_6460 <= 0.0)
                                                {
                                                    _5086 = vec3(0.0);
                                                    _6456 = false;
                                                }
                                                else
                                                {
                                                    _5086 /= vec3(_6460);
                                                    _6456 = true;
                                                }
                                            }
                                        }
                                        if (_6456)
                                        {
                                            vec3 _5194 = _5086 * Globals.uBounceScale;
                                            float _6947 = max(_5194.x, max(_5194.y, _5194.z));
                                            if (_6947 > Globals.uMaxRayIntensity)
                                            {
                                                _6940 = _5194 * (Globals.uMaxRayIntensity / _6947);
                                            }
                                            else
                                            {
                                                _6940 = _5194;
                                            }
                                            _10124 = _6940;
                                            _10125 = 1.0;
                                            _10128 = true;
                                            _5080 = true;
                                            _5078 = 2;
                                            _5079 = _5194;
                                        }
                                        _5085 = false;
                                    }
                                    else
                                    {
                                        _5085 = _5154;
                                    }
                                    if (_5080)
                                    {
                                        _5082 = 1.0;
                                    }
                                    else
                                    {
                                        if (_5085)
                                        {
                                            float _5221 = 1.5 * Globals.uClipmapOrigin.data[0].w;
                                            vec3 _5234 = world + Globals.uTraceOrigin;
                                            {
                                                float _9998 = Globals.uShelterMap1.z;
                                                float _9999 = Globals.uShelterMap1.w;
                                                float _10000 = Globals.uShelterMap2.x;
                                                float _10001 = Globals.uShelterMap2.y;
                                                ivec2 _7146 = ivec2(floor((_5234.xy - Globals.uShelterMap0.xy) * Globals.uShelterMap0.z));
                                                vec2 _10044 = Globals.uShelterMap1.xy;
                                                if (Globals.uShelterMap0.w > 0.5)
                                                {
                                                    _7147 = _7146.x >= 0;
                                                }
                                                else
                                                {
                                                    _7147 = false;
                                                }
                                                if (_7147)
                                                {
                                                    _7147 = _7146.y >= 0;
                                                }
                                                else
                                                {
                                                    _7147 = false;
                                                }
                                                if (_7147)
                                                {
                                                    _7147 = _7146.x < int(_10044.x);
                                                }
                                                else
                                                {
                                                    _7147 = false;
                                                }
                                                if (_7147)
                                                {
                                                    _7147 = _7146.y < int(_10044.y);
                                                }
                                                else
                                                {
                                                    _7147 = false;
                                                }
                                                if (!_7147)
                                                {
                                                    _7081 = false;
                                                }
                                                else
                                                {
                                                    vec4 _7130 = texelFetch(_10371, ivec3(_7146, 0).xy, 0);
                                                    float _10048 = _9998;
                                                    float _10049 = _9999;
                                                    float _7197 = floor((_7130.z * 255.0) + 0.5) + (floor((_7130.y * 255.0) + 0.5) * 256.0);
                                                    if (_7197 < 0.5)
                                                    {
                                                        _7185 = -1000000015047466219876688855040.0;
                                                    }
                                                    else
                                                    {
                                                        _7185 = _10048 + ((_7197 - 1.0) * _10049);
                                                    }
                                                    float _7133 = _5234.z;
                                                    float _10053 = _10001;
                                                    if (_7185 > (_7133 + _10000))
                                                    {
                                                        _7210 = _7185 < (_7133 + _10053);
                                                    }
                                                    else
                                                    {
                                                        _7210 = false;
                                                    }
                                                    _7081 = _7210;
                                                }
                                            }
                                            if (!_7081)
                                            {
                                                vec3 _5241 = _5083 + Globals.uTraceOrigin;
                                                {
                                                    float _9936 = Globals.uShelterMap1.z;
                                                    float _9937 = Globals.uShelterMap1.w;
                                                    float _9938 = Globals.uShelterMap2.x;
                                                    float _9939 = Globals.uShelterMap2.y;
                                                    ivec2 _7291 = ivec2(floor((_5241.xy - Globals.uShelterMap0.xy) * Globals.uShelterMap0.z));
                                                    vec2 _9984 = Globals.uShelterMap1.xy;
                                                    if (Globals.uShelterMap0.w > 0.5)
                                                    {
                                                        _7292 = _7291.x >= 0;
                                                    }
                                                    else
                                                    {
                                                        _7292 = false;
                                                    }
                                                    if (_7292)
                                                    {
                                                        _7292 = _7291.y >= 0;
                                                    }
                                                    else
                                                    {
                                                        _7292 = false;
                                                    }
                                                    if (_7292)
                                                    {
                                                        _7292 = _7291.x < int(_9984.x);
                                                    }
                                                    else
                                                    {
                                                        _7292 = false;
                                                    }
                                                    if (_7292)
                                                    {
                                                        _7292 = _7291.y < int(_9984.y);
                                                    }
                                                    else
                                                    {
                                                        _7292 = false;
                                                    }
                                                    if (!_7292)
                                                    {
                                                        _7226 = false;
                                                    }
                                                    else
                                                    {
                                                        vec4 _7275 = texelFetch(_10371, ivec3(_7291, 0).xy, 0);
                                                        float _9988 = _9936;
                                                        float _9989 = _9937;
                                                        float _7342 = floor((_7275.z * 255.0) + 0.5) + (floor((_7275.y * 255.0) + 0.5) * 256.0);
                                                        if (_7342 < 0.5)
                                                        {
                                                            _7330 = -1000000015047466219876688855040.0;
                                                        }
                                                        else
                                                        {
                                                            _7330 = _9988 + ((_7342 - 1.0) * _9989);
                                                        }
                                                        float _7278 = _5241.z;
                                                        float _9993 = _9939;
                                                        if (_7330 > (_7278 + _9938))
                                                        {
                                                            _7355 = _7330 < (_7278 + _9993);
                                                        }
                                                        else
                                                        {
                                                            _7355 = false;
                                                        }
                                                        _7226 = _7355;
                                                    }
                                                }
                                                _5080 = _7226;
                                            }
                                            else
                                            {
                                                _5080 = false;
                                            }
                                            if (_5080)
                                            {
                                                _10127 += 1.0;
                                                _10130 = true;
                                                _5090 = 0.0;
                                            }
                                            else
                                            {
                                                _5090 = smoothstep(_5221, 2.0 * Globals.uClipmapOrigin.data[0].w, length(_5083 - world)) * smoothstep(0.75 * Globals.uClipmapOrigin.data[0].w, _5221, dot(_5083 - world, worldNormal));
                                            }
                                            if (_5090 > 0.0)
                                            {
                                                {
                                                    _7418 = false;
                                                    {
                                                        _7372 = false;
                                                        _7374 = Globals.uClipmapOrigin.data[0].w;
                                                        int _7420 = 0;
                                                        for (;;)
                                                        {
                                                            bool _7432_ladder_break = false;
                                                            {
                                                                if (!(_7420 < Globals.uShadowLevels))
                                                                {
                                                                    _7432_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _7447 = (_5083 - Globals.uClipmapOrigin.data[_7420].xyz) / vec3(Globals.uClipmapOrigin.data[_7420].w);
                                                                    if (any(lessThan(_7447, vec3(0.5))))
                                                                    {
                                                                        _7421 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _7421 = any(greaterThan(_7447, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                    }
                                                                    if (!(_7421))
                                                                    {
                                                                        _7372 = true;
                                                                        _7374 = Globals.uClipmapOrigin.data[_7420].w;
                                                                        _7418 = true;
                                                                        _7432_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_7432_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _7420++;
                                                            continue;
                                                        }
                                                        if (!(_7418))
                                                        {
                                                            _7418 = true;
                                                        }
                                                    }
                                                    if (!_7372)
                                                    {
                                                        _7371 = vec3(0.0);
                                                    }
                                                    else
                                                    {
                                                        float _7388 = 0.5 * _7374;
                                                        vec3 _7389 = vec3(_7388, 0.0, 0.0);
                                                        vec3 _7390 = _5083 + _7389;
                                                        _7516 = false;
                                                        {
                                                            int _7518 = 0;
                                                            for (;;)
                                                            {
                                                                bool _7530_ladder_break = false;
                                                                {
                                                                    if (!(_7518 < Globals.uShadowLevels))
                                                                    {
                                                                        _7530_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _7545 = (_7390 - Globals.uClipmapOrigin.data[_7518].xyz) / vec3(Globals.uClipmapOrigin.data[_7518].w);
                                                                        if (any(lessThan(_7545, vec3(0.5))))
                                                                        {
                                                                            _7519 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7519 = any(greaterThan(_7545, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_7519))
                                                                        {
                                                                            _7516 = true;
                                                                            _7517 = ((textureLod(_10356, vec3(_7545.x / float(Globals.uShadowResolution), _7545.y / float(Globals.uShadowResolution), ((float(_7518) * float(Globals.uShadowResolution)) + _7545.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7518];
                                                                            _7530_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_7530_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _7518++;
                                                                continue;
                                                            }
                                                            if (!(_7516))
                                                            {
                                                                _7516 = true;
                                                                _7517 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7392 = _5083 - _7389;
                                                        _7614 = false;
                                                        {
                                                            int _7616 = 0;
                                                            for (;;)
                                                            {
                                                                bool _7628_ladder_break = false;
                                                                {
                                                                    if (!(_7616 < Globals.uShadowLevels))
                                                                    {
                                                                        _7628_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _7643 = (_7392 - Globals.uClipmapOrigin.data[_7616].xyz) / vec3(Globals.uClipmapOrigin.data[_7616].w);
                                                                        if (any(lessThan(_7643, vec3(0.5))))
                                                                        {
                                                                            _7617 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7617 = any(greaterThan(_7643, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_7617))
                                                                        {
                                                                            _7614 = true;
                                                                            _7615 = ((textureLod(_10356, vec3(_7643.x / float(Globals.uShadowResolution), _7643.y / float(Globals.uShadowResolution), ((float(_7616) * float(Globals.uShadowResolution)) + _7643.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7616];
                                                                            _7628_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_7628_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _7616++;
                                                                continue;
                                                            }
                                                            if (!(_7614))
                                                            {
                                                                _7614 = true;
                                                                _7615 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7395 = vec3(0.0, _7388, 0.0);
                                                        vec3 _7396 = _5083 + _7395;
                                                        _7712 = false;
                                                        {
                                                            int _7714 = 0;
                                                            for (;;)
                                                            {
                                                                bool _7726_ladder_break = false;
                                                                {
                                                                    if (!(_7714 < Globals.uShadowLevels))
                                                                    {
                                                                        _7726_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _7741 = (_7396 - Globals.uClipmapOrigin.data[_7714].xyz) / vec3(Globals.uClipmapOrigin.data[_7714].w);
                                                                        if (any(lessThan(_7741, vec3(0.5))))
                                                                        {
                                                                            _7715 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7715 = any(greaterThan(_7741, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_7715))
                                                                        {
                                                                            _7712 = true;
                                                                            _7713 = ((textureLod(_10356, vec3(_7741.x / float(Globals.uShadowResolution), _7741.y / float(Globals.uShadowResolution), ((float(_7714) * float(Globals.uShadowResolution)) + _7741.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7714];
                                                                            _7726_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_7726_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _7714++;
                                                                continue;
                                                            }
                                                            if (!(_7712))
                                                            {
                                                                _7712 = true;
                                                                _7713 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7398 = _5083 - _7395;
                                                        _7810 = false;
                                                        {
                                                            int _7812 = 0;
                                                            for (;;)
                                                            {
                                                                bool _7824_ladder_break = false;
                                                                {
                                                                    if (!(_7812 < Globals.uShadowLevels))
                                                                    {
                                                                        _7824_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _7839 = (_7398 - Globals.uClipmapOrigin.data[_7812].xyz) / vec3(Globals.uClipmapOrigin.data[_7812].w);
                                                                        if (any(lessThan(_7839, vec3(0.5))))
                                                                        {
                                                                            _7813 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7813 = any(greaterThan(_7839, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_7813))
                                                                        {
                                                                            _7810 = true;
                                                                            _7811 = ((textureLod(_10356, vec3(_7839.x / float(Globals.uShadowResolution), _7839.y / float(Globals.uShadowResolution), ((float(_7812) * float(Globals.uShadowResolution)) + _7839.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7812];
                                                                            _7824_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_7824_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _7812++;
                                                                continue;
                                                            }
                                                            if (!(_7810))
                                                            {
                                                                _7810 = true;
                                                                _7811 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7401 = vec3(0.0, 0.0, _7388);
                                                        vec3 _7402 = _5083 + _7401;
                                                        _7908 = false;
                                                        {
                                                            int _7910 = 0;
                                                            for (;;)
                                                            {
                                                                bool _7922_ladder_break = false;
                                                                {
                                                                    if (!(_7910 < Globals.uShadowLevels))
                                                                    {
                                                                        _7922_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _7937 = (_7402 - Globals.uClipmapOrigin.data[_7910].xyz) / vec3(Globals.uClipmapOrigin.data[_7910].w);
                                                                        if (any(lessThan(_7937, vec3(0.5))))
                                                                        {
                                                                            _7911 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7911 = any(greaterThan(_7937, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_7911))
                                                                        {
                                                                            _7908 = true;
                                                                            _7909 = ((textureLod(_10356, vec3(_7937.x / float(Globals.uShadowResolution), _7937.y / float(Globals.uShadowResolution), ((float(_7910) * float(Globals.uShadowResolution)) + _7937.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7910];
                                                                            _7922_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_7922_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _7910++;
                                                                continue;
                                                            }
                                                            if (!(_7908))
                                                            {
                                                                _7908 = true;
                                                                _7909 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7404 = _5083 - _7401;
                                                        _8006 = false;
                                                        {
                                                            int _8008 = 0;
                                                            for (;;)
                                                            {
                                                                bool _8020_ladder_break = false;
                                                                {
                                                                    if (!(_8008 < Globals.uShadowLevels))
                                                                    {
                                                                        _8020_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _8035 = (_7404 - Globals.uClipmapOrigin.data[_8008].xyz) / vec3(Globals.uClipmapOrigin.data[_8008].w);
                                                                        if (any(lessThan(_8035, vec3(0.5))))
                                                                        {
                                                                            _8009 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _8009 = any(greaterThan(_8035, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_8009))
                                                                        {
                                                                            _8006 = true;
                                                                            _8007 = ((textureLod(_10356, vec3(_8035.x / float(Globals.uShadowResolution), _8035.y / float(Globals.uShadowResolution), ((float(_8008) * float(Globals.uShadowResolution)) + _8035.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_8008];
                                                                            _8020_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_8020_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _8008++;
                                                                continue;
                                                            }
                                                            if (!(_8006))
                                                            {
                                                                _8006 = true;
                                                                _8007 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _7407 = vec3(_7517 - _7615, _7713 - _7811, _7909 - _8007);
                                                        float _7408 = dot(_7407, _7407);
                                                        if (_7408 < 1.0000000133514319600180897396058e-10)
                                                        {
                                                            _7378 = vec3(0.0);
                                                        }
                                                        else
                                                        {
                                                            _7378 = _7407 * inversesqrt(_7408);
                                                        }
                                                        _7371 = _7378;
                                                    }
                                                }
                                                if (dot(_7371, _5346) > 0.0)
                                                {
                                                    _5091 = -_7371;
                                                }
                                                else
                                                {
                                                    _5091 = _7371;
                                                }
                                            }
                                            else
                                            {
                                                _5091 = vec3(0.0);
                                            }
                                            if (_5090 <= 0.0)
                                            {
                                                _5082 = 0.0;
                                            }
                                            else
                                            {
                                                if (dot(_5091, _5091) > 0.5)
                                                {
                                                    float _5273 = 0.5 * Globals.uClipmapOrigin.data[0].w;
                                                    {
                                                        _5092 = vec3(0.0);
                                                        if (Globals.uLookupBuckets <= 0)
                                                        {
                                                            _8109 = false;
                                                        }
                                                        else
                                                        {
                                                            ivec3 _8148 = ivec3(floor((_5083 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                                            int _8495 = int((((uint(_8148.x) * 2376512323u) ^ (uint(_8148.y) * 3625334849u)) ^ (uint(_8148.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                                            uvec2 _8153 = uvec2(textureSize(_10362, 0));
                                                            vec2 _8160 = vec2(float(_8153.x), float(_8153.y));
                                                            int _8112 = 0;
                                                            float _8113 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_8112 <= uCells._member0[Globals.uLookupBuckets].y))
                                                                {
                                                                    break;
                                                                }
                                                                bool _8174 = _8112 == 0;
                                                                if (_8174)
                                                                {
                                                                    _8114 = uCells._member0[_8495];
                                                                }
                                                                else
                                                                {
                                                                    int _8500 = uCells._member0[Globals.uLookupBuckets].x + ((_8112 - 1) * 6);
                                                                    float _8517 = intBitsToFloat(uCellPages_1._member0[_8500 + 3]) + _5273;
                                                                    vec3 _8518 = _5083 - vec3(intBitsToFloat(uCellPages_1._member0[_8500]), intBitsToFloat(uCellPages_1._member0[_8500 + 1]), intBitsToFloat(uCellPages_1._member0[_8500 + 2]));
                                                                    if (dot(_8518, _8518) > (_8517 * _8517))
                                                                    {
                                                                        _8496 = ivec2(0);
                                                                    }
                                                                    else
                                                                    {
                                                                        _8496 = ivec2(uCellPages_1._member0[_8500 + 4], uCellPages_1._member0[_8500 + 5]);
                                                                    }
                                                                    _8114 = _8496;
                                                                }
                                                                int _8115 = 0;
                                                                float _8116 = _8113;
                                                                for (;;)
                                                                {
                                                                    bool _8185_ladder_break = false;
                                                                    {
                                                                        if (!(_8115 < _8114.y))
                                                                        {
                                                                            _8185_ladder_break = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            int _8196 = _8114.x + _8115;
                                                                            int _8199 = uCellPages_1._member0[_8196] * 10;
                                                                            if (!((uPages._member0[_8199 + 5].w > 0.5) == _8174))
                                                                            {
                                                                                int _8208 = _8199 + 9;
                                                                                vec3 _8212 = _5083 - uPages._member0[_8208].xyz;
                                                                                float _8214 = uPages._member0[_8208].w + _5273;
                                                                                if (!(dot(_8212, _8212) > (_8214 * _8214)))
                                                                                {
                                                                                    int _8534 = uCellPages_1._member0[_8196] * 10;
                                                                                    vec4 _8123 = uPages._member0[_8534];
                                                                                    vec4 _8124 = uPages._member0[_8534 + 1];
                                                                                    int _8540 = _8534 + 2;
                                                                                    int _8543 = _8534 + 3;
                                                                                    int _8546 = _8534 + 4;
                                                                                    int _8552 = _8534 + 6;
                                                                                    int _8555 = _8534 + 7;
                                                                                    int _8558 = _8534 + 8;
                                                                                    vec3 _8565 = _5083 - vec3(uPages._member0[_8552].w, uPages._member0[_8555].w, uPages._member0[_8558].w);
                                                                                    vec3 _8578 = vec3(dot(uPages._member0[_8552].xyz, _8565), dot(uPages._member0[_8555].xyz, _8565), dot(uPages._member0[_8558].xyz, _8565)) - uPages._member0[_8540].xyz;
                                                                                    vec2 _8582 = max(vec2(uPages._member0[_8540].w, uPages._member0[_8543].w), vec2(9.9999999747524270787835121154785e-07));
                                                                                    vec2 _8118 = _8582;
                                                                                    vec2 _8117 = vec2(dot(_8578, uPages._member0[_8543].xyz), dot(_8578, uPages._member0[_8546].xyz)) / _8582;
                                                                                    float _8119 = -dot(_8578, uPages._member0[_8534 + 5].xyz);
                                                                                    float _8120 = uPages._member0[_8546].w;
                                                                                    float _8223 = dot(uPages._member0[_8534 + 5].xyz, vec3(dot(uPages._member0[_8552].xyz, _5091), dot(uPages._member0[_8555].xyz, _5091), dot(uPages._member0[_8558].xyz, _5091)));
                                                                                    if (!(_8223 < 0.100000001490116119384765625))
                                                                                    {
                                                                                        float _8228 = Globals.uClipmapOrigin.data[0].w * 0.25;
                                                                                        vec2 _8231 = vec2(_8228) / _8118;
                                                                                        if (abs(_8117.x) > (1.0 + _8231.x))
                                                                                        {
                                                                                            _8125 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _8125 = abs(_8117.y) > (1.0 + _8231.y);
                                                                                        }
                                                                                        if (!(_8125))
                                                                                        {
                                                                                            if (_8119 < (Globals.uClipmapOrigin.data[0].w * (-0.25)))
                                                                                            {
                                                                                                _8126 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _8126 = _8119 > (_8120 + _8228);
                                                                                            }
                                                                                            if (!(_8126))
                                                                                            {
                                                                                                vec2 _8275 = (_8124.xy + (((clamp(_8117, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _8124.zw)) - vec2(0.5);
                                                                                                vec2 _8276 = floor(_8275);
                                                                                                vec2 _8277 = _8275 - _8276;
                                                                                                vec2 _8283 = _8123.zw / max(_8124.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                                                float _8287 = _8119 / max(_8120, 9.9999999747524270787835121154785e-07);
                                                                                                float _8291 = _5273 / max(0.5 * _8120, 9.9999999747524270787835121154785e-07);
                                                                                                vec4 _8127 = vec4(0.0);
                                                                                                int _8130 = 0;
                                                                                                for (;;)
                                                                                                {
                                                                                                    if (!(_8130 < 4))
                                                                                                    {
                                                                                                        break;
                                                                                                    }
                                                                                                    vec2 _8306 = vec2(float(_8130 & 1), float(_8130 >> 1));
                                                                                                    vec2 _8309 = (_8276 + _8306) + vec2(0.5);
                                                                                                    vec2 _8310 = _8309 / _8160;
                                                                                                    if (textureLod(_10364, _8310, 0.0).w >= 0.5)
                                                                                                    {
                                                                                                        _8131 = 1.0;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        _8131 = 0.0;
                                                                                                    }
                                                                                                    vec2 _8339 = mix(vec2(1.0) - _8277, _8277, _8306);
                                                                                                    _8127[_8130] = ((_8339.x * _8339.y) * _8131) * (1.0 - clamp((abs(_8287 - textureLod(_10366, _8310, 0.0).x) - _8291) / (0.25 * _8291), 0.0, 1.0));
                                                                                                    _8128[_8130] = textureLod(_10368, (floor(_8123.xy + ((_8309 - _8124.xy) * _8283)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                                                    _8130++;
                                                                                                    continue;
                                                                                                }
                                                                                                float _8386 = ((_8127.x + _8127.y) + _8127.z) + _8127.w;
                                                                                                float _8387 = (_8223 * _8223) * _8386;
                                                                                                if (!(_8387 <= 0.0))
                                                                                                {
                                                                                                    _5092 += (max(((((_8128[0] * _8127.x) + (_8128[1] * _8127.y)) + (_8128[2] * _8127.z)) + (_8128[3] * _8127.w)) / vec3(_8386), vec3(0.0)) * _8387);
                                                                                                    _8116 += _8387;
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                    if (_8185_ladder_break)
                                                                    {
                                                                        break;
                                                                    }
                                                                    _8115++;
                                                                    continue;
                                                                }
                                                                _8112++;
                                                                _8113 = _8116;
                                                                continue;
                                                            }
                                                            if (_8113 <= 0.0)
                                                            {
                                                                _5092 = vec3(0.0);
                                                                _8109 = false;
                                                            }
                                                            else
                                                            {
                                                                _5092 /= vec3(_8113);
                                                                _8109 = true;
                                                            }
                                                        }
                                                    }
                                                    _5080 = _8109;
                                                }
                                                else
                                                {
                                                    _5080 = false;
                                                }
                                                if (_5080)
                                                {
                                                    vec3 _5304 = _5092 * Globals.uBounceScale;
                                                    float _8974 = max(_5304.x, max(_5304.y, _5304.z));
                                                    if (_8974 > Globals.uMaxRayIntensity)
                                                    {
                                                        _8967 = _5304 * (Globals.uMaxRayIntensity / _8974);
                                                    }
                                                    else
                                                    {
                                                        _8967 = _5304;
                                                    }
                                                    _10124 = _8967;
                                                    _10125 = _5090;
                                                    _10128 = true;
                                                    _5078 = 2;
                                                    _5079 = _5304;
                                                    _5082 = _5090;
                                                }
                                                else
                                                {
                                                    {
                                                        _5088 = vec2(0.0);
                                                        float _5089 = 1000000000.0;
                                                        if (Globals.uLookupBuckets <= 0)
                                                        {
                                                            _8598 = false;
                                                        }
                                                        else
                                                        {
                                                            ivec3 _8639 = ivec3(floor((_5083 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                                            int _8851 = int((((uint(_8639.x) * 2376512323u) ^ (uint(_8639.y) * 3625334849u)) ^ (uint(_8639.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                                            uvec2 _8644 = uvec2(textureSize(_10362, 0));
                                                            vec2 _8651 = vec2(float(_8644.x), float(_8644.y));
                                                            bool _8601 = false;
                                                            bool _8602 = false;
                                                            int _8603 = 0;
                                                            for (;;)
                                                            {
                                                                if (_8603 <= uCells._member0[Globals.uLookupBuckets].y)
                                                                {
                                                                    _8604 = !_8601;
                                                                }
                                                                else
                                                                {
                                                                    _8604 = false;
                                                                }
                                                                if (!_8604)
                                                                {
                                                                    break;
                                                                }
                                                                bool _8671 = _8603 == 0;
                                                                if (_8671)
                                                                {
                                                                    _8605 = uCells._member0[_8851];
                                                                }
                                                                else
                                                                {
                                                                    int _8856 = uCells._member0[Globals.uLookupBuckets].x + ((_8603 - 1) * 6);
                                                                    float _8872 = intBitsToFloat(uCellPages_1._member0[_8856 + 3]);
                                                                    vec3 _8874 = _5083 - vec3(intBitsToFloat(uCellPages_1._member0[_8856]), intBitsToFloat(uCellPages_1._member0[_8856 + 1]), intBitsToFloat(uCellPages_1._member0[_8856 + 2]));
                                                                    if (dot(_8874, _8874) > (_8872 * _8872))
                                                                    {
                                                                        _8852 = ivec2(0);
                                                                    }
                                                                    else
                                                                    {
                                                                        _8852 = ivec2(uCellPages_1._member0[_8856 + 4], uCellPages_1._member0[_8856 + 5]);
                                                                    }
                                                                    _8605 = _8852;
                                                                }
                                                                bool _8606 = _8601;
                                                                bool _8607 = _8602;
                                                                int _8608 = 0;
                                                                for (;;)
                                                                {
                                                                    bool _8683_ladder_break = false;
                                                                    {
                                                                        if (_8608 < _8605.y)
                                                                        {
                                                                            _8609 = !_8606;
                                                                        }
                                                                        else
                                                                        {
                                                                            _8609 = false;
                                                                        }
                                                                        if (!_8609)
                                                                        {
                                                                            _8683_ladder_break = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            int _8700 = _8605.x + _8608;
                                                                            int _8703 = uCellPages_1._member0[_8700] * 10;
                                                                            if (!((uPages._member0[_8703 + 5].w > 0.5) == _8671))
                                                                            {
                                                                                int _8712 = _8703 + 9;
                                                                                vec3 _8716 = _5083 - uPages._member0[_8712].xyz;
                                                                                if (!(dot(_8716, _8716) > (uPages._member0[_8712].w * uPages._member0[_8712].w)))
                                                                                {
                                                                                    vec3 _8723 = -_5346;
                                                                                    int _8890 = uCellPages_1._member0[_8700] * 10;
                                                                                    vec4 _8616 = uPages._member0[_8890];
                                                                                    vec4 _8617 = uPages._member0[_8890 + 1];
                                                                                    int _8896 = _8890 + 2;
                                                                                    int _8899 = _8890 + 3;
                                                                                    int _8902 = _8890 + 4;
                                                                                    int _8908 = _8890 + 6;
                                                                                    int _8911 = _8890 + 7;
                                                                                    int _8914 = _8890 + 8;
                                                                                    vec3 _8921 = _5083 - vec3(uPages._member0[_8908].w, uPages._member0[_8911].w, uPages._member0[_8914].w);
                                                                                    vec3 _8615 = vec3(dot(uPages._member0[_8908].xyz, _8723), dot(uPages._member0[_8911].xyz, _8723), dot(uPages._member0[_8914].xyz, _8723));
                                                                                    vec3 _8934 = vec3(dot(uPages._member0[_8908].xyz, _8921), dot(uPages._member0[_8911].xyz, _8921), dot(uPages._member0[_8914].xyz, _8921)) - uPages._member0[_8896].xyz;
                                                                                    vec2 _8944 = vec2(dot(_8934, uPages._member0[_8899].xyz), dot(_8934, uPages._member0[_8902].xyz)) / max(vec2(uPages._member0[_8896].w, uPages._member0[_8899].w), vec2(9.9999999747524270787835121154785e-07));
                                                                                    vec2 _8610 = _8944;
                                                                                    float _8612 = -dot(_8934, uPages._member0[_8890 + 5].xyz);
                                                                                    float _8613 = uPages._member0[_8902].w;
                                                                                    vec3 _8614 = uPages._member0[_8890 + 5].xyz;
                                                                                    if (abs(_8944.x) > 1.0)
                                                                                    {
                                                                                        _8618 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _8618 = abs(_8610.y) > 1.0;
                                                                                    }
                                                                                    if (!(_8618))
                                                                                    {
                                                                                        if (dot(_5346, _5346) > 0.5)
                                                                                        {
                                                                                            _8619 = dot(_8614, _8615) < (-0.0500000007450580596923828125);
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _8619 = false;
                                                                                        }
                                                                                        if (!(_8619))
                                                                                        {
                                                                                            if (_8612 < (-0.25))
                                                                                            {
                                                                                                _8620 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _8620 = _8612 > (_8613 + 0.25);
                                                                                            }
                                                                                            if (!(_8620))
                                                                                            {
                                                                                                vec2 _8767 = (_8610 * 0.5) + vec2(0.5);
                                                                                                vec2 _8774 = (_8617.xy + (_8767 * _8617.zw)) / _8651;
                                                                                                if (!(textureLod(_10364, _8774, 0.0).w < 0.5))
                                                                                                {
                                                                                                    float _8794 = abs((textureLod(_10366, _8774, 0.0).x * _8613) - _8612);
                                                                                                    if (_8794 < _5089)
                                                                                                    {
                                                                                                        _5089 = _8794;
                                                                                                        _5088 = (_8616.xy + (_8767 * _8616.zw)) / Globals.uAtlasSize.xy;
                                                                                                        _8621 = _8794 < 0.0199999995529651641845703125;
                                                                                                        _8622 = true;
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        _8621 = _8606;
                                                                                                        _8622 = _8607;
                                                                                                    }
                                                                                                    _8606 = _8621;
                                                                                                    _8607 = _8622;
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                    if (_8683_ladder_break)
                                                                    {
                                                                        break;
                                                                    }
                                                                    _8608++;
                                                                    continue;
                                                                }
                                                                _8601 = _8606;
                                                                _8602 = _8607;
                                                                _8603++;
                                                                continue;
                                                            }
                                                            _8598 = _8602;
                                                        }
                                                    }
                                                    if (_8598)
                                                    {
                                                        vec3 _5295 = textureLod(_10368, _5088, 0.0).xyz * Globals.uBounceScale;
                                                        float _8956 = max(_5295.x, max(_5295.y, _5295.z));
                                                        if (_8956 > Globals.uMaxRayIntensity)
                                                        {
                                                            _8949 = _5295 * (Globals.uMaxRayIntensity / _8956);
                                                        }
                                                        else
                                                        {
                                                            _8949 = _5295;
                                                        }
                                                        _10124 = _8949;
                                                        _10125 = _5090;
                                                        _10128 = true;
                                                        _5078 = 2;
                                                        _5079 = _5295;
                                                        _5082 = _5090;
                                                    }
                                                    else
                                                    {
                                                        _10127 += _5090;
                                                        _10130 = true;
                                                        _5082 = 0.0;
                                                    }
                                                }
                                            }
                                        }
                                        else
                                        {
                                            if (_5346.z >= 0.0)
                                            {
                                                {
                                                    if (Globals.uSkyShValid == 0)
                                                    {
                                                        _7011 = Globals.uSkyColour;
                                                    }
                                                    else
                                                    {
                                                        vec4 _7022 = vec4(_5346, 1.0);
                                                        vec4 _7025 = _7022.xyzz * _7022.yzzx;
                                                        float _7051 = _5346.x;
                                                        float _7053 = _5346.y;
                                                        _7011 = max(vec3(0.0), (vec3(dot(Globals.uSkySh.data[0], _7022), dot(Globals.uSkySh.data[1], _7022), dot(Globals.uSkySh.data[2], _7022)) + vec3(dot(Globals.uSkySh.data[3], _7025), dot(Globals.uSkySh.data[4], _7025), dot(Globals.uSkySh.data[5], _7025))) + (Globals.uSkySh.data[6].xyz * ((_7051 * _7051) - (_7053 * _7053))));
                                                    }
                                                }
                                                _5079 = _7011;
                                            }
                                            else
                                            {
                                                {
                                                    if (Globals.uSkyShValid == 0)
                                                    {
                                                        _6959 = Globals.uSkyColour;
                                                    }
                                                    else
                                                    {
                                                        vec4 _6970 = vec4(vec3(0.0, 0.0, 1.0), 1.0);
                                                        vec4 _6973 = _6970.xyzz * _6970.yzzx;
                                                        _6959 = max(vec3(0.0), vec3(dot(Globals.uSkySh.data[0], _6970), dot(Globals.uSkySh.data[1], _6970), dot(Globals.uSkySh.data[2], _6970)) + vec3(dot(Globals.uSkySh.data[3], _6973), dot(Globals.uSkySh.data[4], _6973), dot(Globals.uSkySh.data[5], _6973)));
                                                    }
                                                }
                                                _5079 = (_6959 + Globals.uGroundSun) * 0.25;
                                            }
                                            float _7069 = max(_5079.x, max(_5079.y, _5079.z));
                                            if (_7069 > Globals.uMaxRayIntensity)
                                            {
                                                _7062 = _5079 * (Globals.uMaxRayIntensity / _7069);
                                            }
                                            else
                                            {
                                                _7062 = _5079;
                                            }
                                            _10126 = _7062;
                                            _10129 = true;
                                            _5078 = 3;
                                            _5082 = 1.0;
                                        }
                                    }
                                }
                                else
                                {
                                    _5082 = 1.0;
                                }
                                if (Globals.uDebugSource != 0)
                                {
                                    _5080 = _5078 != Globals.uDebugSource;
                                }
                                else
                                {
                                    _5080 = false;
                                }
                                if (_5080)
                                {
                                    _5079 = vec3(0.0);
                                }
                                float _8992 = max(_5079.x, max(_5079.y, _5079.z));
                                if (_8992 > Globals.uMaxRayIntensity)
                                {
                                    _8985 = _5079 * (Globals.uMaxRayIntensity / _8992);
                                }
                                else
                                {
                                    _8985 = _5079;
                                }
                                vec3 _10281 = _8985;
                                float _10282 = _5082;
                                vec3 _10283 = _10124;
                                float _10284 = _10125;
                                vec3 _10285 = _10126;
                                float _10286 = _10127;
                                bool _10288 = _10129;
                                bool _10289 = _10130;
                                if (_10128)
                                {
                                    _10255 += (_10283 * _10284);
                                    _10256 += _10284;
                                }
                                if (_10289)
                                {
                                    _10259 += _10286;
                                }
                                if (_10288)
                                {
                                    _10257 += _10285;
                                    _10258 += 1.0;
                                }
                                _10253 += (_10281 * _10282);
                                _10254 += _10282;
                                _4966++;
                                continue;
                            }
                            bool _9051;
                            if (_10259 > 0.0)
                            {
                                if (Globals.uDebugSource == 0)
                                {
                                    _9051 = true;
                                }
                                else
                                {
                                    _9051 = Globals.uDebugSource == 2;
                                }
                            }
                            else
                            {
                                _9051 = false;
                            }
                            vec3 _9052;
                            float _9053;
                            if (_9051)
                            {
                                if (_10256 > 0.0)
                                {
                                    _9052 = _10255 / vec3(_10256);
                                }
                                else
                                {
                                    if (_10258 > 0.0)
                                    {
                                        _9052 = _10257 / vec3(_10258);
                                    }
                                    else
                                    {
                                        vec3 _9112;
                                        {
                                            if (Globals.uSkyShValid == 0)
                                            {
                                                _9112 = Globals.uSkyColour;
                                            }
                                            else
                                            {
                                                vec4 _9123 = vec4(vec3(0.0, 0.0, 1.0), 1.0);
                                                vec4 _9126 = _9123.xyzz * _9123.yzzx;
                                                _9112 = max(vec3(0.0), vec3(dot(Globals.uSkySh.data[0], _9123), dot(Globals.uSkySh.data[1], _9123), dot(Globals.uSkySh.data[2], _9123)) + vec3(dot(Globals.uSkySh.data[3], _9126), dot(Globals.uSkySh.data[4], _9126), dot(Globals.uSkySh.data[5], _9126)));
                                            }
                                        }
                                        _9052 = _9112;
                                    }
                                    _9052 *= 0.25;
                                }
                                _9053 = _10254 + _10259;
                                _9052 = _10253 + (_9052 * _10259);
                            }
                            else
                            {
                                _9053 = _10254;
                                _9052 = _10253;
                            }
                            _4963 = max(_9052 * (3.1415927410125732421875 / max(_9053, 4.0)), vec3(0.0));
                        }
                    }
                    if (Globals.uDebugSource == 4)
                    {
                        vec3 _3899 = -worldNormal;
                        vec2 litFound;
                        bool _9168;
                        {
                            litFound = vec2(0.0);
                            float agreement = 1000000000.0;
                            if (Globals.uLookupBuckets <= 0)
                            {
                                _9168 = false;
                            }
                            else
                            {
                                ivec3 _9209 = ivec3(floor((world - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                int _9421 = int((((uint(_9209.x) * 2376512323u) ^ (uint(_9209.y) * 3625334849u)) ^ (uint(_9209.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                uvec2 _9214 = uvec2(textureSize(_10362, 0));
                                vec2 _9221 = vec2(float(_9214.x), float(_9214.y));
                                bool _9171 = false;
                                bool _9172 = false;
                                int _9173 = 0;
                                bool _9174;
                                ivec2 _9175;
                                bool _9179;
                                bool _9188;
                                bool _9189;
                                bool _9190;
                                bool _9191;
                                bool _9192;
                                ivec2 _9422;
                                for (;;)
                                {
                                    if (_9173 <= uCells._member0[Globals.uLookupBuckets].y)
                                    {
                                        _9174 = !_9171;
                                    }
                                    else
                                    {
                                        _9174 = false;
                                    }
                                    if (!_9174)
                                    {
                                        break;
                                    }
                                    bool _9241 = _9173 == 0;
                                    if (_9241)
                                    {
                                        _9175 = uCells._member0[_9421];
                                    }
                                    else
                                    {
                                        int _9426 = uCells._member0[Globals.uLookupBuckets].x + ((_9173 - 1) * 6);
                                        float _9442 = intBitsToFloat(uCellPages_1._member0[_9426 + 3]);
                                        vec3 _9444 = world - vec3(intBitsToFloat(uCellPages_1._member0[_9426]), intBitsToFloat(uCellPages_1._member0[_9426 + 1]), intBitsToFloat(uCellPages_1._member0[_9426 + 2]));
                                        if (dot(_9444, _9444) > (_9442 * _9442))
                                        {
                                            _9422 = ivec2(0);
                                        }
                                        else
                                        {
                                            _9422 = ivec2(uCellPages_1._member0[_9426 + 4], uCellPages_1._member0[_9426 + 5]);
                                        }
                                        _9175 = _9422;
                                    }
                                    bool _9176 = _9171;
                                    bool _9177 = _9172;
                                    int _9178 = 0;
                                    for (;;)
                                    {
                                        bool _9253_ladder_break = false;
                                        {
                                            if (_9178 < _9175.y)
                                            {
                                                _9179 = !_9176;
                                            }
                                            else
                                            {
                                                _9179 = false;
                                            }
                                            if (!_9179)
                                            {
                                                _9253_ladder_break = true;
                                            }
                                            else
                                            {
                                                int _9270 = _9175.x + _9178;
                                                int _9273 = uCellPages_1._member0[_9270] * 10;
                                                if (!((uPages._member0[_9273 + 5].w > 0.5) == _9241))
                                                {
                                                    int _9282 = _9273 + 9;
                                                    vec3 _9286 = world - uPages._member0[_9282].xyz;
                                                    if (!(dot(_9286, _9286) > (uPages._member0[_9282].w * uPages._member0[_9282].w)))
                                                    {
                                                        int _9460 = uCellPages_1._member0[_9270] * 10;
                                                        vec4 _9186 = uPages._member0[_9460];
                                                        vec4 _9187 = uPages._member0[_9460 + 1];
                                                        int _9466 = _9460 + 2;
                                                        int _9469 = _9460 + 3;
                                                        int _9472 = _9460 + 4;
                                                        int _9478 = _9460 + 6;
                                                        int _9481 = _9460 + 7;
                                                        int _9484 = _9460 + 8;
                                                        vec3 _9491 = world - vec3(uPages._member0[_9478].w, uPages._member0[_9481].w, uPages._member0[_9484].w);
                                                        vec3 _9185 = vec3(dot(uPages._member0[_9478].xyz, worldNormal), dot(uPages._member0[_9481].xyz, worldNormal), dot(uPages._member0[_9484].xyz, worldNormal));
                                                        vec3 _9504 = vec3(dot(uPages._member0[_9478].xyz, _9491), dot(uPages._member0[_9481].xyz, _9491), dot(uPages._member0[_9484].xyz, _9491)) - uPages._member0[_9466].xyz;
                                                        vec2 _9514 = vec2(dot(_9504, uPages._member0[_9469].xyz), dot(_9504, uPages._member0[_9472].xyz)) / max(vec2(uPages._member0[_9466].w, uPages._member0[_9469].w), vec2(9.9999999747524270787835121154785e-07));
                                                        vec2 _9180 = _9514;
                                                        float _9182 = -dot(_9504, uPages._member0[_9460 + 5].xyz);
                                                        float _9183 = uPages._member0[_9472].w;
                                                        vec3 _9184 = uPages._member0[_9460 + 5].xyz;
                                                        if (abs(_9514.x) > 1.0)
                                                        {
                                                            _9188 = true;
                                                        }
                                                        else
                                                        {
                                                            _9188 = abs(_9180.y) > 1.0;
                                                        }
                                                        if (!(_9188))
                                                        {
                                                            if (dot(_3899, _3899) > 0.5)
                                                            {
                                                                _9189 = dot(_9184, _9185) < (-0.0500000007450580596923828125);
                                                            }
                                                            else
                                                            {
                                                                _9189 = false;
                                                            }
                                                            if (!(_9189))
                                                            {
                                                                if (_9182 < (-0.25))
                                                                {
                                                                    _9190 = true;
                                                                }
                                                                else
                                                                {
                                                                    _9190 = _9182 > (_9183 + 0.25);
                                                                }
                                                                if (!(_9190))
                                                                {
                                                                    vec2 _9337 = (_9180 * 0.5) + vec2(0.5);
                                                                    vec2 _9344 = (_9187.xy + (_9337 * _9187.zw)) / _9221;
                                                                    if (!(textureLod(_10364, _9344, 0.0).w < 0.5))
                                                                    {
                                                                        float _9364 = abs((textureLod(_10366, _9344, 0.0).x * _9183) - _9182);
                                                                        if (_9364 < agreement)
                                                                        {
                                                                            agreement = _9364;
                                                                            litFound = (_9186.xy + (_9337 * _9186.zw)) / Globals.uAtlasSize.xy;
                                                                            _9191 = _9364 < 0.0199999995529651641845703125;
                                                                            _9192 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _9191 = _9176;
                                                                            _9192 = _9177;
                                                                        }
                                                                        _9176 = _9191;
                                                                        _9177 = _9192;
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        if (_9253_ladder_break)
                                        {
                                            break;
                                        }
                                        _9178++;
                                        continue;
                                    }
                                    _9171 = _9176;
                                    _9172 = _9177;
                                    _9173++;
                                    continue;
                                }
                                _9168 = _9172;
                            }
                        }
                        if (_9168)
                        {
                            nMin = textureLod(_10368, litFound, 0.0).xyz;
                        }
                        else
                        {
                            nMin = vec3(0.0);
                        }
                    }
                    else
                    {
                        nMin = _4963;
                    }
                }
                else
                {
                    nMin = vec3(0.0);
                }
                if (_4552)
                {
                    nCount = 1.0;
                }
                else
                {
                    nCount = 0.0;
                }
                imageStore(uIndirect, ivec2(gl_GlobalInvocationID.xy), vec4(nMin, nCount));
                vec4 _24;
                if (_4552)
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
                if (!_4552)
                {
                    imageStore(uIndirect, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
                    imageStore(uPosition, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
                }
                else
                {
                    vec3 current = texelFetch(_10374, ivec3(_173, 0).xy, 0).xyz;
                    float _3970 = max(0.3499999940395355224609375, 0.0599999986588954925537109375 * length(viewPosition));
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
                    bool _9520;
                    vec3 _9642;
                    bool _9643;
                    vec3 _9686;
                    vec3 _9687;
                    vec3 _9688;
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
                                            vec4 sampled = texelFetch(_10374, ivec3(n, 0).xy, 0);
                                            if (sampled.w > 0.5)
                                            {
                                                {
                                                    nWorld = vec3(0.0);
                                                    nNormal = vec3(0.0, 0.0, 1.0);
                                                    vec2 _9549 = (vec2(min(((n * ivec2(Globals.uProbeStep)) + max(ivec2(0), (ivec2(Globals.uProbeStep / 2, Globals.uProbeStep / 2) - ivec2(Globals.uFrameIndex & 1, (Globals.uFrameIndex >> 1) & 1)))), (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) - ivec2(1)))) + vec2(0.5)) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                                                    vec4 _9605 = textureLod(_10347, _9549, 0.0);
                                                    float _9606 = _9605.x;
                                                    if (_9606 <= 0.0)
                                                    {
                                                        _9520 = false;
                                                    }
                                                    else
                                                    {
                                                        float _9625 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * _9606)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                        vec2 _9628 = (_9549 * 2.0) - vec2(1.0);
                                                        vec3 _9640 = vec3((_9628.x * _9625) / Globals.uUnproject.x, ((-1.0) * (_9628.y * _9625)) / Globals.uUnproject.y, _9625);
                                                        vec3 _9572 = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _9640.x)) + (Globals.uViewToWorld1 * _9640.y)) + (Globals.uViewToWorld2 * _9640.z);
                                                        nWorld = _9572;
                                                        vec3 _9582 = normalize((textureLod(_10349, _9549, 0.0).xyz * 2.0) - vec3(1.0));
                                                        nNormal = _9582;
                                                        {
                                                            vec3 _9648 = -normalize(_9572 - Globals.uCameraToCache);
                                                            float _9649 = dot(_9582, _9648);
                                                            if (_9649 >= 0.0)
                                                            {
                                                                _9642 = _9582;
                                                            }
                                                            else
                                                            {
                                                                {
                                                                    vec2 _9700 = vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                                                                    vec2 _9702 = vec2(_9700.x, 0.0);
                                                                    vec2 _9703 = _9549 + _9702;
                                                                    float _9785 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _9703, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                                    vec2 _9788 = (_9703 * 2.0) - vec2(1.0);
                                                                    vec3 _9800 = vec3((_9788.x * _9785) / Globals.uUnproject.x, ((-1.0) * (_9788.y * _9785)) / Globals.uUnproject.y, _9785);
                                                                    vec2 _9707 = _9549 - _9702;
                                                                    float _9822 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _9707, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                                    vec2 _9825 = (_9707 * 2.0) - vec2(1.0);
                                                                    vec3 _9837 = vec3((_9825.x * _9822) / Globals.uUnproject.x, ((-1.0) * (_9825.y * _9822)) / Globals.uUnproject.y, _9822);
                                                                    vec2 _9712 = vec2(0.0, _9700.y);
                                                                    vec2 _9713 = _9549 + _9712;
                                                                    float _9859 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _9713, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                                    vec2 _9862 = (_9713 * 2.0) - vec2(1.0);
                                                                    vec3 _9874 = vec3((_9862.x * _9859) / Globals.uUnproject.x, ((-1.0) * (_9862.y * _9859)) / Globals.uUnproject.y, _9859);
                                                                    vec2 _9717 = _9549 - _9712;
                                                                    float _9896 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_10347, _9717, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                                    vec2 _9899 = (_9717 * 2.0) - vec2(1.0);
                                                                    vec3 _9911 = vec3((_9899.x * _9896) / Globals.uUnproject.x, ((-1.0) * (_9899.y * _9896)) / Globals.uUnproject.y, _9896);
                                                                    if (abs(_9800.z - _9640.z) < abs(_9640.z - _9837.z))
                                                                    {
                                                                        _9687 = _9800 - _9640;
                                                                    }
                                                                    else
                                                                    {
                                                                        _9687 = _9640 - _9837;
                                                                    }
                                                                    if (abs(_9874.z - _9640.z) < abs(_9640.z - _9911.z))
                                                                    {
                                                                        _9688 = _9874 - _9640;
                                                                    }
                                                                    else
                                                                    {
                                                                        _9688 = _9640 - _9911;
                                                                    }
                                                                    vec3 _9746 = _9687;
                                                                    vec3 _9748 = cross(_9746, _9688);
                                                                    float _9749 = dot(_9748, _9748);
                                                                    if (_9749 <= 9.9999996826552253889678874634872e-21)
                                                                    {
                                                                        _9686 = vec3(0.0);
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _9754 = _9748 * inversesqrt(_9749);
                                                                        if (dot(_9754, _9640) > 0.0)
                                                                        {
                                                                            _9687 = -_9754;
                                                                        }
                                                                        else
                                                                        {
                                                                            _9687 = _9754;
                                                                        }
                                                                        _9686 = _9687;
                                                                    }
                                                                }
                                                                vec3 _9667 = ((Globals.uViewToWorld0 * _9686.x) + (Globals.uViewToWorld1 * _9686.y)) + (Globals.uViewToWorld2 * _9686.z);
                                                                if (dot(_9667, _9667) < 0.5)
                                                                {
                                                                    _9643 = true;
                                                                }
                                                                else
                                                                {
                                                                    _9643 = dot(_9582, _9667) <= 0.0;
                                                                }
                                                                if (_9643)
                                                                {
                                                                    _9642 = -_9582;
                                                                }
                                                                else
                                                                {
                                                                    _9642 = normalize(_9582 - (_9648 * (2.0 * _9649)));
                                                                }
                                                            }
                                                        }
                                                        nNormal = _9642;
                                                        _9520 = true;
                                                    }
                                                }
                                                _31 = _9520;
                                            }
                                            else
                                            {
                                                _31 = false;
                                            }
                                            if (_31)
                                            {
                                                _43 = distance(nWorld, world) < _3970;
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
                                                vec3 _4066 = sampled.xyz;
                                                nMin_1 = min(historySum, _4066);
                                                nMax_1 = max(accumulated, _4066);
                                                nSum_2 = nSum_1 + _4066;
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
                    float _4120 = nCount;
                    vec3 est = nSum / vec3(_4120);
                    float frames;
                    if (Globals.uHasHistory != 0)
                    {
                        vec3 prevView = ((Globals.uPrevWorldToView0 * (world.x - Globals.uPrevCameraToCache.x)) + (Globals.uPrevWorldToView1 * (world.y - Globals.uPrevCameraToCache.y))) + (Globals.uPrevWorldToView2 * (world.z - Globals.uPrevCameraToCache.z));
                        float _4154 = prevView.z;
                        if (_4154 > 0.0)
                        {
                            vec2 prevUv_1 = (vec2((prevView.x * Globals.uPrevUnproject.x) / _4154, ((-1.0) * (prevView.y * Globals.uPrevUnproject.y)) / _4154) * 0.5) + vec2(0.5);
                            vec2 prevUv;
                            if (Globals.uHasVelocity != 0)
                            {
                                vec2 screen = vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                                vec2 probeUv = (vec2(min(((_173 * ivec2(Globals.uProbeStep)) + max(ivec2(0), (ivec2(Globals.uProbeStep / 2, Globals.uProbeStep / 2) - ivec2(Globals.uFrameIndex & 1, (Globals.uFrameIndex >> 1) & 1)))), (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) - ivec2(1)))) + vec2(0.5)) / screen;
                                vec2 motion = textureLod(_10376, probeUv, 0.0).xy;
                                vec2 apart = (motion - (probeUv - prevUv_1)) * screen;
                                bool _4213 = dot(apart, apart) > 2.25;
                                if (_4213)
                                {
                                    prevUv = probeUv - motion;
                                }
                                else
                                {
                                    prevUv = prevUv_1;
                                }
                                ownMotion = _4213;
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
                                int _4243 = Globals.uFrameIndex - 1;
                                vec2 tc = (((prevUv * vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight))) - vec2(max(ivec2(0), (ivec2(Globals.uProbeStep / 2, Globals.uProbeStep / 2) - ivec2(_4243 & 1, (_4243 >> 1) & 1))))) - vec2(0.5)) / vec2(float(Globals.uProbeStep));
                                vec2 _4261 = floor(tc);
                                vec2 _4262 = tc - _4261;
                                float _4275 = ((2.0 * viewPosition.z) * float(Globals.uProbeStep)) / (Globals.uUnproject.y * float(Globals.uScreenHeight));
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
                                            int _4286 = t & 1;
                                            int _4288 = t >> 1;
                                            ivec2 tap = ivec2(_4261) + ivec2(_4286, _4288);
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
                                                ivec2 _4305 = ivec3(tap, 0).xy;
                                                vec4 sampled_1 = texelFetch(_10352, _4305, 0);
                                                if (!(sampled_1.w <= 0.0))
                                                {
                                                    if (!ownMotion)
                                                    {
                                                        _31 = abs(dot((sampled_1.xyz + Globals.uPrevCameraToCache) - world, worldNormal)) > max(0.0500000007450580596923828125, 0.5 * _4275);
                                                    }
                                                    else
                                                    {
                                                        _31 = false;
                                                    }
                                                    if (!(_31))
                                                    {
                                                        if (_4286 == 0)
                                                        {
                                                            nCount = 1.0 - _4262.x;
                                                        }
                                                        else
                                                        {
                                                            nCount = _4262.x;
                                                        }
                                                        if (_4288 == 0)
                                                        {
                                                            frames = 1.0 - _4262.y;
                                                        }
                                                        else
                                                        {
                                                            frames = _4262.y;
                                                        }
                                                        float w = nCount * frames;
                                                        vec4 sampled_2 = texelFetch(_10379, _4305, 0);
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
                                    vec3 _4400 = ((((nMax - nMin) * 0.5) + (windowCentre * 0.25)) + vec3(0.001000000047497451305389404296875)) * 2.0;
                                    float _4420 = min((frameSum / weightSum) + 1.0, mix(float(Globals.uMaxAccumulated), min(2.0, float(Globals.uMaxAccumulated)), smoothstep(0.25, 1.5, length(tc - vec2(_173)))));
                                    accumulated = mix(clamp(historySum / vec3(weightSum), windowCentre - _4400, windowCentre + _4400), est, vec3(1.0 / (1.0 + _4420)));
                                    frames = _4420;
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

