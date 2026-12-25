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

uniform ivec2 _1724_comp[4] = ivec2[](ivec2(0), ivec2(1, 0), ivec2(0, 1), ivec2(1));
uniform ivec2 _1915_comp[4] = ivec2[](ivec2(-1, 0), ivec2(1, 0), ivec2(0, -1), ivec2(0, 1));

layout(binding = 0, std140) uniform SLANG_ParameterGroup_Globals_std140
{
    _Array_std140_vector_float_4_4 uClipmapOrigin;
    _Array_std140_vector_float_4_7 uSkySh;
    vec3 uAtlasSize;
    vec3 uLookupMin;
    vec3 uSunDirection;
    vec3 uSunColour;
    vec3 uSkyColour;
    vec3 uActiveCentre;
    vec3 uProbeMin;
    vec3 uTraceOrigin;
    _Array_std140_float4 uClipmapRange;
    int uShadowLevels;
    int uShadowResolution;
    int uLookupBuckets;
    float uLookupCell;
    int uTileCount;
    int uTileOffset;
    int uUseActiveList;
    int uActiveCount;
    int uTileStride;
    float uActiveRadius;
    int uLightCount;
    float uLocalScale;
    int uProbeWidth;
    int uProbeHeight;
    int uTemporalIndex;
    int uMaxFrames;
    int uJitterStride;
    int uMode;
    float uBoost;
    int uSkyShValid;
    int uProbe;
    float uProbeInvExtent;
} Globals;

layout(binding = 6, std430) restrict readonly buffer StructuredBuffer
{
    int _member0[];
} uActiveTiles;

layout(binding = 1, std430) restrict readonly buffer uTiles
{
    ivec4 _member0[];
} uTiles_1;

layout(binding = 0, std430) restrict readonly buffer uPages
{
    vec4 _member0[];
} uPages_1;

layout(binding = 5, std430) restrict buffer RWStructuredBuffer
{
    vec4 _member0[];
} uProbePos;

layout(binding = 3, std430) restrict buffer uCells
{
    ivec2 _member0[];
} uCells_1;

layout(binding = 4, std430) restrict buffer uCellPages
{
    int _member0[];
} uCellPages_1;

layout(binding = 2, std430) restrict readonly buffer uLights
{
    vec4 _member0[];
} uLights_1;

layout(binding = 7, std430) restrict readonly buffer uLampMapRecords
{
    vec4 _member0[];
} uLampMapRecords_1;

layout(binding = 0, rgba16f) uniform restrict image2D uDirect;
layout(binding = 0) uniform sampler2D _6890;
layout(binding = 1) uniform sampler2D _6892;
layout(binding = 2) uniform sampler2D _6894;
layout(binding = 3) uniform sampler2D _6896;
layout(binding = 4) uniform sampler3D _6898;
layout(binding = 6) uniform sampler2D _6900;
layout(binding = 5) uniform sampler2D _6903;
layout(binding = 7) uniform sampler2D _6905;
layout(binding = 8) uniform sampler2DArray _6908;

