#version 430
layout(local_size_x = 4, local_size_y = 4, local_size_z = 16) in;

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

float _9552;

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
layout(binding = 5) uniform sampler2D _9557;
layout(binding = 6) uniform sampler2D _9559;
layout(binding = 7) uniform sampler2D _9562;
layout(binding = 8) uniform sampler2D _9564;
layout(binding = 3) uniform sampler3D _9566;
layout(binding = 9) uniform sampler2D _9569;
layout(binding = 0) uniform sampler2D _9572;
layout(binding = 1) uniform sampler2D _9574;
layout(binding = 2) uniform sampler2D _9576;
layout(binding = 4) uniform sampler2D _9578;
layout(binding = 10) uniform sampler2D _9581;

shared vec4 sRayRadiance[256];
shared vec4 sRaySurface[256];
shared vec4 sRayOpen[256];
shared float sRayUnplaced[256];

void main()
{
    bool _7598 = false;
    bool _7500 = false;
    bool _7402 = false;
    bool _7304 = false;
    bool _7206 = false;
    bool _7108 = false;
    bool _7010 = false;
    bool _5744 = false;
    bool _5634 = false;
    bool _5553 = false;
    {
        ivec2 probe = (ivec2(gl_WorkGroupID.xy) * ivec2(4)) + ivec2(gl_LocalInvocationID.xy);
        int ray = int(gl_LocalInvocationID.z);
        int slot = ((int(gl_LocalInvocationID.y) * 4) + int(gl_LocalInvocationID.x)) * 16;
        ivec2 grid = (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) + ivec2(Globals.uProbeStep - 1)) / ivec2(Globals.uProbeStep);
        bool inside;
        if (probe.x < grid.x)
        {
            inside = probe.y < grid.y;
        }
        else
        {
            inside = false;
        }
        vec3 world = vec3(0.0);
        vec3 viewPosition = vec3(0.0);
        vec3 worldNormal = vec3(0.0, 0.0, 1.0);
        bool onSurface;
        if (inside)
        {
            bool _4143;
            {
                world = vec3(0.0);
                viewPosition = vec3(0.0);
                worldNormal = vec3(0.0, 0.0, 1.0);
                uint _4215 = uint(Globals.uFrameIndex);
                uint _4216 = _4215 & 7u;
                vec2 _4172 = (vec2(min(((probe * ivec2(Globals.uProbeStep)) + min(ivec2(floor(((vec2(float(_4216), float((((_4215 & 1u) << uint(2)) | (_4215 & 2u)) | ((_4216 >> uint(2)) & 1u))) + vec2(0.5)) * vec2(0.125)) * float(Globals.uProbeStep))), ivec2(Globals.uProbeStep - 1))), (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) - ivec2(1)))) + vec2(0.5)) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                vec4 _4242 = textureLod(_9557, _4172, 0.0);
                float _4243 = _4242.x;
                if (_4243 <= 0.0)
                {
                    _4143 = false;
                }
                else
                {
                    float _4262 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * _4243)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                    vec2 _4265 = (_4172 * 2.0) - vec2(1.0);
                    vec3 _4277 = vec3((_4265.x * _4262) / Globals.uUnproject.x, ((-1.0) * (_4265.y * _4262)) / Globals.uUnproject.y, _4262);
                    viewPosition = _4277;
                    vec3 _4195 = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _4277.x)) + (Globals.uViewToWorld1 * _4277.y)) + (Globals.uViewToWorld2 * _4277.z);
                    world = _4195;
                    vec3 _4205 = normalize((textureLod(_9559, _4172, 0.0).xyz * 2.0) - vec3(1.0));
                    worldNormal = _4205;
                    vec3 _4279;
                    {
                        vec3 _4285 = -normalize(_4195 - Globals.uCameraToCache);
                        float _4286 = dot(_4205, _4285);
                        if (_4286 >= 0.0)
                        {
                            _4279 = _4205;
                        }
                        else
                        {
                            vec3 _4323;
                            {
                                vec2 _4337 = vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                                vec2 _4339 = vec2(_4337.x, 0.0);
                                vec2 _4340 = _4172 + _4339;
                                float _4422 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9557, _4340, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4425 = (_4340 * 2.0) - vec2(1.0);
                                vec3 _4437 = vec3((_4425.x * _4422) / Globals.uUnproject.x, ((-1.0) * (_4425.y * _4422)) / Globals.uUnproject.y, _4422);
                                vec2 _4344 = _4172 - _4339;
                                float _4459 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9557, _4344, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4462 = (_4344 * 2.0) - vec2(1.0);
                                vec3 _4474 = vec3((_4462.x * _4459) / Globals.uUnproject.x, ((-1.0) * (_4462.y * _4459)) / Globals.uUnproject.y, _4459);
                                vec2 _4349 = vec2(0.0, _4337.y);
                                vec2 _4350 = _4172 + _4349;
                                float _4496 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9557, _4350, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4499 = (_4350 * 2.0) - vec2(1.0);
                                vec3 _4511 = vec3((_4499.x * _4496) / Globals.uUnproject.x, ((-1.0) * (_4499.y * _4496)) / Globals.uUnproject.y, _4496);
                                vec2 _4354 = _4172 - _4349;
                                float _4533 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9557, _4354, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4536 = (_4354 * 2.0) - vec2(1.0);
                                vec3 _4548 = vec3((_4536.x * _4533) / Globals.uUnproject.x, ((-1.0) * (_4536.y * _4533)) / Globals.uUnproject.y, _4533);
                                vec3 _4324;
                                if (abs(_4437.z - _4277.z) < abs(_4277.z - _4474.z))
                                {
                                    _4324 = _4437 - _4277;
                                }
                                else
                                {
                                    _4324 = _4277 - _4474;
                                }
                                vec3 _4325;
                                if (abs(_4511.z - _4277.z) < abs(_4277.z - _4548.z))
                                {
                                    _4325 = _4511 - _4277;
                                }
                                else
                                {
                                    _4325 = _4277 - _4548;
                                }
                                vec3 _4383 = _4324;
                                vec3 _4385 = cross(_4383, _4325);
                                float _4386 = dot(_4385, _4385);
                                if (_4386 <= 9.9999996826552253889678874634872e-21)
                                {
                                    _4323 = vec3(0.0);
                                }
                                else
                                {
                                    vec3 _4391 = _4385 * inversesqrt(_4386);
                                    if (dot(_4391, _4277) > 0.0)
                                    {
                                        _4324 = -_4391;
                                    }
                                    else
                                    {
                                        _4324 = _4391;
                                    }
                                    _4323 = _4324;
                                }
                            }
                            vec3 _4304 = ((Globals.uViewToWorld0 * _4323.x) + (Globals.uViewToWorld1 * _4323.y)) + (Globals.uViewToWorld2 * _4323.z);
                            bool _4280;
                            if (dot(_4304, _4304) < 0.5)
                            {
                                _4280 = true;
                            }
                            else
                            {
                                _4280 = dot(_4205, _4304) <= 0.0;
                            }
                            if (_4280)
                            {
                                _4279 = -_4205;
                            }
                            else
                            {
                                _4279 = normalize(_4205 - (_4285 * (2.0 * _4286)));
                            }
                        }
                    }
                    worldNormal = _4279;
                    _4143 = true;
                }
            }
            onSurface = _4143;
        }
        else
        {
            onSurface = false;
        }
        bool gathers;
        vec3 _9435;
        vec3 _9436;
        vec3 _9520;
        vec3 _9521;
        vec3 _9522;
        if (onSurface)
        {
            vec3 _9400;
            vec3 _9401;
            vec3 _9402;
            {
                vec3 _9415 = worldNormal;
                if (worldNormal.z < (-0.99999988079071044921875))
                {
                    _9400 = vec3(0.0, -1.0, 0.0);
                    _9401 = vec3(-1.0, 0.0, 0.0);
                    _9402 = _9415;
                }
                else
                {
                    float _4582 = 1.0 / (1.0 + worldNormal.z);
                    float _4584 = -worldNormal.x;
                    float _4587 = (_4584 * worldNormal.y) * _4582;
                    _9400 = vec3(1.0 - ((worldNormal.x * worldNormal.x) * _4582), _4587, _4584);
                    _9401 = vec3(_4587, 1.0 - ((worldNormal.y * worldNormal.y) * _4582), -worldNormal.y);
                    _9402 = _9415;
                }
            }
            _9520 = _9400;
            _9521 = _9401;
            _9522 = _9402;
            _9435 = vec3(dot(Globals.uViewToWorld0, worldNormal), dot(Globals.uViewToWorld1, worldNormal), dot(Globals.uViewToWorld2, worldNormal));
            _9436 = world;
            bool _4549;
            if (Globals.uShadowLevels > 0)
            {
                _4549 = Globals.uLookupBuckets > 0;
            }
            else
            {
                _4549 = false;
            }
            gathers = _4549;
        }
        else
        {
            gathers = false;
        }
        float _21;
        if (gathers)
        {
            vec2 _4615;
            {
                if (Globals.uFrameIndex <= 0)
                {
                    _4615 = vec2(0.5);
                }
                else
                {
                    float _4630 = float(((uint(probe.x) * 73856093u) ^ (uint(probe.y) * 19349663u)) & 65535u);
                    uint _4633 = uint(Globals.uFrameIndex & 65535);
                    uint _4650 = (_4633 << 16u) | (_4633 >> 16u);
                    uint _4655 = ((_4650 & 1431655765u) << 1u) | ((_4650 & 2863311530u) >> 1u);
                    uint _4660 = ((_4655 & 858993459u) << 2u) | ((_4655 & 3435973836u) >> 2u);
                    uint _4665 = ((_4660 & 252645135u) << 4u) | ((_4660 & 4042322160u) >> 4u);
                    _4615 = fract(vec2(fract(float(_4633) * 0.61803400516510009765625), float(((_4665 & 16711935u) << 8u) | ((_4665 & 4278255360u) >> 8u)) * 2.3283064365386962890625e-10) + vec2(_4630 * 1.52587890625e-05, fract(_4630 * 2.4689239580766297876834869384766e-05)));
                }
            }
            vec3 _9349 = vec3(0.0);
            float _9350 = 0.0;
            vec3 _9351 = vec3(0.0);
            float _9352 = 0.0;
            bool _9353 = false;
            bool _9354 = false;
            bool _9355 = false;
            vec2 _4713 = (vec2(float(ray - 4 * (ray / 4)), float(ray / 4)) + _4615) * vec2(0.25);
            float _4715 = 6.283185482025146484375 * _4713.x;
            float _4717 = sqrt(_4713.y);
            float _4721 = sqrt(max(0.0, 1.0 - (_4717 * _4717)));
            vec3 _4938 = ((_9520 * (_4721 * cos(_4715))) + (_9521 * (_4721 * sin(_4715)))) + (_9522 * _4717);
            int _4675;
            vec3 _4676;
            bool _4677;
            if (Globals.uScreenTraceSteps > 0)
            {
                vec3 _4950 = vec3(dot(Globals.uViewToWorld0, _4938), dot(Globals.uViewToWorld1, _4938), dot(Globals.uViewToWorld2, _4938));
                vec3 _4678;
                bool _4952;
                {
                    _4678 = vec3(0.0);
                    bool _4953;
                    if (Globals.uScreenTraceSteps <= 0)
                    {
                        _4953 = true;
                    }
                    else
                    {
                        _4953 = _4950.z == 0.0;
                    }
                    if (_4953)
                    {
                        _4952 = false;
                    }
                    else
                    {
                        vec3 _4976 = viewPosition + (_9435 * 0.0199999995529651641845703125);
                        vec3 _4980 = _4976 + (_4950 * Globals.uScreenTraceDistance);
                        vec3 _4954;
                        if (_4980.z < (Globals.uUnproject.z + 0.00999999977648258209228515625))
                        {
                            _4954 = _4976 + (_4950 * (((Globals.uUnproject.z + 0.00999999977648258209228515625) - _4976.z) / _4950.z));
                        }
                        else
                        {
                            _4954 = _4980;
                        }
                        if (_4954.z <= Globals.uUnproject.z)
                        {
                            _4952 = false;
                        }
                        else
                        {
                            float _5343 = _4976.z;
                            vec2 _5354 = (vec2((_4976.x * Globals.uUnproject.x) / _5343, ((-1.0) * (_4976.y * Globals.uUnproject.y)) / _5343) * 0.5) + vec2(0.5);
                            vec2 _5009 = ((vec2((_4954.x * Globals.uUnproject.x) / _4954.z, ((-1.0) * (_4954.y * Globals.uUnproject.y)) / _4954.z) * 0.5) + vec2(0.5)) - _5354;
                            int _5024 = int(clamp(length(_5009 / (vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight)))), 1.0, float(Globals.uScreenTraceSteps)));
                            float _5026 = 1.0 / float(_5024);
                            float _5043 = fract(52.98291778564453125 * fract(dot((_5354 * vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight))) + vec2(5.588237762451171875 * float(Globals.uFrameIndex & 63)), vec2(0.067110560834407806396484375, 0.005837149918079376220703125))));
                            float _4955 = 0.0;
                            int _4956 = 1;
                            float _4957;
                            bool _4958;
                            for (;;)
                            {
                                if (!(_4956 <= 256))
                                {
                                    _4957 = -1.0;
                                    break;
                                }
                                if (_4956 > _5024)
                                {
                                    _4957 = -1.0;
                                    break;
                                }
                                float _5060 = _5026 * (float(_4956) + _5043);
                                if (_5060 > 1.0)
                                {
                                    _4957 = -1.0;
                                    break;
                                }
                                vec2 _5065 = _5354 + (_5009 * _5060);
                                if (any(lessThan(_5065, vec2(0.0))))
                                {
                                    _4953 = true;
                                }
                                else
                                {
                                    _4953 = any(greaterThan(_5065, vec2(1.0)));
                                }
                                if (_4953)
                                {
                                    _4957 = -1.0;
                                    break;
                                }
                                float _5076 = _4976.z;
                                float _5395 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9557, _5065, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _5398 = (_5065 * 2.0) - vec2(1.0);
                                vec3 _5410 = vec3(_9552, _9552, _5395);
                                float _5084 = _5410.z;
                                float _5085 = (1.0 / mix(1.0 / _5076, 1.0 / _4954.z, _5060)) - _5084;
                                if (_5085 > 0.0)
                                {
                                    _4958 = _5085 < (Globals.uScreenThickness + (_5084 * 0.0199999995529651641845703125));
                                }
                                else
                                {
                                    _4958 = false;
                                }
                                if (_4958)
                                {
                                    _4957 = _4955;
                                    float _4959 = _5060;
                                    int _4960 = 0;
                                    for (;;)
                                    {
                                        if (!(_4960 < 4))
                                        {
                                            break;
                                        }
                                        float _5107 = _4959;
                                        float _5109 = (_4957 + _5107) * 0.5;
                                        vec2 _5115 = _5354 + (_5009 * _5109);
                                        float _5432 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9557, _5115, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                        vec2 _5435 = (_5115 * 2.0) - vec2(1.0);
                                        if (((1.0 / mix(1.0 / _5076, 1.0 / _4954.z, _5109)) - vec3(_9552, _9552, _5432).z) > 0.0)
                                        {
                                            _4959 = _5109;
                                        }
                                        else
                                        {
                                            _4957 = _5109;
                                        }
                                        _4960++;
                                        continue;
                                    }
                                    _4957 = _4959;
                                    break;
                                }
                                _4955 = _5060;
                                _4956++;
                                continue;
                            }
                            if (_4957 <= 0.0)
                            {
                                _4952 = false;
                            }
                            else
                            {
                                vec2 _5145 = _5354 + (_5009 * _4957);
                                vec3 _5154 = (textureLod(_9559, _5145, 0.0).xyz * 2.0) - vec3(1.0);
                                vec3 _5459 = vec3(dot(Globals.uViewToWorld0, _5154), dot(Globals.uViewToWorld1, _5154), dot(Globals.uViewToWorld2, _5154));
                                if (dot(_5459, _4950) >= 0.0)
                                {
                                    _4952 = false;
                                }
                                else
                                {
                                    float _5481 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9557, _5145, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                    vec2 _5484 = (_5145 * 2.0) - vec2(1.0);
                                    vec3 _5496 = vec3((_5484.x * _5481) / Globals.uUnproject.x, ((-1.0) * (_5484.y * _5481)) / Globals.uUnproject.y, _5481);
                                    vec3 _5179 = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _5496.x)) + (Globals.uViewToWorld1 * _5496.y)) + (Globals.uViewToWorld2 * _5496.z);
                                    float _5182 = _5179.x;
                                    float _5190 = _5179.y;
                                    float _5198 = _5179.z;
                                    vec3 _5203 = ((Globals.uColourWorldToView0 * (_5182 - Globals.uColourCameraToCache.x)) + (Globals.uColourWorldToView1 * (_5190 - Globals.uColourCameraToCache.y))) + (Globals.uColourWorldToView2 * (_5198 - Globals.uColourCameraToCache.z));
                                    if (Globals.uHasHistory == 0)
                                    {
                                        _4953 = true;
                                    }
                                    else
                                    {
                                        _4953 = _5203.z <= Globals.uUnproject.z;
                                    }
                                    if (_4953)
                                    {
                                        _4952 = false;
                                    }
                                    else
                                    {
                                        float _5504 = _5203.z;
                                        vec2 _5515 = (vec2((_5203.x * Globals.uUnproject.x) / _5504, ((-1.0) * (_5203.y * Globals.uUnproject.y)) / _5504) * 0.5) + vec2(0.5);
                                        if (any(lessThan(_5515, vec2(0.0))))
                                        {
                                            _4953 = true;
                                        }
                                        else
                                        {
                                            _4953 = any(greaterThan(_5515, vec2(1.0)));
                                        }
                                        if (_4953)
                                        {
                                            _4952 = false;
                                        }
                                        else
                                        {
                                            vec3 _5248 = ((Globals.uPrevWorldToView0 * (_5182 - Globals.uPrevCameraToCache.x)) + (Globals.uPrevWorldToView1 * (_5190 - Globals.uPrevCameraToCache.y))) + (Globals.uPrevWorldToView2 * (_5198 - Globals.uPrevCameraToCache.z));
                                            float _5249 = _5248.z;
                                            if (_5249 <= Globals.uUnproject.z)
                                            {
                                                _4952 = false;
                                            }
                                            else
                                            {
                                                float _5523 = _5248.z;
                                                vec4 _5282 = texelFetch(_9562, ivec3(clamp(ivec2(((vec2((_5248.x * Globals.uUnproject.x) / _5523, ((-1.0) * (_5248.y * Globals.uUnproject.y)) / _5523) * 0.5) + vec2(0.5)) * vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight))) / ivec2(Globals.uProbeStep), ivec2(0), ((ivec2(Globals.uScreenWidth, Globals.uScreenHeight) + ivec2(Globals.uProbeStep - 1)) / ivec2(Globals.uProbeStep)) - ivec2(1)), 0).xy, 0);
                                                if (_5282.w <= 0.0)
                                                {
                                                    _4953 = true;
                                                }
                                                else
                                                {
                                                    _4953 = abs(dot((_5282.xyz + Globals.uPrevCameraToCache) - _5179, normalize(((Globals.uViewToWorld0 * _5459.x) + (Globals.uViewToWorld1 * _5459.y)) + (Globals.uViewToWorld2 * _5459.z)))) > max(0.100000001490116119384765625, 2.0 * (((2.0 * _5249) * float(Globals.uProbeStep)) / (Globals.uUnproject.y * float(Globals.uScreenHeight))));
                                                }
                                                if (_4953)
                                                {
                                                    _4952 = false;
                                                }
                                                else
                                                {
                                                    vec4 _5326 = textureLod(_9564, _5515, 0.0);
                                                    if (_5326.w < 0.5)
                                                    {
                                                        _4952 = false;
                                                    }
                                                    else
                                                    {
                                                        vec3 _5332 = _5326.xyz;
                                                        float _5542 = max(_5326.x, max(_5326.y, _5326.z));
                                                        vec3 _5535;
                                                        if (_5542 > Globals.uMaxRayIntensity)
                                                        {
                                                            _5535 = _5332 * (Globals.uMaxRayIntensity / _5542);
                                                        }
                                                        else
                                                        {
                                                            _5535 = _5332;
                                                        }
                                                        _4678 = _5535;
                                                        _4952 = true;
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
                if (_4952)
                {
                    _4675 = 1;
                    _4676 = _4678;
                }
                else
                {
                    _4675 = 0;
                    _4676 = vec3(0.0);
                }
                _4677 = _4952;
            }
            else
            {
                _4677 = false;
                _4675 = 0;
                _4676 = vec3(0.0);
            }
            float _4679;
            if (!_4677)
            {
                _5553 = false;
                vec3 _4680;
                float _5554;
                {
                    _4680 = _9436;
                    if (Globals.uShadowLevels <= 0)
                    {
                        _5553 = true;
                        _5554 = 1.0;
                    }
                    else
                    {
                        vec3 _5577 = _9436 + ((worldNormal * Globals.uClipmapOrigin.data[0].w) * 1.5);
                        float _5588 = (Globals.uClipmapOrigin.data[0].w * float(Globals.uShadowResolution)) * float(1 << (Globals.uShadowLevels - 1));
                        int _5555 = 0;
                        float _5556 = 0.0;
                        bool _5557;
                        bool _5558;
                        float _5560;
                        float _5635;
                        bool _5637;
                        for (;;)
                        {
                            if (_5555 < 64)
                            {
                                _5557 = _5556 < _5588;
                            }
                            else
                            {
                                _5557 = false;
                            }
                            if (!_5557)
                            {
                                break;
                            }
                            vec3 _5605 = _5577 + (_4938 * _5556);
                            _5634 = false;
                            {
                                _5558 = false;
                                _5560 = Globals.uClipmapOrigin.data[0].w;
                                int _5636 = 0;
                                for (;;)
                                {
                                    bool _5648_ladder_break = false;
                                    {
                                        if (!(_5636 < Globals.uShadowLevels))
                                        {
                                            _5648_ladder_break = true;
                                        }
                                        else
                                        {
                                            vec3 _5663 = (_5605 - Globals.uClipmapOrigin.data[_5636].xyz) / vec3(Globals.uClipmapOrigin.data[_5636].w);
                                            if (any(lessThan(_5663, vec3(0.5))))
                                            {
                                                _5637 = true;
                                            }
                                            else
                                            {
                                                _5637 = any(greaterThan(_5663, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                            }
                                            if (!(_5637))
                                            {
                                                _5558 = true;
                                                _5560 = Globals.uClipmapOrigin.data[_5636].w;
                                                _5634 = true;
                                                _5635 = ((textureLod(_9566, vec3(_5663.x / float(Globals.uShadowResolution), _5663.y / float(Globals.uShadowResolution), ((float(_5636) * float(Globals.uShadowResolution)) + _5663.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_5636];
                                                _5648_ladder_break = true;
                                            }
                                        }
                                    }
                                    if (_5648_ladder_break)
                                    {
                                        break;
                                    }
                                    _5636++;
                                    continue;
                                }
                                if (!(_5634))
                                {
                                    _5634 = true;
                                    _5635 = 1000000.0;
                                }
                            }
                            if (!_5558)
                            {
                                _5553 = true;
                                _5554 = 1.0;
                                break;
                            }
                            float _5739 = (0.5 * _5560) * clamp(_5556 / max(2.0 * _5560, 9.9999999747524270787835121154785e-07), 0.0, 1.0);
                            float _5561 = max((_5556 + _5635) - _5739, 0.0);
                            if (_5635 < _5739)
                            {
                                _4680 = _5577 + (_4938 * _5561);
                                _5553 = true;
                                _5554 = 0.0;
                                break;
                            }
                            _5555++;
                            _5556 += max(_5635, _5560 * 0.25);
                            continue;
                        }
                        if (!(_5553))
                        {
                            _5553 = true;
                            _5554 = 1.0;
                        }
                    }
                }
                bool _4746 = _5554 <= 0.5;
                vec3 _4748 = world + (worldNormal * 0.100000001490116119384765625);
                float _4681;
                if (_4746)
                {
                    _4681 = length(_4680 - world);
                }
                else
                {
                    _4681 = 1000000015047466219876688855040.0;
                }
                vec3 _4757 = _4748 + Globals.uTraceOrigin;
                _5744 = false;
                float _5745;
                {
                    bool _5746;
                    if (Globals.uTerrainMap0.w < 0.5)
                    {
                        _5746 = true;
                    }
                    else
                    {
                        _5746 = _4938.z > (-0.00999999977648258209228515625);
                    }
                    if (_5746)
                    {
                        _5746 = true;
                    }
                    else
                    {
                        _5746 = Globals.uTerrainMap0.z <= 0.0;
                    }
                    if (_5746)
                    {
                        _5744 = true;
                        _5745 = -1.0;
                    }
                    else
                    {
                        float _5775 = 0.5 / Globals.uTerrainMap0.z;
                        float _5747 = 0.0;
                        int _5748 = 1;
                        float _5867;
                        bool _5892;
                        float _5930;
                        float _5955;
                        bool _5980;
                        float _6018;
                        for (;;)
                        {
                            if (!(_5748 <= 64))
                            {
                                break;
                            }
                            float _5787 = min(float(_5748) * _5775, 32.0);
                            vec3 _5789 = _4757 + (_4938 * _5787);
                            float _9325 = Globals.uTerrainMap1.z;
                            float _9326 = Globals.uTerrainMap1.w;
                            vec2 _9327 = Globals.uTerrainMap1.xy;
                            ivec2 _5891 = ivec2(floor((_5789.xy - Globals.uTerrainMap0.xy) * Globals.uTerrainMap0.z));
                            if (Globals.uTerrainMap0.w > 0.5)
                            {
                                _5892 = _5891.x >= 0;
                            }
                            else
                            {
                                _5892 = false;
                            }
                            if (_5892)
                            {
                                _5892 = _5891.y >= 0;
                            }
                            else
                            {
                                _5892 = false;
                            }
                            if (_5892)
                            {
                                _5892 = _5891.x < int(_9327.x);
                            }
                            else
                            {
                                _5892 = false;
                            }
                            if (_5892)
                            {
                                _5892 = _5891.y < int(_9327.y);
                            }
                            else
                            {
                                _5892 = false;
                            }
                            if (_5892)
                            {
                                vec4 _5877 = texelFetch(_9569, ivec3(_5891, 0).xy, 0);
                                float _5942 = floor((_5877.z * 255.0) + 0.5) + (floor((_5877.y * 255.0) + 0.5) * 256.0);
                                if (_5942 < 0.5)
                                {
                                    _5930 = -1000000015047466219876688855040.0;
                                }
                                else
                                {
                                    _5930 = _9325 + ((_5942 - 1.0) * _9326);
                                }
                                _5867 = _5930;
                            }
                            else
                            {
                                _5867 = -1000000015047466219876688855040.0;
                            }
                            if (_5789.z <= _5867)
                            {
                                float _5750 = _5747;
                                float _5751 = _5787;
                                int _5752 = 0;
                                for (;;)
                                {
                                    if (!(_5752 < 4))
                                    {
                                        break;
                                    }
                                    float _5805 = _5751;
                                    float _5807 = (_5750 + _5805) * 0.5;
                                    vec3 _5809 = _4757 + (_4938 * _5807);
                                    float _9337 = Globals.uTerrainMap1.z;
                                    float _9338 = Globals.uTerrainMap1.w;
                                    vec2 _9339 = Globals.uTerrainMap1.xy;
                                    ivec2 _5979 = ivec2(floor((_5809.xy - Globals.uTerrainMap0.xy) * Globals.uTerrainMap0.z));
                                    if (Globals.uTerrainMap0.w > 0.5)
                                    {
                                        _5980 = _5979.x >= 0;
                                    }
                                    else
                                    {
                                        _5980 = false;
                                    }
                                    if (_5980)
                                    {
                                        _5980 = _5979.y >= 0;
                                    }
                                    else
                                    {
                                        _5980 = false;
                                    }
                                    if (_5980)
                                    {
                                        _5980 = _5979.x < int(_9339.x);
                                    }
                                    else
                                    {
                                        _5980 = false;
                                    }
                                    if (_5980)
                                    {
                                        _5980 = _5979.y < int(_9339.y);
                                    }
                                    else
                                    {
                                        _5980 = false;
                                    }
                                    if (_5980)
                                    {
                                        vec4 _5965 = texelFetch(_9569, ivec3(_5979, 0).xy, 0);
                                        float _6030 = floor((_5965.z * 255.0) + 0.5) + (floor((_5965.y * 255.0) + 0.5) * 256.0);
                                        if (_6030 < 0.5)
                                        {
                                            _6018 = -1000000015047466219876688855040.0;
                                        }
                                        else
                                        {
                                            _6018 = _9337 + ((_6030 - 1.0) * _9338);
                                        }
                                        _5955 = _6018;
                                    }
                                    else
                                    {
                                        _5955 = -1000000015047466219876688855040.0;
                                    }
                                    if (_5809.z <= _5955)
                                    {
                                        _5751 = _5807;
                                    }
                                    else
                                    {
                                        _5750 = _5807;
                                    }
                                    _5752++;
                                    continue;
                                }
                                _5744 = true;
                                _5745 = _5751;
                                break;
                            }
                            if (_5787 >= 32.0)
                            {
                                break;
                            }
                            if (_5787 >= _4681)
                            {
                                break;
                            }
                            _5747 = _5787;
                            _5748++;
                            continue;
                        }
                        if (!(_5744))
                        {
                            _5744 = true;
                            _5745 = -1.0;
                        }
                    }
                }
                bool _4682;
                if (_5745 >= 0.0)
                {
                    if (!_4746)
                    {
                        _4682 = true;
                    }
                    else
                    {
                        _4682 = _4681 > _5745;
                    }
                }
                else
                {
                    _4682 = false;
                }
                if (_4682)
                {
                    vec3 _4774 = _4748 + (_4938 * _5745);
                    float _4780 = 0.5 * Globals.uClipmapOrigin.data[0].w;
                    vec3 _4683;
                    bool _6048;
                    {
                        _4683 = vec3(0.0);
                        if (Globals.uLookupBuckets <= 0)
                        {
                            _6048 = false;
                        }
                        else
                        {
                            ivec3 _6087 = ivec3(floor((_4774 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                            int _6434 = int((((uint(_6087.x) * 2376512323u) ^ (uint(_6087.y) * 3625334849u)) ^ (uint(_6087.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                            uvec2 _6092 = uvec2(textureSize(_9572, 0));
                            vec2 _6099 = vec2(float(_6092.x), float(_6092.y));
                            int _6051 = 0;
                            float _6052 = 0.0;
                            ivec2 _6053;
                            bool _6064;
                            bool _6065;
                            vec3 _6067[4];
                            float _6070;
                            ivec2 _6435;
                            for (;;)
                            {
                                if (!(_6051 <= uCells._member0[Globals.uLookupBuckets].y))
                                {
                                    break;
                                }
                                bool _6113 = _6051 == 0;
                                if (_6113)
                                {
                                    _6053 = uCells._member0[_6434];
                                }
                                else
                                {
                                    int _6439 = uCells._member0[Globals.uLookupBuckets].x + ((_6051 - 1) * 6);
                                    float _6456 = intBitsToFloat(uCellPages_1._member0[_6439 + 3]) + _4780;
                                    vec3 _6457 = _4774 - vec3(intBitsToFloat(uCellPages_1._member0[_6439]), intBitsToFloat(uCellPages_1._member0[_6439 + 1]), intBitsToFloat(uCellPages_1._member0[_6439 + 2]));
                                    if (dot(_6457, _6457) > (_6456 * _6456))
                                    {
                                        _6435 = ivec2(0);
                                    }
                                    else
                                    {
                                        _6435 = ivec2(uCellPages_1._member0[_6439 + 4], uCellPages_1._member0[_6439 + 5]);
                                    }
                                    _6053 = _6435;
                                }
                                int _6054 = 0;
                                float _6055 = _6052;
                                for (;;)
                                {
                                    bool _6124_ladder_break = false;
                                    {
                                        if (!(_6054 < _6053.y))
                                        {
                                            _6124_ladder_break = true;
                                        }
                                        else
                                        {
                                            int _6135 = _6053.x + _6054;
                                            int _6138 = uCellPages_1._member0[_6135] * 10;
                                            if (!((uPages._member0[_6138 + 5].w > 0.5) == _6113))
                                            {
                                                int _6147 = _6138 + 9;
                                                vec3 _6151 = _4774 - uPages._member0[_6147].xyz;
                                                float _6153 = uPages._member0[_6147].w + _4780;
                                                if (!(dot(_6151, _6151) > (_6153 * _6153)))
                                                {
                                                    int _6473 = uCellPages_1._member0[_6135] * 10;
                                                    vec4 _6062 = uPages._member0[_6473];
                                                    vec4 _6063 = uPages._member0[_6473 + 1];
                                                    int _6479 = _6473 + 2;
                                                    int _6482 = _6473 + 3;
                                                    int _6485 = _6473 + 4;
                                                    int _6491 = _6473 + 6;
                                                    int _6494 = _6473 + 7;
                                                    int _6497 = _6473 + 8;
                                                    vec3 _6504 = _4774 - vec3(uPages._member0[_6491].w, uPages._member0[_6494].w, uPages._member0[_6497].w);
                                                    vec3 _6517 = vec3(dot(uPages._member0[_6491].xyz, _6504), dot(uPages._member0[_6494].xyz, _6504), dot(uPages._member0[_6497].xyz, _6504)) - uPages._member0[_6479].xyz;
                                                    vec2 _6521 = max(vec2(uPages._member0[_6479].w, uPages._member0[_6482].w), vec2(9.9999999747524270787835121154785e-07));
                                                    vec2 _6057 = _6521;
                                                    vec2 _6056 = vec2(dot(_6517, uPages._member0[_6482].xyz), dot(_6517, uPages._member0[_6485].xyz)) / _6521;
                                                    float _6058 = -dot(_6517, uPages._member0[_6473 + 5].xyz);
                                                    float _6059 = uPages._member0[_6485].w;
                                                    float _6162 = dot(uPages._member0[_6473 + 5].xyz, vec3(uPages._member0[_6491].z, uPages._member0[_6494].z, uPages._member0[_6497].z));
                                                    if (!(_6162 < 0.100000001490116119384765625))
                                                    {
                                                        float _6167 = Globals.uClipmapOrigin.data[0].w * 0.25;
                                                        vec2 _6170 = vec2(_6167) / _6057;
                                                        if (abs(_6056.x) > (1.0 + _6170.x))
                                                        {
                                                            _6064 = true;
                                                        }
                                                        else
                                                        {
                                                            _6064 = abs(_6056.y) > (1.0 + _6170.y);
                                                        }
                                                        if (!(_6064))
                                                        {
                                                            if (_6058 < (Globals.uClipmapOrigin.data[0].w * (-0.25)))
                                                            {
                                                                _6065 = true;
                                                            }
                                                            else
                                                            {
                                                                _6065 = _6058 > (_6059 + _6167);
                                                            }
                                                            if (!(_6065))
                                                            {
                                                                vec2 _6214 = (_6063.xy + (((clamp(_6056, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _6063.zw)) - vec2(0.5);
                                                                vec2 _6215 = floor(_6214);
                                                                vec2 _6216 = _6214 - _6215;
                                                                vec2 _6222 = _6062.zw / max(_6063.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                float _6226 = _6058 / max(_6059, 9.9999999747524270787835121154785e-07);
                                                                float _6230 = _4780 / max(0.5 * _6059, 9.9999999747524270787835121154785e-07);
                                                                vec4 _6066 = vec4(0.0);
                                                                int _6069 = 0;
                                                                for (;;)
                                                                {
                                                                    if (!(_6069 < 4))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _6245 = vec2(float(_6069 & 1), float(_6069 >> 1));
                                                                    vec2 _6248 = (_6215 + _6245) + vec2(0.5);
                                                                    vec2 _6249 = _6248 / _6099;
                                                                    if (textureLod(_9574, _6249, 0.0).w >= 0.5)
                                                                    {
                                                                        _6070 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _6070 = 0.0;
                                                                    }
                                                                    vec2 _6278 = mix(vec2(1.0) - _6216, _6216, _6245);
                                                                    _6066[_6069] = ((_6278.x * _6278.y) * _6070) * (1.0 - clamp((abs(_6226 - textureLod(_9576, _6249, 0.0).x) - _6230) / (0.25 * _6230), 0.0, 1.0));
                                                                    _6067[_6069] = textureLod(_9578, (floor(_6062.xy + ((_6248 - _6063.xy) * _6222)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                    _6069++;
                                                                    continue;
                                                                }
                                                                float _6325 = ((_6066.x + _6066.y) + _6066.z) + _6066.w;
                                                                float _6326 = (_6162 * _6162) * _6325;
                                                                if (!(_6326 <= 0.0))
                                                                {
                                                                    _4683 += (max(((((_6067[0] * _6066.x) + (_6067[1] * _6066.y)) + (_6067[2] * _6066.z)) + (_6067[3] * _6066.w)) / vec3(_6325), vec3(0.0)) * _6326);
                                                                    _6055 += _6326;
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (_6124_ladder_break)
                                    {
                                        break;
                                    }
                                    _6054++;
                                    continue;
                                }
                                _6051++;
                                _6052 = _6055;
                                continue;
                            }
                            if (_6052 <= 0.0)
                            {
                                _4683 = vec3(0.0);
                                _6048 = false;
                            }
                            else
                            {
                                _4683 /= vec3(_6052);
                                _6048 = true;
                            }
                        }
                    }
                    if (_6048)
                    {
                        vec3 _4786 = _4683 * Globals.uBounceScale;
                        float _6539 = max(_4786.x, max(_4786.y, _4786.z));
                        vec3 _6532;
                        if (_6539 > Globals.uMaxRayIntensity)
                        {
                            _6532 = _4786 * (Globals.uMaxRayIntensity / _6539);
                        }
                        else
                        {
                            _6532 = _4786;
                        }
                        _9349 = _6532;
                        _9350 = 1.0;
                        _9353 = true;
                        _4677 = true;
                        _4675 = 2;
                        _4676 = _4786;
                    }
                    _4682 = false;
                }
                else
                {
                    _4682 = _4746;
                }
                if (_4677)
                {
                    _4679 = 1.0;
                }
                else
                {
                    if (_4682)
                    {
                        float _4813 = 1.5 * Globals.uClipmapOrigin.data[0].w;
                        vec3 _4826 = world + Globals.uTraceOrigin;
                        bool _6673;
                        {
                            float _9223 = Globals.uShelterMap1.z;
                            float _9224 = Globals.uShelterMap1.w;
                            float _9225 = Globals.uShelterMap2.x;
                            float _9226 = Globals.uShelterMap2.y;
                            ivec2 _6738 = ivec2(floor((_4826.xy - Globals.uShelterMap0.xy) * Globals.uShelterMap0.z));
                            vec2 _9269 = Globals.uShelterMap1.xy;
                            bool _6739;
                            if (Globals.uShelterMap0.w > 0.5)
                            {
                                _6739 = _6738.x >= 0;
                            }
                            else
                            {
                                _6739 = false;
                            }
                            if (_6739)
                            {
                                _6739 = _6738.y >= 0;
                            }
                            else
                            {
                                _6739 = false;
                            }
                            if (_6739)
                            {
                                _6739 = _6738.x < int(_9269.x);
                            }
                            else
                            {
                                _6739 = false;
                            }
                            if (_6739)
                            {
                                _6739 = _6738.y < int(_9269.y);
                            }
                            else
                            {
                                _6739 = false;
                            }
                            if (!_6739)
                            {
                                _6673 = false;
                            }
                            else
                            {
                                vec4 _6722 = texelFetch(_9581, ivec3(_6738, 0).xy, 0);
                                float _9273 = _9223;
                                float _9274 = _9224;
                                float _6789 = floor((_6722.z * 255.0) + 0.5) + (floor((_6722.y * 255.0) + 0.5) * 256.0);
                                float _6777;
                                if (_6789 < 0.5)
                                {
                                    _6777 = -1000000015047466219876688855040.0;
                                }
                                else
                                {
                                    _6777 = _9273 + ((_6789 - 1.0) * _9274);
                                }
                                float _6725 = _4826.z;
                                float _9278 = _9226;
                                bool _6802;
                                if (_6777 > (_6725 + _9225))
                                {
                                    _6802 = _6777 < (_6725 + _9278);
                                }
                                else
                                {
                                    _6802 = false;
                                }
                                _6673 = _6802;
                            }
                        }
                        if (!_6673)
                        {
                            vec3 _4833 = _4680 + Globals.uTraceOrigin;
                            bool _6818;
                            {
                                float _9161 = Globals.uShelterMap1.z;
                                float _9162 = Globals.uShelterMap1.w;
                                float _9163 = Globals.uShelterMap2.x;
                                float _9164 = Globals.uShelterMap2.y;
                                ivec2 _6883 = ivec2(floor((_4833.xy - Globals.uShelterMap0.xy) * Globals.uShelterMap0.z));
                                vec2 _9209 = Globals.uShelterMap1.xy;
                                bool _6884;
                                if (Globals.uShelterMap0.w > 0.5)
                                {
                                    _6884 = _6883.x >= 0;
                                }
                                else
                                {
                                    _6884 = false;
                                }
                                if (_6884)
                                {
                                    _6884 = _6883.y >= 0;
                                }
                                else
                                {
                                    _6884 = false;
                                }
                                if (_6884)
                                {
                                    _6884 = _6883.x < int(_9209.x);
                                }
                                else
                                {
                                    _6884 = false;
                                }
                                if (_6884)
                                {
                                    _6884 = _6883.y < int(_9209.y);
                                }
                                else
                                {
                                    _6884 = false;
                                }
                                if (!_6884)
                                {
                                    _6818 = false;
                                }
                                else
                                {
                                    vec4 _6867 = texelFetch(_9581, ivec3(_6883, 0).xy, 0);
                                    float _9213 = _9161;
                                    float _9214 = _9162;
                                    float _6934 = floor((_6867.z * 255.0) + 0.5) + (floor((_6867.y * 255.0) + 0.5) * 256.0);
                                    float _6922;
                                    if (_6934 < 0.5)
                                    {
                                        _6922 = -1000000015047466219876688855040.0;
                                    }
                                    else
                                    {
                                        _6922 = _9213 + ((_6934 - 1.0) * _9214);
                                    }
                                    float _6870 = _4833.z;
                                    float _9218 = _9164;
                                    bool _6947;
                                    if (_6922 > (_6870 + _9163))
                                    {
                                        _6947 = _6922 < (_6870 + _9218);
                                    }
                                    else
                                    {
                                        _6947 = false;
                                    }
                                    _6818 = _6947;
                                }
                            }
                            _4677 = _6818;
                        }
                        else
                        {
                            _4677 = false;
                        }
                        float _4687;
                        if (_4677)
                        {
                            _9352 += 1.0;
                            _9355 = true;
                            _4687 = 0.0;
                        }
                        else
                        {
                            _4687 = smoothstep(_4813, 2.0 * Globals.uClipmapOrigin.data[0].w, length(_4680 - world)) * smoothstep(0.75 * Globals.uClipmapOrigin.data[0].w, _4813, dot(_4680 - world, worldNormal));
                        }
                        vec3 _4688;
                        if (_4687 > 0.0)
                        {
                            vec3 _6963;
                            {
                                _7010 = false;
                                bool _6964;
                                float _6966;
                                {
                                    _6964 = false;
                                    _6966 = Globals.uClipmapOrigin.data[0].w;
                                    int _7012 = 0;
                                    bool _7013;
                                    for (;;)
                                    {
                                        bool _7024_ladder_break = false;
                                        {
                                            if (!(_7012 < Globals.uShadowLevels))
                                            {
                                                _7024_ladder_break = true;
                                            }
                                            else
                                            {
                                                vec3 _7039 = (_4680 - Globals.uClipmapOrigin.data[_7012].xyz) / vec3(Globals.uClipmapOrigin.data[_7012].w);
                                                if (any(lessThan(_7039, vec3(0.5))))
                                                {
                                                    _7013 = true;
                                                }
                                                else
                                                {
                                                    _7013 = any(greaterThan(_7039, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                }
                                                if (!(_7013))
                                                {
                                                    _6964 = true;
                                                    _6966 = Globals.uClipmapOrigin.data[_7012].w;
                                                    _7010 = true;
                                                    _7024_ladder_break = true;
                                                }
                                            }
                                        }
                                        if (_7024_ladder_break)
                                        {
                                            break;
                                        }
                                        _7012++;
                                        continue;
                                    }
                                    if (!(_7010))
                                    {
                                        _7010 = true;
                                    }
                                }
                                if (!_6964)
                                {
                                    _6963 = vec3(0.0);
                                }
                                else
                                {
                                    float _6980 = 0.5 * _6966;
                                    vec3 _6981 = vec3(_6980, 0.0, 0.0);
                                    vec3 _6982 = _4680 + _6981;
                                    _7108 = false;
                                    float _7109;
                                    {
                                        int _7110 = 0;
                                        bool _7111;
                                        for (;;)
                                        {
                                            bool _7122_ladder_break = false;
                                            {
                                                if (!(_7110 < Globals.uShadowLevels))
                                                {
                                                    _7122_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7137 = (_6982 - Globals.uClipmapOrigin.data[_7110].xyz) / vec3(Globals.uClipmapOrigin.data[_7110].w);
                                                    if (any(lessThan(_7137, vec3(0.5))))
                                                    {
                                                        _7111 = true;
                                                    }
                                                    else
                                                    {
                                                        _7111 = any(greaterThan(_7137, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7111))
                                                    {
                                                        _7108 = true;
                                                        _7109 = ((textureLod(_9566, vec3(_7137.x / float(Globals.uShadowResolution), _7137.y / float(Globals.uShadowResolution), ((float(_7110) * float(Globals.uShadowResolution)) + _7137.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7110];
                                                        _7122_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7122_ladder_break)
                                            {
                                                break;
                                            }
                                            _7110++;
                                            continue;
                                        }
                                        if (!(_7108))
                                        {
                                            _7108 = true;
                                            _7109 = 1000000.0;
                                        }
                                    }
                                    vec3 _6984 = _4680 - _6981;
                                    _7206 = false;
                                    float _7207;
                                    {
                                        int _7208 = 0;
                                        bool _7209;
                                        for (;;)
                                        {
                                            bool _7220_ladder_break = false;
                                            {
                                                if (!(_7208 < Globals.uShadowLevels))
                                                {
                                                    _7220_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7235 = (_6984 - Globals.uClipmapOrigin.data[_7208].xyz) / vec3(Globals.uClipmapOrigin.data[_7208].w);
                                                    if (any(lessThan(_7235, vec3(0.5))))
                                                    {
                                                        _7209 = true;
                                                    }
                                                    else
                                                    {
                                                        _7209 = any(greaterThan(_7235, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7209))
                                                    {
                                                        _7206 = true;
                                                        _7207 = ((textureLod(_9566, vec3(_7235.x / float(Globals.uShadowResolution), _7235.y / float(Globals.uShadowResolution), ((float(_7208) * float(Globals.uShadowResolution)) + _7235.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7208];
                                                        _7220_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7220_ladder_break)
                                            {
                                                break;
                                            }
                                            _7208++;
                                            continue;
                                        }
                                        if (!(_7206))
                                        {
                                            _7206 = true;
                                            _7207 = 1000000.0;
                                        }
                                    }
                                    vec3 _6987 = vec3(0.0, _6980, 0.0);
                                    vec3 _6988 = _4680 + _6987;
                                    _7304 = false;
                                    float _7305;
                                    {
                                        int _7306 = 0;
                                        bool _7307;
                                        for (;;)
                                        {
                                            bool _7318_ladder_break = false;
                                            {
                                                if (!(_7306 < Globals.uShadowLevels))
                                                {
                                                    _7318_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7333 = (_6988 - Globals.uClipmapOrigin.data[_7306].xyz) / vec3(Globals.uClipmapOrigin.data[_7306].w);
                                                    if (any(lessThan(_7333, vec3(0.5))))
                                                    {
                                                        _7307 = true;
                                                    }
                                                    else
                                                    {
                                                        _7307 = any(greaterThan(_7333, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7307))
                                                    {
                                                        _7304 = true;
                                                        _7305 = ((textureLod(_9566, vec3(_7333.x / float(Globals.uShadowResolution), _7333.y / float(Globals.uShadowResolution), ((float(_7306) * float(Globals.uShadowResolution)) + _7333.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7306];
                                                        _7318_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7318_ladder_break)
                                            {
                                                break;
                                            }
                                            _7306++;
                                            continue;
                                        }
                                        if (!(_7304))
                                        {
                                            _7304 = true;
                                            _7305 = 1000000.0;
                                        }
                                    }
                                    vec3 _6990 = _4680 - _6987;
                                    _7402 = false;
                                    float _7403;
                                    {
                                        int _7404 = 0;
                                        bool _7405;
                                        for (;;)
                                        {
                                            bool _7416_ladder_break = false;
                                            {
                                                if (!(_7404 < Globals.uShadowLevels))
                                                {
                                                    _7416_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7431 = (_6990 - Globals.uClipmapOrigin.data[_7404].xyz) / vec3(Globals.uClipmapOrigin.data[_7404].w);
                                                    if (any(lessThan(_7431, vec3(0.5))))
                                                    {
                                                        _7405 = true;
                                                    }
                                                    else
                                                    {
                                                        _7405 = any(greaterThan(_7431, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7405))
                                                    {
                                                        _7402 = true;
                                                        _7403 = ((textureLod(_9566, vec3(_7431.x / float(Globals.uShadowResolution), _7431.y / float(Globals.uShadowResolution), ((float(_7404) * float(Globals.uShadowResolution)) + _7431.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7404];
                                                        _7416_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7416_ladder_break)
                                            {
                                                break;
                                            }
                                            _7404++;
                                            continue;
                                        }
                                        if (!(_7402))
                                        {
                                            _7402 = true;
                                            _7403 = 1000000.0;
                                        }
                                    }
                                    vec3 _6993 = vec3(0.0, 0.0, _6980);
                                    vec3 _6994 = _4680 + _6993;
                                    _7500 = false;
                                    float _7501;
                                    {
                                        int _7502 = 0;
                                        bool _7503;
                                        for (;;)
                                        {
                                            bool _7514_ladder_break = false;
                                            {
                                                if (!(_7502 < Globals.uShadowLevels))
                                                {
                                                    _7514_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7529 = (_6994 - Globals.uClipmapOrigin.data[_7502].xyz) / vec3(Globals.uClipmapOrigin.data[_7502].w);
                                                    if (any(lessThan(_7529, vec3(0.5))))
                                                    {
                                                        _7503 = true;
                                                    }
                                                    else
                                                    {
                                                        _7503 = any(greaterThan(_7529, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7503))
                                                    {
                                                        _7500 = true;
                                                        _7501 = ((textureLod(_9566, vec3(_7529.x / float(Globals.uShadowResolution), _7529.y / float(Globals.uShadowResolution), ((float(_7502) * float(Globals.uShadowResolution)) + _7529.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7502];
                                                        _7514_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7514_ladder_break)
                                            {
                                                break;
                                            }
                                            _7502++;
                                            continue;
                                        }
                                        if (!(_7500))
                                        {
                                            _7500 = true;
                                            _7501 = 1000000.0;
                                        }
                                    }
                                    vec3 _6996 = _4680 - _6993;
                                    _7598 = false;
                                    float _7599;
                                    {
                                        int _7600 = 0;
                                        bool _7601;
                                        for (;;)
                                        {
                                            bool _7612_ladder_break = false;
                                            {
                                                if (!(_7600 < Globals.uShadowLevels))
                                                {
                                                    _7612_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7627 = (_6996 - Globals.uClipmapOrigin.data[_7600].xyz) / vec3(Globals.uClipmapOrigin.data[_7600].w);
                                                    if (any(lessThan(_7627, vec3(0.5))))
                                                    {
                                                        _7601 = true;
                                                    }
                                                    else
                                                    {
                                                        _7601 = any(greaterThan(_7627, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7601))
                                                    {
                                                        _7598 = true;
                                                        _7599 = ((textureLod(_9566, vec3(_7627.x / float(Globals.uShadowResolution), _7627.y / float(Globals.uShadowResolution), ((float(_7600) * float(Globals.uShadowResolution)) + _7627.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7600];
                                                        _7612_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7612_ladder_break)
                                            {
                                                break;
                                            }
                                            _7600++;
                                            continue;
                                        }
                                        if (!(_7598))
                                        {
                                            _7598 = true;
                                            _7599 = 1000000.0;
                                        }
                                    }
                                    vec3 _6999 = vec3(_7109 - _7207, _7305 - _7403, _7501 - _7599);
                                    float _7000 = dot(_6999, _6999);
                                    vec3 _6970;
                                    if (_7000 < 1.0000000133514319600180897396058e-10)
                                    {
                                        _6970 = vec3(0.0);
                                    }
                                    else
                                    {
                                        _6970 = _6999 * inversesqrt(_7000);
                                    }
                                    _6963 = _6970;
                                }
                            }
                            if (dot(_6963, _4938) > 0.0)
                            {
                                _4688 = -_6963;
                            }
                            else
                            {
                                _4688 = _6963;
                            }
                        }
                        else
                        {
                            _4688 = vec3(0.0);
                        }
                        if (_4687 <= 0.0)
                        {
                            _4679 = 0.0;
                        }
                        else
                        {
                            vec3 _4689;
                            if (dot(_4688, _4688) > 0.5)
                            {
                                float _4865 = 0.5 * Globals.uClipmapOrigin.data[0].w;
                                bool _7701;
                                {
                                    _4689 = vec3(0.0);
                                    if (Globals.uLookupBuckets <= 0)
                                    {
                                        _7701 = false;
                                    }
                                    else
                                    {
                                        ivec3 _7740 = ivec3(floor((_4680 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                        int _8087 = int((((uint(_7740.x) * 2376512323u) ^ (uint(_7740.y) * 3625334849u)) ^ (uint(_7740.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                        uvec2 _7745 = uvec2(textureSize(_9572, 0));
                                        vec2 _7752 = vec2(float(_7745.x), float(_7745.y));
                                        int _7704 = 0;
                                        float _7705 = 0.0;
                                        ivec2 _7706;
                                        bool _7717;
                                        bool _7718;
                                        vec3 _7720[4];
                                        float _7723;
                                        ivec2 _8088;
                                        for (;;)
                                        {
                                            if (!(_7704 <= uCells._member0[Globals.uLookupBuckets].y))
                                            {
                                                break;
                                            }
                                            bool _7766 = _7704 == 0;
                                            if (_7766)
                                            {
                                                _7706 = uCells._member0[_8087];
                                            }
                                            else
                                            {
                                                int _8092 = uCells._member0[Globals.uLookupBuckets].x + ((_7704 - 1) * 6);
                                                float _8109 = intBitsToFloat(uCellPages_1._member0[_8092 + 3]) + _4865;
                                                vec3 _8110 = _4680 - vec3(intBitsToFloat(uCellPages_1._member0[_8092]), intBitsToFloat(uCellPages_1._member0[_8092 + 1]), intBitsToFloat(uCellPages_1._member0[_8092 + 2]));
                                                if (dot(_8110, _8110) > (_8109 * _8109))
                                                {
                                                    _8088 = ivec2(0);
                                                }
                                                else
                                                {
                                                    _8088 = ivec2(uCellPages_1._member0[_8092 + 4], uCellPages_1._member0[_8092 + 5]);
                                                }
                                                _7706 = _8088;
                                            }
                                            int _7707 = 0;
                                            float _7708 = _7705;
                                            for (;;)
                                            {
                                                bool _7777_ladder_break = false;
                                                {
                                                    if (!(_7707 < _7706.y))
                                                    {
                                                        _7777_ladder_break = true;
                                                    }
                                                    else
                                                    {
                                                        int _7788 = _7706.x + _7707;
                                                        int _7791 = uCellPages_1._member0[_7788] * 10;
                                                        if (!((uPages._member0[_7791 + 5].w > 0.5) == _7766))
                                                        {
                                                            int _7800 = _7791 + 9;
                                                            vec3 _7804 = _4680 - uPages._member0[_7800].xyz;
                                                            float _7806 = uPages._member0[_7800].w + _4865;
                                                            if (!(dot(_7804, _7804) > (_7806 * _7806)))
                                                            {
                                                                int _8126 = uCellPages_1._member0[_7788] * 10;
                                                                vec4 _7715 = uPages._member0[_8126];
                                                                vec4 _7716 = uPages._member0[_8126 + 1];
                                                                int _8132 = _8126 + 2;
                                                                int _8135 = _8126 + 3;
                                                                int _8138 = _8126 + 4;
                                                                int _8144 = _8126 + 6;
                                                                int _8147 = _8126 + 7;
                                                                int _8150 = _8126 + 8;
                                                                vec3 _8157 = _4680 - vec3(uPages._member0[_8144].w, uPages._member0[_8147].w, uPages._member0[_8150].w);
                                                                vec3 _8170 = vec3(dot(uPages._member0[_8144].xyz, _8157), dot(uPages._member0[_8147].xyz, _8157), dot(uPages._member0[_8150].xyz, _8157)) - uPages._member0[_8132].xyz;
                                                                vec2 _8174 = max(vec2(uPages._member0[_8132].w, uPages._member0[_8135].w), vec2(9.9999999747524270787835121154785e-07));
                                                                vec2 _7710 = _8174;
                                                                vec2 _7709 = vec2(dot(_8170, uPages._member0[_8135].xyz), dot(_8170, uPages._member0[_8138].xyz)) / _8174;
                                                                float _7711 = -dot(_8170, uPages._member0[_8126 + 5].xyz);
                                                                float _7712 = uPages._member0[_8138].w;
                                                                float _7815 = dot(uPages._member0[_8126 + 5].xyz, vec3(dot(uPages._member0[_8144].xyz, _4688), dot(uPages._member0[_8147].xyz, _4688), dot(uPages._member0[_8150].xyz, _4688)));
                                                                if (!(_7815 < 0.100000001490116119384765625))
                                                                {
                                                                    float _7820 = Globals.uClipmapOrigin.data[0].w * 0.25;
                                                                    vec2 _7823 = vec2(_7820) / _7710;
                                                                    if (abs(_7709.x) > (1.0 + _7823.x))
                                                                    {
                                                                        _7717 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _7717 = abs(_7709.y) > (1.0 + _7823.y);
                                                                    }
                                                                    if (!(_7717))
                                                                    {
                                                                        if (_7711 < (Globals.uClipmapOrigin.data[0].w * (-0.25)))
                                                                        {
                                                                            _7718 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7718 = _7711 > (_7712 + _7820);
                                                                        }
                                                                        if (!(_7718))
                                                                        {
                                                                            vec2 _7867 = (_7716.xy + (((clamp(_7709, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _7716.zw)) - vec2(0.5);
                                                                            vec2 _7868 = floor(_7867);
                                                                            vec2 _7869 = _7867 - _7868;
                                                                            vec2 _7875 = _7715.zw / max(_7716.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                            float _7879 = _7711 / max(_7712, 9.9999999747524270787835121154785e-07);
                                                                            float _7883 = _4865 / max(0.5 * _7712, 9.9999999747524270787835121154785e-07);
                                                                            vec4 _7719 = vec4(0.0);
                                                                            int _7722 = 0;
                                                                            for (;;)
                                                                            {
                                                                                if (!(_7722 < 4))
                                                                                {
                                                                                    break;
                                                                                }
                                                                                vec2 _7898 = vec2(float(_7722 & 1), float(_7722 >> 1));
                                                                                vec2 _7901 = (_7868 + _7898) + vec2(0.5);
                                                                                vec2 _7902 = _7901 / _7752;
                                                                                if (textureLod(_9574, _7902, 0.0).w >= 0.5)
                                                                                {
                                                                                    _7723 = 1.0;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _7723 = 0.0;
                                                                                }
                                                                                vec2 _7931 = mix(vec2(1.0) - _7869, _7869, _7898);
                                                                                _7719[_7722] = ((_7931.x * _7931.y) * _7723) * (1.0 - clamp((abs(_7879 - textureLod(_9576, _7902, 0.0).x) - _7883) / (0.25 * _7883), 0.0, 1.0));
                                                                                _7720[_7722] = textureLod(_9578, (floor(_7715.xy + ((_7901 - _7716.xy) * _7875)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                                _7722++;
                                                                                continue;
                                                                            }
                                                                            float _7978 = ((_7719.x + _7719.y) + _7719.z) + _7719.w;
                                                                            float _7979 = (_7815 * _7815) * _7978;
                                                                            if (!(_7979 <= 0.0))
                                                                            {
                                                                                _4689 += (max(((((_7720[0] * _7719.x) + (_7720[1] * _7719.y)) + (_7720[2] * _7719.z)) + (_7720[3] * _7719.w)) / vec3(_7978), vec3(0.0)) * _7979);
                                                                                _7708 += _7979;
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                                if (_7777_ladder_break)
                                                {
                                                    break;
                                                }
                                                _7707++;
                                                continue;
                                            }
                                            _7704++;
                                            _7705 = _7708;
                                            continue;
                                        }
                                        if (_7705 <= 0.0)
                                        {
                                            _4689 = vec3(0.0);
                                            _7701 = false;
                                        }
                                        else
                                        {
                                            _4689 /= vec3(_7705);
                                            _7701 = true;
                                        }
                                    }
                                }
                                _4677 = _7701;
                            }
                            else
                            {
                                _4677 = false;
                            }
                            if (_4677)
                            {
                                vec3 _4896 = _4689 * Globals.uBounceScale;
                                float _8566 = max(_4896.x, max(_4896.y, _4896.z));
                                vec3 _8559;
                                if (_8566 > Globals.uMaxRayIntensity)
                                {
                                    _8559 = _4896 * (Globals.uMaxRayIntensity / _8566);
                                }
                                else
                                {
                                    _8559 = _4896;
                                }
                                _9349 = _8559;
                                _9350 = _4687;
                                _9353 = true;
                                _4675 = 2;
                                _4676 = _4896;
                                _4679 = _4687;
                            }
                            else
                            {
                                vec2 _4685;
                                bool _8190;
                                {
                                    _4685 = vec2(0.0);
                                    float _4686 = 1000000000.0;
                                    if (Globals.uLookupBuckets <= 0)
                                    {
                                        _8190 = false;
                                    }
                                    else
                                    {
                                        ivec3 _8231 = ivec3(floor((_4680 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                        int _8443 = int((((uint(_8231.x) * 2376512323u) ^ (uint(_8231.y) * 3625334849u)) ^ (uint(_8231.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                        uvec2 _8236 = uvec2(textureSize(_9572, 0));
                                        vec2 _8243 = vec2(float(_8236.x), float(_8236.y));
                                        bool _8193 = false;
                                        bool _8194 = false;
                                        int _8195 = 0;
                                        bool _8196;
                                        ivec2 _8197;
                                        bool _8201;
                                        bool _8210;
                                        bool _8211;
                                        bool _8212;
                                        bool _8213;
                                        bool _8214;
                                        ivec2 _8444;
                                        for (;;)
                                        {
                                            if (_8195 <= uCells._member0[Globals.uLookupBuckets].y)
                                            {
                                                _8196 = !_8193;
                                            }
                                            else
                                            {
                                                _8196 = false;
                                            }
                                            if (!_8196)
                                            {
                                                break;
                                            }
                                            bool _8263 = _8195 == 0;
                                            if (_8263)
                                            {
                                                _8197 = uCells._member0[_8443];
                                            }
                                            else
                                            {
                                                int _8448 = uCells._member0[Globals.uLookupBuckets].x + ((_8195 - 1) * 6);
                                                float _8464 = intBitsToFloat(uCellPages_1._member0[_8448 + 3]);
                                                vec3 _8466 = _4680 - vec3(intBitsToFloat(uCellPages_1._member0[_8448]), intBitsToFloat(uCellPages_1._member0[_8448 + 1]), intBitsToFloat(uCellPages_1._member0[_8448 + 2]));
                                                if (dot(_8466, _8466) > (_8464 * _8464))
                                                {
                                                    _8444 = ivec2(0);
                                                }
                                                else
                                                {
                                                    _8444 = ivec2(uCellPages_1._member0[_8448 + 4], uCellPages_1._member0[_8448 + 5]);
                                                }
                                                _8197 = _8444;
                                            }
                                            bool _8198 = _8193;
                                            bool _8199 = _8194;
                                            int _8200 = 0;
                                            for (;;)
                                            {
                                                bool _8275_ladder_break = false;
                                                {
                                                    if (_8200 < _8197.y)
                                                    {
                                                        _8201 = !_8198;
                                                    }
                                                    else
                                                    {
                                                        _8201 = false;
                                                    }
                                                    if (!_8201)
                                                    {
                                                        _8275_ladder_break = true;
                                                    }
                                                    else
                                                    {
                                                        int _8292 = _8197.x + _8200;
                                                        int _8295 = uCellPages_1._member0[_8292] * 10;
                                                        if (!((uPages._member0[_8295 + 5].w > 0.5) == _8263))
                                                        {
                                                            int _8304 = _8295 + 9;
                                                            vec3 _8308 = _4680 - uPages._member0[_8304].xyz;
                                                            if (!(dot(_8308, _8308) > (uPages._member0[_8304].w * uPages._member0[_8304].w)))
                                                            {
                                                                vec3 _8315 = -_4938;
                                                                int _8482 = uCellPages_1._member0[_8292] * 10;
                                                                vec4 _8208 = uPages._member0[_8482];
                                                                vec4 _8209 = uPages._member0[_8482 + 1];
                                                                int _8488 = _8482 + 2;
                                                                int _8491 = _8482 + 3;
                                                                int _8494 = _8482 + 4;
                                                                int _8500 = _8482 + 6;
                                                                int _8503 = _8482 + 7;
                                                                int _8506 = _8482 + 8;
                                                                vec3 _8513 = _4680 - vec3(uPages._member0[_8500].w, uPages._member0[_8503].w, uPages._member0[_8506].w);
                                                                vec3 _8207 = vec3(dot(uPages._member0[_8500].xyz, _8315), dot(uPages._member0[_8503].xyz, _8315), dot(uPages._member0[_8506].xyz, _8315));
                                                                vec3 _8526 = vec3(dot(uPages._member0[_8500].xyz, _8513), dot(uPages._member0[_8503].xyz, _8513), dot(uPages._member0[_8506].xyz, _8513)) - uPages._member0[_8488].xyz;
                                                                vec2 _8536 = vec2(dot(_8526, uPages._member0[_8491].xyz), dot(_8526, uPages._member0[_8494].xyz)) / max(vec2(uPages._member0[_8488].w, uPages._member0[_8491].w), vec2(9.9999999747524270787835121154785e-07));
                                                                vec2 _8202 = _8536;
                                                                float _8204 = -dot(_8526, uPages._member0[_8482 + 5].xyz);
                                                                float _8205 = uPages._member0[_8494].w;
                                                                vec3 _8206 = uPages._member0[_8482 + 5].xyz;
                                                                if (abs(_8536.x) > 1.0)
                                                                {
                                                                    _8210 = true;
                                                                }
                                                                else
                                                                {
                                                                    _8210 = abs(_8202.y) > 1.0;
                                                                }
                                                                if (!(_8210))
                                                                {
                                                                    if (dot(_4938, _4938) > 0.5)
                                                                    {
                                                                        _8211 = dot(_8206, _8207) < (-0.0500000007450580596923828125);
                                                                    }
                                                                    else
                                                                    {
                                                                        _8211 = false;
                                                                    }
                                                                    if (!(_8211))
                                                                    {
                                                                        if (_8204 < (-0.25))
                                                                        {
                                                                            _8212 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _8212 = _8204 > (_8205 + 0.25);
                                                                        }
                                                                        if (!(_8212))
                                                                        {
                                                                            vec2 _8359 = (_8202 * 0.5) + vec2(0.5);
                                                                            vec2 _8366 = (_8209.xy + (_8359 * _8209.zw)) / _8243;
                                                                            if (!(textureLod(_9574, _8366, 0.0).w < 0.5))
                                                                            {
                                                                                float _8386 = abs((textureLod(_9576, _8366, 0.0).x * _8205) - _8204);
                                                                                if (_8386 < _4686)
                                                                                {
                                                                                    _4686 = _8386;
                                                                                    _4685 = (_8208.xy + (_8359 * _8208.zw)) / Globals.uAtlasSize.xy;
                                                                                    _8213 = _8386 < 0.0199999995529651641845703125;
                                                                                    _8214 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _8213 = _8198;
                                                                                    _8214 = _8199;
                                                                                }
                                                                                _8198 = _8213;
                                                                                _8199 = _8214;
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                                if (_8275_ladder_break)
                                                {
                                                    break;
                                                }
                                                _8200++;
                                                continue;
                                            }
                                            _8193 = _8198;
                                            _8194 = _8199;
                                            _8195++;
                                            continue;
                                        }
                                        _8190 = _8194;
                                    }
                                }
                                if (_8190)
                                {
                                    vec3 _4887 = textureLod(_9578, _4685, 0.0).xyz * Globals.uBounceScale;
                                    float _8548 = max(_4887.x, max(_4887.y, _4887.z));
                                    vec3 _8541;
                                    if (_8548 > Globals.uMaxRayIntensity)
                                    {
                                        _8541 = _4887 * (Globals.uMaxRayIntensity / _8548);
                                    }
                                    else
                                    {
                                        _8541 = _4887;
                                    }
                                    _9349 = _8541;
                                    _9350 = _4687;
                                    _9353 = true;
                                    _4675 = 2;
                                    _4676 = _4887;
                                    _4679 = _4687;
                                }
                                else
                                {
                                    _9352 += _4687;
                                    _9355 = true;
                                    _4679 = 0.0;
                                }
                            }
                        }
                    }
                    else
                    {
                        if (_4938.z >= 0.0)
                        {
                            vec3 _6603;
                            {
                                if (Globals.uSkyShValid == 0)
                                {
                                    _6603 = Globals.uSkyColour;
                                }
                                else
                                {
                                    vec4 _6614 = vec4(_4938, 1.0);
                                    vec4 _6617 = _6614.xyzz * _6614.yzzx;
                                    float _6643 = _4938.x;
                                    float _6645 = _4938.y;
                                    _6603 = max(vec3(0.0), (vec3(dot(Globals.uSkySh.data[0], _6614), dot(Globals.uSkySh.data[1], _6614), dot(Globals.uSkySh.data[2], _6614)) + vec3(dot(Globals.uSkySh.data[3], _6617), dot(Globals.uSkySh.data[4], _6617), dot(Globals.uSkySh.data[5], _6617))) + (Globals.uSkySh.data[6].xyz * ((_6643 * _6643) - (_6645 * _6645))));
                                }
                            }
                            _4676 = _6603;
                        }
                        else
                        {
                            vec3 _6551;
                            {
                                if (Globals.uSkyShValid == 0)
                                {
                                    _6551 = Globals.uSkyColour;
                                }
                                else
                                {
                                    vec4 _6562 = vec4(vec3(0.0, 0.0, 1.0), 1.0);
                                    vec4 _6565 = _6562.xyzz * _6562.yzzx;
                                    _6551 = max(vec3(0.0), vec3(dot(Globals.uSkySh.data[0], _6562), dot(Globals.uSkySh.data[1], _6562), dot(Globals.uSkySh.data[2], _6562)) + vec3(dot(Globals.uSkySh.data[3], _6565), dot(Globals.uSkySh.data[4], _6565), dot(Globals.uSkySh.data[5], _6565)));
                                }
                            }
                            _4676 = (_6551 + Globals.uGroundSun) * 0.25;
                        }
                        float _6661 = max(_4676.x, max(_4676.y, _4676.z));
                        vec3 _6654;
                        if (_6661 > Globals.uMaxRayIntensity)
                        {
                            _6654 = _4676 * (Globals.uMaxRayIntensity / _6661);
                        }
                        else
                        {
                            _6654 = _4676;
                        }
                        _9351 = _6654;
                        _9354 = true;
                        _4675 = 3;
                        _4679 = 1.0;
                    }
                }
            }
            else
            {
                _4679 = 1.0;
            }
            if (Globals.uDebugSource != 0)
            {
                _4677 = _4675 != Globals.uDebugSource;
            }
            else
            {
                _4677 = false;
            }
            if (_4677)
            {
                _4676 = vec3(0.0);
            }
            float _8584 = max(_4676.x, max(_4676.y, _4676.z));
            vec3 _8577;
            if (_8584 > Globals.uMaxRayIntensity)
            {
                _8577 = _4676 * (Globals.uMaxRayIntensity / _8584);
            }
            else
            {
                _8577 = _4676;
            }
            if (_9353)
            {
                _21 = 1.0;
            }
            else
            {
                _21 = 0.0;
            }
            float _23;
            if (_9354)
            {
                _23 = 2.0;
            }
            else
            {
                _23 = 0.0;
            }
            float _3699 = _21;
            if (_9355)
            {
                _21 = 4.0;
            }
            else
            {
                _21 = 0.0;
            }
            int _3710 = slot + ray;
            sRayRadiance[_3710] = vec4(_8577, _4679);
            sRaySurface[_3710] = vec4(_9349, _9350);
            sRayOpen[_3710] = vec4(_9351, (_3699 + _23) + _21);
            sRayUnplaced[_3710] = _9352;
        }
        barrier();
        if (ray != 0)
        {
            inside = true;
        }
        else
        {
            inside = !inside;
        }
        if (!(inside))
        {
            vec3 traced;
            if (onSurface)
            {
                if (gathers)
                {
                    vec3 _9447 = vec3(0.0);
                    float _9448 = 0.0;
                    vec3 _9449 = vec3(0.0);
                    float _9450 = 0.0;
                    vec3 _9451 = vec3(0.0);
                    float _9452 = 0.0;
                    float _9453 = 0.0;
                    int k = 0;
                    for (;;)
                    {
                        if (!(k < 16))
                        {
                            break;
                        }
                        int _3784 = slot + k;
                        uint flags = uint(sRayOpen[_3784].w);
                        vec3 _9488 = sRayRadiance[_3784].xyz;
                        float _9489 = sRayRadiance[_3784].w;
                        vec3 _9490 = sRaySurface[_3784].xyz;
                        float _9491 = sRaySurface[_3784].w;
                        vec3 _9492 = sRayOpen[_3784].xyz;
                        float _9493 = sRayUnplaced[_3784];
                        bool _9495 = (flags & 2u) != 0u;
                        bool _9496 = (flags & 4u) != 0u;
                        if ((flags & 1u) != 0u)
                        {
                            _9449 += (_9490 * _9491);
                            _9450 += _9491;
                        }
                        if (_9496)
                        {
                            _9453 += _9493;
                        }
                        if (_9495)
                        {
                            _9451 += _9492;
                            _9452 += 1.0;
                        }
                        _9447 += (_9488 * _9489);
                        _9448 += _9489;
                        k++;
                        continue;
                    }
                    bool _8654;
                    if (_9453 > 0.0)
                    {
                        if (Globals.uDebugSource == 0)
                        {
                            _8654 = true;
                        }
                        else
                        {
                            _8654 = Globals.uDebugSource == 2;
                        }
                    }
                    else
                    {
                        _8654 = false;
                    }
                    vec3 _8655;
                    float _8656;
                    if (_8654)
                    {
                        if (_9450 > 0.0)
                        {
                            _8655 = _9449 / vec3(_9450);
                        }
                        else
                        {
                            if (_9452 > 0.0)
                            {
                                _8655 = _9451 / vec3(_9452);
                            }
                            else
                            {
                                vec3 _8715;
                                {
                                    if (Globals.uSkyShValid == 0)
                                    {
                                        _8715 = Globals.uSkyColour;
                                    }
                                    else
                                    {
                                        vec4 _8726 = vec4(vec3(0.0, 0.0, 1.0), 1.0);
                                        vec4 _8729 = _8726.xyzz * _8726.yzzx;
                                        _8715 = max(vec3(0.0), vec3(dot(Globals.uSkySh.data[0], _8726), dot(Globals.uSkySh.data[1], _8726), dot(Globals.uSkySh.data[2], _8726)) + vec3(dot(Globals.uSkySh.data[3], _8729), dot(Globals.uSkySh.data[4], _8729), dot(Globals.uSkySh.data[5], _8729)));
                                    }
                                }
                                _8655 = _8715;
                            }
                            _8655 *= 0.25;
                        }
                        _8656 = _9448 + _9453;
                        _8655 = _9447 + (_8655 * _9453);
                    }
                    else
                    {
                        _8656 = _9448;
                        _8655 = _9447;
                    }
                    traced = max(_8655 * (3.1415927410125732421875 / max(_8656, 4.0)), vec3(0.0));
                }
                else
                {
                    traced = vec3(0.0);
                }
                if (Globals.uDebugSource == 4)
                {
                    vec3 _4006 = -worldNormal;
                    vec2 litFound;
                    bool _8771;
                    {
                        litFound = vec2(0.0);
                        float agreement = 1000000000.0;
                        if (Globals.uLookupBuckets <= 0)
                        {
                            _8771 = false;
                        }
                        else
                        {
                            ivec3 _8812 = ivec3(floor((world - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                            int _9024 = int((((uint(_8812.x) * 2376512323u) ^ (uint(_8812.y) * 3625334849u)) ^ (uint(_8812.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                            uvec2 _8817 = uvec2(textureSize(_9572, 0));
                            vec2 _8824 = vec2(float(_8817.x), float(_8817.y));
                            bool _8774 = false;
                            bool _8775 = false;
                            int _8776 = 0;
                            bool _8777;
                            ivec2 _8778;
                            bool _8782;
                            bool _8791;
                            bool _8792;
                            bool _8793;
                            bool _8794;
                            bool _8795;
                            ivec2 _9025;
                            for (;;)
                            {
                                if (_8776 <= uCells._member0[Globals.uLookupBuckets].y)
                                {
                                    _8777 = !_8774;
                                }
                                else
                                {
                                    _8777 = false;
                                }
                                if (!_8777)
                                {
                                    break;
                                }
                                bool _8844 = _8776 == 0;
                                if (_8844)
                                {
                                    _8778 = uCells._member0[_9024];
                                }
                                else
                                {
                                    int _9029 = uCells._member0[Globals.uLookupBuckets].x + ((_8776 - 1) * 6);
                                    float _9045 = intBitsToFloat(uCellPages_1._member0[_9029 + 3]);
                                    vec3 _9047 = world - vec3(intBitsToFloat(uCellPages_1._member0[_9029]), intBitsToFloat(uCellPages_1._member0[_9029 + 1]), intBitsToFloat(uCellPages_1._member0[_9029 + 2]));
                                    if (dot(_9047, _9047) > (_9045 * _9045))
                                    {
                                        _9025 = ivec2(0);
                                    }
                                    else
                                    {
                                        _9025 = ivec2(uCellPages_1._member0[_9029 + 4], uCellPages_1._member0[_9029 + 5]);
                                    }
                                    _8778 = _9025;
                                }
                                bool _8779 = _8774;
                                bool _8780 = _8775;
                                int _8781 = 0;
                                for (;;)
                                {
                                    bool _8856_ladder_break = false;
                                    {
                                        if (_8781 < _8778.y)
                                        {
                                            _8782 = !_8779;
                                        }
                                        else
                                        {
                                            _8782 = false;
                                        }
                                        if (!_8782)
                                        {
                                            _8856_ladder_break = true;
                                        }
                                        else
                                        {
                                            int _8873 = _8778.x + _8781;
                                            int _8876 = uCellPages_1._member0[_8873] * 10;
                                            if (!((uPages._member0[_8876 + 5].w > 0.5) == _8844))
                                            {
                                                int _8885 = _8876 + 9;
                                                vec3 _8889 = world - uPages._member0[_8885].xyz;
                                                if (!(dot(_8889, _8889) > (uPages._member0[_8885].w * uPages._member0[_8885].w)))
                                                {
                                                    int _9063 = uCellPages_1._member0[_8873] * 10;
                                                    vec4 _8789 = uPages._member0[_9063];
                                                    vec4 _8790 = uPages._member0[_9063 + 1];
                                                    int _9069 = _9063 + 2;
                                                    int _9072 = _9063 + 3;
                                                    int _9075 = _9063 + 4;
                                                    int _9081 = _9063 + 6;
                                                    int _9084 = _9063 + 7;
                                                    int _9087 = _9063 + 8;
                                                    vec3 _9094 = world - vec3(uPages._member0[_9081].w, uPages._member0[_9084].w, uPages._member0[_9087].w);
                                                    vec3 _8788 = vec3(dot(uPages._member0[_9081].xyz, worldNormal), dot(uPages._member0[_9084].xyz, worldNormal), dot(uPages._member0[_9087].xyz, worldNormal));
                                                    vec3 _9107 = vec3(dot(uPages._member0[_9081].xyz, _9094), dot(uPages._member0[_9084].xyz, _9094), dot(uPages._member0[_9087].xyz, _9094)) - uPages._member0[_9069].xyz;
                                                    vec2 _9117 = vec2(dot(_9107, uPages._member0[_9072].xyz), dot(_9107, uPages._member0[_9075].xyz)) / max(vec2(uPages._member0[_9069].w, uPages._member0[_9072].w), vec2(9.9999999747524270787835121154785e-07));
                                                    vec2 _8783 = _9117;
                                                    float _8785 = -dot(_9107, uPages._member0[_9063 + 5].xyz);
                                                    float _8786 = uPages._member0[_9075].w;
                                                    vec3 _8787 = uPages._member0[_9063 + 5].xyz;
                                                    if (abs(_9117.x) > 1.0)
                                                    {
                                                        _8791 = true;
                                                    }
                                                    else
                                                    {
                                                        _8791 = abs(_8783.y) > 1.0;
                                                    }
                                                    if (!(_8791))
                                                    {
                                                        if (dot(_4006, _4006) > 0.5)
                                                        {
                                                            _8792 = dot(_8787, _8788) < (-0.0500000007450580596923828125);
                                                        }
                                                        else
                                                        {
                                                            _8792 = false;
                                                        }
                                                        if (!(_8792))
                                                        {
                                                            if (_8785 < (-0.25))
                                                            {
                                                                _8793 = true;
                                                            }
                                                            else
                                                            {
                                                                _8793 = _8785 > (_8786 + 0.25);
                                                            }
                                                            if (!(_8793))
                                                            {
                                                                vec2 _8940 = (_8783 * 0.5) + vec2(0.5);
                                                                vec2 _8947 = (_8790.xy + (_8940 * _8790.zw)) / _8824;
                                                                if (!(textureLod(_9574, _8947, 0.0).w < 0.5))
                                                                {
                                                                    float _8967 = abs((textureLod(_9576, _8947, 0.0).x * _8786) - _8785);
                                                                    if (_8967 < agreement)
                                                                    {
                                                                        agreement = _8967;
                                                                        litFound = (_8789.xy + (_8940 * _8789.zw)) / Globals.uAtlasSize.xy;
                                                                        _8794 = _8967 < 0.0199999995529651641845703125;
                                                                        _8795 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _8794 = _8779;
                                                                        _8795 = _8780;
                                                                    }
                                                                    _8779 = _8794;
                                                                    _8780 = _8795;
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (_8856_ladder_break)
                                    {
                                        break;
                                    }
                                    _8781++;
                                    continue;
                                }
                                _8774 = _8779;
                                _8775 = _8780;
                                _8776++;
                                continue;
                            }
                            _8771 = _8775;
                        }
                    }
                    if (_8771)
                    {
                        traced = textureLod(_9578, litFound, 0.0).xyz;
                    }
                    else
                    {
                        traced = vec3(0.0);
                    }
                }
            }
            else
            {
                traced = vec3(0.0);
            }
            uvec2 _4024 = uvec2(probe);
            if (onSurface)
            {
                _21 = 1.0;
            }
            else
            {
                _21 = 0.0;
            }
            imageStore(uIndirect, ivec2(_4024), vec4(traced, _21));
            vec4 _43;
            if (onSurface)
            {
                _43 = vec4(world - Globals.uCameraToCache, 1.0);
            }
            else
            {
                _43 = vec4(0.0);
            }
            imageStore(uPosition, ivec2(_4024), _43);
        }
    }
}

