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

float _8206;

layout(binding = 0, std140) uniform SLANG_ParameterGroup_Globals_std140
{
    _Array_std140_vector_float_4_4 uClipmapOrigin;
    _Array_std140_vector_float_4_7 uSkySh;
    vec4 uUnproject;
    vec3 uViewToWorld0;
    vec3 uViewToWorld1;
    vec3 uViewToWorld2;
    vec3 uCameraToCache;
    vec3 uTraceOrigin;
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
    int uFrame;
    vec3 uColourWorldToView0;
    vec3 uColourWorldToView1;
    vec3 uColourWorldToView2;
    vec3 uColourCameraToCache;
    vec4 uTerrainMap0;
    vec4 uTerrainMap1;
    vec4 uShelterMap0;
    vec4 uShelterMap1;
    vec4 uShelterMap2;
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
layout(binding = 5) uniform sampler2D _8211;
layout(binding = 6) uniform sampler2D _8213;
layout(binding = 7) uniform sampler2D _8215;
layout(binding = 3) uniform sampler3D _8217;
layout(binding = 8) uniform sampler2D _8220;
layout(binding = 0) uniform sampler2D _8223;
layout(binding = 1) uniform sampler2D _8225;
layout(binding = 2) uniform sampler2D _8227;
layout(binding = 4) uniform sampler2D _8229;
layout(binding = 9) uniform sampler2D _8232;

void main()
{
    bool _6643 = false;
    bool _6545 = false;
    bool _6447 = false;
    bool _6349 = false;
    bool _6251 = false;
    bool _6153 = false;
    bool _6055 = false;
    bool _4789 = false;
    bool _4679 = false;
    bool _4598 = false;
    {
        ivec2 _24 = ivec2(gl_GlobalInvocationID.xy);
        ivec2 grid = (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) + ivec2(Globals.uProbeStep - 1)) / ivec2(Globals.uProbeStep);
        bool _7;
        if (_24.x >= grid.x)
        {
            _7 = true;
        }
        else
        {
            _7 = _24.y >= grid.y;
        }
        if (!(_7))
        {
            vec2 uv = (vec2(min(((_24 * ivec2(Globals.uProbeStep)) + ivec2(Globals.uProbeStep / 2)), (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) - ivec2(1)))) + vec2(0.5)) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
            vec4 _3548 = textureLod(_8211, uv, 0.0);
            float _3549 = _3548.x;
            if (_3549 <= 0.0)
            {
                imageStore(uIndirect, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
            }
            else
            {
                float _3568 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * _3549)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                vec2 _3571 = (uv * 2.0) - vec2(1.0);
                vec3 _3583 = vec3((_3571.x * _3568) / Globals.uUnproject.x, ((-1.0) * (_3571.y * _3568)) / Globals.uUnproject.y, _3568);
                vec3 world = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _3583.x)) + (Globals.uViewToWorld1 * _3583.y)) + (Globals.uViewToWorld2 * _3583.z);
                vec3 _209 = normalize((textureLod(_8213, uv, 0.0).xyz * 2.0) - vec3(1.0));
                vec3 _3585;
                {
                    vec3 _3591 = -normalize(world - Globals.uCameraToCache);
                    float _3592 = dot(_209, _3591);
                    if (_3592 >= 0.0)
                    {
                        _3585 = _209;
                    }
                    else
                    {
                        vec3 _3629;
                        {
                            vec2 _3643 = vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                            vec2 _3645 = vec2(_3643.x, 0.0);
                            vec2 _3646 = uv + _3645;
                            float _3728 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_8211, _3646, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                            vec2 _3731 = (_3646 * 2.0) - vec2(1.0);
                            vec3 _3743 = vec3((_3731.x * _3728) / Globals.uUnproject.x, ((-1.0) * (_3731.y * _3728)) / Globals.uUnproject.y, _3728);
                            vec2 _3650 = uv - _3645;
                            float _3765 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_8211, _3650, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                            vec2 _3768 = (_3650 * 2.0) - vec2(1.0);
                            vec3 _3780 = vec3((_3768.x * _3765) / Globals.uUnproject.x, ((-1.0) * (_3768.y * _3765)) / Globals.uUnproject.y, _3765);
                            vec2 _3655 = vec2(0.0, _3643.y);
                            vec2 _3656 = uv + _3655;
                            float _3802 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_8211, _3656, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                            vec2 _3805 = (_3656 * 2.0) - vec2(1.0);
                            vec3 _3817 = vec3((_3805.x * _3802) / Globals.uUnproject.x, ((-1.0) * (_3805.y * _3802)) / Globals.uUnproject.y, _3802);
                            vec2 _3660 = uv - _3655;
                            float _3839 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_8211, _3660, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                            vec2 _3842 = (_3660 * 2.0) - vec2(1.0);
                            vec3 _3854 = vec3((_3842.x * _3839) / Globals.uUnproject.x, ((-1.0) * (_3842.y * _3839)) / Globals.uUnproject.y, _3839);
                            float _3665 = _3583.z;
                            vec3 _3630;
                            if (abs(_3743.z - _3665) < abs(_3665 - _3780.z))
                            {
                                _3630 = _3743 - _3583;
                            }
                            else
                            {
                                _3630 = _3583 - _3780;
                            }
                            vec3 _3631;
                            if (abs(_3817.z - _3665) < abs(_3665 - _3854.z))
                            {
                                _3631 = _3817 - _3583;
                            }
                            else
                            {
                                _3631 = _3583 - _3854;
                            }
                            vec3 _3689 = _3630;
                            vec3 _3691 = cross(_3689, _3631);
                            float _3692 = dot(_3691, _3691);
                            if (_3692 <= 9.9999996826552253889678874634872e-21)
                            {
                                _3629 = vec3(0.0);
                            }
                            else
                            {
                                vec3 _3697 = _3691 * inversesqrt(_3692);
                                if (dot(_3697, _3583) > 0.0)
                                {
                                    _3630 = -_3697;
                                }
                                else
                                {
                                    _3630 = _3697;
                                }
                                _3629 = _3630;
                            }
                        }
                        vec3 _3610 = ((Globals.uViewToWorld0 * _3629.x) + (Globals.uViewToWorld1 * _3629.y)) + (Globals.uViewToWorld2 * _3629.z);
                        bool _3586;
                        if (dot(_3610, _3610) < 0.5)
                        {
                            _3586 = true;
                        }
                        else
                        {
                            _3586 = dot(_209, _3610) <= 0.0;
                        }
                        if (_3586)
                        {
                            _3585 = -_209;
                        }
                        else
                        {
                            _3585 = normalize(_209 - (_3591 * (2.0 * _3592)));
                        }
                    }
                }
                vec3 _3856;
                {
                    vec3 _8078;
                    vec3 _8079;
                    vec3 _8080;
                    {
                        vec3 _8093 = _3585;
                        if (_3585.z < (-0.99999988079071044921875))
                        {
                            _8078 = vec3(0.0, -1.0, 0.0);
                            _8079 = vec3(-1.0, 0.0, 0.0);
                            _8080 = _8093;
                        }
                        else
                        {
                            float _3926 = 1.0 / (1.0 + _3585.z);
                            float _3928 = -_3585.x;
                            float _3931 = (_3928 * _3585.y) * _3926;
                            _8078 = vec3(1.0 - ((_3585.x * _3585.x) * _3926), _3931, _3928);
                            _8079 = vec3(_3931, 1.0 - ((_3585.y * _3585.y) * _3926), -_3585.y);
                            _8080 = _8093;
                        }
                    }
                    vec3 _8179 = _8078;
                    vec3 _8180 = _8079;
                    vec3 _8181 = _8080;
                    vec3 _8113 = vec3(dot(Globals.uViewToWorld0, _3585), dot(Globals.uViewToWorld1, _3585), dot(Globals.uViewToWorld2, _3585));
                    vec3 _8114 = world;
                    bool _3893;
                    if (Globals.uShadowLevels > 0)
                    {
                        _3893 = Globals.uLookupBuckets > 0;
                    }
                    else
                    {
                        _3893 = false;
                    }
                    if (!_3893)
                    {
                        _3856 = vec3(0.0);
                    }
                    else
                    {
                        vec3 _8119 = vec3(0.0);
                        float _8120 = 0.0;
                        vec3 _8121 = vec3(0.0);
                        float _8122 = 0.0;
                        vec3 _8123 = vec3(0.0);
                        float _8124 = 0.0;
                        float _8125 = 0.0;
                        int _3859 = 0;
                        int _3971;
                        vec3 _3972;
                        bool _3973;
                        vec3 _3974;
                        float _3975;
                        vec3 _3976;
                        float _3977;
                        bool _3978;
                        vec3 _3979;
                        vec2 _3981;
                        float _3983;
                        vec3 _3984;
                        vec3 _3985;
                        bool _4248;
                        bool _4249;
                        vec3 _4250;
                        float _4253;
                        bool _4254;
                        vec3 _4580;
                        float _4599;
                        bool _4602;
                        bool _4603;
                        float _4605;
                        float _4680;
                        bool _4682;
                        float _4790;
                        bool _4791;
                        float _4912;
                        bool _4937;
                        float _4975;
                        float _5000;
                        bool _5025;
                        float _5063;
                        bool _5093;
                        ivec2 _5098;
                        bool _5109;
                        bool _5110;
                        vec3 _5112[4];
                        float _5115;
                        ivec2 _5480;
                        vec3 _5577;
                        vec3 _5596;
                        vec3 _5648;
                        vec3 _5699;
                        bool _5718;
                        bool _5784;
                        float _5822;
                        bool _5847;
                        bool _5863;
                        bool _5929;
                        float _5967;
                        bool _5992;
                        vec3 _6008;
                        bool _6009;
                        float _6011;
                        vec3 _6015;
                        bool _6058;
                        float _6154;
                        bool _6156;
                        float _6252;
                        bool _6254;
                        float _6350;
                        bool _6352;
                        float _6448;
                        bool _6450;
                        float _6546;
                        bool _6548;
                        float _6644;
                        bool _6646;
                        bool _6746;
                        ivec2 _6751;
                        bool _6762;
                        bool _6763;
                        vec3 _6765[4];
                        float _6768;
                        ivec2 _7133;
                        bool _7235;
                        bool _7241;
                        ivec2 _7242;
                        bool _7246;
                        bool _7255;
                        bool _7256;
                        bool _7257;
                        bool _7258;
                        bool _7259;
                        ivec2 _7489;
                        vec3 _7586;
                        vec3 _7604;
                        vec3 _7622;
                        for (;;)
                        {
                            if (!(_3859 < 16))
                            {
                                break;
                            }
                            vec3 _7990 = vec3(0.0);
                            float _7991 = 0.0;
                            vec3 _7992 = vec3(0.0);
                            float _7993 = 0.0;
                            bool _7994 = false;
                            bool _7995 = false;
                            bool _7996 = false;
                            vec2 _4009 = (vec2(float(_3859 - 4 * (_3859 / 4)), float(_3859 / 4)) + vec2(0.5)) * vec2(0.25);
                            float _4011 = 6.283185482025146484375 * _4009.x;
                            float _4013 = sqrt(_4009.y);
                            float _4017 = sqrt(max(0.0, 1.0 - (_4013 * _4013)));
                            vec3 _4234 = ((_8179 * (_4017 * cos(_4011))) + (_8180 * (_4017 * sin(_4011)))) + (_8181 * _4013);
                            if (Globals.uScreenTraceSteps > 0)
                            {
                                vec3 _4246 = vec3(dot(Globals.uViewToWorld0, _4234), dot(Globals.uViewToWorld1, _4234), dot(Globals.uViewToWorld2, _4234));
                                {
                                    _3974 = vec3(0.0);
                                    if (Globals.uScreenTraceSteps <= 0)
                                    {
                                        _4249 = true;
                                    }
                                    else
                                    {
                                        _4249 = _4246.z == 0.0;
                                    }
                                    if (_4249)
                                    {
                                        _4248 = false;
                                    }
                                    else
                                    {
                                        vec3 _4272 = _3583 + (_8113 * 0.0199999995529651641845703125);
                                        vec3 _4276 = _4272 + (_4246 * Globals.uScreenTraceDistance);
                                        if (_4276.z < (Globals.uUnproject.z + 0.00999999977648258209228515625))
                                        {
                                            _4250 = _4272 + (_4246 * (((Globals.uUnproject.z + 0.00999999977648258209228515625) - _4272.z) / _4246.z));
                                        }
                                        else
                                        {
                                            _4250 = _4276;
                                        }
                                        if (_4250.z <= Globals.uUnproject.z)
                                        {
                                            _4248 = false;
                                        }
                                        else
                                        {
                                            float _4463 = _4272.z;
                                            vec2 _4474 = (vec2((_4272.x * Globals.uUnproject.x) / _4463, ((-1.0) * (_4272.y * Globals.uUnproject.y)) / _4463) * 0.5) + vec2(0.5);
                                            vec2 _4305 = ((vec2((_4250.x * Globals.uUnproject.x) / _4250.z, ((-1.0) * (_4250.y * Globals.uUnproject.y)) / _4250.z) * 0.5) + vec2(0.5)) - _4474;
                                            int _4320 = int(clamp(length(_4305 / (vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight)))), 1.0, float(Globals.uScreenTraceSteps)));
                                            float _4322 = 1.0 / float(_4320);
                                            float _4326 = fract(sin(dot(_4474, vec2(12.98980045318603515625, 78.233001708984375))) * 43758.546875);
                                            float _4251 = 0.0;
                                            int _4252 = 1;
                                            for (;;)
                                            {
                                                if (!(_4252 <= 256))
                                                {
                                                    _4253 = -1.0;
                                                    break;
                                                }
                                                if (_4252 > _4320)
                                                {
                                                    _4253 = -1.0;
                                                    break;
                                                }
                                                float _4343 = _4322 * (float(_4252) + _4326);
                                                if (_4343 > 1.0)
                                                {
                                                    _4253 = -1.0;
                                                    break;
                                                }
                                                vec2 _4348 = _4474 + (_4305 * _4343);
                                                if (any(lessThan(_4348, vec2(0.0))))
                                                {
                                                    _4249 = true;
                                                }
                                                else
                                                {
                                                    _4249 = any(greaterThan(_4348, vec2(1.0)));
                                                }
                                                if (_4249)
                                                {
                                                    _4253 = -1.0;
                                                    break;
                                                }
                                                float _4359 = _4272.z;
                                                float _4515 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_8211, _4348, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                vec2 _4518 = (_4348 * 2.0) - vec2(1.0);
                                                vec3 _4530 = vec3(_8206, _8206, _4515);
                                                float _4367 = _4530.z;
                                                float _4368 = (1.0 / mix(1.0 / _4359, 1.0 / _4250.z, _4343)) - _4367;
                                                if (_4368 > 0.0)
                                                {
                                                    _4254 = _4368 < (Globals.uScreenThickness + (_4367 * 0.0199999995529651641845703125));
                                                }
                                                else
                                                {
                                                    _4254 = false;
                                                }
                                                if (_4254)
                                                {
                                                    _4253 = _4251;
                                                    float _4255 = _4343;
                                                    int _4256 = 0;
                                                    for (;;)
                                                    {
                                                        if (!(_4256 < 4))
                                                        {
                                                            break;
                                                        }
                                                        float _4390 = _4255;
                                                        float _4392 = (_4253 + _4390) * 0.5;
                                                        vec2 _4398 = _4474 + (_4305 * _4392);
                                                        float _4552 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_8211, _4398, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                                        vec2 _4555 = (_4398 * 2.0) - vec2(1.0);
                                                        if (((1.0 / mix(1.0 / _4359, 1.0 / _4250.z, _4392)) - vec3(_8206, _8206, _4552).z) > 0.0)
                                                        {
                                                            _4255 = _4392;
                                                        }
                                                        else
                                                        {
                                                            _4253 = _4392;
                                                        }
                                                        _4256++;
                                                        continue;
                                                    }
                                                    _4253 = _4255;
                                                    break;
                                                }
                                                _4251 = _4343;
                                                _4252++;
                                                continue;
                                            }
                                            if (_4253 <= 0.0)
                                            {
                                                _4248 = false;
                                            }
                                            else
                                            {
                                                vec2 _4428 = _4474 + (_4305 * _4253);
                                                vec3 _4437 = (textureLod(_8213, _4428, 0.0).xyz * 2.0) - vec3(1.0);
                                                if (dot(vec3(dot(Globals.uViewToWorld0, _4437), dot(Globals.uViewToWorld1, _4437), dot(Globals.uViewToWorld2, _4437)), _4246) >= 0.0)
                                                {
                                                    _4248 = false;
                                                }
                                                else
                                                {
                                                    vec4 _4446 = textureLod(_8215, _4428, 0.0);
                                                    if (_4446.w < 0.5)
                                                    {
                                                        _4248 = false;
                                                    }
                                                    else
                                                    {
                                                        vec3 _4452 = _4446.xyz;
                                                        float _4587 = max(_4446.x, max(_4446.y, _4446.z));
                                                        if (_4587 > Globals.uMaxRayIntensity)
                                                        {
                                                            _4580 = _4452 * (Globals.uMaxRayIntensity / _4587);
                                                        }
                                                        else
                                                        {
                                                            _4580 = _4452;
                                                        }
                                                        _3974 = _4580;
                                                        _4248 = true;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                                if (_4248)
                                {
                                    _3971 = 1;
                                    _3972 = _3974;
                                }
                                else
                                {
                                    _3971 = 0;
                                    _3972 = vec3(0.0);
                                }
                                _3973 = _4248;
                            }
                            else
                            {
                                _3973 = false;
                                _3971 = 0;
                                _3972 = vec3(0.0);
                            }
                            if (!_3973)
                            {
                                _4598 = false;
                                {
                                    _3976 = _8114;
                                    if (Globals.uShadowLevels <= 0)
                                    {
                                        _4598 = true;
                                        _4599 = 1.0;
                                    }
                                    else
                                    {
                                        vec3 _4622 = _8114 + ((_3585 * Globals.uClipmapOrigin.data[0].w) * 1.5);
                                        float _4633 = (Globals.uClipmapOrigin.data[0].w * float(Globals.uShadowResolution)) * float(1 << (Globals.uShadowLevels - 1));
                                        int _4600 = 0;
                                        float _4601 = 0.0;
                                        for (;;)
                                        {
                                            if (_4600 < 64)
                                            {
                                                _4602 = _4601 < _4633;
                                            }
                                            else
                                            {
                                                _4602 = false;
                                            }
                                            if (!_4602)
                                            {
                                                break;
                                            }
                                            vec3 _4650 = _4622 + (_4234 * _4601);
                                            _4679 = false;
                                            {
                                                _4603 = false;
                                                _4605 = Globals.uClipmapOrigin.data[0].w;
                                                int _4681 = 0;
                                                for (;;)
                                                {
                                                    bool _4693_ladder_break = false;
                                                    {
                                                        if (!(_4681 < Globals.uShadowLevels))
                                                        {
                                                            _4693_ladder_break = true;
                                                        }
                                                        else
                                                        {
                                                            vec3 _4708 = (_4650 - Globals.uClipmapOrigin.data[_4681].xyz) / vec3(Globals.uClipmapOrigin.data[_4681].w);
                                                            if (any(lessThan(_4708, vec3(0.5))))
                                                            {
                                                                _4682 = true;
                                                            }
                                                            else
                                                            {
                                                                _4682 = any(greaterThan(_4708, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                            }
                                                            if (!(_4682))
                                                            {
                                                                _4603 = true;
                                                                _4605 = Globals.uClipmapOrigin.data[_4681].w;
                                                                _4679 = true;
                                                                _4680 = ((textureLod(_8217, vec3(_4708.x / float(Globals.uShadowResolution), _4708.y / float(Globals.uShadowResolution), ((float(_4681) * float(Globals.uShadowResolution)) + _4708.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_4681];
                                                                _4693_ladder_break = true;
                                                            }
                                                        }
                                                    }
                                                    if (_4693_ladder_break)
                                                    {
                                                        break;
                                                    }
                                                    _4681++;
                                                    continue;
                                                }
                                                if (!(_4679))
                                                {
                                                    _4679 = true;
                                                    _4680 = 1000000.0;
                                                }
                                            }
                                            if (!_4603)
                                            {
                                                _4598 = true;
                                                _4599 = 1.0;
                                                break;
                                            }
                                            float _4784 = (0.5 * _4605) * clamp(_4601 / max(2.0 * _4605, 9.9999999747524270787835121154785e-07), 0.0, 1.0);
                                            float _4606 = max((_4601 + _4680) - _4784, 0.0);
                                            if (_4680 < _4784)
                                            {
                                                _3976 = _4622 + (_4234 * _4606);
                                                _4598 = true;
                                                _4599 = 0.0;
                                                break;
                                            }
                                            _4600++;
                                            _4601 += max(_4680, _4605 * 0.25);
                                            continue;
                                        }
                                        if (!(_4598))
                                        {
                                            _4598 = true;
                                            _4599 = 1.0;
                                        }
                                    }
                                }
                                bool _4042 = _4599 <= 0.5;
                                vec3 _4044 = world + (_3585 * 0.100000001490116119384765625);
                                if (_4042)
                                {
                                    _3977 = length(_3976 - world);
                                }
                                else
                                {
                                    _3977 = 1000000015047466219876688855040.0;
                                }
                                vec3 _4053 = _4044 + Globals.uTraceOrigin;
                                _4789 = false;
                                {
                                    if (Globals.uTerrainMap0.w < 0.5)
                                    {
                                        _4791 = true;
                                    }
                                    else
                                    {
                                        _4791 = _4234.z > (-0.00999999977648258209228515625);
                                    }
                                    if (_4791)
                                    {
                                        _4791 = true;
                                    }
                                    else
                                    {
                                        _4791 = Globals.uTerrainMap0.z <= 0.0;
                                    }
                                    if (_4791)
                                    {
                                        _4789 = true;
                                        _4790 = -1.0;
                                    }
                                    else
                                    {
                                        float _4820 = 0.5 / Globals.uTerrainMap0.z;
                                        float _4792 = 0.0;
                                        int _4793 = 1;
                                        for (;;)
                                        {
                                            if (!(_4793 <= 64))
                                            {
                                                break;
                                            }
                                            float _4832 = min(float(_4793) * _4820, 32.0);
                                            vec3 _4834 = _4053 + (_4234 * _4832);
                                            float _7966 = Globals.uTerrainMap1.z;
                                            float _7967 = Globals.uTerrainMap1.w;
                                            vec2 _7968 = Globals.uTerrainMap1.xy;
                                            ivec2 _4936 = ivec2(floor((_4834.xy - Globals.uTerrainMap0.xy) * Globals.uTerrainMap0.z));
                                            if (Globals.uTerrainMap0.w > 0.5)
                                            {
                                                _4937 = _4936.x >= 0;
                                            }
                                            else
                                            {
                                                _4937 = false;
                                            }
                                            if (_4937)
                                            {
                                                _4937 = _4936.y >= 0;
                                            }
                                            else
                                            {
                                                _4937 = false;
                                            }
                                            if (_4937)
                                            {
                                                _4937 = _4936.x < int(_7968.x);
                                            }
                                            else
                                            {
                                                _4937 = false;
                                            }
                                            if (_4937)
                                            {
                                                _4937 = _4936.y < int(_7968.y);
                                            }
                                            else
                                            {
                                                _4937 = false;
                                            }
                                            if (_4937)
                                            {
                                                vec4 _4922 = texelFetch(_8220, ivec3(_4936, 0).xy, 0);
                                                float _4987 = floor((_4922.z * 255.0) + 0.5) + (floor((_4922.y * 255.0) + 0.5) * 256.0);
                                                if (_4987 < 0.5)
                                                {
                                                    _4975 = -1000000015047466219876688855040.0;
                                                }
                                                else
                                                {
                                                    _4975 = _7966 + ((_4987 - 1.0) * _7967);
                                                }
                                                _4912 = _4975;
                                            }
                                            else
                                            {
                                                _4912 = -1000000015047466219876688855040.0;
                                            }
                                            if (_4834.z <= _4912)
                                            {
                                                float _4795 = _4792;
                                                float _4796 = _4832;
                                                int _4797 = 0;
                                                for (;;)
                                                {
                                                    if (!(_4797 < 4))
                                                    {
                                                        break;
                                                    }
                                                    float _4850 = _4796;
                                                    float _4852 = (_4795 + _4850) * 0.5;
                                                    vec3 _4854 = _4053 + (_4234 * _4852);
                                                    float _7978 = Globals.uTerrainMap1.z;
                                                    float _7979 = Globals.uTerrainMap1.w;
                                                    vec2 _7980 = Globals.uTerrainMap1.xy;
                                                    ivec2 _5024 = ivec2(floor((_4854.xy - Globals.uTerrainMap0.xy) * Globals.uTerrainMap0.z));
                                                    if (Globals.uTerrainMap0.w > 0.5)
                                                    {
                                                        _5025 = _5024.x >= 0;
                                                    }
                                                    else
                                                    {
                                                        _5025 = false;
                                                    }
                                                    if (_5025)
                                                    {
                                                        _5025 = _5024.y >= 0;
                                                    }
                                                    else
                                                    {
                                                        _5025 = false;
                                                    }
                                                    if (_5025)
                                                    {
                                                        _5025 = _5024.x < int(_7980.x);
                                                    }
                                                    else
                                                    {
                                                        _5025 = false;
                                                    }
                                                    if (_5025)
                                                    {
                                                        _5025 = _5024.y < int(_7980.y);
                                                    }
                                                    else
                                                    {
                                                        _5025 = false;
                                                    }
                                                    if (_5025)
                                                    {
                                                        vec4 _5010 = texelFetch(_8220, ivec3(_5024, 0).xy, 0);
                                                        float _5075 = floor((_5010.z * 255.0) + 0.5) + (floor((_5010.y * 255.0) + 0.5) * 256.0);
                                                        if (_5075 < 0.5)
                                                        {
                                                            _5063 = -1000000015047466219876688855040.0;
                                                        }
                                                        else
                                                        {
                                                            _5063 = _7978 + ((_5075 - 1.0) * _7979);
                                                        }
                                                        _5000 = _5063;
                                                    }
                                                    else
                                                    {
                                                        _5000 = -1000000015047466219876688855040.0;
                                                    }
                                                    if (_4854.z <= _5000)
                                                    {
                                                        _4796 = _4852;
                                                    }
                                                    else
                                                    {
                                                        _4795 = _4852;
                                                    }
                                                    _4797++;
                                                    continue;
                                                }
                                                _4789 = true;
                                                _4790 = _4796;
                                                break;
                                            }
                                            if (_4832 >= 32.0)
                                            {
                                                break;
                                            }
                                            if (_4832 >= _3977)
                                            {
                                                break;
                                            }
                                            _4792 = _4832;
                                            _4793++;
                                            continue;
                                        }
                                        if (!(_4789))
                                        {
                                            _4789 = true;
                                            _4790 = -1.0;
                                        }
                                    }
                                }
                                if (_4790 >= 0.0)
                                {
                                    if (!_4042)
                                    {
                                        _3978 = true;
                                    }
                                    else
                                    {
                                        _3978 = _3977 > _4790;
                                    }
                                }
                                else
                                {
                                    _3978 = false;
                                }
                                if (_3978)
                                {
                                    vec3 _4070 = _4044 + (_4234 * _4790);
                                    float _4076 = 0.5 * Globals.uClipmapOrigin.data[0].w;
                                    {
                                        _3979 = vec3(0.0);
                                        if (Globals.uLookupBuckets <= 0)
                                        {
                                            _5093 = false;
                                        }
                                        else
                                        {
                                            ivec3 _5132 = ivec3(floor((_4070 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                            int _5479 = int((((uint(_5132.x) * 2376512323u) ^ (uint(_5132.y) * 3625334849u)) ^ (uint(_5132.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                            uvec2 _5137 = uvec2(textureSize(_8223, 0));
                                            vec2 _5144 = vec2(float(_5137.x), float(_5137.y));
                                            int _5096 = 0;
                                            float _5097 = 0.0;
                                            for (;;)
                                            {
                                                if (!(_5096 <= uCells._member0[Globals.uLookupBuckets].y))
                                                {
                                                    break;
                                                }
                                                bool _5158 = _5096 == 0;
                                                if (_5158)
                                                {
                                                    _5098 = uCells._member0[_5479];
                                                }
                                                else
                                                {
                                                    int _5484 = uCells._member0[Globals.uLookupBuckets].x + ((_5096 - 1) * 6);
                                                    float _5501 = intBitsToFloat(uCellPages_1._member0[_5484 + 3]) + _4076;
                                                    vec3 _5502 = _4070 - vec3(intBitsToFloat(uCellPages_1._member0[_5484]), intBitsToFloat(uCellPages_1._member0[_5484 + 1]), intBitsToFloat(uCellPages_1._member0[_5484 + 2]));
                                                    if (dot(_5502, _5502) > (_5501 * _5501))
                                                    {
                                                        _5480 = ivec2(0);
                                                    }
                                                    else
                                                    {
                                                        _5480 = ivec2(uCellPages_1._member0[_5484 + 4], uCellPages_1._member0[_5484 + 5]);
                                                    }
                                                    _5098 = _5480;
                                                }
                                                int _5099 = 0;
                                                float _5100 = _5097;
                                                for (;;)
                                                {
                                                    bool _5169_ladder_break = false;
                                                    {
                                                        if (!(_5099 < _5098.y))
                                                        {
                                                            _5169_ladder_break = true;
                                                        }
                                                        else
                                                        {
                                                            int _5180 = _5098.x + _5099;
                                                            int _5183 = uCellPages_1._member0[_5180] * 10;
                                                            if (!((uPages._member0[_5183 + 5].w > 0.5) == _5158))
                                                            {
                                                                int _5192 = _5183 + 9;
                                                                vec3 _5196 = _4070 - uPages._member0[_5192].xyz;
                                                                float _5198 = uPages._member0[_5192].w + _4076;
                                                                if (!(dot(_5196, _5196) > (_5198 * _5198)))
                                                                {
                                                                    int _5518 = uCellPages_1._member0[_5180] * 10;
                                                                    vec4 _5107 = uPages._member0[_5518];
                                                                    vec4 _5108 = uPages._member0[_5518 + 1];
                                                                    int _5524 = _5518 + 2;
                                                                    int _5527 = _5518 + 3;
                                                                    int _5530 = _5518 + 4;
                                                                    int _5536 = _5518 + 6;
                                                                    int _5539 = _5518 + 7;
                                                                    int _5542 = _5518 + 8;
                                                                    vec3 _5549 = _4070 - vec3(uPages._member0[_5536].w, uPages._member0[_5539].w, uPages._member0[_5542].w);
                                                                    vec3 _5562 = vec3(dot(uPages._member0[_5536].xyz, _5549), dot(uPages._member0[_5539].xyz, _5549), dot(uPages._member0[_5542].xyz, _5549)) - uPages._member0[_5524].xyz;
                                                                    vec2 _5566 = max(vec2(uPages._member0[_5524].w, uPages._member0[_5527].w), vec2(9.9999999747524270787835121154785e-07));
                                                                    vec2 _5102 = _5566;
                                                                    vec2 _5101 = vec2(dot(_5562, uPages._member0[_5527].xyz), dot(_5562, uPages._member0[_5530].xyz)) / _5566;
                                                                    float _5103 = -dot(_5562, uPages._member0[_5518 + 5].xyz);
                                                                    float _5104 = uPages._member0[_5530].w;
                                                                    float _5207 = dot(uPages._member0[_5518 + 5].xyz, vec3(uPages._member0[_5536].z, uPages._member0[_5539].z, uPages._member0[_5542].z));
                                                                    if (!(_5207 < 0.100000001490116119384765625))
                                                                    {
                                                                        float _5212 = Globals.uClipmapOrigin.data[0].w * 0.25;
                                                                        vec2 _5215 = vec2(_5212) / _5102;
                                                                        if (abs(_5101.x) > (1.0 + _5215.x))
                                                                        {
                                                                            _5109 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _5109 = abs(_5101.y) > (1.0 + _5215.y);
                                                                        }
                                                                        if (!(_5109))
                                                                        {
                                                                            if (_5103 < (Globals.uClipmapOrigin.data[0].w * (-0.25)))
                                                                            {
                                                                                _5110 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _5110 = _5103 > (_5104 + _5212);
                                                                            }
                                                                            if (!(_5110))
                                                                            {
                                                                                vec2 _5259 = (_5108.xy + (((clamp(_5101, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _5108.zw)) - vec2(0.5);
                                                                                vec2 _5260 = floor(_5259);
                                                                                vec2 _5261 = _5259 - _5260;
                                                                                vec2 _5267 = _5107.zw / max(_5108.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                                float _5271 = _5103 / max(_5104, 9.9999999747524270787835121154785e-07);
                                                                                float _5275 = _4076 / max(0.5 * _5104, 9.9999999747524270787835121154785e-07);
                                                                                vec4 _5111 = vec4(0.0);
                                                                                int _5114 = 0;
                                                                                for (;;)
                                                                                {
                                                                                    if (!(_5114 < 4))
                                                                                    {
                                                                                        break;
                                                                                    }
                                                                                    vec2 _5290 = vec2(float(_5114 & 1), float(_5114 >> 1));
                                                                                    vec2 _5293 = (_5260 + _5290) + vec2(0.5);
                                                                                    vec2 _5294 = _5293 / _5144;
                                                                                    if (textureLod(_8225, _5294, 0.0).w >= 0.5)
                                                                                    {
                                                                                        _5115 = 1.0;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _5115 = 0.0;
                                                                                    }
                                                                                    vec2 _5323 = mix(vec2(1.0) - _5261, _5261, _5290);
                                                                                    _5111[_5114] = ((_5323.x * _5323.y) * _5115) * (1.0 - clamp((abs(_5271 - textureLod(_8227, _5294, 0.0).x) - _5275) / (0.25 * _5275), 0.0, 1.0));
                                                                                    _5112[_5114] = textureLod(_8229, (floor(_5107.xy + ((_5293 - _5108.xy) * _5267)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                                    _5114++;
                                                                                    continue;
                                                                                }
                                                                                float _5370 = ((_5111.x + _5111.y) + _5111.z) + _5111.w;
                                                                                float _5371 = (_5207 * _5207) * _5370;
                                                                                if (!(_5371 <= 0.0))
                                                                                {
                                                                                    _3979 += (max(((((_5112[0] * _5111.x) + (_5112[1] * _5111.y)) + (_5112[2] * _5111.z)) + (_5112[3] * _5111.w)) / vec3(_5370), vec3(0.0)) * _5371);
                                                                                    _5100 += _5371;
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                    if (_5169_ladder_break)
                                                    {
                                                        break;
                                                    }
                                                    _5099++;
                                                    continue;
                                                }
                                                _5096++;
                                                _5097 = _5100;
                                                continue;
                                            }
                                            if (_5097 <= 0.0)
                                            {
                                                _3979 = vec3(0.0);
                                                _5093 = false;
                                            }
                                            else
                                            {
                                                _3979 /= vec3(_5097);
                                                _5093 = true;
                                            }
                                        }
                                    }
                                    if (_5093)
                                    {
                                        vec3 _4082 = _3979 * Globals.uBounceScale;
                                        float _5584 = max(_4082.x, max(_4082.y, _4082.z));
                                        if (_5584 > Globals.uMaxRayIntensity)
                                        {
                                            _5577 = _4082 * (Globals.uMaxRayIntensity / _5584);
                                        }
                                        else
                                        {
                                            _5577 = _4082;
                                        }
                                        _7990 = _5577;
                                        _7991 = 1.0;
                                        _7994 = true;
                                        _3973 = true;
                                        _3971 = 2;
                                        _3972 = _4082;
                                    }
                                    _3978 = false;
                                }
                                else
                                {
                                    _3978 = _4042;
                                }
                                if (_3973)
                                {
                                    _3975 = 1.0;
                                }
                                else
                                {
                                    if (_3978)
                                    {
                                        float _4109 = 1.5 * Globals.uClipmapOrigin.data[0].w;
                                        vec3 _4122 = world + Globals.uTraceOrigin;
                                        {
                                            float _7864 = Globals.uShelterMap1.z;
                                            float _7865 = Globals.uShelterMap1.w;
                                            float _7866 = Globals.uShelterMap2.x;
                                            float _7867 = Globals.uShelterMap2.y;
                                            ivec2 _5783 = ivec2(floor((_4122.xy - Globals.uShelterMap0.xy) * Globals.uShelterMap0.z));
                                            vec2 _7910 = Globals.uShelterMap1.xy;
                                            if (Globals.uShelterMap0.w > 0.5)
                                            {
                                                _5784 = _5783.x >= 0;
                                            }
                                            else
                                            {
                                                _5784 = false;
                                            }
                                            if (_5784)
                                            {
                                                _5784 = _5783.y >= 0;
                                            }
                                            else
                                            {
                                                _5784 = false;
                                            }
                                            if (_5784)
                                            {
                                                _5784 = _5783.x < int(_7910.x);
                                            }
                                            else
                                            {
                                                _5784 = false;
                                            }
                                            if (_5784)
                                            {
                                                _5784 = _5783.y < int(_7910.y);
                                            }
                                            else
                                            {
                                                _5784 = false;
                                            }
                                            if (!_5784)
                                            {
                                                _5718 = false;
                                            }
                                            else
                                            {
                                                vec4 _5767 = texelFetch(_8232, ivec3(_5783, 0).xy, 0);
                                                float _7914 = _7864;
                                                float _7915 = _7865;
                                                float _5834 = floor((_5767.z * 255.0) + 0.5) + (floor((_5767.y * 255.0) + 0.5) * 256.0);
                                                if (_5834 < 0.5)
                                                {
                                                    _5822 = -1000000015047466219876688855040.0;
                                                }
                                                else
                                                {
                                                    _5822 = _7914 + ((_5834 - 1.0) * _7915);
                                                }
                                                float _5770 = _4122.z;
                                                float _7919 = _7867;
                                                if (_5822 > (_5770 + _7866))
                                                {
                                                    _5847 = _5822 < (_5770 + _7919);
                                                }
                                                else
                                                {
                                                    _5847 = false;
                                                }
                                                _5718 = _5847;
                                            }
                                        }
                                        if (!_5718)
                                        {
                                            vec3 _4129 = _3976 + Globals.uTraceOrigin;
                                            {
                                                float _7802 = Globals.uShelterMap1.z;
                                                float _7803 = Globals.uShelterMap1.w;
                                                float _7804 = Globals.uShelterMap2.x;
                                                float _7805 = Globals.uShelterMap2.y;
                                                ivec2 _5928 = ivec2(floor((_4129.xy - Globals.uShelterMap0.xy) * Globals.uShelterMap0.z));
                                                vec2 _7850 = Globals.uShelterMap1.xy;
                                                if (Globals.uShelterMap0.w > 0.5)
                                                {
                                                    _5929 = _5928.x >= 0;
                                                }
                                                else
                                                {
                                                    _5929 = false;
                                                }
                                                if (_5929)
                                                {
                                                    _5929 = _5928.y >= 0;
                                                }
                                                else
                                                {
                                                    _5929 = false;
                                                }
                                                if (_5929)
                                                {
                                                    _5929 = _5928.x < int(_7850.x);
                                                }
                                                else
                                                {
                                                    _5929 = false;
                                                }
                                                if (_5929)
                                                {
                                                    _5929 = _5928.y < int(_7850.y);
                                                }
                                                else
                                                {
                                                    _5929 = false;
                                                }
                                                if (!_5929)
                                                {
                                                    _5863 = false;
                                                }
                                                else
                                                {
                                                    vec4 _5912 = texelFetch(_8232, ivec3(_5928, 0).xy, 0);
                                                    float _7854 = _7802;
                                                    float _7855 = _7803;
                                                    float _5979 = floor((_5912.z * 255.0) + 0.5) + (floor((_5912.y * 255.0) + 0.5) * 256.0);
                                                    if (_5979 < 0.5)
                                                    {
                                                        _5967 = -1000000015047466219876688855040.0;
                                                    }
                                                    else
                                                    {
                                                        _5967 = _7854 + ((_5979 - 1.0) * _7855);
                                                    }
                                                    float _5915 = _4129.z;
                                                    float _7859 = _7805;
                                                    if (_5967 > (_5915 + _7804))
                                                    {
                                                        _5992 = _5967 < (_5915 + _7859);
                                                    }
                                                    else
                                                    {
                                                        _5992 = false;
                                                    }
                                                    _5863 = _5992;
                                                }
                                            }
                                            _3973 = _5863;
                                        }
                                        else
                                        {
                                            _3973 = false;
                                        }
                                        if (_3973)
                                        {
                                            _7993 += 1.0;
                                            _7996 = true;
                                            _3983 = 0.0;
                                        }
                                        else
                                        {
                                            _3983 = smoothstep(_4109, 2.0 * Globals.uClipmapOrigin.data[0].w, length(_3976 - world)) * smoothstep(0.75 * Globals.uClipmapOrigin.data[0].w, _4109, dot(_3976 - world, _3585));
                                        }
                                        if (_3983 > 0.0)
                                        {
                                            {
                                                _6055 = false;
                                                {
                                                    _6009 = false;
                                                    _6011 = Globals.uClipmapOrigin.data[0].w;
                                                    int _6057 = 0;
                                                    for (;;)
                                                    {
                                                        bool _6069_ladder_break = false;
                                                        {
                                                            if (!(_6057 < Globals.uShadowLevels))
                                                            {
                                                                _6069_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                vec3 _6084 = (_3976 - Globals.uClipmapOrigin.data[_6057].xyz) / vec3(Globals.uClipmapOrigin.data[_6057].w);
                                                                if (any(lessThan(_6084, vec3(0.5))))
                                                                {
                                                                    _6058 = true;
                                                                }
                                                                else
                                                                {
                                                                    _6058 = any(greaterThan(_6084, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                }
                                                                if (!(_6058))
                                                                {
                                                                    _6009 = true;
                                                                    _6011 = Globals.uClipmapOrigin.data[_6057].w;
                                                                    _6055 = true;
                                                                    _6069_ladder_break = true;
                                                                }
                                                            }
                                                        }
                                                        if (_6069_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _6057++;
                                                        continue;
                                                    }
                                                    if (!(_6055))
                                                    {
                                                        _6055 = true;
                                                    }
                                                }
                                                if (!_6009)
                                                {
                                                    _6008 = vec3(0.0);
                                                }
                                                else
                                                {
                                                    float _6025 = 0.5 * _6011;
                                                    vec3 _6026 = vec3(_6025, 0.0, 0.0);
                                                    vec3 _6027 = _3976 + _6026;
                                                    _6153 = false;
                                                    {
                                                        int _6155 = 0;
                                                        for (;;)
                                                        {
                                                            bool _6167_ladder_break = false;
                                                            {
                                                                if (!(_6155 < Globals.uShadowLevels))
                                                                {
                                                                    _6167_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _6182 = (_6027 - Globals.uClipmapOrigin.data[_6155].xyz) / vec3(Globals.uClipmapOrigin.data[_6155].w);
                                                                    if (any(lessThan(_6182, vec3(0.5))))
                                                                    {
                                                                        _6156 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _6156 = any(greaterThan(_6182, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                    }
                                                                    if (!(_6156))
                                                                    {
                                                                        _6153 = true;
                                                                        _6154 = ((textureLod(_8217, vec3(_6182.x / float(Globals.uShadowResolution), _6182.y / float(Globals.uShadowResolution), ((float(_6155) * float(Globals.uShadowResolution)) + _6182.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6155];
                                                                        _6167_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_6167_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _6155++;
                                                            continue;
                                                        }
                                                        if (!(_6153))
                                                        {
                                                            _6153 = true;
                                                            _6154 = 1000000.0;
                                                        }
                                                    }
                                                    vec3 _6029 = _3976 - _6026;
                                                    _6251 = false;
                                                    {
                                                        int _6253 = 0;
                                                        for (;;)
                                                        {
                                                            bool _6265_ladder_break = false;
                                                            {
                                                                if (!(_6253 < Globals.uShadowLevels))
                                                                {
                                                                    _6265_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _6280 = (_6029 - Globals.uClipmapOrigin.data[_6253].xyz) / vec3(Globals.uClipmapOrigin.data[_6253].w);
                                                                    if (any(lessThan(_6280, vec3(0.5))))
                                                                    {
                                                                        _6254 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _6254 = any(greaterThan(_6280, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                    }
                                                                    if (!(_6254))
                                                                    {
                                                                        _6251 = true;
                                                                        _6252 = ((textureLod(_8217, vec3(_6280.x / float(Globals.uShadowResolution), _6280.y / float(Globals.uShadowResolution), ((float(_6253) * float(Globals.uShadowResolution)) + _6280.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6253];
                                                                        _6265_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_6265_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _6253++;
                                                            continue;
                                                        }
                                                        if (!(_6251))
                                                        {
                                                            _6251 = true;
                                                            _6252 = 1000000.0;
                                                        }
                                                    }
                                                    vec3 _6032 = vec3(0.0, _6025, 0.0);
                                                    vec3 _6033 = _3976 + _6032;
                                                    _6349 = false;
                                                    {
                                                        int _6351 = 0;
                                                        for (;;)
                                                        {
                                                            bool _6363_ladder_break = false;
                                                            {
                                                                if (!(_6351 < Globals.uShadowLevels))
                                                                {
                                                                    _6363_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _6378 = (_6033 - Globals.uClipmapOrigin.data[_6351].xyz) / vec3(Globals.uClipmapOrigin.data[_6351].w);
                                                                    if (any(lessThan(_6378, vec3(0.5))))
                                                                    {
                                                                        _6352 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _6352 = any(greaterThan(_6378, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                    }
                                                                    if (!(_6352))
                                                                    {
                                                                        _6349 = true;
                                                                        _6350 = ((textureLod(_8217, vec3(_6378.x / float(Globals.uShadowResolution), _6378.y / float(Globals.uShadowResolution), ((float(_6351) * float(Globals.uShadowResolution)) + _6378.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6351];
                                                                        _6363_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_6363_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _6351++;
                                                            continue;
                                                        }
                                                        if (!(_6349))
                                                        {
                                                            _6349 = true;
                                                            _6350 = 1000000.0;
                                                        }
                                                    }
                                                    vec3 _6035 = _3976 - _6032;
                                                    _6447 = false;
                                                    {
                                                        int _6449 = 0;
                                                        for (;;)
                                                        {
                                                            bool _6461_ladder_break = false;
                                                            {
                                                                if (!(_6449 < Globals.uShadowLevels))
                                                                {
                                                                    _6461_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _6476 = (_6035 - Globals.uClipmapOrigin.data[_6449].xyz) / vec3(Globals.uClipmapOrigin.data[_6449].w);
                                                                    if (any(lessThan(_6476, vec3(0.5))))
                                                                    {
                                                                        _6450 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _6450 = any(greaterThan(_6476, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                    }
                                                                    if (!(_6450))
                                                                    {
                                                                        _6447 = true;
                                                                        _6448 = ((textureLod(_8217, vec3(_6476.x / float(Globals.uShadowResolution), _6476.y / float(Globals.uShadowResolution), ((float(_6449) * float(Globals.uShadowResolution)) + _6476.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6449];
                                                                        _6461_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_6461_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _6449++;
                                                            continue;
                                                        }
                                                        if (!(_6447))
                                                        {
                                                            _6447 = true;
                                                            _6448 = 1000000.0;
                                                        }
                                                    }
                                                    vec3 _6038 = vec3(0.0, 0.0, _6025);
                                                    vec3 _6039 = _3976 + _6038;
                                                    _6545 = false;
                                                    {
                                                        int _6547 = 0;
                                                        for (;;)
                                                        {
                                                            bool _6559_ladder_break = false;
                                                            {
                                                                if (!(_6547 < Globals.uShadowLevels))
                                                                {
                                                                    _6559_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _6574 = (_6039 - Globals.uClipmapOrigin.data[_6547].xyz) / vec3(Globals.uClipmapOrigin.data[_6547].w);
                                                                    if (any(lessThan(_6574, vec3(0.5))))
                                                                    {
                                                                        _6548 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _6548 = any(greaterThan(_6574, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                    }
                                                                    if (!(_6548))
                                                                    {
                                                                        _6545 = true;
                                                                        _6546 = ((textureLod(_8217, vec3(_6574.x / float(Globals.uShadowResolution), _6574.y / float(Globals.uShadowResolution), ((float(_6547) * float(Globals.uShadowResolution)) + _6574.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6547];
                                                                        _6559_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_6559_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _6547++;
                                                            continue;
                                                        }
                                                        if (!(_6545))
                                                        {
                                                            _6545 = true;
                                                            _6546 = 1000000.0;
                                                        }
                                                    }
                                                    vec3 _6041 = _3976 - _6038;
                                                    _6643 = false;
                                                    {
                                                        int _6645 = 0;
                                                        for (;;)
                                                        {
                                                            bool _6657_ladder_break = false;
                                                            {
                                                                if (!(_6645 < Globals.uShadowLevels))
                                                                {
                                                                    _6657_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _6672 = (_6041 - Globals.uClipmapOrigin.data[_6645].xyz) / vec3(Globals.uClipmapOrigin.data[_6645].w);
                                                                    if (any(lessThan(_6672, vec3(0.5))))
                                                                    {
                                                                        _6646 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _6646 = any(greaterThan(_6672, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                    }
                                                                    if (!(_6646))
                                                                    {
                                                                        _6643 = true;
                                                                        _6644 = ((textureLod(_8217, vec3(_6672.x / float(Globals.uShadowResolution), _6672.y / float(Globals.uShadowResolution), ((float(_6645) * float(Globals.uShadowResolution)) + _6672.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6645];
                                                                        _6657_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_6657_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _6645++;
                                                            continue;
                                                        }
                                                        if (!(_6643))
                                                        {
                                                            _6643 = true;
                                                            _6644 = 1000000.0;
                                                        }
                                                    }
                                                    vec3 _6044 = vec3(_6154 - _6252, _6350 - _6448, _6546 - _6644);
                                                    float _6045 = dot(_6044, _6044);
                                                    if (_6045 < 1.0000000133514319600180897396058e-10)
                                                    {
                                                        _6015 = vec3(0.0);
                                                    }
                                                    else
                                                    {
                                                        _6015 = _6044 * inversesqrt(_6045);
                                                    }
                                                    _6008 = _6015;
                                                }
                                            }
                                            if (dot(_6008, _4234) > 0.0)
                                            {
                                                _3984 = -_6008;
                                            }
                                            else
                                            {
                                                _3984 = _6008;
                                            }
                                        }
                                        else
                                        {
                                            _3984 = vec3(0.0);
                                        }
                                        if (_3983 <= 0.0)
                                        {
                                            _3975 = 0.0;
                                        }
                                        else
                                        {
                                            if (dot(_3984, _3984) > 0.5)
                                            {
                                                float _4161 = 0.5 * Globals.uClipmapOrigin.data[0].w;
                                                {
                                                    _3985 = vec3(0.0);
                                                    if (Globals.uLookupBuckets <= 0)
                                                    {
                                                        _6746 = false;
                                                    }
                                                    else
                                                    {
                                                        ivec3 _6785 = ivec3(floor((_3976 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                                        int _7132 = int((((uint(_6785.x) * 2376512323u) ^ (uint(_6785.y) * 3625334849u)) ^ (uint(_6785.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                                        uvec2 _6790 = uvec2(textureSize(_8223, 0));
                                                        vec2 _6797 = vec2(float(_6790.x), float(_6790.y));
                                                        int _6749 = 0;
                                                        float _6750 = 0.0;
                                                        for (;;)
                                                        {
                                                            if (!(_6749 <= uCells._member0[Globals.uLookupBuckets].y))
                                                            {
                                                                break;
                                                            }
                                                            bool _6811 = _6749 == 0;
                                                            if (_6811)
                                                            {
                                                                _6751 = uCells._member0[_7132];
                                                            }
                                                            else
                                                            {
                                                                int _7137 = uCells._member0[Globals.uLookupBuckets].x + ((_6749 - 1) * 6);
                                                                float _7154 = intBitsToFloat(uCellPages_1._member0[_7137 + 3]) + _4161;
                                                                vec3 _7155 = _3976 - vec3(intBitsToFloat(uCellPages_1._member0[_7137]), intBitsToFloat(uCellPages_1._member0[_7137 + 1]), intBitsToFloat(uCellPages_1._member0[_7137 + 2]));
                                                                if (dot(_7155, _7155) > (_7154 * _7154))
                                                                {
                                                                    _7133 = ivec2(0);
                                                                }
                                                                else
                                                                {
                                                                    _7133 = ivec2(uCellPages_1._member0[_7137 + 4], uCellPages_1._member0[_7137 + 5]);
                                                                }
                                                                _6751 = _7133;
                                                            }
                                                            int _6752 = 0;
                                                            float _6753 = _6750;
                                                            for (;;)
                                                            {
                                                                bool _6822_ladder_break = false;
                                                                {
                                                                    if (!(_6752 < _6751.y))
                                                                    {
                                                                        _6822_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        int _6833 = _6751.x + _6752;
                                                                        int _6836 = uCellPages_1._member0[_6833] * 10;
                                                                        if (!((uPages._member0[_6836 + 5].w > 0.5) == _6811))
                                                                        {
                                                                            int _6845 = _6836 + 9;
                                                                            vec3 _6849 = _3976 - uPages._member0[_6845].xyz;
                                                                            float _6851 = uPages._member0[_6845].w + _4161;
                                                                            if (!(dot(_6849, _6849) > (_6851 * _6851)))
                                                                            {
                                                                                int _7171 = uCellPages_1._member0[_6833] * 10;
                                                                                vec4 _6760 = uPages._member0[_7171];
                                                                                vec4 _6761 = uPages._member0[_7171 + 1];
                                                                                int _7177 = _7171 + 2;
                                                                                int _7180 = _7171 + 3;
                                                                                int _7183 = _7171 + 4;
                                                                                int _7189 = _7171 + 6;
                                                                                int _7192 = _7171 + 7;
                                                                                int _7195 = _7171 + 8;
                                                                                vec3 _7202 = _3976 - vec3(uPages._member0[_7189].w, uPages._member0[_7192].w, uPages._member0[_7195].w);
                                                                                vec3 _7215 = vec3(dot(uPages._member0[_7189].xyz, _7202), dot(uPages._member0[_7192].xyz, _7202), dot(uPages._member0[_7195].xyz, _7202)) - uPages._member0[_7177].xyz;
                                                                                vec2 _7219 = max(vec2(uPages._member0[_7177].w, uPages._member0[_7180].w), vec2(9.9999999747524270787835121154785e-07));
                                                                                vec2 _6755 = _7219;
                                                                                vec2 _6754 = vec2(dot(_7215, uPages._member0[_7180].xyz), dot(_7215, uPages._member0[_7183].xyz)) / _7219;
                                                                                float _6756 = -dot(_7215, uPages._member0[_7171 + 5].xyz);
                                                                                float _6757 = uPages._member0[_7183].w;
                                                                                float _6860 = dot(uPages._member0[_7171 + 5].xyz, vec3(dot(uPages._member0[_7189].xyz, _3984), dot(uPages._member0[_7192].xyz, _3984), dot(uPages._member0[_7195].xyz, _3984)));
                                                                                if (!(_6860 < 0.100000001490116119384765625))
                                                                                {
                                                                                    float _6865 = Globals.uClipmapOrigin.data[0].w * 0.25;
                                                                                    vec2 _6868 = vec2(_6865) / _6755;
                                                                                    if (abs(_6754.x) > (1.0 + _6868.x))
                                                                                    {
                                                                                        _6762 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _6762 = abs(_6754.y) > (1.0 + _6868.y);
                                                                                    }
                                                                                    if (!(_6762))
                                                                                    {
                                                                                        if (_6756 < (Globals.uClipmapOrigin.data[0].w * (-0.25)))
                                                                                        {
                                                                                            _6763 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _6763 = _6756 > (_6757 + _6865);
                                                                                        }
                                                                                        if (!(_6763))
                                                                                        {
                                                                                            vec2 _6912 = (_6761.xy + (((clamp(_6754, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _6761.zw)) - vec2(0.5);
                                                                                            vec2 _6913 = floor(_6912);
                                                                                            vec2 _6914 = _6912 - _6913;
                                                                                            vec2 _6920 = _6760.zw / max(_6761.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                                            float _6924 = _6756 / max(_6757, 9.9999999747524270787835121154785e-07);
                                                                                            float _6928 = _4161 / max(0.5 * _6757, 9.9999999747524270787835121154785e-07);
                                                                                            vec4 _6764 = vec4(0.0);
                                                                                            int _6767 = 0;
                                                                                            for (;;)
                                                                                            {
                                                                                                if (!(_6767 < 4))
                                                                                                {
                                                                                                    break;
                                                                                                }
                                                                                                vec2 _6943 = vec2(float(_6767 & 1), float(_6767 >> 1));
                                                                                                vec2 _6946 = (_6913 + _6943) + vec2(0.5);
                                                                                                vec2 _6947 = _6946 / _6797;
                                                                                                if (textureLod(_8225, _6947, 0.0).w >= 0.5)
                                                                                                {
                                                                                                    _6768 = 1.0;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _6768 = 0.0;
                                                                                                }
                                                                                                vec2 _6976 = mix(vec2(1.0) - _6914, _6914, _6943);
                                                                                                _6764[_6767] = ((_6976.x * _6976.y) * _6768) * (1.0 - clamp((abs(_6924 - textureLod(_8227, _6947, 0.0).x) - _6928) / (0.25 * _6928), 0.0, 1.0));
                                                                                                _6765[_6767] = textureLod(_8229, (floor(_6760.xy + ((_6946 - _6761.xy) * _6920)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                                                _6767++;
                                                                                                continue;
                                                                                            }
                                                                                            float _7023 = ((_6764.x + _6764.y) + _6764.z) + _6764.w;
                                                                                            float _7024 = (_6860 * _6860) * _7023;
                                                                                            if (!(_7024 <= 0.0))
                                                                                            {
                                                                                                _3985 += (max(((((_6765[0] * _6764.x) + (_6765[1] * _6764.y)) + (_6765[2] * _6764.z)) + (_6765[3] * _6764.w)) / vec3(_7023), vec3(0.0)) * _7024);
                                                                                                _6753 += _7024;
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                if (_6822_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _6752++;
                                                                continue;
                                                            }
                                                            _6749++;
                                                            _6750 = _6753;
                                                            continue;
                                                        }
                                                        if (_6750 <= 0.0)
                                                        {
                                                            _3985 = vec3(0.0);
                                                            _6746 = false;
                                                        }
                                                        else
                                                        {
                                                            _3985 /= vec3(_6750);
                                                            _6746 = true;
                                                        }
                                                    }
                                                }
                                                _3973 = _6746;
                                            }
                                            else
                                            {
                                                _3973 = false;
                                            }
                                            if (_3973)
                                            {
                                                vec3 _4192 = _3985 * Globals.uBounceScale;
                                                float _7611 = max(_4192.x, max(_4192.y, _4192.z));
                                                if (_7611 > Globals.uMaxRayIntensity)
                                                {
                                                    _7604 = _4192 * (Globals.uMaxRayIntensity / _7611);
                                                }
                                                else
                                                {
                                                    _7604 = _4192;
                                                }
                                                _7990 = _7604;
                                                _7991 = _3983;
                                                _7994 = true;
                                                _3971 = 2;
                                                _3972 = _4192;
                                                _3975 = _3983;
                                            }
                                            else
                                            {
                                                {
                                                    _3981 = vec2(0.0);
                                                    float _3982 = 1000000000.0;
                                                    if (Globals.uLookupBuckets <= 0)
                                                    {
                                                        _7235 = false;
                                                    }
                                                    else
                                                    {
                                                        ivec3 _7276 = ivec3(floor((_3976 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                                        int _7488 = int((((uint(_7276.x) * 2376512323u) ^ (uint(_7276.y) * 3625334849u)) ^ (uint(_7276.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                                        uvec2 _7281 = uvec2(textureSize(_8223, 0));
                                                        vec2 _7288 = vec2(float(_7281.x), float(_7281.y));
                                                        bool _7238 = false;
                                                        bool _7239 = false;
                                                        int _7240 = 0;
                                                        for (;;)
                                                        {
                                                            if (_7240 <= uCells._member0[Globals.uLookupBuckets].y)
                                                            {
                                                                _7241 = !_7238;
                                                            }
                                                            else
                                                            {
                                                                _7241 = false;
                                                            }
                                                            if (!_7241)
                                                            {
                                                                break;
                                                            }
                                                            bool _7308 = _7240 == 0;
                                                            if (_7308)
                                                            {
                                                                _7242 = uCells._member0[_7488];
                                                            }
                                                            else
                                                            {
                                                                int _7493 = uCells._member0[Globals.uLookupBuckets].x + ((_7240 - 1) * 6);
                                                                float _7509 = intBitsToFloat(uCellPages_1._member0[_7493 + 3]);
                                                                vec3 _7511 = _3976 - vec3(intBitsToFloat(uCellPages_1._member0[_7493]), intBitsToFloat(uCellPages_1._member0[_7493 + 1]), intBitsToFloat(uCellPages_1._member0[_7493 + 2]));
                                                                if (dot(_7511, _7511) > (_7509 * _7509))
                                                                {
                                                                    _7489 = ivec2(0);
                                                                }
                                                                else
                                                                {
                                                                    _7489 = ivec2(uCellPages_1._member0[_7493 + 4], uCellPages_1._member0[_7493 + 5]);
                                                                }
                                                                _7242 = _7489;
                                                            }
                                                            bool _7243 = _7238;
                                                            bool _7244 = _7239;
                                                            int _7245 = 0;
                                                            for (;;)
                                                            {
                                                                bool _7320_ladder_break = false;
                                                                {
                                                                    if (_7245 < _7242.y)
                                                                    {
                                                                        _7246 = !_7243;
                                                                    }
                                                                    else
                                                                    {
                                                                        _7246 = false;
                                                                    }
                                                                    if (!_7246)
                                                                    {
                                                                        _7320_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        int _7337 = _7242.x + _7245;
                                                                        int _7340 = uCellPages_1._member0[_7337] * 10;
                                                                        if (!((uPages._member0[_7340 + 5].w > 0.5) == _7308))
                                                                        {
                                                                            int _7349 = _7340 + 9;
                                                                            vec3 _7353 = _3976 - uPages._member0[_7349].xyz;
                                                                            if (!(dot(_7353, _7353) > (uPages._member0[_7349].w * uPages._member0[_7349].w)))
                                                                            {
                                                                                vec3 _7360 = -_4234;
                                                                                int _7527 = uCellPages_1._member0[_7337] * 10;
                                                                                vec4 _7253 = uPages._member0[_7527];
                                                                                vec4 _7254 = uPages._member0[_7527 + 1];
                                                                                int _7533 = _7527 + 2;
                                                                                int _7536 = _7527 + 3;
                                                                                int _7539 = _7527 + 4;
                                                                                int _7545 = _7527 + 6;
                                                                                int _7548 = _7527 + 7;
                                                                                int _7551 = _7527 + 8;
                                                                                vec3 _7558 = _3976 - vec3(uPages._member0[_7545].w, uPages._member0[_7548].w, uPages._member0[_7551].w);
                                                                                vec3 _7252 = vec3(dot(uPages._member0[_7545].xyz, _7360), dot(uPages._member0[_7548].xyz, _7360), dot(uPages._member0[_7551].xyz, _7360));
                                                                                vec3 _7571 = vec3(dot(uPages._member0[_7545].xyz, _7558), dot(uPages._member0[_7548].xyz, _7558), dot(uPages._member0[_7551].xyz, _7558)) - uPages._member0[_7533].xyz;
                                                                                vec2 _7581 = vec2(dot(_7571, uPages._member0[_7536].xyz), dot(_7571, uPages._member0[_7539].xyz)) / max(vec2(uPages._member0[_7533].w, uPages._member0[_7536].w), vec2(9.9999999747524270787835121154785e-07));
                                                                                vec2 _7247 = _7581;
                                                                                float _7249 = -dot(_7571, uPages._member0[_7527 + 5].xyz);
                                                                                float _7250 = uPages._member0[_7539].w;
                                                                                vec3 _7251 = uPages._member0[_7527 + 5].xyz;
                                                                                if (abs(_7581.x) > 1.0)
                                                                                {
                                                                                    _7255 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _7255 = abs(_7247.y) > 1.0;
                                                                                }
                                                                                if (!(_7255))
                                                                                {
                                                                                    if (dot(_4234, _4234) > 0.5)
                                                                                    {
                                                                                        _7256 = dot(_7251, _7252) < (-0.0500000007450580596923828125);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _7256 = false;
                                                                                    }
                                                                                    if (!(_7256))
                                                                                    {
                                                                                        if (_7249 < (-0.25))
                                                                                        {
                                                                                            _7257 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _7257 = _7249 > (_7250 + 0.25);
                                                                                        }
                                                                                        if (!(_7257))
                                                                                        {
                                                                                            vec2 _7404 = (_7247 * 0.5) + vec2(0.5);
                                                                                            vec2 _7411 = (_7254.xy + (_7404 * _7254.zw)) / _7288;
                                                                                            if (!(textureLod(_8225, _7411, 0.0).w < 0.5))
                                                                                            {
                                                                                                float _7431 = abs((textureLod(_8227, _7411, 0.0).x * _7250) - _7249);
                                                                                                if (_7431 < _3982)
                                                                                                {
                                                                                                    _3982 = _7431;
                                                                                                    _3981 = (_7253.xy + (_7404 * _7253.zw)) / Globals.uAtlasSize.xy;
                                                                                                    _7258 = _7431 < 0.0199999995529651641845703125;
                                                                                                    _7259 = true;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _7258 = _7243;
                                                                                                    _7259 = _7244;
                                                                                                }
                                                                                                _7243 = _7258;
                                                                                                _7244 = _7259;
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                if (_7320_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _7245++;
                                                                continue;
                                                            }
                                                            _7238 = _7243;
                                                            _7239 = _7244;
                                                            _7240++;
                                                            continue;
                                                        }
                                                        _7235 = _7239;
                                                    }
                                                }
                                                if (_7235)
                                                {
                                                    vec3 _4183 = textureLod(_8229, _3981, 0.0).xyz * Globals.uBounceScale;
                                                    float _7593 = max(_4183.x, max(_4183.y, _4183.z));
                                                    if (_7593 > Globals.uMaxRayIntensity)
                                                    {
                                                        _7586 = _4183 * (Globals.uMaxRayIntensity / _7593);
                                                    }
                                                    else
                                                    {
                                                        _7586 = _4183;
                                                    }
                                                    _7990 = _7586;
                                                    _7991 = _3983;
                                                    _7994 = true;
                                                    _3971 = 2;
                                                    _3972 = _4183;
                                                    _3975 = _3983;
                                                }
                                                else
                                                {
                                                    _7993 += _3983;
                                                    _7996 = true;
                                                    _3975 = 0.0;
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        if (_4234.z >= 0.0)
                                        {
                                            {
                                                if (Globals.uSkyShValid == 0)
                                                {
                                                    _5648 = Globals.uSkyColour;
                                                }
                                                else
                                                {
                                                    vec4 _5659 = vec4(_4234, 1.0);
                                                    vec4 _5662 = _5659.xyzz * _5659.yzzx;
                                                    float _5688 = _4234.x;
                                                    float _5690 = _4234.y;
                                                    _5648 = max(vec3(0.0), (vec3(dot(Globals.uSkySh.data[0], _5659), dot(Globals.uSkySh.data[1], _5659), dot(Globals.uSkySh.data[2], _5659)) + vec3(dot(Globals.uSkySh.data[3], _5662), dot(Globals.uSkySh.data[4], _5662), dot(Globals.uSkySh.data[5], _5662))) + (Globals.uSkySh.data[6].xyz * ((_5688 * _5688) - (_5690 * _5690))));
                                                }
                                            }
                                            _3972 = _5648;
                                        }
                                        else
                                        {
                                            {
                                                if (Globals.uSkyShValid == 0)
                                                {
                                                    _5596 = Globals.uSkyColour;
                                                }
                                                else
                                                {
                                                    vec4 _5607 = vec4(vec3(0.0, 0.0, 1.0), 1.0);
                                                    vec4 _5610 = _5607.xyzz * _5607.yzzx;
                                                    _5596 = max(vec3(0.0), vec3(dot(Globals.uSkySh.data[0], _5607), dot(Globals.uSkySh.data[1], _5607), dot(Globals.uSkySh.data[2], _5607)) + vec3(dot(Globals.uSkySh.data[3], _5610), dot(Globals.uSkySh.data[4], _5610), dot(Globals.uSkySh.data[5], _5610)));
                                                }
                                            }
                                            _3972 = (_5596 + Globals.uGroundSun) * 0.25;
                                        }
                                        float _5706 = max(_3972.x, max(_3972.y, _3972.z));
                                        if (_5706 > Globals.uMaxRayIntensity)
                                        {
                                            _5699 = _3972 * (Globals.uMaxRayIntensity / _5706);
                                        }
                                        else
                                        {
                                            _5699 = _3972;
                                        }
                                        _7992 = _5699;
                                        _7995 = true;
                                        _3971 = 3;
                                        _3975 = 1.0;
                                    }
                                }
                            }
                            else
                            {
                                _3975 = 1.0;
                            }
                            if (Globals.uDebugSource != 0)
                            {
                                _3973 = _3971 != Globals.uDebugSource;
                            }
                            else
                            {
                                _3973 = false;
                            }
                            if (_3973)
                            {
                                _3972 = vec3(0.0);
                            }
                            float _7629 = max(_3972.x, max(_3972.y, _3972.z));
                            if (_7629 > Globals.uMaxRayIntensity)
                            {
                                _7622 = _3972 * (Globals.uMaxRayIntensity / _7629);
                            }
                            else
                            {
                                _7622 = _3972;
                            }
                            vec3 _8147 = _7622;
                            float _8148 = _3975;
                            vec3 _8149 = _7990;
                            float _8150 = _7991;
                            vec3 _8151 = _7992;
                            float _8152 = _7993;
                            bool _8154 = _7995;
                            bool _8155 = _7996;
                            if (_7994)
                            {
                                _8121 += (_8149 * _8150);
                                _8122 += _8150;
                            }
                            if (_8155)
                            {
                                _8125 += _8152;
                            }
                            if (_8154)
                            {
                                _8123 += _8151;
                                _8124 += 1.0;
                            }
                            _8119 += (_8147 * _8148);
                            _8120 += _8148;
                            _3859++;
                            continue;
                        }
                        bool _7688;
                        if (_8125 > 0.0)
                        {
                            if (Globals.uDebugSource == 0)
                            {
                                _7688 = true;
                            }
                            else
                            {
                                _7688 = Globals.uDebugSource == 2;
                            }
                        }
                        else
                        {
                            _7688 = false;
                        }
                        vec3 _7689;
                        float _7690;
                        if (_7688)
                        {
                            if (_8122 > 0.0)
                            {
                                _7689 = _8121 / vec3(_8122);
                            }
                            else
                            {
                                if (_8124 > 0.0)
                                {
                                    _7689 = _8123 / vec3(_8124);
                                }
                                else
                                {
                                    vec3 _7749;
                                    {
                                        if (Globals.uSkyShValid == 0)
                                        {
                                            _7749 = Globals.uSkyColour;
                                        }
                                        else
                                        {
                                            vec4 _7760 = vec4(vec3(0.0, 0.0, 1.0), 1.0);
                                            vec4 _7763 = _7760.xyzz * _7760.yzzx;
                                            _7749 = max(vec3(0.0), vec3(dot(Globals.uSkySh.data[0], _7760), dot(Globals.uSkySh.data[1], _7760), dot(Globals.uSkySh.data[2], _7760)) + vec3(dot(Globals.uSkySh.data[3], _7763), dot(Globals.uSkySh.data[4], _7763), dot(Globals.uSkySh.data[5], _7763)));
                                        }
                                    }
                                    _7689 = _7749;
                                }
                                _7689 *= 0.25;
                            }
                            _7690 = _8120 + _8125;
                            _7689 = _8119 + (_7689 * _8125);
                        }
                        else
                        {
                            _7690 = _8120;
                            _7689 = _8119;
                        }
                        _3856 = max(_7689 * (3.1415927410125732421875 / max(_7690, 4.0)), vec3(0.0));
                    }
                }
                imageStore(uIndirect, ivec2(gl_GlobalInvocationID.xy), vec4(_3856, 1.0));
            }
        }
    }
}

