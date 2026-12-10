#version 430
#if defined(GL_EXT_control_flow_attributes)
#extension GL_EXT_control_flow_attributes : require
#define SPIRV_CROSS_FLATTEN [[flatten]]
#define SPIRV_CROSS_BRANCH [[dont_flatten]]
#define SPIRV_CROSS_UNROLL [[unroll]]
#define SPIRV_CROSS_LOOP [[dont_unroll]]
#else
#define SPIRV_CROSS_FLATTEN
#define SPIRV_CROSS_BRANCH
#define SPIRV_CROSS_UNROLL
#define SPIRV_CROSS_LOOP
#endif
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

struct _Array_std140_vector_float_4_4
{
    vec4 data[4];
};

struct _Array_std140_float4
{
    float data[4];
};

uniform vec2 _1299_comp[4] = vec2[](vec2(0.0), vec2(0.430000007152557373046875, 0.709999978542327880859375), vec2(0.790000021457672119140625, 0.23999999463558197021484375), vec2(0.17000000178813934326171875, 0.4600000083446502685546875));

layout(binding = 0, std140) uniform Params_std140
{
    layout(row_major) mat4 viewToWorld;
    vec4 unproject;
    vec4 resolution;
    vec4 ssr;
    vec4 misc;
    vec4 wet0;
    vec4 wet1;
    vec4 wet2;
    vec4 shelter0;
    vec4 shelter1;
    vec4 shelter2;
    vec4 trace;
    vec4 cacheOrigin;
    vec4 cacheGrid;
    vec4 cacheAtlas;
    vec4 trace2;
    vec4 field;
    _Array_std140_vector_float_4_4 sdfOrigin;
    _Array_std140_float4 sdfRange;
} p;

layout(binding = 1, std430) restrict readonly buffer StructuredBuffer
{
    ivec2 _member0[];
} uCells;

layout(binding = 2, std430) restrict readonly buffer uCellPages
{
    int _member0[];
} uCellPages_1;

layout(binding = 0, std430) restrict readonly buffer uPages
{
    vec4 _member0[];
} uPages_1;

