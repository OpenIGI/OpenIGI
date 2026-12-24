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

float _9430;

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
layout(binding = 5) uniform sampler2D _9435;
layout(binding = 6) uniform sampler2D _9437;
layout(binding = 7) uniform sampler2D _9440;
layout(binding = 8) uniform sampler2D _9442;
layout(binding = 3) uniform sampler3D _9444;
layout(binding = 9) uniform sampler2D _9447;
layout(binding = 0) uniform sampler2D _9450;
layout(binding = 1) uniform sampler2D _9452;
layout(binding = 2) uniform sampler2D _9454;
layout(binding = 4) uniform sampler2D _9456;
layout(binding = 10) uniform sampler2D _9459;

shared vec4 sRayRadiance[256];
shared vec4 sRaySurface[256];
shared vec4 sRayOpen[256];
shared float sRayUnplaced[256];

void main()
{
    bool _7479 = false;
    bool _7381 = false;
    bool _7283 = false;
    bool _7185 = false;
    bool _7087 = false;
    bool _6989 = false;
    bool _6891 = false;
    bool _5625 = false;
    bool _5515 = false;
    bool _5434 = false;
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
            bool _4074;
            {
                world = vec3(0.0);
                viewPosition = vec3(0.0);
                worldNormal = vec3(0.0, 0.0, 1.0);
                vec2 _4103 = (vec2(min(((probe * ivec2(Globals.uProbeStep)) + max(ivec2(0), (ivec2(Globals.uProbeStep / 2, Globals.uProbeStep / 2) - ivec2(Globals.uFrameIndex & 1, (Globals.uFrameIndex >> 1) & 1)))), (ivec2(Globals.uScreenWidth, Globals.uScreenHeight) - ivec2(1)))) + vec2(0.5)) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                vec4 _4159 = textureLod(_9435, _4103, 0.0);
                float _4160 = _4159.x;
                if (_4160 <= 0.0)
                {
                    _4074 = false;
                }
                else
                {
                    float _4179 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * _4160)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                    vec2 _4182 = (_4103 * 2.0) - vec2(1.0);
                    vec3 _4194 = vec3((_4182.x * _4179) / Globals.uUnproject.x, ((-1.0) * (_4182.y * _4179)) / Globals.uUnproject.y, _4179);
                    viewPosition = _4194;
                    vec3 _4126 = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _4194.x)) + (Globals.uViewToWorld1 * _4194.y)) + (Globals.uViewToWorld2 * _4194.z);
                    world = _4126;
                    vec3 _4136 = normalize((textureLod(_9437, _4103, 0.0).xyz * 2.0) - vec3(1.0));
                    worldNormal = _4136;
                    vec3 _4196;
                    {
                        vec3 _4202 = -normalize(_4126 - Globals.uCameraToCache);
                        float _4203 = dot(_4136, _4202);
                        if (_4203 >= 0.0)
                        {
                            _4196 = _4136;
                        }
                        else
                        {
                            vec3 _4240;
                            {
                                vec2 _4254 = vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight));
                                vec2 _4256 = vec2(_4254.x, 0.0);
                                vec2 _4257 = _4103 + _4256;
                                float _4339 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9435, _4257, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4342 = (_4257 * 2.0) - vec2(1.0);
                                vec3 _4354 = vec3((_4342.x * _4339) / Globals.uUnproject.x, ((-1.0) * (_4342.y * _4339)) / Globals.uUnproject.y, _4339);
                                vec2 _4261 = _4103 - _4256;
                                float _4376 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9435, _4261, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4379 = (_4261 * 2.0) - vec2(1.0);
                                vec3 _4391 = vec3((_4379.x * _4376) / Globals.uUnproject.x, ((-1.0) * (_4379.y * _4376)) / Globals.uUnproject.y, _4376);
                                vec2 _4266 = vec2(0.0, _4254.y);
                                vec2 _4267 = _4103 + _4266;
                                float _4413 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9435, _4267, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4416 = (_4267 * 2.0) - vec2(1.0);
                                vec3 _4428 = vec3((_4416.x * _4413) / Globals.uUnproject.x, ((-1.0) * (_4416.y * _4413)) / Globals.uUnproject.y, _4413);
                                vec2 _4271 = _4103 - _4266;
                                float _4450 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9435, _4271, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _4453 = (_4271 * 2.0) - vec2(1.0);
                                vec3 _4465 = vec3((_4453.x * _4450) / Globals.uUnproject.x, ((-1.0) * (_4453.y * _4450)) / Globals.uUnproject.y, _4450);
                                vec3 _4241;
                                if (abs(_4354.z - _4194.z) < abs(_4194.z - _4391.z))
                                {
                                    _4241 = _4354 - _4194;
                                }
                                else
                                {
                                    _4241 = _4194 - _4391;
                                }
                                vec3 _4242;
                                if (abs(_4428.z - _4194.z) < abs(_4194.z - _4465.z))
                                {
                                    _4242 = _4428 - _4194;
                                }
                                else
                                {
                                    _4242 = _4194 - _4465;
                                }
                                vec3 _4300 = _4241;
                                vec3 _4302 = cross(_4300, _4242);
                                float _4303 = dot(_4302, _4302);
                                if (_4303 <= 9.9999996826552253889678874634872e-21)
                                {
                                    _4240 = vec3(0.0);
                                }
                                else
                                {
                                    vec3 _4308 = _4302 * inversesqrt(_4303);
                                    if (dot(_4308, _4194) > 0.0)
                                    {
                                        _4241 = -_4308;
                                    }
                                    else
                                    {
                                        _4241 = _4308;
                                    }
                                    _4240 = _4241;
                                }
                            }
                            vec3 _4221 = ((Globals.uViewToWorld0 * _4240.x) + (Globals.uViewToWorld1 * _4240.y)) + (Globals.uViewToWorld2 * _4240.z);
                            bool _4197;
                            if (dot(_4221, _4221) < 0.5)
                            {
                                _4197 = true;
                            }
                            else
                            {
                                _4197 = dot(_4136, _4221) <= 0.0;
                            }
                            if (_4197)
                            {
                                _4196 = -_4136;
                            }
                            else
                            {
                                _4196 = normalize(_4136 - (_4202 * (2.0 * _4203)));
                            }
                        }
                    }
                    worldNormal = _4196;
                    _4074 = true;
                }
            }
            onSurface = _4074;
        }
        else
        {
            onSurface = false;
        }
        bool gathers;
        vec3 _9316;
        vec3 _9317;
        vec3 _9401;
        vec3 _9402;
        vec3 _9403;
        if (onSurface)
        {
            vec3 _9281;
            vec3 _9282;
            vec3 _9283;
            {
                vec3 _9296 = worldNormal;
                if (worldNormal.z < (-0.99999988079071044921875))
                {
                    _9281 = vec3(0.0, -1.0, 0.0);
                    _9282 = vec3(-1.0, 0.0, 0.0);
                    _9283 = _9296;
                }
                else
                {
                    float _4499 = 1.0 / (1.0 + worldNormal.z);
                    float _4501 = -worldNormal.x;
                    float _4504 = (_4501 * worldNormal.y) * _4499;
                    _9281 = vec3(1.0 - ((worldNormal.x * worldNormal.x) * _4499), _4504, _4501);
                    _9282 = vec3(_4504, 1.0 - ((worldNormal.y * worldNormal.y) * _4499), -worldNormal.y);
                    _9283 = _9296;
                }
            }
            _9401 = _9281;
            _9402 = _9282;
            _9403 = _9283;
            _9316 = vec3(dot(Globals.uViewToWorld0, worldNormal), dot(Globals.uViewToWorld1, worldNormal), dot(Globals.uViewToWorld2, worldNormal));
            _9317 = world;
            bool _4466;
            if (Globals.uShadowLevels > 0)
            {
                _4466 = Globals.uLookupBuckets > 0;
            }
            else
            {
                _4466 = false;
            }
            gathers = _4466;
        }
        else
        {
            gathers = false;
        }
        float _21;
        if (gathers)
        {
            vec2 _4533 = vec2(probe);
            uint _4538 = uint(Globals.uFrameIndex) & 3u;
            vec3 _9230 = vec3(0.0);
            float _9231 = 0.0;
            vec3 _9232 = vec3(0.0);
            float _9233 = 0.0;
            bool _9234 = false;
            bool _9235 = false;
            bool _9236 = false;
            float _4583 = float(ray - 4 * (ray / 4));
            float _4585 = float(ray / 4);
            vec2 _4594 = (vec2(_4583, _4585) + fract(fract((vec2(dot(_4533, vec2(0.75487768650054931640625, 0.56984031200408935546875)), dot(_4533, vec2(-0.56984031200408935546875, 0.75487768650054931640625))) + vec2(0.125)) + (vec2(float(_4538), float((_4538 * 3u) & 3u)) * 0.25)) + (vec2(_4585, _4583) * vec2(0.25)))) * vec2(0.25);
            float _4596 = 6.283185482025146484375 * _4594.x;
            float _4598 = sqrt(_4594.y);
            float _4602 = sqrt(max(0.0, 1.0 - (_4598 * _4598)));
            vec3 _4819 = ((_9401 * (_4602 * cos(_4596))) + (_9402 * (_4602 * sin(_4596)))) + (_9403 * _4598);
            int _4551;
            vec3 _4552;
            bool _4553;
            if (Globals.uScreenTraceSteps > 0)
            {
                vec3 _4831 = vec3(dot(Globals.uViewToWorld0, _4819), dot(Globals.uViewToWorld1, _4819), dot(Globals.uViewToWorld2, _4819));
                vec3 _4554;
                bool _4833;
                {
                    _4554 = vec3(0.0);
                    bool _4834;
                    if (Globals.uScreenTraceSteps <= 0)
                    {
                        _4834 = true;
                    }
                    else
                    {
                        _4834 = _4831.z == 0.0;
                    }
                    if (_4834)
                    {
                        _4833 = false;
                    }
                    else
                    {
                        vec3 _4857 = viewPosition + (_9316 * 0.0199999995529651641845703125);
                        vec3 _4861 = _4857 + (_4831 * Globals.uScreenTraceDistance);
                        vec3 _4835;
                        if (_4861.z < (Globals.uUnproject.z + 0.00999999977648258209228515625))
                        {
                            _4835 = _4857 + (_4831 * (((Globals.uUnproject.z + 0.00999999977648258209228515625) - _4857.z) / _4831.z));
                        }
                        else
                        {
                            _4835 = _4861;
                        }
                        if (_4835.z <= Globals.uUnproject.z)
                        {
                            _4833 = false;
                        }
                        else
                        {
                            float _5224 = _4857.z;
                            vec2 _5235 = (vec2((_4857.x * Globals.uUnproject.x) / _5224, ((-1.0) * (_4857.y * Globals.uUnproject.y)) / _5224) * 0.5) + vec2(0.5);
                            vec2 _4890 = ((vec2((_4835.x * Globals.uUnproject.x) / _4835.z, ((-1.0) * (_4835.y * Globals.uUnproject.y)) / _4835.z) * 0.5) + vec2(0.5)) - _5235;
                            int _4905 = int(clamp(length(_4890 / (vec2(1.0) / vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight)))), 1.0, float(Globals.uScreenTraceSteps)));
                            float _4907 = 1.0 / float(_4905);
                            float _4924 = fract(52.98291778564453125 * fract(dot((_5235 * vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight))) + vec2(5.588237762451171875 * float(Globals.uFrameIndex & 3)), vec2(0.067110560834407806396484375, 0.005837149918079376220703125))));
                            float _4836 = 0.0;
                            int _4837 = 1;
                            float _4838;
                            bool _4839;
                            for (;;)
                            {
                                if (!(_4837 <= 256))
                                {
                                    _4838 = -1.0;
                                    break;
                                }
                                if (_4837 > _4905)
                                {
                                    _4838 = -1.0;
                                    break;
                                }
                                float _4941 = _4907 * (float(_4837) + _4924);
                                if (_4941 > 1.0)
                                {
                                    _4838 = -1.0;
                                    break;
                                }
                                vec2 _4946 = _5235 + (_4890 * _4941);
                                if (any(lessThan(_4946, vec2(0.0))))
                                {
                                    _4834 = true;
                                }
                                else
                                {
                                    _4834 = any(greaterThan(_4946, vec2(1.0)));
                                }
                                if (_4834)
                                {
                                    _4838 = -1.0;
                                    break;
                                }
                                float _4957 = _4857.z;
                                float _5276 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9435, _4946, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                vec2 _5279 = (_4946 * 2.0) - vec2(1.0);
                                vec3 _5291 = vec3(_9430, _9430, _5276);
                                float _4965 = _5291.z;
                                float _4966 = (1.0 / mix(1.0 / _4957, 1.0 / _4835.z, _4941)) - _4965;
                                if (_4966 > 0.0)
                                {
                                    _4839 = _4966 < (Globals.uScreenThickness + (_4965 * 0.0199999995529651641845703125));
                                }
                                else
                                {
                                    _4839 = false;
                                }
                                if (_4839)
                                {
                                    _4838 = _4836;
                                    float _4840 = _4941;
                                    int _4841 = 0;
                                    for (;;)
                                    {
                                        if (!(_4841 < 4))
                                        {
                                            break;
                                        }
                                        float _4988 = _4840;
                                        float _4990 = (_4838 + _4988) * 0.5;
                                        vec2 _4996 = _5235 + (_4890 * _4990);
                                        float _5313 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9435, _4996, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                        vec2 _5316 = (_4996 * 2.0) - vec2(1.0);
                                        if (((1.0 / mix(1.0 / _4957, 1.0 / _4835.z, _4990)) - vec3(_9430, _9430, _5313).z) > 0.0)
                                        {
                                            _4840 = _4990;
                                        }
                                        else
                                        {
                                            _4838 = _4990;
                                        }
                                        _4841++;
                                        continue;
                                    }
                                    _4838 = _4840;
                                    break;
                                }
                                _4836 = _4941;
                                _4837++;
                                continue;
                            }
                            if (_4838 <= 0.0)
                            {
                                _4833 = false;
                            }
                            else
                            {
                                vec2 _5026 = _5235 + (_4890 * _4838);
                                vec3 _5035 = (textureLod(_9437, _5026, 0.0).xyz * 2.0) - vec3(1.0);
                                vec3 _5340 = vec3(dot(Globals.uViewToWorld0, _5035), dot(Globals.uViewToWorld1, _5035), dot(Globals.uViewToWorld2, _5035));
                                if (dot(_5340, _4831) >= 0.0)
                                {
                                    _4833 = false;
                                }
                                else
                                {
                                    float _5362 = ((2.0 * Globals.uUnproject.z) * Globals.uUnproject.w) / ((Globals.uUnproject.w + Globals.uUnproject.z) - ((1.0 - (2.0 * textureLod(_9435, _5026, 0.0).x)) * (Globals.uUnproject.w - Globals.uUnproject.z)));
                                    vec2 _5365 = (_5026 * 2.0) - vec2(1.0);
                                    vec3 _5377 = vec3((_5365.x * _5362) / Globals.uUnproject.x, ((-1.0) * (_5365.y * _5362)) / Globals.uUnproject.y, _5362);
                                    vec3 _5060 = ((Globals.uCameraToCache + (Globals.uViewToWorld0 * _5377.x)) + (Globals.uViewToWorld1 * _5377.y)) + (Globals.uViewToWorld2 * _5377.z);
                                    float _5063 = _5060.x;
                                    float _5071 = _5060.y;
                                    float _5079 = _5060.z;
                                    vec3 _5084 = ((Globals.uColourWorldToView0 * (_5063 - Globals.uColourCameraToCache.x)) + (Globals.uColourWorldToView1 * (_5071 - Globals.uColourCameraToCache.y))) + (Globals.uColourWorldToView2 * (_5079 - Globals.uColourCameraToCache.z));
                                    if (Globals.uHasHistory == 0)
                                    {
                                        _4834 = true;
                                    }
                                    else
                                    {
                                        _4834 = _5084.z <= Globals.uUnproject.z;
                                    }
                                    if (_4834)
                                    {
                                        _4833 = false;
                                    }
                                    else
                                    {
                                        float _5385 = _5084.z;
                                        vec2 _5396 = (vec2((_5084.x * Globals.uUnproject.x) / _5385, ((-1.0) * (_5084.y * Globals.uUnproject.y)) / _5385) * 0.5) + vec2(0.5);
                                        if (any(lessThan(_5396, vec2(0.0))))
                                        {
                                            _4834 = true;
                                        }
                                        else
                                        {
                                            _4834 = any(greaterThan(_5396, vec2(1.0)));
                                        }
                                        if (_4834)
                                        {
                                            _4833 = false;
                                        }
                                        else
                                        {
                                            vec3 _5129 = ((Globals.uPrevWorldToView0 * (_5063 - Globals.uPrevCameraToCache.x)) + (Globals.uPrevWorldToView1 * (_5071 - Globals.uPrevCameraToCache.y))) + (Globals.uPrevWorldToView2 * (_5079 - Globals.uPrevCameraToCache.z));
                                            float _5130 = _5129.z;
                                            if (_5130 <= Globals.uUnproject.z)
                                            {
                                                _4833 = false;
                                            }
                                            else
                                            {
                                                float _5404 = _5129.z;
                                                vec4 _5163 = texelFetch(_9440, ivec3(clamp(ivec2(((vec2((_5129.x * Globals.uUnproject.x) / _5404, ((-1.0) * (_5129.y * Globals.uUnproject.y)) / _5404) * 0.5) + vec2(0.5)) * vec2(float(Globals.uScreenWidth), float(Globals.uScreenHeight))) / ivec2(Globals.uProbeStep), ivec2(0), ((ivec2(Globals.uScreenWidth, Globals.uScreenHeight) + ivec2(Globals.uProbeStep - 1)) / ivec2(Globals.uProbeStep)) - ivec2(1)), 0).xy, 0);
                                                if (_5163.w <= 0.0)
                                                {
                                                    _4834 = true;
                                                }
                                                else
                                                {
                                                    _4834 = abs(dot((_5163.xyz + Globals.uPrevCameraToCache) - _5060, normalize(((Globals.uViewToWorld0 * _5340.x) + (Globals.uViewToWorld1 * _5340.y)) + (Globals.uViewToWorld2 * _5340.z)))) > max(0.100000001490116119384765625, 2.0 * (((2.0 * _5130) * float(Globals.uProbeStep)) / (Globals.uUnproject.y * float(Globals.uScreenHeight))));
                                                }
                                                if (_4834)
                                                {
                                                    _4833 = false;
                                                }
                                                else
                                                {
                                                    vec4 _5207 = textureLod(_9442, _5396, 0.0);
                                                    if (_5207.w < 0.5)
                                                    {
                                                        _4833 = false;
                                                    }
                                                    else
                                                    {
                                                        vec3 _5213 = _5207.xyz;
                                                        float _5423 = max(_5207.x, max(_5207.y, _5207.z));
                                                        vec3 _5416;
                                                        if (_5423 > Globals.uMaxRayIntensity)
                                                        {
                                                            _5416 = _5213 * (Globals.uMaxRayIntensity / _5423);
                                                        }
                                                        else
                                                        {
                                                            _5416 = _5213;
                                                        }
                                                        _4554 = _5416;
                                                        _4833 = true;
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
                if (_4833)
                {
                    _4551 = 1;
                    _4552 = _4554;
                }
                else
                {
                    _4551 = 0;
                    _4552 = vec3(0.0);
                }
                _4553 = _4833;
            }
            else
            {
                _4553 = false;
                _4551 = 0;
                _4552 = vec3(0.0);
            }
            float _4555;
            if (!_4553)
            {
                _5434 = false;
                vec3 _4556;
                float _5435;
                {
                    _4556 = _9317;
                    if (Globals.uShadowLevels <= 0)
                    {
                        _5434 = true;
                        _5435 = 1.0;
                    }
                    else
                    {
                        vec3 _5458 = _9317 + ((worldNormal * Globals.uClipmapOrigin.data[0].w) * 1.5);
                        float _5469 = (Globals.uClipmapOrigin.data[0].w * float(Globals.uShadowResolution)) * float(1 << (Globals.uShadowLevels - 1));
                        int _5436 = 0;
                        float _5437 = 0.0;
                        bool _5438;
                        bool _5439;
                        float _5441;
                        float _5516;
                        bool _5518;
                        for (;;)
                        {
                            if (_5436 < 64)
                            {
                                _5438 = _5437 < _5469;
                            }
                            else
                            {
                                _5438 = false;
                            }
                            if (!_5438)
                            {
                                break;
                            }
                            vec3 _5486 = _5458 + (_4819 * _5437);
                            _5515 = false;
                            {
                                _5439 = false;
                                _5441 = Globals.uClipmapOrigin.data[0].w;
                                int _5517 = 0;
                                for (;;)
                                {
                                    bool _5529_ladder_break = false;
                                    {
                                        if (!(_5517 < Globals.uShadowLevels))
                                        {
                                            _5529_ladder_break = true;
                                        }
                                        else
                                        {
                                            vec3 _5544 = (_5486 - Globals.uClipmapOrigin.data[_5517].xyz) / vec3(Globals.uClipmapOrigin.data[_5517].w);
                                            if (any(lessThan(_5544, vec3(0.5))))
                                            {
                                                _5518 = true;
                                            }
                                            else
                                            {
                                                _5518 = any(greaterThan(_5544, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                            }
                                            if (!(_5518))
                                            {
                                                _5439 = true;
                                                _5441 = Globals.uClipmapOrigin.data[_5517].w;
                                                _5515 = true;
                                                _5516 = ((textureLod(_9444, vec3(_5544.x / float(Globals.uShadowResolution), _5544.y / float(Globals.uShadowResolution), ((float(_5517) * float(Globals.uShadowResolution)) + _5544.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_5517];
                                                _5529_ladder_break = true;
                                            }
                                        }
                                    }
                                    if (_5529_ladder_break)
                                    {
                                        break;
                                    }
                                    _5517++;
                                    continue;
                                }
                                if (!(_5515))
                                {
                                    _5515 = true;
                                    _5516 = 1000000.0;
                                }
                            }
                            if (!_5439)
                            {
                                _5434 = true;
                                _5435 = 1.0;
                                break;
                            }
                            float _5620 = (0.5 * _5441) * clamp(_5437 / max(2.0 * _5441, 9.9999999747524270787835121154785e-07), 0.0, 1.0);
                            float _5442 = max((_5437 + _5516) - _5620, 0.0);
                            if (_5516 < _5620)
                            {
                                _4556 = _5458 + (_4819 * _5442);
                                _5434 = true;
                                _5435 = 0.0;
                                break;
                            }
                            _5436++;
                            _5437 += max(_5516, _5441 * 0.25);
                            continue;
                        }
                        if (!(_5434))
                        {
                            _5434 = true;
                            _5435 = 1.0;
                        }
                    }
                }
                bool _4627 = _5435 <= 0.5;
                vec3 _4629 = world + (worldNormal * 0.100000001490116119384765625);
                float _4557;
                if (_4627)
                {
                    _4557 = length(_4556 - world);
                }
                else
                {
                    _4557 = 1000000015047466219876688855040.0;
                }
                vec3 _4638 = _4629 + Globals.uTraceOrigin;
                _5625 = false;
                float _5626;
                {
                    bool _5627;
                    if (Globals.uTerrainMap0.w < 0.5)
                    {
                        _5627 = true;
                    }
                    else
                    {
                        _5627 = _4819.z > (-0.00999999977648258209228515625);
                    }
                    if (_5627)
                    {
                        _5627 = true;
                    }
                    else
                    {
                        _5627 = Globals.uTerrainMap0.z <= 0.0;
                    }
                    if (_5627)
                    {
                        _5625 = true;
                        _5626 = -1.0;
                    }
                    else
                    {
                        float _5656 = 0.5 / Globals.uTerrainMap0.z;
                        float _5628 = 0.0;
                        int _5629 = 1;
                        float _5748;
                        bool _5773;
                        float _5811;
                        float _5836;
                        bool _5861;
                        float _5899;
                        for (;;)
                        {
                            if (!(_5629 <= 64))
                            {
                                break;
                            }
                            float _5668 = min(float(_5629) * _5656, 32.0);
                            vec3 _5670 = _4638 + (_4819 * _5668);
                            float _9206 = Globals.uTerrainMap1.z;
                            float _9207 = Globals.uTerrainMap1.w;
                            vec2 _9208 = Globals.uTerrainMap1.xy;
                            ivec2 _5772 = ivec2(floor((_5670.xy - Globals.uTerrainMap0.xy) * Globals.uTerrainMap0.z));
                            if (Globals.uTerrainMap0.w > 0.5)
                            {
                                _5773 = _5772.x >= 0;
                            }
                            else
                            {
                                _5773 = false;
                            }
                            if (_5773)
                            {
                                _5773 = _5772.y >= 0;
                            }
                            else
                            {
                                _5773 = false;
                            }
                            if (_5773)
                            {
                                _5773 = _5772.x < int(_9208.x);
                            }
                            else
                            {
                                _5773 = false;
                            }
                            if (_5773)
                            {
                                _5773 = _5772.y < int(_9208.y);
                            }
                            else
                            {
                                _5773 = false;
                            }
                            if (_5773)
                            {
                                vec4 _5758 = texelFetch(_9447, ivec3(_5772, 0).xy, 0);
                                float _5823 = floor((_5758.z * 255.0) + 0.5) + (floor((_5758.y * 255.0) + 0.5) * 256.0);
                                if (_5823 < 0.5)
                                {
                                    _5811 = -1000000015047466219876688855040.0;
                                }
                                else
                                {
                                    _5811 = _9206 + ((_5823 - 1.0) * _9207);
                                }
                                _5748 = _5811;
                            }
                            else
                            {
                                _5748 = -1000000015047466219876688855040.0;
                            }
                            if (_5670.z <= _5748)
                            {
                                float _5631 = _5628;
                                float _5632 = _5668;
                                int _5633 = 0;
                                for (;;)
                                {
                                    if (!(_5633 < 4))
                                    {
                                        break;
                                    }
                                    float _5686 = _5632;
                                    float _5688 = (_5631 + _5686) * 0.5;
                                    vec3 _5690 = _4638 + (_4819 * _5688);
                                    float _9218 = Globals.uTerrainMap1.z;
                                    float _9219 = Globals.uTerrainMap1.w;
                                    vec2 _9220 = Globals.uTerrainMap1.xy;
                                    ivec2 _5860 = ivec2(floor((_5690.xy - Globals.uTerrainMap0.xy) * Globals.uTerrainMap0.z));
                                    if (Globals.uTerrainMap0.w > 0.5)
                                    {
                                        _5861 = _5860.x >= 0;
                                    }
                                    else
                                    {
                                        _5861 = false;
                                    }
                                    if (_5861)
                                    {
                                        _5861 = _5860.y >= 0;
                                    }
                                    else
                                    {
                                        _5861 = false;
                                    }
                                    if (_5861)
                                    {
                                        _5861 = _5860.x < int(_9220.x);
                                    }
                                    else
                                    {
                                        _5861 = false;
                                    }
                                    if (_5861)
                                    {
                                        _5861 = _5860.y < int(_9220.y);
                                    }
                                    else
                                    {
                                        _5861 = false;
                                    }
                                    if (_5861)
                                    {
                                        vec4 _5846 = texelFetch(_9447, ivec3(_5860, 0).xy, 0);
                                        float _5911 = floor((_5846.z * 255.0) + 0.5) + (floor((_5846.y * 255.0) + 0.5) * 256.0);
                                        if (_5911 < 0.5)
                                        {
                                            _5899 = -1000000015047466219876688855040.0;
                                        }
                                        else
                                        {
                                            _5899 = _9218 + ((_5911 - 1.0) * _9219);
                                        }
                                        _5836 = _5899;
                                    }
                                    else
                                    {
                                        _5836 = -1000000015047466219876688855040.0;
                                    }
                                    if (_5690.z <= _5836)
                                    {
                                        _5632 = _5688;
                                    }
                                    else
                                    {
                                        _5631 = _5688;
                                    }
                                    _5633++;
                                    continue;
                                }
                                _5625 = true;
                                _5626 = _5632;
                                break;
                            }
                            if (_5668 >= 32.0)
                            {
                                break;
                            }
                            if (_5668 >= _4557)
                            {
                                break;
                            }
                            _5628 = _5668;
                            _5629++;
                            continue;
                        }
                        if (!(_5625))
                        {
                            _5625 = true;
                            _5626 = -1.0;
                        }
                    }
                }
                bool _4558;
                if (_5626 >= 0.0)
                {
                    if (!_4627)
                    {
                        _4558 = true;
                    }
                    else
                    {
                        _4558 = _4557 > _5626;
                    }
                }
                else
                {
                    _4558 = false;
                }
                if (_4558)
                {
                    vec3 _4655 = _4629 + (_4819 * _5626);
                    float _4661 = 0.5 * Globals.uClipmapOrigin.data[0].w;
                    vec3 _4559;
                    bool _5929;
                    {
                        _4559 = vec3(0.0);
                        if (Globals.uLookupBuckets <= 0)
                        {
                            _5929 = false;
                        }
                        else
                        {
                            ivec3 _5968 = ivec3(floor((_4655 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                            int _6315 = int((((uint(_5968.x) * 2376512323u) ^ (uint(_5968.y) * 3625334849u)) ^ (uint(_5968.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                            uvec2 _5973 = uvec2(textureSize(_9450, 0));
                            vec2 _5980 = vec2(float(_5973.x), float(_5973.y));
                            int _5932 = 0;
                            float _5933 = 0.0;
                            ivec2 _5934;
                            bool _5945;
                            bool _5946;
                            vec3 _5948[4];
                            float _5951;
                            ivec2 _6316;
                            for (;;)
                            {
                                if (!(_5932 <= uCells._member0[Globals.uLookupBuckets].y))
                                {
                                    break;
                                }
                                bool _5994 = _5932 == 0;
                                if (_5994)
                                {
                                    _5934 = uCells._member0[_6315];
                                }
                                else
                                {
                                    int _6320 = uCells._member0[Globals.uLookupBuckets].x + ((_5932 - 1) * 6);
                                    float _6337 = intBitsToFloat(uCellPages_1._member0[_6320 + 3]) + _4661;
                                    vec3 _6338 = _4655 - vec3(intBitsToFloat(uCellPages_1._member0[_6320]), intBitsToFloat(uCellPages_1._member0[_6320 + 1]), intBitsToFloat(uCellPages_1._member0[_6320 + 2]));
                                    if (dot(_6338, _6338) > (_6337 * _6337))
                                    {
                                        _6316 = ivec2(0);
                                    }
                                    else
                                    {
                                        _6316 = ivec2(uCellPages_1._member0[_6320 + 4], uCellPages_1._member0[_6320 + 5]);
                                    }
                                    _5934 = _6316;
                                }
                                int _5935 = 0;
                                float _5936 = _5933;
                                for (;;)
                                {
                                    bool _6005_ladder_break = false;
                                    {
                                        if (!(_5935 < _5934.y))
                                        {
                                            _6005_ladder_break = true;
                                        }
                                        else
                                        {
                                            int _6016 = _5934.x + _5935;
                                            int _6019 = uCellPages_1._member0[_6016] * 10;
                                            if (!((uPages._member0[_6019 + 5].w > 0.5) == _5994))
                                            {
                                                int _6028 = _6019 + 9;
                                                vec3 _6032 = _4655 - uPages._member0[_6028].xyz;
                                                float _6034 = uPages._member0[_6028].w + _4661;
                                                if (!(dot(_6032, _6032) > (_6034 * _6034)))
                                                {
                                                    int _6354 = uCellPages_1._member0[_6016] * 10;
                                                    vec4 _5943 = uPages._member0[_6354];
                                                    vec4 _5944 = uPages._member0[_6354 + 1];
                                                    int _6360 = _6354 + 2;
                                                    int _6363 = _6354 + 3;
                                                    int _6366 = _6354 + 4;
                                                    int _6372 = _6354 + 6;
                                                    int _6375 = _6354 + 7;
                                                    int _6378 = _6354 + 8;
                                                    vec3 _6385 = _4655 - vec3(uPages._member0[_6372].w, uPages._member0[_6375].w, uPages._member0[_6378].w);
                                                    vec3 _6398 = vec3(dot(uPages._member0[_6372].xyz, _6385), dot(uPages._member0[_6375].xyz, _6385), dot(uPages._member0[_6378].xyz, _6385)) - uPages._member0[_6360].xyz;
                                                    vec2 _6402 = max(vec2(uPages._member0[_6360].w, uPages._member0[_6363].w), vec2(9.9999999747524270787835121154785e-07));
                                                    vec2 _5938 = _6402;
                                                    vec2 _5937 = vec2(dot(_6398, uPages._member0[_6363].xyz), dot(_6398, uPages._member0[_6366].xyz)) / _6402;
                                                    float _5939 = -dot(_6398, uPages._member0[_6354 + 5].xyz);
                                                    float _5940 = uPages._member0[_6366].w;
                                                    float _6043 = dot(uPages._member0[_6354 + 5].xyz, vec3(uPages._member0[_6372].z, uPages._member0[_6375].z, uPages._member0[_6378].z));
                                                    if (!(_6043 < 0.100000001490116119384765625))
                                                    {
                                                        float _6048 = Globals.uClipmapOrigin.data[0].w * 0.25;
                                                        vec2 _6051 = vec2(_6048) / _5938;
                                                        if (abs(_5937.x) > (1.0 + _6051.x))
                                                        {
                                                            _5945 = true;
                                                        }
                                                        else
                                                        {
                                                            _5945 = abs(_5937.y) > (1.0 + _6051.y);
                                                        }
                                                        if (!(_5945))
                                                        {
                                                            if (_5939 < (Globals.uClipmapOrigin.data[0].w * (-0.25)))
                                                            {
                                                                _5946 = true;
                                                            }
                                                            else
                                                            {
                                                                _5946 = _5939 > (_5940 + _6048);
                                                            }
                                                            if (!(_5946))
                                                            {
                                                                vec2 _6095 = (_5944.xy + (((clamp(_5937, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _5944.zw)) - vec2(0.5);
                                                                vec2 _6096 = floor(_6095);
                                                                vec2 _6097 = _6095 - _6096;
                                                                vec2 _6103 = _5943.zw / max(_5944.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                float _6107 = _5939 / max(_5940, 9.9999999747524270787835121154785e-07);
                                                                float _6111 = _4661 / max(0.5 * _5940, 9.9999999747524270787835121154785e-07);
                                                                vec4 _5947 = vec4(0.0);
                                                                int _5950 = 0;
                                                                for (;;)
                                                                {
                                                                    if (!(_5950 < 4))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _6126 = vec2(float(_5950 & 1), float(_5950 >> 1));
                                                                    vec2 _6129 = (_6096 + _6126) + vec2(0.5);
                                                                    vec2 _6130 = _6129 / _5980;
                                                                    if (textureLod(_9452, _6130, 0.0).w >= 0.5)
                                                                    {
                                                                        _5951 = 1.0;
                                                                    }
                                                                    else
                                                                    {
                                                                        _5951 = 0.0;
                                                                    }
                                                                    vec2 _6159 = mix(vec2(1.0) - _6097, _6097, _6126);
                                                                    _5947[_5950] = ((_6159.x * _6159.y) * _5951) * (1.0 - clamp((abs(_6107 - textureLod(_9454, _6130, 0.0).x) - _6111) / (0.25 * _6111), 0.0, 1.0));
                                                                    _5948[_5950] = textureLod(_9456, (floor(_5943.xy + ((_6129 - _5944.xy) * _6103)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                    _5950++;
                                                                    continue;
                                                                }
                                                                float _6206 = ((_5947.x + _5947.y) + _5947.z) + _5947.w;
                                                                float _6207 = (_6043 * _6043) * _6206;
                                                                if (!(_6207 <= 0.0))
                                                                {
                                                                    _4559 += (max(((((_5948[0] * _5947.x) + (_5948[1] * _5947.y)) + (_5948[2] * _5947.z)) + (_5948[3] * _5947.w)) / vec3(_6206), vec3(0.0)) * _6207);
                                                                    _5936 += _6207;
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (_6005_ladder_break)
                                    {
                                        break;
                                    }
                                    _5935++;
                                    continue;
                                }
                                _5932++;
                                _5933 = _5936;
                                continue;
                            }
                            if (_5933 <= 0.0)
                            {
                                _4559 = vec3(0.0);
                                _5929 = false;
                            }
                            else
                            {
                                _4559 /= vec3(_5933);
                                _5929 = true;
                            }
                        }
                    }
                    if (_5929)
                    {
                        vec3 _4667 = _4559 * Globals.uBounceScale;
                        float _6420 = max(_4667.x, max(_4667.y, _4667.z));
                        vec3 _6413;
                        if (_6420 > Globals.uMaxRayIntensity)
                        {
                            _6413 = _4667 * (Globals.uMaxRayIntensity / _6420);
                        }
                        else
                        {
                            _6413 = _4667;
                        }
                        _9230 = _6413;
                        _9231 = 1.0;
                        _9234 = true;
                        _4553 = true;
                        _4551 = 2;
                        _4552 = _4667;
                    }
                    _4558 = false;
                }
                else
                {
                    _4558 = _4627;
                }
                if (_4553)
                {
                    _4555 = 1.0;
                }
                else
                {
                    if (_4558)
                    {
                        float _4694 = 1.5 * Globals.uClipmapOrigin.data[0].w;
                        vec3 _4707 = world + Globals.uTraceOrigin;
                        bool _6554;
                        {
                            float _9104 = Globals.uShelterMap1.z;
                            float _9105 = Globals.uShelterMap1.w;
                            float _9106 = Globals.uShelterMap2.x;
                            float _9107 = Globals.uShelterMap2.y;
                            ivec2 _6619 = ivec2(floor((_4707.xy - Globals.uShelterMap0.xy) * Globals.uShelterMap0.z));
                            vec2 _9150 = Globals.uShelterMap1.xy;
                            bool _6620;
                            if (Globals.uShelterMap0.w > 0.5)
                            {
                                _6620 = _6619.x >= 0;
                            }
                            else
                            {
                                _6620 = false;
                            }
                            if (_6620)
                            {
                                _6620 = _6619.y >= 0;
                            }
                            else
                            {
                                _6620 = false;
                            }
                            if (_6620)
                            {
                                _6620 = _6619.x < int(_9150.x);
                            }
                            else
                            {
                                _6620 = false;
                            }
                            if (_6620)
                            {
                                _6620 = _6619.y < int(_9150.y);
                            }
                            else
                            {
                                _6620 = false;
                            }
                            if (!_6620)
                            {
                                _6554 = false;
                            }
                            else
                            {
                                vec4 _6603 = texelFetch(_9459, ivec3(_6619, 0).xy, 0);
                                float _9154 = _9104;
                                float _9155 = _9105;
                                float _6670 = floor((_6603.z * 255.0) + 0.5) + (floor((_6603.y * 255.0) + 0.5) * 256.0);
                                float _6658;
                                if (_6670 < 0.5)
                                {
                                    _6658 = -1000000015047466219876688855040.0;
                                }
                                else
                                {
                                    _6658 = _9154 + ((_6670 - 1.0) * _9155);
                                }
                                float _6606 = _4707.z;
                                float _9159 = _9107;
                                bool _6683;
                                if (_6658 > (_6606 + _9106))
                                {
                                    _6683 = _6658 < (_6606 + _9159);
                                }
                                else
                                {
                                    _6683 = false;
                                }
                                _6554 = _6683;
                            }
                        }
                        if (!_6554)
                        {
                            vec3 _4714 = _4556 + Globals.uTraceOrigin;
                            bool _6699;
                            {
                                float _9042 = Globals.uShelterMap1.z;
                                float _9043 = Globals.uShelterMap1.w;
                                float _9044 = Globals.uShelterMap2.x;
                                float _9045 = Globals.uShelterMap2.y;
                                ivec2 _6764 = ivec2(floor((_4714.xy - Globals.uShelterMap0.xy) * Globals.uShelterMap0.z));
                                vec2 _9090 = Globals.uShelterMap1.xy;
                                bool _6765;
                                if (Globals.uShelterMap0.w > 0.5)
                                {
                                    _6765 = _6764.x >= 0;
                                }
                                else
                                {
                                    _6765 = false;
                                }
                                if (_6765)
                                {
                                    _6765 = _6764.y >= 0;
                                }
                                else
                                {
                                    _6765 = false;
                                }
                                if (_6765)
                                {
                                    _6765 = _6764.x < int(_9090.x);
                                }
                                else
                                {
                                    _6765 = false;
                                }
                                if (_6765)
                                {
                                    _6765 = _6764.y < int(_9090.y);
                                }
                                else
                                {
                                    _6765 = false;
                                }
                                if (!_6765)
                                {
                                    _6699 = false;
                                }
                                else
                                {
                                    vec4 _6748 = texelFetch(_9459, ivec3(_6764, 0).xy, 0);
                                    float _9094 = _9042;
                                    float _9095 = _9043;
                                    float _6815 = floor((_6748.z * 255.0) + 0.5) + (floor((_6748.y * 255.0) + 0.5) * 256.0);
                                    float _6803;
                                    if (_6815 < 0.5)
                                    {
                                        _6803 = -1000000015047466219876688855040.0;
                                    }
                                    else
                                    {
                                        _6803 = _9094 + ((_6815 - 1.0) * _9095);
                                    }
                                    float _6751 = _4714.z;
                                    float _9099 = _9045;
                                    bool _6828;
                                    if (_6803 > (_6751 + _9044))
                                    {
                                        _6828 = _6803 < (_6751 + _9099);
                                    }
                                    else
                                    {
                                        _6828 = false;
                                    }
                                    _6699 = _6828;
                                }
                            }
                            _4553 = _6699;
                        }
                        else
                        {
                            _4553 = false;
                        }
                        float _4563;
                        if (_4553)
                        {
                            _9233 += 1.0;
                            _9236 = true;
                            _4563 = 0.0;
                        }
                        else
                        {
                            _4563 = smoothstep(_4694, 2.0 * Globals.uClipmapOrigin.data[0].w, length(_4556 - world)) * smoothstep(0.75 * Globals.uClipmapOrigin.data[0].w, _4694, dot(_4556 - world, worldNormal));
                        }
                        vec3 _4564;
                        if (_4563 > 0.0)
                        {
                            vec3 _6844;
                            {
                                _6891 = false;
                                bool _6845;
                                float _6847;
                                {
                                    _6845 = false;
                                    _6847 = Globals.uClipmapOrigin.data[0].w;
                                    int _6893 = 0;
                                    bool _6894;
                                    for (;;)
                                    {
                                        bool _6905_ladder_break = false;
                                        {
                                            if (!(_6893 < Globals.uShadowLevels))
                                            {
                                                _6905_ladder_break = true;
                                            }
                                            else
                                            {
                                                vec3 _6920 = (_4556 - Globals.uClipmapOrigin.data[_6893].xyz) / vec3(Globals.uClipmapOrigin.data[_6893].w);
                                                if (any(lessThan(_6920, vec3(0.5))))
                                                {
                                                    _6894 = true;
                                                }
                                                else
                                                {
                                                    _6894 = any(greaterThan(_6920, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                }
                                                if (!(_6894))
                                                {
                                                    _6845 = true;
                                                    _6847 = Globals.uClipmapOrigin.data[_6893].w;
                                                    _6891 = true;
                                                    _6905_ladder_break = true;
                                                }
                                            }
                                        }
                                        if (_6905_ladder_break)
                                        {
                                            break;
                                        }
                                        _6893++;
                                        continue;
                                    }
                                    if (!(_6891))
                                    {
                                        _6891 = true;
                                    }
                                }
                                if (!_6845)
                                {
                                    _6844 = vec3(0.0);
                                }
                                else
                                {
                                    float _6861 = 0.5 * _6847;
                                    vec3 _6862 = vec3(_6861, 0.0, 0.0);
                                    vec3 _6863 = _4556 + _6862;
                                    _6989 = false;
                                    float _6990;
                                    {
                                        int _6991 = 0;
                                        bool _6992;
                                        for (;;)
                                        {
                                            bool _7003_ladder_break = false;
                                            {
                                                if (!(_6991 < Globals.uShadowLevels))
                                                {
                                                    _7003_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7018 = (_6863 - Globals.uClipmapOrigin.data[_6991].xyz) / vec3(Globals.uClipmapOrigin.data[_6991].w);
                                                    if (any(lessThan(_7018, vec3(0.5))))
                                                    {
                                                        _6992 = true;
                                                    }
                                                    else
                                                    {
                                                        _6992 = any(greaterThan(_7018, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_6992))
                                                    {
                                                        _6989 = true;
                                                        _6990 = ((textureLod(_9444, vec3(_7018.x / float(Globals.uShadowResolution), _7018.y / float(Globals.uShadowResolution), ((float(_6991) * float(Globals.uShadowResolution)) + _7018.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6991];
                                                        _7003_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7003_ladder_break)
                                            {
                                                break;
                                            }
                                            _6991++;
                                            continue;
                                        }
                                        if (!(_6989))
                                        {
                                            _6989 = true;
                                            _6990 = 1000000.0;
                                        }
                                    }
                                    vec3 _6865 = _4556 - _6862;
                                    _7087 = false;
                                    float _7088;
                                    {
                                        int _7089 = 0;
                                        bool _7090;
                                        for (;;)
                                        {
                                            bool _7101_ladder_break = false;
                                            {
                                                if (!(_7089 < Globals.uShadowLevels))
                                                {
                                                    _7101_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7116 = (_6865 - Globals.uClipmapOrigin.data[_7089].xyz) / vec3(Globals.uClipmapOrigin.data[_7089].w);
                                                    if (any(lessThan(_7116, vec3(0.5))))
                                                    {
                                                        _7090 = true;
                                                    }
                                                    else
                                                    {
                                                        _7090 = any(greaterThan(_7116, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7090))
                                                    {
                                                        _7087 = true;
                                                        _7088 = ((textureLod(_9444, vec3(_7116.x / float(Globals.uShadowResolution), _7116.y / float(Globals.uShadowResolution), ((float(_7089) * float(Globals.uShadowResolution)) + _7116.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7089];
                                                        _7101_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7101_ladder_break)
                                            {
                                                break;
                                            }
                                            _7089++;
                                            continue;
                                        }
                                        if (!(_7087))
                                        {
                                            _7087 = true;
                                            _7088 = 1000000.0;
                                        }
                                    }
                                    vec3 _6868 = vec3(0.0, _6861, 0.0);
                                    vec3 _6869 = _4556 + _6868;
                                    _7185 = false;
                                    float _7186;
                                    {
                                        int _7187 = 0;
                                        bool _7188;
                                        for (;;)
                                        {
                                            bool _7199_ladder_break = false;
                                            {
                                                if (!(_7187 < Globals.uShadowLevels))
                                                {
                                                    _7199_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7214 = (_6869 - Globals.uClipmapOrigin.data[_7187].xyz) / vec3(Globals.uClipmapOrigin.data[_7187].w);
                                                    if (any(lessThan(_7214, vec3(0.5))))
                                                    {
                                                        _7188 = true;
                                                    }
                                                    else
                                                    {
                                                        _7188 = any(greaterThan(_7214, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7188))
                                                    {
                                                        _7185 = true;
                                                        _7186 = ((textureLod(_9444, vec3(_7214.x / float(Globals.uShadowResolution), _7214.y / float(Globals.uShadowResolution), ((float(_7187) * float(Globals.uShadowResolution)) + _7214.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7187];
                                                        _7199_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7199_ladder_break)
                                            {
                                                break;
                                            }
                                            _7187++;
                                            continue;
                                        }
                                        if (!(_7185))
                                        {
                                            _7185 = true;
                                            _7186 = 1000000.0;
                                        }
                                    }
                                    vec3 _6871 = _4556 - _6868;
                                    _7283 = false;
                                    float _7284;
                                    {
                                        int _7285 = 0;
                                        bool _7286;
                                        for (;;)
                                        {
                                            bool _7297_ladder_break = false;
                                            {
                                                if (!(_7285 < Globals.uShadowLevels))
                                                {
                                                    _7297_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7312 = (_6871 - Globals.uClipmapOrigin.data[_7285].xyz) / vec3(Globals.uClipmapOrigin.data[_7285].w);
                                                    if (any(lessThan(_7312, vec3(0.5))))
                                                    {
                                                        _7286 = true;
                                                    }
                                                    else
                                                    {
                                                        _7286 = any(greaterThan(_7312, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7286))
                                                    {
                                                        _7283 = true;
                                                        _7284 = ((textureLod(_9444, vec3(_7312.x / float(Globals.uShadowResolution), _7312.y / float(Globals.uShadowResolution), ((float(_7285) * float(Globals.uShadowResolution)) + _7312.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7285];
                                                        _7297_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7297_ladder_break)
                                            {
                                                break;
                                            }
                                            _7285++;
                                            continue;
                                        }
                                        if (!(_7283))
                                        {
                                            _7283 = true;
                                            _7284 = 1000000.0;
                                        }
                                    }
                                    vec3 _6874 = vec3(0.0, 0.0, _6861);
                                    vec3 _6875 = _4556 + _6874;
                                    _7381 = false;
                                    float _7382;
                                    {
                                        int _7383 = 0;
                                        bool _7384;
                                        for (;;)
                                        {
                                            bool _7395_ladder_break = false;
                                            {
                                                if (!(_7383 < Globals.uShadowLevels))
                                                {
                                                    _7395_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7410 = (_6875 - Globals.uClipmapOrigin.data[_7383].xyz) / vec3(Globals.uClipmapOrigin.data[_7383].w);
                                                    if (any(lessThan(_7410, vec3(0.5))))
                                                    {
                                                        _7384 = true;
                                                    }
                                                    else
                                                    {
                                                        _7384 = any(greaterThan(_7410, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7384))
                                                    {
                                                        _7381 = true;
                                                        _7382 = ((textureLod(_9444, vec3(_7410.x / float(Globals.uShadowResolution), _7410.y / float(Globals.uShadowResolution), ((float(_7383) * float(Globals.uShadowResolution)) + _7410.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7383];
                                                        _7395_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7395_ladder_break)
                                            {
                                                break;
                                            }
                                            _7383++;
                                            continue;
                                        }
                                        if (!(_7381))
                                        {
                                            _7381 = true;
                                            _7382 = 1000000.0;
                                        }
                                    }
                                    vec3 _6877 = _4556 - _6874;
                                    _7479 = false;
                                    float _7480;
                                    {
                                        int _7481 = 0;
                                        bool _7482;
                                        for (;;)
                                        {
                                            bool _7493_ladder_break = false;
                                            {
                                                if (!(_7481 < Globals.uShadowLevels))
                                                {
                                                    _7493_ladder_break = true;
                                                }
                                                else
                                                {
                                                    vec3 _7508 = (_6877 - Globals.uClipmapOrigin.data[_7481].xyz) / vec3(Globals.uClipmapOrigin.data[_7481].w);
                                                    if (any(lessThan(_7508, vec3(0.5))))
                                                    {
                                                        _7482 = true;
                                                    }
                                                    else
                                                    {
                                                        _7482 = any(greaterThan(_7508, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                    }
                                                    if (!(_7482))
                                                    {
                                                        _7479 = true;
                                                        _7480 = ((textureLod(_9444, vec3(_7508.x / float(Globals.uShadowResolution), _7508.y / float(Globals.uShadowResolution), ((float(_7481) * float(Globals.uShadowResolution)) + _7508.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_7481];
                                                        _7493_ladder_break = true;
                                                    }
                                                }
                                            }
                                            if (_7493_ladder_break)
                                            {
                                                break;
                                            }
                                            _7481++;
                                            continue;
                                        }
                                        if (!(_7479))
                                        {
                                            _7479 = true;
                                            _7480 = 1000000.0;
                                        }
                                    }
                                    vec3 _6880 = vec3(_6990 - _7088, _7186 - _7284, _7382 - _7480);
                                    float _6881 = dot(_6880, _6880);
                                    vec3 _6851;
                                    if (_6881 < 1.0000000133514319600180897396058e-10)
                                    {
                                        _6851 = vec3(0.0);
                                    }
                                    else
                                    {
                                        _6851 = _6880 * inversesqrt(_6881);
                                    }
                                    _6844 = _6851;
                                }
                            }
                            if (dot(_6844, _4819) > 0.0)
                            {
                                _4564 = -_6844;
                            }
                            else
                            {
                                _4564 = _6844;
                            }
                        }
                        else
                        {
                            _4564 = vec3(0.0);
                        }
                        if (_4563 <= 0.0)
                        {
                            _4555 = 0.0;
                        }
                        else
                        {
                            vec3 _4565;
                            if (dot(_4564, _4564) > 0.5)
                            {
                                float _4746 = 0.5 * Globals.uClipmapOrigin.data[0].w;
                                bool _7582;
                                {
                                    _4565 = vec3(0.0);
                                    if (Globals.uLookupBuckets <= 0)
                                    {
                                        _7582 = false;
                                    }
                                    else
                                    {
                                        ivec3 _7621 = ivec3(floor((_4556 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                        int _7968 = int((((uint(_7621.x) * 2376512323u) ^ (uint(_7621.y) * 3625334849u)) ^ (uint(_7621.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                        uvec2 _7626 = uvec2(textureSize(_9450, 0));
                                        vec2 _7633 = vec2(float(_7626.x), float(_7626.y));
                                        int _7585 = 0;
                                        float _7586 = 0.0;
                                        ivec2 _7587;
                                        bool _7598;
                                        bool _7599;
                                        vec3 _7601[4];
                                        float _7604;
                                        ivec2 _7969;
                                        for (;;)
                                        {
                                            if (!(_7585 <= uCells._member0[Globals.uLookupBuckets].y))
                                            {
                                                break;
                                            }
                                            bool _7647 = _7585 == 0;
                                            if (_7647)
                                            {
                                                _7587 = uCells._member0[_7968];
                                            }
                                            else
                                            {
                                                int _7973 = uCells._member0[Globals.uLookupBuckets].x + ((_7585 - 1) * 6);
                                                float _7990 = intBitsToFloat(uCellPages_1._member0[_7973 + 3]) + _4746;
                                                vec3 _7991 = _4556 - vec3(intBitsToFloat(uCellPages_1._member0[_7973]), intBitsToFloat(uCellPages_1._member0[_7973 + 1]), intBitsToFloat(uCellPages_1._member0[_7973 + 2]));
                                                if (dot(_7991, _7991) > (_7990 * _7990))
                                                {
                                                    _7969 = ivec2(0);
                                                }
                                                else
                                                {
                                                    _7969 = ivec2(uCellPages_1._member0[_7973 + 4], uCellPages_1._member0[_7973 + 5]);
                                                }
                                                _7587 = _7969;
                                            }
                                            int _7588 = 0;
                                            float _7589 = _7586;
                                            for (;;)
                                            {
                                                bool _7658_ladder_break = false;
                                                {
                                                    if (!(_7588 < _7587.y))
                                                    {
                                                        _7658_ladder_break = true;
                                                    }
                                                    else
                                                    {
                                                        int _7669 = _7587.x + _7588;
                                                        int _7672 = uCellPages_1._member0[_7669] * 10;
                                                        if (!((uPages._member0[_7672 + 5].w > 0.5) == _7647))
                                                        {
                                                            int _7681 = _7672 + 9;
                                                            vec3 _7685 = _4556 - uPages._member0[_7681].xyz;
                                                            float _7687 = uPages._member0[_7681].w + _4746;
                                                            if (!(dot(_7685, _7685) > (_7687 * _7687)))
                                                            {
                                                                int _8007 = uCellPages_1._member0[_7669] * 10;
                                                                vec4 _7596 = uPages._member0[_8007];
                                                                vec4 _7597 = uPages._member0[_8007 + 1];
                                                                int _8013 = _8007 + 2;
                                                                int _8016 = _8007 + 3;
                                                                int _8019 = _8007 + 4;
                                                                int _8025 = _8007 + 6;
                                                                int _8028 = _8007 + 7;
                                                                int _8031 = _8007 + 8;
                                                                vec3 _8038 = _4556 - vec3(uPages._member0[_8025].w, uPages._member0[_8028].w, uPages._member0[_8031].w);
                                                                vec3 _8051 = vec3(dot(uPages._member0[_8025].xyz, _8038), dot(uPages._member0[_8028].xyz, _8038), dot(uPages._member0[_8031].xyz, _8038)) - uPages._member0[_8013].xyz;
                                                                vec2 _8055 = max(vec2(uPages._member0[_8013].w, uPages._member0[_8016].w), vec2(9.9999999747524270787835121154785e-07));
                                                                vec2 _7591 = _8055;
                                                                vec2 _7590 = vec2(dot(_8051, uPages._member0[_8016].xyz), dot(_8051, uPages._member0[_8019].xyz)) / _8055;
                                                                float _7592 = -dot(_8051, uPages._member0[_8007 + 5].xyz);
                                                                float _7593 = uPages._member0[_8019].w;
                                                                float _7696 = dot(uPages._member0[_8007 + 5].xyz, vec3(dot(uPages._member0[_8025].xyz, _4564), dot(uPages._member0[_8028].xyz, _4564), dot(uPages._member0[_8031].xyz, _4564)));
                                                                if (!(_7696 < 0.100000001490116119384765625))
                                                                {
                                                                    float _7701 = Globals.uClipmapOrigin.data[0].w * 0.25;
                                                                    vec2 _7704 = vec2(_7701) / _7591;
                                                                    if (abs(_7590.x) > (1.0 + _7704.x))
                                                                    {
                                                                        _7598 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _7598 = abs(_7590.y) > (1.0 + _7704.y);
                                                                    }
                                                                    if (!(_7598))
                                                                    {
                                                                        if (_7592 < (Globals.uClipmapOrigin.data[0].w * (-0.25)))
                                                                        {
                                                                            _7599 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _7599 = _7592 > (_7593 + _7701);
                                                                        }
                                                                        if (!(_7599))
                                                                        {
                                                                            vec2 _7748 = (_7597.xy + (((clamp(_7590, vec2(-1.0), vec2(1.0)) * 0.5) + vec2(0.5)) * _7597.zw)) - vec2(0.5);
                                                                            vec2 _7749 = floor(_7748);
                                                                            vec2 _7750 = _7748 - _7749;
                                                                            vec2 _7756 = _7596.zw / max(_7597.zw, vec2(9.9999999747524270787835121154785e-07));
                                                                            float _7760 = _7592 / max(_7593, 9.9999999747524270787835121154785e-07);
                                                                            float _7764 = _4746 / max(0.5 * _7593, 9.9999999747524270787835121154785e-07);
                                                                            vec4 _7600 = vec4(0.0);
                                                                            int _7603 = 0;
                                                                            for (;;)
                                                                            {
                                                                                if (!(_7603 < 4))
                                                                                {
                                                                                    break;
                                                                                }
                                                                                vec2 _7779 = vec2(float(_7603 & 1), float(_7603 >> 1));
                                                                                vec2 _7782 = (_7749 + _7779) + vec2(0.5);
                                                                                vec2 _7783 = _7782 / _7633;
                                                                                if (textureLod(_9452, _7783, 0.0).w >= 0.5)
                                                                                {
                                                                                    _7604 = 1.0;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _7604 = 0.0;
                                                                                }
                                                                                vec2 _7812 = mix(vec2(1.0) - _7750, _7750, _7779);
                                                                                _7600[_7603] = ((_7812.x * _7812.y) * _7604) * (1.0 - clamp((abs(_7760 - textureLod(_9454, _7783, 0.0).x) - _7764) / (0.25 * _7764), 0.0, 1.0));
                                                                                _7601[_7603] = textureLod(_9456, (floor(_7596.xy + ((_7782 - _7597.xy) * _7756)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                                _7603++;
                                                                                continue;
                                                                            }
                                                                            float _7859 = ((_7600.x + _7600.y) + _7600.z) + _7600.w;
                                                                            float _7860 = (_7696 * _7696) * _7859;
                                                                            if (!(_7860 <= 0.0))
                                                                            {
                                                                                _4565 += (max(((((_7601[0] * _7600.x) + (_7601[1] * _7600.y)) + (_7601[2] * _7600.z)) + (_7601[3] * _7600.w)) / vec3(_7859), vec3(0.0)) * _7860);
                                                                                _7589 += _7860;
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                                if (_7658_ladder_break)
                                                {
                                                    break;
                                                }
                                                _7588++;
                                                continue;
                                            }
                                            _7585++;
                                            _7586 = _7589;
                                            continue;
                                        }
                                        if (_7586 <= 0.0)
                                        {
                                            _4565 = vec3(0.0);
                                            _7582 = false;
                                        }
                                        else
                                        {
                                            _4565 /= vec3(_7586);
                                            _7582 = true;
                                        }
                                    }
                                }
                                _4553 = _7582;
                            }
                            else
                            {
                                _4553 = false;
                            }
                            if (_4553)
                            {
                                vec3 _4777 = _4565 * Globals.uBounceScale;
                                float _8447 = max(_4777.x, max(_4777.y, _4777.z));
                                vec3 _8440;
                                if (_8447 > Globals.uMaxRayIntensity)
                                {
                                    _8440 = _4777 * (Globals.uMaxRayIntensity / _8447);
                                }
                                else
                                {
                                    _8440 = _4777;
                                }
                                _9230 = _8440;
                                _9231 = _4563;
                                _9234 = true;
                                _4551 = 2;
                                _4552 = _4777;
                                _4555 = _4563;
                            }
                            else
                            {
                                vec2 _4561;
                                bool _8071;
                                {
                                    _4561 = vec2(0.0);
                                    float _4562 = 1000000000.0;
                                    if (Globals.uLookupBuckets <= 0)
                                    {
                                        _8071 = false;
                                    }
                                    else
                                    {
                                        ivec3 _8112 = ivec3(floor((_4556 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                        int _8324 = int((((uint(_8112.x) * 2376512323u) ^ (uint(_8112.y) * 3625334849u)) ^ (uint(_8112.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                        uvec2 _8117 = uvec2(textureSize(_9450, 0));
                                        vec2 _8124 = vec2(float(_8117.x), float(_8117.y));
                                        bool _8074 = false;
                                        bool _8075 = false;
                                        int _8076 = 0;
                                        bool _8077;
                                        ivec2 _8078;
                                        bool _8082;
                                        bool _8091;
                                        bool _8092;
                                        bool _8093;
                                        bool _8094;
                                        bool _8095;
                                        ivec2 _8325;
                                        for (;;)
                                        {
                                            if (_8076 <= uCells._member0[Globals.uLookupBuckets].y)
                                            {
                                                _8077 = !_8074;
                                            }
                                            else
                                            {
                                                _8077 = false;
                                            }
                                            if (!_8077)
                                            {
                                                break;
                                            }
                                            bool _8144 = _8076 == 0;
                                            if (_8144)
                                            {
                                                _8078 = uCells._member0[_8324];
                                            }
                                            else
                                            {
                                                int _8329 = uCells._member0[Globals.uLookupBuckets].x + ((_8076 - 1) * 6);
                                                float _8345 = intBitsToFloat(uCellPages_1._member0[_8329 + 3]);
                                                vec3 _8347 = _4556 - vec3(intBitsToFloat(uCellPages_1._member0[_8329]), intBitsToFloat(uCellPages_1._member0[_8329 + 1]), intBitsToFloat(uCellPages_1._member0[_8329 + 2]));
                                                if (dot(_8347, _8347) > (_8345 * _8345))
                                                {
                                                    _8325 = ivec2(0);
                                                }
                                                else
                                                {
                                                    _8325 = ivec2(uCellPages_1._member0[_8329 + 4], uCellPages_1._member0[_8329 + 5]);
                                                }
                                                _8078 = _8325;
                                            }
                                            bool _8079 = _8074;
                                            bool _8080 = _8075;
                                            int _8081 = 0;
                                            for (;;)
                                            {
                                                bool _8156_ladder_break = false;
                                                {
                                                    if (_8081 < _8078.y)
                                                    {
                                                        _8082 = !_8079;
                                                    }
                                                    else
                                                    {
                                                        _8082 = false;
                                                    }
                                                    if (!_8082)
                                                    {
                                                        _8156_ladder_break = true;
                                                    }
                                                    else
                                                    {
                                                        int _8173 = _8078.x + _8081;
                                                        int _8176 = uCellPages_1._member0[_8173] * 10;
                                                        if (!((uPages._member0[_8176 + 5].w > 0.5) == _8144))
                                                        {
                                                            int _8185 = _8176 + 9;
                                                            vec3 _8189 = _4556 - uPages._member0[_8185].xyz;
                                                            if (!(dot(_8189, _8189) > (uPages._member0[_8185].w * uPages._member0[_8185].w)))
                                                            {
                                                                vec3 _8196 = -_4819;
                                                                int _8363 = uCellPages_1._member0[_8173] * 10;
                                                                vec4 _8089 = uPages._member0[_8363];
                                                                vec4 _8090 = uPages._member0[_8363 + 1];
                                                                int _8369 = _8363 + 2;
                                                                int _8372 = _8363 + 3;
                                                                int _8375 = _8363 + 4;
                                                                int _8381 = _8363 + 6;
                                                                int _8384 = _8363 + 7;
                                                                int _8387 = _8363 + 8;
                                                                vec3 _8394 = _4556 - vec3(uPages._member0[_8381].w, uPages._member0[_8384].w, uPages._member0[_8387].w);
                                                                vec3 _8088 = vec3(dot(uPages._member0[_8381].xyz, _8196), dot(uPages._member0[_8384].xyz, _8196), dot(uPages._member0[_8387].xyz, _8196));
                                                                vec3 _8407 = vec3(dot(uPages._member0[_8381].xyz, _8394), dot(uPages._member0[_8384].xyz, _8394), dot(uPages._member0[_8387].xyz, _8394)) - uPages._member0[_8369].xyz;
                                                                vec2 _8417 = vec2(dot(_8407, uPages._member0[_8372].xyz), dot(_8407, uPages._member0[_8375].xyz)) / max(vec2(uPages._member0[_8369].w, uPages._member0[_8372].w), vec2(9.9999999747524270787835121154785e-07));
                                                                vec2 _8083 = _8417;
                                                                float _8085 = -dot(_8407, uPages._member0[_8363 + 5].xyz);
                                                                float _8086 = uPages._member0[_8375].w;
                                                                vec3 _8087 = uPages._member0[_8363 + 5].xyz;
                                                                if (abs(_8417.x) > 1.0)
                                                                {
                                                                    _8091 = true;
                                                                }
                                                                else
                                                                {
                                                                    _8091 = abs(_8083.y) > 1.0;
                                                                }
                                                                if (!(_8091))
                                                                {
                                                                    if (dot(_4819, _4819) > 0.5)
                                                                    {
                                                                        _8092 = dot(_8087, _8088) < (-0.0500000007450580596923828125);
                                                                    }
                                                                    else
                                                                    {
                                                                        _8092 = false;
                                                                    }
                                                                    if (!(_8092))
                                                                    {
                                                                        if (_8085 < (-0.25))
                                                                        {
                                                                            _8093 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _8093 = _8085 > (_8086 + 0.25);
                                                                        }
                                                                        if (!(_8093))
                                                                        {
                                                                            vec2 _8240 = (_8083 * 0.5) + vec2(0.5);
                                                                            vec2 _8247 = (_8090.xy + (_8240 * _8090.zw)) / _8124;
                                                                            if (!(textureLod(_9452, _8247, 0.0).w < 0.5))
                                                                            {
                                                                                float _8267 = abs((textureLod(_9454, _8247, 0.0).x * _8086) - _8085);
                                                                                if (_8267 < _4562)
                                                                                {
                                                                                    _4562 = _8267;
                                                                                    _4561 = (_8089.xy + (_8240 * _8089.zw)) / Globals.uAtlasSize.xy;
                                                                                    _8094 = _8267 < 0.0199999995529651641845703125;
                                                                                    _8095 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _8094 = _8079;
                                                                                    _8095 = _8080;
                                                                                }
                                                                                _8079 = _8094;
                                                                                _8080 = _8095;
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                                if (_8156_ladder_break)
                                                {
                                                    break;
                                                }
                                                _8081++;
                                                continue;
                                            }
                                            _8074 = _8079;
                                            _8075 = _8080;
                                            _8076++;
                                            continue;
                                        }
                                        _8071 = _8075;
                                    }
                                }
                                if (_8071)
                                {
                                    vec3 _4768 = textureLod(_9456, _4561, 0.0).xyz * Globals.uBounceScale;
                                    float _8429 = max(_4768.x, max(_4768.y, _4768.z));
                                    vec3 _8422;
                                    if (_8429 > Globals.uMaxRayIntensity)
                                    {
                                        _8422 = _4768 * (Globals.uMaxRayIntensity / _8429);
                                    }
                                    else
                                    {
                                        _8422 = _4768;
                                    }
                                    _9230 = _8422;
                                    _9231 = _4563;
                                    _9234 = true;
                                    _4551 = 2;
                                    _4552 = _4768;
                                    _4555 = _4563;
                                }
                                else
                                {
                                    _9233 += _4563;
                                    _9236 = true;
                                    _4555 = 0.0;
                                }
                            }
                        }
                    }
                    else
                    {
                        if (_4819.z >= 0.0)
                        {
                            vec3 _6484;
                            {
                                if (Globals.uSkyShValid == 0)
                                {
                                    _6484 = Globals.uSkyColour;
                                }
                                else
                                {
                                    vec4 _6495 = vec4(_4819, 1.0);
                                    vec4 _6498 = _6495.xyzz * _6495.yzzx;
                                    float _6524 = _4819.x;
                                    float _6526 = _4819.y;
                                    _6484 = max(vec3(0.0), (vec3(dot(Globals.uSkySh.data[0], _6495), dot(Globals.uSkySh.data[1], _6495), dot(Globals.uSkySh.data[2], _6495)) + vec3(dot(Globals.uSkySh.data[3], _6498), dot(Globals.uSkySh.data[4], _6498), dot(Globals.uSkySh.data[5], _6498))) + (Globals.uSkySh.data[6].xyz * ((_6524 * _6524) - (_6526 * _6526))));
                                }
                            }
                            _4552 = _6484;
                        }
                        else
                        {
                            vec3 _6432;
                            {
                                if (Globals.uSkyShValid == 0)
                                {
                                    _6432 = Globals.uSkyColour;
                                }
                                else
                                {
                                    vec4 _6443 = vec4(vec3(0.0, 0.0, 1.0), 1.0);
                                    vec4 _6446 = _6443.xyzz * _6443.yzzx;
                                    _6432 = max(vec3(0.0), vec3(dot(Globals.uSkySh.data[0], _6443), dot(Globals.uSkySh.data[1], _6443), dot(Globals.uSkySh.data[2], _6443)) + vec3(dot(Globals.uSkySh.data[3], _6446), dot(Globals.uSkySh.data[4], _6446), dot(Globals.uSkySh.data[5], _6446)));
                                }
                            }
                            _4552 = (_6432 + Globals.uGroundSun) * 0.25;
                        }
                        float _6542 = max(_4552.x, max(_4552.y, _4552.z));
                        vec3 _6535;
                        if (_6542 > Globals.uMaxRayIntensity)
                        {
                            _6535 = _4552 * (Globals.uMaxRayIntensity / _6542);
                        }
                        else
                        {
                            _6535 = _4552;
                        }
                        _9232 = _6535;
                        _9235 = true;
                        _4551 = 3;
                        _4555 = 1.0;
                    }
                }
            }
            else
            {
                _4555 = 1.0;
            }
            if (Globals.uDebugSource != 0)
            {
                _4553 = _4551 != Globals.uDebugSource;
            }
            else
            {
                _4553 = false;
            }
            if (_4553)
            {
                _4552 = vec3(0.0);
            }
            float _8465 = max(_4552.x, max(_4552.y, _4552.z));
            vec3 _8458;
            if (_8465 > Globals.uMaxRayIntensity)
            {
                _8458 = _4552 * (Globals.uMaxRayIntensity / _8465);
            }
            else
            {
                _8458 = _4552;
            }
            if (_9234)
            {
                _21 = 1.0;
            }
            else
            {
                _21 = 0.0;
            }
            float _23;
            if (_9235)
            {
                _23 = 2.0;
            }
            else
            {
                _23 = 0.0;
            }
            float _3632 = _21;
            if (_9236)
            {
                _21 = 4.0;
            }
            else
            {
                _21 = 0.0;
            }
            int _3643 = slot + ray;
            sRayRadiance[_3643] = vec4(_8458, _4555);
            sRaySurface[_3643] = vec4(_9230, _9231);
            sRayOpen[_3643] = vec4(_9232, (_3632 + _23) + _21);
            sRayUnplaced[_3643] = _9233;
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
                    vec3 _9328 = vec3(0.0);
                    float _9329 = 0.0;
                    vec3 _9330 = vec3(0.0);
                    float _9331 = 0.0;
                    vec3 _9332 = vec3(0.0);
                    float _9333 = 0.0;
                    float _9334 = 0.0;
                    int k = 0;
                    for (;;)
                    {
                        if (!(k < 16))
                        {
                            break;
                        }
                        int _3718 = slot + k;
                        uint flags = uint(sRayOpen[_3718].w);
                        vec3 _9369 = sRayRadiance[_3718].xyz;
                        float _9370 = sRayRadiance[_3718].w;
                        vec3 _9371 = sRaySurface[_3718].xyz;
                        float _9372 = sRaySurface[_3718].w;
                        vec3 _9373 = sRayOpen[_3718].xyz;
                        float _9374 = sRayUnplaced[_3718];
                        bool _9376 = (flags & 2u) != 0u;
                        bool _9377 = (flags & 4u) != 0u;
                        if ((flags & 1u) != 0u)
                        {
                            _9330 += (_9371 * _9372);
                            _9331 += _9372;
                        }
                        if (_9377)
                        {
                            _9334 += _9374;
                        }
                        if (_9376)
                        {
                            _9332 += _9373;
                            _9333 += 1.0;
                        }
                        _9328 += (_9369 * _9370);
                        _9329 += _9370;
                        k++;
                        continue;
                    }
                    bool _8535;
                    if (_9334 > 0.0)
                    {
                        if (Globals.uDebugSource == 0)
                        {
                            _8535 = true;
                        }
                        else
                        {
                            _8535 = Globals.uDebugSource == 2;
                        }
                    }
                    else
                    {
                        _8535 = false;
                    }
                    vec3 _8536;
                    float _8537;
                    if (_8535)
                    {
                        if (_9331 > 0.0)
                        {
                            _8536 = _9330 / vec3(_9331);
                        }
                        else
                        {
                            if (_9333 > 0.0)
                            {
                                _8536 = _9332 / vec3(_9333);
                            }
                            else
                            {
                                vec3 _8596;
                                {
                                    if (Globals.uSkyShValid == 0)
                                    {
                                        _8596 = Globals.uSkyColour;
                                    }
                                    else
                                    {
                                        vec4 _8607 = vec4(vec3(0.0, 0.0, 1.0), 1.0);
                                        vec4 _8610 = _8607.xyzz * _8607.yzzx;
                                        _8596 = max(vec3(0.0), vec3(dot(Globals.uSkySh.data[0], _8607), dot(Globals.uSkySh.data[1], _8607), dot(Globals.uSkySh.data[2], _8607)) + vec3(dot(Globals.uSkySh.data[3], _8610), dot(Globals.uSkySh.data[4], _8610), dot(Globals.uSkySh.data[5], _8610)));
                                    }
                                }
                                _8536 = _8596;
                            }
                            _8536 *= 0.25;
                        }
                        _8537 = _9329 + _9334;
                        _8536 = _9328 + (_8536 * _9334);
                    }
                    else
                    {
                        _8537 = _9329;
                        _8536 = _9328;
                    }
                    traced = max(_8536 * (3.1415927410125732421875 / max(_8537, 4.0)), vec3(0.0));
                }
                else
                {
                    traced = vec3(0.0);
                }
                if (Globals.uDebugSource == 4)
                {
                    vec3 _3942 = -worldNormal;
                    vec2 litFound;
                    bool _8652;
                    {
                        litFound = vec2(0.0);
                        float agreement = 1000000000.0;
                        if (Globals.uLookupBuckets <= 0)
                        {
                            _8652 = false;
                        }
                        else
                        {
                            ivec3 _8693 = ivec3(floor((world - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                            int _8905 = int((((uint(_8693.x) * 2376512323u) ^ (uint(_8693.y) * 3625334849u)) ^ (uint(_8693.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                            uvec2 _8698 = uvec2(textureSize(_9450, 0));
                            vec2 _8705 = vec2(float(_8698.x), float(_8698.y));
                            bool _8655 = false;
                            bool _8656 = false;
                            int _8657 = 0;
                            bool _8658;
                            ivec2 _8659;
                            bool _8663;
                            bool _8672;
                            bool _8673;
                            bool _8674;
                            bool _8675;
                            bool _8676;
                            ivec2 _8906;
                            for (;;)
                            {
                                if (_8657 <= uCells._member0[Globals.uLookupBuckets].y)
                                {
                                    _8658 = !_8655;
                                }
                                else
                                {
                                    _8658 = false;
                                }
                                if (!_8658)
                                {
                                    break;
                                }
                                bool _8725 = _8657 == 0;
                                if (_8725)
                                {
                                    _8659 = uCells._member0[_8905];
                                }
                                else
                                {
                                    int _8910 = uCells._member0[Globals.uLookupBuckets].x + ((_8657 - 1) * 6);
                                    float _8926 = intBitsToFloat(uCellPages_1._member0[_8910 + 3]);
                                    vec3 _8928 = world - vec3(intBitsToFloat(uCellPages_1._member0[_8910]), intBitsToFloat(uCellPages_1._member0[_8910 + 1]), intBitsToFloat(uCellPages_1._member0[_8910 + 2]));
                                    if (dot(_8928, _8928) > (_8926 * _8926))
                                    {
                                        _8906 = ivec2(0);
                                    }
                                    else
                                    {
                                        _8906 = ivec2(uCellPages_1._member0[_8910 + 4], uCellPages_1._member0[_8910 + 5]);
                                    }
                                    _8659 = _8906;
                                }
                                bool _8660 = _8655;
                                bool _8661 = _8656;
                                int _8662 = 0;
                                for (;;)
                                {
                                    bool _8737_ladder_break = false;
                                    {
                                        if (_8662 < _8659.y)
                                        {
                                            _8663 = !_8660;
                                        }
                                        else
                                        {
                                            _8663 = false;
                                        }
                                        if (!_8663)
                                        {
                                            _8737_ladder_break = true;
                                        }
                                        else
                                        {
                                            int _8754 = _8659.x + _8662;
                                            int _8757 = uCellPages_1._member0[_8754] * 10;
                                            if (!((uPages._member0[_8757 + 5].w > 0.5) == _8725))
                                            {
                                                int _8766 = _8757 + 9;
                                                vec3 _8770 = world - uPages._member0[_8766].xyz;
                                                if (!(dot(_8770, _8770) > (uPages._member0[_8766].w * uPages._member0[_8766].w)))
                                                {
                                                    int _8944 = uCellPages_1._member0[_8754] * 10;
                                                    vec4 _8670 = uPages._member0[_8944];
                                                    vec4 _8671 = uPages._member0[_8944 + 1];
                                                    int _8950 = _8944 + 2;
                                                    int _8953 = _8944 + 3;
                                                    int _8956 = _8944 + 4;
                                                    int _8962 = _8944 + 6;
                                                    int _8965 = _8944 + 7;
                                                    int _8968 = _8944 + 8;
                                                    vec3 _8975 = world - vec3(uPages._member0[_8962].w, uPages._member0[_8965].w, uPages._member0[_8968].w);
                                                    vec3 _8669 = vec3(dot(uPages._member0[_8962].xyz, worldNormal), dot(uPages._member0[_8965].xyz, worldNormal), dot(uPages._member0[_8968].xyz, worldNormal));
                                                    vec3 _8988 = vec3(dot(uPages._member0[_8962].xyz, _8975), dot(uPages._member0[_8965].xyz, _8975), dot(uPages._member0[_8968].xyz, _8975)) - uPages._member0[_8950].xyz;
                                                    vec2 _8998 = vec2(dot(_8988, uPages._member0[_8953].xyz), dot(_8988, uPages._member0[_8956].xyz)) / max(vec2(uPages._member0[_8950].w, uPages._member0[_8953].w), vec2(9.9999999747524270787835121154785e-07));
                                                    vec2 _8664 = _8998;
                                                    float _8666 = -dot(_8988, uPages._member0[_8944 + 5].xyz);
                                                    float _8667 = uPages._member0[_8956].w;
                                                    vec3 _8668 = uPages._member0[_8944 + 5].xyz;
                                                    if (abs(_8998.x) > 1.0)
                                                    {
                                                        _8672 = true;
                                                    }
                                                    else
                                                    {
                                                        _8672 = abs(_8664.y) > 1.0;
                                                    }
                                                    if (!(_8672))
                                                    {
                                                        if (dot(_3942, _3942) > 0.5)
                                                        {
                                                            _8673 = dot(_8668, _8669) < (-0.0500000007450580596923828125);
                                                        }
                                                        else
                                                        {
                                                            _8673 = false;
                                                        }
                                                        if (!(_8673))
                                                        {
                                                            if (_8666 < (-0.25))
                                                            {
                                                                _8674 = true;
                                                            }
                                                            else
                                                            {
                                                                _8674 = _8666 > (_8667 + 0.25);
                                                            }
                                                            if (!(_8674))
                                                            {
                                                                vec2 _8821 = (_8664 * 0.5) + vec2(0.5);
                                                                vec2 _8828 = (_8671.xy + (_8821 * _8671.zw)) / _8705;
                                                                if (!(textureLod(_9452, _8828, 0.0).w < 0.5))
                                                                {
                                                                    float _8848 = abs((textureLod(_9454, _8828, 0.0).x * _8667) - _8666);
                                                                    if (_8848 < agreement)
                                                                    {
                                                                        agreement = _8848;
                                                                        litFound = (_8670.xy + (_8821 * _8670.zw)) / Globals.uAtlasSize.xy;
                                                                        _8675 = _8848 < 0.0199999995529651641845703125;
                                                                        _8676 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _8675 = _8660;
                                                                        _8676 = _8661;
                                                                    }
                                                                    _8660 = _8675;
                                                                    _8661 = _8676;
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (_8737_ladder_break)
                                    {
                                        break;
                                    }
                                    _8662++;
                                    continue;
                                }
                                _8655 = _8660;
                                _8656 = _8661;
                                _8657++;
                                continue;
                            }
                            _8652 = _8656;
                        }
                    }
                    if (_8652)
                    {
                        traced = textureLod(_9456, litFound, 0.0).xyz;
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
            uvec2 _3960 = uvec2(probe);
            if (onSurface)
            {
                _21 = 1.0;
            }
            else
            {
                _21 = 0.0;
            }
            imageStore(uIndirect, ivec2(_3960), vec4(traced, _21));
            vec4 _43;
            if (onSurface)
            {
                _43 = vec4(world - Globals.uCameraToCache, 1.0);
            }
            else
            {
                _43 = vec4(0.0);
            }
            imageStore(uPosition, ivec2(_3960), _43);
        }
    }
}

