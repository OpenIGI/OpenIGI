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
} g;

layout(binding = 0, rgba16f) uniform restrict writeonly image2D uAccum;
layout(binding = 1, rgba16f) uniform restrict writeonly image2D uAccumPosition;
layout(binding = 1) uniform sampler2D _2408;
layout(binding = 2) uniform sampler2D _2410;
layout(binding = 0) uniform sampler2D _2413;
layout(binding = 5) uniform sampler2D _2416;
layout(binding = 6) uniform sampler2D _2418;
layout(binding = 4) uniform sampler2D _2421;
layout(binding = 3) uniform sampler2D _2424;

void main()
{
    {
        ivec2 _121 = ivec2(gl_GlobalInvocationID.xy);
        bool ownMotion;
        if (_121.x >= g.uScreenWidth)
        {
            ownMotion = true;
        }
        else
        {
            ownMotion = _121.y >= g.uScreenHeight;
        }
        if (!(ownMotion))
        {
            vec2 uv = (vec2(_121) + vec2(0.5)) / vec2(float(g.uScreenWidth), float(g.uScreenHeight));
            vec4 _1378 = texture(_2408, uv);
            float _1379 = _1378.x;
            if (_1379 <= 0.0)
            {
                imageStore(uAccum, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
                imageStore(uAccumPosition, ivec2(gl_GlobalInvocationID.xy), vec4(0.0));
            }
            else
            {
                float _1406 = ((2.0 * g.uUnproject.z) * g.uUnproject.w) / ((g.uUnproject.w + g.uUnproject.z) - ((1.0 - (2.0 * _1379)) * (g.uUnproject.w - g.uUnproject.z)));
                vec2 _1409 = (uv * 2.0) - vec2(1.0);
                vec3 _1421 = vec3((_1409.x * _1406) / g.uUnproject.x, ((-1.0) * (_1409.y * _1406)) / g.uUnproject.y, _1406);
                float _264 = _1421.z;
                vec3 world = ((g.uCameraToCache + (g.uViewToWorld0 * _1421.x)) + (g.uViewToWorld1 * _1421.y)) + (g.uViewToWorld2 * _264);
                vec4 _1427 = texture(_2410, uv);
                vec3 storedNormal = (_1427.xyz * 2.0) - vec3(1.0);
                float _288 = length(storedNormal);
                vec3 pixelNormal;
                if (_288 > 0.001000000047497451305389404296875)
                {
                    pixelNormal = storedNormal / vec3(_288);
                }
                else
                {
                    pixelNormal = vec3(0.0);
                }
                vec3 _1430;
                {
                    uvec2 _1462 = uvec2(textureSize(_2413, 0));
                    ivec2 _1469 = ivec2(int(_1462.x), int(_1462.y));
                    vec3 _1493 = ((g.uProbeWorldToView0 * (world.x - g.uProbeCameraToCache.x)) + (g.uProbeWorldToView1 * (world.y - g.uProbeCameraToCache.y))) + (g.uProbeWorldToView2 * (world.z - g.uProbeCameraToCache.z));
                    vec2 _1433;
                    if (_1493.z > g.uUnproject.z)
                    {
                        float _1865 = _1493.z;
                        _1433 = (vec2((_1493.x * g.uUnproject.x) / _1865, ((-1.0) * (_1493.y * g.uUnproject.y)) / _1865) * 0.5) + vec2(0.5);
                    }
                    else
                    {
                        _1433 = uv;
                    }
                    int _1519 = max(g.uProbeStep, 1);
                    vec2 _1526 = (((_1433 * vec2(float(g.uScreenWidth), float(g.uScreenHeight))) - vec2(max(ivec2(0), (ivec2(_1519 / 2, _1519 / 2) - ivec2(g.uProbeFrame & 1, (g.uProbeFrame >> 1) & 1))))) - vec2(0.5)) / vec2(float(max(g.uProbeStep, 1)));
                    vec2 _1527 = floor(_1526);
                    vec2 _1528 = _1526 - _1527;
                    bool _1530 = dot(pixelNormal, pixelNormal) > 0.5;
                    float _1434 = 3.3999999521443642490773241379936e+38;
                    vec3 _1437 = vec3(0.0);
                    int _1440 = 0;
                    vec3 _1438 = vec3(0.0);
                    float _1435 = 0.0;
                    vec3 _1439 = vec3(0.0);
                    float _1436 = 0.0;
                    float _1441;
                    float _1442;
                    float _1443;
                    float _1444;
                    float _1445;
                    float _1446;
                    float _1447;
                    vec3 _1448;
                    vec3 _1449;
                    vec3 _1450;
                    vec3 _1451;
                    int _1452;
                    bool _1453;
                    for (;;)
                    {
                        if (!(_1440 < 2))
                        {
                            break;
                        }
                        _1441 = _1434;
                        _1448 = _1437;
                        _1452 = 0;
                        _1449 = _1438;
                        _1442 = _1435;
                        _1450 = _1439;
                        _1443 = _1436;
                        for (;;)
                        {
                            bool _1547_ladder_break = false;
                            {
                                if (!(_1452 < 2))
                                {
                                    _1547_ladder_break = true;
                                }
                                else
                                {
                                    ivec2 _1557 = ivec2(_1527) + ivec2(_1452, _1440);
                                    if (any(lessThan(_1557, ivec2(0))))
                                    {
                                        _1453 = true;
                                    }
                                    else
                                    {
                                        _1453 = any(greaterThanEqual(_1557, _1469));
                                    }
                                    if (!(_1453))
                                    {
                                        ivec2 _1569 = ivec3(_1557, 0).xy;
                                        vec4 _1571 = texelFetch(_2416, _1569, 0);
                                        if (!(_1571.w <= 0.0))
                                        {
                                            vec3 _1580 = (_1571.xyz + g.uProbeCameraToCache) - world;
                                            if (_1530)
                                            {
                                                _1447 = abs(dot(_1580, pixelNormal));
                                            }
                                            else
                                            {
                                                _1447 = length(_1580);
                                            }
                                            float _1589 = _1447 / max(_264, 0.001000000047497451305389404296875);
                                            float _1590 = _1589 * _1589;
                                            if (_1452 == 0)
                                            {
                                                _1444 = 1.0 - _1528.x;
                                            }
                                            else
                                            {
                                                _1444 = _1528.x;
                                            }
                                            if (_1440 == 0)
                                            {
                                                _1445 = 1.0 - _1528.y;
                                            }
                                            else
                                            {
                                                _1445 = _1528.y;
                                            }
                                            float _1609 = _1444 * _1445;
                                            vec3 _1613 = texelFetch(_2413, _1569, 0).xyz;
                                            float _1616 = _1609 * exp2((-200000.0) * _1590);
                                            float _1619 = _1609 * exp2((-20000.0) * _1590);
                                            float _1630 = dot(_1580, _1580);
                                            if (_1630 < _1441)
                                            {
                                                _1446 = _1630;
                                                _1451 = _1613;
                                            }
                                            else
                                            {
                                                _1446 = _1441;
                                                _1451 = _1448;
                                            }
                                            _1441 = _1446;
                                            _1448 = _1451;
                                            _1449 += (_1613 * _1616);
                                            _1442 += _1616;
                                            _1450 += (_1613 * _1619);
                                            _1443 += _1619;
                                        }
                                    }
                                }
                            }
                            if (_1547_ladder_break)
                            {
                                break;
                            }
                            _1452++;
                            continue;
                        }
                        _1434 = _1441;
                        _1437 = _1448;
                        _1440++;
                        _1438 = _1449;
                        _1435 = _1442;
                        _1439 = _1450;
                        _1436 = _1443;
                        continue;
                    }
                    int _1454 = 0;
                    _1441 = 0.0;
                    for (;;)
                    {
                        if (!(_1454 < 4))
                        {
                            break;
                        }
                        if ((_1454 & 1) == 0)
                        {
                            _1434 = 1.0 - _1528.x;
                        }
                        else
                        {
                            _1434 = _1528.x;
                        }
                        if ((_1454 >> 1) == 0)
                        {
                            _1436 = 1.0 - _1528.y;
                        }
                        else
                        {
                            _1436 = _1528.y;
                        }
                        _1454++;
                        _1441 += (_1434 * _1436);
                        continue;
                    }
                    if (_1435 > (0.60000002384185791015625 * _1441))
                    {
                        _1430 = _1438 / vec3(_1435);
                    }
                    else
                    {
                        float _1705 = max(_264, 0.001000000047497451305389404296875);
                        _1440 = -1;
                        _1448 = vec3(0.0);
                        _1442 = 0.0;
                        _1449 = vec3(0.0);
                        _1443 = 0.0;
                        _1450 = vec3(0.0);
                        _1444 = 0.0;
                        for (;;)
                        {
                            if (!(_1440 <= 2))
                            {
                                break;
                            }
                            _1452 = -1;
                            _1451 = _1448;
                            _1445 = _1442;
                            vec3 _1456 = _1449;
                            _1446 = _1443;
                            vec3 _1457 = _1450;
                            float _1455 = _1444;
                            for (;;)
                            {
                                bool _1722_ladder_break = false;
                                {
                                    if (!(_1452 <= 2))
                                    {
                                        _1722_ladder_break = true;
                                    }
                                    else
                                    {
                                        ivec2 _1732 = ivec2(_1527) + ivec2(_1452, _1440);
                                        if (any(lessThan(_1732, ivec2(0))))
                                        {
                                            _1453 = true;
                                        }
                                        else
                                        {
                                            _1453 = any(greaterThanEqual(_1732, _1469));
                                        }
                                        if (!(_1453))
                                        {
                                            ivec2 _1744 = ivec3(_1732, 0).xy;
                                            vec4 _1746 = texelFetch(_2416, _1744, 0);
                                            if (!(_1746.w <= 0.0))
                                            {
                                                vec3 _1755 = (_1746.xyz + g.uProbeCameraToCache) - world;
                                                if (_1530)
                                                {
                                                    _1447 = abs(dot(_1755, pixelNormal));
                                                }
                                                else
                                                {
                                                    _1447 = length(_1755);
                                                }
                                                float _1763 = _1447 / _1705;
                                                vec2 _1770 = abs(vec2(float(_1452), float(_1440)) - _1528);
                                                float _1779 = max(1.0 - (_1770.x * 0.5), 0.0) * max(1.0 - (_1770.y * 0.5), 0.0);
                                                vec3 _1783 = texelFetch(_2413, _1744, 0).xyz;
                                                float _1787 = _1779 * exp2(((-200000.0) * _1763) * _1763);
                                                float _1796 = _1779 * exp2(((-20000.0) * _1763) * _1763);
                                                float _1803 = length(_1755) / _1705;
                                                float _1807 = _1779 / (1.0 + ((_1803 * _1803) * 400.0));
                                                _1451 += (_1783 * _1787);
                                                _1445 += _1787;
                                                _1456 += (_1783 * _1796);
                                                _1446 += _1796;
                                                _1457 += (_1783 * _1807);
                                                _1455 += _1807;
                                            }
                                        }
                                    }
                                }
                                if (_1722_ladder_break)
                                {
                                    break;
                                }
                                _1452++;
                                continue;
                            }
                            _1440++;
                            _1448 = _1451;
                            _1442 = _1445;
                            _1449 = _1456;
                            _1443 = _1446;
                            _1450 = _1457;
                            _1444 = _1455;
                            continue;
                        }
                        if (_1442 > 9.9999997473787516355514526367188e-05)
                        {
                            _1430 = _1448 / vec3(_1442);
                        }
                        else
                        {
                            if (_1443 > 9.9999997473787516355514526367188e-05)
                            {
                                _1430 = _1449 / vec3(_1443);
                            }
                            else
                            {
                                if (_1444 > 9.9999999747524270787835121154785e-07)
                                {
                                    _1437 = _1450 / vec3(_1444);
                                }
                                _1430 = _1437;
                            }
                        }
                    }
                }
                vec2 _954 = vec2(1.0) / vec2(float(g.uScreenWidth), float(g.uScreenHeight));
                float probeSpan = float(max(g.uProbeStep, 2));
                int s = 0;
                vec3 m1 = _1430;
                vec3 m2 = _1430 * _1430;
                float samples = 1.0;
                vec3 historySum;
                vec2 prevUv;
                vec3 _1944;
                vec2 _1947;
                float _1955;
                float _1956;
                float _1957;
                float _1958;
                float _1959;
                float _1960;
                float _1961;
                vec3 _1962;
                vec3 _1963;
                vec3 _1964;
                vec3 _1965;
                int _1966;
                bool _1967;
                for (;;)
                {
                    bool _42_ladder_break = false;
                    {
                        if (!(s < 4))
                        {
                            _42_ladder_break = true;
                        }
                        else
                        {
                            if (s == 0)
                            {
                                prevUv = vec2(1.0, 0.0);
                            }
                            else
                            {
                                if (s == 1)
                                {
                                    prevUv = vec2(-1.0, 0.0);
                                }
                                else
                                {
                                    if (s == 2)
                                    {
                                        prevUv = vec2(0.0, 1.0);
                                    }
                                    else
                                    {
                                        prevUv = vec2(0.0, -1.0);
                                    }
                                }
                            }
                            vec2 _994 = clamp(uv + ((prevUv * _954) * probeSpan), vec2(0.0), vec2(1.0));
                            vec4 _1893 = texture(_2408, _994);
                            float _1894 = _1893.x;
                            if (!(_1894 <= 0.0))
                            {
                                float _1921 = ((2.0 * g.uUnproject.z) * g.uUnproject.w) / ((g.uUnproject.w + g.uUnproject.z) - ((1.0 - (2.0 * _1894)) * (g.uUnproject.w - g.uUnproject.z)));
                                vec2 _1924 = (_994 * 2.0) - vec2(1.0);
                                vec3 _1936 = vec3((_1924.x * _1921) / g.uUnproject.x, ((-1.0) * (_1924.y * _1921)) / g.uUnproject.y, _1921);
                                vec3 nWorld = ((g.uCameraToCache + (g.uViewToWorld0 * _1936.x)) + (g.uViewToWorld1 * _1936.y)) + (g.uViewToWorld2 * _1936.z);
                                vec4 _1941 = texture(_2410, _994);
                                vec3 nNormal = (_1941.xyz * 2.0) - vec3(1.0);
                                float _1022 = length(nNormal);
                                if (_1022 > 0.001000000047497451305389404296875)
                                {
                                    historySum = nNormal / vec3(_1022);
                                }
                                else
                                {
                                    historySum = vec3(0.0);
                                }
                                {
                                    uvec2 _1976 = uvec2(textureSize(_2413, 0));
                                    ivec2 _1983 = ivec2(int(_1976.x), int(_1976.y));
                                    vec3 _2007 = ((g.uProbeWorldToView0 * (nWorld.x - g.uProbeCameraToCache.x)) + (g.uProbeWorldToView1 * (nWorld.y - g.uProbeCameraToCache.y))) + (g.uProbeWorldToView2 * (nWorld.z - g.uProbeCameraToCache.z));
                                    if (_2007.z > g.uUnproject.z)
                                    {
                                        float _2379 = _2007.z;
                                        _1947 = (vec2((_2007.x * g.uUnproject.x) / _2379, ((-1.0) * (_2007.y * g.uUnproject.y)) / _2379) * 0.5) + vec2(0.5);
                                    }
                                    else
                                    {
                                        _1947 = _994;
                                    }
                                    int _2033 = max(g.uProbeStep, 1);
                                    vec2 _2040 = (((_1947 * vec2(float(g.uScreenWidth), float(g.uScreenHeight))) - vec2(max(ivec2(0), (ivec2(_2033 / 2, _2033 / 2) - ivec2(g.uProbeFrame & 1, (g.uProbeFrame >> 1) & 1))))) - vec2(0.5)) / vec2(float(max(g.uProbeStep, 1)));
                                    vec2 _2041 = floor(_2040);
                                    vec2 _2042 = _2040 - _2041;
                                    bool _2044 = dot(historySum, historySum) > 0.5;
                                    float _1948 = 3.3999999521443642490773241379936e+38;
                                    vec3 _1951 = vec3(0.0);
                                    int _1954 = 0;
                                    vec3 _1952 = vec3(0.0);
                                    float _1949 = 0.0;
                                    vec3 _1953 = vec3(0.0);
                                    float _1950 = 0.0;
                                    for (;;)
                                    {
                                        if (!(_1954 < 2))
                                        {
                                            break;
                                        }
                                        _1955 = _1948;
                                        _1962 = _1951;
                                        _1966 = 0;
                                        _1963 = _1952;
                                        _1956 = _1949;
                                        _1964 = _1953;
                                        _1957 = _1950;
                                        for (;;)
                                        {
                                            bool _2061_ladder_break = false;
                                            {
                                                if (!(_1966 < 2))
                                                {
                                                    _2061_ladder_break = true;
                                                }
                                                else
                                                {
                                                    ivec2 _2071 = ivec2(_2041) + ivec2(_1966, _1954);
                                                    if (any(lessThan(_2071, ivec2(0))))
                                                    {
                                                        _1967 = true;
                                                    }
                                                    else
                                                    {
                                                        _1967 = any(greaterThanEqual(_2071, _1983));
                                                    }
                                                    if (!(_1967))
                                                    {
                                                        ivec2 _2083 = ivec3(_2071, 0).xy;
                                                        vec4 _2085 = texelFetch(_2416, _2083, 0);
                                                        if (!(_2085.w <= 0.0))
                                                        {
                                                            vec3 _2094 = (_2085.xyz + g.uProbeCameraToCache) - nWorld;
                                                            if (_2044)
                                                            {
                                                                _1961 = abs(dot(_2094, historySum));
                                                            }
                                                            else
                                                            {
                                                                _1961 = length(_2094);
                                                            }
                                                            float _2103 = _1961 / max(_1936.z, 0.001000000047497451305389404296875);
                                                            float _2104 = _2103 * _2103;
                                                            if (_1966 == 0)
                                                            {
                                                                _1958 = 1.0 - _2042.x;
                                                            }
                                                            else
                                                            {
                                                                _1958 = _2042.x;
                                                            }
                                                            if (_1954 == 0)
                                                            {
                                                                _1959 = 1.0 - _2042.y;
                                                            }
                                                            else
                                                            {
                                                                _1959 = _2042.y;
                                                            }
                                                            float _2123 = _1958 * _1959;
                                                            vec3 _2127 = texelFetch(_2413, _2083, 0).xyz;
                                                            float _2130 = _2123 * exp2((-200000.0) * _2104);
                                                            float _2133 = _2123 * exp2((-20000.0) * _2104);
                                                            float _2144 = dot(_2094, _2094);
                                                            if (_2144 < _1955)
                                                            {
                                                                _1960 = _2144;
                                                                _1965 = _2127;
                                                            }
                                                            else
                                                            {
                                                                _1960 = _1955;
                                                                _1965 = _1962;
                                                            }
                                                            _1955 = _1960;
                                                            _1962 = _1965;
                                                            _1963 += (_2127 * _2130);
                                                            _1956 += _2130;
                                                            _1964 += (_2127 * _2133);
                                                            _1957 += _2133;
                                                        }
                                                    }
                                                }
                                            }
                                            if (_2061_ladder_break)
                                            {
                                                break;
                                            }
                                            _1966++;
                                            continue;
                                        }
                                        _1948 = _1955;
                                        _1951 = _1962;
                                        _1954++;
                                        _1952 = _1963;
                                        _1949 = _1956;
                                        _1953 = _1964;
                                        _1950 = _1957;
                                        continue;
                                    }
                                    int _1968 = 0;
                                    _1955 = 0.0;
                                    for (;;)
                                    {
                                        if (!(_1968 < 4))
                                        {
                                            break;
                                        }
                                        if ((_1968 & 1) == 0)
                                        {
                                            _1948 = 1.0 - _2042.x;
                                        }
                                        else
                                        {
                                            _1948 = _2042.x;
                                        }
                                        if ((_1968 >> 1) == 0)
                                        {
                                            _1950 = 1.0 - _2042.y;
                                        }
                                        else
                                        {
                                            _1950 = _2042.y;
                                        }
                                        _1968++;
                                        _1955 += (_1948 * _1950);
                                        continue;
                                    }
                                    if (_1949 > (0.60000002384185791015625 * _1955))
                                    {
                                        _1944 = _1952 / vec3(_1949);
                                    }
                                    else
                                    {
                                        float _2219 = max(_1936.z, 0.001000000047497451305389404296875);
                                        _1954 = -1;
                                        _1962 = vec3(0.0);
                                        _1956 = 0.0;
                                        _1963 = vec3(0.0);
                                        _1957 = 0.0;
                                        _1964 = vec3(0.0);
                                        _1958 = 0.0;
                                        for (;;)
                                        {
                                            if (!(_1954 <= 2))
                                            {
                                                break;
                                            }
                                            _1966 = -1;
                                            _1965 = _1962;
                                            _1959 = _1956;
                                            vec3 _1970 = _1963;
                                            _1960 = _1957;
                                            vec3 _1971 = _1964;
                                            float _1969 = _1958;
                                            for (;;)
                                            {
                                                bool _2236_ladder_break = false;
                                                {
                                                    if (!(_1966 <= 2))
                                                    {
                                                        _2236_ladder_break = true;
                                                    }
                                                    else
                                                    {
                                                        ivec2 _2246 = ivec2(_2041) + ivec2(_1966, _1954);
                                                        if (any(lessThan(_2246, ivec2(0))))
                                                        {
                                                            _1967 = true;
                                                        }
                                                        else
                                                        {
                                                            _1967 = any(greaterThanEqual(_2246, _1983));
                                                        }
                                                        if (!(_1967))
                                                        {
                                                            ivec2 _2258 = ivec3(_2246, 0).xy;
                                                            vec4 _2260 = texelFetch(_2416, _2258, 0);
                                                            if (!(_2260.w <= 0.0))
                                                            {
                                                                vec3 _2269 = (_2260.xyz + g.uProbeCameraToCache) - nWorld;
                                                                if (_2044)
                                                                {
                                                                    _1961 = abs(dot(_2269, historySum));
                                                                }
                                                                else
                                                                {
                                                                    _1961 = length(_2269);
                                                                }
                                                                float _2277 = _1961 / _2219;
                                                                vec2 _2284 = abs(vec2(float(_1966), float(_1954)) - _2042);
                                                                float _2293 = max(1.0 - (_2284.x * 0.5), 0.0) * max(1.0 - (_2284.y * 0.5), 0.0);
                                                                vec3 _2297 = texelFetch(_2413, _2258, 0).xyz;
                                                                float _2301 = _2293 * exp2(((-200000.0) * _2277) * _2277);
                                                                float _2310 = _2293 * exp2(((-20000.0) * _2277) * _2277);
                                                                float _2317 = length(_2269) / _2219;
                                                                float _2321 = _2293 / (1.0 + ((_2317 * _2317) * 400.0));
                                                                _1965 += (_2297 * _2301);
                                                                _1959 += _2301;
                                                                _1970 += (_2297 * _2310);
                                                                _1960 += _2310;
                                                                _1971 += (_2297 * _2321);
                                                                _1969 += _2321;
                                                            }
                                                        }
                                                    }
                                                }
                                                if (_2236_ladder_break)
                                                {
                                                    break;
                                                }
                                                _1966++;
                                                continue;
                                            }
                                            _1954++;
                                            _1962 = _1965;
                                            _1956 = _1959;
                                            _1963 = _1970;
                                            _1957 = _1960;
                                            _1964 = _1971;
                                            _1958 = _1969;
                                            continue;
                                        }
                                        if (_1956 > 9.9999997473787516355514526367188e-05)
                                        {
                                            _1944 = _1962 / vec3(_1956);
                                        }
                                        else
                                        {
                                            if (_1957 > 9.9999997473787516355514526367188e-05)
                                            {
                                                _1944 = _1963 / vec3(_1957);
                                            }
                                            else
                                            {
                                                if (_1958 > 9.9999999747524270787835121154785e-07)
                                                {
                                                    _1951 = _1964 / vec3(_1958);
                                                }
                                                _1944 = _1951;
                                            }
                                        }
                                    }
                                }
                                m1 += _1944;
                                m2 += (_1944 * _1944);
                                samples += 1.0;
                            }
                        }
                    }
                    if (_42_ladder_break)
                    {
                        break;
                    }
                    s++;
                    continue;
                }
                float _1052 = samples;
                vec3 mean = m1 / vec3(_1052);
                vec3 _1068 = max(sqrt(max((m2 / vec3(_1052)) - (mean * mean), vec3(0.0))) * 1.5, mean * 0.119999997317790985107421875);
                vec3 accumulated;
                float frames;
                if (g.uHasHistory != 0)
                {
                    vec3 prevView = ((g.uPrevWorldToView0 * (world.x - g.uPrevCameraToCache.x)) + (g.uPrevWorldToView1 * (world.y - g.uPrevCameraToCache.y))) + (g.uPrevWorldToView2 * (world.z - g.uPrevCameraToCache.z));
                    float _1104 = prevView.z;
                    if (_1104 > 0.0)
                    {
                        vec2 prevUv_1 = (vec2((prevView.x * g.uPrevUnproject.x) / _1104, ((-1.0) * (prevView.y * g.uPrevUnproject.y)) / _1104) * 0.5) + vec2(0.5);
                        if (g.uHasVelocity != 0)
                        {
                            vec2 motion = textureLod(_2418, uv, 0.0).xy;
                            vec2 apart = (motion - (uv - prevUv_1)) * vec2(float(g.uScreenWidth), float(g.uScreenHeight));
                            bool _1145 = dot(apart, apart) > 2.25;
                            if (_1145)
                            {
                                prevUv = uv - motion;
                            }
                            else
                            {
                                prevUv = prevUv_1;
                            }
                            ownMotion = _1145;
                        }
                        else
                        {
                            prevUv = prevUv_1;
                            ownMotion = false;
                        }
                        bool _25;
                        if (all(greaterThanEqual(prevUv, vec2(0.0))))
                        {
                            _25 = all(lessThanEqual(prevUv, vec2(1.0)));
                        }
                        else
                        {
                            _25 = false;
                        }
                        if (_25)
                        {
                            vec2 sizeF = vec2(float(g.uScreenWidth), float(g.uScreenHeight));
                            vec2 tc = (prevUv * sizeF) - vec2(0.5);
                            vec2 _1183 = floor(tc);
                            vec2 _1184 = tc - _1183;
                            float _1192 = (2.0 * _264) / (g.uUnproject.y * float(g.uScreenHeight));
                            int t = 0;
                            historySum = vec3(0.0);
                            float frameSum = 0.0;
                            float weightSum = 0.0;
                            bool _29;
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
                                        int _1202 = t & 1;
                                        int _1204 = t >> 1;
                                        ivec2 tap = ivec2(_1183) + ivec2(_1202, _1204);
                                        if (any(lessThan(tap, ivec2(0))))
                                        {
                                            _25 = true;
                                        }
                                        else
                                        {
                                            _25 = any(greaterThanEqual(tap, ivec2(g.uScreenWidth, g.uScreenHeight)));
                                        }
                                        if (!(_25))
                                        {
                                            ivec2 _1224 = ivec3(tap, 0).xy;
                                            vec4 sampled = texelFetch(_2421, _1224, 0);
                                            if (!(sampled.w <= 0.0))
                                            {
                                                if (!ownMotion)
                                                {
                                                    _29 = abs(dot((sampled.xyz + g.uPrevCameraToCache) - world, pixelNormal)) > max(0.0199999995529651641845703125, 4.0 * _1192);
                                                }
                                                else
                                                {
                                                    _29 = false;
                                                }
                                                if (!(_29))
                                                {
                                                    if (_1202 == 0)
                                                    {
                                                        samples = 1.0 - _1184.x;
                                                    }
                                                    else
                                                    {
                                                        samples = _1184.x;
                                                    }
                                                    if (_1204 == 0)
                                                    {
                                                        frames = 1.0 - _1184.y;
                                                    }
                                                    else
                                                    {
                                                        frames = _1184.y;
                                                    }
                                                    float w = samples * frames;
                                                    vec4 sampled_1 = texelFetch(_2424, _1224, 0);
                                                    historySum += (sampled_1.xyz * w);
                                                    frameSum += (sampled_1.w * w);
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
                                float _1310 = frameSum / weightSum;
                                float _1330 = min(_1310 + 1.0, mix(float(g.uMaxFrames), min(3.0, float(g.uMaxFrames)), smoothstep(0.5, probeSpan, length((prevUv - uv) * sizeF))));
                                accumulated = mix(clamp(vec4(historySum / vec3(weightSum), _1310).xyz, mean - _1068, mean + _1068), _1430, vec3(1.0 / (1.0 + _1330)));
                                frames = _1330;
                            }
                            else
                            {
                                accumulated = _1430;
                                frames = 0.0;
                            }
                        }
                        else
                        {
                            accumulated = _1430;
                            frames = 0.0;
                        }
                    }
                    else
                    {
                        accumulated = _1430;
                        frames = 0.0;
                    }
                }
                else
                {
                    accumulated = _1430;
                    frames = 0.0;
                }
                imageStore(uAccum, ivec2(gl_GlobalInvocationID.xy), vec4(accumulated, frames));
                imageStore(uAccumPosition, ivec2(gl_GlobalInvocationID.xy), vec4(world - g.uCameraToCache, 1.0));
            }
        }
    }
}

