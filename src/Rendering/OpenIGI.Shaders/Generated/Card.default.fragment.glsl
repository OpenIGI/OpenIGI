#version 430

#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _45 = (cClipYDown != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_66
#define SPIRV_CROSS_CONSTANT_ID_66 0
#endif
const int cSamplerDecodes = SPIRV_CROSS_CONSTANT_ID_66;
const bool _286 = (cSamplerDecodes != 0);

layout(binding = 0, std140) uniform CardPush_std140
{
    layout(row_major) mat4 modelViewProjection;
    vec4 normal0;
    vec4 normal1;
    vec4 normal2;
    vec4 material;
} push;

layout(binding = 0) uniform sampler2D _709;
layout(binding = 1) uniform sampler2D _711;

layout(location = 0) in vec2 input_diffuseUv;
layout(location = 2) in vec3 input_modelNormal;
layout(location = 3) in vec3 input_modelPosition;
layout(location = 1) in vec4 input_color;
layout(location = 0) out vec4 entryPointParam_fragmentMain_albedo;
layout(location = 1) out vec4 entryPointParam_fragmentMain_normal;
layout(location = 2) out vec4 entryPointParam_fragmentMain_material;
layout(location = 3) out vec4 entryPointParam_fragmentMain_depth;

void main()
{
    vec4 sampled = texture(_709, input_diffuseUv);
    vec3 _155 = normalize(input_modelNormal);
    vec3 normal;
    vec2 finish;
    if (push.normal0.w > 0.5)
    {
        vec4 sampled_1 = texture(_711, input_diffuseUv);
        vec2 xy = (sampled_1.xy * 2.0) - vec2(1.0);
        vec3 _551 = dFdx(input_modelPosition);
        vec3 _554 = dFdy(input_modelPosition);
        vec2 _557 = dFdx(input_diffuseUv);
        vec2 _560 = dFdy(input_diffuseUv);
        vec3 _530 = cross(_554, _155);
        vec3 _531 = cross(_155, _551);
        vec3 _536 = (_530 * _557.x) + (_531 * _560.x);
        vec3 _541 = (_530 * _557.y) + (_531 * _560.y);
        float _546 = inversesqrt(max(max(dot(_536, _536), dot(_541, _541)), 9.9999999392252902907785028219223e-09));
        vec3 mapped = (((_536 * _546) * xy.x) + ((_541 * _546) * xy.y)) + (_155 * sqrt(clamp(1.0 - dot(xy, xy), 0.0, 1.0)));
        if (dot(mapped, mapped) > 9.9999999392252902907785028219223e-09)
        {
            normal = normalize(mapped);
        }
        else
        {
            normal = _155;
        }
        finish = vec2(clamp(sampled_1.z, 0.0199999995529651641845703125, 1.0), sampled_1.w);
    }
    else
    {
        normal = _155;
        finish = push.material.xy;
    }
    if (sampled.w < 0.5)
    {
        discard;
    }
    vec3 _276 = sampled.xyz;
    vec3 _561;
    if (_286)
    {
        _561 = _276;
    }
    else
    {
        _561 = mix(pow(max((_276 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _276 * vec3(0.077399380505084991455078125), step(_276, vec3(0.040449999272823333740234375)));
    }
    vec4 _682 = vec4((_561 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375)))) * (1.0 - push.material.w), 1.0);
    vec4 _683 = vec4((normal * 0.5) + vec3(0.5), 1.0);
    bool _120;
    if (push.material.z > 0.0)
    {
        _120 = push.normal0.y > 0.0;
    }
    else
    {
        _120 = false;
    }
    if (_120)
    {
        uint _354 = uint(push.normal0.x);
        uint _357 = uint(push.normal0.y);
        float _600 = float(_354 & 255u);
        vec3 _593 = vec3(_600, float((_354 >> 8u) & 255u), float(_354 >> 16u));
        float _608 = float(_357 & 255u);
        vec3 _594 = vec3(_608, float((_357 >> 8u) & 255u), float(_357 >> 16u));
        bool _615 = _600 > _608;
        if (_615)
        {
            vec3 _617 = _593;
            vec3 _620 = _594;
            vec3 _705 = _617;
            _705.x = _620.x;
            _593 = _705;
            _620.x = _617.x;
            _594 = _620;
        }
        vec3 _595;
        if (_615)
        {
            _595 = input_diffuseUv.yxx;
        }
        else
        {
            _595 = input_diffuseUv.xyy;
        }
        vec3 _631 = fract(_595) * 255.0;
        float _632 = _631.x;
        bool _596;
        if (_632 >= _593.x)
        {
            _596 = _632 <= _594.x;
        }
        else
        {
            _596 = false;
        }
        if (_596)
        {
            float _644 = _631.y;
            if (_644 >= _593.y)
            {
                _596 = _644 <= _594.y;
            }
            else
            {
                _596 = false;
            }
            if (_596)
            {
                _596 = true;
            }
            else
            {
                float _657 = _631.z;
                if (_657 >= _593.z)
                {
                    _596 = _657 <= _594.z;
                }
                else
                {
                    _596 = false;
                }
            }
        }
        else
        {
            _596 = false;
        }
        _120 = !_596;
    }
    else
    {
        _120 = false;
    }
    float emission;
    if (_120)
    {
        emission = 0.0;
    }
    else
    {
        emission = push.material.z;
    }
    entryPointParam_fragmentMain_albedo = _682;
    entryPointParam_fragmentMain_normal = _683;
    entryPointParam_fragmentMain_material = vec4(finish, emission, 1.0);
    entryPointParam_fragmentMain_depth = vec4(gl_FragCoord.z, 0.0, 0.0, 1.0);
}