void main()
{
    bool _6717 = false;
    bool _6641 = false;
    bool _6280 = false;
    bool _6199 = false;
    bool _5864 = false;
    bool _5783 = false;
    bool _5676 = false;
    bool _5566 = false;
    bool _5474 = false;
    bool _4230 = false;
    bool _4149 = false;
    {
        ivec4 entry;
        int at;
        vec4 lightPage;
        vec4 cardPage;
        bool _3719;
        {
            entry = ivec4(0);
            at = 0;
            lightPage = vec4(0.0);
            cardPage = vec4(0.0);
            int _3732 = (int(gl_WorkGroupID.x) * max(Globals.uTileStride, 1)) + Globals.uTileOffset;
            int _3720;
            if (Globals.uUseActiveList != 0)
            {
                if (_3732 >= Globals.uActiveCount)
                {
                    _3719 = false;
                }
                else
                {
                    _3720 = uActiveTiles._member0[_3732];
                    if (_3720 >= Globals.uTileCount)
                    {
                        _3719 = false;
                    }
                    else
                    {
                        entry = uTiles_1._member0[_3720];
                        int _3756 = uTiles_1._member0[_3720].x * 10;
                        at = _3756;
                        if (uPages_1._member0[_3756 + 5].w > 0.5)
                        {
                            _3719 = false;
                        }
                        else
                        {
                            if (Globals.uActiveRadius > 0.0)
                            {
                                int _3769 = at + 9;
                                vec3 _3775 = uPages_1._member0[_3769].xyz - Globals.uActiveCentre;
                                float _3778 = Globals.uActiveRadius + uPages_1._member0[_3769].w;
                                if (dot(_3775, _3775) > (_3778 * _3778))
                                {
                                    _3719 = false;
                                }
                                else
                                {
                                    lightPage = uPages_1._member0[at];
                                    cardPage = uPages_1._member0[at + 1];
                                    _3719 = true;
                                }
                            }
                            else
                            {
                                lightPage = uPages_1._member0[at];
                                cardPage = uPages_1._member0[at + 1];
                                _3719 = true;
                            }
                        }
                    }
                }
            }
            else
            {
                _3720 = _3732;
                if (_3720 >= Globals.uTileCount)
                {
                    _3719 = false;
                }
                else
                {
                    entry = uTiles_1._member0[_3720];
                    int _3756 = uTiles_1._member0[_3720].x * 10;
                    at = _3756;
                    if (uPages_1._member0[_3756 + 5].w > 0.5)
                    {
                        _3719 = false;
                    }
                    else
                    {
                        if (Globals.uActiveRadius > 0.0)
                        {
                            int _3769 = at + 9;
                            vec3 _3775 = uPages_1._member0[_3769].xyz - Globals.uActiveCentre;
                            float _3778 = Globals.uActiveRadius + uPages_1._member0[_3769].w;
                            if (dot(_3775, _3775) > (_3778 * _3778))
                            {
                                _3719 = false;
                            }
                            else
                            {
                                lightPage = uPages_1._member0[at];
                                cardPage = uPages_1._member0[at + 1];
                                _3719 = true;
                            }
                        }
                        else
                        {
                            lightPage = uPages_1._member0[at];
                            cardPage = uPages_1._member0[at + 1];
                            _3719 = true;
                        }
                    }
                }
            }
        }
        if (!(!_3719))
        {
            ivec2 within = (entry.yz * ivec2(8)) + ivec2(gl_LocalInvocationID.xy);
            bool _18;
            if (within.x >= int(lightPage.z))
            {
                _18 = true;
            }
            else
            {
                _18 = within.y >= int(lightPage.w);
            }
            if (!(_18))
            {
                vec2 _3804 = (vec2(within) + vec2(0.5)) / vec2(lightPage.zw);
                vec2 uv = _3804;
                uvec2 _3806 = uvec2(textureSize(_6890, 0));
                vec2 _3819 = (cardPage.xy + (_3804 * cardPage.zw)) / vec2(float(_3806.x), float(_3806.y));
                vec2 cardUv = _3819;
                vec4 _3823 = textureLod(_6892, _3819, 0.0);
                ivec2 pageAt = ivec2(int(lightPage.x), int(lightPage.y));
                if (_3823.w < 0.5)
                {
                    imageStore(uDirect, ivec2(uvec2(pageAt + within)), vec4(0.0));
                }
                else
                {
                    int _3826 = at + 2;
                    int _3829 = at + 3;
                    int _3832 = at + 4;
                    int _3838 = at + 6;
                    int _3841 = at + 7;
                    int _3844 = at + 8;
                    vec3 _3856 = normalize((textureLod(_6894, cardUv, 0.0).xyz * 2.0) - vec3(1.0));
                    vec3 _3884 = ((uPages_1._member0[_3826].xyz + ((uPages_1._member0[_3829].xyz * ((uv.x * 2.0) - 1.0)) * uPages_1._member0[_3826].w)) + ((uPages_1._member0[_3832].xyz * ((uv.y * 2.0) - 1.0)) * uPages_1._member0[_3829].w)) - (uPages_1._member0[at + 5].xyz * (textureLod(_6896, cardUv, 0.0).x * uPages_1._member0[_3832].w));
                    vec3 _3888 = vec3(uPages_1._member0[_3838].x, uPages_1._member0[_3841].x, uPages_1._member0[_3844].x);
                    vec3 _3893 = vec3(uPages_1._member0[_3838].y, uPages_1._member0[_3841].y, uPages_1._member0[_3844].y);
                    vec3 _3898 = vec3(uPages_1._member0[_3838].z, uPages_1._member0[_3841].z, uPages_1._member0[_3844].z);
                    vec3 world = vec3(dot(_3888, _3884), dot(_3893, _3884), dot(_3898, _3884)) + vec3(uPages_1._member0[_3838].w, uPages_1._member0[_3841].w, uPages_1._member0[_3844].w);
                    vec3 worldNormal = normalize(vec3(dot(_3888, _3856), dot(_3893, _3856), dot(_3898, _3856)));
                    ivec2 texelAt = pageAt + within;
                    float visibility;
                    if (Globals.uMode == 1)
                    {
                        if (((texelAt.x | texelAt.y) & 3) != 0)
                        {
                            imageStore(uDirect, ivec2(uvec2(texelAt)), vec4(0.0));
                        }
                        else
                        {
                            ivec2 probeCoord = texelAt >> ivec2(2);
                            uProbePos._member0[(probeCoord.y * Globals.uProbeWidth) + probeCoord.x] = vec4(world, 1.0);
                            vec2 _3912;
                            {
                                if (Globals.uTemporalIndex <= 0)
                                {
                                    _3912 = vec2(0.5);
                                }
                                else
                                {
                                    float _3927 = float(((uint(probeCoord.x) * 73856093u) ^ (uint(probeCoord.y) * 19349663u)) & 65535u);
                                    int _3933 = (Globals.uTemporalIndex / max(Globals.uJitterStride, 1)) & 65535;
                                    uint _3948 = uint(_3933);
                                    uint _3951 = (_3948 << 16u) | (_3948 >> 16u);
                                    uint _3956 = ((_3951 & 1431655765u) << 1u) | ((_3951 & 2863311530u) >> 1u);
                                    uint _3961 = ((_3956 & 858993459u) << 2u) | ((_3956 & 3435973836u) >> 2u);
                                    uint _3966 = ((_3961 & 252645135u) << 4u) | ((_3961 & 4042322160u) >> 4u);
                                    _3912 = fract(vec2(fract(float(_3933) * 0.61803400516510009765625), float(((_3966 & 16711935u) << 8u) | ((_3966 & 4278255360u) >> 8u)) * 2.3283064365386962890625e-10) + vec2(_3927 * 1.52587890625e-05, fract(_3927 * 2.4689239580766297876834869384766e-05)));
                                }
                            }
                            vec3 _3975;
                            {
                                bool _4036;
                                if (Globals.uShadowLevels > 0)
                                {
                                    _4036 = Globals.uLookupBuckets > 0;
                                }
                                else
                                {
                                    _4036 = false;
                                }
                                if (!_4036)
                                {
                                    _3975 = vec3(0.0);
                                }
                                else
                                {
                                    vec3 _6827;
                                    vec3 _6828;
                                    vec3 _6829;
                                    {
                                        vec3 _6842 = worldNormal;
                                        if (worldNormal.z < (-0.99999988079071044921875))
                                        {
                                            _6827 = vec3(0.0, -1.0, 0.0);
                                            _6828 = vec3(-1.0, 0.0, 0.0);
                                            _6829 = _6842;
                                        }
                                        else
                                        {
                                            float _4064 = 1.0 / (1.0 + worldNormal.z);
                                            float _4066 = -worldNormal.x;
                                            float _4069 = (_4066 * worldNormal.y) * _4064;
                                            _6827 = vec3(1.0 - ((worldNormal.x * worldNormal.x) * _4064), _4069, _4066);
                                            _6828 = vec3(_4069, 1.0 - ((worldNormal.y * worldNormal.y) * _4064), -worldNormal.y);
                                            _6829 = _6842;
                                        }
                                    }
                                    int _3976 = 0;
                                    vec4 _3977 = vec4(0.0);
                                    vec4 _3978 = vec4(0.0);
                                    vec4 _3979 = vec4(0.0);
                                    vec3 _4084;
                                    vec2 _4086;
                                    float _4150;
                                    bool _4153;
                                    bool _4154;
                                    float _4156;
                                    float _4231;
                                    bool _4233;
                                    bool _4345;
                                    bool _4351;
                                    ivec2 _4352;
                                    bool _4356;
                                    bool _4365;
                                    bool _4366;
                                    bool _4367;
                                    bool _4368;
                                    bool _4369;
                                    ivec2 _4599;
                                    for (;;)
                                    {
                                        if (!(_3976 < 16))
                                        {
                                            break;
                                        }
                                        int _4004 = _3976;
                                        vec2 _4096 = (vec2(float(_4004 - 4 * (_4004 / 4)), float(_4004 / 4)) + _3912) * vec2(0.25);
                                        float _4098 = 6.283185482025146484375 * _4096.x;
                                        float _4099 = _4096.y;
                                        float _4103 = sqrt(max(0.0, 1.0 - (_4099 * _4099)));
                                        vec3 _4148 = ((_6827 * (_4103 * cos(_4098))) + (_6828 * (_4103 * sin(_4098)))) + (_6829 * _4099);
                                        vec3 _3980 = vec3(0.0);
                                        _4149 = false;
                                        {
                                            _4084 = world;
                                            if (Globals.uShadowLevels <= 0)
                                            {
                                                _4149 = true;
                                                _4150 = 1.0;
                                            }
                                            else
                                            {
                                                vec3 _4173 = world + ((worldNormal * Globals.uClipmapOrigin.data[0].w) * 1.5);
                                                float _4184 = (Globals.uClipmapOrigin.data[0].w * float(Globals.uShadowResolution)) * float(1 << (Globals.uShadowLevels - 1));
                                                int _4151 = 0;
                                                float _4152 = 0.0;
                                                for (;;)
                                                {
                                                    if (_4151 < 64)
                                                    {
                                                        _4153 = _4152 < _4184;
                                                    }
                                                    else
                                                    {
                                                        _4153 = false;
                                                    }
                                                    if (!_4153)
                                                    {
                                                        break;
                                                    }
                                                    vec3 _4201 = _4173 + (_4148 * _4152);
                                                    _4230 = false;
                                                    {
                                                        _4154 = false;
                                                        _4156 = Globals.uClipmapOrigin.data[0].w;
                                                        int _4232 = 0;
                                                        for (;;)
                                                        {
                                                            bool _4244_ladder_break = false;
                                                            {
                                                                if (!(_4232 < Globals.uShadowLevels))
                                                                {
                                                                    _4244_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _4259 = (_4201 - Globals.uClipmapOrigin.data[_4232].xyz) / vec3(Globals.uClipmapOrigin.data[_4232].w);
                                                                    if (any(lessThan(_4259, vec3(0.5))))
                                                                    {
                                                                        _4233 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _4233 = any(greaterThan(_4259, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                    }
                                                                    if (!(_4233))
                                                                    {
                                                                        _4154 = true;
                                                                        _4156 = Globals.uClipmapOrigin.data[_4232].w;
                                                                        _4230 = true;
                                                                        _4231 = ((textureLod(_6898, vec3(_4259.x / float(Globals.uShadowResolution), _4259.y / float(Globals.uShadowResolution), ((float(_4232) * float(Globals.uShadowResolution)) + _4259.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_4232];
                                                                        _4244_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_4244_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _4232++;
                                                            continue;
                                                        }
                                                        if (!(_4230))
                                                        {
                                                            _4230 = true;
                                                            _4231 = 1000000.0;
                                                        }
                                                    }
                                                    if (!_4154)
                                                    {
                                                        _4149 = true;
                                                        _4150 = 1.0;
                                                        break;
                                                    }
                                                    float _4335 = (0.5 * _4156) * clamp(_4152 / max(2.0 * _4156, 9.9999999747524270787835121154785e-07), 0.0, 1.0);
                                                    float _4157 = max((_4152 + _4231) - _4335, 0.0);
                                                    if (_4231 < _4335)
                                                    {
                                                        _4084 = _4173 + (_4148 * _4157);
                                                        _4149 = true;
                                                        _4150 = 0.0;
                                                        break;
                                                    }
                                                    _4151++;
                                                    _4152 += max(_4231, _4156 * 0.25);
                                                    continue;
                                                }
                                                if (!(_4149))
                                                {
                                                    _4149 = true;
                                                    _4150 = 1.0;
                                                }
                                            }
                                        }
                                        if (_4150 <= 0.5)
                                        {
                                            {
                                                _4086 = vec2(0.0);
                                                float _4087 = 1000000000.0;
                                                if (Globals.uLookupBuckets <= 0)
                                                {
                                                    _4345 = false;
                                                }
                                                else
                                                {
                                                    ivec3 _4386 = ivec3(floor((_4084 - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                                    int _4598 = int((((uint(_4386.x) * 2376512323u) ^ (uint(_4386.y) * 3625334849u)) ^ (uint(_4386.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                                    uvec2 _4391 = uvec2(textureSize(_6890, 0));
                                                    vec2 _4398 = vec2(float(_4391.x), float(_4391.y));
                                                    bool _4348 = false;
                                                    bool _4349 = false;
                                                    int _4350 = 0;
                                                    for (;;)
                                                    {
                                                        if (_4350 <= uCells_1._member0[Globals.uLookupBuckets].y)
                                                        {
                                                            _4351 = !_4348;
                                                        }
                                                        else
                                                        {
                                                            _4351 = false;
                                                        }
                                                        if (!_4351)
                                                        {
                                                            break;
                                                        }
                                                        bool _4418 = _4350 == 0;
                                                        if (_4418)
                                                        {
                                                            _4352 = uCells_1._member0[_4598];
                                                        }
                                                        else
                                                        {
                                                            int _4603 = uCells_1._member0[Globals.uLookupBuckets].x + ((_4350 - 1) * 6);
                                                            float _4619 = intBitsToFloat(uCellPages_1._member0[_4603 + 3]);
                                                            vec3 _4621 = _4084 - vec3(intBitsToFloat(uCellPages_1._member0[_4603]), intBitsToFloat(uCellPages_1._member0[_4603 + 1]), intBitsToFloat(uCellPages_1._member0[_4603 + 2]));
                                                            if (dot(_4621, _4621) > (_4619 * _4619))
                                                            {
                                                                _4599 = ivec2(0);
                                                            }
                                                            else
                                                            {
                                                                _4599 = ivec2(uCellPages_1._member0[_4603 + 4], uCellPages_1._member0[_4603 + 5]);
                                                            }
                                                            _4352 = _4599;
                                                        }
                                                        bool _4353 = _4348;
                                                        bool _4354 = _4349;
                                                        int _4355 = 0;
                                                        for (;;)
                                                        {
                                                            bool _4430_ladder_break = false;
                                                            {
                                                                if (_4355 < _4352.y)
                                                                {
                                                                    _4356 = !_4353;
                                                                }
                                                                else
                                                                {
                                                                    _4356 = false;
                                                                }
                                                                if (!_4356)
                                                                {
                                                                    _4430_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    int _4447 = _4352.x + _4355;
                                                                    int _4450 = uCellPages_1._member0[_4447] * 10;
                                                                    if (!((uPages_1._member0[_4450 + 5].w > 0.5) == _4418))
                                                                    {
                                                                        int _4459 = _4450 + 9;
                                                                        vec3 _4463 = _4084 - uPages_1._member0[_4459].xyz;
                                                                        if (!(dot(_4463, _4463) > (uPages_1._member0[_4459].w * uPages_1._member0[_4459].w)))
                                                                        {
                                                                            vec3 _4470 = -_4148;
                                                                            int _4637 = uCellPages_1._member0[_4447] * 10;
                                                                            vec4 _4363 = uPages_1._member0[_4637];
                                                                            vec4 _4364 = uPages_1._member0[_4637 + 1];
                                                                            int _4643 = _4637 + 2;
                                                                            int _4646 = _4637 + 3;
                                                                            int _4649 = _4637 + 4;
                                                                            int _4655 = _4637 + 6;
                                                                            int _4658 = _4637 + 7;
                                                                            int _4661 = _4637 + 8;
                                                                            vec3 _4668 = _4084 - vec3(uPages_1._member0[_4655].w, uPages_1._member0[_4658].w, uPages_1._member0[_4661].w);
                                                                            vec3 _4362 = vec3(dot(uPages_1._member0[_4655].xyz, _4470), dot(uPages_1._member0[_4658].xyz, _4470), dot(uPages_1._member0[_4661].xyz, _4470));
                                                                            vec3 _4681 = vec3(dot(uPages_1._member0[_4655].xyz, _4668), dot(uPages_1._member0[_4658].xyz, _4668), dot(uPages_1._member0[_4661].xyz, _4668)) - uPages_1._member0[_4643].xyz;
                                                                            vec2 _4691 = vec2(dot(_4681, uPages_1._member0[_4646].xyz), dot(_4681, uPages_1._member0[_4649].xyz)) / max(vec2(uPages_1._member0[_4643].w, uPages_1._member0[_4646].w), vec2(9.9999999747524270787835121154785e-07));
                                                                            vec2 _4357 = _4691;
                                                                            float _4359 = -dot(_4681, uPages_1._member0[_4637 + 5].xyz);
                                                                            float _4360 = uPages_1._member0[_4649].w;
                                                                            vec3 _4361 = uPages_1._member0[_4637 + 5].xyz;
                                                                            if (abs(_4691.x) > 1.0)
                                                                            {
                                                                                _4365 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4365 = abs(_4357.y) > 1.0;
                                                                            }
                                                                            if (!(_4365))
                                                                            {
                                                                                if (dot(_4148, _4148) > 0.5)
                                                                                {
                                                                                    _4366 = dot(_4361, _4362) < (-0.0500000007450580596923828125);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4366 = false;
                                                                                }
                                                                                if (!(_4366))
                                                                                {
                                                                                    if (_4359 < (-0.25))
                                                                                    {
                                                                                        _4367 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4367 = _4359 > (_4360 + 0.25);
                                                                                    }
                                                                                    if (!(_4367))
                                                                                    {
                                                                                        vec2 _4514 = (_4357 * 0.5) + vec2(0.5);
                                                                                        vec2 _4521 = (_4364.xy + (_4514 * _4364.zw)) / _4398;
                                                                                        if (!(textureLod(_6892, _4521, 0.0).w < 0.5))
                                                                                        {
                                                                                            float _4541 = abs((textureLod(_6896, _4521, 0.0).x * _4360) - _4359);
                                                                                            if (_4541 < _4087)
                                                                                            {
                                                                                                _4087 = _4541;
                                                                                                _4086 = (_4363.xy + (_4514 * _4363.zw)) / Globals.uAtlasSize.xy;
                                                                                                _4368 = _4541 < 0.0199999995529651641845703125;
                                                                                                _4369 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _4368 = _4353;
                                                                                                _4369 = _4354;
                                                                                            }
                                                                                            _4353 = _4368;
                                                                                            _4354 = _4369;
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                            if (_4430_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _4355++;
                                                            continue;
                                                        }
                                                        _4348 = _4353;
                                                        _4349 = _4354;
                                                        _4350++;
                                                        continue;
                                                    }
                                                    _4345 = _4349;
                                                }
                                            }
                                            if (_4345)
                                            {
                                                _3980 = textureLod(_6900, _4086, 0.0).xyz * smoothstep(1.5 * Globals.uClipmapOrigin.data[0].w, 2.0 * Globals.uClipmapOrigin.data[0].w, length(_4084 - world));
                                            }
                                        }
                                        vec4 _4704 = vec4(0.2820949852466583251953125, (-0.48860299587249755859375) * _4148.y, 0.48860299587249755859375 * _4148.z, (-0.48860299587249755859375) * _4148.x);
                                        _3976++;
                                        _3977 += (_4704 * _3980.x);
                                        _3978 += (_4704 * _3980.y);
                                        _3979 += (_4704 * _3980.z);
                                        continue;
                                    }
                                    vec4 _4730 = vec4(0.2820949852466583251953125, (-0.48860299587249755859375) * worldNormal.y, 0.48860299587249755859375 * worldNormal.z, (-0.48860299587249755859375) * worldNormal.x);
                                    vec4 _4721 = vec4(_4730.x * 3.1415927410125732421875, _4730.yzw * 2.094395160675048828125);
                                    _3975 = max(vec3(dot(_3977, _4721), dot(_3978, _4721), dot(_3979, _4721)) * 0.3926990926265716552734375, vec3(0.0));
                                }
                            }
                            vec4 sampled = imageLoad(uDirect, texelAt);
                            if (Globals.uTemporalIndex > 0)
                            {
                                visibility = sampled.w;
                            }
                            else
                            {
                                visibility = 0.0;
                            }
                            float limit = float(Globals.uMaxFrames);
                            imageStore(uDirect, ivec2(uvec2(texelAt)), vec4(mix(sampled.xyz, _3975, vec3(1.0 / (1.0 + min(visibility, limit)))), min(visibility + 1.0, limit + 1.0)));
                        }
                    }
                    else
                    {
                        int word;
                        vec3 lit;
                        if (Globals.uMode == 2)
                        {
                            ivec2 _1704 = pageAt + ivec2(int(lightPage.z), int(lightPage.w));
                            ivec2 probe00 = texelAt >> ivec2(2);
                            vec2 _1715 = (vec2(texelAt - (probe00 * ivec2(4))) + vec2(1.0)) * vec2(0.16666667163372039794921875);
                            word = 0;
                            lit = vec3(0.0);
                            visibility = 0.0;
                            vec3 position;
                            bool _4732;
                            bool _4733;
                            float _4782;
                            vec3 _4800;
                            bool _4859;
                            bool _4860;
                            float _4909;
                            for (;;)
                            {
                                bool _67_ladder_break = false;
                                {
                                    if (!(word < 4))
                                    {
                                        _67_ladder_break = true;
                                    }
                                    else
                                    {
                                        ivec2 probeCoord_1 = probe00 + _1724_comp[word];
                                        {
                                            position = vec3(0.0);
                                            if (any(lessThan(probeCoord_1, ivec2(0))))
                                            {
                                                _4733 = true;
                                            }
                                            else
                                            {
                                                _4733 = probeCoord_1.x >= Globals.uProbeWidth;
                                            }
                                            if (_4733)
                                            {
                                                _4733 = true;
                                            }
                                            else
                                            {
                                                _4733 = probeCoord_1.y >= Globals.uProbeHeight;
                                            }
                                            if (_4733)
                                            {
                                                _4732 = false;
                                            }
                                            else
                                            {
                                                ivec2 _4758 = probeCoord_1 * ivec2(4);
                                                if (any(lessThan(_4758, pageAt)))
                                                {
                                                    _4733 = true;
                                                }
                                                else
                                                {
                                                    _4733 = any(greaterThanEqual(_4758, _1704));
                                                }
                                                if (_4733)
                                                {
                                                    _4732 = false;
                                                }
                                                else
                                                {
                                                    int _4774 = (probeCoord_1.y * Globals.uProbeWidth) + probeCoord_1.x;
                                                    position = uProbePos._member0[_4774].xyz;
                                                    _4732 = uProbePos._member0[_4774].w >= 0.5;
                                                }
                                            }
                                        }
                                        if (!(!_4732))
                                        {
                                            vec3 _4785 = world - position;
                                            if ((abs(dot(_4785, worldNormal)) / (length(_4785) + 0.00999999977648258209228515625)) < 0.257759988307952880859375)
                                            {
                                                _4782 = 1.0;
                                            }
                                            else
                                            {
                                                _4782 = 0.0;
                                            }
                                            if (!(_4782 <= 0.0))
                                            {
                                                vec2 _1850 = mix(vec2(1.0) - _1715, _1715, vec2(_1724_comp[word]));
                                                float w = _1850.x * _1850.y;
                                                int _4796 = 0;
                                                vec3 _4797 = textureLod(_6905, (vec2(probeCoord_1 * ivec2(4)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz * 2.0;
                                                float _4798 = 2.0;
                                                for (;;)
                                                {
                                                    bool _4807_ladder_break = false;
                                                    {
                                                        if (!(_4796 < 4))
                                                        {
                                                            _4807_ladder_break = true;
                                                        }
                                                        else
                                                        {
                                                            ivec2 _4816 = probeCoord_1 + _1915_comp[_4796];
                                                            {
                                                                _4800 = vec3(0.0);
                                                                if (any(lessThan(_4816, ivec2(0))))
                                                                {
                                                                    _4860 = true;
                                                                }
                                                                else
                                                                {
                                                                    _4860 = _4816.x >= Globals.uProbeWidth;
                                                                }
                                                                if (_4860)
                                                                {
                                                                    _4860 = true;
                                                                }
                                                                else
                                                                {
                                                                    _4860 = _4816.y >= Globals.uProbeHeight;
                                                                }
                                                                if (_4860)
                                                                {
                                                                    _4859 = false;
                                                                }
                                                                else
                                                                {
                                                                    ivec2 _4885 = _4816 * ivec2(4);
                                                                    if (any(lessThan(_4885, pageAt)))
                                                                    {
                                                                        _4860 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _4860 = any(greaterThanEqual(_4885, _1704));
                                                                    }
                                                                    if (_4860)
                                                                    {
                                                                        _4859 = false;
                                                                    }
                                                                    else
                                                                    {
                                                                        int _4901 = (_4816.y * Globals.uProbeWidth) + _4816.x;
                                                                        _4800 = uProbePos._member0[_4901].xyz;
                                                                        _4859 = uProbePos._member0[_4901].w >= 0.5;
                                                                    }
                                                                }
                                                            }
                                                            if (!(!_4859))
                                                            {
                                                                vec3 _4912 = world - _4800;
                                                                if ((abs(dot(_4912, worldNormal)) / (length(_4912) + 0.00999999977648258209228515625)) < 0.257759988307952880859375)
                                                                {
                                                                    _4909 = 1.0;
                                                                }
                                                                else
                                                                {
                                                                    _4909 = 0.0;
                                                                }
                                                                if (!(_4909 <= 0.0))
                                                                {
                                                                    _4797 += textureLod(_6905, (vec2(_4816 * ivec2(4)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                                                                    _4798 += 1.0;
                                                                }
                                                            }
                                                        }
                                                    }
                                                    if (_4807_ladder_break)
                                                    {
                                                        break;
                                                    }
                                                    _4796++;
                                                    continue;
                                                }
                                                lit += ((_4797 / vec3(_4798)) * w);
                                                visibility += w;
                                            }
                                        }
                                    }
                                }
                                if (_67_ladder_break)
                                {
                                    break;
                                }
                                word++;
                                continue;
                            }
                            vec3 indirect;
                            if (visibility > 0.0)
                            {
                                indirect = lit / vec3(visibility);
                            }
                            else
                            {
                                indirect = textureLod(_6905, (vec2(probe00 * ivec2(4)) + vec2(0.5)) / Globals.uAtlasSize.xy, 0.0).xyz;
                            }
                            vec3 _2051 = _3823.xyz;
                            vec3 _4958;
                            {
                                if (Globals.uBoost >= 1.0)
                                {
                                    _4958 = _2051;
                                }
                                else
                                {
                                    float _4965 = dot(_2051, vec3(0.300000011920928955078125, 0.589999973773956298828125, 0.10999999940395355224609375));
                                    _4958 = min(clamp(_2051 * (pow(max(_4965, 0.0), Globals.uBoost) / max(_4965, 9.9999999392252902907785028219223e-09)), vec3(0.0), vec3(1.0)), vec3(0.9900000095367431640625));
                                }
                            }
                            imageStore(uDirect, ivec2(uvec2(texelAt)), vec4((texelFetch(_6903, ivec3(texelAt, 0).xy, 0).xyz + indirect) * (_4958 * vec3(0.3183098733425140380859375)), 1.0));
                        }
                        else
                        {
                            if (Globals.uMode == 3)
                            {
                                vec3 _2109 = _3823.xyz;
                                vec3 _4979;
                                {
                                    if (Globals.uBoost >= 1.0)
                                    {
                                        _4979 = _2109;
                                    }
                                    else
                                    {
                                        float _4986 = dot(_2109, vec3(0.300000011920928955078125, 0.589999973773956298828125, 0.10999999940395355224609375));
                                        _4979 = min(clamp(_2109 * (pow(max(_4986, 0.0), Globals.uBoost) / max(_4986, 9.9999999392252902907785028219223e-09)), vec3(0.0), vec3(1.0)), vec3(0.9900000095367431640625));
                                    }
                                }
                                imageStore(uDirect, ivec2(uvec2(texelAt)), vec4(texelFetch(_6903, ivec3(texelAt, 0).xy, 0).xyz * (_4979 * vec3(0.3183098733425140380859375)), 1.0));
                            }
                            else
                            {
                                if (Globals.uProbe != 0)
                                {
                                    vec4 _5000;
                                    {
                                        if (Globals.uProbe == 5)
                                        {
                                            if (((texelAt.x | texelAt.y) & 7) != 0)
                                            {
                                                _5000 = vec4(0.0);
                                            }
                                            else
                                            {
                                                vec2 _5001;
                                                bool _5123;
                                                {
                                                    _5001 = vec2(0.0);
                                                    float _5003 = 1000000000.0;
                                                    if (Globals.uLookupBuckets <= 0)
                                                    {
                                                        _5123 = false;
                                                    }
                                                    else
                                                    {
                                                        ivec3 _5164 = ivec3(floor((world - Globals.uLookupMin) / vec3(Globals.uLookupCell)));
                                                        int _5376 = int((((uint(_5164.x) * 2376512323u) ^ (uint(_5164.y) * 3625334849u)) ^ (uint(_5164.z) * 3407524639u)) & uint(Globals.uLookupBuckets - 1));
                                                        uvec2 _5169 = uvec2(textureSize(_6890, 0));
                                                        vec2 _5176 = vec2(float(_5169.x), float(_5169.y));
                                                        bool _5126 = false;
                                                        bool _5127 = false;
                                                        int _5128 = 0;
                                                        bool _5129;
                                                        ivec2 _5130;
                                                        bool _5134;
                                                        bool _5143;
                                                        bool _5144;
                                                        bool _5145;
                                                        bool _5146;
                                                        bool _5147;
                                                        ivec2 _5377;
                                                        for (;;)
                                                        {
                                                            if (_5128 <= uCells_1._member0[Globals.uLookupBuckets].y)
                                                            {
                                                                _5129 = !_5126;
                                                            }
                                                            else
                                                            {
                                                                _5129 = false;
                                                            }
                                                            if (!_5129)
                                                            {
                                                                break;
                                                            }
                                                            bool _5196 = _5128 == 0;
                                                            if (_5196)
                                                            {
                                                                _5130 = uCells_1._member0[_5376];
                                                            }
                                                            else
                                                            {
                                                                int _5381 = uCells_1._member0[Globals.uLookupBuckets].x + ((_5128 - 1) * 6);
                                                                float _5397 = intBitsToFloat(uCellPages_1._member0[_5381 + 3]);
                                                                vec3 _5399 = world - vec3(intBitsToFloat(uCellPages_1._member0[_5381]), intBitsToFloat(uCellPages_1._member0[_5381 + 1]), intBitsToFloat(uCellPages_1._member0[_5381 + 2]));
                                                                if (dot(_5399, _5399) > (_5397 * _5397))
                                                                {
                                                                    _5377 = ivec2(0);
                                                                }
                                                                else
                                                                {
                                                                    _5377 = ivec2(uCellPages_1._member0[_5381 + 4], uCellPages_1._member0[_5381 + 5]);
                                                                }
                                                                _5130 = _5377;
                                                            }
                                                            bool _5131 = _5126;
                                                            bool _5132 = _5127;
                                                            int _5133 = 0;
                                                            for (;;)
                                                            {
                                                                bool _5208_ladder_break = false;
                                                                {
                                                                    if (_5133 < _5130.y)
                                                                    {
                                                                        _5134 = !_5131;
                                                                    }
                                                                    else
                                                                    {
                                                                        _5134 = false;
                                                                    }
                                                                    if (!_5134)
                                                                    {
                                                                        _5208_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        int _5225 = _5130.x + _5133;
                                                                        int _5228 = uCellPages_1._member0[_5225] * 10;
                                                                        if (!((uPages_1._member0[_5228 + 5].w > 0.5) == _5196))
                                                                        {
                                                                            int _5237 = _5228 + 9;
                                                                            vec3 _5241 = world - uPages_1._member0[_5237].xyz;
                                                                            if (!(dot(_5241, _5241) > (uPages_1._member0[_5237].w * uPages_1._member0[_5237].w)))
                                                                            {
                                                                                int _5415 = uCellPages_1._member0[_5225] * 10;
                                                                                vec4 _5142 = uPages_1._member0[_5415 + 1];
                                                                                int _5421 = _5415 + 2;
                                                                                int _5424 = _5415 + 3;
                                                                                int _5427 = _5415 + 4;
                                                                                int _5433 = _5415 + 6;
                                                                                int _5436 = _5415 + 7;
                                                                                int _5439 = _5415 + 8;
                                                                                vec3 _5446 = world - vec3(uPages_1._member0[_5433].w, uPages_1._member0[_5436].w, uPages_1._member0[_5439].w);
                                                                                vec3 _5140 = vec3(dot(uPages_1._member0[_5433].xyz, vec3(-0.0)), dot(uPages_1._member0[_5436].xyz, vec3(-0.0)), dot(uPages_1._member0[_5439].xyz, vec3(-0.0)));
                                                                                vec3 _5459 = vec3(dot(uPages_1._member0[_5433].xyz, _5446), dot(uPages_1._member0[_5436].xyz, _5446), dot(uPages_1._member0[_5439].xyz, _5446)) - uPages_1._member0[_5421].xyz;
                                                                                vec2 _5469 = vec2(dot(_5459, uPages_1._member0[_5424].xyz), dot(_5459, uPages_1._member0[_5427].xyz)) / max(vec2(uPages_1._member0[_5421].w, uPages_1._member0[_5424].w), vec2(9.9999999747524270787835121154785e-07));
                                                                                vec2 _5135 = _5469;
                                                                                float _5137 = -dot(_5459, uPages_1._member0[_5415 + 5].xyz);
                                                                                float _5138 = uPages_1._member0[_5427].w;
                                                                                vec3 _5139 = uPages_1._member0[_5415 + 5].xyz;
                                                                                if (abs(_5469.x) > 1.0)
                                                                                {
                                                                                    _5143 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _5143 = abs(_5135.y) > 1.0;
                                                                                }
                                                                                if (!(_5143))
                                                                                {
                                                                                    if (false)
                                                                                    {
                                                                                        _5144 = dot(_5139, _5140) < (-0.0500000007450580596923828125);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _5144 = false;
                                                                                    }
                                                                                    if (!(_5144))
                                                                                    {
                                                                                        if (_5137 < (-0.25))
                                                                                        {
                                                                                            _5145 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _5145 = _5137 > (_5138 + 0.25);
                                                                                        }
                                                                                        if (!(_5145))
                                                                                        {
                                                                                            vec2 _5299 = (_5142.xy + (((_5135 * 0.5) + vec2(0.5)) * _5142.zw)) / _5176;
                                                                                            if (!(textureLod(_6892, _5299, 0.0).w < 0.5))
                                                                                            {
                                                                                                float _5319 = abs((textureLod(_6896, _5299, 0.0).x * _5138) - _5137);
                                                                                                if (_5319 < _5003)
                                                                                                {
                                                                                                    _5003 = _5319;
                                                                                                    _5001 = _5299;
                                                                                                    _5146 = _5319 < 0.0199999995529651641845703125;
                                                                                                    _5147 = true;
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    _5146 = _5131;
                                                                                                    _5147 = _5132;
                                                                                                }
                                                                                                _5131 = _5146;
                                                                                                _5132 = _5147;
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                if (_5208_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _5133++;
                                                                continue;
                                                            }
                                                            _5126 = _5131;
                                                            _5127 = _5132;
                                                            _5128++;
                                                            continue;
                                                        }
                                                        _5123 = _5127;
                                                    }
                                                }
                                                if (!_5123)
                                                {
                                                    _5000 = vec4(1.0, 0.0, 0.0, 1.0);
                                                }
                                                else
                                                {
                                                    uvec2 _5032 = uvec2(textureSize(_6890, 0));
                                                    vec2 _5043 = abs(_5001 - cardUv) * vec2(float(_5032.x), float(_5032.y));
                                                    vec4 _5006;
                                                    if (max(_5043.x, _5043.y) < 1.5)
                                                    {
                                                        _5006 = vec4(0.0, 1.0, 0.0, 1.0);
                                                    }
                                                    else
                                                    {
                                                        _5006 = vec4(1.0, 1.0, 0.0, 1.0);
                                                    }
                                                    _5000 = _5006;
                                                }
                                            }
                                        }
                                        else
                                        {
                                            if (Globals.uProbe == 4)
                                            {
                                                _5474 = false;
                                                vec4 _5475;
                                                {
                                                    int _5494 = max((Globals.uShadowLevels - 1), 0);
                                                    vec3 _5500 = world + ((worldNormal * Globals.uClipmapOrigin.data[0].w) * 1.5);
                                                    float _5509 = (Globals.uClipmapOrigin.data[0].w * float(Globals.uShadowResolution)) * float(1 << (Globals.uShadowLevels - 1));
                                                    int _5476 = 0;
                                                    float _5477 = 0.0;
                                                    bool _5478;
                                                    bool _5479;
                                                    float _5481;
                                                    float _5567;
                                                    bool _5569;
                                                    for (;;)
                                                    {
                                                        if (_5476 < 64)
                                                        {
                                                            _5478 = _5477 < _5509;
                                                        }
                                                        else
                                                        {
                                                            _5478 = false;
                                                        }
                                                        if (!_5478)
                                                        {
                                                            break;
                                                        }
                                                        vec3 _5528 = _5500 + (Globals.uSunDirection * _5477);
                                                        _5566 = false;
                                                        {
                                                            _5479 = false;
                                                            _5481 = Globals.uClipmapOrigin.data[0].w;
                                                            int _5568 = 0;
                                                            for (;;)
                                                            {
                                                                bool _5580_ladder_break = false;
                                                                {
                                                                    if (!(_5568 < Globals.uShadowLevels))
                                                                    {
                                                                        _5580_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _5595 = (_5528 - Globals.uClipmapOrigin.data[_5568].xyz) / vec3(Globals.uClipmapOrigin.data[_5568].w);
                                                                        if (any(lessThan(_5595, vec3(0.5))))
                                                                        {
                                                                            _5569 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _5569 = any(greaterThan(_5595, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_5569))
                                                                        {
                                                                            _5479 = true;
                                                                            _5481 = Globals.uClipmapOrigin.data[_5568].w;
                                                                            _5566 = true;
                                                                            _5567 = ((textureLod(_6898, vec3(_5595.x / float(Globals.uShadowResolution), _5595.y / float(Globals.uShadowResolution), ((float(_5568) * float(Globals.uShadowResolution)) + _5595.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_5568];
                                                                            _5580_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_5580_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _5568++;
                                                                continue;
                                                            }
                                                            if (!(_5566))
                                                            {
                                                                _5566 = true;
                                                                _5567 = 1000000.0;
                                                            }
                                                        }
                                                        if (!_5479)
                                                        {
                                                            _5474 = true;
                                                            _5475 = vec4(1.0, 0.0, _5477 / _5509, 1.0);
                                                            break;
                                                        }
                                                        if (_5567 < ((0.5 * _5481) * clamp(_5477 / max(2.0 * _5481, 9.9999999747524270787835121154785e-07), 0.0, 1.0)))
                                                        {
                                                            _5474 = true;
                                                            _5475 = vec4(0.0, _5481 / Globals.uClipmapOrigin.data[_5494].w, _5477 / _5509, 1.0);
                                                            break;
                                                        }
                                                        _5476++;
                                                        _5477 += max(_5567, _5481 * 0.25);
                                                        continue;
                                                    }
                                                    if (!(_5474))
                                                    {
                                                        _5474 = true;
                                                        _5475 = vec4(0.5, 0.0, clamp(_5477 / _5509, 0.0, 1.0), 1.0);
                                                    }
                                                }
                                                _5000 = _5475;
                                            }
                                            else
                                            {
                                                if (Globals.uProbe == 2)
                                                {
                                                    _5000 = vec4(clamp((world - Globals.uProbeMin) * Globals.uProbeInvExtent, vec3(0.0), vec3(1.0)), 1.0);
                                                }
                                                else
                                                {
                                                    if (Globals.uProbe == 3)
                                                    {
                                                        _5000 = vec4((worldNormal * 0.5) + vec3(0.5), 1.0);
                                                    }
                                                    else
                                                    {
                                                        vec3 _5085 = world + ((worldNormal * Globals.uClipmapOrigin.data[0].w) * 1.5);
                                                        _5676 = false;
                                                        bool _5007;
                                                        float _5008;
                                                        float _5677;
                                                        {
                                                            _5007 = false;
                                                            _5008 = 0.0;
                                                            int _5678 = 0;
                                                            bool _5679;
                                                            for (;;)
                                                            {
                                                                bool _5690_ladder_break = false;
                                                                {
                                                                    if (!(_5678 < Globals.uShadowLevels))
                                                                    {
                                                                        _5690_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _5705 = (_5085 - Globals.uClipmapOrigin.data[_5678].xyz) / vec3(Globals.uClipmapOrigin.data[_5678].w);
                                                                        if (any(lessThan(_5705, vec3(0.5))))
                                                                        {
                                                                            _5679 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _5679 = any(greaterThan(_5705, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                        }
                                                                        if (!(_5679))
                                                                        {
                                                                            _5007 = true;
                                                                            vec4 _5752 = textureLod(_6898, vec3(_5705.x / float(Globals.uShadowResolution), _5705.y / float(Globals.uShadowResolution), ((float(_5678) * float(Globals.uShadowResolution)) + _5705.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0);
                                                                            float _5754 = _5752.x;
                                                                            _5008 = _5754;
                                                                            _5676 = true;
                                                                            _5677 = ((_5754 * 2.0) - 1.0) * Globals.uClipmapRange.data[_5678];
                                                                            _5690_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_5690_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _5678++;
                                                                continue;
                                                            }
                                                            if (!(_5676))
                                                            {
                                                                _5676 = true;
                                                                _5677 = 1000000.0;
                                                            }
                                                        }
                                                        float _5010;
                                                        if (Globals.uShadowLevels > 0)
                                                        {
                                                            _5010 = clamp(Globals.uClipmapRange.data[0] / (Globals.uClipmapOrigin.data[0].w * 4.0), 0.0, 1.0);
                                                        }
                                                        else
                                                        {
                                                            _5010 = 0.0;
                                                        }
                                                        float _5011;
                                                        if (_5007)
                                                        {
                                                            _5011 = clamp(_5677 / (Globals.uClipmapOrigin.data[0].w * 4.0), 0.0, 1.0);
                                                        }
                                                        else
                                                        {
                                                            _5011 = 1.0;
                                                        }
                                                        float _5012;
                                                        if (_5007)
                                                        {
                                                            _5012 = 1.0;
                                                        }
                                                        else
                                                        {
                                                            _5012 = 0.5;
                                                        }
                                                        _5000 = vec4(_5010, _5008, _5011, _5012);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    imageStore(uDirect, ivec2(uvec2(texelAt)), _5000);
                                }
                                else
                                {
                                    float _2666 = max(dot(worldNormal, Globals.uSunDirection), 0.0);
                                    if (_2666 > 0.0)
                                    {
                                        _5783 = false;
                                        float _5784;
                                        {
                                            if (Globals.uShadowLevels <= 0)
                                            {
                                                _5783 = true;
                                                _5784 = 1.0;
                                            }
                                            else
                                            {
                                                vec3 _5807 = world + ((worldNormal * Globals.uClipmapOrigin.data[0].w) * 1.5);
                                                float _5818 = (Globals.uClipmapOrigin.data[0].w * float(Globals.uShadowResolution)) * float(1 << (Globals.uShadowLevels - 1));
                                                int _5785 = 0;
                                                float _5786 = 0.0;
                                                bool _5787;
                                                bool _5788;
                                                float _5790;
                                                float _5865;
                                                bool _5867;
                                                for (;;)
                                                {
                                                    if (_5785 < 64)
                                                    {
                                                        _5787 = _5786 < _5818;
                                                    }
                                                    else
                                                    {
                                                        _5787 = false;
                                                    }
                                                    if (!_5787)
                                                    {
                                                        break;
                                                    }
                                                    vec3 _5835 = _5807 + (Globals.uSunDirection * _5786);
                                                    _5864 = false;
                                                    {
                                                        _5788 = false;
                                                        _5790 = Globals.uClipmapOrigin.data[0].w;
                                                        int _5866 = 0;
                                                        for (;;)
                                                        {
                                                            bool _5878_ladder_break = false;
                                                            {
                                                                if (!(_5866 < Globals.uShadowLevels))
                                                                {
                                                                    _5878_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _5893 = (_5835 - Globals.uClipmapOrigin.data[_5866].xyz) / vec3(Globals.uClipmapOrigin.data[_5866].w);
                                                                    if (any(lessThan(_5893, vec3(0.5))))
                                                                    {
                                                                        _5867 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _5867 = any(greaterThan(_5893, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                    }
                                                                    if (!(_5867))
                                                                    {
                                                                        _5788 = true;
                                                                        _5790 = Globals.uClipmapOrigin.data[_5866].w;
                                                                        _5864 = true;
                                                                        _5865 = ((textureLod(_6898, vec3(_5893.x / float(Globals.uShadowResolution), _5893.y / float(Globals.uShadowResolution), ((float(_5866) * float(Globals.uShadowResolution)) + _5893.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_5866];
                                                                        _5878_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_5878_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _5866++;
                                                            continue;
                                                        }
                                                        if (!(_5864))
                                                        {
                                                            _5864 = true;
                                                            _5865 = 1000000.0;
                                                        }
                                                    }
                                                    if (!_5788)
                                                    {
                                                        _5783 = true;
                                                        _5784 = 1.0;
                                                        break;
                                                    }
                                                    if (_5865 < ((0.5 * _5790) * clamp(_5786 / max(2.0 * _5790, 9.9999999747524270787835121154785e-07), 0.0, 1.0)))
                                                    {
                                                        _5783 = true;
                                                        _5784 = 0.0;
                                                        break;
                                                    }
                                                    _5785++;
                                                    _5786 += max(_5865, _5790 * 0.25);
                                                    continue;
                                                }
                                                if (!(_5783))
                                                {
                                                    _5783 = true;
                                                    _5784 = 1.0;
                                                }
                                            }
                                        }
                                        visibility = _5784;
                                    }
                                    else
                                    {
                                        visibility = 1.0;
                                    }
                                    vec3 _5975;
                                    {
                                        if (Globals.uShadowLevels <= 0)
                                        {
                                            vec3 _6056;
                                            {
                                                if (Globals.uSkyShValid == 0)
                                                {
                                                    _6056 = Globals.uSkyColour * ((worldNormal.z * 0.5) + 0.5);
                                                }
                                                else
                                                {
                                                    vec4 _6071 = vec4(worldNormal, 1.0);
                                                    vec4 _6074 = _6071.xyzz * _6071.yzzx;
                                                    _6056 = max(vec3(0.0), (vec3(dot(Globals.uSkySh.data[0], _6071), dot(Globals.uSkySh.data[1], _6071), dot(Globals.uSkySh.data[2], _6071)) + vec3(dot(Globals.uSkySh.data[3], _6074), dot(Globals.uSkySh.data[4], _6074), dot(Globals.uSkySh.data[5], _6074))) + (Globals.uSkySh.data[6].xyz * ((worldNormal.x * worldNormal.x) - (worldNormal.y * worldNormal.y))));
                                                }
                                            }
                                            _5975 = _6056 * 3.1415927410125732421875;
                                        }
                                        else
                                        {
                                            vec3 _5976;
                                            if (abs(worldNormal.z) < 0.89999997615814208984375)
                                            {
                                                _5976 = vec3(0.0, 0.0, 1.0);
                                            }
                                            else
                                            {
                                                _5976 = vec3(1.0, 0.0, 0.0);
                                            }
                                            vec3 _5997 = normalize(cross(worldNormal, _5976));
                                            vec3 _5998 = cross(worldNormal, _5997);
                                            vec3 _6000 = floor(world * 8.0);
                                            float _6004 = fract(sin(dot(_6000, vec3(12.98980045318603515625, 78.233001708984375, 37.71900177001953125))) * 43758.546875);
                                            float _6008 = fract(sin(dot(_6000, vec3(39.34600067138671875, 11.1350002288818359375, 83.154998779296875))) * 24634.634765625);
                                            int _5978 = 0;
                                            vec3 _5977 = vec3(0.0);
                                            vec3 _6140;
                                            float _6200;
                                            bool _6203;
                                            bool _6204;
                                            float _6206;
                                            float _6281;
                                            bool _6283;
                                            for (;;)
                                            {
                                                if (!(_5978 < 8))
                                                {
                                                    break;
                                                }
                                                float _6020 = (float(_5978) + _6008) * 0.125;
                                                uint _6113 = uint(_5978);
                                                uint _6116 = (_6113 << 16u) | (_6113 >> 16u);
                                                uint _6121 = ((_6116 & 1431655765u) << 1u) | ((_6116 & 2863311530u) >> 1u);
                                                uint _6126 = ((_6121 & 858993459u) << 2u) | ((_6121 & 3435973836u) >> 2u);
                                                uint _6131 = ((_6126 & 252645135u) << 4u) | ((_6126 & 4042322160u) >> 4u);
                                                float _6025 = sqrt(_6020);
                                                float _6026 = 6.283185482025146484375 * fract((float(((_6131 & 16711935u) << 8u) | ((_6131 & 4278255360u) >> 8u)) * 2.3283064365386962890625e-10) + _6004);
                                                vec3 _6039 = normalize(((_5997 * (_6025 * cos(_6026))) + (_5998 * (_6025 * sin(_6026)))) + (worldNormal * sqrt(max(0.0, 1.0 - _6020))));
                                                {
                                                    if (Globals.uSkyShValid == 0)
                                                    {
                                                        _6140 = Globals.uSkyColour * ((_6039.z * 0.5) + 0.5);
                                                    }
                                                    else
                                                    {
                                                        vec4 _6155 = vec4(_6039, 1.0);
                                                        vec4 _6158 = _6155.xyzz * _6155.yzzx;
                                                        float _6184 = _6039.x;
                                                        float _6186 = _6039.y;
                                                        _6140 = max(vec3(0.0), (vec3(dot(Globals.uSkySh.data[0], _6155), dot(Globals.uSkySh.data[1], _6155), dot(Globals.uSkySh.data[2], _6155)) + vec3(dot(Globals.uSkySh.data[3], _6158), dot(Globals.uSkySh.data[4], _6158), dot(Globals.uSkySh.data[5], _6158))) + (Globals.uSkySh.data[6].xyz * ((_6184 * _6184) - (_6186 * _6186))));
                                                    }
                                                }
                                                _6199 = false;
                                                {
                                                    if (Globals.uShadowLevels <= 0)
                                                    {
                                                        _6199 = true;
                                                        _6200 = 1.0;
                                                    }
                                                    else
                                                    {
                                                        vec3 _6223 = world + ((worldNormal * Globals.uClipmapOrigin.data[0].w) * 1.5);
                                                        float _6234 = (Globals.uClipmapOrigin.data[0].w * float(Globals.uShadowResolution)) * float(1 << (Globals.uShadowLevels - 1));
                                                        int _6201 = 0;
                                                        float _6202 = 0.0;
                                                        for (;;)
                                                        {
                                                            if (_6201 < 64)
                                                            {
                                                                _6203 = _6202 < _6234;
                                                            }
                                                            else
                                                            {
                                                                _6203 = false;
                                                            }
                                                            if (!_6203)
                                                            {
                                                                break;
                                                            }
                                                            vec3 _6251 = _6223 + (_6039 * _6202);
                                                            _6280 = false;
                                                            {
                                                                _6204 = false;
                                                                _6206 = Globals.uClipmapOrigin.data[0].w;
                                                                int _6282 = 0;
                                                                for (;;)
                                                                {
                                                                    bool _6294_ladder_break = false;
                                                                    {
                                                                        if (!(_6282 < Globals.uShadowLevels))
                                                                        {
                                                                            _6294_ladder_break = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec3 _6309 = (_6251 - Globals.uClipmapOrigin.data[_6282].xyz) / vec3(Globals.uClipmapOrigin.data[_6282].w);
                                                                            if (any(lessThan(_6309, vec3(0.5))))
                                                                            {
                                                                                _6283 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _6283 = any(greaterThan(_6309, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                            }
                                                                            if (!(_6283))
                                                                            {
                                                                                _6204 = true;
                                                                                _6206 = Globals.uClipmapOrigin.data[_6282].w;
                                                                                _6280 = true;
                                                                                _6281 = ((textureLod(_6898, vec3(_6309.x / float(Globals.uShadowResolution), _6309.y / float(Globals.uShadowResolution), ((float(_6282) * float(Globals.uShadowResolution)) + _6309.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6282];
                                                                                _6294_ladder_break = true;
                                                                            }
                                                                        }
                                                                    }
                                                                    if (_6294_ladder_break)
                                                                    {
                                                                        break;
                                                                    }
                                                                    _6282++;
                                                                    continue;
                                                                }
                                                                if (!(_6280))
                                                                {
                                                                    _6280 = true;
                                                                    _6281 = 1000000.0;
                                                                }
                                                            }
                                                            if (!_6204)
                                                            {
                                                                _6199 = true;
                                                                _6200 = 1.0;
                                                                break;
                                                            }
                                                            if (_6281 < ((0.5 * _6206) * clamp(_6202 / max(2.0 * _6206, 9.9999999747524270787835121154785e-07), 0.0, 1.0)))
                                                            {
                                                                _6199 = true;
                                                                _6200 = 0.0;
                                                                break;
                                                            }
                                                            _6201++;
                                                            _6202 += max(_6281, _6206 * 0.25);
                                                            continue;
                                                        }
                                                        if (!(_6199))
                                                        {
                                                            _6199 = true;
                                                            _6200 = 1.0;
                                                        }
                                                    }
                                                }
                                                _5978++;
                                                _5977 += (_6140 * _6200);
                                                continue;
                                            }
                                            _5975 = _5977 * 0.3926990926265716552734375;
                                        }
                                    }
                                    int vectors = (Globals.uLightCount + 127) / 128;
                                    int movers = Globals.uLightCount * 3;
                                    int _2986 = movers + ((entry.x + 1) * vectors);
                                    uint mask = 0u;
                                    word = 0;
                                    lit = ((Globals.uSunColour * _2666) * visibility) + _5975;
                                    uint mask_1;
                                    int word_1;
                                    float aim;
                                    float reaches;
                                    float _6391;
                                    float _6642;
                                    bool _6645;
                                    bool _6646;
                                    float _6648;
                                    float _6718;
                                    bool _6720;
                                    for (;;)
                                    {
                                        if (mask != 0u)
                                        {
                                            _18 = true;
                                        }
                                        else
                                        {
                                            _18 = word < (vectors * 4);
                                        }
                                        if (!_18)
                                        {
                                            break;
                                        }
                                        if (mask == 0u)
                                        {
                                            int _3006 = word;
                                            int block = _3006 / 4;
                                            uvec4 _45 = floatBitsToUint(uLights_1._member0[_2986 + block]) | floatBitsToUint(uLights_1._member0[movers + block]);
                                            int _3020 = _3006 - 4 * (_3006 / 4);
                                            int _3024 = _3006 + 1;
                                            if (_45[_3020] == 0u)
                                            {
                                                mask = _45[_3020];
                                                word = _3024;
                                                continue;
                                            }
                                            word_1 = _3024;
                                            mask_1 = _45[_3020];
                                        }
                                        else
                                        {
                                            word_1 = word;
                                            mask_1 = mask;
                                        }
                                        uint mask_2 = mask_1 & (mask_1 - 1u);
                                        int _3049 = (((word_1 - 1) * 32) + int(uint(findLSB(mask_1)))) * 3;
                                        int _3052 = _3049 + 1;
                                        int _3055 = _3049 + 2;
                                        vec3 delta = uLights_1._member0[_3049].xyz - world;
                                        float _3061 = dot(delta, delta);
                                        float _3065 = max(uLights_1._member0[_3049].w * 3.0, 2.0);
                                        float reachSquared = _3065 * _3065;
                                        if (_3061 >= reachSquared)
                                        {
                                            mask = mask_2;
                                            word = word_1;
                                            continue;
                                        }
                                        vec3 toLight = delta * inversesqrt(max(_3061, 9.9999999747524270787835121154785e-07));
                                        float _3078 = max(dot(worldNormal, toLight), 0.0);
                                        if (_3078 <= 0.0)
                                        {
                                            mask = mask_2;
                                            word = word_1;
                                            continue;
                                        }
                                        float _3091 = clamp(1.0 - ((_3061 * _3061) / (reachSquared * reachSquared)), 0.0, 1.0);
                                        if (dot(uLights_1._member0[_3055].xyz, uLights_1._member0[_3055].xyz) > 0.25)
                                        {
                                            aim = max(dot(normalize(uLights_1._member0[_3055].xyz), -toLight), 0.0);
                                        }
                                        else
                                        {
                                            aim = 1.0;
                                        }
                                        float contribution = (((((uLights_1._member0[_3052].w * Globals.uLocalScale) * _3078) * (1.0 / (_3061 + 1.0))) * _3091) * _3091) * aim;
                                        if ((contribution * dot(uLights_1._member0[_3052].xyz, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875))) < 9.9999997473787516355514526367188e-06)
                                        {
                                            mask = mask_2;
                                            word = word_1;
                                            continue;
                                        }
                                        int _3130 = floatBitsToInt(uLights_1._member0[_3055].w);
                                        {
                                            if (_3130 < 0)
                                            {
                                                _6391 = -1.0;
                                            }
                                            else
                                            {
                                                uint _6392 = uvec3(textureSize(_6908, 0)).x;
                                                float _6395 = 0.25;
                                                int _6396 = 0;
                                                for (;;)
                                                {
                                                    if (!(_6396 < 6))
                                                    {
                                                        break;
                                                    }
                                                    int _6429 = ((_3130 + _6396) * 5) + 3;
                                                    _6395 = max(_6395, dot(uLampMapRecords_1._member0[_6429].xyz, world) + uLampMapRecords_1._member0[_6429].w);
                                                    _6396++;
                                                    continue;
                                                }
                                                float _6444 = _6395;
                                                vec3 _6453 = world + (worldNormal * (0.0500000007450580596923828125 + (1.5 * ((_6444 * 2.0) / float(max(_6392, 1u))))));
                                                float _6397 = -1000000015047466219876688855040.0;
                                                int _6398 = _3130;
                                                _6396 = 0;
                                                for (;;)
                                                {
                                                    if (!(_6396 < 6))
                                                    {
                                                        break;
                                                    }
                                                    int _6463 = _3130 + _6396;
                                                    int _6465 = (_6463 * 5) + 3;
                                                    float _6471 = dot(uLampMapRecords_1._member0[_6465].xyz, _6453) + uLampMapRecords_1._member0[_6465].w;
                                                    if (_6471 > _6397)
                                                    {
                                                        _6397 = _6471;
                                                        _6398 = _6463;
                                                    }
                                                    _6396++;
                                                    continue;
                                                }
                                                int _6483 = _6398 * 5;
                                                int _6484 = _6483 + 4;
                                                if (uLampMapRecords_1._member0[_6484].z <= 0.0)
                                                {
                                                    _6391 = -1.0;
                                                }
                                                else
                                                {
                                                    int _6493 = _6483 + 1;
                                                    if (_6397 <= (uLampMapRecords_1._member0[_6484].y / ((-1.0) - uLampMapRecords_1._member0[_6484].x)))
                                                    {
                                                        _6391 = 1.0;
                                                    }
                                                    else
                                                    {
                                                        vec2 _6515 = vec2(dot(uLampMapRecords_1._member0[_6483].xyz, _6453) + uLampMapRecords_1._member0[_6483].w, dot(uLampMapRecords_1._member0[_6493].xyz, _6453) + uLampMapRecords_1._member0[_6493].w) / vec2(_6397);
                                                        uvec3 _6524 = uvec3(textureSize(_6908, 0));
                                                        uint _6525 = _6524.x;
                                                        ivec2 _6532 = ivec2(int(_6525), int(_6524.y));
                                                        float _6546 = (0.0500000007450580596923828125 + (0.004999999888241291046142578125 * _6397)) + (2.0 * ((_6397 * (2.0 / max(length(uLampMapRecords_1._member0[_6483].xyz), 0.001000000047497451305389404296875))) / float(max(_6525, 1u))));
                                                        vec2 _6550 = (vec2((_6515.x * 0.5) + 0.5, 0.5 - (_6515.y * 0.5)) * vec2(_6532)) - vec2(0.5);
                                                        vec2 _6551 = floor(_6550);
                                                        ivec2 _6554 = ivec2(_6551) - ivec2(1);
                                                        vec2 _6555 = _6550 - _6551;
                                                        int _6404 = 0;
                                                        float _6402 = 0.0;
                                                        float _6403 = 0.0;
                                                        for (;;)
                                                        {
                                                            if (!(_6404 < 4))
                                                            {
                                                                break;
                                                            }
                                                            int _6406 = 0;
                                                            float _6405 = _6403;
                                                            for (;;)
                                                            {
                                                                if (!(_6406 < 4))
                                                                {
                                                                    break;
                                                                }
                                                                int _6574 = _6406;
                                                                vec2 _6640 = clamp(vec2(1.0) - (abs(vec2(float(_6574) - 1.0, float(_6404) - 1.0) - _6555) * vec2(0.5)), vec2(0.0), vec2(1.0));
                                                                float _6607 = _6640.x * _6640.y;
                                                                if ((uLampMapRecords_1._member0[_6484].y / min(((texelFetch(_6908, ivec4(clamp(_6554 + ivec2(_6574, _6404), ivec2(0), _6532 - ivec2(1)), _6398, 0).xyz, 0).x * 2.0) - 1.0) - uLampMapRecords_1._member0[_6484].x, -9.9999999747524270787835121154785e-07)) >= (_6397 - _6546))
                                                                {
                                                                    _6395 = _6607;
                                                                }
                                                                else
                                                                {
                                                                    _6395 = 0.0;
                                                                }
                                                                _6406++;
                                                                _6402 += _6395;
                                                                _6405 += _6607;
                                                                continue;
                                                            }
                                                            _6404++;
                                                            _6403 = _6405;
                                                            continue;
                                                        }
                                                        _6391 = _6402 / max(_6403, 9.9999997473787516355514526367188e-05);
                                                    }
                                                }
                                            }
                                        }
                                        if (_6391 < 0.0)
                                        {
                                            _6641 = false;
                                            {
                                                if (Globals.uShadowLevels <= 0)
                                                {
                                                    _6641 = true;
                                                    _6642 = 1.0;
                                                }
                                                else
                                                {
                                                    vec3 _6665 = world + ((worldNormal * Globals.uClipmapOrigin.data[0].w) * 1.5);
                                                    vec3 _6666 = uLights_1._member0[_3049].xyz - _6665;
                                                    float _6667 = length(_6666);
                                                    float _6669 = _6667 - max(0.119999997317790985107421875, Globals.uClipmapOrigin.data[0].w);
                                                    if (_6669 <= 0.0)
                                                    {
                                                        _6641 = true;
                                                        _6642 = 1.0;
                                                    }
                                                    else
                                                    {
                                                        vec3 _6674 = _6666 / vec3(_6667);
                                                        int _6643 = 0;
                                                        float _6644 = 0.0;
                                                        for (;;)
                                                        {
                                                            if (_6643 < 48)
                                                            {
                                                                _6645 = _6644 < _6669;
                                                            }
                                                            else
                                                            {
                                                                _6645 = false;
                                                            }
                                                            if (!_6645)
                                                            {
                                                                break;
                                                            }
                                                            vec3 _6691 = _6665 + (_6674 * _6644);
                                                            _6717 = false;
                                                            {
                                                                _6646 = false;
                                                                _6648 = Globals.uClipmapOrigin.data[0].w;
                                                                int _6719 = 0;
                                                                for (;;)
                                                                {
                                                                    bool _6731_ladder_break = false;
                                                                    {
                                                                        if (!(_6719 < Globals.uShadowLevels))
                                                                        {
                                                                            _6731_ladder_break = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            vec3 _6746 = (_6691 - Globals.uClipmapOrigin.data[_6719].xyz) / vec3(Globals.uClipmapOrigin.data[_6719].w);
                                                                            if (any(lessThan(_6746, vec3(0.5))))
                                                                            {
                                                                                _6720 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _6720 = any(greaterThan(_6746, vec3(float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5, float(Globals.uShadowResolution) - 0.5)));
                                                                            }
                                                                            if (!(_6720))
                                                                            {
                                                                                _6646 = true;
                                                                                _6648 = Globals.uClipmapOrigin.data[_6719].w;
                                                                                _6717 = true;
                                                                                _6718 = ((textureLod(_6898, vec3(_6746.x / float(Globals.uShadowResolution), _6746.y / float(Globals.uShadowResolution), ((float(_6719) * float(Globals.uShadowResolution)) + _6746.z) / float(Globals.uShadowResolution * Globals.uShadowLevels)), 0.0).x * 2.0) - 1.0) * Globals.uClipmapRange.data[_6719];
                                                                                _6731_ladder_break = true;
                                                                            }
                                                                        }
                                                                    }
                                                                    if (_6731_ladder_break)
                                                                    {
                                                                        break;
                                                                    }
                                                                    _6719++;
                                                                    continue;
                                                                }
                                                                if (!(_6717))
                                                                {
                                                                    _6717 = true;
                                                                    _6718 = 1000000.0;
                                                                }
                                                            }
                                                            if (!_6646)
                                                            {
                                                                _6641 = true;
                                                                _6642 = 1.0;
                                                                break;
                                                            }
                                                            if (_6718 < ((0.5 * _6648) * clamp(_6644 / max(2.0 * _6648, 9.9999999747524270787835121154785e-07), 0.0, 1.0)))
                                                            {
                                                                _6641 = true;
                                                                _6642 = 0.0;
                                                                break;
                                                            }
                                                            _6643++;
                                                            _6644 += max(_6718, _6648 * 0.25);
                                                            continue;
                                                        }
                                                        if (!(_6641))
                                                        {
                                                            _6641 = true;
                                                            _6642 = 1.0;
                                                        }
                                                    }
                                                }
                                            }
                                            reaches = _6642;
                                        }
                                        else
                                        {
                                            reaches = _6391;
                                        }
                                        if (reaches <= 0.0)
                                        {
                                            mask = mask_2;
                                            word = word_1;
                                            continue;
                                        }
                                        mask = mask_2;
                                        word = word_1;
                                        lit += (uLights_1._member0[_3052].xyz * (contribution * reaches));
                                        continue;
                                    }
                                    imageStore(uDirect, ivec2(uvec2(texelAt)), vec4(lit, 1.0));
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}

