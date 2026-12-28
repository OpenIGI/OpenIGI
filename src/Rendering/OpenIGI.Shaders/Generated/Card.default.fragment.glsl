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
const bool _324 = (cSamplerDecodes != 0);

layout(binding = 0, std140) uniform CardPush_std140
{
    layout(row_major) mat4 modelViewProjection;
    vec4 normal0;
    vec4 normal1;
    vec4 normal2;
    vec4 material;
} push;

layout(binding = 0) uniform sampler2D _797;
layout(binding = 1) uniform sampler2D _799;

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
    vec4 sampled = texture(_797, input_diffuseUv);
    vec3 _155 = normalize(input_modelNormal);
    vec3 normal;
    vec2 finish;
    if (push.normal0.w > 0.5)
    {
        vec4 sampled_1 = texture(_799, input_diffuseUv);
        vec2 xy = (sampled_1.xy * 2.0) - vec2(1.0);
        vec3 _581 = dFdx(input_modelPosition);
        vec3 _584 = dFdy(input_modelPosition);
        vec2 _587 = dFdx(input_diffuseUv);
        vec2 _590 = dFdy(input_diffuseUv);
        vec3 _600 = cross(_584, _155);
        vec3 _601 = cross(_155, _581);
        vec3 _606 = (_600 * _587.x) + (_601 * _590.x);
        vec3 _611 = (_600 * _587.y) + (_601 * _590.y);
        float _616 = inversesqrt(max(max(dot(_606, _606), dot(_611, _611)), 9.9999999392252902907785028219223e-09));
        vec3 mapped = (((_606 * _616) * xy.x) + ((_611 * _616) * xy.y)) + (_155 * sqrt(clamp(1.0 - dot(xy, xy), 0.0, 1.0)));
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
    vec3 _314 = sampled.xyz;
    vec3 _619;
    if (_324)
    {
        _619 = _314;
    }
    else
    {
        _619 = mix(pow(max((_314 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _314 * vec3(0.077399380505084991455078125), step(_314, vec3(0.040449999272823333740234375)));
    }
    vec4 _770 = vec4((_619 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375)))) * (1.0 - push.material.w), 1.0);
    vec4 _771 = vec4((normal * 0.5) + vec3(0.5), 1.0);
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
        uint _392 = uint(push.normal0.x);
        uint _395 = uint(push.normal0.y);
        float _658 = float(_392 & 255u);
        vec3 _651 = vec3(_658, float((_392 >> 8u) & 255u), float(_392 >> 16u));
        float _666 = float(_395 & 255u);
        vec3 _652 = vec3(_666, float((_395 >> 8u) & 255u), float(_395 >> 16u));
        bool _673 = _658 > _666;
        if (_673)
        {
            vec3 _675 = _651;
            vec3 _678 = _652;
            vec3 _793 = _675;
            _793.x = _678.x;
            _651 = _793;
            _678.x = _675.x;
            _652 = _678;
        }
        vec3 _653;
        if (_673)
        {
            _653 = input_diffuseUv.yxx;
        }
        else
        {
            _653 = input_diffuseUv.xyy;
        }
        vec3 _689 = fract(_653) * 255.0;
        float _690 = _689.x;
        bool _654;
        if (_690 >= _651.x)
        {
            _654 = _690 <= _652.x;
        }
        else
        {
            _654 = false;
        }
        if (_654)
        {
            float _702 = _689.y;
            if (_702 >= _651.y)
            {
                _654 = _702 <= _652.y;
            }
            else
            {
                _654 = false;
            }
            if (_654)
            {
                _654 = true;
            }
            else
            {
                float _715 = _689.z;
                if (_715 >= _651.z)
                {
                    _654 = _715 <= _652.z;
                }
                else
                {
                    _654 = false;
                }
            }
        }
        else
        {
            _654 = false;
        }
        _120 = !_654;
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
    entryPointParam_fragmentMain_albedo = _770;
    entryPointParam_fragmentMain_normal = _771;
    entryPointParam_fragmentMain_material = vec4(finish, emission, 1.0);
    entryPointParam_fragmentMain_depth = vec4(gl_FragCoord.z, 0.0, 0.0, 1.0);
}

