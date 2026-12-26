#version 430
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

layout(binding = 0, std140) uniform Globals_std140
{
    vec4 uUnproject;
    vec4 uPrevUnproject;
    vec3 uViewToWorld0;
    vec3 uViewToWorld1;
    vec3 uViewToWorld2;
    vec3 uCameraToCache;
    vec3 uPrevWorldToView0;
    vec3 uPrevWorldToView1;
    vec3 uPrevWorldToView2;
    vec3 uPrevCameraToCache;
    vec3 uProbeWorldToView0;
    vec3 uProbeWorldToView1;
    vec3 uProbeWorldToView2;
    vec3 uProbeCameraToCache;
    int uScreenWidth;
    int uScreenHeight;
    int uHasHistory;
    int uMaxFrames;
    int uProbe;
    int uSceneDepth;
    int uSceneNormal;
    int uHistory;
    int uHistoryPosition;
    int uProbePosition;
    int uVelocity;
    int uProbeStep;
    int uProbeFrame;
    int uHasVelocity;
    int uUpsampleOnly;
} g;

layout(binding = 0, rgba16f) uniform restrict writeonly image2D uAccum;
layout(binding = 1, rgba16f) uniform restrict writeonly image2D uAccumPosition;
layout(binding = 1) uniform sampler2D _1876;
layout(binding = 2) uniform sampler2D _1878;
layout(binding = 0) uniform sampler2D _1881;
layout(binding = 5) uniform sampler2D _1884;
layout(binding = 6) uniform sampler2D _1886;
layout(binding = 4) uniform sampler2D _1889;
layout(binding = 3) uniform sampler2D _1892;

