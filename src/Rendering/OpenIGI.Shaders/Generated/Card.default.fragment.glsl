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

layout(binding = 0) uniform sampler2D _632;
layout(binding = 1) uniform sampler2D _634;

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
    vec4 sampled = texture(_632, input_diffuseUv);
    vec3 _155 = normalize(input_modelNormal);
    vec3 normal;
    vec2 finish;
    if (push.normal0.w > 0.5)
    {
        vec4 sampled_1 = texture(_634, input_diffuseUv);
        vec2 xy = (sampled_1.xy * 2.0) - vec2(1.0);
        vec3 _509 = dFdx(input_modelPosition);
        vec3 _512 = dFdy(input_modelPosition);
        vec2 _515 = dFdx(input_diffuseUv);
        vec2 _518 = dFdy(input_diffuseUv);
        vec3 _488 = cross(_512, _155);
        vec3 _489 = cross(_155, _509);
        vec3 _494 = (_488 * _515.x) + (_489 * _518.x);
        vec3 _499 = (_488 * _515.y) + (_489 * _518.y);
        float _504 = inversesqrt(max(max(dot(_494, _494), dot(_499, _499)), 9.9999999392252902907785028219223e-09));
        vec3 mapped = (((_494 * _504) * xy.x) + ((_499 * _504) * xy.y)) + (_155 * sqrt(clamp(1.0 - dot(xy, xy), 0.0, 1.0)));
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
    vec3 _519;
    if (_286)
    {
        _519 = _276;
    }
    else
    {
        _519 = mix(pow(max((_276 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _276 * vec3(0.077399380505084991455078125), step(_276, vec3(0.040449999272823333740234375)));
    }
    vec4 _609 = vec4((_519 * mix(pow(max((input_color.xyz + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), input_color.xyz * vec3(0.077399380505084991455078125), step(input_color.xyz, vec3(0.040449999272823333740234375)))) * (1.0 - push.material.w), 1.0);
    vec4 _610 = vec4((normal * 0.5) + vec3(0.5), 1.0);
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
        vec3 _570 = fract(input_diffuseUv).xyy * 255.0;
        float _571 = _570.x;
        bool _551;
        if (_571 >= float(_354 & 255u))
        {
            _551 = _571 <= float(_357 & 255u);
        }
        else
        {
            _551 = false;
        }
        if (_551)
        {
            float _579 = _570.y;
            if (_579 >= float((_354 >> 8u) & 255u))
            {
                _551 = _579 <= float((_357 >> 8u) & 255u);
            }
            else
            {
                _551 = false;
            }
            if (_551)
            {
                _551 = true;
            }
            else
            {
                float _588 = _570.z;
                if (_588 >= float(_354 >> 16u))
                {
                    _551 = _588 <= float(_357 >> 16u);
                }
                else
                {
                    _551 = false;
                }
            }
        }
        else
        {
            _551 = false;
        }
        _120 = !_551;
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
    entryPointParam_fragmentMain_albedo = _609;
    entryPointParam_fragmentMain_normal = _610;
    entryPointParam_fragmentMain_material = vec4(finish, emission, 1.0);
    entryPointParam_fragmentMain_depth = vec4(gl_FragCoord.z, 0.0, 0.0, 1.0);
}