layout(binding = 0, rgba16f) uniform restrict writeonly image2D uReflection;
layout(binding = 2) uniform sampler2D _8086;
layout(binding = 4) uniform sampler2D _8088;
layout(binding = 3) uniform sampler2D _8090;
layout(binding = 7) uniform sampler2D _8093;
layout(binding = 8) uniform sampler2D _8095;
layout(binding = 1) uniform sampler2D _8098;
layout(binding = 0) uniform sampler2D _8100;
layout(binding = 5) uniform sampler2D _8103;
layout(binding = 6) uniform sampler2D _8105;
layout(binding = 13) uniform sampler3D _8107;
layout(binding = 9) uniform sampler2D _8110;
layout(binding = 10) uniform sampler2D _8112;
layout(binding = 11) uniform sampler2D _8114;
layout(binding = 12) uniform sampler2D _8116;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    bool _6731 = false;
    bool _6573 = false;
    bool _6415 = false;
    bool _6304 = false;
    {
        ivec2 _245 = ivec2(gl_GlobalInvocationID.xy);
        bool marches;
        if (_245.x >= int(p.resolution.x))
        {
            marches = true;
        }
        else
        {
            marches = _245.y >= int(p.resolution.y);
        }
        if (!(marches))
        {
            vec2 _278 = vec2(_245);
            vec2 uv = (_278 + vec2(0.5)) * p.resolution.zw;
            bool raw = p.wet2.z > 0.5;
            vec4 _3877 = textureLod(_8086, uv, 0.0);
            float _3878 = _3877.x;
            vec4 sampled = textureLod(_8088, uv, 0.0);
            if (_3878 <= 0.0)
            {
                marches = true;
            }
            else
            {
                marches = (int((sampled.w * 255.0) + 0.5) & 15) == 0;
            }
            if (marches)
            {
                marches = true;
            }
            else
            {
                marches = _3878 >= 0.89999997615814208984375;
            }
            if (marches)
            {
                marches = true;
            }
            else
            {
                marches = (int((sampled.w * 255.0) + 0.5) & 16) != 0;
            }
            if (marches)
            {
                imageStore(uReflection, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
            }
            else
            {
                bool traces = p.trace.x > 0.5;
                bool _377 = !traces;
                if (_377)
                {
                    marches = p.field.x > 0.5;
                }
                else
                {
                    marches = false;
                }
                vec3 _401 = normalize((textureLod(_8090, uv, 0.0).xyz * 2.0) - vec3(1.0));
                float metallic_1 = sampled.x;
                float roughness_1 = sampled.z;
                float _3915 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _3878)) * (p.unproject.w - p.unproject.z)));
                vec2 _3892 = (uv * 2.0) - vec2(1.0);
                vec3 _3902 = vec3((_3892.x * _3915) / p.unproject.x, ((-_3892.y) * _3915) / p.unproject.y, _3915);
                vec3 _459 = normalize(_3902 * mat3(spvWorkaroundRowMajor(p.viewToWorld)[0].xyz, spvWorkaroundRowMajor(p.viewToWorld)[1].xyz, spvWorkaroundRowMajor(p.viewToWorld)[2].xyz));
                vec3 _460 = -_459;
                float _462 = max(dot(_401, _460), 0.001000000047497451305389404296875);
                vec3 _472 = _3902 * mat3(spvWorkaroundRowMajor(p.viewToWorld)[0].xyz, spvWorkaroundRowMajor(p.viewToWorld)[1].xyz, spvWorkaroundRowMajor(p.viewToWorld)[2].xyz);
                float _3927 = max(p.misc.x, 0.0);
                bool screenAllowed;
                if (_3927 > 0.0)
                {
                    screenAllowed = _401.z > 0.977999985218048095703125;
                }
                else
                {
                    screenAllowed = false;
                }
                if (screenAllowed)
                {
                    bool _3949;
                    {
                        ivec2 _4023 = ivec2(floor(((_472.xy + p.wet1.zw) - p.shelter0.xy) * p.shelter0.z));
                        vec2 _7931 = p.shelter2.xy;
                        bool _4024;
                        if (p.wet2.x > 0.5)
                        {
                            _4024 = _4023.x >= 0;
                        }
                        else
                        {
                            _4024 = false;
                        }
                        if (_4024)
                        {
                            _4024 = _4023.y >= 0;
                        }
                        else
                        {
                            _4024 = false;
                        }
                        if (_4024)
                        {
                            _4024 = _4023.x < int(_7931.x);
                        }
                        else
                        {
                            _4024 = false;
                        }
                        if (_4024)
                        {
                            _4024 = _4023.y < int(_7931.y);
                        }
                        else
                        {
                            _4024 = false;
                        }
                        if (!_4024)
                        {
                            _3949 = false;
                        }
                        else
                        {
                            vec4 _3971 = texelFetch(_8093, ivec3(_4023, 0).xy, 0);
                            float _7935 = p.shelter0.w;
                            float _7936 = p.shelter1.x;
                            float _4074 = floor((_3971.z * 255.0) + 0.5) + (floor((_3971.y * 255.0) + 0.5) * 256.0);
                            float _4062;
                            if (_4074 < 0.5)
                            {
                                _4062 = -1000000015047466219876688855040.0;
                            }
                            else
                            {
                                _4062 = _7935 + ((_4074 - 1.0) * _7936);
                            }
                            float _3978 = _472.z + p.wet2.y;
                            float _7940 = p.shelter1.z;
                            bool _4087;
                            if (_4062 > (_3978 + p.shelter1.y))
                            {
                                _4087 = _4062 < (_3978 + _7940);
                            }
                            else
                            {
                                _4087 = false;
                            }
                            _3949 = _4087;
                        }
                    }
                    screenAllowed = !_3949;
                }
                else
                {
                    screenAllowed = false;
                }
                float puddle;
                if (screenAllowed)
                {
                    float _4116 = max(p.wet0.y, 0.0500000007450580596923828125);
                    float _4124 = _4116 * 0.4600000083446502685546875;
                    vec2 _4149 = vec2((0.800000011920928955078125 * p.wet1.zw.x) - (0.60000002384185791015625 * p.wet1.zw.y), (0.60000002384185791015625 * p.wet1.zw.x) + (0.800000011920928955078125 * p.wet1.zw.y)) / vec2(_4124);
                    vec2 _4150 = floor(_4149);
                    float _4176 = _472.x;
                    float _4179 = _472.y;
                    vec2 _4128 = ((vec2((0.800000011920928955078125 * _4176) - (0.60000002384185791015625 * _4179), (0.60000002384185791015625 * _4176) + (0.800000011920928955078125 * _4179)) / vec2(_4124)) + (_4149 - _4150)) + vec2(11.30000019073486328125);
                    vec2 _4188 = floor(_4128);
                    vec2 _4189 = _4128 - _4188;
                    vec2 _4194 = (_4189 * _4189) * (vec2(3.0) - (_4189 * 2.0));
                    vec2 _4195 = _4188 + _4150;
                    uvec2 _4213 = uvec2(ivec2(_4195) + ivec2(1048576));
                    uint _4218 = (_4213.x * 73856093u) ^ (_4213.y * 19349663u);
                    uint _4221 = (_4218 ^ (_4218 >> uint(13))) * 1540483477u;
                    uvec2 _4232 = uvec2(ivec2(_4195 + vec2(1.0, 0.0)) + ivec2(1048576));
                    uint _4237 = (_4232.x * 73856093u) ^ (_4232.y * 19349663u);
                    uint _4240 = (_4237 ^ (_4237 >> uint(13))) * 1540483477u;
                    uvec2 _4251 = uvec2(ivec2(_4195 + vec2(0.0, 1.0)) + ivec2(1048576));
                    uint _4256 = (_4251.x * 73856093u) ^ (_4251.y * 19349663u);
                    uint _4259 = (_4256 ^ (_4256 >> uint(13))) * 1540483477u;
                    uvec2 _4270 = uvec2(ivec2(_4195 + vec2(1.0)) + ivec2(1048576));
                    uint _4275 = (_4270.x * 73856093u) ^ (_4270.y * 19349663u);
                    uint _4278 = (_4275 ^ (_4275 >> uint(13))) * 1540483477u;
                    float _4203 = _4194.x;
                    float _4207 = mix(mix(float((_4221 ^ (_4221 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_4240 ^ (_4240 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _4203), mix(float((_4259 ^ (_4259 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_4278 ^ (_4278 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _4203), _4194.y);
                    vec2 _4294 = p.wet1.zw / vec2(_4116);
                    vec2 _4295 = floor(_4294);
                    vec2 _4136 = ((vec2(_472.xy) / vec2(_4116)) + (_4294 - _4295)) + vec2((_4207 - 0.5) * 0.4000000059604644775390625);
                    vec2 _4333 = floor(_4136);
                    vec2 _4334 = _4136 - _4333;
                    vec2 _4339 = (_4334 * _4334) * (vec2(3.0) - (_4334 * 2.0));
                    vec2 _4340 = _4333 + _4295;
                    uvec2 _4358 = uvec2(ivec2(_4340) + ivec2(1048576));
                    uint _4363 = (_4358.x * 73856093u) ^ (_4358.y * 19349663u);
                    uint _4366 = (_4363 ^ (_4363 >> uint(13))) * 1540483477u;
                    uvec2 _4377 = uvec2(ivec2(_4340 + vec2(1.0, 0.0)) + ivec2(1048576));
                    uint _4382 = (_4377.x * 73856093u) ^ (_4377.y * 19349663u);
                    uint _4385 = (_4382 ^ (_4382 >> uint(13))) * 1540483477u;
                    uvec2 _4396 = uvec2(ivec2(_4340 + vec2(0.0, 1.0)) + ivec2(1048576));
                    uint _4401 = (_4396.x * 73856093u) ^ (_4396.y * 19349663u);
                    uint _4404 = (_4401 ^ (_4401 >> uint(13))) * 1540483477u;
                    uvec2 _4415 = uvec2(ivec2(_4340 + vec2(1.0)) + ivec2(1048576));
                    uint _4420 = (_4415.x * 73856093u) ^ (_4415.y * 19349663u);
                    uint _4423 = (_4420 ^ (_4420 >> uint(13))) * 1540483477u;
                    float _4348 = _4339.x;
                    puddle = (clamp((clamp(p.wet0.x, 0.0, 1.0) - ((mix(mix(float((_4366 ^ (_4366 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_4385 ^ (_4385 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _4348), mix(float((_4404 ^ (_4404 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_4423 ^ (_4423 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _4348), _4339.y) * 0.64999997615814208984375) + (_4207 * 0.3499999940395355224609375))) * 20.0, 0.0, 1.0) * clamp((_401.z - 0.977999985218048095703125) * 60.0, 0.0, 1.0)) * _3927;
                }
                else
                {
                    puddle = 0.0;
                }
                if (p.wet2.w > 0.0)
                {
                    bool _4436;
                    {
                        ivec2 _4510 = ivec2(floor(((_472.xy + p.wet1.zw) - p.shelter0.xy) * p.shelter0.z));
                        vec2 _7842 = p.shelter2.xy;
                        bool _4511;
                        if (p.wet2.x > 0.5)
                        {
                            _4511 = _4510.x >= 0;
                        }
                        else
                        {
                            _4511 = false;
                        }
                        if (_4511)
                        {
                            _4511 = _4510.y >= 0;
                        }
                        else
                        {
                            _4511 = false;
                        }
                        if (_4511)
                        {
                            _4511 = _4510.x < int(_7842.x);
                        }
                        else
                        {
                            _4511 = false;
                        }
                        if (_4511)
                        {
                            _4511 = _4510.y < int(_7842.y);
                        }
                        else
                        {
                            _4511 = false;
                        }
                        if (!_4511)
                        {
                            _4436 = false;
                        }
                        else
                        {
                            vec4 _4458 = texelFetch(_8093, ivec3(_4510, 0).xy, 0);
                            float _7846 = p.shelter0.w;
                            float _7847 = p.shelter1.x;
                            float _4561 = floor((_4458.z * 255.0) + 0.5) + (floor((_4458.y * 255.0) + 0.5) * 256.0);
                            float _4549;
                            if (_4561 < 0.5)
                            {
                                _4549 = -1000000015047466219876688855040.0;
                            }
                            else
                            {
                                _4549 = _7846 + ((_4561 - 1.0) * _7847);
                            }
                            float _4465 = _472.z + p.wet2.y;
                            float _7851 = p.shelter1.z;
                            bool _4574;
                            if (_4549 > (_4465 + p.shelter1.y))
                            {
                                _4574 = _4549 < (_4465 + _7851);
                            }
                            else
                            {
                                _4574 = false;
                            }
                            _4436 = _4574;
                        }
                    }
                    screenAllowed = !_4436;
                }
                else
                {
                    screenAllowed = false;
                }
                float roughness;
                float metallic;
                if (screenAllowed)
                {
                    vec2 _8004 = p.wet1.zw;
                    float _8005 = p.wet2.w;
                    vec2 _8006 = p.shelter2.zw;
                    float _4590;
                    {
                        if (_8005 <= 0.0)
                        {
                            _4590 = 0.0;
                        }
                        else
                        {
                            float _4600 = dot(_401, vec3(_8006, 1.0));
                            vec2 _4684 = vec2((0.800000011920928955078125 * _8004.x) - (0.60000002384185791015625 * _8004.y), (0.60000002384185791015625 * _8004.x) + (0.800000011920928955078125 * _8004.y)) * vec2(2.7027027606964111328125);
                            vec2 _4685 = floor(_4684);
                            float _4711 = _472.x;
                            float _4714 = _472.y;
                            vec2 _4692 = (vec2((0.800000011920928955078125 * _4711) - (0.60000002384185791015625 * _4714), (0.60000002384185791015625 * _4711) + (0.800000011920928955078125 * _4714)) * vec2(2.7027027606964111328125)) + (_4684 - _4685);
                            vec2 _4723 = floor(_4692);
                            vec2 _4724 = _4692 - _4723;
                            vec2 _4729 = (_4724 * _4724) * (vec2(3.0) - (_4724 * 2.0));
                            vec2 _4730 = _4723 + _4685;
                            uvec2 _4748 = uvec2(ivec2(_4730) + ivec2(1048576));
                            uint _4753 = (_4748.x * 73856093u) ^ (_4748.y * 19349663u);
                            uint _4756 = (_4753 ^ (_4753 >> uint(13))) * 1540483477u;
                            uvec2 _4767 = uvec2(ivec2(_4730 + vec2(1.0, 0.0)) + ivec2(1048576));
                            uint _4772 = (_4767.x * 73856093u) ^ (_4767.y * 19349663u);
                            uint _4775 = (_4772 ^ (_4772 >> uint(13))) * 1540483477u;
                            uvec2 _4786 = uvec2(ivec2(_4730 + vec2(0.0, 1.0)) + ivec2(1048576));
                            uint _4791 = (_4786.x * 73856093u) ^ (_4786.y * 19349663u);
                            uint _4794 = (_4791 ^ (_4791 >> uint(13))) * 1540483477u;
                            uvec2 _4805 = uvec2(ivec2(_4730 + vec2(1.0)) + ivec2(1048576));
                            uint _4810 = (_4805.x * 73856093u) ^ (_4805.y * 19349663u);
                            uint _4813 = (_4810 ^ (_4810 >> uint(13))) * 1540483477u;
                            float _4738 = _4729.x;
                            float _4742 = mix(mix(float((_4756 ^ (_4756 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_4775 ^ (_4775 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _4738), mix(float((_4794 ^ (_4794 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_4813 ^ (_4813 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _4738), _4729.y);
                            vec2 _4843 = _8004 * vec2(0.625);
                            vec2 _4844 = floor(_4843);
                            vec2 _4643 = ((vec2(_472.xy) * vec2(0.625)) + (_4843 - _4844)) + vec2((_4742 - 0.5) * 0.449999988079071044921875);
                            vec2 _4882 = floor(_4643);
                            vec2 _4883 = _4643 - _4882;
                            vec2 _4888 = (_4883 * _4883) * (vec2(3.0) - (_4883 * 2.0));
                            vec2 _4889 = _4882 + _4844;
                            uvec2 _4907 = uvec2(ivec2(_4889) + ivec2(1048576));
                            uint _4912 = (_4907.x * 73856093u) ^ (_4907.y * 19349663u);
                            uint _4915 = (_4912 ^ (_4912 >> uint(13))) * 1540483477u;
                            uvec2 _4926 = uvec2(ivec2(_4889 + vec2(1.0, 0.0)) + ivec2(1048576));
                            uint _4931 = (_4926.x * 73856093u) ^ (_4926.y * 19349663u);
                            uint _4934 = (_4931 ^ (_4931 >> uint(13))) * 1540483477u;
                            uvec2 _4945 = uvec2(ivec2(_4889 + vec2(0.0, 1.0)) + ivec2(1048576));
                            uint _4950 = (_4945.x * 73856093u) ^ (_4945.y * 19349663u);
                            uint _4953 = (_4950 ^ (_4950 >> uint(13))) * 1540483477u;
                            uvec2 _4964 = uvec2(ivec2(_4889 + vec2(1.0)) + ivec2(1048576));
                            uint _4969 = (_4964.x * 73856093u) ^ (_4964.y * 19349663u);
                            uint _4972 = (_4969 ^ (_4969 >> uint(13))) * 1540483477u;
                            float _4649 = mix(0.699999988079071044921875, 0.2800000011920928955078125, clamp(_8005, 0.0, 1.0));
                            _4590 = max((clamp(((((clamp(_4600, 0.0, 1.0) - (1.0 - _8005)) * 2.5) - (clamp((mix(mix(float((_4915 ^ (_4915 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_4934 ^ (_4934 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _4888.x), mix(float((_4953 ^ (_4953 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_4972 ^ (_4972 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _4888.x), _4888.y) * (1.0 - _4649)) + (_4742 * _4649), 0.0, 1.0) * 3.0)) * mix(2.0, 10.0, clamp(_8005, 0.0, 1.0))) + 0.5, 0.0, 1.0) * clamp(_4600 * 7.5, 0.0, 1.0)) * mix(0.449999988079071044921875, 1.0, clamp(_8005 * 1.2000000476837158203125, 0.0, 1.0)), clamp((_8005 - 1.0) * 1.66666662693023681640625, 0.0, 1.0) * clamp((_4600 - 0.449999988079071044921875) * 4.0, 0.0, 1.0));
                        }
                    }
                    roughness = mix(roughness_1, 0.88999998569488525390625, _4590);
                    metallic = mix(metallic_1, 0.0, _4590);
                    puddle *= (1.0 - _4590);
                }
                else
                {
                    roughness = roughness_1;
                    metallic = metallic_1;
                }
                float _1168 = puddle;
                bool water = _1168 > 0.00999999977648258209228515625;
                float ceiling;
                float fade;
                vec2 facetNoise;
                vec3 up;
                vec3 normalW;
                if (water)
                {
                    vec2 _8010 = p.wet1.zw;
                    float _8013 = p.wet1.y;
                    float _5112 = max(p.wet1.x, 0.0199999995529651641845703125);
                    float _5115 = p.wet0.w * 0.60000002384185791015625;
                    int _5152 = 0;
                    vec2 _5153 = vec2(0.0);
                    vec2 _5256;
                    vec2 _5261;
                    SPIRV_CROSS_UNROLL
                    for (;;)
                    {
                        bool _5163_ladder_break = false;
                        {
                            if (!(_5152 < 4))
                            {
                                _5163_ladder_break = true;
                            }
                            else
                            {
                                vec4 _5154 = vec4(0.0, 0.2199999988079071044921875, 0.439999997615814208984375, 0.660000026226043701171875);
                                float _5174 = clamp((p.wet0.z - _5154[_5152]) * 4.0, 0.0, 1.0);
                                if (!(_5174 <= 0.0))
                                {
                                    vec4 _5155 = vec4(0.519999980926513671875, 0.7400000095367431640625, 0.9700000286102294921875, 1.2799999713897705078125);
                                    float _5181 = _5112 * _5155[_5152];
                                    vec2 _5218 = _8010 / vec2(_5181);
                                    vec2 _5219 = floor(_5218);
                                    vec4 _5156 = vec4(0.959999978542327880859375, 0.810000002384185791015625, 0.88999998569488525390625, 0.7200000286102294921875);
                                    vec4 _5157 = vec4(0.0, 0.310000002384185791015625, 0.579999983310699462890625, 0.829999983310699462890625);
                                    float _5191 = fract((_5115 * _5156[_5152]) + _5157[_5152]);
                                    vec2 _5196 = ((vec2(_472.xy) / vec2(_5181)) + (_5218 - _5219)) + _1299_comp[_5152];
                                    {
                                        if (_5174 <= 0.0)
                                        {
                                            _5256 = vec2(0.0);
                                        }
                                        else
                                        {
                                            float _5269 = mix(0.20000000298023223876953125, 1.0, clamp(_5174, 0.0, 1.0));
                                            vec2 _5272 = floor(_5196 - vec2(0.5));
                                            int _5257 = 0;
                                            vec2 _5258 = vec2(0.0);
                                            for (;;)
                                            {
                                                if (!(_5257 < 2))
                                                {
                                                    break;
                                                }
                                                int _5259 = 0;
                                                vec2 _5260 = _5258;
                                                for (;;)
                                                {
                                                    bool _5284_ladder_break = false;
                                                    {
                                                        if (!(_5259 < 2))
                                                        {
                                                            _5284_ladder_break = true;
                                                        }
                                                        else
                                                        {
                                                            vec2 _5295 = _5272 + vec2(float(_5259), float(_5257));
                                                            vec2 _5298 = _5196 - (_5295 + vec2(0.5));
                                                            if (!(dot(_5298, _5298) > 0.608399927616119384765625))
                                                            {
                                                                uvec2 _5358 = uvec2(ivec2(_5295 + _5219) + ivec2(1048576));
                                                                uint _5363 = (_5358.x * 73856093u) ^ (_5358.y * 19349663u);
                                                                uint _5366 = (_5363 ^ (_5363 >> uint(13))) * 1540483477u;
                                                                uint _5368 = _5366 ^ (_5366 >> uint(15));
                                                                uint _5369 = _5368 * 668265261u;
                                                                uint _5371 = _5369 ^ (_5369 >> uint(15));
                                                                uint _5372 = _5371 * 2246822507u;
                                                                vec3 _5382 = vec3(float(_5368 & 16777215u), float(_5371 & 16777215u), float((_5372 ^ (_5372 >> uint(13))) & 16777215u)) * 5.9604651880817982601001858711243e-08;
                                                                float _5307 = fract(_5191 + _5382.x);
                                                                vec2 _5312 = _5298 - ((_5382.yz - vec2(0.5)) * 0.5);
                                                                float _5313 = length(_5312);
                                                                if (_5313 > 9.9999997473787516355514526367188e-06)
                                                                {
                                                                    _5261 = _5312 / vec2(_5313);
                                                                }
                                                                else
                                                                {
                                                                    _5261 = vec2(0.0);
                                                                }
                                                                _5260 -= (_5261 * ((sin(3.1415927410125732421875 * clamp((_5307 - clamp(_5313 * 2.17391300201416015625, 0.0, 1.0)) * 24.0, 0.0, 4.0)) * clamp(_5269 - _5307, 0.0, 1.0)) * 0.449999988079071044921875));
                                                            }
                                                        }
                                                    }
                                                    if (_5284_ladder_break)
                                                    {
                                                        break;
                                                    }
                                                    _5259++;
                                                    continue;
                                                }
                                                _5257++;
                                                _5258 = _5260;
                                                continue;
                                            }
                                            _5256 = _5258;
                                        }
                                    }
                                    _5153 += _5256;
                                }
                            }
                        }
                        if (_5163_ladder_break)
                        {
                            break;
                        }
                        _5152++;
                        continue;
                    }
                    vec2 _5410 = _8010 * vec2(0.5555555820465087890625);
                    vec2 _5411 = floor(_5410);
                    vec2 _5390 = ((vec2(_472.xy) * vec2(0.5555555820465087890625)) + (_5410 - _5411)) + vec2(p.wet0.w * 0.07999999821186065673828125, p.wet0.w * 0.0500000007450580596923828125);
                    vec2 _5449 = floor(_5390);
                    vec2 _5450 = _5390 - _5449;
                    vec2 _5455 = (_5450 * _5450) * (vec2(3.0) - (_5450 * 2.0));
                    vec2 _5456 = _5449 + _5411;
                    uvec2 _5474 = uvec2(ivec2(_5456) + ivec2(1048576));
                    uint _5479 = (_5474.x * 73856093u) ^ (_5474.y * 19349663u);
                    uint _5482 = (_5479 ^ (_5479 >> uint(13))) * 1540483477u;
                    uvec2 _5493 = uvec2(ivec2(_5456 + vec2(1.0, 0.0)) + ivec2(1048576));
                    uint _5498 = (_5493.x * 73856093u) ^ (_5493.y * 19349663u);
                    uint _5501 = (_5498 ^ (_5498 >> uint(13))) * 1540483477u;
                    uvec2 _5512 = uvec2(ivec2(_5456 + vec2(0.0, 1.0)) + ivec2(1048576));
                    uint _5517 = (_5512.x * 73856093u) ^ (_5512.y * 19349663u);
                    uint _5520 = (_5517 ^ (_5517 >> uint(13))) * 1540483477u;
                    uvec2 _5531 = uvec2(ivec2(_5456 + vec2(1.0)) + ivec2(1048576));
                    uint _5536 = (_5531.x * 73856093u) ^ (_5531.y * 19349663u);
                    uint _5539 = (_5536 ^ (_5536 >> uint(13))) * 1540483477u;
                    float _5464 = _5455.x;
                    float _5468 = mix(mix(float((_5482 ^ (_5482 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_5501 ^ (_5501 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _5464), mix(float((_5520 ^ (_5520 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_5539 ^ (_5539 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _5464), _5455.y);
                    vec2 _5393 = _5390 + vec2(0.1500000059604644775390625, 0.0);
                    vec2 _5547 = floor(_5393);
                    vec2 _5548 = _5393 - _5547;
                    vec2 _5553 = (_5548 * _5548) * (vec2(3.0) - (_5548 * 2.0));
                    vec2 _5554 = _5547 + _5411;
                    uvec2 _5572 = uvec2(ivec2(_5554) + ivec2(1048576));
                    uint _5577 = (_5572.x * 73856093u) ^ (_5572.y * 19349663u);
                    uint _5580 = (_5577 ^ (_5577 >> uint(13))) * 1540483477u;
                    uvec2 _5591 = uvec2(ivec2(_5554 + vec2(1.0, 0.0)) + ivec2(1048576));
                    uint _5596 = (_5591.x * 73856093u) ^ (_5591.y * 19349663u);
                    uint _5599 = (_5596 ^ (_5596 >> uint(13))) * 1540483477u;
                    uvec2 _5610 = uvec2(ivec2(_5554 + vec2(0.0, 1.0)) + ivec2(1048576));
                    uint _5615 = (_5610.x * 73856093u) ^ (_5610.y * 19349663u);
                    uint _5618 = (_5615 ^ (_5615 >> uint(13))) * 1540483477u;
                    uvec2 _5629 = uvec2(ivec2(_5554 + vec2(1.0)) + ivec2(1048576));
                    uint _5634 = (_5629.x * 73856093u) ^ (_5629.y * 19349663u);
                    uint _5637 = (_5634 ^ (_5634 >> uint(13))) * 1540483477u;
                    float _5562 = _5553.x;
                    vec2 _5396 = _5390 + vec2(0.0, 0.1500000059604644775390625);
                    vec2 _5645 = floor(_5396);
                    vec2 _5646 = _5396 - _5645;
                    vec2 _5651 = (_5646 * _5646) * (vec2(3.0) - (_5646 * 2.0));
                    vec2 _5652 = _5645 + _5411;
                    uvec2 _5670 = uvec2(ivec2(_5652) + ivec2(1048576));
                    uint _5675 = (_5670.x * 73856093u) ^ (_5670.y * 19349663u);
                    uint _5678 = (_5675 ^ (_5675 >> uint(13))) * 1540483477u;
                    uvec2 _5689 = uvec2(ivec2(_5652 + vec2(1.0, 0.0)) + ivec2(1048576));
                    uint _5694 = (_5689.x * 73856093u) ^ (_5689.y * 19349663u);
                    uint _5697 = (_5694 ^ (_5694 >> uint(13))) * 1540483477u;
                    uvec2 _5708 = uvec2(ivec2(_5652 + vec2(0.0, 1.0)) + ivec2(1048576));
                    uint _5713 = (_5708.x * 73856093u) ^ (_5708.y * 19349663u);
                    uint _5716 = (_5713 ^ (_5713 >> uint(13))) * 1540483477u;
                    uvec2 _5727 = uvec2(ivec2(_5652 + vec2(1.0)) + ivec2(1048576));
                    uint _5732 = (_5727.x * 73856093u) ^ (_5727.y * 19349663u);
                    uint _5735 = (_5732 ^ (_5732 >> uint(13))) * 1540483477u;
                    float _5660 = _5651.x;
                    vec2 _5123 = (vec2(mix(mix(float((_5580 ^ (_5580 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_5599 ^ (_5599 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _5562), mix(float((_5618 ^ (_5618 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_5637 ^ (_5637 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _5562), _5553.y) - _5468, mix(mix(float((_5678 ^ (_5678 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_5697 ^ (_5697 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _5660), mix(float((_5716 ^ (_5716 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, float((_5735 ^ (_5735 >> uint(15))) & 16777215u) * 5.9604651880817982601001858711243e-08, _5660), _5651.y) - _5468) * _8013) * 1.60000002384185791015625;
                    float _5127 = clamp(((abs((2.0 * p.resolution.z) * _3902.z) / max(p.unproject.x, 9.9999997473787516355514526367188e-05)) / max(_462, 0.07999999821186065673828125)) / (_5112 * 0.5), 0.0, 1.0);
                    vec3 _1563 = normalize(mix(_401, normalize(vec3((_5153 + _5123) * (1.0 - _5127), 1.0)), vec3(puddle)));
                    float _5745 = 1.0 - clamp(dot(_1563, _460), 0.0, 1.0);
                    float _5746 = _5745 * _5745;
                    up = vec3((((0.0199999995529651641845703125 + (((0.980000019073486328125 * _5746) * _5746) * _5745)) * puddle) * clamp(1.0 - (_5127 * 2.0), 0.0, 1.0)) * (1.0 - (0.75 * clamp(_3927 * 5.0, 0.0, 1.0))));
                    normalW = _1563;
                    screenAllowed = true;
                    if (max(up.x, max(up.y, up.z)) <= 0.0030000000260770320892333984375)
                    {
                        imageStore(uReflection, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
                    }
                    else
                    {
                        vec3 _1960 = reflect(normalize(_3902), normalize(normalW * transpose(mat3(spvWorkaroundRowMajor(p.viewToWorld)[0].xyz, spvWorkaroundRowMajor(p.viewToWorld)[1].xyz, spvWorkaroundRowMajor(p.viewToWorld)[2].xyz))));
                        bool have;
                        if (_377)
                        {
                            have = _1960.z > 0.0;
                        }
                        else
                        {
                            have = false;
                        }
                        if (!have)
                        {
                            screenAllowed = false;
                        }
                        int _1977 = max(int(p.ssr.x + 0.5), 1);
                        vec2 _5768 = _278 + (vec2(12.0780429840087890625, 9.1174449920654296875) * p.misc.y);
                        have = false;
                        ceiling = -1.0;
                        vec3 previous = _3902;
                        int i = 0;
                        fade = 0.20000000298023223876953125 * (0.5 + fract(52.98291778564453125 * fract((0.067110560834407806396484375 * _5768.x) + (0.005837149918079376220703125 * _5768.y))));
                        bool crossed;
                        float hitEdge;
                        vec3 a;
                        vec3 b;
                        bool met;
                        bool _42;
                        float _5943;
                        for (;;)
                        {
                            vec3 pv;
                            float t;
                            bool _128_ladder_break = false;
                            {
                                if (screenAllowed)
                                {
                                    crossed = i < _1977;
                                }
                                else
                                {
                                    crossed = false;
                                }
                                if (!crossed)
                                {
                                    hitEdge = 0.0;
                                    facetNoise = vec2(0.0);
                                    _128_ladder_break = true;
                                }
                                else
                                {
                                    pv = _3902 + (_1960 * fade);
                                    if (pv.z <= p.unproject.z)
                                    {
                                        met = true;
                                    }
                                    else
                                    {
                                        met = fade > p.misc.z;
                                    }
                                    if (met)
                                    {
                                        hitEdge = 0.0;
                                        facetNoise = vec2(0.0);
                                        _128_ladder_break = true;
                                    }
                                    else
                                    {
                                        t = fade + max(0.20000000298023223876953125, fade * 0.07999999821186065673828125);
                                        vec2 _5798 = (vec2((pv.x * p.unproject.x) / pv.z, ((-pv.y) * p.unproject.y) / pv.z) * 0.5) + vec2(0.5);
                                        if (any(lessThan(_5798, vec2(0.0))))
                                        {
                                            _42 = true;
                                        }
                                        else
                                        {
                                            _42 = any(greaterThan(_5798, vec2(1.0)));
                                        }
                                        if (_42)
                                        {
                                            hitEdge = 0.0;
                                            facetNoise = vec2(0.0);
                                            _128_ladder_break = true;
                                        }
                                        else
                                        {
                                            uvec2 _5804 = uvec2(textureSize(_8098, 0));
                                            uint _5805 = _5804.x;
                                            uint _5806 = _5804.y;
                                            vec4 _5825 = texelFetch(_8098, ivec3(clamp(ivec2(_5798 * vec2(float(_5805), float(_5806))), ivec2(0), ivec2(int(_5805) - 1, int(_5806) - 1)), 0).xy, 0);
                                            float _5826 = _5825.x;
                                            if (_5826 <= 0.0)
                                            {
                                                ceiling = -1.0;
                                            }
                                            else
                                            {
                                                float diff = pv.z - (((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _5826)) * (p.unproject.w - p.unproject.z))));
                                                if (diff > 0.0)
                                                {
                                                    float _2143 = max(p.ssr.w, pv.z * 0.0500000007450580596923828125);
                                                    if (have)
                                                    {
                                                        crossed = ceiling < 0.0;
                                                    }
                                                    else
                                                    {
                                                        crossed = false;
                                                    }
                                                    if (crossed)
                                                    {
                                                        screenAllowed = true;
                                                    }
                                                    else
                                                    {
                                                        screenAllowed = diff < _2143;
                                                    }
                                                    if (screenAllowed)
                                                    {
                                                        a = previous;
                                                        b = pv;
                                                        int k = 0;
                                                        for (;;)
                                                        {
                                                            if (!(k < 5))
                                                            {
                                                                break;
                                                            }
                                                            vec3 _2169 = b;
                                                            vec3 mid = (a + _2169) * 0.5;
                                                            float _5858 = mid.z;
                                                            uvec2 _5875 = uvec2(textureSize(_8098, 0));
                                                            uint _5876 = _5875.x;
                                                            uint _5877 = _5875.y;
                                                            vec4 _5896 = texelFetch(_8098, ivec3(clamp(ivec2(((vec2((mid.x * p.unproject.x) / _5858, ((-mid.y) * p.unproject.y) / _5858) * 0.5) + vec2(0.5)) * vec2(float(_5876), float(_5877))), ivec2(0), ivec2(int(_5876) - 1, int(_5877) - 1)), 0).xy, 0);
                                                            float _5897 = _5896.x;
                                                            if (_5897 > 0.0)
                                                            {
                                                                screenAllowed = (mid.z - (((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _5897)) * (p.unproject.w - p.unproject.z))))) > 0.0;
                                                            }
                                                            else
                                                            {
                                                                screenAllowed = false;
                                                            }
                                                            if (screenAllowed)
                                                            {
                                                                b = mid;
                                                            }
                                                            else
                                                            {
                                                                a = mid;
                                                            }
                                                            k++;
                                                            continue;
                                                        }
                                                        vec2 _5940 = (vec2((b.x * p.unproject.x) / b.z, ((-b.y) * p.unproject.y) / b.z) * 0.5) + vec2(0.5);
                                                        uvec2 _5947 = uvec2(textureSize(_8098, 0));
                                                        uint _5948 = _5947.x;
                                                        uint _5949 = _5947.y;
                                                        vec4 _5968 = texelFetch(_8098, ivec3(clamp(ivec2(_5940 * vec2(float(_5948), float(_5949))), ivec2(0), ivec2(int(_5948) - 1, int(_5949) - 1)), 0).xy, 0);
                                                        float _5969 = _5968.x;
                                                        if (_5969 > 0.0)
                                                        {
                                                            _5943 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _5969)) * (p.unproject.w - p.unproject.z)));
                                                        }
                                                        else
                                                        {
                                                            _5943 = 0.0;
                                                        }
                                                        if (_5943 > 0.0)
                                                        {
                                                            met = (b.z - _5943) < _2143;
                                                        }
                                                        else
                                                        {
                                                            met = false;
                                                        }
                                                        vec2 _2261 = clamp((abs((_5940 * 2.0) - vec2(1.0)) * 5.0) - vec2(4.0), vec2(0.0), vec2(1.0));
                                                        if (met)
                                                        {
                                                            puddle = clamp(1.0 - dot(_2261, _2261), 0.0, 1.0);
                                                        }
                                                        else
                                                        {
                                                            puddle = 0.0;
                                                        }
                                                        hitEdge = puddle;
                                                        facetNoise = _5940;
                                                    }
                                                    else
                                                    {
                                                        hitEdge = 0.0;
                                                        facetNoise = vec2(0.0);
                                                    }
                                                    _128_ladder_break = true;
                                                }
                                                else
                                                {
                                                    ceiling = diff;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            if (_128_ladder_break)
                            {
                                break;
                            }
                            have = true;
                            previous = pv;
                            i++;
                            fade = t;
                            continue;
                        }
                        float screenWeight;
                        if (hitEdge > 0.0)
                        {
                            vec4 sampled_1 = textureLod(_8100, facetNoise, 0.0);
                            if (water)
                            {
                                puddle = 1.0;
                            }
                            else
                            {
                                puddle = p.ssr.y;
                            }
                            if (water)
                            {
                                vec3 _2321 = normalize(reflect(_459, normalW));
                                float _6014 = acos(clamp(sqrt(max(0.0, (p.misc.w * p.misc.w) - 40449600.0)) / p.misc.w, -1.0, 1.0));
                                float _6015 = 3.1415927410125732421875 - _6014;
                                float _6018 = acos(clamp(_2321.z, -1.0, 1.0));
                                float _6004;
                                if (_6018 < _6015)
                                {
                                    _6004 = (1.0 - sqrt(max(0.0, 1.0 - (_6018 / _6015)))) * 0.5;
                                }
                                else
                                {
                                    _6004 = (sqrt(max(0.0, (_6018 - _6015) / max(_6014, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                }
                                float _6038 = atan(_2321.y, _2321.x);
                                float _6005;
                                if (_6038 < 0.0)
                                {
                                    _6005 = _6038 + 6.283185482025146484375;
                                }
                                else
                                {
                                    _6005 = _6038;
                                }
                                uvec2 _6053 = uvec2(textureSize(_8103, 0));
                                vec2 _6060 = vec2(float(_6053.x), float(_6053.y));
                                a = textureLod(_8105, (vec2(_6005 * 0.15915493667125701904296875, _6004) * ((_6060 - vec2(1.0)) / _6060)) + (vec2(0.5) / _6060), 0.0).xyz * clamp(_2321.z * 20.0, 0.0, 1.0);
                            }
                            else
                            {
                                a = vec3(0.0);
                            }
                            float screenWeight_1 = hitEdge * step(0.5, sampled_1.w);
                            screenWeight = screenWeight_1;
                            a = (((max(sampled_1.xyz, vec3(0.0)) * puddle) - a) * up) * screenWeight_1;
                        }
                        else
                        {
                            screenWeight = 0.0;
                            a = vec3(0.0);
                        }
                        if (marches)
                        {
                            screenAllowed = screenWeight < 0.999000012874603271484375;
                        }
                        else
                        {
                            screenAllowed = false;
                        }
                        if (screenAllowed)
                        {
                            vec3 _2468 = normalW;
                            vec3 _2470 = normalize(reflect(_459, _2468));
                            vec3 originRelative = _472 + (_2468 * (0.0199999995529651641845703125 + (0.0005000000237487256526947021484375 * _3902.z)));
                            vec2 _2483 = _472.xy + p.wet1.zw;
                            float _2487 = _472.z + p.wet2.y;
                            vec2 _8022 = p.shelter0.xy;
                            float _8023 = p.shelter0.z;
                            float _8024 = p.shelter0.w;
                            float _8025 = p.shelter1.x;
                            float _8026 = p.shelter1.y;
                            vec2 _8027 = p.shelter2.xy;
                            float _8028 = p.wet2.x;
                            bool _6114;
                            {
                                ivec2 _6167 = ivec2(floor((_2483 - _8022) * _8023));
                                bool _6168;
                                if (_8028 > 0.5)
                                {
                                    _6168 = _6167.x >= 0;
                                }
                                else
                                {
                                    _6168 = false;
                                }
                                if (_6168)
                                {
                                    _6168 = _6167.y >= 0;
                                }
                                else
                                {
                                    _6168 = false;
                                }
                                if (_6168)
                                {
                                    _6168 = _6167.x < int(_8027.x);
                                }
                                else
                                {
                                    _6168 = false;
                                }
                                if (_6168)
                                {
                                    _6168 = _6167.y < int(_8027.y);
                                }
                                else
                                {
                                    _6168 = false;
                                }
                                if (!_6168)
                                {
                                    _6114 = false;
                                }
                                else
                                {
                                    vec4 _6126 = texelFetch(_8093, ivec3(_6167, 0).xy, 0);
                                    float _6218 = floor((_6126.z * 255.0) + 0.5) + (floor((_6126.y * 255.0) + 0.5) * 256.0);
                                    float _6206;
                                    if (_6218 < 0.5)
                                    {
                                        _6206 = -1000000015047466219876688855040.0;
                                    }
                                    else
                                    {
                                        _6206 = _8024 + ((_6218 - 1.0) * _8025);
                                    }
                                    float _6131 = _2487 + _8026;
                                    if (_6206 <= _6131)
                                    {
                                        _6114 = false;
                                    }
                                    else
                                    {
                                        float _6135 = _2470.z;
                                        if (_6135 <= 0.0500000007450580596923828125)
                                        {
                                            _6114 = false;
                                        }
                                        else
                                        {
                                            ivec2 _6240 = ivec2(floor(((_2483 + (_2470.xy * ((_6206 - _2487) / _6135))) - _8022) * _8023));
                                            bool _6241;
                                            if (_8028 > 0.5)
                                            {
                                                _6241 = _6240.x >= 0;
                                            }
                                            else
                                            {
                                                _6241 = false;
                                            }
                                            if (_6241)
                                            {
                                                _6241 = _6240.y >= 0;
                                            }
                                            else
                                            {
                                                _6241 = false;
                                            }
                                            if (_6241)
                                            {
                                                _6241 = _6240.x < int(_8027.x);
                                            }
                                            else
                                            {
                                                _6241 = false;
                                            }
                                            if (_6241)
                                            {
                                                _6241 = _6240.y < int(_8027.y);
                                            }
                                            else
                                            {
                                                _6241 = false;
                                            }
                                            if (!_6241)
                                            {
                                                _6114 = false;
                                            }
                                            else
                                            {
                                                vec4 _6152 = texelFetch(_8093, ivec3(_6240, 0).xy, 0);
                                                float _6291 = floor((_6152.z * 255.0) + 0.5) + (floor((_6152.y * 255.0) + 0.5) * 256.0);
                                                float _6279;
                                                if (_6291 < 0.5)
                                                {
                                                    _6279 = -1000000015047466219876688855040.0;
                                                }
                                                else
                                                {
                                                    _6279 = _8024 + ((_6291 - 1.0) * _8025);
                                                }
                                                _6114 = _6279 > _6131;
                                            }
                                        }
                                    }
                                }
                            }
                            _6304 = false;
                            vec3 hitRelative;
                            float voxel;
                            bool _6305;
                            {
                                hitRelative = originRelative;
                                voxel = p.sdfOrigin.data[0].w;
                                if (int(p.field.x) <= 0)
                                {
                                    _6304 = true;
                                    _6305 = false;
                                }
                                else
                                {
                                    vec3 _6336 = originRelative + ((normalW * p.sdfOrigin.data[0].w) * 1.5);
                                    bool _6306 = false;
                                    float _6307 = 0.0;
                                    float _6308 = 0.0;
                                    int _6310 = 0;
                                    float _6309 = 0.0;
                                    bool _6311;
                                    bool _6312;
                                    float _6314;
                                    float _6315;
                                    bool _6316;
                                    float _6416;
                                    bool _6418;
                                    bool _6531;
                                    float _6533;
                                    float _6574;
                                    bool _6576;
                                    bool _6689;
                                    float _6691;
                                    float _6732;
                                    bool _6734;
                                    for (;;)
                                    {
                                        if (_6310 < 96)
                                        {
                                            _6311 = _6309 < p.trace.y;
                                        }
                                        else
                                        {
                                            _6311 = false;
                                        }
                                        if (!_6311)
                                        {
                                            break;
                                        }
                                        vec3 _6353 = _6336 + (_2470 * _6309);
                                        _6415 = false;
                                        {
                                            _6312 = false;
                                            _6314 = p.sdfOrigin.data[0].w;
                                            int _6417 = 0;
                                            for (;;)
                                            {
                                                bool _6429_ladder_break = false;
                                                {
                                                    if (!(_6417 < int(p.field.x)))
                                                    {
                                                        _6429_ladder_break = true;
                                                    }
                                                    else
                                                    {
                                                        vec3 _6446 = (_6353 - p.sdfOrigin.data[_6417].xyz) / vec3(p.sdfOrigin.data[_6417].w);
                                                        if (any(lessThan(_6446, vec3(0.5))))
                                                        {
                                                            _6418 = true;
                                                        }
                                                        else
                                                        {
                                                            _6418 = any(greaterThan(_6446, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                                        }
                                                        if (!(_6418))
                                                        {
                                                            _6312 = true;
                                                            _6314 = p.sdfOrigin.data[_6417].w;
                                                            _6415 = true;
                                                            _6416 = ((textureLod(_8107, vec3(_6446.x / float(int(p.field.y)), _6446.y / float(int(p.field.y)), ((float(_6417) * float(int(p.field.y))) + _6446.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_6417];
                                                            _6429_ladder_break = true;
                                                        }
                                                    }
                                                }
                                                if (_6429_ladder_break)
                                                {
                                                    break;
                                                }
                                                _6417++;
                                                continue;
                                            }
                                            if (!(_6415))
                                            {
                                                _6415 = true;
                                                _6416 = 1000000.0;
                                            }
                                        }
                                        if (!_6312)
                                        {
                                            _6304 = true;
                                            _6305 = false;
                                            break;
                                        }
                                        if (_6306)
                                        {
                                            if (_6416 <= 0.0)
                                            {
                                                float _6367 = _6308 - _6416;
                                                if (_6367 > 9.9999997473787516355514526367188e-06)
                                                {
                                                    _6315 = _6307 + ((_6309 - _6307) * (_6308 / _6367));
                                                }
                                                else
                                                {
                                                    _6315 = _6309;
                                                }
                                                voxel = p.sdfOrigin.data[0].w;
                                                int _6529 = 0;
                                                float _6530 = clamp(_6315, _6307, _6309);
                                                for (;;)
                                                {
                                                    if (!(_6529 < 2))
                                                    {
                                                        break;
                                                    }
                                                    vec3 _6551 = _6336 + (_2470 * _6530);
                                                    _6573 = false;
                                                    {
                                                        _6531 = false;
                                                        _6533 = p.sdfOrigin.data[0].w;
                                                        int _6575 = 0;
                                                        for (;;)
                                                        {
                                                            bool _6587_ladder_break = false;
                                                            {
                                                                if (!(_6575 < int(p.field.x)))
                                                                {
                                                                    _6587_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _6604 = (_6551 - p.sdfOrigin.data[_6575].xyz) / vec3(p.sdfOrigin.data[_6575].w);
                                                                    if (any(lessThan(_6604, vec3(0.5))))
                                                                    {
                                                                        _6576 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _6576 = any(greaterThan(_6604, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                                                    }
                                                                    if (!(_6576))
                                                                    {
                                                                        _6531 = true;
                                                                        _6533 = p.sdfOrigin.data[_6575].w;
                                                                        _6573 = true;
                                                                        _6574 = ((textureLod(_8107, vec3(_6604.x / float(int(p.field.y)), _6604.y / float(int(p.field.y)), ((float(_6575) * float(int(p.field.y))) + _6604.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_6575];
                                                                        _6587_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_6587_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _6575++;
                                                            continue;
                                                        }
                                                        if (!(_6573))
                                                        {
                                                            _6573 = true;
                                                            _6574 = 1000000.0;
                                                        }
                                                    }
                                                    if (!_6531)
                                                    {
                                                        break;
                                                    }
                                                    voxel = _6533;
                                                    _6529++;
                                                    _6530 += max(_6574, 0.0);
                                                    continue;
                                                }
                                                hitRelative = _6336 + (_2470 * (_6530 + (voxel * 0.25)));
                                                _6304 = true;
                                                _6305 = true;
                                                break;
                                            }
                                            if (_6416 > _6308)
                                            {
                                                _6316 = _6308 < (_6314 * 0.0500000007450580596923828125);
                                            }
                                            else
                                            {
                                                _6316 = false;
                                            }
                                            if (_6316)
                                            {
                                                voxel = p.sdfOrigin.data[0].w;
                                                int _6687 = 0;
                                                float _6688 = _6307;
                                                for (;;)
                                                {
                                                    if (!(_6687 < 2))
                                                    {
                                                        break;
                                                    }
                                                    vec3 _6709 = _6336 + (_2470 * _6688);
                                                    _6731 = false;
                                                    {
                                                        _6689 = false;
                                                        _6691 = p.sdfOrigin.data[0].w;
                                                        int _6733 = 0;
                                                        for (;;)
                                                        {
                                                            bool _6745_ladder_break = false;
                                                            {
                                                                if (!(_6733 < int(p.field.x)))
                                                                {
                                                                    _6745_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _6762 = (_6709 - p.sdfOrigin.data[_6733].xyz) / vec3(p.sdfOrigin.data[_6733].w);
                                                                    if (any(lessThan(_6762, vec3(0.5))))
                                                                    {
                                                                        _6734 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _6734 = any(greaterThan(_6762, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                                                    }
                                                                    if (!(_6734))
                                                                    {
                                                                        _6689 = true;
                                                                        _6691 = p.sdfOrigin.data[_6733].w;
                                                                        _6731 = true;
                                                                        _6732 = ((textureLod(_8107, vec3(_6762.x / float(int(p.field.y)), _6762.y / float(int(p.field.y)), ((float(_6733) * float(int(p.field.y))) + _6762.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_6733];
                                                                        _6745_ladder_break = true;
                                                                    }
                                                                }
                                                            }
                                                            if (_6745_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _6733++;
                                                            continue;
                                                        }
                                                        if (!(_6731))
                                                        {
                                                            _6731 = true;
                                                            _6732 = 1000000.0;
                                                        }
                                                    }
                                                    if (!_6689)
                                                    {
                                                        break;
                                                    }
                                                    voxel = _6691;
                                                    _6687++;
                                                    _6688 += max(_6732, 0.0);
                                                    continue;
                                                }
                                                hitRelative = _6336 + (_2470 * (_6688 + (voxel * 0.25)));
                                                _6304 = true;
                                                _6305 = true;
                                                break;
                                            }
                                        }
                                        _6306 = true;
                                        _6307 = _6309;
                                        _6309 += max(_6416, _6314 * 0.25);
                                        _6308 = _6416;
                                        _6310++;
                                        continue;
                                    }
                                    if (!(_6304))
                                    {
                                        _6304 = true;
                                        _6305 = false;
                                    }
                                }
                            }
                            vec3 radiance = vec3(0.0);
                            if (!_6305)
                            {
                                float _7423 = acos(clamp(sqrt(max(0.0, (p.misc.w * p.misc.w) - 40449600.0)) / p.misc.w, -1.0, 1.0));
                                float _7424 = 3.1415927410125732421875 - _7423;
                                float _7427 = acos(clamp(_2470.z, -1.0, 1.0));
                                float _7413;
                                if (_7427 < _7424)
                                {
                                    _7413 = (1.0 - sqrt(max(0.0, 1.0 - (_7427 / _7424)))) * 0.5;
                                }
                                else
                                {
                                    _7413 = (sqrt(max(0.0, (_7427 - _7424) / max(_7423, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                }
                                float _7447 = atan(_2470.y, _2470.x);
                                float _7414;
                                if (_7447 < 0.0)
                                {
                                    _7414 = _7447 + 6.283185482025146484375;
                                }
                                else
                                {
                                    _7414 = _7447;
                                }
                                uvec2 _7462 = uvec2(textureSize(_8103, 0));
                                vec2 _7469 = vec2(float(_7462.x), float(_7462.y));
                                vec3 _7475 = textureLod(_8105, (vec2(_7414 * 0.15915493667125701904296875, _7413) * ((_7469 - vec2(1.0)) / _7469)) + (vec2(0.5) / _7469), 0.0).xyz;
                                if (_6114)
                                {
                                    normalW = vec3(dot(_7475, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) * 0.300000011920928955078125);
                                }
                                else
                                {
                                    normalW = _7475;
                                }
                                float _7493 = clamp(textureLod(_8095, uv, 0.0).w, 0.0, 1.0);
                                radiance = normalW * clamp((pow(_462 + _7493, roughness * roughness) - 1.0) + _7493, 0.0, 1.0);
                            }
                            else
                            {
                                bool _6846;
                                {
                                    radiance = vec3(0.0);
                                    vec3 _6861 = hitRelative * transpose(mat3(spvWorkaroundRowMajor(p.viewToWorld)[0].xyz, spvWorkaroundRowMajor(p.viewToWorld)[1].xyz, spvWorkaroundRowMajor(p.viewToWorld)[2].xyz));
                                    float _6862 = _6861.z;
                                    if (_6862 <= p.unproject.z)
                                    {
                                        _6846 = false;
                                    }
                                    else
                                    {
                                        float _6921 = _6861.z;
                                        vec2 _6932 = (vec2((_6861.x * p.unproject.x) / _6921, ((-_6861.y) * p.unproject.y) / _6921) * 0.5) + vec2(0.5);
                                        bool _6847;
                                        if (any(lessThan(_6932, vec2(0.0))))
                                        {
                                            _6847 = true;
                                        }
                                        else
                                        {
                                            _6847 = any(greaterThan(_6932, vec2(1.0)));
                                        }
                                        if (_6847)
                                        {
                                            _6846 = false;
                                        }
                                        else
                                        {
                                            vec4 _6888 = texelFetch(_8098, ivec3(ivec2(_6932 * p.resolution.xy), 0).xy, 0);
                                            float _6889 = _6888.x;
                                            if (_6889 <= 0.0)
                                            {
                                                _6846 = false;
                                            }
                                            else
                                            {
                                                if (_6889 >= 0.89999997615814208984375)
                                                {
                                                    _6846 = false;
                                                }
                                                else
                                                {
                                                    float _6956 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _6889)) * (p.unproject.w - p.unproject.z)));
                                                    if (abs(_6862 - _6956) > ((0.0199999995529651641845703125 * max(_6956, 1.0)) + voxel))
                                                    {
                                                        _6846 = false;
                                                    }
                                                    else
                                                    {
                                                        radiance = max(textureLod(_8100, _6932, 0.0).xyz, vec3(0.0));
                                                        _6846 = true;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                                if (!_6846)
                                {
                                    float _3165 = voxel * 2.0;
                                    float tolerance = 0.25 + _3165;
                                    vec3 _3172 = hitRelative + p.cacheOrigin.xyz;
                                    vec2 litFound;
                                    float agreement;
                                    float cardDepth;
                                    bool _6958;
                                    {
                                        cardDepth = 0.0;
                                        litFound = vec2(0.0);
                                        agreement = 1000000000.0;
                                        if (int(p.cacheGrid.w) <= 0)
                                        {
                                            _6958 = false;
                                        }
                                        else
                                        {
                                            ivec3 _7002 = ivec3(floor((_3172 - p.cacheGrid.xyz) / vec3(p.cacheOrigin.w)));
                                            int _7220 = int((((uint(_7002.x) * 2376512323u) ^ (uint(_7002.y) * 3625334849u)) ^ (uint(_7002.z) * 3407524639u)) & uint(int(p.cacheGrid.w) - 1));
                                            uvec2 _7007 = uvec2(textureSize(_8110, 0));
                                            vec2 _7014 = vec2(float(_7007.x), float(_7007.y));
                                            int _7017 = int(p.cacheGrid.w);
                                            bool _6961 = false;
                                            bool _6962 = false;
                                            int _6963 = 0;
                                            bool _6964;
                                            ivec2 _6965;
                                            bool _6969;
                                            bool _6978;
                                            bool _6979;
                                            bool _6980;
                                            bool _6981;
                                            bool _6982;
                                            ivec2 _7221;
                                            for (;;)
                                            {
                                                if (_6963 <= uCells._member0[_7017].y)
                                                {
                                                    _6964 = !_6961;
                                                }
                                                else
                                                {
                                                    _6964 = false;
                                                }
                                                if (!_6964)
                                                {
                                                    break;
                                                }
                                                bool _7036 = _6963 == 0;
                                                if (_7036)
                                                {
                                                    _6965 = uCells._member0[_7220];
                                                }
                                                else
                                                {
                                                    int _7225 = uCells._member0[_7017].x + ((_6963 - 1) * 6);
                                                    float _7241 = intBitsToFloat(uCellPages_1._member0[_7225 + 3]);
                                                    vec3 _7243 = _3172 - vec3(intBitsToFloat(uCellPages_1._member0[_7225]), intBitsToFloat(uCellPages_1._member0[_7225 + 1]), intBitsToFloat(uCellPages_1._member0[_7225 + 2]));
                                                    if (dot(_7243, _7243) > (_7241 * _7241))
                                                    {
                                                        _7221 = ivec2(0);
                                                    }
                                                    else
                                                    {
                                                        _7221 = ivec2(uCellPages_1._member0[_7225 + 4], uCellPages_1._member0[_7225 + 5]);
                                                    }
                                                    _6965 = _7221;
                                                }
                                                bool _6966 = _6961;
                                                bool _6967 = _6962;
                                                int _6968 = 0;
                                                for (;;)
                                                {
                                                    bool _7048_ladder_break = false;
                                                    {
                                                        if (_6968 < _6965.y)
                                                        {
                                                            _6969 = !_6966;
                                                        }
                                                        else
                                                        {
                                                            _6969 = false;
                                                        }
                                                        if (!_6969)
                                                        {
                                                            _7048_ladder_break = true;
                                                        }
                                                        else
                                                        {
                                                            int _7065 = _6965.x + _6968;
                                                            int _7068 = uCellPages_1._member0[_7065] * 10;
                                                            if (!((uPages_1._member0[_7068 + 5].w > 0.5) == _7036))
                                                            {
                                                                int _7077 = _7068 + 9;
                                                                vec3 _7081 = _3172 - uPages_1._member0[_7077].xyz;
                                                                if (!(dot(_7081, _7081) > (uPages_1._member0[_7077].w * uPages_1._member0[_7077].w)))
                                                                {
                                                                    int _7259 = uCellPages_1._member0[_7065] * 10;
                                                                    vec4 _6976 = uPages_1._member0[_7259];
                                                                    vec4 _6977 = uPages_1._member0[_7259 + 1];
                                                                    int _7265 = _7259 + 2;
                                                                    int _7268 = _7259 + 3;
                                                                    int _7271 = _7259 + 4;
                                                                    int _7277 = _7259 + 6;
                                                                    int _7280 = _7259 + 7;
                                                                    int _7283 = _7259 + 8;
                                                                    vec3 _7290 = _3172 - vec3(uPages_1._member0[_7277].w, uPages_1._member0[_7280].w, uPages_1._member0[_7283].w);
                                                                    vec3 _6975 = vec3(dot(uPages_1._member0[_7277].xyz, vec3(-0.0)), dot(uPages_1._member0[_7280].xyz, vec3(-0.0)), dot(uPages_1._member0[_7283].xyz, vec3(-0.0)));
                                                                    vec3 _7303 = vec3(dot(uPages_1._member0[_7277].xyz, _7290), dot(uPages_1._member0[_7280].xyz, _7290), dot(uPages_1._member0[_7283].xyz, _7290)) - uPages_1._member0[_7265].xyz;
                                                                    vec2 _7313 = vec2(dot(_7303, uPages_1._member0[_7268].xyz), dot(_7303, uPages_1._member0[_7271].xyz)) / max(vec2(uPages_1._member0[_7265].w, uPages_1._member0[_7268].w), vec2(9.9999999747524270787835121154785e-07));
                                                                    vec2 _6970 = _7313;
                                                                    float _6972 = -dot(_7303, uPages_1._member0[_7259 + 5].xyz);
                                                                    float _6973 = uPages_1._member0[_7271].w;
                                                                    vec3 _6974 = uPages_1._member0[_7259 + 5].xyz;
                                                                    if (abs(_7313.x) > 1.0)
                                                                    {
                                                                        _6978 = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        _6978 = abs(_6970.y) > 1.0;
                                                                    }
                                                                    if (!(_6978))
                                                                    {
                                                                        if (false)
                                                                        {
                                                                            _6979 = dot(_6974, _6975) < (-0.0500000007450580596923828125);
                                                                        }
                                                                        else
                                                                        {
                                                                            _6979 = false;
                                                                        }
                                                                        if (!(_6979))
                                                                        {
                                                                            if (_6972 < ((-0.25) - _3165))
                                                                            {
                                                                                _6980 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _6980 = _6972 > (_6973 + tolerance);
                                                                            }
                                                                            if (!(_6980))
                                                                            {
                                                                                vec2 _7132 = (_6970 * 0.5) + vec2(0.5);
                                                                                vec2 _7139 = (_6977.xy + (_7132 * _6977.zw)) / _7014;
                                                                                if (!(textureLod(_8112, _7139, 0.0).w < 0.5))
                                                                                {
                                                                                    float _7159 = abs((textureLod(_8114, _7139, 0.0).x * _6973) - _6972);
                                                                                    if (_7159 < agreement)
                                                                                    {
                                                                                        agreement = _7159;
                                                                                        cardDepth = _6973;
                                                                                        litFound = (_6976.xy + (_7132 * _6976.zw)) / vec3(p.cacheAtlas.xy, 0.0).xy;
                                                                                        _6981 = _7159 < 0.0199999995529651641845703125;
                                                                                        _6982 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _6981 = _6966;
                                                                                        _6982 = _6967;
                                                                                    }
                                                                                    _6966 = _6981;
                                                                                    _6967 = _6982;
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                    if (_7048_ladder_break)
                                                    {
                                                        break;
                                                    }
                                                    _6968++;
                                                    continue;
                                                }
                                                _6961 = _6966;
                                                _6962 = _6967;
                                                _6963++;
                                                continue;
                                            }
                                            _6958 = _6962;
                                        }
                                    }
                                    if (_6958)
                                    {
                                        screenAllowed = agreement <= (tolerance + (cardDepth * 0.5));
                                    }
                                    else
                                    {
                                        screenAllowed = false;
                                    }
                                    if (screenAllowed)
                                    {
                                        radiance = max(textureLod(_8116, litFound, 0.0).xyz, vec3(0.0)) * p.trace.w;
                                        crossed = true;
                                    }
                                    else
                                    {
                                        crossed = _6846;
                                    }
                                }
                                else
                                {
                                    crossed = _6846;
                                }
                                if (!crossed)
                                {
                                    float _7332 = acos(clamp(sqrt(max(0.0, (p.misc.w * p.misc.w) - 40449600.0)) / p.misc.w, -1.0, 1.0));
                                    float _7333 = 3.1415927410125732421875 - _7332;
                                    float _7336 = acos(clamp(_2470.z, -1.0, 1.0));
                                    float _7322;
                                    if (_7336 < _7333)
                                    {
                                        _7322 = (1.0 - sqrt(max(0.0, 1.0 - (_7336 / _7333)))) * 0.5;
                                    }
                                    else
                                    {
                                        _7322 = (sqrt(max(0.0, (_7336 - _7333) / max(_7332, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                    }
                                    float _7356 = atan(_2470.y, _2470.x);
                                    float _7323;
                                    if (_7356 < 0.0)
                                    {
                                        _7323 = _7356 + 6.283185482025146484375;
                                    }
                                    else
                                    {
                                        _7323 = _7356;
                                    }
                                    uvec2 _7371 = uvec2(textureSize(_8103, 0));
                                    vec2 _7378 = vec2(float(_7371.x), float(_7371.y));
                                    vec3 _7384 = textureLod(_8105, (vec2(_7323 * 0.15915493667125701904296875, _7322) * ((_7378 - vec2(1.0)) / _7378)) + (vec2(0.5) / _7378), 0.0).xyz;
                                    if (_6114)
                                    {
                                        normalW = vec3(dot(_7384, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) * 0.300000011920928955078125);
                                    }
                                    else
                                    {
                                        normalW = _7384;
                                    }
                                    float _7402 = clamp(textureLod(_8095, uv, 0.0).w, 0.0, 1.0);
                                    radiance = normalW * clamp((pow(_462 + _7402, roughness * roughness) - 1.0) + _7402, 0.0, 1.0);
                                }
                            }
                            float _3748 = max(radiance.x, max(radiance.y, radiance.z));
                            if (_3748 > p.trace.z)
                            {
                                radiance *= (p.trace.z / _3748);
                            }
                            if (water)
                            {
                                float _7514 = acos(clamp(sqrt(max(0.0, (p.misc.w * p.misc.w) - 40449600.0)) / p.misc.w, -1.0, 1.0));
                                float _7515 = 3.1415927410125732421875 - _7514;
                                float _7518 = acos(clamp(_2470.z, -1.0, 1.0));
                                float _7504;
                                if (_7518 < _7515)
                                {
                                    _7504 = (1.0 - sqrt(max(0.0, 1.0 - (_7518 / _7515)))) * 0.5;
                                }
                                else
                                {
                                    _7504 = (sqrt(max(0.0, (_7518 - _7515) / max(_7514, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                }
                                float _7538 = atan(_2470.y, _2470.x);
                                float _7505;
                                if (_7538 < 0.0)
                                {
                                    _7505 = _7538 + 6.283185482025146484375;
                                }
                                else
                                {
                                    _7505 = _7538;
                                }
                                uvec2 _7553 = uvec2(textureSize(_8103, 0));
                                vec2 _7560 = vec2(float(_7553.x), float(_7553.y));
                                b = textureLod(_8105, (vec2(_7505 * 0.15915493667125701904296875, _7504) * ((_7560 - vec2(1.0)) / _7560)) + (vec2(0.5) / _7560), 0.0).xyz * clamp(_2470.z * 20.0, 0.0, 1.0);
                            }
                            else
                            {
                                b = vec3(0.0);
                            }
                            float _3776 = screenWeight;
                            screenWeight = 1.0;
                            a += (((radiance - b) * up) * (1.0 - _3776));
                        }
                        if (!raw)
                        {
                            screenAllowed = !water;
                        }
                        else
                        {
                            screenAllowed = false;
                        }
                        if (screenAllowed)
                        {
                            screenAllowed = roughness > 0.0500000007450580596923828125;
                        }
                        else
                        {
                            screenAllowed = false;
                        }
                        float spread;
                        if (screenAllowed)
                        {
                            spread = 2.0 + roughness;
                        }
                        else
                        {
                            if (traces)
                            {
                                marches = true;
                            }
                            if (marches)
                            {
                                puddle = 1.0;
                            }
                            else
                            {
                                puddle = screenWeight;
                            }
                            spread = puddle;
                        }
                        imageStore(uReflection, ivec2(gl_GlobalInvocationID.xy), vec4(a, spread));
                    }
                }
                else
                {
                    if (traces)
                    {
                        screenAllowed = true;
                    }
                    else
                    {
                        screenAllowed = marches;
                    }
                    if (screenAllowed)
                    {
                        ceiling = p.trace2.x;
                    }
                    else
                    {
                        ceiling = p.ssr.z;
                    }
                    if (roughness > ceiling)
                    {
                        imageStore(uReflection, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
                    }
                    else
                    {
                        vec3 _1655 = mix(vec3(0.07999999821186065673828125 * sampled.y), textureLod(_8095, uv, 0.0).xyz, vec3(metallic));
                        float _4987 = 1.0 - roughness;
                        float _4998 = 1.03999996185302734375 * (((min(_4987 * _4987, exp2((-9.27999973297119140625) * _462)) * _4987) + 0.0425000004470348358154296875) - (0.0274999998509883880615234375 * roughness));
                        vec2 _5003 = vec2((1.03999996185302734375 - (0.572000026702880859375 * roughness)) - _4998, ((0.02199999988079071044921875 * roughness) - 0.039999999105930328369140625) + _4998);
                        if (traces)
                        {
                            screenAllowed = true;
                        }
                        else
                        {
                            screenAllowed = marches;
                        }
                        if (screenAllowed)
                        {
                            fade = clamp((ceiling - roughness) / max(ceiling * 0.25, 0.001000000047497451305389404296875), 0.0, 1.0);
                        }
                        else
                        {
                            fade = clamp((ceiling - roughness) / max(ceiling, 0.001000000047497451305389404296875), 0.0, 1.0);
                        }
                        if (roughness > 0.0500000007450580596923828125)
                        {
                            float alpha = roughness * roughness;
                            if (raw)
                            {
                                uvec3 _5051 = (uvec3(gl_GlobalInvocationID.xy, uint(p.misc.y) ^ 408859118u) * uvec3(1664525u)) + uvec3(1013904223u);
                                _5051.x = _5051.x + (_5051.y * _5051.z);
                                _5051.y = _5051.y + (_5051.z * _5051.x);
                                _5051.z = _5051.z + (_5051.x * _5051.y);
                                uvec3 _5078 = _5051 ^ (_5051 >> uvec3(16u));
                                _5078.x = _5078.x + (_5078.y * _5078.z);
                                _5078.y = _5078.y + (_5078.z * _5078.x);
                                uvec3 _8081 = _5078;
                                _8081.z = _5078.z + (_5078.x * _5078.y);
                                facetNoise = (vec3(_5078 >> uvec3(8u)) * 5.9604644775390625e-08).xy;
                            }
                            else
                            {
                                vec2 _5007 = _278 + (vec2(12.0780429840087890625, 9.1174449920654296875) * p.misc.y);
                                vec2 _5022 = (_278 + vec2(31.0, 17.0)) + (vec2(12.0780429840087890625, 9.1174449920654296875) * p.misc.y);
                                facetNoise = vec2(fract(52.98291778564453125 * fract((0.067110560834407806396484375 * _5007.x) + (0.005837149918079376220703125 * _5007.y))), fract(52.98291778564453125 * fract((0.067110560834407806396484375 * _5022.x) + (0.005837149918079376220703125 * _5022.y))));
                            }
                            float _1885 = sqrt((1.0 - facetNoise.x) / max(1.0 + (((alpha * alpha) - 1.0) * facetNoise.x), 9.9999999747524270787835121154785e-07));
                            float _1889 = sqrt(max(1.0 - (_1885 * _1885), 0.0));
                            float phi = 6.283185482025146484375 * facetNoise.y;
                            if (abs(_401.z) < 0.999000012874603271484375)
                            {
                                up = vec3(0.0, 0.0, 1.0);
                            }
                            else
                            {
                                up = vec3(1.0, 0.0, 0.0);
                            }
                            vec3 _1905 = normalize(cross(up, _401));
                            vec3 _1916 = normalize(((_1905 * (_1889 * cos(phi))) + (cross(_401, _1905) * (_1889 * sin(phi)))) + (_401 * _1885));
                            if (dot(reflect(_459, _1916), _401) > 0.0199999995529651641845703125)
                            {
                                normalW = _1916;
                            }
                            else
                            {
                                normalW = _401;
                            }
                        }
                        else
                        {
                            normalW = _401;
                        }
                        up = ((_1655 * _5003.x) + (vec3(clamp(50.0 * _1655.y, 0.0, 1.0)) * _5003.y)) * fade;
                        screenAllowed = roughness <= p.ssr.z;
                        if (max(up.x, max(up.y, up.z)) <= 0.0030000000260770320892333984375)
                        {
                            imageStore(uReflection, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
                        }
                        else
                        {
                            vec3 _1960 = reflect(normalize(_3902), normalize(normalW * transpose(mat3(spvWorkaroundRowMajor(p.viewToWorld)[0].xyz, spvWorkaroundRowMajor(p.viewToWorld)[1].xyz, spvWorkaroundRowMajor(p.viewToWorld)[2].xyz))));
                            bool have;
                            if (_377)
                            {
                                have = _1960.z > 0.0;
                            }
                            else
                            {
                                have = false;
                            }
                            if (!have)
                            {
                                screenAllowed = false;
                            }
                            int _1977 = max(int(p.ssr.x + 0.5), 1);
                            vec2 _5768 = _278 + (vec2(12.0780429840087890625, 9.1174449920654296875) * p.misc.y);
                            have = false;
                            ceiling = -1.0;
                            vec3 previous = _3902;
                            int i = 0;
                            fade = 0.20000000298023223876953125 * (0.5 + fract(52.98291778564453125 * fract((0.067110560834407806396484375 * _5768.x) + (0.005837149918079376220703125 * _5768.y))));
                            bool crossed;
                            float hitEdge;
                            vec3 a;
                            vec3 b;
                            bool met;
                            bool _42;
                            float _5943;
                            for (;;)
                            {
                                vec3 pv;
                                float t;
                                bool _128_ladder_break = false;
                                {
                                    if (screenAllowed)
                                    {
                                        crossed = i < _1977;
                                    }
                                    else
                                    {
                                        crossed = false;
                                    }
                                    if (!crossed)
                                    {
                                        hitEdge = 0.0;
                                        facetNoise = vec2(0.0);
                                        _128_ladder_break = true;
                                    }
                                    else
                                    {
                                        pv = _3902 + (_1960 * fade);
                                        if (pv.z <= p.unproject.z)
                                        {
                                            met = true;
                                        }
                                        else
                                        {
                                            met = fade > p.misc.z;
                                        }
                                        if (met)
                                        {
                                            hitEdge = 0.0;
                                            facetNoise = vec2(0.0);
                                            _128_ladder_break = true;
                                        }
                                        else
                                        {
                                            t = fade + max(0.20000000298023223876953125, fade * 0.07999999821186065673828125);
                                            vec2 _5798 = (vec2((pv.x * p.unproject.x) / pv.z, ((-pv.y) * p.unproject.y) / pv.z) * 0.5) + vec2(0.5);
                                            if (any(lessThan(_5798, vec2(0.0))))
                                            {
                                                _42 = true;
                                            }
                                            else
                                            {
                                                _42 = any(greaterThan(_5798, vec2(1.0)));
                                            }
                                            if (_42)
                                            {
                                                hitEdge = 0.0;
                                                facetNoise = vec2(0.0);
                                                _128_ladder_break = true;
                                            }
                                            else
                                            {
                                                uvec2 _5804 = uvec2(textureSize(_8098, 0));
                                                uint _5805 = _5804.x;
                                                uint _5806 = _5804.y;
                                                vec4 _5825 = texelFetch(_8098, ivec3(clamp(ivec2(_5798 * vec2(float(_5805), float(_5806))), ivec2(0), ivec2(int(_5805) - 1, int(_5806) - 1)), 0).xy, 0);
                                                float _5826 = _5825.x;
                                                if (_5826 <= 0.0)
                                                {
                                                    ceiling = -1.0;
                                                }
                                                else
                                                {
                                                    float diff = pv.z - (((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _5826)) * (p.unproject.w - p.unproject.z))));
                                                    if (diff > 0.0)
                                                    {
                                                        float _2143 = max(p.ssr.w, pv.z * 0.0500000007450580596923828125);
                                                        if (have)
                                                        {
                                                            crossed = ceiling < 0.0;
                                                        }
                                                        else
                                                        {
                                                            crossed = false;
                                                        }
                                                        if (crossed)
                                                        {
                                                            screenAllowed = true;
                                                        }
                                                        else
                                                        {
                                                            screenAllowed = diff < _2143;
                                                        }
                                                        if (screenAllowed)
                                                        {
                                                            a = previous;
                                                            b = pv;
                                                            int k = 0;
                                                            for (;;)
                                                            {
                                                                if (!(k < 5))
                                                                {
                                                                    break;
                                                                }
                                                                vec3 _2169 = b;
                                                                vec3 mid = (a + _2169) * 0.5;
                                                                float _5858 = mid.z;
                                                                uvec2 _5875 = uvec2(textureSize(_8098, 0));
                                                                uint _5876 = _5875.x;
                                                                uint _5877 = _5875.y;
                                                                vec4 _5896 = texelFetch(_8098, ivec3(clamp(ivec2(((vec2((mid.x * p.unproject.x) / _5858, ((-mid.y) * p.unproject.y) / _5858) * 0.5) + vec2(0.5)) * vec2(float(_5876), float(_5877))), ivec2(0), ivec2(int(_5876) - 1, int(_5877) - 1)), 0).xy, 0);
                                                                float _5897 = _5896.x;
                                                                if (_5897 > 0.0)
                                                                {
                                                                    screenAllowed = (mid.z - (((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _5897)) * (p.unproject.w - p.unproject.z))))) > 0.0;
                                                                }
                                                                else
                                                                {
                                                                    screenAllowed = false;
                                                                }
                                                                if (screenAllowed)
                                                                {
                                                                    b = mid;
                                                                }
                                                                else
                                                                {
                                                                    a = mid;
                                                                }
                                                                k++;
                                                                continue;
                                                            }
                                                            vec2 _5940 = (vec2((b.x * p.unproject.x) / b.z, ((-b.y) * p.unproject.y) / b.z) * 0.5) + vec2(0.5);
                                                            uvec2 _5947 = uvec2(textureSize(_8098, 0));
                                                            uint _5948 = _5947.x;
                                                            uint _5949 = _5947.y;
                                                            vec4 _5968 = texelFetch(_8098, ivec3(clamp(ivec2(_5940 * vec2(float(_5948), float(_5949))), ivec2(0), ivec2(int(_5948) - 1, int(_5949) - 1)), 0).xy, 0);
                                                            float _5969 = _5968.x;
                                                            if (_5969 > 0.0)
                                                            {
                                                                _5943 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _5969)) * (p.unproject.w - p.unproject.z)));
                                                            }
                                                            else
                                                            {
                                                                _5943 = 0.0;
                                                            }
                                                            if (_5943 > 0.0)
                                                            {
                                                                met = (b.z - _5943) < _2143;
                                                            }
                                                            else
                                                            {
                                                                met = false;
                                                            }
                                                            vec2 _2261 = clamp((abs((_5940 * 2.0) - vec2(1.0)) * 5.0) - vec2(4.0), vec2(0.0), vec2(1.0));
                                                            if (met)
                                                            {
                                                                puddle = clamp(1.0 - dot(_2261, _2261), 0.0, 1.0);
                                                            }
                                                            else
                                                            {
                                                                puddle = 0.0;
                                                            }
                                                            hitEdge = puddle;
                                                            facetNoise = _5940;
                                                        }
                                                        else
                                                        {
                                                            hitEdge = 0.0;
                                                            facetNoise = vec2(0.0);
                                                        }
                                                        _128_ladder_break = true;
                                                    }
                                                    else
                                                    {
                                                        ceiling = diff;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                                if (_128_ladder_break)
                                {
                                    break;
                                }
                                have = true;
                                previous = pv;
                                i++;
                                fade = t;
                                continue;
                            }
                            float screenWeight;
                            if (hitEdge > 0.0)
                            {
                                vec4 sampled_1 = textureLod(_8100, facetNoise, 0.0);
                                if (water)
                                {
                                    puddle = 1.0;
                                }
                                else
                                {
                                    puddle = p.ssr.y;
                                }
                                if (water)
                                {
                                    vec3 _2321 = normalize(reflect(_459, normalW));
                                    float _6014 = acos(clamp(sqrt(max(0.0, (p.misc.w * p.misc.w) - 40449600.0)) / p.misc.w, -1.0, 1.0));
                                    float _6015 = 3.1415927410125732421875 - _6014;
                                    float _6018 = acos(clamp(_2321.z, -1.0, 1.0));
                                    float _6004;
                                    if (_6018 < _6015)
                                    {
                                        _6004 = (1.0 - sqrt(max(0.0, 1.0 - (_6018 / _6015)))) * 0.5;
                                    }
                                    else
                                    {
                                        _6004 = (sqrt(max(0.0, (_6018 - _6015) / max(_6014, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                    }
                                    float _6038 = atan(_2321.y, _2321.x);
                                    float _6005;
                                    if (_6038 < 0.0)
                                    {
                                        _6005 = _6038 + 6.283185482025146484375;
                                    }
                                    else
                                    {
                                        _6005 = _6038;
                                    }
                                    uvec2 _6053 = uvec2(textureSize(_8103, 0));
                                    vec2 _6060 = vec2(float(_6053.x), float(_6053.y));
                                    a = textureLod(_8105, (vec2(_6005 * 0.15915493667125701904296875, _6004) * ((_6060 - vec2(1.0)) / _6060)) + (vec2(0.5) / _6060), 0.0).xyz * clamp(_2321.z * 20.0, 0.0, 1.0);
                                }
                                else
                                {
                                    a = vec3(0.0);
                                }
                                float screenWeight_1 = hitEdge * step(0.5, sampled_1.w);
                                screenWeight = screenWeight_1;
                                a = (((max(sampled_1.xyz, vec3(0.0)) * puddle) - a) * up) * screenWeight_1;
                            }
                            else
                            {
                                screenWeight = 0.0;
                                a = vec3(0.0);
                            }
                            if (marches)
                            {
                                screenAllowed = screenWeight < 0.999000012874603271484375;
                            }
                            else
                            {
                                screenAllowed = false;
                            }
                            if (screenAllowed)
                            {
                                vec3 _2468 = normalW;
                                vec3 _2470 = normalize(reflect(_459, _2468));
                                vec3 originRelative = _472 + (_2468 * (0.0199999995529651641845703125 + (0.0005000000237487256526947021484375 * _3902.z)));
                                vec2 _2483 = _472.xy + p.wet1.zw;
                                float _2487 = _472.z + p.wet2.y;
                                vec2 _8022 = p.shelter0.xy;
                                float _8023 = p.shelter0.z;
                                float _8024 = p.shelter0.w;
                                float _8025 = p.shelter1.x;
                                float _8026 = p.shelter1.y;
                                vec2 _8027 = p.shelter2.xy;
                                float _8028 = p.wet2.x;
                                bool _6114;
                                {
                                    ivec2 _6167 = ivec2(floor((_2483 - _8022) * _8023));
                                    bool _6168;
                                    if (_8028 > 0.5)
                                    {
                                        _6168 = _6167.x >= 0;
                                    }
                                    else
                                    {
                                        _6168 = false;
                                    }
                                    if (_6168)
                                    {
                                        _6168 = _6167.y >= 0;
                                    }
                                    else
                                    {
                                        _6168 = false;
                                    }
                                    if (_6168)
                                    {
                                        _6168 = _6167.x < int(_8027.x);
                                    }
                                    else
                                    {
                                        _6168 = false;
                                    }
                                    if (_6168)
                                    {
                                        _6168 = _6167.y < int(_8027.y);
                                    }
                                    else
                                    {
                                        _6168 = false;
                                    }
                                    if (!_6168)
                                    {
                                        _6114 = false;
                                    }
                                    else
                                    {
                                        vec4 _6126 = texelFetch(_8093, ivec3(_6167, 0).xy, 0);
                                        float _6218 = floor((_6126.z * 255.0) + 0.5) + (floor((_6126.y * 255.0) + 0.5) * 256.0);
                                        float _6206;
                                        if (_6218 < 0.5)
                                        {
                                            _6206 = -1000000015047466219876688855040.0;
                                        }
                                        else
                                        {
                                            _6206 = _8024 + ((_6218 - 1.0) * _8025);
                                        }
                                        float _6131 = _2487 + _8026;
                                        if (_6206 <= _6131)
                                        {
                                            _6114 = false;
                                        }
                                        else
                                        {
                                            float _6135 = _2470.z;
                                            if (_6135 <= 0.0500000007450580596923828125)
                                            {
                                                _6114 = false;
                                            }
                                            else
                                            {
                                                ivec2 _6240 = ivec2(floor(((_2483 + (_2470.xy * ((_6206 - _2487) / _6135))) - _8022) * _8023));
                                                bool _6241;
                                                if (_8028 > 0.5)
                                                {
                                                    _6241 = _6240.x >= 0;
                                                }
                                                else
                                                {
                                                    _6241 = false;
                                                }
                                                if (_6241)
                                                {
                                                    _6241 = _6240.y >= 0;
                                                }
                                                else
                                                {
                                                    _6241 = false;
                                                }
                                                if (_6241)
                                                {
                                                    _6241 = _6240.x < int(_8027.x);
                                                }
                                                else
                                                {
                                                    _6241 = false;
                                                }
                                                if (_6241)
                                                {
                                                    _6241 = _6240.y < int(_8027.y);
                                                }
                                                else
                                                {
                                                    _6241 = false;
                                                }
                                                if (!_6241)
                                                {
                                                    _6114 = false;
                                                }
                                                else
                                                {
                                                    vec4 _6152 = texelFetch(_8093, ivec3(_6240, 0).xy, 0);
                                                    float _6291 = floor((_6152.z * 255.0) + 0.5) + (floor((_6152.y * 255.0) + 0.5) * 256.0);
                                                    float _6279;
                                                    if (_6291 < 0.5)
                                                    {
                                                        _6279 = -1000000015047466219876688855040.0;
                                                    }
                                                    else
                                                    {
                                                        _6279 = _8024 + ((_6291 - 1.0) * _8025);
                                                    }
                                                    _6114 = _6279 > _6131;
                                                }
                                            }
                                        }
                                    }
                                }
                                _6304 = false;
                                vec3 hitRelative;
                                float voxel;
                                bool _6305;
                                {
                                    hitRelative = originRelative;
                                    voxel = p.sdfOrigin.data[0].w;
                                    if (int(p.field.x) <= 0)
                                    {
                                        _6304 = true;
                                        _6305 = false;
                                    }
                                    else
                                    {
                                        vec3 _6336 = originRelative + ((normalW * p.sdfOrigin.data[0].w) * 1.5);
                                        bool _6306 = false;
                                        float _6307 = 0.0;
                                        float _6308 = 0.0;
                                        int _6310 = 0;
                                        float _6309 = 0.0;
                                        bool _6311;
                                        bool _6312;
                                        float _6314;
                                        float _6315;
                                        bool _6316;
                                        float _6416;
                                        bool _6418;
                                        bool _6531;
                                        float _6533;
                                        float _6574;
                                        bool _6576;
                                        bool _6689;
                                        float _6691;
                                        float _6732;
                                        bool _6734;
                                        for (;;)
                                        {
                                            if (_6310 < 96)
                                            {
                                                _6311 = _6309 < p.trace.y;
                                            }
                                            else
                                            {
                                                _6311 = false;
                                            }
                                            if (!_6311)
                                            {
                                                break;
                                            }
                                            vec3 _6353 = _6336 + (_2470 * _6309);
                                            _6415 = false;
                                            {
                                                _6312 = false;
                                                _6314 = p.sdfOrigin.data[0].w;
                                                int _6417 = 0;
                                                for (;;)
                                                {
                                                    bool _6429_ladder_break = false;
                                                    {
                                                        if (!(_6417 < int(p.field.x)))
                                                        {
                                                            _6429_ladder_break = true;
                                                        }
                                                        else
                                                        {
                                                            vec3 _6446 = (_6353 - p.sdfOrigin.data[_6417].xyz) / vec3(p.sdfOrigin.data[_6417].w);
                                                            if (any(lessThan(_6446, vec3(0.5))))
                                                            {
                                                                _6418 = true;
                                                            }
                                                            else
                                                            {
                                                                _6418 = any(greaterThan(_6446, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                                            }
                                                            if (!(_6418))
                                                            {
                                                                _6312 = true;
                                                                _6314 = p.sdfOrigin.data[_6417].w;
                                                                _6415 = true;
                                                                _6416 = ((textureLod(_8107, vec3(_6446.x / float(int(p.field.y)), _6446.y / float(int(p.field.y)), ((float(_6417) * float(int(p.field.y))) + _6446.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_6417];
                                                                _6429_ladder_break = true;
                                                            }
                                                        }
                                                    }
                                                    if (_6429_ladder_break)
                                                    {
                                                        break;
                                                    }
                                                    _6417++;
                                                    continue;
                                                }
                                                if (!(_6415))
                                                {
                                                    _6415 = true;
                                                    _6416 = 1000000.0;
                                                }
                                            }
                                            if (!_6312)
                                            {
                                                _6304 = true;
                                                _6305 = false;
                                                break;
                                            }
                                            if (_6306)
                                            {
                                                if (_6416 <= 0.0)
                                                {
                                                    float _6367 = _6308 - _6416;
                                                    if (_6367 > 9.9999997473787516355514526367188e-06)
                                                    {
                                                        _6315 = _6307 + ((_6309 - _6307) * (_6308 / _6367));
                                                    }
                                                    else
                                                    {
                                                        _6315 = _6309;
                                                    }
                                                    voxel = p.sdfOrigin.data[0].w;
                                                    int _6529 = 0;
                                                    float _6530 = clamp(_6315, _6307, _6309);
                                                    for (;;)
                                                    {
                                                        if (!(_6529 < 2))
                                                        {
                                                            break;
                                                        }
                                                        vec3 _6551 = _6336 + (_2470 * _6530);
                                                        _6573 = false;
                                                        {
                                                            _6531 = false;
                                                            _6533 = p.sdfOrigin.data[0].w;
                                                            int _6575 = 0;
                                                            for (;;)
                                                            {
                                                                bool _6587_ladder_break = false;
                                                                {
                                                                    if (!(_6575 < int(p.field.x)))
                                                                    {
                                                                        _6587_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _6604 = (_6551 - p.sdfOrigin.data[_6575].xyz) / vec3(p.sdfOrigin.data[_6575].w);
                                                                        if (any(lessThan(_6604, vec3(0.5))))
                                                                        {
                                                                            _6576 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _6576 = any(greaterThan(_6604, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                                                        }
                                                                        if (!(_6576))
                                                                        {
                                                                            _6531 = true;
                                                                            _6533 = p.sdfOrigin.data[_6575].w;
                                                                            _6573 = true;
                                                                            _6574 = ((textureLod(_8107, vec3(_6604.x / float(int(p.field.y)), _6604.y / float(int(p.field.y)), ((float(_6575) * float(int(p.field.y))) + _6604.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_6575];
                                                                            _6587_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_6587_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _6575++;
                                                                continue;
                                                            }
                                                            if (!(_6573))
                                                            {
                                                                _6573 = true;
                                                                _6574 = 1000000.0;
                                                            }
                                                        }
                                                        if (!_6531)
                                                        {
                                                            break;
                                                        }
                                                        voxel = _6533;
                                                        _6529++;
                                                        _6530 += max(_6574, 0.0);
                                                        continue;
                                                    }
                                                    hitRelative = _6336 + (_2470 * (_6530 + (voxel * 0.25)));
                                                    _6304 = true;
                                                    _6305 = true;
                                                    break;
                                                }
                                                if (_6416 > _6308)
                                                {
                                                    _6316 = _6308 < (_6314 * 0.0500000007450580596923828125);
                                                }
                                                else
                                                {
                                                    _6316 = false;
                                                }
                                                if (_6316)
                                                {
                                                    voxel = p.sdfOrigin.data[0].w;
                                                    int _6687 = 0;
                                                    float _6688 = _6307;
                                                    for (;;)
                                                    {
                                                        if (!(_6687 < 2))
                                                        {
                                                            break;
                                                        }
                                                        vec3 _6709 = _6336 + (_2470 * _6688);
                                                        _6731 = false;
                                                        {
                                                            _6689 = false;
                                                            _6691 = p.sdfOrigin.data[0].w;
                                                            int _6733 = 0;
                                                            for (;;)
                                                            {
                                                                bool _6745_ladder_break = false;
                                                                {
                                                                    if (!(_6733 < int(p.field.x)))
                                                                    {
                                                                        _6745_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _6762 = (_6709 - p.sdfOrigin.data[_6733].xyz) / vec3(p.sdfOrigin.data[_6733].w);
                                                                        if (any(lessThan(_6762, vec3(0.5))))
                                                                        {
                                                                            _6734 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _6734 = any(greaterThan(_6762, vec3(float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5, float(int(p.field.y)) - 0.5)));
                                                                        }
                                                                        if (!(_6734))
                                                                        {
                                                                            _6689 = true;
                                                                            _6691 = p.sdfOrigin.data[_6733].w;
                                                                            _6731 = true;
                                                                            _6732 = ((textureLod(_8107, vec3(_6762.x / float(int(p.field.y)), _6762.y / float(int(p.field.y)), ((float(_6733) * float(int(p.field.y))) + _6762.z) / float(int(p.field.y) * int(p.field.x))), 0.0).x * 2.0) - 1.0) * p.sdfRange.data[_6733];
                                                                            _6745_ladder_break = true;
                                                                        }
                                                                    }
                                                                }
                                                                if (_6745_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _6733++;
                                                                continue;
                                                            }
                                                            if (!(_6731))
                                                            {
                                                                _6731 = true;
                                                                _6732 = 1000000.0;
                                                            }
                                                        }
                                                        if (!_6689)
                                                        {
                                                            break;
                                                        }
                                                        voxel = _6691;
                                                        _6687++;
                                                        _6688 += max(_6732, 0.0);
                                                        continue;
                                                    }
                                                    hitRelative = _6336 + (_2470 * (_6688 + (voxel * 0.25)));
                                                    _6304 = true;
                                                    _6305 = true;
                                                    break;
                                                }
                                            }
                                            _6306 = true;
                                            _6307 = _6309;
                                            _6309 += max(_6416, _6314 * 0.25);
                                            _6308 = _6416;
                                            _6310++;
                                            continue;
                                        }
                                        if (!(_6304))
                                        {
                                            _6304 = true;
                                            _6305 = false;
                                        }
                                    }
                                }
                                vec3 radiance = vec3(0.0);
                                if (!_6305)
                                {
                                    float _7423 = acos(clamp(sqrt(max(0.0, (p.misc.w * p.misc.w) - 40449600.0)) / p.misc.w, -1.0, 1.0));
                                    float _7424 = 3.1415927410125732421875 - _7423;
                                    float _7427 = acos(clamp(_2470.z, -1.0, 1.0));
                                    float _7413;
                                    if (_7427 < _7424)
                                    {
                                        _7413 = (1.0 - sqrt(max(0.0, 1.0 - (_7427 / _7424)))) * 0.5;
                                    }
                                    else
                                    {
                                        _7413 = (sqrt(max(0.0, (_7427 - _7424) / max(_7423, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                    }
                                    float _7447 = atan(_2470.y, _2470.x);
                                    float _7414;
                                    if (_7447 < 0.0)
                                    {
                                        _7414 = _7447 + 6.283185482025146484375;
                                    }
                                    else
                                    {
                                        _7414 = _7447;
                                    }
                                    uvec2 _7462 = uvec2(textureSize(_8103, 0));
                                    vec2 _7469 = vec2(float(_7462.x), float(_7462.y));
                                    vec3 _7475 = textureLod(_8105, (vec2(_7414 * 0.15915493667125701904296875, _7413) * ((_7469 - vec2(1.0)) / _7469)) + (vec2(0.5) / _7469), 0.0).xyz;
                                    if (_6114)
                                    {
                                        normalW = vec3(dot(_7475, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) * 0.300000011920928955078125);
                                    }
                                    else
                                    {
                                        normalW = _7475;
                                    }
                                    float _7493 = clamp(textureLod(_8095, uv, 0.0).w, 0.0, 1.0);
                                    radiance = normalW * clamp((pow(_462 + _7493, roughness * roughness) - 1.0) + _7493, 0.0, 1.0);
                                }
                                else
                                {
                                    bool _6846;
                                    {
                                        radiance = vec3(0.0);
                                        vec3 _6861 = hitRelative * transpose(mat3(spvWorkaroundRowMajor(p.viewToWorld)[0].xyz, spvWorkaroundRowMajor(p.viewToWorld)[1].xyz, spvWorkaroundRowMajor(p.viewToWorld)[2].xyz));
                                        float _6862 = _6861.z;
                                        if (_6862 <= p.unproject.z)
                                        {
                                            _6846 = false;
                                        }
                                        else
                                        {
                                            float _6921 = _6861.z;
                                            vec2 _6932 = (vec2((_6861.x * p.unproject.x) / _6921, ((-_6861.y) * p.unproject.y) / _6921) * 0.5) + vec2(0.5);
                                            bool _6847;
                                            if (any(lessThan(_6932, vec2(0.0))))
                                            {
                                                _6847 = true;
                                            }
                                            else
                                            {
                                                _6847 = any(greaterThan(_6932, vec2(1.0)));
                                            }
                                            if (_6847)
                                            {
                                                _6846 = false;
                                            }
                                            else
                                            {
                                                vec4 _6888 = texelFetch(_8098, ivec3(ivec2(_6932 * p.resolution.xy), 0).xy, 0);
                                                float _6889 = _6888.x;
                                                if (_6889 <= 0.0)
                                                {
                                                    _6846 = false;
                                                }
                                                else
                                                {
                                                    if (_6889 >= 0.89999997615814208984375)
                                                    {
                                                        _6846 = false;
                                                    }
                                                    else
                                                    {
                                                        float _6956 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _6889)) * (p.unproject.w - p.unproject.z)));
                                                        if (abs(_6862 - _6956) > ((0.0199999995529651641845703125 * max(_6956, 1.0)) + voxel))
                                                        {
                                                            _6846 = false;
                                                        }
                                                        else
                                                        {
                                                            radiance = max(textureLod(_8100, _6932, 0.0).xyz, vec3(0.0));
                                                            _6846 = true;
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (!_6846)
                                    {
                                        float _3165 = voxel * 2.0;
                                        float tolerance = 0.25 + _3165;
                                        vec3 _3172 = hitRelative + p.cacheOrigin.xyz;
                                        vec2 litFound;
                                        float agreement;
                                        float cardDepth;
                                        bool _6958;
                                        {
                                            cardDepth = 0.0;
                                            litFound = vec2(0.0);
                                            agreement = 1000000000.0;
                                            if (int(p.cacheGrid.w) <= 0)
                                            {
                                                _6958 = false;
                                            }
                                            else
                                            {
                                                ivec3 _7002 = ivec3(floor((_3172 - p.cacheGrid.xyz) / vec3(p.cacheOrigin.w)));
                                                int _7220 = int((((uint(_7002.x) * 2376512323u) ^ (uint(_7002.y) * 3625334849u)) ^ (uint(_7002.z) * 3407524639u)) & uint(int(p.cacheGrid.w) - 1));
                                                uvec2 _7007 = uvec2(textureSize(_8110, 0));
                                                vec2 _7014 = vec2(float(_7007.x), float(_7007.y));
                                                int _7017 = int(p.cacheGrid.w);
                                                bool _6961 = false;
                                                bool _6962 = false;
                                                int _6963 = 0;
                                                bool _6964;
                                                ivec2 _6965;
                                                bool _6969;
                                                bool _6978;
                                                bool _6979;
                                                bool _6980;
                                                bool _6981;
                                                bool _6982;
                                                ivec2 _7221;
                                                for (;;)
                                                {
                                                    if (_6963 <= uCells._member0[_7017].y)
                                                    {
                                                        _6964 = !_6961;
                                                    }
                                                    else
                                                    {
                                                        _6964 = false;
                                                    }
                                                    if (!_6964)
                                                    {
                                                        break;
                                                    }
                                                    bool _7036 = _6963 == 0;
                                                    if (_7036)
                                                    {
                                                        _6965 = uCells._member0[_7220];
                                                    }
                                                    else
                                                    {
                                                        int _7225 = uCells._member0[_7017].x + ((_6963 - 1) * 6);
                                                        float _7241 = intBitsToFloat(uCellPages_1._member0[_7225 + 3]);
                                                        vec3 _7243 = _3172 - vec3(intBitsToFloat(uCellPages_1._member0[_7225]), intBitsToFloat(uCellPages_1._member0[_7225 + 1]), intBitsToFloat(uCellPages_1._member0[_7225 + 2]));
                                                        if (dot(_7243, _7243) > (_7241 * _7241))
                                                        {
                                                            _7221 = ivec2(0);
                                                        }
                                                        else
                                                        {
                                                            _7221 = ivec2(uCellPages_1._member0[_7225 + 4], uCellPages_1._member0[_7225 + 5]);
                                                        }
                                                        _6965 = _7221;
                                                    }
                                                    bool _6966 = _6961;
                                                    bool _6967 = _6962;
                                                    int _6968 = 0;
                                                    for (;;)
                                                    {
                                                        bool _7048_ladder_break = false;
                                                        {
                                                            if (_6968 < _6965.y)
                                                            {
                                                                _6969 = !_6966;
                                                            }
                                                            else
                                                            {
                                                                _6969 = false;
                                                            }
                                                            if (!_6969)
                                                            {
                                                                _7048_ladder_break = true;
                                                            }
                                                            else
                                                            {
                                                                int _7065 = _6965.x + _6968;
                                                                int _7068 = uCellPages_1._member0[_7065] * 10;
                                                                if (!((uPages_1._member0[_7068 + 5].w > 0.5) == _7036))
                                                                {
                                                                    int _7077 = _7068 + 9;
                                                                    vec3 _7081 = _3172 - uPages_1._member0[_7077].xyz;
                                                                    if (!(dot(_7081, _7081) > (uPages_1._member0[_7077].w * uPages_1._member0[_7077].w)))
                                                                    {
                                                                        int _7259 = uCellPages_1._member0[_7065] * 10;
                                                                        vec4 _6976 = uPages_1._member0[_7259];
                                                                        vec4 _6977 = uPages_1._member0[_7259 + 1];
                                                                        int _7265 = _7259 + 2;
                                                                        int _7268 = _7259 + 3;
                                                                        int _7271 = _7259 + 4;
                                                                        int _7277 = _7259 + 6;
                                                                        int _7280 = _7259 + 7;
                                                                        int _7283 = _7259 + 8;
                                                                        vec3 _7290 = _3172 - vec3(uPages_1._member0[_7277].w, uPages_1._member0[_7280].w, uPages_1._member0[_7283].w);
                                                                        vec3 _6975 = vec3(dot(uPages_1._member0[_7277].xyz, vec3(-0.0)), dot(uPages_1._member0[_7280].xyz, vec3(-0.0)), dot(uPages_1._member0[_7283].xyz, vec3(-0.0)));
                                                                        vec3 _7303 = vec3(dot(uPages_1._member0[_7277].xyz, _7290), dot(uPages_1._member0[_7280].xyz, _7290), dot(uPages_1._member0[_7283].xyz, _7290)) - uPages_1._member0[_7265].xyz;
                                                                        vec2 _7313 = vec2(dot(_7303, uPages_1._member0[_7268].xyz), dot(_7303, uPages_1._member0[_7271].xyz)) / max(vec2(uPages_1._member0[_7265].w, uPages_1._member0[_7268].w), vec2(9.9999999747524270787835121154785e-07));
                                                                        vec2 _6970 = _7313;
                                                                        float _6972 = -dot(_7303, uPages_1._member0[_7259 + 5].xyz);
                                                                        float _6973 = uPages_1._member0[_7271].w;
                                                                        vec3 _6974 = uPages_1._member0[_7259 + 5].xyz;
                                                                        if (abs(_7313.x) > 1.0)
                                                                        {
                                                                            _6978 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _6978 = abs(_6970.y) > 1.0;
                                                                        }
                                                                        if (!(_6978))
                                                                        {
                                                                            if (false)
                                                                            {
                                                                                _6979 = dot(_6974, _6975) < (-0.0500000007450580596923828125);
                                                                            }
                                                                            else
                                                                            {
                                                                                _6979 = false;
                                                                            }
                                                                            if (!(_6979))
                                                                            {
                                                                                if (_6972 < ((-0.25) - _3165))
                                                                                {
                                                                                    _6980 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _6980 = _6972 > (_6973 + tolerance);
                                                                                }
                                                                                if (!(_6980))
                                                                                {
                                                                                    vec2 _7132 = (_6970 * 0.5) + vec2(0.5);
                                                                                    vec2 _7139 = (_6977.xy + (_7132 * _6977.zw)) / _7014;
                                                                                    if (!(textureLod(_8112, _7139, 0.0).w < 0.5))
                                                                                    {
                                                                                        float _7159 = abs((textureLod(_8114, _7139, 0.0).x * _6973) - _6972);
                                                                                        if (_7159 < agreement)
                                                                                        {
                                                                                            agreement = _7159;
                                                                                            cardDepth = _6973;
                                                                                            litFound = (_6976.xy + (_7132 * _6976.zw)) / vec3(p.cacheAtlas.xy, 0.0).xy;
                                                                                            _6981 = _7159 < 0.0199999995529651641845703125;
                                                                                            _6982 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _6981 = _6966;
                                                                                            _6982 = _6967;
                                                                                        }
                                                                                        _6966 = _6981;
                                                                                        _6967 = _6982;
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                        if (_7048_ladder_break)
                                                        {
                                                            break;
                                                        }
                                                        _6968++;
                                                        continue;
                                                    }
                                                    _6961 = _6966;
                                                    _6962 = _6967;
                                                    _6963++;
                                                    continue;
                                                }
                                                _6958 = _6962;
                                            }
                                        }
                                        if (_6958)
                                        {
                                            screenAllowed = agreement <= (tolerance + (cardDepth * 0.5));
                                        }
                                        else
                                        {
                                            screenAllowed = false;
                                        }
                                        if (screenAllowed)
                                        {
                                            radiance = max(textureLod(_8116, litFound, 0.0).xyz, vec3(0.0)) * p.trace.w;
                                            crossed = true;
                                        }
                                        else
                                        {
                                            crossed = _6846;
                                        }
                                    }
                                    else
                                    {
                                        crossed = _6846;
                                    }
                                    if (!crossed)
                                    {
                                        float _7332 = acos(clamp(sqrt(max(0.0, (p.misc.w * p.misc.w) - 40449600.0)) / p.misc.w, -1.0, 1.0));
                                        float _7333 = 3.1415927410125732421875 - _7332;
                                        float _7336 = acos(clamp(_2470.z, -1.0, 1.0));
                                        float _7322;
                                        if (_7336 < _7333)
                                        {
                                            _7322 = (1.0 - sqrt(max(0.0, 1.0 - (_7336 / _7333)))) * 0.5;
                                        }
                                        else
                                        {
                                            _7322 = (sqrt(max(0.0, (_7336 - _7333) / max(_7332, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                        }
                                        float _7356 = atan(_2470.y, _2470.x);
                                        float _7323;
                                        if (_7356 < 0.0)
                                        {
                                            _7323 = _7356 + 6.283185482025146484375;
                                        }
                                        else
                                        {
                                            _7323 = _7356;
                                        }
                                        uvec2 _7371 = uvec2(textureSize(_8103, 0));
                                        vec2 _7378 = vec2(float(_7371.x), float(_7371.y));
                                        vec3 _7384 = textureLod(_8105, (vec2(_7323 * 0.15915493667125701904296875, _7322) * ((_7378 - vec2(1.0)) / _7378)) + (vec2(0.5) / _7378), 0.0).xyz;
                                        if (_6114)
                                        {
                                            normalW = vec3(dot(_7384, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)) * 0.300000011920928955078125);
                                        }
                                        else
                                        {
                                            normalW = _7384;
                                        }
                                        float _7402 = clamp(textureLod(_8095, uv, 0.0).w, 0.0, 1.0);
                                        radiance = normalW * clamp((pow(_462 + _7402, roughness * roughness) - 1.0) + _7402, 0.0, 1.0);
                                    }
                                }
                                float _3748 = max(radiance.x, max(radiance.y, radiance.z));
                                if (_3748 > p.trace.z)
                                {
                                    radiance *= (p.trace.z / _3748);
                                }
                                if (water)
                                {
                                    float _7514 = acos(clamp(sqrt(max(0.0, (p.misc.w * p.misc.w) - 40449600.0)) / p.misc.w, -1.0, 1.0));
                                    float _7515 = 3.1415927410125732421875 - _7514;
                                    float _7518 = acos(clamp(_2470.z, -1.0, 1.0));
                                    float _7504;
                                    if (_7518 < _7515)
                                    {
                                        _7504 = (1.0 - sqrt(max(0.0, 1.0 - (_7518 / _7515)))) * 0.5;
                                    }
                                    else
                                    {
                                        _7504 = (sqrt(max(0.0, (_7518 - _7515) / max(_7514, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
                                    }
                                    float _7538 = atan(_2470.y, _2470.x);
                                    float _7505;
                                    if (_7538 < 0.0)
                                    {
                                        _7505 = _7538 + 6.283185482025146484375;
                                    }
                                    else
                                    {
                                        _7505 = _7538;
                                    }
                                    uvec2 _7553 = uvec2(textureSize(_8103, 0));
                                    vec2 _7560 = vec2(float(_7553.x), float(_7553.y));
                                    b = textureLod(_8105, (vec2(_7505 * 0.15915493667125701904296875, _7504) * ((_7560 - vec2(1.0)) / _7560)) + (vec2(0.5) / _7560), 0.0).xyz * clamp(_2470.z * 20.0, 0.0, 1.0);
                                }
                                else
                                {
                                    b = vec3(0.0);
                                }
                                float _3776 = screenWeight;
                                screenWeight = 1.0;
                                a += (((radiance - b) * up) * (1.0 - _3776));
                            }
                            if (!raw)
                            {
                                screenAllowed = !water;
                            }
                            else
                            {
                                screenAllowed = false;
                            }
                            if (screenAllowed)
                            {
                                screenAllowed = roughness > 0.0500000007450580596923828125;
                            }
                            else
                            {
                                screenAllowed = false;
                            }
                            float spread;
                            if (screenAllowed)
                            {
                                spread = 2.0 + roughness;
                            }
                            else
                            {
                                if (traces)
                                {
                                    marches = true;
                                }
                                if (marches)
                                {
                                    puddle = 1.0;
                                }
                                else
                                {
                                    puddle = screenWeight;
                                }
                                spread = puddle;
                            }
                            imageStore(uReflection, ivec2(gl_GlobalInvocationID.xy), vec4(a, spread));
                        }
                    }
                }
            }
        }
    }
}

