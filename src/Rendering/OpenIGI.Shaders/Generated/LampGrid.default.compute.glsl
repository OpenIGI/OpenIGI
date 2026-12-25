#version 430
layout(local_size_x = 64, local_size_y = 1, local_size_z = 1) in;

struct _Array_std140_vector_float_4_160
{
    vec4 data[160];
};

layout(binding = 0, std140) uniform Params_std140
{
    vec4 shape;
    vec4 unproject;
    vec4 depth;
    _Array_std140_vector_float_4_160 positionRadius;
    _Array_std140_vector_float_4_160 direction;
} p;

layout(binding = 0, std430) restrict buffer RWStructuredBuffer
{
    uint _member0[];
} uLampGrid;

void main()
{
    {
        uint tilesX = uint(p.shape.x);
        uint tilesY = uint(p.shape.y);
        uint slices = uint(p.shape.z);
        int _104 = int(p.shape.w + 0.5);
        if (gl_GlobalInvocationID.x == 0u)
        {
            uLampGrid._member0[0] = tilesX;
            uLampGrid._member0[1] = tilesY;
            uLampGrid._member0[2] = slices;
            uLampGrid._member0[3] = floatBitsToUint(p.depth.x);
            uLampGrid._member0[4] = floatBitsToUint(p.depth.y);
            uLampGrid._member0[5] = floatBitsToUint(p.depth.z);
            uLampGrid._member0[6] = floatBitsToUint(p.depth.w);
            uLampGrid._member0[7] = 0u;
        }
        uint _155 = tilesX * tilesY;
        if (!(gl_GlobalInvocationID.x >= (_155 * slices)))
        {
            uint tx = gl_GlobalInvocationID.x % tilesX;
            uint ty = (gl_GlobalInvocationID.x / tilesX) % tilesY;
            uint sz = gl_GlobalInvocationID.x / _155;
            float _170 = float(tx) / p.depth.z;
            float _176 = float(tx + 1u) / p.depth.z;
            float _180 = float(ty) / p.depth.w;
            float _185 = float(ty + 1u) / p.depth.w;
            float _7;
            if (sz == 0u)
            {
                _7 = 0.0;
            }
            else
            {
                _7 = p.depth.x * exp2(float(sz) / p.depth.y);
            }
            uint _202 = sz + 1u;
            float _8;
            if (_202 >= slices)
            {
                _8 = max(p.unproject.w, p.depth.x) * 1.0099999904632568359375;
            }
            else
            {
                _8 = p.depth.x * exp2(float(_202) / p.depth.y);
            }
            int corner = 0;
            vec3 lo = vec3(1000000015047466219876688855040.0);
            vec3 hi = vec3(-1000000015047466219876688855040.0);
            float _16;
            float _17;
            float _18;
            for (;;)
            {
                if (!(corner < 8))
                {
                    break;
                }
                if ((corner & 1) != 0)
                {
                    _16 = _176;
                }
                else
                {
                    _16 = _170;
                }
                if ((corner & 2) != 0)
                {
                    _17 = _185;
                }
                else
                {
                    _17 = _180;
                }
                if ((corner & 4) != 0)
                {
                    _18 = _8;
                }
                else
                {
                    _18 = _7;
                }
                vec3 _449 = vec3((((_16 * 2.0) - 1.0) * _18) / p.unproject.x, ((1.0 - (_17 * 2.0)) * _18) / p.unproject.y, _18);
                corner++;
                lo = min(lo, _449);
                hi = max(hi, _449);
                continue;
            }
            vec3 margin = ((abs(lo) + abs(hi)) * 0.001000000047497451305389404296875) + vec3(0.001000000047497451305389404296875);
            vec3 lo_1 = lo - margin;
            vec3 hi_1 = hi + margin;
            uint _316 = gl_GlobalInvocationID.x * 41u;
            int i = 0;
            uint count = 0u;
            uint indices = 0u;
            uint indices_1;
            uint indices_2;
            bool _28;
            for (;;)
            {
                bool _60_ladder_break = false;
                {
                    if (!(i < _104))
                    {
                        _60_ladder_break = true;
                    }
                    else
                    {
                        float reach = (p.positionRadius.data[i].w * 1.00100004673004150390625) + 0.001000000047497451305389404296875;
                        vec3 nearest = clamp(p.positionRadius.data[i].xyz, lo_1, hi_1) - p.positionRadius.data[i].xyz;
                        if (dot(nearest, nearest) < (reach * reach))
                        {
                            if (dot(p.direction.data[i].xyz, p.direction.data[i].xyz) > 0.25)
                            {
                                _28 = dot(p.direction.data[i].xyz, mix(lo_1, hi_1, step(vec3(0.0), p.direction.data[i].xyz)) - p.positionRadius.data[i].xyz) < (-0.001000000047497451305389404296875);
                            }
                            else
                            {
                                _28 = false;
                            }
                            if (!(_28))
                            {
                                uint _372 = count & 3u;
                                uint indices_3 = indices | (uint(i) << (_372 * 8u));
                                if (_372 == 3u)
                                {
                                    uLampGrid._member0[(_316 + 9u) + (count >> 2u)] = indices_3;
                                    indices_1 = 0u;
                                }
                                else
                                {
                                    indices_1 = indices_3;
                                }
                                uint _393 = indices_1;
                                indices_1 = count + 1u;
                                indices_2 = _393;
                                count = indices_1;
                                indices = indices_2;
                            }
                        }
                        else
                        {
                            indices_1 = count;
                            indices_2 = indices;
                            count = indices_1;
                            indices = indices_2;
                        }
                    }
                }
                if (_60_ladder_break)
                {
                    break;
                }
                i++;
                continue;
            }
            if ((count & 3u) != 0u)
            {
                uLampGrid._member0[(_316 + 9u) + (count >> 2u)] = indices;
            }
            uLampGrid._member0[8u + _316] = count;
        }
    }
}