void main()
{
    {
        ivec2 _120 = ivec2(gl_GlobalInvocationID.xy);
        bool ownMotion;
        if (_120.x >= g.uScreenWidth)
        {
            ownMotion = true;
        }
        else
        {
            ownMotion = _120.y >= g.uScreenHeight;
        }
        if (!(ownMotion))
        {
            vec2 uv = (vec2(_120) + vec2(0.5)) / vec2(float(g.uScreenWidth), float(g.uScreenHeight));
            vec4 _1360 = texture(_1876, uv);
            float _1361 = _1360.x;
            if (_1361 <= 0.0)
            {
                imageStore(uAccum, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
                imageStore(uAccumPosition, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
            }
            else
            {
                float _1388 = ((2.0 * g.uUnproject.z) * g.uUnproject.w) / ((g.uUnproject.w + g.uUnproject.z) - ((1.0 - (2.0 * _1361)) * (g.uUnproject.w - g.uUnproject.z)));
                vec2 _1391 = (uv * 2.0) - vec2(1.0);
                vec3 _1403 = vec3((_1391.x * _1388) / g.uUnproject.x, ((-1.0) * (_1391.y * _1388)) / g.uUnproject.y, _1388);
                float _263 = _1403.z;
                vec3 world = ((g.uCameraToCache + (g.uViewToWorld0 * _1403.x)) + (g.uViewToWorld1 * _1403.y)) + (g.uViewToWorld2 * _263);
                vec4 _1409 = texture(_1878, uv);
                vec3 storedNormal = (_1409.xyz * 2.0) - vec3(1.0);
                float _287 = length(storedNormal);
                vec3 pixelNormal;
                if (_287 > 0.001000000047497451305389404296875)
                {
                    pixelNormal = storedNormal / vec3(_287);
                }
                else
                {
                    pixelNormal = vec3(0.0);
                }
                if (g.uUpsampleOnly != 0)
                {
                    vec3 _1412;
                    {
                        uvec2 _1444 = uvec2(textureSize(_1881, 0));
                        ivec2 _1451 = ivec2(int(_1444.x), int(_1444.y));
                        vec3 _1475 = ((g.uProbeWorldToView0 * (world.x - g.uProbeCameraToCache.x)) + (g.uProbeWorldToView1 * (world.y - g.uProbeCameraToCache.y))) + (g.uProbeWorldToView2 * (world.z - g.uProbeCameraToCache.z));
                        vec2 _1415;
                        if (_1475.z > g.uUnproject.z)
                        {
                            float _1847 = _1475.z;
                            _1415 = (vec2((_1475.x * g.uUnproject.x) / _1847, ((-1.0) * (_1475.y * g.uUnproject.y)) / _1847) * 0.5) + vec2(0.5);
                        }
                        else
                        {
                            _1415 = uv;
                        }
                        int _1501 = max(g.uProbeStep, 1);
                        vec2 _1508 = (((_1415 * vec2(float(g.uScreenWidth), float(g.uScreenHeight))) - vec2(max(ivec2(0), (ivec2(_1501 / 2, _1501 / 2) - ivec2(g.uProbeFrame & 1, (g.uProbeFrame >> 1) & 1))))) - vec2(0.5)) / vec2(float(max(g.uProbeStep, 1)));
                        vec2 _1509 = floor(_1508);
                        vec2 _1510 = _1508 - _1509;
                        bool _1512 = dot(pixelNormal, pixelNormal) > 0.5;
                        float _1416 = 3.3999999521443642490773241379936e+38;
                        vec3 _1419 = vec3(0.0);
                        int _1422 = 0;
                        vec3 _1420 = vec3(0.0);
                        float _1417 = 0.0;
                        vec3 _1421 = vec3(0.0);
                        float _1418 = 0.0;
                        float _1423;
                        float _1424;
                        float _1425;
                        float _1426;
                        float _1427;
                        float _1428;
                        float _1429;
                        vec3 _1430;
                        vec3 _1431;
                        vec3 _1432;
                        vec3 _1433;
                        int _1434;
                        bool _1435;
                        for (;;)
                        {
                            if (!(_1422 < 2))
                            {
                                break;
                            }
                            _1423 = _1416;
                            _1430 = _1419;
                            _1434 = 0;
                            _1431 = _1420;
                            _1424 = _1417;
                            _1432 = _1421;
                            _1425 = _1418;
                            for (;;)
                            {
                                bool _1529_ladder_break = false;
                                {
                                    if (!(_1434 < 2))
                                    {
                                        _1529_ladder_break = true;
                                    }
                                    else
                                    {
                                        ivec2 _1539 = ivec2(_1509) + ivec2(_1434, _1422);
                                        if (any(lessThan(_1539, ivec2(0))))
                                        {
                                            _1435 = true;
                                        }
                                        else
                                        {
                                            _1435 = any(greaterThanEqual(_1539, _1451));
                                        }
                                        if (!(_1435))
                                        {
                                            ivec2 _1551 = ivec3(_1539, 0).xy;
                                            vec4 _1553 = texelFetch(_1884, _1551, 0);
                                            if (!(_1553.w <= 0.0))
                                            {
                                                vec3 _1562 = (_1553.xyz + g.uProbeCameraToCache) - world;
                                                if (_1512)
                                                {
                                                    _1429 = abs(dot(_1562, pixelNormal));
                                                }
                                                else
                                                {
                                                    _1429 = length(_1562);
                                                }
                                                float _1571 = _1429 / max(_263, 0.001000000047497451305389404296875);
                                                float _1572 = _1571 * _1571;
                                                if (_1434 == 0)
                                                {
                                                    _1426 = 1.0 - _1510.x;
                                                }
                                                else
                                                {
                                                    _1426 = _1510.x;
                                                }
                                                if (_1422 == 0)
                                                {
                                                    _1427 = 1.0 - _1510.y;
                                                }
                                                else
                                                {
                                                    _1427 = _1510.y;
                                                }
                                                float _1591 = _1426 * _1427;
                                                vec3 _1595 = texelFetch(_1881, _1551, 0).xyz;
                                                float _1598 = _1591 * exp2((-200000.0) * _1572);
                                                float _1601 = _1591 * exp2((-20000.0) * _1572);
                                                float _1612 = dot(_1562, _1562);
                                                if (_1612 < _1423)
                                                {
                                                    _1428 = _1612;
                                                    _1433 = _1595;
                                                }
                                                else
                                                {
                                                    _1428 = _1423;
                                                    _1433 = _1430;
                                                }
                                                _1423 = _1428;
                                                _1430 = _1433;
                                                _1431 += (_1595 * _1598);
                                                _1424 += _1598;
                                                _1432 += (_1595 * _1601);
                                                _1425 += _1601;
                                            }
                                        }
                                    }
                                }
                                if (_1529_ladder_break)
                                {
                                    break;
                                }
                                _1434++;
                                continue;
                            }
                            _1416 = _1423;
                            _1419 = _1430;
                            _1422++;
                            _1420 = _1431;
                            _1417 = _1424;
                            _1421 = _1432;
                            _1418 = _1425;
                            continue;
                        }
                        int _1436 = 0;
                        _1423 = 0.0;
                        for (;;)
                        {
                            if (!(_1436 < 4))
                            {
                                break;
                            }
                            if ((_1436 & 1) == 0)
                            {
                                _1416 = 1.0 - _1510.x;
                            }
                            else
                            {
                                _1416 = _1510.x;
                            }
                            if ((_1436 >> 1) == 0)
                            {
                                _1418 = 1.0 - _1510.y;
                            }
                            else
                            {
                                _1418 = _1510.y;
                            }
                            _1436++;
                            _1423 += (_1416 * _1418);
                            continue;
                        }
                        if (_1417 > (0.60000002384185791015625 * _1423))
                        {
                            _1412 = _1420 / vec3(_1417);
                        }
                        else
                        {
                            float _1687 = max(_263, 0.001000000047497451305389404296875);
                            _1422 = -1;
                            _1430 = vec3(0.0);
                            _1424 = 0.0;
                            _1431 = vec3(0.0);
                            _1425 = 0.0;
                            _1432 = vec3(0.0);
                            _1426 = 0.0;
                            for (;;)
                            {
                                if (!(_1422 <= 2))
                                {
                                    break;
                                }
                                _1434 = -1;
                                _1433 = _1430;
                                _1427 = _1424;
                                vec3 _1438 = _1431;
                                _1428 = _1425;
                                vec3 _1439 = _1432;
                                float _1437 = _1426;
                                for (;;)
                                {
                                    bool _1704_ladder_break = false;
                                    {
                                        if (!(_1434 <= 2))
                                        {
                                            _1704_ladder_break = true;
                                        }
                                        else
                                        {
                                            ivec2 _1714 = ivec2(_1509) + ivec2(_1434, _1422);
                                            if (any(lessThan(_1714, ivec2(0))))
                                            {
                                                _1435 = true;
                                            }
                                            else
                                            {
                                                _1435 = any(greaterThanEqual(_1714, _1451));
                                            }
                                            if (!(_1435))
                                            {
                                                ivec2 _1726 = ivec3(_1714, 0).xy;
                                                vec4 _1728 = texelFetch(_1884, _1726, 0);
                                                if (!(_1728.w <= 0.0))
                                                {
                                                    vec3 _1737 = (_1728.xyz + g.uProbeCameraToCache) - world;
                                                    if (_1512)
                                                    {
                                                        _1429 = abs(dot(_1737, pixelNormal));
                                                    }
                                                    else
                                                    {
                                                        _1429 = length(_1737);
                                                    }
                                                    float _1745 = _1429 / _1687;
                                                    vec2 _1752 = abs(vec2(float(_1434), float(_1422)) - _1510);
                                                    float _1761 = max(1.0 - (_1752.x * 0.5), 0.0) * max(1.0 - (_1752.y * 0.5), 0.0);
                                                    vec3 _1765 = texelFetch(_1881, _1726, 0).xyz;
                                                    float _1769 = _1761 * exp2(((-200000.0) * _1745) * _1745);
                                                    float _1778 = _1761 * exp2(((-20000.0) * _1745) * _1745);
                                                    float _1785 = length(_1737) / _1687;
                                                    float _1789 = _1761 / (1.0 + ((_1785 * _1785) * 400.0));
                                                    _1433 += (_1765 * _1769);
                                                    _1427 += _1769;
                                                    _1438 += (_1765 * _1778);
                                                    _1428 += _1778;
                                                    _1439 += (_1765 * _1789);
                                                    _1437 += _1789;
                                                }
                                            }
                                        }
                                    }
                                    if (_1704_ladder_break)
                                    {
                                        break;
                                    }
                                    _1434++;
                                    continue;
                                }
                                _1422++;
                                _1430 = _1433;
                                _1424 = _1427;
                                _1431 = _1438;
                                _1425 = _1428;
                                _1432 = _1439;
                                _1426 = _1437;
                                continue;
                            }
                            if (_1424 > 9.9999997473787516355514526367188e-05)
                            {
                                _1412 = _1430 / vec3(_1424);
                            }
                            else
                            {
                                if (_1425 > 9.9999997473787516355514526367188e-05)
                                {
                                    _1412 = _1431 / vec3(_1425);
                                }
                                else
                                {
                                    if (_1426 > 9.9999999747524270787835121154785e-07)
                                    {
                                        _1419 = _1432 / vec3(_1426);
                                    }
                                    _1412 = _1419;
                                }
                            }
                        }
                    }
                    imageStore(uAccum, ivec2(gl_GlobalInvocationID.xy), vec4(_1412, 1.0));
                }
                else
                {
                    vec3 current = texelFetch(_1881, ivec3(_120, 0).xy, 0).xyz;
                    int _966 = max(g.uProbeStep, 2);
                    ivec2 _971 = ivec2(g.uScreenWidth - 1, g.uScreenHeight - 1);
                    int s = 0;
                    vec3 m1 = current;
                    vec3 m2 = current * current;
                    float samples = 1.0;
                    ivec2 off;
                    for (;;)
                    {
                        if (!(s < 4))
                        {
                            break;
                        }
                        if (s == 0)
                        {
                            off = ivec2(_966, 0);
                        }
                        else
                        {
                            if (s == 1)
                            {
                                off = ivec2(-_966, 0);
                            }
                            else
                            {
                                if (s == 2)
                                {
                                    off = ivec2(0, _966);
                                }
                                else
                                {
                                    off = ivec2(0, -_966);
                                }
                            }
                        }
                        vec4 sampled = texelFetch(_1881, ivec3(clamp(_120 + off, ivec2(0), _971), 0).xy, 0);
                        vec3 _1013 = sampled.xyz;
                        s++;
                        m1 += _1013;
                        m2 += (_1013 * _1013);
                        samples += sampled.w;
                        continue;
                    }
                    float _1033 = samples;
                    vec3 mean = m1 / vec3(_1033);
                    vec3 _1049 = max(sqrt(max((m2 / vec3(_1033)) - (mean * mean), vec3(0.0))) * 1.5, mean * 0.119999997317790985107421875);
                    vec3 accumulated;
                    float frames;
                    if (g.uHasHistory != 0)
                    {
                        vec3 prevView = ((g.uPrevWorldToView0 * (world.x - g.uPrevCameraToCache.x)) + (g.uPrevWorldToView1 * (world.y - g.uPrevCameraToCache.y))) + (g.uPrevWorldToView2 * (world.z - g.uPrevCameraToCache.z));
                        float _1085 = prevView.z;
                        if (_1085 > 0.0)
                        {
                            vec2 prevUv_1 = (vec2((prevView.x * g.uPrevUnproject.x) / _1085, ((-1.0) * (prevView.y * g.uPrevUnproject.y)) / _1085) * 0.5) + vec2(0.5);
                            vec2 prevUv;
                            if (g.uHasVelocity != 0)
                            {
                                vec2 motion = textureLod(_1886, uv, 0.0).xy;
                                vec2 apart = (motion - (uv - prevUv_1)) * vec2(float(g.uScreenWidth), float(g.uScreenHeight));
                                bool _1126 = dot(apart, apart) > 2.25;
                                if (_1126)
                                {
                                    prevUv = uv - motion;
                                }
                                else
                                {
                                    prevUv = prevUv_1;
                                }
                                ownMotion = _1126;
                            }
                            else
                            {
                                prevUv = prevUv_1;
                                ownMotion = false;
                            }
                            bool _27;
                            if (all(greaterThanEqual(prevUv, vec2(0.0))))
                            {
                                _27 = all(lessThanEqual(prevUv, vec2(1.0)));
                            }
                            else
                            {
                                _27 = false;
                            }
                            if (_27)
                            {
                                vec2 sizeF = vec2(float(g.uScreenWidth), float(g.uScreenHeight));
                                vec2 tc = (prevUv * sizeF) - vec2(0.5);
                                vec2 _1164 = floor(tc);
                                vec2 _1165 = tc - _1164;
                                float _1173 = (2.0 * _263) / (g.uUnproject.y * float(g.uScreenHeight));
                                int t = 0;
                                vec3 historySum = vec3(0.0);
                                float frameSum = 0.0;
                                float weightSum = 0.0;
                                bool _32;
                                for (;;)
                                {
                                    bool _78_ladder_break = false;
                                    {
                                        if (!(t < 4))
                                        {
                                            _78_ladder_break = true;
                                        }
                                        else
                                        {
                                            int _1183 = t & 1;
                                            int _1185 = t >> 1;
                                            ivec2 tap = ivec2(_1164) + ivec2(_1183, _1185);
                                            if (any(lessThan(tap, ivec2(0))))
                                            {
                                                _27 = true;
                                            }
                                            else
                                            {
                                                _27 = any(greaterThanEqual(tap, ivec2(g.uScreenWidth, g.uScreenHeight)));
                                            }
                                            if (!(_27))
                                            {
                                                ivec2 _1205 = ivec3(tap, 0).xy;
                                                vec4 sampled_1 = texelFetch(_1889, _1205, 0);
                                                if (!(sampled_1.w <= 0.0))
                                                {
                                                    if (!ownMotion)
                                                    {
                                                        _32 = abs(dot((sampled_1.xyz + g.uPrevCameraToCache) - world, pixelNormal)) > max(0.0199999995529651641845703125, 4.0 * _1173);
                                                    }
                                                    else
                                                    {
                                                        _32 = false;
                                                    }
                                                    if (!(_32))
                                                    {
                                                        if (_1183 == 0)
                                                        {
                                                            samples = 1.0 - _1165.x;
                                                        }
                                                        else
                                                        {
                                                            samples = _1165.x;
                                                        }
                                                        if (_1185 == 0)
                                                        {
                                                            frames = 1.0 - _1165.y;
                                                        }
                                                        else
                                                        {
                                                            frames = _1165.y;
                                                        }
                                                        float w = samples * frames;
                                                        vec4 sampled_2 = texelFetch(_1892, _1205, 0);
                                                        historySum += (sampled_2.xyz * w);
                                                        frameSum += (sampled_2.w * w);
                                                        weightSum += w;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    if (_78_ladder_break)
                                    {
                                        break;
                                    }
                                    t++;
                                    continue;
                                }
                                if (weightSum > 0.00999999977648258209228515625)
                                {
                                    float _1291 = frameSum / weightSum;
                                    float _1312 = min(_1291 + 1.0, mix(float(g.uMaxFrames), min(3.0, float(g.uMaxFrames)), smoothstep(0.5, float(_966), length((prevUv - uv) * sizeF))));
                                    accumulated = mix(clamp(vec4(historySum / vec3(weightSum), _1291).xyz, mean - _1049, mean + _1049), current, vec3(1.0 / (1.0 + _1312)));
                                    frames = _1312;
                                }
                                else
                                {
                                    accumulated = current;
                                    frames = 0.0;
                                }
                            }
                            else
                            {
                                accumulated = current;
                                frames = 0.0;
                            }
                        }
                        else
                        {
                            accumulated = current;
                            frames = 0.0;
                        }
                    }
                    else
                    {
                        accumulated = current;
                        frames = 0.0;
                    }
                    imageStore(uAccum, ivec2(gl_GlobalInvocationID.xy), vec4(accumulated, frames));
                    imageStore(uAccumPosition, ivec2(gl_GlobalInvocationID.xy), vec4(world - g.uCameraToCache, 1.0));
                }
            }
        }
    }
}

