#version 430
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

layout(binding = 0, std140) uniform Params_std140
{
    layout(row_major) mat4 viewToWorld;
    layout(row_major) mat4 prevWorldToView;
    vec4 unproject;
    vec4 resolution;
    vec4 cameraDelta;
    vec4 prevProjection;
    vec4 jitter;
} p;

layout(binding = 0, std430) restrict readonly buffer StructuredBuffer
{
    uint _member0[];
} uOccluder;

layout(binding = 0, r8) uniform restrict writeonly image2D uRejection;
layout(binding = 1) uniform sampler2D _2335;
layout(binding = 3) uniform sampler2D _2337;
layout(binding = 4) uniform sampler2D _2340;
layout(binding = 2) uniform sampler2D _2343;
layout(binding = 0) uniform sampler2D _2346;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    {
        ivec2 _307 = ivec2(gl_GlobalInvocationID.xy);
        ivec2 _319 = ivec2(p.resolution.xy);
        bool _7;
        if (_307.x >= _319.x)
        {
            _7 = true;
        }
        else
        {
            _7 = _307.y >= _319.y;
        }
        if (!(_7))
        {
            ivec2 _337 = _319 - ivec2(1);
            vec2 rasterUv = (vec2(_307) + vec2(0.5)) * p.resolution.zw;
            vec4 sampled = textureLod(_2335, rasterUv, 0.0);
            float d = sampled.x;
            vec2 currentUv = rasterUv - (p.jitter.xy * p.resolution.zw);
            vec2 prevRasterUv = (currentUv - textureLod(_2337, rasterUv, 0.0).xy) + (p.jitter.zw * p.resolution.zw);
            if (any(lessThan(prevRasterUv, vec2(0.0))))
            {
                _7 = true;
            }
            else
            {
                _7 = any(greaterThan(prevRasterUv, vec2(1.0)));
            }
            if (_7)
            {
                imageStore(uRejection, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
            }
            else
            {
                ivec2 _408 = ivec2(prevRasterUv * p.resolution.xy);
                float eOcc;
                if (d >= 0.89999997615814208984375)
                {
                    ivec2 _419 = ivec2(floor((prevRasterUv * p.resolution.xy) - vec2(0.5)));
                    if (max(max(max(max(0.0, texelFetch(_2340, ivec3(clamp(_419, ivec2(0), _337), 0).xy, 0).x), texelFetch(_2340, ivec3(clamp(_419 + ivec2(1, 0), ivec2(0), _337), 0).xy, 0).x), texelFetch(_2340, ivec3(clamp(_419 + ivec2(0, 1), ivec2(0), _337), 0).xy, 0).x), texelFetch(_2340, ivec3(clamp(_419 + ivec2(1), ivec2(0), _337), 0).xy, 0).x) >= 0.89999997615814208984375)
                    {
                        eOcc = 1.0;
                    }
                    else
                    {
                        eOcc = 0.0;
                    }
                    imageStore(uRejection, ivec2(gl_GlobalInvocationID.xy), vec4(eOcc, 0.0, 0.0, 0.0));
                }
                else
                {
                    float _1477;
                    if (d <= 0.0)
                    {
                        _1477 = p.unproject.w;
                    }
                    else
                    {
                        _1477 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * d)) * (p.unproject.w - p.unproject.z)));
                    }
                    vec2 _531 = texelFetch(_2343, ivec3(_307, 0).xy, 0).xy * p.resolution.xy;
                    ivec2 _539;
                    {
                        _539 = ivec3(clamp(_307 + ivec2(1, 0), ivec2(0), _337), 0).xy;
                        if (length((texelFetch(_2343, _539, 0).xy * p.resolution.xy) - _531) > 0.5)
                        {
                            eOcc = 0.0;
                        }
                        else
                        {
                            vec4 sampled_1 = texelFetch(_2346, _539, 0);
                            float _556 = sampled_1.x;
                            float _1508;
                            if (_556 <= 0.0)
                            {
                                _1508 = p.unproject.w;
                            }
                            else
                            {
                                _1508 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _556)) * (p.unproject.w - p.unproject.z)));
                            }
                            eOcc = max(0.0, abs(_1508 - _1477));
                        }
                    }
                    ivec2 _572;
                    {
                        _572 = ivec3(clamp(_307 + ivec2(-1, 0), ivec2(0), _337), 0).xy;
                        if (!(length((texelFetch(_2343, _572, 0).xy * p.resolution.xy) - _531) > 0.5))
                        {
                            vec4 sampled_2 = texelFetch(_2346, _572, 0);
                            float _588 = sampled_2.x;
                            float _1539;
                            if (_588 <= 0.0)
                            {
                                _1539 = p.unproject.w;
                            }
                            else
                            {
                                _1539 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _588)) * (p.unproject.w - p.unproject.z)));
                            }
                            eOcc = max(eOcc, abs(_1539 - _1477));
                        }
                    }
                    ivec2 _604;
                    {
                        _604 = ivec3(clamp(_307 + ivec2(0, 1), ivec2(0), _337), 0).xy;
                        if (!(length((texelFetch(_2343, _604, 0).xy * p.resolution.xy) - _531) > 0.5))
                        {
                            vec4 sampled_3 = texelFetch(_2346, _604, 0);
                            float _620 = sampled_3.x;
                            float _1570;
                            if (_620 <= 0.0)
                            {
                                _1570 = p.unproject.w;
                            }
                            else
                            {
                                _1570 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _620)) * (p.unproject.w - p.unproject.z)));
                            }
                            eOcc = max(eOcc, abs(_1570 - _1477));
                        }
                    }
                    ivec2 _636;
                    {
                        _636 = ivec3(clamp(_307 + ivec2(0, -1), ivec2(0), _337), 0).xy;
                        if (!(length((texelFetch(_2343, _636, 0).xy * p.resolution.xy) - _531) > 0.5))
                        {
                            vec4 sampled_4 = texelFetch(_2346, _636, 0);
                            float _652 = sampled_4.x;
                            float _1601;
                            if (_652 <= 0.0)
                            {
                                _1601 = p.unproject.w;
                            }
                            else
                            {
                                _1601 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _652)) * (p.unproject.w - p.unproject.z)));
                            }
                            eOcc = max(eOcc, abs(_1601 - _1477));
                        }
                    }
                    float eSurf;
                    if (d <= 0.0)
                    {
                        if (texelFetch(_2340, ivec3(clamp(_408 + ivec2(-1), ivec2(0), _337), 0).xy, 0).x <= 0.0)
                        {
                            eSurf = 1.0;
                        }
                        else
                        {
                            eSurf = 0.0;
                        }
                        if (texelFetch(_2340, ivec3(clamp(_408 + ivec2(0, -1), ivec2(0), _337), 0).xy, 0).x <= 0.0)
                        {
                            eSurf = 1.0;
                        }
                        if (texelFetch(_2340, ivec3(clamp(_408 + ivec2(1, -1), ivec2(0), _337), 0).xy, 0).x <= 0.0)
                        {
                            eSurf = 1.0;
                        }
                        if (texelFetch(_2340, ivec3(clamp(_408 + ivec2(-1, 0), ivec2(0), _337), 0).xy, 0).x <= 0.0)
                        {
                            eSurf = 1.0;
                        }
                        if (texelFetch(_2340, ivec3(clamp(_408, ivec2(0), _337), 0).xy, 0).x <= 0.0)
                        {
                            eSurf = 1.0;
                        }
                        if (texelFetch(_2340, ivec3(clamp(_408 + ivec2(1, 0), ivec2(0), _337), 0).xy, 0).x <= 0.0)
                        {
                            eSurf = 1.0;
                        }
                        if (texelFetch(_2340, ivec3(clamp(_408 + ivec2(-1, 1), ivec2(0), _337), 0).xy, 0).x <= 0.0)
                        {
                            eSurf = 1.0;
                        }
                        if (texelFetch(_2340, ivec3(clamp(_408 + ivec2(0, 1), ivec2(0), _337), 0).xy, 0).x <= 0.0)
                        {
                            eSurf = 1.0;
                        }
                        if (texelFetch(_2340, ivec3(clamp(_408 + ivec2(1), ivec2(0), _337), 0).xy, 0).x <= 0.0)
                        {
                            eSurf = 1.0;
                        }
                        ivec2 _1636 = _319 - ivec2(1);
                        vec2 _1642 = (prevRasterUv * p.resolution.xy) - vec2(0.5);
                        vec2 _1643 = floor(_1642);
                        vec2 _1644 = _1642 - _1643;
                        ivec2 _1645 = ivec2(_1643);
                        float _1646 = _1644.x;
                        float _1647 = 1.0 - _1646;
                        float _1648 = _1644.y;
                        float _1649 = 1.0 - _1648;
                        float _1650 = _1647 * _1649;
                        ivec2 _1651 = clamp(_1645, ivec2(0), _1636);
                        int _1653 = _319.x;
                        int _1656 = (_1651.y * _1653) + _1651.x;
                        float _1632;
                        if (uOccluder._member0[_1656] == 0u)
                        {
                            _1632 = _1650;
                        }
                        else
                        {
                            float _1662 = uintBitsToFloat(~uOccluder._member0[_1656]);
                            _1632 = _1650 * clamp(2.0 - ((p.prevProjection.w - _1662) / (max(6.0 * (_1662 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eOcc)), 0.0, 1.0);
                        }
                        float _1675 = _1646 * _1649;
                        ivec2 _1677 = clamp(_1645 + ivec2(1, 0), ivec2(0), _1636);
                        int _1681 = (_1677.y * _1653) + _1677.x;
                        if (uOccluder._member0[_1681] == 0u)
                        {
                            _1632 += _1675;
                        }
                        else
                        {
                            float _1687 = uintBitsToFloat(~uOccluder._member0[_1681]);
                            _1632 += (_1675 * clamp(2.0 - ((p.prevProjection.w - _1687) / (max(6.0 * (_1687 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eOcc)), 0.0, 1.0));
                        }
                        float _1704 = _1647 * _1648;
                        ivec2 _1706 = clamp(_1645 + ivec2(0, 1), ivec2(0), _1636);
                        int _1710 = (_1706.y * _1653) + _1706.x;
                        if (uOccluder._member0[_1710] == 0u)
                        {
                            _1632 += _1704;
                        }
                        else
                        {
                            float _1716 = uintBitsToFloat(~uOccluder._member0[_1710]);
                            _1632 += (_1704 * clamp(2.0 - ((p.prevProjection.w - _1716) / (max(6.0 * (_1716 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eOcc)), 0.0, 1.0));
                        }
                        float _1733 = _1646 * _1648;
                        ivec2 _1735 = clamp(_1645 + ivec2(1), ivec2(0), _1636);
                        int _1739 = (_1735.y * _1653) + _1735.x;
                        if (uOccluder._member0[_1739] == 0u)
                        {
                            _1632 += _1733;
                        }
                        else
                        {
                            float _1745 = uintBitsToFloat(~uOccluder._member0[_1739]);
                            _1632 += (_1733 * clamp(2.0 - ((p.prevProjection.w - _1745) / (max(6.0 * (_1745 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eOcc)), 0.0, 1.0));
                        }
                        imageStore(uRejection, ivec2(gl_GlobalInvocationID.xy), vec4(min(eSurf, _1632), 0.0, 0.0, 0.0));
                    }
                    else
                    {
                        float _1849 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * d)) * (p.unproject.w - p.unproject.z)));
                        vec2 _1817 = (currentUv * 2.0) - vec2(1.0);
                        vec3 _1830 = vec3((_1817.x * _1849) / p.unproject.x, ((-_1817.y) * _1849) / p.unproject.y, _1849);
                        vec4 _1864 = vec4((vec4(_1830, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz + p.cameraDelta.xyz, 0.0) * spvWorkaroundRowMajor(p.prevWorldToView);
                        float _1865 = _1864.z;
                        if (_1865 <= p.prevProjection.z)
                        {
                            imageStore(uRejection, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
                        }
                        else
                        {
                            {
                                vec4 sampled_5 = texelFetch(_2346, _539, 0);
                                float nd = sampled_5.x;
                                if (nd <= 0.0)
                                {
                                    eSurf = 0.0;
                                }
                                else
                                {
                                    eSurf = max(0.0, abs((((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * nd)) * (p.unproject.w - p.unproject.z)))) - _1830.z));
                                }
                            }
                            {
                                vec4 sampled_6 = texelFetch(_2346, _572, 0);
                                float nd_1 = sampled_6.x;
                                if (!(nd_1 <= 0.0))
                                {
                                    eSurf = max(eSurf, abs((((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * nd_1)) * (p.unproject.w - p.unproject.z)))) - _1830.z));
                                }
                            }
                            {
                                vec4 sampled_7 = texelFetch(_2346, _604, 0);
                                float nd_2 = sampled_7.x;
                                if (!(nd_2 <= 0.0))
                                {
                                    eSurf = max(eSurf, abs((((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * nd_2)) * (p.unproject.w - p.unproject.z)))) - _1830.z));
                                }
                            }
                            {
                                vec4 sampled_8 = texelFetch(_2346, _636, 0);
                                float nd_3 = sampled_8.x;
                                if (!(nd_3 <= 0.0))
                                {
                                    eSurf = max(eSurf, abs((((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * nd_3)) * (p.unproject.w - p.unproject.z)))) - _1830.z));
                                }
                            }
                            float agreement;
                            {
                                vec4 sampled_9 = texelFetch(_2340, ivec3(clamp(_408 + ivec2(-1), ivec2(0), _337), 0).xy, 0);
                                float prevD = sampled_9.x;
                                if (prevD <= 0.0)
                                {
                                    agreement = 0.0;
                                }
                                else
                                {
                                    float _1952 = ((2.0 * p.prevProjection.z) * p.prevProjection.w) / ((p.prevProjection.w + p.prevProjection.z) - ((1.0 - (2.0 * prevD)) * (p.prevProjection.w - p.prevProjection.z)));
                                    agreement = max(0.0, clamp(2.0 - (abs(_1952 - _1865) / (max(6.0 * (_1952 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eSurf)), 0.0, 1.0));
                                }
                            }
                            {
                                vec4 sampled_10 = texelFetch(_2340, ivec3(clamp(_408 + ivec2(0, -1), ivec2(0), _337), 0).xy, 0);
                                float prevD_1 = sampled_10.x;
                                if (!(prevD_1 <= 0.0))
                                {
                                    float _1975 = ((2.0 * p.prevProjection.z) * p.prevProjection.w) / ((p.prevProjection.w + p.prevProjection.z) - ((1.0 - (2.0 * prevD_1)) * (p.prevProjection.w - p.prevProjection.z)));
                                    agreement = max(agreement, clamp(2.0 - (abs(_1975 - _1865) / (max(6.0 * (_1975 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eSurf)), 0.0, 1.0));
                                }
                            }
                            {
                                vec4 sampled_11 = texelFetch(_2340, ivec3(clamp(_408 + ivec2(1, -1), ivec2(0), _337), 0).xy, 0);
                                float prevD_2 = sampled_11.x;
                                if (!(prevD_2 <= 0.0))
                                {
                                    float _1998 = ((2.0 * p.prevProjection.z) * p.prevProjection.w) / ((p.prevProjection.w + p.prevProjection.z) - ((1.0 - (2.0 * prevD_2)) * (p.prevProjection.w - p.prevProjection.z)));
                                    agreement = max(agreement, clamp(2.0 - (abs(_1998 - _1865) / (max(6.0 * (_1998 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eSurf)), 0.0, 1.0));
                                }
                            }
                            {
                                vec4 sampled_12 = texelFetch(_2340, ivec3(clamp(_408 + ivec2(-1, 0), ivec2(0), _337), 0).xy, 0);
                                float prevD_3 = sampled_12.x;
                                if (!(prevD_3 <= 0.0))
                                {
                                    float _2021 = ((2.0 * p.prevProjection.z) * p.prevProjection.w) / ((p.prevProjection.w + p.prevProjection.z) - ((1.0 - (2.0 * prevD_3)) * (p.prevProjection.w - p.prevProjection.z)));
                                    agreement = max(agreement, clamp(2.0 - (abs(_2021 - _1865) / (max(6.0 * (_2021 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eSurf)), 0.0, 1.0));
                                }
                            }
                            {
                                vec4 sampled_13 = texelFetch(_2340, ivec3(clamp(_408, ivec2(0), _337), 0).xy, 0);
                                float prevD_4 = sampled_13.x;
                                if (!(prevD_4 <= 0.0))
                                {
                                    float _2044 = ((2.0 * p.prevProjection.z) * p.prevProjection.w) / ((p.prevProjection.w + p.prevProjection.z) - ((1.0 - (2.0 * prevD_4)) * (p.prevProjection.w - p.prevProjection.z)));
                                    agreement = max(agreement, clamp(2.0 - (abs(_2044 - _1865) / (max(6.0 * (_2044 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eSurf)), 0.0, 1.0));
                                }
                            }
                            {
                                vec4 sampled_14 = texelFetch(_2340, ivec3(clamp(_408 + ivec2(1, 0), ivec2(0), _337), 0).xy, 0);
                                float prevD_5 = sampled_14.x;
                                if (!(prevD_5 <= 0.0))
                                {
                                    float _2067 = ((2.0 * p.prevProjection.z) * p.prevProjection.w) / ((p.prevProjection.w + p.prevProjection.z) - ((1.0 - (2.0 * prevD_5)) * (p.prevProjection.w - p.prevProjection.z)));
                                    agreement = max(agreement, clamp(2.0 - (abs(_2067 - _1865) / (max(6.0 * (_2067 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eSurf)), 0.0, 1.0));
                                }
                            }
                            {
                                vec4 sampled_15 = texelFetch(_2340, ivec3(clamp(_408 + ivec2(-1, 1), ivec2(0), _337), 0).xy, 0);
                                float prevD_6 = sampled_15.x;
                                if (!(prevD_6 <= 0.0))
                                {
                                    float _2090 = ((2.0 * p.prevProjection.z) * p.prevProjection.w) / ((p.prevProjection.w + p.prevProjection.z) - ((1.0 - (2.0 * prevD_6)) * (p.prevProjection.w - p.prevProjection.z)));
                                    agreement = max(agreement, clamp(2.0 - (abs(_2090 - _1865) / (max(6.0 * (_2090 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eSurf)), 0.0, 1.0));
                                }
                            }
                            {
                                vec4 sampled_16 = texelFetch(_2340, ivec3(clamp(_408 + ivec2(0, 1), ivec2(0), _337), 0).xy, 0);
                                float prevD_7 = sampled_16.x;
                                if (!(prevD_7 <= 0.0))
                                {
                                    float _2113 = ((2.0 * p.prevProjection.z) * p.prevProjection.w) / ((p.prevProjection.w + p.prevProjection.z) - ((1.0 - (2.0 * prevD_7)) * (p.prevProjection.w - p.prevProjection.z)));
                                    agreement = max(agreement, clamp(2.0 - (abs(_2113 - _1865) / (max(6.0 * (_2113 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eSurf)), 0.0, 1.0));
                                }
                            }
                            {
                                vec4 sampled_17 = texelFetch(_2340, ivec3(clamp(_408 + ivec2(1), ivec2(0), _337), 0).xy, 0);
                                float prevD_8 = sampled_17.x;
                                if (!(prevD_8 <= 0.0))
                                {
                                    float _2136 = ((2.0 * p.prevProjection.z) * p.prevProjection.w) / ((p.prevProjection.w + p.prevProjection.z) - ((1.0 - (2.0 * prevD_8)) * (p.prevProjection.w - p.prevProjection.z)));
                                    agreement = max(agreement, clamp(2.0 - (abs(_2136 - _1865) / (max(6.0 * (_2136 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eSurf)), 0.0, 1.0));
                                }
                            }
                            ivec2 _2153 = _319 - ivec2(1);
                            vec2 _2159 = (prevRasterUv * p.resolution.xy) - vec2(0.5);
                            vec2 _2160 = floor(_2159);
                            vec2 _2161 = _2159 - _2160;
                            ivec2 _2162 = ivec2(_2160);
                            float _2163 = _2161.x;
                            float _2164 = 1.0 - _2163;
                            float _2165 = _2161.y;
                            float _2166 = 1.0 - _2165;
                            float _2167 = _2164 * _2166;
                            ivec2 _2168 = clamp(_2162, ivec2(0), _2153);
                            int _2170 = _319.x;
                            int _2173 = (_2168.y * _2170) + _2168.x;
                            float _2149;
                            if (uOccluder._member0[_2173] == 0u)
                            {
                                _2149 = _2167;
                            }
                            else
                            {
                                float _2179 = uintBitsToFloat(~uOccluder._member0[_2173]);
                                _2149 = _2167 * clamp(2.0 - ((_1865 - _2179) / (max(6.0 * (_2179 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eOcc)), 0.0, 1.0);
                            }
                            float _2192 = _2163 * _2166;
                            ivec2 _2194 = clamp(_2162 + ivec2(1, 0), ivec2(0), _2153);
                            int _2198 = (_2194.y * _2170) + _2194.x;
                            if (uOccluder._member0[_2198] == 0u)
                            {
                                _2149 += _2192;
                            }
                            else
                            {
                                float _2204 = uintBitsToFloat(~uOccluder._member0[_2198]);
                                _2149 += (_2192 * clamp(2.0 - ((_1865 - _2204) / (max(6.0 * (_2204 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eOcc)), 0.0, 1.0));
                            }
                            float _2221 = _2164 * _2165;
                            ivec2 _2223 = clamp(_2162 + ivec2(0, 1), ivec2(0), _2153);
                            int _2227 = (_2223.y * _2170) + _2223.x;
                            if (uOccluder._member0[_2227] == 0u)
                            {
                                _2149 += _2221;
                            }
                            else
                            {
                                float _2233 = uintBitsToFloat(~uOccluder._member0[_2227]);
                                _2149 += (_2221 * clamp(2.0 - ((_1865 - _2233) / (max(6.0 * (_2233 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eOcc)), 0.0, 1.0));
                            }
                            float _2250 = _2163 * _2165;
                            ivec2 _2252 = clamp(_2162 + ivec2(1), ivec2(0), _2153);
                            int _2256 = (_2252.y * _2170) + _2252.x;
                            if (uOccluder._member0[_2256] == 0u)
                            {
                                _2149 += _2250;
                            }
                            else
                            {
                                float _2262 = uintBitsToFloat(~uOccluder._member0[_2256]);
                                _2149 += (_2250 * clamp(2.0 - ((_1865 - _2262) / (max(6.0 * (_2262 / max((0.5 * p.resolution.y) * p.unproject.y, 9.9999999747524270787835121154785e-07)), 9.9999997473787516355514526367188e-05) + eOcc)), 0.0, 1.0));
                            }
                            imageStore(uRejection, ivec2(gl_GlobalInvocationID.xy), vec4(min(agreement, _2149), 0.0, 0.0, 0.0));
                        }
                    }
                }
            }
        }
    }
}

