#version 430
layout(local_size_x = 16, local_size_y = 16, local_size_z = 1) in;

layout(binding = 0, std140) uniform Params_std140
{
    vec4 size;
    vec4 control;
} p;

layout(binding = 0, r8) uniform restrict writeonly image2D uRejection;
layout(binding = 1, rgba16f) uniform restrict writeonly image2D uGuide;
layout(binding = 0) uniform sampler2D _10518;
layout(binding = 1) uniform sampler2D _10521;
layout(binding = 2) uniform sampler2D _10523;
layout(binding = 4) uniform sampler2D _10526;
layout(binding = 3) uniform sampler2D _10528;

shared float sInput[2352];
shared float sHistory[2352];
shared float sMid[2028];
shared float sInClamped[1728];
shared float sBlur[1728];

void main()
{
    {
        ivec2 _326 = ivec2(p.size.xy);
        ivec2 _329 = _326 - ivec2(1);
        ivec2 origin = ivec2(gl_WorkGroupID.xy) * ivec2(16);
        ivec2 _343 = ivec2(gl_LocalInvocationID.xy);
        ivec2 px = origin + _343;
        uint i = gl_LocalInvocationIndex;
        for (;;)
        {
            if (!(i < 784u))
            {
                break;
            }
            int _6295 = int(i);
            ivec2 _6300 = ivec2(_6295 - 28 * (_6295 / 28), _6295 / 28) - ivec2(6);
            ivec2 _384 = clamp(origin + _6300, ivec2(0), _329);
            ivec2 _389 = ivec3(_384, 0).xy;
            vec3 x = max(texelFetch(_10518, _389, 0).xyz, vec3(0.0)) * p.control.x;
            vec3 inputValue = x / (x + vec3(0.17000000178813934326171875));
            vec3 _433 = max(textureLod(_10523, clamp(((vec2(_384) + vec2(0.5)) * p.size.zw) - texelFetch(_10521, _389, 0).xy, vec2(0.0), vec2(1.0)), 0.0).xyz, vec3(0.0));
            int at_ = (((_6300.y + 6) * 28) + (_6300.x + 6)) * 3;
            sInput[at_] = inputValue.x;
            int _451 = at_ + 1;
            sInput[_451] = inputValue.y;
            int _455 = at_ + 2;
            sInput[_455] = inputValue.z;
            sHistory[at_] = _433.x;
            sHistory[_451] = _433.y;
            sHistory[_455] = _433.z;
            i += 256u;
            continue;
        }
        barrier();
        int _480 = _343.y;
        int _483 = _343.x;
        int _486 = (((_480 + 6) * 28) + (_483 + 6)) * 3;
        float _488 = sInput[_486];
        int _489 = _486 + 1;
        float _491 = sInput[_489];
        int _492 = _486 + 2;
        float _494 = sInput[_492];
        float _497 = sHistory[_486];
        float _499 = sHistory[_489];
        float _501 = sHistory[_492];
        int _6305 = int(gl_LocalInvocationIndex);
        int _6308 = (_6305 / 26) * 3;
        ivec2 q_ = ivec2(_6305 - 26 * (_6305 / 26), _6308) - ivec2(5);
        int _6313 = clamp(26 - _6308, 0, 3);
        vec3 _9244;
        vec3 _9245;
        vec3 _9246;
        vec3 _9399;
        vec3 _9400;
        vec3 _9401;
        if (_6313 > 0)
        {
            vec3 _578 = vec3(sInput[((((q_ + ivec2(-1)).y + 6) * 28) + ((q_ + ivec2(-1)).x + 6)) * 3], sInput[(((((q_ + ivec2(-1)).y + 6) * 28) + ((q_ + ivec2(-1)).x + 6)) * 3) + 1], sInput[(((((q_ + ivec2(-1)).y + 6) * 28) + ((q_ + ivec2(-1)).x + 6)) * 3) + 2]);
            vec3 _620 = vec3(sInput[((((q_ + ivec2(0, -1)).y + 6) * 28) + ((q_ + ivec2(0, -1)).x + 6)) * 3], sInput[(((((q_ + ivec2(0, -1)).y + 6) * 28) + ((q_ + ivec2(0, -1)).x + 6)) * 3) + 1], sInput[(((((q_ + ivec2(0, -1)).y + 6) * 28) + ((q_ + ivec2(0, -1)).x + 6)) * 3) + 2]);
            vec3 _669 = vec3(sInput[((((q_ + ivec2(1, -1)).y + 6) * 28) + ((q_ + ivec2(1, -1)).x + 6)) * 3], sInput[(((((q_ + ivec2(1, -1)).y + 6) * 28) + ((q_ + ivec2(1, -1)).x + 6)) * 3) + 1], sInput[(((((q_ + ivec2(1, -1)).y + 6) * 28) + ((q_ + ivec2(1, -1)).x + 6)) * 3) + 2]);
            vec3 _727 = vec3(sInput[((((q_ + ivec2(-1, 0)).y + 6) * 28) + ((q_ + ivec2(-1, 0)).x + 6)) * 3], sInput[(((((q_ + ivec2(-1, 0)).y + 6) * 28) + ((q_ + ivec2(-1, 0)).x + 6)) * 3) + 1], sInput[(((((q_ + ivec2(-1, 0)).y + 6) * 28) + ((q_ + ivec2(-1, 0)).x + 6)) * 3) + 2]);
            vec3 _763 = vec3(sInput[(((q_.y + 6) * 28) + (q_.x + 6)) * 3], sInput[((((q_.y + 6) * 28) + (q_.x + 6)) * 3) + 1], sInput[((((q_.y + 6) * 28) + (q_.x + 6)) * 3) + 2]);
            vec3 _805 = vec3(sInput[((((q_ + ivec2(1, 0)).y + 6) * 28) + ((q_ + ivec2(1, 0)).x + 6)) * 3], sInput[(((((q_ + ivec2(1, 0)).y + 6) * 28) + ((q_ + ivec2(1, 0)).x + 6)) * 3) + 1], sInput[(((((q_ + ivec2(1, 0)).y + 6) * 28) + ((q_ + ivec2(1, 0)).x + 6)) * 3) + 2]);
            if (0 < _6313)
            {
                ivec2 _810 = q_ + ivec2(0, 1);
                ivec2 _812 = q_ + ivec2(-1, 1);
                int _819 = (((_812.y + 6) * 28) + (_812.x + 6)) * 3;
                vec3 _828 = vec3(sInput[_819], sInput[_819 + 1], sInput[_819 + 2]);
                int _835 = (((_810.y + 6) * 28) + (_810.x + 6)) * 3;
                vec3 _844 = vec3(sInput[_835], sInput[_835 + 1], sInput[_835 + 2]);
                ivec2 _845 = q_ + ivec2(1);
                int _852 = (((_845.y + 6) * 28) + (_845.x + 6)) * 3;
                vec3 _861 = vec3(sInput[_852], sInput[_852 + 1], sInput[_852 + 2]);
                int at_1 = (((q_.y + 5) * 26) + (q_.x + 5)) * 3;
                int _875 = (((q_.y + 6) * 28) + (q_.x + 6)) * 3;
                vec3 _958 = clamp(vec3(sHistory[_875], sHistory[_875 + 1], sHistory[_875 + 2]), min(min(min(_578, _620), min(_669, _727)), min(min(_763, _805), min(min(_828, _844), _861))), max(max(max(_578, _620), max(_669, _727)), max(max(_763, _805), max(max(_828, _844), _861))));
                sMid[at_1] = _958.x;
                sMid[at_1 + 1] = _958.y;
                sMid[at_1 + 2] = _958.z;
                _9244 = _727;
                _9245 = _763;
                _9246 = _805;
                _9399 = _828;
                _9400 = _844;
                _9401 = _861;
            }
            else
            {
                _9244 = _578;
                _9245 = _620;
                _9246 = _669;
                _9399 = _727;
                _9400 = _763;
                _9401 = _805;
            }
            if (1 < _6313)
            {
                ivec2 c_ = q_ + ivec2(0, 1);
                ivec2 _986 = q_ + ivec2(0, 2);
                ivec2 _988 = q_ + ivec2(-1, 2);
                int _995 = (((_988.y + 6) * 28) + (_988.x + 6)) * 3;
                vec3 _1004 = vec3(sInput[_995], sInput[_995 + 1], sInput[_995 + 2]);
                int _1011 = (((_986.y + 6) * 28) + (_986.x + 6)) * 3;
                vec3 _1020 = vec3(sInput[_1011], sInput[_1011 + 1], sInput[_1011 + 2]);
                ivec2 _1021 = q_ + ivec2(1, 2);
                int _1028 = (((_1021.y + 6) * 28) + (_1021.x + 6)) * 3;
                vec3 _1037 = vec3(sInput[_1028], sInput[_1028 + 1], sInput[_1028 + 2]);
                int _1039 = c_.y;
                int _1042 = c_.x;
                int at_2 = (((_1039 + 5) * 26) + (_1042 + 5)) * 3;
                int _1050 = (((_1039 + 6) * 28) + (_1042 + 6)) * 3;
                vec3 _1072 = clamp(vec3(sHistory[_1050], sHistory[_1050 + 1], sHistory[_1050 + 2]), min(min(min(_9244, _9245), min(_9246, _9399)), min(min(_9400, _9401), min(min(_1004, _1020), _1037))), max(max(max(_9244, _9245), max(_9246, _9399)), max(max(_9400, _9401), max(max(_1004, _1020), _1037))));
                sMid[at_2] = _1072.x;
                sMid[at_2 + 1] = _1072.y;
                sMid[at_2 + 2] = _1072.z;
                _9244 = _9399;
                _9245 = _9400;
                _9246 = _9401;
                _9399 = _1004;
                _9400 = _1020;
                _9401 = _1037;
            }
            if (2 < _6313)
            {
                ivec2 c_1 = q_ + ivec2(0, 2);
                ivec2 _1094 = q_ + ivec2(0, 3);
                ivec2 _1096 = q_ + ivec2(-1, 3);
                int _1103 = (((_1096.y + 6) * 28) + (_1096.x + 6)) * 3;
                vec3 _1112 = vec3(sInput[_1103], sInput[_1103 + 1], sInput[_1103 + 2]);
                int _1119 = (((_1094.y + 6) * 28) + (_1094.x + 6)) * 3;
                vec3 _1128 = vec3(sInput[_1119], sInput[_1119 + 1], sInput[_1119 + 2]);
                ivec2 _1129 = q_ + ivec2(1, 3);
                int _1136 = (((_1129.y + 6) * 28) + (_1129.x + 6)) * 3;
                vec3 _1145 = vec3(sInput[_1136], sInput[_1136 + 1], sInput[_1136 + 2]);
                int _1147 = c_1.y;
                int _1150 = c_1.x;
                int at_3 = (((_1147 + 5) * 26) + (_1150 + 5)) * 3;
                int _1158 = (((_1147 + 6) * 28) + (_1150 + 6)) * 3;
                vec3 _1180 = clamp(vec3(sHistory[_1158], sHistory[_1158 + 1], sHistory[_1158 + 2]), min(min(min(_9244, _9245), min(_9246, _9399)), min(min(_9400, _9401), min(min(_1112, _1128), _1145))), max(max(max(_9244, _9245), max(_9246, _9399)), max(max(_9400, _9401), max(max(_1112, _1128), _1145))));
                sMid[at_3] = _1180.x;
                sMid[at_3 + 1] = _1180.y;
                sMid[at_3 + 2] = _1180.z;
            }
        }
        barrier();
        int _6521 = int(gl_LocalInvocationIndex);
        int _6524 = (_6521 / 24) * 3;
        ivec2 q_1 = ivec2(_6521 - 24 * (_6521 / 24), _6524) - ivec2(4);
        int _6529 = clamp(24 - _6524, 0, 3);
        if (_6529 > 0)
        {
            vec3 _1250 = vec3(sMid[((((q_1 + ivec2(-1)).y + 5) * 26) + ((q_1 + ivec2(-1)).x + 5)) * 3], sMid[(((((q_1 + ivec2(-1)).y + 5) * 26) + ((q_1 + ivec2(-1)).x + 5)) * 3) + 1], sMid[(((((q_1 + ivec2(-1)).y + 5) * 26) + ((q_1 + ivec2(-1)).x + 5)) * 3) + 2]);
            vec3 _1292 = vec3(sMid[((((q_1 + ivec2(0, -1)).y + 5) * 26) + ((q_1 + ivec2(0, -1)).x + 5)) * 3], sMid[(((((q_1 + ivec2(0, -1)).y + 5) * 26) + ((q_1 + ivec2(0, -1)).x + 5)) * 3) + 1], sMid[(((((q_1 + ivec2(0, -1)).y + 5) * 26) + ((q_1 + ivec2(0, -1)).x + 5)) * 3) + 2]);
            vec3 _1341 = vec3(sMid[((((q_1 + ivec2(1, -1)).y + 5) * 26) + ((q_1 + ivec2(1, -1)).x + 5)) * 3], sMid[(((((q_1 + ivec2(1, -1)).y + 5) * 26) + ((q_1 + ivec2(1, -1)).x + 5)) * 3) + 1], sMid[(((((q_1 + ivec2(1, -1)).y + 5) * 26) + ((q_1 + ivec2(1, -1)).x + 5)) * 3) + 2]);
            vec3 _1384 = vec3(sMid[((((q_1 + ivec2(-1, 0)).y + 5) * 26) + ((q_1 + ivec2(-1, 0)).x + 5)) * 3], sMid[(((((q_1 + ivec2(-1, 0)).y + 5) * 26) + ((q_1 + ivec2(-1, 0)).x + 5)) * 3) + 1], sMid[(((((q_1 + ivec2(-1, 0)).y + 5) * 26) + ((q_1 + ivec2(-1, 0)).x + 5)) * 3) + 2]);
            vec3 _1420 = vec3(sMid[(((q_1.y + 5) * 26) + (q_1.x + 5)) * 3], sMid[((((q_1.y + 5) * 26) + (q_1.x + 5)) * 3) + 1], sMid[((((q_1.y + 5) * 26) + (q_1.x + 5)) * 3) + 2]);
            vec3 _1462 = vec3(sMid[((((q_1 + ivec2(1, 0)).y + 5) * 26) + ((q_1 + ivec2(1, 0)).x + 5)) * 3], sMid[(((((q_1 + ivec2(1, 0)).y + 5) * 26) + ((q_1 + ivec2(1, 0)).x + 5)) * 3) + 1], sMid[(((((q_1 + ivec2(1, 0)).y + 5) * 26) + ((q_1 + ivec2(1, 0)).x + 5)) * 3) + 2]);
            if (0 < _6529)
            {
                ivec2 _1467 = q_1 + ivec2(0, 1);
                ivec2 _1469 = q_1 + ivec2(-1, 1);
                int _1476 = (((_1469.y + 5) * 26) + (_1469.x + 5)) * 3;
                vec3 _1485 = vec3(sMid[_1476], sMid[_1476 + 1], sMid[_1476 + 2]);
                int _1492 = (((_1467.y + 5) * 26) + (_1467.x + 5)) * 3;
                vec3 _1501 = vec3(sMid[_1492], sMid[_1492 + 1], sMid[_1492 + 2]);
                ivec2 _1502 = q_1 + ivec2(1);
                int _1509 = (((_1502.y + 5) * 26) + (_1502.x + 5)) * 3;
                vec3 _1518 = vec3(sMid[_1509], sMid[_1509 + 1], sMid[_1509 + 2]);
                int at_4 = (((q_1.y + 4) * 24) + (q_1.x + 4)) * 3;
                int _1532 = (((q_1.y + 6) * 28) + (q_1.x + 6)) * 3;
                vec3 _1550 = clamp(vec3(sInput[_1532], sInput[_1532 + 1], sInput[_1532 + 2]), min(min(min(_1250, _1292), min(_1341, _1384)), min(min(_1420, _1462), min(min(_1485, _1501), _1518))), max(max(max(_1250, _1292), max(_1341, _1384)), max(max(_1420, _1462), max(max(_1485, _1501), _1518))));
                sInClamped[at_4] = _1550.x;
                sInClamped[at_4 + 1] = _1550.y;
                sInClamped[at_4 + 2] = _1550.z;
                _9244 = _1384;
                _9245 = _1420;
                _9246 = _1462;
                _9399 = _1485;
                _9400 = _1501;
                _9401 = _1518;
            }
            else
            {
                _9244 = _1250;
                _9245 = _1292;
                _9246 = _1341;
                _9399 = _1384;
                _9400 = _1420;
                _9401 = _1462;
            }
            if (1 < _6529)
            {
                ivec2 c_2 = q_1 + ivec2(0, 1);
                ivec2 _1578 = q_1 + ivec2(0, 2);
                ivec2 _1580 = q_1 + ivec2(-1, 2);
                int _1587 = (((_1580.y + 5) * 26) + (_1580.x + 5)) * 3;
                vec3 _1596 = vec3(sMid[_1587], sMid[_1587 + 1], sMid[_1587 + 2]);
                int _1603 = (((_1578.y + 5) * 26) + (_1578.x + 5)) * 3;
                vec3 _1612 = vec3(sMid[_1603], sMid[_1603 + 1], sMid[_1603 + 2]);
                ivec2 _1613 = q_1 + ivec2(1, 2);
                int _1620 = (((_1613.y + 5) * 26) + (_1613.x + 5)) * 3;
                vec3 _1629 = vec3(sMid[_1620], sMid[_1620 + 1], sMid[_1620 + 2]);
                int _1631 = c_2.y;
                int _1634 = c_2.x;
                int at_5 = (((_1631 + 4) * 24) + (_1634 + 4)) * 3;
                int _1642 = (((_1631 + 6) * 28) + (_1634 + 6)) * 3;
                vec3 _1664 = clamp(vec3(sInput[_1642], sInput[_1642 + 1], sInput[_1642 + 2]), min(min(min(_9244, _9245), min(_9246, _9399)), min(min(_9400, _9401), min(min(_1596, _1612), _1629))), max(max(max(_9244, _9245), max(_9246, _9399)), max(max(_9400, _9401), max(max(_1596, _1612), _1629))));
                sInClamped[at_5] = _1664.x;
                sInClamped[at_5 + 1] = _1664.y;
                sInClamped[at_5 + 2] = _1664.z;
                _9244 = _9399;
                _9245 = _9400;
                _9246 = _9401;
                _9399 = _1596;
                _9400 = _1612;
                _9401 = _1629;
            }
            if (2 < _6529)
            {
                ivec2 c_3 = q_1 + ivec2(0, 2);
                ivec2 _1686 = q_1 + ivec2(0, 3);
                ivec2 _1688 = q_1 + ivec2(-1, 3);
                int _1695 = (((_1688.y + 5) * 26) + (_1688.x + 5)) * 3;
                vec3 _1704 = vec3(sMid[_1695], sMid[_1695 + 1], sMid[_1695 + 2]);
                int _1711 = (((_1686.y + 5) * 26) + (_1686.x + 5)) * 3;
                vec3 _1720 = vec3(sMid[_1711], sMid[_1711 + 1], sMid[_1711 + 2]);
                ivec2 _1721 = q_1 + ivec2(1, 3);
                int _1728 = (((_1721.y + 5) * 26) + (_1721.x + 5)) * 3;
                vec3 _1737 = vec3(sMid[_1728], sMid[_1728 + 1], sMid[_1728 + 2]);
                int _1739 = c_3.y;
                int _1742 = c_3.x;
                int at_6 = (((_1739 + 4) * 24) + (_1742 + 4)) * 3;
                int _1750 = (((_1739 + 6) * 28) + (_1742 + 6)) * 3;
                vec3 _1772 = clamp(vec3(sInput[_1750], sInput[_1750 + 1], sInput[_1750 + 2]), min(min(min(_9244, _9245), min(_9246, _9399)), min(min(_9400, _9401), min(min(_1704, _1720), _1737))), max(max(max(_9244, _9245), max(_9246, _9399)), max(max(_9400, _9401), max(max(_1704, _1720), _1737))));
                sInClamped[at_6] = _1772.x;
                sInClamped[at_6 + 1] = _1772.y;
                sInClamped[at_6 + 2] = _1772.z;
            }
        }
        barrier();
        int _6737 = int(gl_LocalInvocationIndex);
        int _6740 = (_6737 / 26) * 3;
        ivec2 q_2 = ivec2(_6737 - 26 * (_6737 / 26), _6740) - ivec2(5);
        int _6745 = clamp(26 - _6740, 0, 3);
        if (_6745 > 0)
        {
            vec3 _1841 = vec3(sHistory[((((q_2 + ivec2(-1)).y + 6) * 28) + ((q_2 + ivec2(-1)).x + 6)) * 3], sHistory[(((((q_2 + ivec2(-1)).y + 6) * 28) + ((q_2 + ivec2(-1)).x + 6)) * 3) + 1], sHistory[(((((q_2 + ivec2(-1)).y + 6) * 28) + ((q_2 + ivec2(-1)).x + 6)) * 3) + 2]);
            vec3 _1883 = vec3(sHistory[((((q_2 + ivec2(0, -1)).y + 6) * 28) + ((q_2 + ivec2(0, -1)).x + 6)) * 3], sHistory[(((((q_2 + ivec2(0, -1)).y + 6) * 28) + ((q_2 + ivec2(0, -1)).x + 6)) * 3) + 1], sHistory[(((((q_2 + ivec2(0, -1)).y + 6) * 28) + ((q_2 + ivec2(0, -1)).x + 6)) * 3) + 2]);
            vec3 _1932 = vec3(sHistory[((((q_2 + ivec2(1, -1)).y + 6) * 28) + ((q_2 + ivec2(1, -1)).x + 6)) * 3], sHistory[(((((q_2 + ivec2(1, -1)).y + 6) * 28) + ((q_2 + ivec2(1, -1)).x + 6)) * 3) + 1], sHistory[(((((q_2 + ivec2(1, -1)).y + 6) * 28) + ((q_2 + ivec2(1, -1)).x + 6)) * 3) + 2]);
            vec3 _1975 = vec3(sHistory[((((q_2 + ivec2(-1, 0)).y + 6) * 28) + ((q_2 + ivec2(-1, 0)).x + 6)) * 3], sHistory[(((((q_2 + ivec2(-1, 0)).y + 6) * 28) + ((q_2 + ivec2(-1, 0)).x + 6)) * 3) + 1], sHistory[(((((q_2 + ivec2(-1, 0)).y + 6) * 28) + ((q_2 + ivec2(-1, 0)).x + 6)) * 3) + 2]);
            vec3 _2011 = vec3(sHistory[(((q_2.y + 6) * 28) + (q_2.x + 6)) * 3], sHistory[((((q_2.y + 6) * 28) + (q_2.x + 6)) * 3) + 1], sHistory[((((q_2.y + 6) * 28) + (q_2.x + 6)) * 3) + 2]);
            vec3 _2053 = vec3(sHistory[((((q_2 + ivec2(1, 0)).y + 6) * 28) + ((q_2 + ivec2(1, 0)).x + 6)) * 3], sHistory[(((((q_2 + ivec2(1, 0)).y + 6) * 28) + ((q_2 + ivec2(1, 0)).x + 6)) * 3) + 1], sHistory[(((((q_2 + ivec2(1, 0)).y + 6) * 28) + ((q_2 + ivec2(1, 0)).x + 6)) * 3) + 2]);
            if (0 < _6745)
            {
                ivec2 _2058 = q_2 + ivec2(0, 1);
                ivec2 _2060 = q_2 + ivec2(-1, 1);
                int _2067 = (((_2060.y + 6) * 28) + (_2060.x + 6)) * 3;
                vec3 _2076 = vec3(sHistory[_2067], sHistory[_2067 + 1], sHistory[_2067 + 2]);
                int _2083 = (((_2058.y + 6) * 28) + (_2058.x + 6)) * 3;
                vec3 _2092 = vec3(sHistory[_2083], sHistory[_2083 + 1], sHistory[_2083 + 2]);
                ivec2 _2093 = q_2 + ivec2(1);
                int _2100 = (((_2093.y + 6) * 28) + (_2093.x + 6)) * 3;
                vec3 _2109 = vec3(sHistory[_2100], sHistory[_2100 + 1], sHistory[_2100 + 2]);
                int at_7 = (((q_2.y + 5) * 26) + (q_2.x + 5)) * 3;
                int _2122 = (((q_2.y + 6) * 28) + (q_2.x + 6)) * 3;
                vec3 _2140 = clamp(vec3(sInput[_2122], sInput[_2122 + 1], sInput[_2122 + 2]), min(min(min(_1841, _1883), min(_1932, _1975)), min(min(_2011, _2053), min(min(_2076, _2092), _2109))), max(max(max(_1841, _1883), max(_1932, _1975)), max(max(_2011, _2053), max(max(_2076, _2092), _2109))));
                sMid[at_7] = _2140.x;
                sMid[at_7 + 1] = _2140.y;
                sMid[at_7 + 2] = _2140.z;
                _9244 = _1975;
                _9245 = _2011;
                _9246 = _2053;
                _9399 = _2076;
                _9400 = _2092;
                _9401 = _2109;
            }
            else
            {
                _9244 = _1841;
                _9245 = _1883;
                _9246 = _1932;
                _9399 = _1975;
                _9400 = _2011;
                _9401 = _2053;
            }
            if (1 < _6745)
            {
                ivec2 c_4 = q_2 + ivec2(0, 1);
                ivec2 _2164 = q_2 + ivec2(0, 2);
                ivec2 _2166 = q_2 + ivec2(-1, 2);
                int _2173 = (((_2166.y + 6) * 28) + (_2166.x + 6)) * 3;
                vec3 _2182 = vec3(sHistory[_2173], sHistory[_2173 + 1], sHistory[_2173 + 2]);
                int _2189 = (((_2164.y + 6) * 28) + (_2164.x + 6)) * 3;
                vec3 _2198 = vec3(sHistory[_2189], sHistory[_2189 + 1], sHistory[_2189 + 2]);
                ivec2 _2199 = q_2 + ivec2(1, 2);
                int _2206 = (((_2199.y + 6) * 28) + (_2199.x + 6)) * 3;
                vec3 _2215 = vec3(sHistory[_2206], sHistory[_2206 + 1], sHistory[_2206 + 2]);
                int _2217 = c_4.y;
                int _2220 = c_4.x;
                int at_8 = (((_2217 + 5) * 26) + (_2220 + 5)) * 3;
                int _2228 = (((_2217 + 6) * 28) + (_2220 + 6)) * 3;
                vec3 _2250 = clamp(vec3(sInput[_2228], sInput[_2228 + 1], sInput[_2228 + 2]), min(min(min(_9244, _9245), min(_9246, _9399)), min(min(_9400, _9401), min(min(_2182, _2198), _2215))), max(max(max(_9244, _9245), max(_9246, _9399)), max(max(_9400, _9401), max(max(_2182, _2198), _2215))));
                sMid[at_8] = _2250.x;
                sMid[at_8 + 1] = _2250.y;
                sMid[at_8 + 2] = _2250.z;
                _9244 = _9399;
                _9245 = _9400;
                _9246 = _9401;
                _9399 = _2182;
                _9400 = _2198;
                _9401 = _2215;
            }
            if (2 < _6745)
            {
                ivec2 c_5 = q_2 + ivec2(0, 2);
                ivec2 _2272 = q_2 + ivec2(0, 3);
                ivec2 _2274 = q_2 + ivec2(-1, 3);
                int _2281 = (((_2274.y + 6) * 28) + (_2274.x + 6)) * 3;
                vec3 _2290 = vec3(sHistory[_2281], sHistory[_2281 + 1], sHistory[_2281 + 2]);
                int _2297 = (((_2272.y + 6) * 28) + (_2272.x + 6)) * 3;
                vec3 _2306 = vec3(sHistory[_2297], sHistory[_2297 + 1], sHistory[_2297 + 2]);
                ivec2 _2307 = q_2 + ivec2(1, 3);
                int _2314 = (((_2307.y + 6) * 28) + (_2307.x + 6)) * 3;
                vec3 _2323 = vec3(sHistory[_2314], sHistory[_2314 + 1], sHistory[_2314 + 2]);
                int _2325 = c_5.y;
                int _2328 = c_5.x;
                int at_9 = (((_2325 + 5) * 26) + (_2328 + 5)) * 3;
                int _2336 = (((_2325 + 6) * 28) + (_2328 + 6)) * 3;
                vec3 _2358 = clamp(vec3(sInput[_2336], sInput[_2336 + 1], sInput[_2336 + 2]), min(min(min(_9244, _9245), min(_9246, _9399)), min(min(_9400, _9401), min(min(_2290, _2306), _2323))), max(max(max(_9244, _9245), max(_9246, _9399)), max(max(_9400, _9401), max(max(_2290, _2306), _2323))));
                sMid[at_9] = _2358.x;
                sMid[at_9 + 1] = _2358.y;
                sMid[at_9 + 2] = _2358.z;
            }
        }
        barrier();
        int _6953 = int(gl_LocalInvocationIndex);
        int _6956 = (_6953 / 24) * 3;
        ivec2 q_3 = ivec2(_6953 - 24 * (_6953 / 24), _6956) - ivec2(4);
        int _6961 = clamp(24 - _6956, 0, 3);
        if (_6961 > 0)
        {
            vec3 _2427 = vec3(sMid[((((q_3 + ivec2(-1)).y + 5) * 26) + ((q_3 + ivec2(-1)).x + 5)) * 3], sMid[(((((q_3 + ivec2(-1)).y + 5) * 26) + ((q_3 + ivec2(-1)).x + 5)) * 3) + 1], sMid[(((((q_3 + ivec2(-1)).y + 5) * 26) + ((q_3 + ivec2(-1)).x + 5)) * 3) + 2]);
            vec3 _2469 = vec3(sMid[((((q_3 + ivec2(0, -1)).y + 5) * 26) + ((q_3 + ivec2(0, -1)).x + 5)) * 3], sMid[(((((q_3 + ivec2(0, -1)).y + 5) * 26) + ((q_3 + ivec2(0, -1)).x + 5)) * 3) + 1], sMid[(((((q_3 + ivec2(0, -1)).y + 5) * 26) + ((q_3 + ivec2(0, -1)).x + 5)) * 3) + 2]);
            vec3 _2518 = vec3(sMid[((((q_3 + ivec2(1, -1)).y + 5) * 26) + ((q_3 + ivec2(1, -1)).x + 5)) * 3], sMid[(((((q_3 + ivec2(1, -1)).y + 5) * 26) + ((q_3 + ivec2(1, -1)).x + 5)) * 3) + 1], sMid[(((((q_3 + ivec2(1, -1)).y + 5) * 26) + ((q_3 + ivec2(1, -1)).x + 5)) * 3) + 2]);
            vec3 _2561 = vec3(sMid[((((q_3 + ivec2(-1, 0)).y + 5) * 26) + ((q_3 + ivec2(-1, 0)).x + 5)) * 3], sMid[(((((q_3 + ivec2(-1, 0)).y + 5) * 26) + ((q_3 + ivec2(-1, 0)).x + 5)) * 3) + 1], sMid[(((((q_3 + ivec2(-1, 0)).y + 5) * 26) + ((q_3 + ivec2(-1, 0)).x + 5)) * 3) + 2]);
            vec3 _2597 = vec3(sMid[(((q_3.y + 5) * 26) + (q_3.x + 5)) * 3], sMid[((((q_3.y + 5) * 26) + (q_3.x + 5)) * 3) + 1], sMid[((((q_3.y + 5) * 26) + (q_3.x + 5)) * 3) + 2]);
            vec3 _2639 = vec3(sMid[((((q_3 + ivec2(1, 0)).y + 5) * 26) + ((q_3 + ivec2(1, 0)).x + 5)) * 3], sMid[(((((q_3 + ivec2(1, 0)).y + 5) * 26) + ((q_3 + ivec2(1, 0)).x + 5)) * 3) + 1], sMid[(((((q_3 + ivec2(1, 0)).y + 5) * 26) + ((q_3 + ivec2(1, 0)).x + 5)) * 3) + 2]);
            if (0 < _6961)
            {
                ivec2 _2644 = q_3 + ivec2(0, 1);
                ivec2 _2646 = q_3 + ivec2(-1, 1);
                int _2653 = (((_2646.y + 5) * 26) + (_2646.x + 5)) * 3;
                vec3 _2662 = vec3(sMid[_2653], sMid[_2653 + 1], sMid[_2653 + 2]);
                int _2669 = (((_2644.y + 5) * 26) + (_2644.x + 5)) * 3;
                vec3 _2678 = vec3(sMid[_2669], sMid[_2669 + 1], sMid[_2669 + 2]);
                ivec2 _2679 = q_3 + ivec2(1);
                int _2686 = (((_2679.y + 5) * 26) + (_2679.x + 5)) * 3;
                vec3 _2695 = vec3(sMid[_2686], sMid[_2686 + 1], sMid[_2686 + 2]);
                int at_10 = (((q_3.y + 6) * 28) + (q_3.x + 6)) * 3;
                float _2705 = sHistory[at_10];
                int _2706 = at_10 + 1;
                float _2708 = sHistory[_2706];
                int _2709 = at_10 + 2;
                float _2711 = sHistory[_2709];
                vec3 _2721 = clamp(vec3(_2705, _2708, _2711), min(min(min(_2427, _2469), min(_2518, _2561)), min(min(_2597, _2639), min(min(_2662, _2678), _2695))), max(max(max(_2427, _2469), max(_2518, _2561)), max(max(_2597, _2639), max(max(_2662, _2678), _2695))));
                sHistory[at_10] = _2721.x;
                sHistory[_2706] = _2721.y;
                sHistory[_2709] = _2721.z;
                _9244 = _2561;
                _9245 = _2597;
                _9246 = _2639;
                _9399 = _2662;
                _9400 = _2678;
                _9401 = _2695;
            }
            else
            {
                _9244 = _2427;
                _9245 = _2469;
                _9246 = _2518;
                _9399 = _2561;
                _9400 = _2597;
                _9401 = _2639;
            }
            if (1 < _6961)
            {
                ivec2 c_6 = q_3 + ivec2(0, 1);
                ivec2 _2740 = q_3 + ivec2(0, 2);
                ivec2 _2742 = q_3 + ivec2(-1, 2);
                int _2749 = (((_2742.y + 5) * 26) + (_2742.x + 5)) * 3;
                vec3 _2758 = vec3(sMid[_2749], sMid[_2749 + 1], sMid[_2749 + 2]);
                int _2765 = (((_2740.y + 5) * 26) + (_2740.x + 5)) * 3;
                vec3 _2774 = vec3(sMid[_2765], sMid[_2765 + 1], sMid[_2765 + 2]);
                ivec2 _2775 = q_3 + ivec2(1, 2);
                int _2782 = (((_2775.y + 5) * 26) + (_2775.x + 5)) * 3;
                vec3 _2791 = vec3(sMid[_2782], sMid[_2782 + 1], sMid[_2782 + 2]);
                int at_11 = (((c_6.y + 6) * 28) + (c_6.x + 6)) * 3;
                float _2801 = sHistory[at_11];
                int _2802 = at_11 + 1;
                float _2804 = sHistory[_2802];
                int _2805 = at_11 + 2;
                float _2807 = sHistory[_2805];
                vec3 _2821 = clamp(vec3(_2801, _2804, _2807), min(min(min(_9244, _9245), min(_9246, _9399)), min(min(_9400, _9401), min(min(_2758, _2774), _2791))), max(max(max(_9244, _9245), max(_9246, _9399)), max(max(_9400, _9401), max(max(_2758, _2774), _2791))));
                sHistory[at_11] = _2821.x;
                sHistory[_2802] = _2821.y;
                sHistory[_2805] = _2821.z;
                _9244 = _9399;
                _9245 = _9400;
                _9246 = _9401;
                _9399 = _2758;
                _9400 = _2774;
                _9401 = _2791;
            }
            if (2 < _6961)
            {
                ivec2 c_7 = q_3 + ivec2(0, 2);
                ivec2 _2838 = q_3 + ivec2(0, 3);
                ivec2 _2840 = q_3 + ivec2(-1, 3);
                int _2847 = (((_2840.y + 5) * 26) + (_2840.x + 5)) * 3;
                vec3 _2856 = vec3(sMid[_2847], sMid[_2847 + 1], sMid[_2847 + 2]);
                int _2863 = (((_2838.y + 5) * 26) + (_2838.x + 5)) * 3;
                vec3 _2872 = vec3(sMid[_2863], sMid[_2863 + 1], sMid[_2863 + 2]);
                ivec2 _2873 = q_3 + ivec2(1, 3);
                int _2880 = (((_2873.y + 5) * 26) + (_2873.x + 5)) * 3;
                vec3 _2889 = vec3(sMid[_2880], sMid[_2880 + 1], sMid[_2880 + 2]);
                int at_12 = (((c_7.y + 6) * 28) + (c_7.x + 6)) * 3;
                float _2899 = sHistory[at_12];
                int _2900 = at_12 + 1;
                float _2902 = sHistory[_2900];
                int _2903 = at_12 + 2;
                float _2905 = sHistory[_2903];
                vec3 _2919 = clamp(vec3(_2899, _2902, _2905), min(min(min(_9244, _9245), min(_9246, _9399)), min(min(_9400, _9401), min(min(_2856, _2872), _2889))), max(max(max(_9244, _9245), max(_9246, _9399)), max(max(_9400, _9401), max(max(_2856, _2872), _2889))));
                sHistory[at_12] = _2919.x;
                sHistory[_2900] = _2919.y;
                sHistory[_2903] = _2919.z;
            }
        }
        barrier();
        int _7169 = int(gl_LocalInvocationIndex);
        int _7172 = (_7169 / 22) * 2;
        ivec2 q = ivec2(_7169 - 22 * (_7169 / 22), _7172) - ivec2(3);
        int _7177 = clamp(22 - _7172, 0, 2);
        vec3 _9978;
        vec3 _9979;
        vec3 _9980;
        vec3 _10036;
        vec3 _10037;
        vec3 _10038;
        if (_7177 > 0)
        {
            vec3 _2983 = vec3(sInClamped[((((q + ivec2(-1)).y + 4) * 24) + ((q + ivec2(-1)).x + 4)) * 3], sInClamped[(((((q + ivec2(-1)).y + 4) * 24) + ((q + ivec2(-1)).x + 4)) * 3) + 1], sInClamped[(((((q + ivec2(-1)).y + 4) * 24) + ((q + ivec2(-1)).x + 4)) * 3) + 2]);
            vec3 _3025 = vec3(sInClamped[((((q + ivec2(0, -1)).y + 4) * 24) + ((q + ivec2(0, -1)).x + 4)) * 3], sInClamped[(((((q + ivec2(0, -1)).y + 4) * 24) + ((q + ivec2(0, -1)).x + 4)) * 3) + 1], sInClamped[(((((q + ivec2(0, -1)).y + 4) * 24) + ((q + ivec2(0, -1)).x + 4)) * 3) + 2]);
            vec3 _3074 = vec3(sInClamped[((((q + ivec2(1, -1)).y + 4) * 24) + ((q + ivec2(1, -1)).x + 4)) * 3], sInClamped[(((((q + ivec2(1, -1)).y + 4) * 24) + ((q + ivec2(1, -1)).x + 4)) * 3) + 1], sInClamped[(((((q + ivec2(1, -1)).y + 4) * 24) + ((q + ivec2(1, -1)).x + 4)) * 3) + 2]);
            vec3 _3117 = vec3(sInClamped[((((q + ivec2(-1, 0)).y + 4) * 24) + ((q + ivec2(-1, 0)).x + 4)) * 3], sInClamped[(((((q + ivec2(-1, 0)).y + 4) * 24) + ((q + ivec2(-1, 0)).x + 4)) * 3) + 1], sInClamped[(((((q + ivec2(-1, 0)).y + 4) * 24) + ((q + ivec2(-1, 0)).x + 4)) * 3) + 2]);
            vec3 _3153 = vec3(sInClamped[(((q.y + 4) * 24) + (q.x + 4)) * 3], sInClamped[((((q.y + 4) * 24) + (q.x + 4)) * 3) + 1], sInClamped[((((q.y + 4) * 24) + (q.x + 4)) * 3) + 2]);
            vec3 _3195 = vec3(sInClamped[((((q + ivec2(1, 0)).y + 4) * 24) + ((q + ivec2(1, 0)).x + 4)) * 3], sInClamped[(((((q + ivec2(1, 0)).y + 4) * 24) + ((q + ivec2(1, 0)).x + 4)) * 3) + 1], sInClamped[(((((q + ivec2(1, 0)).y + 4) * 24) + ((q + ivec2(1, 0)).x + 4)) * 3) + 2]);
            vec3 _3244 = vec3(sHistory[((((q + ivec2(-1)).y + 6) * 28) + ((q + ivec2(-1)).x + 6)) * 3], sHistory[(((((q + ivec2(-1)).y + 6) * 28) + ((q + ivec2(-1)).x + 6)) * 3) + 1], sHistory[(((((q + ivec2(-1)).y + 6) * 28) + ((q + ivec2(-1)).x + 6)) * 3) + 2]);
            vec3 _3286 = vec3(sHistory[((((q + ivec2(0, -1)).y + 6) * 28) + ((q + ivec2(0, -1)).x + 6)) * 3], sHistory[(((((q + ivec2(0, -1)).y + 6) * 28) + ((q + ivec2(0, -1)).x + 6)) * 3) + 1], sHistory[(((((q + ivec2(0, -1)).y + 6) * 28) + ((q + ivec2(0, -1)).x + 6)) * 3) + 2]);
            vec3 _3334 = vec3(sHistory[((((q + ivec2(1, -1)).y + 6) * 28) + ((q + ivec2(1, -1)).x + 6)) * 3], sHistory[(((((q + ivec2(1, -1)).y + 6) * 28) + ((q + ivec2(1, -1)).x + 6)) * 3) + 1], sHistory[(((((q + ivec2(1, -1)).y + 6) * 28) + ((q + ivec2(1, -1)).x + 6)) * 3) + 2]);
            vec3 _3377 = vec3(sHistory[((((q + ivec2(-1, 0)).y + 6) * 28) + ((q + ivec2(-1, 0)).x + 6)) * 3], sHistory[(((((q + ivec2(-1, 0)).y + 6) * 28) + ((q + ivec2(-1, 0)).x + 6)) * 3) + 1], sHistory[(((((q + ivec2(-1, 0)).y + 6) * 28) + ((q + ivec2(-1, 0)).x + 6)) * 3) + 2]);
            vec3 _3413 = vec3(sHistory[(((q.y + 6) * 28) + (q.x + 6)) * 3], sHistory[((((q.y + 6) * 28) + (q.x + 6)) * 3) + 1], sHistory[((((q.y + 6) * 28) + (q.x + 6)) * 3) + 2]);
            vec3 _3455 = vec3(sHistory[((((q + ivec2(1, 0)).y + 6) * 28) + ((q + ivec2(1, 0)).x + 6)) * 3], sHistory[(((((q + ivec2(1, 0)).y + 6) * 28) + ((q + ivec2(1, 0)).x + 6)) * 3) + 1], sHistory[(((((q + ivec2(1, 0)).y + 6) * 28) + ((q + ivec2(1, 0)).x + 6)) * 3) + 2]);
            if (0 < _7177)
            {
                ivec2 _3460 = q + ivec2(0, 1);
                ivec2 _3462 = q + ivec2(-1, 1);
                int _3463 = _3462.y;
                int _3466 = _3462.x;
                int _3469 = (((_3463 + 4) * 24) + (_3466 + 4)) * 3;
                vec3 _3478 = vec3(sInClamped[_3469], sInClamped[_3469 + 1], sInClamped[_3469 + 2]);
                int _3479 = _3460.y;
                int _3482 = _3460.x;
                int _3485 = (((_3479 + 4) * 24) + (_3482 + 4)) * 3;
                vec3 _3494 = vec3(sInClamped[_3485], sInClamped[_3485 + 1], sInClamped[_3485 + 2]);
                ivec2 _3495 = q + ivec2(1);
                int _3496 = _3495.y;
                int _3499 = _3495.x;
                int _3502 = (((_3496 + 4) * 24) + (_3499 + 4)) * 3;
                vec3 _3511 = vec3(sInClamped[_3502], sInClamped[_3502 + 1], sInClamped[_3502 + 2]);
                int _3517 = (((_3463 + 6) * 28) + (_3466 + 6)) * 3;
                vec3 _3526 = vec3(sHistory[_3517], sHistory[_3517 + 1], sHistory[_3517 + 2]);
                int _3531 = (((_3479 + 6) * 28) + (_3482 + 6)) * 3;
                vec3 _3540 = vec3(sHistory[_3531], sHistory[_3531 + 1], sHistory[_3531 + 2]);
                int _3545 = (((_3496 + 6) * 28) + (_3499 + 6)) * 3;
                vec3 _3554 = vec3(sHistory[_3545], sHistory[_3545 + 1], sHistory[_3545 + 2]);
                int at_13 = (((q.y + 4) * 24) + (q.x + 4)) * 3;
                vec3 _10075 = _3025;
                vec3 _10076 = _3074;
                vec3 _10080 = _3117;
                vec3 _10081 = _3153;
                vec3 _10082 = _3195;
                vec3 _10086 = _3478;
                vec3 _10087 = _3494;
                vec3 _10088 = _3511;
                float _7266;
                if (false)
                {
                    _7266 = 0.5;
                }
                else
                {
                    _7266 = 0.25;
                }
                float _7267;
                if (false)
                {
                    _7267 = 0.5;
                }
                else
                {
                    _7267 = 0.25;
                }
                float _7281;
                if (true)
                {
                    _7281 = 0.5;
                }
                else
                {
                    _7281 = 0.25;
                }
                float _7282;
                if (false)
                {
                    _7282 = 0.5;
                }
                else
                {
                    _7282 = 0.25;
                }
                float _7296;
                if (false)
                {
                    _7296 = 0.5;
                }
                else
                {
                    _7296 = 0.25;
                }
                float _7297;
                if (false)
                {
                    _7297 = 0.5;
                }
                else
                {
                    _7297 = 0.25;
                }
                float _7311;
                if (false)
                {
                    _7311 = 0.5;
                }
                else
                {
                    _7311 = 0.25;
                }
                float _7312;
                if (true)
                {
                    _7312 = 0.5;
                }
                else
                {
                    _7312 = 0.25;
                }
                float _7326;
                if (true)
                {
                    _7326 = 0.5;
                }
                else
                {
                    _7326 = 0.25;
                }
                float _7327;
                if (true)
                {
                    _7327 = 0.5;
                }
                else
                {
                    _7327 = 0.25;
                }
                float _7341;
                if (false)
                {
                    _7341 = 0.5;
                }
                else
                {
                    _7341 = 0.25;
                }
                float _7342;
                if (true)
                {
                    _7342 = 0.5;
                }
                else
                {
                    _7342 = 0.25;
                }
                float _7356;
                if (false)
                {
                    _7356 = 0.5;
                }
                else
                {
                    _7356 = 0.25;
                }
                float _7357;
                if (false)
                {
                    _7357 = 0.5;
                }
                else
                {
                    _7357 = 0.25;
                }
                float _7371;
                if (true)
                {
                    _7371 = 0.5;
                }
                else
                {
                    _7371 = 0.25;
                }
                float _7372;
                if (false)
                {
                    _7372 = 0.5;
                }
                else
                {
                    _7372 = 0.25;
                }
                float _7386;
                if (false)
                {
                    _7386 = 0.5;
                }
                else
                {
                    _7386 = 0.25;
                }
                float _7387;
                if (false)
                {
                    _7387 = 0.5;
                }
                else
                {
                    _7387 = 0.25;
                }
                vec3 _7265 = ((((((((_2983 * (_7266 * _7267)) + (_10075 * (_7281 * _7282))) + (_10076 * (_7296 * _7297))) + (_10080 * (_7311 * _7312))) + (_10081 * (_7326 * _7327))) + (_10082 * (_7341 * _7342))) + (_10086 * (_7356 * _7357))) + (_10087 * (_7371 * _7372))) + (_10088 * (_7386 * _7387));
                sBlur[at_13] = _7265.x;
                sBlur[at_13 + 1] = _7265.y;
                sBlur[at_13 + 2] = _7265.z;
                int at_14 = (((q.y + 5) * 26) + (q.x + 5)) * 3;
                vec3 _10093 = _3286;
                vec3 _10094 = _3334;
                vec3 _10098 = _3377;
                vec3 _10099 = _3413;
                vec3 _10100 = _3455;
                vec3 _10104 = _3526;
                vec3 _10105 = _3540;
                vec3 _10106 = _3554;
                float _7447;
                if (false)
                {
                    _7447 = 0.5;
                }
                else
                {
                    _7447 = 0.25;
                }
                float _7448;
                if (false)
                {
                    _7448 = 0.5;
                }
                else
                {
                    _7448 = 0.25;
                }
                float _7462;
                if (true)
                {
                    _7462 = 0.5;
                }
                else
                {
                    _7462 = 0.25;
                }
                float _7463;
                if (false)
                {
                    _7463 = 0.5;
                }
                else
                {
                    _7463 = 0.25;
                }
                float _7477;
                if (false)
                {
                    _7477 = 0.5;
                }
                else
                {
                    _7477 = 0.25;
                }
                float _7478;
                if (false)
                {
                    _7478 = 0.5;
                }
                else
                {
                    _7478 = 0.25;
                }
                float _7492;
                if (false)
                {
                    _7492 = 0.5;
                }
                else
                {
                    _7492 = 0.25;
                }
                float _7493;
                if (true)
                {
                    _7493 = 0.5;
                }
                else
                {
                    _7493 = 0.25;
                }
                float _7507;
                if (true)
                {
                    _7507 = 0.5;
                }
                else
                {
                    _7507 = 0.25;
                }
                float _7508;
                if (true)
                {
                    _7508 = 0.5;
                }
                else
                {
                    _7508 = 0.25;
                }
                float _7522;
                if (false)
                {
                    _7522 = 0.5;
                }
                else
                {
                    _7522 = 0.25;
                }
                float _7523;
                if (true)
                {
                    _7523 = 0.5;
                }
                else
                {
                    _7523 = 0.25;
                }
                float _7537;
                if (false)
                {
                    _7537 = 0.5;
                }
                else
                {
                    _7537 = 0.25;
                }
                float _7538;
                if (false)
                {
                    _7538 = 0.5;
                }
                else
                {
                    _7538 = 0.25;
                }
                float _7552;
                if (true)
                {
                    _7552 = 0.5;
                }
                else
                {
                    _7552 = 0.25;
                }
                float _7553;
                if (false)
                {
                    _7553 = 0.5;
                }
                else
                {
                    _7553 = 0.25;
                }
                float _7567;
                if (false)
                {
                    _7567 = 0.5;
                }
                else
                {
                    _7567 = 0.25;
                }
                float _7568;
                if (false)
                {
                    _7568 = 0.5;
                }
                else
                {
                    _7568 = 0.25;
                }
                vec3 _7446 = ((((((((_3244 * (_7447 * _7448)) + (_10093 * (_7462 * _7463))) + (_10094 * (_7477 * _7478))) + (_10098 * (_7492 * _7493))) + (_10099 * (_7507 * _7508))) + (_10100 * (_7522 * _7523))) + (_10104 * (_7537 * _7538))) + (_10105 * (_7552 * _7553))) + (_10106 * (_7567 * _7568));
                sMid[at_14] = _7446.x;
                sMid[at_14 + 1] = _7446.y;
                sMid[at_14 + 2] = _7446.z;
                _9244 = _3117;
                _9245 = _3153;
                _9246 = _3195;
                _9399 = _3478;
                _9400 = _3494;
                _9401 = _3511;
                _9978 = _3377;
                _9979 = _3413;
                _9980 = _3455;
                _10036 = _3526;
                _10037 = _3540;
                _10038 = _3554;
            }
            else
            {
                _9244 = _2983;
                _9245 = _3025;
                _9246 = _3074;
                _9399 = _3117;
                _9400 = _3153;
                _9401 = _3195;
                _9978 = _3244;
                _9979 = _3286;
                _9980 = _3334;
                _10036 = _3377;
                _10037 = _3413;
                _10038 = _3455;
            }
            if (1 < _7177)
            {
                ivec2 c = q + ivec2(0, 1);
                ivec2 _3695 = q + ivec2(0, 2);
                ivec2 _3697 = q + ivec2(-1, 2);
                int _3698 = _3697.y;
                int _3701 = _3697.x;
                int _3704 = (((_3698 + 4) * 24) + (_3701 + 4)) * 3;
                int _3714 = _3695.y;
                int _3717 = _3695.x;
                int _3720 = (((_3714 + 4) * 24) + (_3717 + 4)) * 3;
                ivec2 _3730 = q + ivec2(1, 2);
                int _3731 = _3730.y;
                int _3734 = _3730.x;
                int _3737 = (((_3731 + 4) * 24) + (_3734 + 4)) * 3;
                int _3752 = (((_3698 + 6) * 28) + (_3701 + 6)) * 3;
                int _3766 = (((_3714 + 6) * 28) + (_3717 + 6)) * 3;
                int _3780 = (((_3731 + 6) * 28) + (_3734 + 6)) * 3;
                int _3791 = c.y;
                int _3794 = c.x;
                int at_15 = (((_3791 + 4) * 24) + (_3794 + 4)) * 3;
                vec3 _10111 = _9245;
                vec3 _10112 = _9246;
                vec3 _10116 = _9399;
                vec3 _10117 = _9400;
                vec3 _10118 = _9401;
                vec3 _10122 = vec3(sInClamped[_3704], sInClamped[_3704 + 1], sInClamped[_3704 + 2]);
                vec3 _10123 = vec3(sInClamped[_3720], sInClamped[_3720 + 1], sInClamped[_3720 + 2]);
                vec3 _10124 = vec3(sInClamped[_3737], sInClamped[_3737 + 1], sInClamped[_3737 + 2]);
                float _7642;
                if (false)
                {
                    _7642 = 0.5;
                }
                else
                {
                    _7642 = 0.25;
                }
                float _7643;
                if (false)
                {
                    _7643 = 0.5;
                }
                else
                {
                    _7643 = 0.25;
                }
                float _7657;
                if (true)
                {
                    _7657 = 0.5;
                }
                else
                {
                    _7657 = 0.25;
                }
                float _7658;
                if (false)
                {
                    _7658 = 0.5;
                }
                else
                {
                    _7658 = 0.25;
                }
                float _7672;
                if (false)
                {
                    _7672 = 0.5;
                }
                else
                {
                    _7672 = 0.25;
                }
                float _7673;
                if (false)
                {
                    _7673 = 0.5;
                }
                else
                {
                    _7673 = 0.25;
                }
                float _7687;
                if (false)
                {
                    _7687 = 0.5;
                }
                else
                {
                    _7687 = 0.25;
                }
                float _7688;
                if (true)
                {
                    _7688 = 0.5;
                }
                else
                {
                    _7688 = 0.25;
                }
                float _7702;
                if (true)
                {
                    _7702 = 0.5;
                }
                else
                {
                    _7702 = 0.25;
                }
                float _7703;
                if (true)
                {
                    _7703 = 0.5;
                }
                else
                {
                    _7703 = 0.25;
                }
                float _7717;
                if (false)
                {
                    _7717 = 0.5;
                }
                else
                {
                    _7717 = 0.25;
                }
                float _7718;
                if (true)
                {
                    _7718 = 0.5;
                }
                else
                {
                    _7718 = 0.25;
                }
                float _7732;
                if (false)
                {
                    _7732 = 0.5;
                }
                else
                {
                    _7732 = 0.25;
                }
                float _7733;
                if (false)
                {
                    _7733 = 0.5;
                }
                else
                {
                    _7733 = 0.25;
                }
                float _7747;
                if (true)
                {
                    _7747 = 0.5;
                }
                else
                {
                    _7747 = 0.25;
                }
                float _7748;
                if (false)
                {
                    _7748 = 0.5;
                }
                else
                {
                    _7748 = 0.25;
                }
                float _7762;
                if (false)
                {
                    _7762 = 0.5;
                }
                else
                {
                    _7762 = 0.25;
                }
                float _7763;
                if (false)
                {
                    _7763 = 0.5;
                }
                else
                {
                    _7763 = 0.25;
                }
                vec3 _7641 = ((((((((_9244 * (_7642 * _7643)) + (_10111 * (_7657 * _7658))) + (_10112 * (_7672 * _7673))) + (_10116 * (_7687 * _7688))) + (_10117 * (_7702 * _7703))) + (_10118 * (_7717 * _7718))) + (_10122 * (_7732 * _7733))) + (_10123 * (_7747 * _7748))) + (_10124 * (_7762 * _7763));
                sBlur[at_15] = _7641.x;
                sBlur[at_15 + 1] = _7641.y;
                sBlur[at_15 + 2] = _7641.z;
                int at_16 = (((_3791 + 5) * 26) + (_3794 + 5)) * 3;
                vec3 _10129 = _9979;
                vec3 _10130 = _9980;
                vec3 _10134 = _10036;
                vec3 _10135 = _10037;
                vec3 _10136 = _10038;
                vec3 _10140 = vec3(sHistory[_3752], sHistory[_3752 + 1], sHistory[_3752 + 2]);
                vec3 _10141 = vec3(sHistory[_3766], sHistory[_3766 + 1], sHistory[_3766 + 2]);
                vec3 _10142 = vec3(sHistory[_3780], sHistory[_3780 + 1], sHistory[_3780 + 2]);
                float _7823;
                if (false)
                {
                    _7823 = 0.5;
                }
                else
                {
                    _7823 = 0.25;
                }
                float _7824;
                if (false)
                {
                    _7824 = 0.5;
                }
                else
                {
                    _7824 = 0.25;
                }
                float _7838;
                if (true)
                {
                    _7838 = 0.5;
                }
                else
                {
                    _7838 = 0.25;
                }
                float _7839;
                if (false)
                {
                    _7839 = 0.5;
                }
                else
                {
                    _7839 = 0.25;
                }
                float _7853;
                if (false)
                {
                    _7853 = 0.5;
                }
                else
                {
                    _7853 = 0.25;
                }
                float _7854;
                if (false)
                {
                    _7854 = 0.5;
                }
                else
                {
                    _7854 = 0.25;
                }
                float _7868;
                if (false)
                {
                    _7868 = 0.5;
                }
                else
                {
                    _7868 = 0.25;
                }
                float _7869;
                if (true)
                {
                    _7869 = 0.5;
                }
                else
                {
                    _7869 = 0.25;
                }
                float _7883;
                if (true)
                {
                    _7883 = 0.5;
                }
                else
                {
                    _7883 = 0.25;
                }
                float _7884;
                if (true)
                {
                    _7884 = 0.5;
                }
                else
                {
                    _7884 = 0.25;
                }
                float _7898;
                if (false)
                {
                    _7898 = 0.5;
                }
                else
                {
                    _7898 = 0.25;
                }
                float _7899;
                if (true)
                {
                    _7899 = 0.5;
                }
                else
                {
                    _7899 = 0.25;
                }
                float _7913;
                if (false)
                {
                    _7913 = 0.5;
                }
                else
                {
                    _7913 = 0.25;
                }
                float _7914;
                if (false)
                {
                    _7914 = 0.5;
                }
                else
                {
                    _7914 = 0.25;
                }
                float _7928;
                if (true)
                {
                    _7928 = 0.5;
                }
                else
                {
                    _7928 = 0.25;
                }
                float _7929;
                if (false)
                {
                    _7929 = 0.5;
                }
                else
                {
                    _7929 = 0.25;
                }
                float _7943;
                if (false)
                {
                    _7943 = 0.5;
                }
                else
                {
                    _7943 = 0.25;
                }
                float _7944;
                if (false)
                {
                    _7944 = 0.5;
                }
                else
                {
                    _7944 = 0.25;
                }
                vec3 _7822 = ((((((((_9978 * (_7823 * _7824)) + (_10129 * (_7838 * _7839))) + (_10130 * (_7853 * _7854))) + (_10134 * (_7868 * _7869))) + (_10135 * (_7883 * _7884))) + (_10136 * (_7898 * _7899))) + (_10140 * (_7913 * _7914))) + (_10141 * (_7928 * _7929))) + (_10142 * (_7943 * _7944));
                sMid[at_16] = _7822.x;
                sMid[at_16 + 1] = _7822.y;
                sMid[at_16 + 2] = _7822.z;
            }
        }
        barrier();
        ivec2 _3842 = _343 + ivec2(-1);
        int _3850 = (((_3842.y + 4) * 24) + (_3842.x + 4)) * 3;
        int _3853 = _3850 + 1;
        int _3856 = _3850 + 2;
        vec3 s = vec3(sInClamped[_3850], sInClamped[_3853], sInClamped[_3856]);
        ivec2 _3866 = _343 + ivec2(0, -1);
        int _3874 = (((_3866.y + 4) * 24) + (_3866.x + 4)) * 3;
        int _3877 = _3874 + 1;
        int _3880 = _3874 + 2;
        vec3 s_1 = vec3(sInClamped[_3874], sInClamped[_3877], sInClamped[_3880]);
        ivec2 _3886 = _343 + ivec2(1, -1);
        int _3894 = (((_3886.y + 4) * 24) + (_3886.x + 4)) * 3;
        int _3897 = _3894 + 1;
        int _3900 = _3894 + 2;
        vec3 s_2 = vec3(sInClamped[_3894], sInClamped[_3897], sInClamped[_3900]);
        ivec2 _3906 = _343 + ivec2(-1, 0);
        int _3914 = (((_3906.y + 4) * 24) + (_3906.x + 4)) * 3;
        int _3917 = _3914 + 1;
        int _3920 = _3914 + 2;
        vec3 s_3 = vec3(sInClamped[_3914], sInClamped[_3917], sInClamped[_3920]);
        int _3930 = (((_480 + 4) * 24) + (_483 + 4)) * 3;
        int _3933 = _3930 + 1;
        int _3936 = _3930 + 2;
        vec3 s_4 = vec3(sInClamped[_3930], sInClamped[_3933], sInClamped[_3936]);
        ivec2 _3942 = _343 + ivec2(1, 0);
        int _3950 = (((_3942.y + 4) * 24) + (_3942.x + 4)) * 3;
        int _3953 = _3950 + 1;
        int _3956 = _3950 + 2;
        vec3 s_5 = vec3(sInClamped[_3950], sInClamped[_3953], sInClamped[_3956]);
        ivec2 _3962 = _343 + ivec2(-1, 1);
        int _3970 = (((_3962.y + 4) * 24) + (_3962.x + 4)) * 3;
        int _3973 = _3970 + 1;
        int _3976 = _3970 + 2;
        vec3 s_6 = vec3(sInClamped[_3970], sInClamped[_3973], sInClamped[_3976]);
        ivec2 _3982 = _343 + ivec2(0, 1);
        int _3990 = (((_3982.y + 4) * 24) + (_3982.x + 4)) * 3;
        int _3993 = _3990 + 1;
        int _3996 = _3990 + 2;
        vec3 s_7 = vec3(sInClamped[_3990], sInClamped[_3993], sInClamped[_3996]);
        ivec2 _4002 = _343 + ivec2(1);
        int _4010 = (((_4002.y + 4) * 24) + (_4002.x + 4)) * 3;
        int _4013 = _4010 + 1;
        int _4016 = _4010 + 2;
        vec3 s_8 = vec3(sInClamped[_4010], sInClamped[_4013], sInClamped[_4016]);
        float _4023 = sBlur[_3930];
        float _4025 = sBlur[_3933];
        float _4027 = sBlur[_3936];
        int _4033 = (((_480 + 5) * 26) + (_483 + 5)) * 3;
        float _4035 = sMid[_4033];
        float _4038 = sMid[_4033 + 1];
        float _4041 = sMid[_4033 + 2];
        int _7962 = int(gl_LocalInvocationIndex);
        int _7965 = (_7962 / 20) * 2;
        ivec2 q4 = ivec2(_7962 - 20 * (_7962 / 20), _7965) - ivec2(2);
        int _7970 = clamp(20 - _7965, 0, 2);
        vec3 _10146;
        vec3 _10147;
        vec3 _10148;
        vec3 _10171;
        vec3 _10172;
        vec3 _10173;
        if (_7970 > 0)
        {
            _9244 = vec3(sInClamped[((((q4 + ivec2(-1, 0)).y + 4) * 24) + ((q4 + ivec2(-1, 0)).x + 4)) * 3], sInClamped[(((((q4 + ivec2(-1, 0)).y + 4) * 24) + ((q4 + ivec2(-1, 0)).x + 4)) * 3) + 1], sInClamped[(((((q4 + ivec2(-1, 0)).y + 4) * 24) + ((q4 + ivec2(-1, 0)).x + 4)) * 3) + 2]);
            _9245 = vec3(sInClamped[(((q4.y + 4) * 24) + (q4.x + 4)) * 3], sInClamped[((((q4.y + 4) * 24) + (q4.x + 4)) * 3) + 1], sInClamped[((((q4.y + 4) * 24) + (q4.x + 4)) * 3) + 2]);
            _9246 = vec3(sInClamped[((((q4 + ivec2(1, 0)).y + 4) * 24) + ((q4 + ivec2(1, 0)).x + 4)) * 3], sInClamped[(((((q4 + ivec2(1, 0)).y + 4) * 24) + ((q4 + ivec2(1, 0)).x + 4)) * 3) + 1], sInClamped[(((((q4 + ivec2(1, 0)).y + 4) * 24) + ((q4 + ivec2(1, 0)).x + 4)) * 3) + 2]);
            _9399 = vec3(sInput[((((q4 + ivec2(-1, 0)).y + 6) * 28) + ((q4 + ivec2(-1, 0)).x + 6)) * 3], sInput[(((((q4 + ivec2(-1, 0)).y + 6) * 28) + ((q4 + ivec2(-1, 0)).x + 6)) * 3) + 1], sInput[(((((q4 + ivec2(-1, 0)).y + 6) * 28) + ((q4 + ivec2(-1, 0)).x + 6)) * 3) + 2]);
            _9400 = vec3(sInput[(((q4.y + 6) * 28) + (q4.x + 6)) * 3], sInput[((((q4.y + 6) * 28) + (q4.x + 6)) * 3) + 1], sInput[((((q4.y + 6) * 28) + (q4.x + 6)) * 3) + 2]);
            _9401 = vec3(sInput[((((q4 + ivec2(1, 0)).y + 6) * 28) + ((q4 + ivec2(1, 0)).x + 6)) * 3], sInput[(((((q4 + ivec2(1, 0)).y + 6) * 28) + ((q4 + ivec2(1, 0)).x + 6)) * 3) + 1], sInput[(((((q4 + ivec2(1, 0)).y + 6) * 28) + ((q4 + ivec2(1, 0)).x + 6)) * 3) + 2]);
            _9978 = vec3(sInClamped[((((q4 + ivec2(-1)).y + 4) * 24) + ((q4 + ivec2(-1)).x + 4)) * 3], sInClamped[(((((q4 + ivec2(-1)).y + 4) * 24) + ((q4 + ivec2(-1)).x + 4)) * 3) + 1], sInClamped[(((((q4 + ivec2(-1)).y + 4) * 24) + ((q4 + ivec2(-1)).x + 4)) * 3) + 2]);
            _9979 = vec3(sInClamped[((((q4 + ivec2(0, -1)).y + 4) * 24) + ((q4 + ivec2(0, -1)).x + 4)) * 3], sInClamped[(((((q4 + ivec2(0, -1)).y + 4) * 24) + ((q4 + ivec2(0, -1)).x + 4)) * 3) + 1], sInClamped[(((((q4 + ivec2(0, -1)).y + 4) * 24) + ((q4 + ivec2(0, -1)).x + 4)) * 3) + 2]);
            _9980 = vec3(sInClamped[((((q4 + ivec2(1, -1)).y + 4) * 24) + ((q4 + ivec2(1, -1)).x + 4)) * 3], sInClamped[(((((q4 + ivec2(1, -1)).y + 4) * 24) + ((q4 + ivec2(1, -1)).x + 4)) * 3) + 1], sInClamped[(((((q4 + ivec2(1, -1)).y + 4) * 24) + ((q4 + ivec2(1, -1)).x + 4)) * 3) + 2]);
            _10036 = vec3(sBlur[((((q4 + ivec2(-1)).y + 4) * 24) + ((q4 + ivec2(-1)).x + 4)) * 3], sBlur[(((((q4 + ivec2(-1)).y + 4) * 24) + ((q4 + ivec2(-1)).x + 4)) * 3) + 1], sBlur[(((((q4 + ivec2(-1)).y + 4) * 24) + ((q4 + ivec2(-1)).x + 4)) * 3) + 2]);
            _10037 = vec3(sBlur[((((q4 + ivec2(0, -1)).y + 4) * 24) + ((q4 + ivec2(0, -1)).x + 4)) * 3], sBlur[(((((q4 + ivec2(0, -1)).y + 4) * 24) + ((q4 + ivec2(0, -1)).x + 4)) * 3) + 1], sBlur[(((((q4 + ivec2(0, -1)).y + 4) * 24) + ((q4 + ivec2(0, -1)).x + 4)) * 3) + 2]);
            _10038 = vec3(sBlur[((((q4 + ivec2(1, -1)).y + 4) * 24) + ((q4 + ivec2(1, -1)).x + 4)) * 3], sBlur[(((((q4 + ivec2(1, -1)).y + 4) * 24) + ((q4 + ivec2(1, -1)).x + 4)) * 3) + 1], sBlur[(((((q4 + ivec2(1, -1)).y + 4) * 24) + ((q4 + ivec2(1, -1)).x + 4)) * 3) + 2]);
            _10146 = vec3(sBlur[((((q4 + ivec2(-1, 0)).y + 4) * 24) + ((q4 + ivec2(-1, 0)).x + 4)) * 3], sBlur[(((((q4 + ivec2(-1, 0)).y + 4) * 24) + ((q4 + ivec2(-1, 0)).x + 4)) * 3) + 1], sBlur[(((((q4 + ivec2(-1, 0)).y + 4) * 24) + ((q4 + ivec2(-1, 0)).x + 4)) * 3) + 2]);
            _10147 = vec3(sBlur[(((q4.y + 4) * 24) + (q4.x + 4)) * 3], sBlur[((((q4.y + 4) * 24) + (q4.x + 4)) * 3) + 1], sBlur[((((q4.y + 4) * 24) + (q4.x + 4)) * 3) + 2]);
            _10148 = vec3(sBlur[((((q4 + ivec2(1, 0)).y + 4) * 24) + ((q4 + ivec2(1, 0)).x + 4)) * 3], sBlur[(((((q4 + ivec2(1, 0)).y + 4) * 24) + ((q4 + ivec2(1, 0)).x + 4)) * 3) + 1], sBlur[(((((q4 + ivec2(1, 0)).y + 4) * 24) + ((q4 + ivec2(1, 0)).x + 4)) * 3) + 2]);
            _10171 = vec3(sInput[((((q4 + ivec2(-1)).y + 6) * 28) + ((q4 + ivec2(-1)).x + 6)) * 3], sInput[(((((q4 + ivec2(-1)).y + 6) * 28) + ((q4 + ivec2(-1)).x + 6)) * 3) + 1], sInput[(((((q4 + ivec2(-1)).y + 6) * 28) + ((q4 + ivec2(-1)).x + 6)) * 3) + 2]);
            _10172 = vec3(sInput[((((q4 + ivec2(0, -1)).y + 6) * 28) + ((q4 + ivec2(0, -1)).x + 6)) * 3], sInput[(((((q4 + ivec2(0, -1)).y + 6) * 28) + ((q4 + ivec2(0, -1)).x + 6)) * 3) + 1], sInput[(((((q4 + ivec2(0, -1)).y + 6) * 28) + ((q4 + ivec2(0, -1)).x + 6)) * 3) + 2]);
            _10173 = vec3(sInput[((((q4 + ivec2(1, -1)).y + 6) * 28) + ((q4 + ivec2(1, -1)).x + 6)) * 3], sInput[(((((q4 + ivec2(1, -1)).y + 6) * 28) + ((q4 + ivec2(1, -1)).x + 6)) * 3) + 1], sInput[(((((q4 + ivec2(1, -1)).y + 6) * 28) + ((q4 + ivec2(1, -1)).x + 6)) * 3) + 2]);
        }
        else
        {
            _9244 = vec3(0.0);
            _9245 = vec3(0.0);
            _9246 = vec3(0.0);
            _9399 = vec3(0.0);
            _9400 = vec3(0.0);
            _9401 = vec3(0.0);
            _9978 = vec3(0.0);
            _9979 = vec3(0.0);
            _9980 = vec3(0.0);
            _10036 = vec3(0.0);
            _10037 = vec3(0.0);
            _10038 = vec3(0.0);
            _10146 = vec3(0.0);
            _10147 = vec3(0.0);
            _10148 = vec3(0.0);
            _10171 = vec3(0.0);
            _10172 = vec3(0.0);
            _10173 = vec3(0.0);
        }
        {
            vec3 boxLo;
            vec3 boxHi;
            int _115;
            ivec2 _116;
            ivec2 _117;
            ivec2 _118;
            {
                {
                    if (0 >= _7970)
                    {
                        _115 = 0;
                    }
                    else
                    {
                        ivec2 _4861 = q4 + ivec2(0, 1);
                        ivec2 _4863 = q4 + ivec2(-1, 1);
                        int _4865 = _4863.y;
                        int _4868 = _4863.x;
                        int _4871 = (((_4865 + 4) * 24) + (_4868 + 4)) * 3;
                        int _4874 = _4871 + 1;
                        int _4877 = _4871 + 2;
                        vec3 _4880 = vec3(sInClamped[_4871], sInClamped[_4874], sInClamped[_4877]);
                        int _4881 = _4861.y;
                        int _4884 = _4861.x;
                        int _4887 = (((_4881 + 4) * 24) + (_4884 + 4)) * 3;
                        int _4890 = _4887 + 1;
                        int _4893 = _4887 + 2;
                        vec3 _4896 = vec3(sInClamped[_4887], sInClamped[_4890], sInClamped[_4893]);
                        ivec2 _4897 = q4 + ivec2(1);
                        int _4899 = _4897.y;
                        int _4902 = _4897.x;
                        int _4905 = (((_4899 + 4) * 24) + (_4902 + 4)) * 3;
                        int _4908 = _4905 + 1;
                        int _4911 = _4905 + 2;
                        vec3 _4914 = vec3(sInClamped[_4905], sInClamped[_4908], sInClamped[_4911]);
                        vec3 _4922 = vec3(sBlur[_4871], sBlur[_4874], sBlur[_4877]);
                        vec3 _4929 = vec3(sBlur[_4887], sBlur[_4890], sBlur[_4893]);
                        vec3 _4936 = vec3(sBlur[_4905], sBlur[_4908], sBlur[_4911]);
                        int _4942 = (((_4865 + 6) * 28) + (_4868 + 6)) * 3;
                        vec3 _4951 = vec3(sInput[_4942], sInput[_4942 + 1], sInput[_4942 + 2]);
                        int _4956 = (((_4881 + 6) * 28) + (_4884 + 6)) * 3;
                        vec3 _4965 = vec3(sInput[_4956], sInput[_4956 + 1], sInput[_4956 + 2]);
                        int _4970 = (((_4899 + 6) * 28) + (_4902 + 6)) * 3;
                        vec3 _4979 = vec3(sInput[_4970], sInput[_4970 + 1], sInput[_4970 + 2]);
                        int _4987 = (((q4.y + 5) * 26) + (q4.x + 5)) * 3;
                        int _4990 = _4987 + 1;
                        int _4993 = _4987 + 2;
                        vec3 fh = vec3(sMid[_4987], sMid[_4990], sMid[_4993]);
                        vec3 _8124 = min(min(min(_10036, _10037), min(_10038, _10146)), min(min(_10147, _10148), min(min(_4922, _4929), _4936)));
                        vec3 _8152 = max(max(max(_10036, _10037), max(_10038, _10146)), max(max(_10147, _10148), max(max(_4922, _4929), _4936)));
                        if (p.control.w > 0.0)
                        {
                            float _5163 = clamp(texelFetch(_10526, ivec3(clamp(origin + q4, ivec2(0), _329), 0).xy, 0).y * p.control.w, 0.0, 1.0);
                            if (_5163 > 0.0078740157186985015869140625)
                            {
                                ivec2 _5167 = q4 + ivec2(-1);
                                int _5174 = (((_5167.y + 5) * 26) + (_5167.x + 5)) * 3;
                                vec3 b = vec3(sMid[_5174], sMid[_5174 + 1], sMid[_5174 + 2]);
                                ivec2 _5186 = q4 + ivec2(0, -1);
                                int _5193 = (((_5186.y + 5) * 26) + (_5186.x + 5)) * 3;
                                vec3 b_1 = vec3(sMid[_5193], sMid[_5193 + 1], sMid[_5193 + 2]);
                                ivec2 _5205 = q4 + ivec2(1, -1);
                                int _5212 = (((_5205.y + 5) * 26) + (_5205.x + 5)) * 3;
                                vec3 b_2 = vec3(sMid[_5212], sMid[_5212 + 1], sMid[_5212 + 2]);
                                ivec2 _5224 = q4 + ivec2(-1, 0);
                                int _5231 = (((_5224.y + 5) * 26) + (_5224.x + 5)) * 3;
                                vec3 b_3 = vec3(sMid[_5231], sMid[_5231 + 1], sMid[_5231 + 2]);
                                vec3 b_4 = vec3(sMid[_4987], sMid[_4990], sMid[_4993]);
                                ivec2 _5249 = q4 + ivec2(1, 0);
                                int _5256 = (((_5249.y + 5) * 26) + (_5249.x + 5)) * 3;
                                vec3 b_5 = vec3(sMid[_5256], sMid[_5256 + 1], sMid[_5256 + 2]);
                                ivec2 _5268 = q4 + ivec2(-1, 1);
                                int _5275 = (((_5268.y + 5) * 26) + (_5268.x + 5)) * 3;
                                vec3 b_6 = vec3(sMid[_5275], sMid[_5275 + 1], sMid[_5275 + 2]);
                                ivec2 _5287 = q4 + ivec2(0, 1);
                                int _5294 = (((_5287.y + 5) * 26) + (_5287.x + 5)) * 3;
                                vec3 b_7 = vec3(sMid[_5294], sMid[_5294 + 1], sMid[_5294 + 2]);
                                ivec2 _5306 = q4 + ivec2(1);
                                int _5313 = (((_5306.y + 5) * 26) + (_5306.x + 5)) * 3;
                                vec3 b_8 = vec3(sMid[_5313], sMid[_5313 + 1], sMid[_5313 + 2]);
                                vec3 _5326 = vec3(_5163);
                                boxLo = mix(_8124, min(_8124, min(min(min(min(min(min(min(min(min(vec3(1000000015047466219876688855040.0), b), b_1), b_2), b_3), b_4), b_5), b_6), b_7), b_8)), _5326);
                                boxHi = mix(_8152, max(_8152, max(max(max(max(max(max(max(max(max(vec3(-1000000015047466219876688855040.0), b), b_1), b_2), b_3), b_4), b_5), b_6), b_7), b_8)), _5326);
                            }
                            else
                            {
                                boxLo = _8124;
                                boxHi = _8152;
                            }
                        }
                        else
                        {
                            boxLo = _8124;
                            boxHi = _8152;
                        }
                        vec3 err = max(max(vec3(0.00048828125), min(abs(((abs(_9400 - _9245) * 9.0) - ((((((((abs(_10171 - _9978) + abs(_10172 - _9979)) + abs(_10173 - _9980)) + abs(_9399 - _9244)) + abs(_9400 - _9245)) + abs(_9401 - _9246)) + abs(_4951 - _4880)) + abs(_4965 - _4896)) + abs(_4979 - _4914))) * vec3(0.125)), abs(((_9245 * 9.0) - ((((((((_9978 + _9979) + _9980) + _9244) + _9245) + _9246) + _4880) + _4896) + _4914)) * vec3(0.125)))), (max(max(max(_9978, _9979), max(_9980, _9244)), max(max(_9245, _9246), max(max(_4880, _4896), _4914))) - min(min(min(_9978, _9979), min(_9980, _9244)), min(min(_9245, _9246), min(min(_4880, _4896), _4914)))) * vec3(0.0625)) + vec3(0.00048828125);
                        vec3 _5371 = abs(clamp(fh, boxLo - err, boxHi + err) - fh);
                        int at_17 = (((q4.y + 6) * 28) + (q4.x + 6)) * 3;
                        sHistory[at_17] = _5371.x;
                        sHistory[at_17 + 1] = _5371.y;
                        sHistory[at_17 + 2] = _5371.z;
                        _115 = 2;
                        _116 = ivec2(0, 1);
                        _117 = ivec2(-1, 0);
                        _118 = ivec2(1, 0);
                        _9978 = _4880;
                        _9979 = _4896;
                        _9980 = _4914;
                        _10036 = _4951;
                        _10037 = _4965;
                        _10038 = _4979;
                        _10171 = _4922;
                        _10172 = _4929;
                        _10173 = _4936;
                    }
                }
                if (!(_115 != 2))
                {
                    _115 = 1;
                }
            }
            if (!(_115 != 1))
            {
                {
                    {
                        if (1 >= _7970)
                        {
                            _115 = 0;
                        }
                        else
                        {
                            ivec2 q_4 = q4 + ivec2(0, 1);
                            ivec2 _5418 = q_4 + _116;
                            ivec2 _5420 = _5418 + _117;
                            int _5421 = _5420.y;
                            int _5424 = _5420.x;
                            int _5427 = (((_5421 + 4) * 24) + (_5424 + 4)) * 3;
                            int _5430 = _5427 + 1;
                            int _5433 = _5427 + 2;
                            vec3 _5436 = vec3(sInClamped[_5427], sInClamped[_5430], sInClamped[_5433]);
                            int _5437 = _5418.y;
                            int _5440 = _5418.x;
                            int _5443 = (((_5437 + 4) * 24) + (_5440 + 4)) * 3;
                            int _5446 = _5443 + 1;
                            int _5449 = _5443 + 2;
                            vec3 _5452 = vec3(sInClamped[_5443], sInClamped[_5446], sInClamped[_5449]);
                            ivec2 _5454 = _5418 + _118;
                            int _5455 = _5454.y;
                            int _5458 = _5454.x;
                            int _5461 = (((_5455 + 4) * 24) + (_5458 + 4)) * 3;
                            int _5464 = _5461 + 1;
                            int _5467 = _5461 + 2;
                            vec3 _5470 = vec3(sInClamped[_5461], sInClamped[_5464], sInClamped[_5467]);
                            vec3 _5478 = vec3(sBlur[_5427], sBlur[_5430], sBlur[_5433]);
                            vec3 _5485 = vec3(sBlur[_5443], sBlur[_5446], sBlur[_5449]);
                            vec3 _5492 = vec3(sBlur[_5461], sBlur[_5464], sBlur[_5467]);
                            int _5498 = (((_5421 + 6) * 28) + (_5424 + 6)) * 3;
                            int _5512 = (((_5437 + 6) * 28) + (_5440 + 6)) * 3;
                            int _5526 = (((_5455 + 6) * 28) + (_5458 + 6)) * 3;
                            int _5537 = q_4.y;
                            int _5540 = q_4.x;
                            int _5543 = (((_5537 + 5) * 26) + (_5540 + 5)) * 3;
                            int _5546 = _5543 + 1;
                            int _5549 = _5543 + 2;
                            vec3 fh_1 = vec3(sMid[_5543], sMid[_5546], sMid[_5549]);
                            vec3 _8349 = min(min(min(_10146, _10147), min(_10148, _10171)), min(min(_10172, _10173), min(min(_5478, _5485), _5492)));
                            vec3 _8377 = max(max(max(_10146, _10147), max(_10148, _10171)), max(max(_10172, _10173), max(max(_5478, _5485), _5492)));
                            if (p.control.w > 0.0)
                            {
                                float _5614 = clamp(texelFetch(_10526, ivec3(clamp(origin + q_4, ivec2(0), _329), 0).xy, 0).y * p.control.w, 0.0, 1.0);
                                if (_5614 > 0.0078740157186985015869140625)
                                {
                                    ivec2 _5617 = q4 + ivec2(-1, 0);
                                    int _5624 = (((_5617.y + 5) * 26) + (_5617.x + 5)) * 3;
                                    vec3 b_9 = vec3(sMid[_5624], sMid[_5624 + 1], sMid[_5624 + 2]);
                                    int _5643 = (((q4.y + 5) * 26) + (q4.x + 5)) * 3;
                                    vec3 b_10 = vec3(sMid[_5643], sMid[_5643 + 1], sMid[_5643 + 2]);
                                    ivec2 _5655 = q4 + ivec2(1, 0);
                                    int _5662 = (((_5655.y + 5) * 26) + (_5655.x + 5)) * 3;
                                    vec3 b_11 = vec3(sMid[_5662], sMid[_5662 + 1], sMid[_5662 + 2]);
                                    ivec2 _5674 = q4 + ivec2(-1, 1);
                                    int _5681 = (((_5674.y + 5) * 26) + (_5674.x + 5)) * 3;
                                    vec3 b_12 = vec3(sMid[_5681], sMid[_5681 + 1], sMid[_5681 + 2]);
                                    vec3 b_13 = vec3(sMid[_5543], sMid[_5546], sMid[_5549]);
                                    ivec2 _5699 = q4 + ivec2(1);
                                    int _5706 = (((_5699.y + 5) * 26) + (_5699.x + 5)) * 3;
                                    vec3 b_14 = vec3(sMid[_5706], sMid[_5706 + 1], sMid[_5706 + 2]);
                                    ivec2 _5718 = q4 + ivec2(-1, 2);
                                    int _5725 = (((_5718.y + 5) * 26) + (_5718.x + 5)) * 3;
                                    vec3 b_15 = vec3(sMid[_5725], sMid[_5725 + 1], sMid[_5725 + 2]);
                                    ivec2 _5737 = q4 + ivec2(0, 2);
                                    int _5744 = (((_5737.y + 5) * 26) + (_5737.x + 5)) * 3;
                                    vec3 b_16 = vec3(sMid[_5744], sMid[_5744 + 1], sMid[_5744 + 2]);
                                    ivec2 _5756 = q4 + ivec2(1, 2);
                                    int _5763 = (((_5756.y + 5) * 26) + (_5756.x + 5)) * 3;
                                    vec3 b_17 = vec3(sMid[_5763], sMid[_5763 + 1], sMid[_5763 + 2]);
                                    vec3 _5776 = vec3(_5614);
                                    boxLo = mix(_8349, min(_8349, min(min(min(min(min(min(min(min(min(vec3(1000000015047466219876688855040.0), b_9), b_10), b_11), b_12), b_13), b_14), b_15), b_16), b_17)), _5776);
                                    boxHi = mix(_8377, max(_8377, max(max(max(max(max(max(max(max(max(vec3(-1000000015047466219876688855040.0), b_9), b_10), b_11), b_12), b_13), b_14), b_15), b_16), b_17)), _5776);
                                }
                                else
                                {
                                    boxLo = _8349;
                                    boxHi = _8377;
                                }
                            }
                            else
                            {
                                boxLo = _8349;
                                boxHi = _8377;
                            }
                            vec3 _5799 = (abs(_10037 - _9979) * 9.0) - ((((((((abs(_9399 - _9244) + abs(_9400 - _9245)) + abs(_9401 - _9246)) + abs(_10036 - _9978)) + abs(_10037 - _9979)) + abs(_10038 - _9980)) + abs(vec3(sInput[_5498], sInput[_5498 + 1], sInput[_5498 + 2]) - _5436)) + abs(vec3(sInput[_5512], sInput[_5512 + 1], sInput[_5512 + 2]) - _5452)) + abs(vec3(sInput[_5526], sInput[_5526 + 1], sInput[_5526 + 2]) - _5470));
                            vec3 err_1 = max(max(vec3(0.00048828125), min(abs(_5799 * vec3(0.125)), abs(((_9979 * 9.0) - ((((((((_9244 + _9245) + _9246) + _9978) + _9979) + _9980) + _5436) + _5452) + _5470)) * vec3(0.125)))), (max(max(max(_9244, _9245), max(_9246, _9978)), max(max(_9979, _9980), max(max(_5436, _5452), _5470))) - min(min(min(_9244, _9245), min(_9246, _9978)), min(min(_9979, _9980), min(min(_5436, _5452), _5470)))) * vec3(0.0625)) + vec3(0.00048828125);
                            vec3 _5816 = abs(clamp(fh_1, boxLo - err_1, boxHi + err_1) - fh_1);
                            int at_18 = (((_5537 + 6) * 28) + (_5540 + 6)) * 3;
                            sHistory[at_18] = _5816.x;
                            sHistory[at_18 + 1] = _5816.y;
                            sHistory[at_18 + 2] = _5816.z;
                            _115 = 2;
                        }
                    }
                    if (!(_115 != 2))
                    {
                        _115 = 1;
                    }
                }
                if (_115 != 1)
                {
                }
            }
        }
        barrier();
        i = gl_LocalInvocationIndex;
        for (;;)
        {
            if (!(i < 324u))
            {
                break;
            }
            int _8480 = int(i);
            ivec2 _8485 = ivec2(_8480 - 18 * (_8480 / 18), _8480 / 18) - ivec2(1);
            ivec2 _5861 = _8485 + ivec2(-1);
            int _5868 = (((_5861.y + 6) * 28) + (_5861.x + 6)) * 3;
            vec3 _5877 = vec3(sHistory[_5868], sHistory[_5868 + 1], sHistory[_5868 + 2]);
            ivec2 _5880 = _8485 + ivec2(0, -1);
            int _5887 = (((_5880.y + 6) * 28) + (_5880.x + 6)) * 3;
            vec3 _5896 = vec3(sHistory[_5887], sHistory[_5887 + 1], sHistory[_5887 + 2]);
            ivec2 _5899 = _8485 + ivec2(1, -1);
            int _5906 = (((_5899.y + 6) * 28) + (_5899.x + 6)) * 3;
            vec3 _5915 = vec3(sHistory[_5906], sHistory[_5906 + 1], sHistory[_5906 + 2]);
            ivec2 _5918 = _8485 + ivec2(-1, 0);
            int _5925 = (((_5918.y + 6) * 28) + (_5918.x + 6)) * 3;
            vec3 _5934 = vec3(sHistory[_5925], sHistory[_5925 + 1], sHistory[_5925 + 2]);
            int _5937 = _8485.y;
            int _5940 = _8485.x;
            int _5943 = (((_5937 + 6) * 28) + (_5940 + 6)) * 3;
            vec3 _5952 = vec3(sHistory[_5943], sHistory[_5943 + 1], sHistory[_5943 + 2]);
            ivec2 _5955 = _8485 + ivec2(1, 0);
            int _5962 = (((_5955.y + 6) * 28) + (_5955.x + 6)) * 3;
            vec3 _5971 = vec3(sHistory[_5962], sHistory[_5962 + 1], sHistory[_5962 + 2]);
            ivec2 _5974 = _8485 + ivec2(-1, 1);
            int _5981 = (((_5974.y + 6) * 28) + (_5974.x + 6)) * 3;
            vec3 _5990 = vec3(sHistory[_5981], sHistory[_5981 + 1], sHistory[_5981 + 2]);
            ivec2 _5994 = _8485 + ivec2(0, 1);
            int _6001 = (((_5994.y + 6) * 28) + (_5994.x + 6)) * 3;
            vec3 _6010 = vec3(sHistory[_6001], sHistory[_6001 + 1], sHistory[_6001 + 2]);
            ivec2 _6014 = _8485 + ivec2(1);
            int _6021 = (((_6014.y + 6) * 28) + (_6014.x + 6)) * 3;
            vec3 _6030 = vec3(sHistory[_6021], sHistory[_6021 + 1], sHistory[_6021 + 2]);
            int at_19 = (((_5937 + 4) * 24) + (_5940 + 4)) * 3;
            vec3 _8506 = min(_5896, _5915);
            vec3 _8507 = max(_5896, _5915);
            vec3 _8508 = min(_5952, _5971);
            vec3 _8509 = max(_5952, _5971);
            vec3 _8510 = min(_6010, _6030);
            vec3 _8511 = max(_6010, _6030);
            vec3 _8513 = max(_5877, _8506);
            vec3 _8515 = max(_5934, _8508);
            vec3 _8517 = max(_5990, _8510);
            vec3 _8520 = min(_8515, _8509);
            vec3 _8522 = min(_8517, _8511);
            vec3 _8534 = min(max(_8513, _8507), min(max(_8515, _8509), max(_8517, _8511)));
            vec3 _8536 = min(max(min(_8513, _8507), min(_8520, _8522)), max(_8520, _8522));
            vec3 _8542 = min(max(max(max(min(_5877, _8506), min(_5934, _8508)), min(_5990, _8510)), min(_8536, _8534)), max(_8536, _8534));
            sBlur[at_19] = _8542.x;
            sBlur[at_19 + 1] = _8542.y;
            sBlur[at_19 + 2] = _8542.z;
            i += 256u;
            continue;
        }
        barrier();
        bool _168;
        if (px.x >= _326.x)
        {
            _168 = true;
        }
        else
        {
            _168 = px.y >= _326.y;
        }
        if (!(_168))
        {
            vec3 _6188 = max(max(max(max(max(max(max(vec3(0.0), vec3(sBlur[_3850], sBlur[_3853], sBlur[_3856])), vec3(sBlur[_3874], sBlur[_3877], sBlur[_3880])), vec3(sBlur[_3894], sBlur[_3897], sBlur[_3900])), vec3(sBlur[_3914], sBlur[_3917], sBlur[_3920])), vec3(sBlur[_3930], sBlur[_3933], sBlur[_3936])), vec3(sBlur[_3950], sBlur[_3953], sBlur[_3956])), vec3(sBlur[_3970], sBlur[_3973], sBlur[_3976]));
            vec3 _6210 = vec3(1.0) - (max(max(_6188, vec3(sBlur[_3990], sBlur[_3993], sBlur[_3996])), vec3(sBlur[_4010], sBlur[_4013], sBlur[_4016])) / max(max(abs(vec3(_4023, _4025, _4027) - vec3(_4035, _4038, _4041)), ((max(max(max(max(max(max(max(max(max(vec3(-1000000015047466219876688855040.0), s), s_1), s_2), s_3), s_4), s_5), s_6), s_7), s_8) - min(min(min(min(min(min(min(min(min(vec3(1000000015047466219876688855040.0), s), s_1), s_2), s_3), s_4), s_5), s_6), s_7), s_8)) * 0.25) + vec3(0.000244140625)), vec3(9.9999999747524270787835121154785e-07)));
            vec3 _8546 = clamp(_6210, vec3(0.0), vec3(1.0));
            float _6224 = min(_8546.x, min(_8546.y, _8546.z));
            uvec2 _6225 = uvec2(px);
            imageStore(uRejection, ivec2(_6225), vec4(_6224, 0.0, 0.0, 0.0));
            float parallax;
            if (p.control.z > 0.5)
            {
                parallax = textureLod(_10528, (vec2(px) + vec2(0.5)) * p.size.zw, 0.0).x;
            }
            else
            {
                parallax = 1.0;
            }
            float total;
            if (parallax < 0.5)
            {
                total = 1.0;
            }
            else
            {
                total = clamp(1.0 - (4.0 * _6224), 0.0, 1.0);
            }
            imageStore(uGuide, ivec2(_6225), vec4(mix(vec3(_497, _499, _501), vec3(_488, _491, _494), vec3(max(p.control.y, max(1.0 - _6224, total)))), 1.0));
        }
    }
}

