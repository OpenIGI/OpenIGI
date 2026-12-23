#version 430

#ifndef SPIRV_CROSS_CONSTANT_ID_64
#define SPIRV_CROSS_CONSTANT_ID_64 1
#endif
const int cClipYDown = SPIRV_CROSS_CONSTANT_ID_64;
const bool _89 = (cClipYDown != 0);
#ifndef SPIRV_CROSS_CONSTANT_ID_66
#define SPIRV_CROSS_CONSTANT_ID_66 0
#endif
const int cSamplerDecodes = SPIRV_CROSS_CONSTANT_ID_66;
const bool _348 = (cSamplerDecodes != 0);

layout(binding = 0, std140) uniform GlassPush_std140
{
    layout(row_major) mat4 modelViewProjection;
    vec4 normal0;
    vec4 normal1;
    vec4 normal2;
    vec4 glass;
} push;

layout(binding = 0) uniform sampler2D _687;
layout(binding = 1) uniform sampler2D _689;

layout(location = 0) in vec2 input_diffuseUv;
layout(location = 2) in vec4 input_color;
layout(location = 1) in vec2 input_lightmapUv;
layout(location = 3) in vec3 input_worldNormal;
layout(location = 5) in vec3 input_fromEye;
layout(location = 0) out vec4 entryPointParam_fragmentMain;

void main()
{
    {
        vec4 sampled = texture(_687, input_diffuseUv);
        float alpha = sampled.w * input_color.w;
        if (alpha >= 0.980392158031463623046875)
        {
            discard;
        }
        if (alpha < 0.0199999995529651641845703125)
        {
            discard;
        }
        float _260 = clamp(abs(dot(normalize(input_worldNormal), normalize(input_fromEye))), 0.0, 1.0);
        float _541 = clamp(_260, 0.0, 1.0);
        float _572 = sqrt(1.0 - ((1.0 - (_541 * _541)) * 0.4328254759311676025390625));
        float _543 = 1.519999980926513671875 * _572;
        float _546 = (_541 - _543) / (_541 + _543);
        float _547 = 1.519999980926513671875 * _541;
        float _550 = (_547 - _572) / (_547 + _572);
        float _551 = _546 * _546;
        float _554 = _550 * _550;
        float _557 = (_551 / (1.0 + _551)) + (_554 / (1.0 + _554));
        float through = (1.0 - dot(vec3(_557) + ((vec3(0.05200000107288360595703125, 0.076999999582767486572265625, 0.0949999988079071044921875) * (1.0 + (0.85000002384185791015625 * (1.0 - _541)))) * (1.0 - _557)), vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875))) * exp((-0.0199999995529651641845703125) / sqrt(1.0 - ((1.0 - (_260 * _260)) * 0.4328254759311676025390625)));
        if (push.glass.x > 0.5)
        {
            vec3 light;
            if (push.glass.z > 0.5)
            {
                vec4 sampled_1 = texture(_689, input_lightmapUv);
                vec3 _337 = sampled_1.xyz;
                vec3 _573;
                if (_348)
                {
                    _573 = mix((pow(max(_337, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _337 * 12.9200000762939453125, step(_337, vec3(0.003130800090730190277099609375)));
                }
                else
                {
                    _573 = _337;
                }
                light = _573;
            }
            else
            {
                light = vec3(push.glass.w, push.glass.w, push.glass.w);
            }
            vec3 _388 = sampled.xyz;
            vec3 _591;
            if (_348)
            {
                _591 = mix((pow(max(_388, vec3(0.0)), vec3(0.4166666567325592041015625)) * 1.05499994754791259765625) - vec3(0.054999999701976776123046875), _388 * 12.9200000762939453125, step(_388, vec3(0.003130800090730190277099609375)));
            }
            else
            {
                _591 = _388;
            }
            vec3 _395 = max((_591 * light) * input_color.xyz, vec3(0.0));
            entryPointParam_fragmentMain = vec4((mix(pow(max((_395 + vec3(0.054999999701976776123046875)) * vec3(0.947867333889007568359375), vec3(0.0)), vec3(2.400000095367431640625)), _395 * vec3(0.077399380505084991455078125), step(_395, vec3(0.040449999272823333740234375))) * push.glass.y) * alpha, 1.0 - (through * (1.0 - alpha)));
        }
        else
        {
            entryPointParam_fragmentMain = vec4(0.0, 0.0, 0.0, 1.0 - through);
        }
    }
}

