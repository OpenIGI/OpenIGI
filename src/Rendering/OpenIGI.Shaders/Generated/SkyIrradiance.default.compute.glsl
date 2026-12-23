#version 430
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

layout(binding = 0, std140) uniform Params_std140
{
    vec4 size;
    vec4 sunDir;
    vec4 sunColour;
    vec4 misc;
    vec4 moonDir;
    vec4 moonColour;
} p;

layout(binding = 0, rgba32f) uniform restrict writeonly image2D uIrradiance;
layout(binding = 0) uniform sampler2D _679;
layout(binding = 1) uniform sampler2D _681;

shared vec3 sCoefficients[64][9];

void main()
{
    {
        uint index = (gl_LocalInvocationID.y * 8u) + gl_LocalInvocationID.x;
        vec2 e = (vec2(gl_LocalInvocationID.xy) + vec2(0.5)) * vec2(0.125);
        float phi = 6.283185482025146484375 * e.x;
        float cosTheta = 1.0 - (2.0 * e.y);
        float _98 = sqrt(max(0.0, 1.0 - (cosTheta * cosTheta)));
        float _100 = _98 * cos(phi);
        float _102 = _98 * sin(phi);
        float _593 = acos(clamp(sqrt(max(0.0, (p.misc.x * p.misc.x) - 40449600.0)) / p.misc.x, -1.0, 1.0));
        float _594 = 3.1415927410125732421875 - _593;
        float _597 = acos(clamp(cosTheta, -1.0, 1.0));
        float _582;
        if (_597 < _594)
        {
            _582 = (1.0 - sqrt(max(0.0, 1.0 - (_597 / _594)))) * 0.5;
        }
        else
        {
            _582 = (sqrt(max(0.0, (_597 - _594) / max(_593, 9.9999999747524270787835121154785e-07))) * 0.5) + 0.5;
        }
        float _617 = atan(_102, _100);
        float _583;
        if (_617 < 0.0)
        {
            _583 = _617 + 6.283185482025146484375;
        }
        else
        {
            _583 = _617;
        }
        uvec2 _632 = uvec2(textureSize(_679, 0));
        vec2 _639 = vec2(float(_632.x), float(_632.y));
        vec3 radiance = (textureLod(_681, (vec2(_583 * 0.15915493667125701904296875, _582) * ((_639 - vec2(1.0)) / _639)) + (vec2(0.5) / _639), 0.0).xyz * 0.19634954631328582763671875) * p.misc.y;
        vec3 radiance_1 = mix(radiance, vec3(0.810000002384185791015625, 1.0099999904632568359375, 1.35000002384185791015625) * dot(radiance, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)), vec3(clamp(p.sunColour.w, 0.0, 1.0) * 0.939999997615814208984375)) + (vec3(0.910000026226043701171875, 1.0, 1.15999996662139892578125) * (((p.sunDir.w * smoothstep(0.0, 0.3499999940395355224609375, clamp(cosTheta, 0.0, 1.0))) * 0.19634954631328582763671875) * p.misc.y));
        float basis[9];
        basis[0] = 0.2820949852466583251953125;
        basis[1] = (-0.48860299587249755859375) * _102;
        basis[2] = 0.48860299587249755859375 * cosTheta;
        basis[3] = (-0.48860299587249755859375) * _100;
        basis[4] = (1.09254801273345947265625 * _100) * _102;
        basis[5] = ((-1.09254801273345947265625) * _102) * cosTheta;
        basis[6] = 0.3153919875621795654296875 * (((3.0 * cosTheta) * cosTheta) - 1.0);
        basis[7] = ((-1.09254801273345947265625) * _100) * cosTheta;
        basis[8] = 0.546274006366729736328125 * ((_100 * _100) - (_102 * _102));
        int i = 0;
        for (;;)
        {
            if (!(i < 9))
            {
                break;
            }
            sCoefficients[index][i] = radiance_1 * basis[i];
            i++;
            continue;
        }
        barrier();
        uint stride = 32u;
        for (;;)
        {
            if (!(stride > 0u))
            {
                break;
            }
            if (index < stride)
            {
                i = 0;
                for (;;)
                {
                    if (!(i < 9))
                    {
                        break;
                    }
                    sCoefficients[index][i] += sCoefficients[index + stride][i];
                    i++;
                    continue;
                }
            }
            barrier();
            stride = stride >> 1u;
            continue;
        }
        if (!(index != 0u))
        {
            i = 0;
            vec3 c[9];
            for (;;)
            {
                if (!(i < 9))
                {
                    break;
                }
                c[i] = sCoefficients[0][i];
                i++;
                continue;
            }
            imageStore(uIrradiance, ivec2(uvec2(0u)), vec4((-0.3257350027561187744140625) * c[3].x, (-0.3257350027561187744140625) * c[1].x, 0.3257350027561187744140625 * c[2].x, (0.2820948064327239990234375 * c[0].x) - (0.07884784042835235595703125 * c[6].x)));
            imageStore(uIrradiance, ivec2(uvec2(1u, 0u)), vec4((-0.3257350027561187744140625) * c[3].y, (-0.3257350027561187744140625) * c[1].y, 0.3257350027561187744140625 * c[2].y, (0.2820948064327239990234375 * c[0].y) - (0.07884784042835235595703125 * c[6].y)));
            imageStore(uIrradiance, ivec2(uvec2(2u, 0u)), vec4((-0.3257350027561187744140625) * c[3].z, (-0.3257350027561187744140625) * c[1].z, 0.3257350027561187744140625 * c[2].z, (0.2820948064327239990234375 * c[0].z) - (0.07884784042835235595703125 * c[6].z)));
            imageStore(uIrradiance, ivec2(uvec2(3u, 0u)), vec4(0.2731371223926544189453125 * c[4].x, (-0.2731371223926544189453125) * c[5].x, 0.23654352128505706787109375 * c[6].x, (-0.2731371223926544189453125) * c[7].x));
            imageStore(uIrradiance, ivec2(uvec2(4u, 0u)), vec4(0.2731371223926544189453125 * c[4].y, (-0.2731371223926544189453125) * c[5].y, 0.23654352128505706787109375 * c[6].y, (-0.2731371223926544189453125) * c[7].y));
            imageStore(uIrradiance, ivec2(uvec2(5u, 0u)), vec4(0.2731371223926544189453125 * c[4].z, (-0.2731371223926544189453125) * c[5].z, 0.23654352128505706787109375 * c[6].z, (-0.2731371223926544189453125) * c[7].z));
            imageStore(uIrradiance, ivec2(uvec2(6u, 0u)), vec4(0.13656856119632720947265625 * c[8].x, 0.13656856119632720947265625 * c[8].y, 0.13656856119632720947265625 * c[8].z, 1.0));
            imageStore(uIrradiance, ivec2(uvec2(7u, 0u)), vec4(c[0] * 0.28209459781646728515625, 1.0));
        }
    }
}

