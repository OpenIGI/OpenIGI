#version 430
#extension GL_EXT_texture_shadow_lod : enable
#ifdef GL_EXT_texture_shadow_lod
#define spvShadowLod0(s, c) textureLod(s, c, 0.0)
#else
#define spvShadowLod0(s, c) textureGrad(s, c, vec2(0.0), vec2(0.0))
#endif
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

struct _Array_std140_vector_float_4_160
{
    vec4 data[160];
};

uniform vec2 _1765_comp[12] = vec2[](vec2(-0.3260000050067901611328125, -0.4059999883174896240234375), vec2(-0.839999973773956298828125, -0.07400000095367431640625), vec2(-0.69599997997283935546875, 0.4569999873638153076171875), vec2(-0.20299999415874481201171875, 0.620999991893768310546875), vec2(0.96200001239776611328125, -0.194999992847442626953125), vec2(0.472999989986419677734375, -0.4799999892711639404296875), vec2(0.518999993801116943359375, 0.767000019550323486328125), vec2(0.185000002384185791015625, -0.89300000667572021484375), vec2(0.507000029087066650390625, 0.064000003039836883544921875), vec2(0.89600002765655517578125, 0.412000000476837158203125), vec2(-0.3219999969005584716796875, -0.933000028133392333984375), vec2(-0.791999995708465576171875, -0.597999989986419677734375));

struct _Array_std140_vector_float_4_3840
{
    vec4 data[3840];
};

struct _Array_std140_vector_float_4_4
{
    vec4 data[4];
};

struct _Array_std140_matrix_float_4_4_240
{
    mat4 data[240];
};

struct _Array_std140_vector_float_4_120
{
    vec4 data[120];
};

struct _Array_std140_vector_int_4_40
{
    ivec4 data[40];
};

layout(binding = 0, std140) uniform Params_std140
{
    layout(row_major) mat4 viewToWorld;
    vec4 unproject;
    vec4 resolution;
    vec4 cameraFrame;
    vec4 sunLight;
    vec4 lampControl;
    vec4 lampSource;
    _Array_std140_vector_float_4_160 lampPositionRadius;
    _Array_std140_vector_float_4_160 lampColourIntensity;
    _Array_std140_vector_float_4_160 lampDirection;
    _Array_std140_vector_float_4_160 lampRect;
} p;

layout(binding = 0, std430) restrict readonly buffer StructuredBuffer
{
    uint _member0[];
} uLampGrid;

layout(binding = 1, std430) restrict readonly buffer uFieldRows
{
    vec4 _member0[];
} uFieldRows_1;

layout(binding = 2, std140) uniform CoarseParams_std140
{
    _Array_std140_vector_float_4_3840 record;
} c;

layout(binding = 1, std140) uniform FieldParams_std140
{
    _Array_std140_vector_float_4_4 origin;
    vec4 range;
    ivec4 levels;
    layout(row_major) _Array_std140_matrix_float_4_4_240 mapMatrix;
    _Array_std140_vector_float_4_120 mapDepth;
    _Array_std140_vector_int_4_40 mapSlot;
} f;

layout(binding = 0, rgba16f) uniform restrict writeonly image2D uVisibility;
layout(binding = 0) uniform sampler2D _5056;
layout(binding = 1) uniform sampler2D _5058;
layout(binding = 3) uniform sampler2D _5061;
layout(binding = 4) uniform sampler2DArray _5064;
layout(binding = 5) uniform sampler2DArrayShadow _5066;
layout(binding = 6) uniform sampler2DArray _5069;
layout(binding = 2) uniform sampler3D _5071;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    bool _4816 = false;
    bool _4630 = false;
    bool _4444 = false;
    bool _4133 = false;
    {
        ivec2 _209 = ivec2(gl_GlobalInvocationID.xy);
        bool lampGridded;
        if (_209.x >= int(p.resolution.x))
        {
            lampGridded = true;
        }
        else
        {
            lampGridded = _209.y >= int(p.resolution.y);
        }
        if (!(lampGridded))
        {
            int lampCount = int(p.lampControl.x + 0.5);
            if (lampCount <= 0)
            {
                imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(1.0, 0.0, 0.0, 0.0));
            }
            else
            {
                vec2 uv = (vec2(_209) + vec2(0.5)) * p.resolution.zw;
                vec4 _3042 = textureLod(_5056, uv, 0.0);
                float _3043 = _3042.x;
                if (_3043 <= 0.0)
                {
                    imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(1.0, 0.0, 0.0, 0.0));
                }
                else
                {
                    float _3072 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _3043)) * (p.unproject.w - p.unproject.z)));
                    vec2 _3049 = (uv * 2.0) - vec2(1.0);
                    vec3 _3059 = vec3((_3049.x * _3072) / p.unproject.x, ((-_3049.y) * _3072) / p.unproject.y, _3072);
                    vec3 _349 = normalize((textureLod(_5058, uv, 0.0).xyz * 2.0) - vec3(1.0));
                    float _362 = _3059.z;
                    float originLift = 0.07999999821186065673828125 + (0.0005000000237487256526947021484375 * _362);
                    vec3 _368 = ((vec4(_3059, 1.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz + p.cameraFrame.xyz) + (_349 * originLift);
                    bool rawNoise = p.lampControl.w > 0.5;
                    float frame;
                    if (rawNoise)
                    {
                        frame = 0.0;
                    }
                    else
                    {
                        frame = float(uint(p.cameraFrame.w) % 65536u);
                    }
                    vec3 pixelRandom;
                    if (rawNoise)
                    {
                        uvec3 _3153 = (uvec3(gl_GlobalInvocationID.xy, uint(p.cameraFrame.w) ^ 1435814677u) * uvec3(1664525u)) + uvec3(1013904223u);
                        _3153.x = _3153.x + (_3153.y * _3153.z);
                        _3153.y = _3153.y + (_3153.z * _3153.x);
                        _3153.z = _3153.z + (_3153.x * _3153.y);
                        uvec3 _3180 = _3153 ^ (_3153 >> uvec3(16u));
                        _3180.x = _3180.x + (_3180.y * _3180.z);
                        _3180.y = _3180.y + (_3180.z * _3180.x);
                        _3180.z = _3180.z + (_3180.x * _3180.y);
                        pixelRandom = vec3(_3180 >> uvec3(8u)) * 5.9604644775390625e-08;
                    }
                    else
                    {
                        uvec3 _3088 = (uvec3(gl_GlobalInvocationID.xy, 2654435769u) * uvec3(1664525u)) + uvec3(1013904223u);
                        _3088.x = _3088.x + (_3088.y * _3088.z);
                        _3088.y = _3088.y + (_3088.z * _3088.x);
                        _3088.z = _3088.z + (_3088.x * _3088.y);
                        uvec3 _3115 = _3088 ^ (_3088 >> uvec3(16u));
                        _3115.x = _3115.x + (_3115.y * _3115.z);
                        _3115.y = _3115.y + (_3115.z * _3115.x);
                        _3115.z = _3115.z + (_3115.x * _3115.y);
                        pixelRandom = vec3(_3115 >> uvec3(8u)) * 5.9604644775390625e-08;
                    }
                    float _500 = fract(pixelRandom.x + (frame * 0.61803400516510009765625));
                    int k = 0;
                    int chosen[2];
                    float pick[2];
                    for (;;)
                    {
                        if (!(k < 2))
                        {
                            break;
                        }
                        chosen[k] = -1;
                        pick[k] = fract(_500 + (float(k) * 0.5));
                        k++;
                        continue;
                    }
                    uint lampFirst = 0u;
                    uint lampListed = 0u;
                    uint lampCell;
                    bool _3202;
                    {
                        lampCell = 0u;
                        bool _3203;
                        if (uLampGrid._member0[0] == 0u)
                        {
                            _3203 = true;
                        }
                        else
                        {
                            _3203 = uLampGrid._member0[1] == 0u;
                        }
                        if (_3203)
                        {
                            _3202 = false;
                        }
                        else
                        {
                            float _3224 = uintBitsToFloat(uLampGrid._member0[3]);
                            int _3204;
                            if (_362 <= _3224)
                            {
                                _3204 = 0;
                            }
                            else
                            {
                                _3204 = int(floor(log2(_362 / _3224) * uintBitsToFloat(uLampGrid._member0[4])));
                            }
                            lampCell = (((uint(clamp(_3204, 0, int(uLampGrid._member0[2]) - 1)) * uLampGrid._member0[1]) + uint(clamp(int(floor(uv.y * uintBitsToFloat(uLampGrid._member0[6]))), 0, int(uLampGrid._member0[1]) - 1))) * uLampGrid._member0[0]) + uint(clamp(int(floor(uv.x * uintBitsToFloat(uLampGrid._member0[5]))), 0, int(uLampGrid._member0[0]) - 1));
                            _3202 = true;
                        }
                    }
                    if (_3202)
                    {
                        uint _3272 = lampCell * 32u;
                        uint _3273 = 8u + _3272;
                        lampListed = uLampGrid._member0[_3273];
                        lampFirst = _3272 + 9u;
                        lampGridded = uLampGrid._member0[_3273] != 4294967295u;
                    }
                    else
                    {
                        lampGridded = false;
                    }
                    if (lampGridded)
                    {
                        k = int(lampListed);
                    }
                    else
                    {
                        k = lampCount;
                    }
                    int n = 0;
                    float weightSum = 0.0;
                    float sunlit;
                    float visibleSum;
                    int i;
                    float _3286;
                    float _3321;
                    for (;;)
                    {
                        bool _86_ladder_break = false;
                        {
                            if (!(n < k))
                            {
                                _86_ladder_break = true;
                            }
                            else
                            {
                                if (lampGridded)
                                {
                                    i = int(uLampGrid._member0[lampFirst + uint(n)]);
                                }
                                else
                                {
                                    i = n;
                                }
                                vec3 toLightView = p.lampPositionRadius.data[i].xyz - _3059;
                                float _690 = dot(toLightView, toLightView);
                                {
                                    float _3290 = p.lampPositionRadius.data[i].w * p.lampPositionRadius.data[i].w;
                                    if (_690 >= _3290)
                                    {
                                        _3286 = 0.0;
                                    }
                                    else
                                    {
                                        float _3295 = _690 / max(_3290, 9.9999997473787516355514526367188e-05);
                                        float _3298 = clamp(1.0 - (_3295 * _3295), 0.0, 1.0);
                                        _3286 = _3298 * _3298;
                                    }
                                }
                                if (!(_3286 <= 0.0))
                                {
                                    vec3 toCentre = (vec4(toLightView, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz;
                                    vec3 centreDir = toCentre * inversesqrt(max(_690, 9.9999999392252902907785028219223e-09));
                                    if (dot(p.lampDirection.data[i].xyz, p.lampDirection.data[i].xyz) > 0.25)
                                    {
                                        float window = _3286 * max(dot(normalize((vec4(p.lampDirection.data[i].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz), -centreDir), 0.0);
                                        if (!(window <= 0.0))
                                        {
                                            sunlit = window;
                                            float _766 = clamp(p.lampDirection.data[i].w, 0.0500000007450580596923828125, 1.0);
                                            vec3 halfAxis = (vec4(p.lampRect.data[i].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz;
                                            if (dot(halfAxis, halfAxis) > 9.9999997473787516355514526367188e-05)
                                            {
                                                float _783 = clamp(p.lampRect.data[i].w, 0.0199999995529651641845703125, _766);
                                                {
                                                    vec3 _3325 = toCentre - halfAxis;
                                                    vec3 _3326 = toCentre + halfAxis;
                                                    float _3328 = max(dot(_3325, _3325), 9.9999999392252902907785028219223e-09);
                                                    float _3330 = max(dot(_3326, _3326), 9.9999999392252902907785028219223e-09);
                                                    float _3332 = max(dot(toCentre, toCentre), 9.9999999392252902907785028219223e-09);
                                                    float _3335 = dot(_349, _3325) * inversesqrt(_3328);
                                                    float _3338 = dot(_349, _3326) * inversesqrt(_3330);
                                                    if (max(_3335, _3338) <= 0.0)
                                                    {
                                                        _3321 = 0.0;
                                                    }
                                                    else
                                                    {
                                                        float _3343 = _783 * _783;
                                                        _3321 = max(max(clamp(_3335, 0.0, 1.0) / max(_3328, _3343), clamp(_3338, 0.0, 1.0) / max(_3330, _3343)), clamp(dot(_349, toCentre) * inversesqrt(_3332), 0.0, 1.0) / max(_3332, _3343));
                                                    }
                                                }
                                                visibleSum = _3321;
                                            }
                                            else
                                            {
                                                visibleSum = clamp(dot(_349, centreDir), 0.0, 1.0) / max(_690, _766 * _766);
                                            }
                                            float weight = ((2.0 * sunlit) * visibleSum) * dot(p.lampColourIntensity.data[i].xyz * p.lampColourIntensity.data[i].w, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
                                            if (!(weight <= 9.9999999747524270787835121154785e-07))
                                            {
                                                float weightSum_1 = weightSum + weight;
                                                float _873 = weight / max(weightSum_1, 9.9999999747524270787835121154785e-07);
                                                int k_1 = 0;
                                                for (;;)
                                                {
                                                    if (!(k_1 < 2))
                                                    {
                                                        break;
                                                    }
                                                    if (pick[k_1] < _873)
                                                    {
                                                        chosen[k_1] = i;
                                                        pick[k_1] /= max(_873, 9.9999999747524270787835121154785e-07);
                                                    }
                                                    else
                                                    {
                                                        pick[k_1] = (pick[k_1] - _873) / max(1.0 - _873, 9.9999999747524270787835121154785e-07);
                                                    }
                                                    pick[k_1] = min(pick[k_1], 0.999999940395355224609375);
                                                    k_1++;
                                                    continue;
                                                }
                                                weightSum = weightSum_1;
                                            }
                                        }
                                    }
                                    else
                                    {
                                        sunlit = _3286;
                                        float _766 = clamp(p.lampDirection.data[i].w, 0.0500000007450580596923828125, 1.0);
                                        vec3 halfAxis = (vec4(p.lampRect.data[i].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz;
                                        if (dot(halfAxis, halfAxis) > 9.9999997473787516355514526367188e-05)
                                        {
                                            float _783 = clamp(p.lampRect.data[i].w, 0.0199999995529651641845703125, _766);
                                            {
                                                vec3 _3325 = toCentre - halfAxis;
                                                vec3 _3326 = toCentre + halfAxis;
                                                float _3328 = max(dot(_3325, _3325), 9.9999999392252902907785028219223e-09);
                                                float _3330 = max(dot(_3326, _3326), 9.9999999392252902907785028219223e-09);
                                                float _3332 = max(dot(toCentre, toCentre), 9.9999999392252902907785028219223e-09);
                                                float _3335 = dot(_349, _3325) * inversesqrt(_3328);
                                                float _3338 = dot(_349, _3326) * inversesqrt(_3330);
                                                if (max(_3335, _3338) <= 0.0)
                                                {
                                                    _3321 = 0.0;
                                                }
                                                else
                                                {
                                                    float _3343 = _783 * _783;
                                                    _3321 = max(max(clamp(_3335, 0.0, 1.0) / max(_3328, _3343), clamp(_3338, 0.0, 1.0) / max(_3330, _3343)), clamp(dot(_349, toCentre) * inversesqrt(_3332), 0.0, 1.0) / max(_3332, _3343));
                                                }
                                            }
                                            visibleSum = _3321;
                                        }
                                        else
                                        {
                                            visibleSum = clamp(dot(_349, centreDir), 0.0, 1.0) / max(_690, _766 * _766);
                                        }
                                        float weight = ((2.0 * sunlit) * visibleSum) * dot(p.lampColourIntensity.data[i].xyz * p.lampColourIntensity.data[i].w, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
                                        if (!(weight <= 9.9999999747524270787835121154785e-07))
                                        {
                                            float weightSum_1 = weightSum + weight;
                                            float _873 = weight / max(weightSum_1, 9.9999999747524270787835121154785e-07);
                                            int k_1 = 0;
                                            for (;;)
                                            {
                                                if (!(k_1 < 2))
                                                {
                                                    break;
                                                }
                                                if (pick[k_1] < _873)
                                                {
                                                    chosen[k_1] = i;
                                                    pick[k_1] /= max(_873, 9.9999999747524270787835121154785e-07);
                                                }
                                                else
                                                {
                                                    pick[k_1] = (pick[k_1] - _873) / max(1.0 - _873, 9.9999999747524270787835121154785e-07);
                                                }
                                                pick[k_1] = min(pick[k_1], 0.999999940395355224609375);
                                                k_1++;
                                                continue;
                                            }
                                            weightSum = weightSum_1;
                                        }
                                    }
                                }
                            }
                        }
                        if (_86_ladder_break)
                        {
                            break;
                        }
                        n++;
                        continue;
                    }
                    if (p.sunLight.w > 0.0)
                    {
                        lampGridded = weightSum > 0.0;
                    }
                    else
                    {
                        lampGridded = false;
                    }
                    if (lampGridded)
                    {
                        sunlit = (p.sunLight.w * max(dot(_349, p.sunLight.xyz), 0.0)) * clamp(texelFetch(_5061, ivec3(_209, 0).xy, 0).x, 0.0, 1.0);
                    }
                    else
                    {
                        sunlit = 0.0;
                    }
                    if (weightSum <= 0.0)
                    {
                        lampGridded = true;
                    }
                    else
                    {
                        lampGridded = weightSum < p.lampSource.w;
                    }
                    if (lampGridded)
                    {
                        lampGridded = true;
                    }
                    else
                    {
                        lampGridded = weightSum < (0.00999999977648258209228515625 * sunlit);
                    }
                    if (lampGridded)
                    {
                        imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(1.0, 0.0, 0.0, 0.0));
                    }
                    else
                    {
                        k = 0;
                        visibleSum = 0.0;
                        float mappedLitSum = 0.0;
                        float blocked = 0.0;
                        float penumbraSum = 0.0;
                        float fieldRays = 0.0;
                        float nearMissSum = 0.0;
                        float penumbra;
                        vec3 emitting;
                        vec3 axis;
                        bool _43;
                        vec3 up;
                        bool _45;
                        bool onRect;
                        float blocked_1;
                        float penumbraSum_1;
                        float t;
                        float mapped;
                        float sourceWidth;
                        float _3361;
                        float _3363;
                        vec3 _3364;
                        vec4 _3365;
                        mat4 _3366;
                        int _3367;
                        int _3368;
                        int _3369;
                        bool _3371;
                        bool _3372;
                        vec3 _3373;
                        vec4 _3374;
                        mat4 _3375;
                        float _3380;
                        vec2 _3747;
                        vec2 _3779;
                        float _3794;
                        float _3837;
                        float _3872;
                        bool _3873;
                        bool _4134;
                        bool _4137;
                        bool _4138;
                        bool _4139;
                        bool _4141;
                        bool _4146;
                        float _4147;
                        float _4148;
                        bool _4149;
                        float _4150;
                        float _4151;
                        bool _4152;
                        bool _4153;
                        bool _4154;
                        bool _4155;
                        bool _4156;
                        float _4445;
                        bool _4447;
                        float _4631;
                        bool _4633;
                        float _4817;
                        bool _4819;
                        for (;;)
                        {
                            bool _138_ladder_break = false;
                            {
                                if (!(k < 2))
                                {
                                    _138_ladder_break = true;
                                }
                                else
                                {
                                    vec3 lampCentre = (vec4(p.lampPositionRadius.data[chosen[k]].xyz, 1.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz + p.cameraFrame.xyz;
                                    float _1017 = clamp(p.lampDirection.data[chosen[k]].w, 0.0199999995529651641845703125, p.lampSource.x);
                                    if (dot(p.lampDirection.data[chosen[k]].xyz, p.lampDirection.data[chosen[k]].xyz) > 0.25)
                                    {
                                        vec3 _1027 = normalize((vec4(p.lampDirection.data[chosen[k]].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz);
                                        emitting = _1027 * 0.0199999995529651641845703125;
                                        axis = _1027;
                                    }
                                    else
                                    {
                                        emitting = vec3(0.0);
                                        axis = normalize(lampCentre - _368);
                                    }
                                    vec2 _1048 = fract(pixelRandom.yz + (vec2(0.75487768650054931640625, 0.56984031200408935546875) * ((frame * 2.0) + float(k))));
                                    bool _1056 = dot(emitting, emitting) > 0.0;
                                    if (_1056)
                                    {
                                        lampGridded = p.lampRect.data[chosen[k]].w > 0.0;
                                    }
                                    else
                                    {
                                        lampGridded = false;
                                    }
                                    if (lampGridded)
                                    {
                                        _43 = dot(p.lampRect.data[chosen[k]].xyz, p.lampRect.data[chosen[k]].xyz) > 0.0;
                                    }
                                    else
                                    {
                                        _43 = false;
                                    }
                                    if (_43)
                                    {
                                        vec3 halfLength = (vec4(p.lampRect.data[chosen[k]].xyz, 0.0) * spvWorkaroundRowMajor(p.viewToWorld)).xyz;
                                        vec2 uv_1 = (_1048 * 2.0) - vec2(1.0);
                                        up = ((lampCentre + emitting) + (halfLength * uv_1.x)) + ((normalize(cross(axis, halfLength)) * p.lampRect.data[chosen[k]].w) * uv_1.y);
                                    }
                                    else
                                    {
                                        if (abs(axis.z) < 0.89999997615814208984375)
                                        {
                                            up = vec3(0.0, 0.0, 1.0);
                                        }
                                        else
                                        {
                                            up = vec3(1.0, 0.0, 0.0);
                                        }
                                        vec3 _1113 = normalize(cross(up, axis));
                                        float spread = sqrt(_1048.x) * _1017;
                                        float around = 6.283185482025146484375 * _1048.y;
                                        up = ((lampCentre + emitting) + (_1113 * (spread * cos(around)))) + (cross(axis, _1113) * (spread * sin(around)));
                                    }
                                    vec3 toTarget = up - _368;
                                    float _1136 = length(toTarget);
                                    if (_1056)
                                    {
                                        _45 = p.lampRect.data[chosen[k]].w > 0.0;
                                    }
                                    else
                                    {
                                        _45 = false;
                                    }
                                    if (_45)
                                    {
                                        onRect = dot(p.lampRect.data[chosen[k]].xyz, p.lampRect.data[chosen[k]].xyz) > 0.0;
                                    }
                                    else
                                    {
                                        onRect = false;
                                    }
                                    if (onRect)
                                    {
                                        penumbra = 0.0500000007450580596923828125;
                                    }
                                    else
                                    {
                                        penumbra = clamp(_1017 * 0.5, 0.0500000007450580596923828125, 0.20000000298023223876953125);
                                    }
                                    if (_1136 <= (penumbra + 0.0199999995529651641845703125))
                                    {
                                        visibleSum += 1.0;
                                        blocked_1 = blocked;
                                        penumbraSum_1 = penumbraSum;
                                    }
                                    else
                                    {
                                        float nearMiss = 0.0;
                                        if (onRect)
                                        {
                                            weightSum = length(p.lampRect.data[chosen[k]].xyz) + p.lampRect.data[chosen[k]].w;
                                        }
                                        else
                                        {
                                            weightSum = 2.0 * _1017;
                                        }
                                        {
                                            ivec4 _3362 = floatBitsToInt(uFieldRows_1._member0[1086 + (chosen[k] >> 2)]);
                                            int _3391 = chosen[k] & 3;
                                            if (_3362[_3391] < 0)
                                            {
                                                _3361 = -1.0;
                                            }
                                            else
                                            {
                                                int _3397 = _3362[_3391] & 255;
                                                int _3732 = _3397 * 4;
                                                mat4 _3746 = transpose(mat4(uFieldRows_1._member0[6 + _3732], uFieldRows_1._member0[_3732 + 7], uFieldRows_1._member0[_3732 + 8], uFieldRows_1._member0[_3732 + 9]));
                                                vec4 _3399 = vec4(_368 - p.cameraFrame.xyz, 1.0);
                                                vec4 _3400 = _3399 * _3746;
                                                if ((_3362[_3391] & 256) != 0)
                                                {
                                                    bool _3370 = false;
                                                    _3364 = vec3(0.0);
                                                    _3365 = _3400;
                                                    _3366 = _3746;
                                                    _3367 = 0;
                                                    _3368 = _3397;
                                                    for (;;)
                                                    {
                                                        if (_3367 < 6)
                                                        {
                                                            _3371 = !_3370;
                                                        }
                                                        else
                                                        {
                                                            _3371 = false;
                                                        }
                                                        if (!_3371)
                                                        {
                                                            break;
                                                        }
                                                        int _3457 = _3368 + _3367;
                                                        int _3764 = _3457 * 4;
                                                        mat4 _3778 = transpose(mat4(uFieldRows_1._member0[6 + _3764], uFieldRows_1._member0[_3764 + 7], uFieldRows_1._member0[_3764 + 8], uFieldRows_1._member0[_3764 + 9]));
                                                        vec4 _3459 = _3399 * _3778;
                                                        if (_3459.w > 9.9999997473787516355514526367188e-05)
                                                        {
                                                            vec3 _3465 = _3459.xyz / vec3(_3459.w);
                                                            if (all(lessThanEqual(abs(_3465.xy), vec2(1.0))))
                                                            {
                                                                _3372 = true;
                                                                _3373 = _3465;
                                                                _3374 = _3459;
                                                                _3375 = _3778;
                                                                _3369 = _3457;
                                                            }
                                                            else
                                                            {
                                                                _3372 = _3370;
                                                                _3373 = _3364;
                                                                _3374 = _3365;
                                                                _3375 = _3366;
                                                                _3369 = _3368;
                                                            }
                                                            _3370 = _3372;
                                                            _3364 = _3373;
                                                            _3365 = _3374;
                                                            _3366 = _3375;
                                                            _3368 = _3369;
                                                        }
                                                        _3367++;
                                                        continue;
                                                    }
                                                    if (!_3370)
                                                    {
                                                        _3361 = -2.0;
                                                    }
                                                    else
                                                    {
                                                        if (_3364.z < (-1.0))
                                                        {
                                                            _3361 = 1.0;
                                                        }
                                                        else
                                                        {
                                                            vec3 _3507 = vec3(_3366[0].xyz);
                                                            float _3509 = max(length(_3507), 0.001000000047497451305389404296875);
                                                            int _3783 = 966 + (_3368 >> 1);
                                                            if ((_3368 & 1) != 0)
                                                            {
                                                                _3779 = uFieldRows_1._member0[_3783].zw;
                                                            }
                                                            else
                                                            {
                                                                _3779 = uFieldRows_1._member0[_3783].xy;
                                                            }
                                                            float _3515 = _3779.y / ((-1.0) - _3779.x);
                                                            vec2 _3524 = vec2((_3364.x * 0.5) + 0.5, 0.5 - (_3364.y * 0.5));
                                                            uvec3 _3526 = uvec3(textureSize(_5064, 0));
                                                            uint _3527 = _3526.x;
                                                            float _3532 = float(max(_3527, 1u));
                                                            ivec2 _3538 = ivec2(int(_3527), int(_3526.y));
                                                            vec3 _3561 = vec3(dot(_3507, _349) / _3509, dot(vec3(_3366[1].xyz), _349) / _3509, dot(vec3(_3366[3].xyz), _349));
                                                            float _3562 = dot(_3561, vec3((_3364.x * _3365.w) / _3509, (_3364.y * _3365.w) / _3509, _3365.w));
                                                            float _3572 = (0.014999999664723873138427734375 + (0.0030000000260770320892333984375 * _3365.w)) + (1.5 * ((_3365.w * (2.0 / _3509)) / float(max(_3527, 1u))));
                                                            float _3573 = 2.0 / _3509;
                                                            float _3574 = weightSum / _3573;
                                                            float _3577 = max(_3365.w * 0.25, _3515 + 0.00999999977648258209228515625);
                                                            float _3586 = clamp(((_3574 * 0.5) * max(_3365.w - _3577, 0.0)) / (_3577 * _3365.w), 2.0 / _3532, 32.0 / _3532);
                                                            _3367 = -2;
                                                            _3363 = 0.0;
                                                            float _3379 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_3367 <= 2))
                                                                {
                                                                    break;
                                                                }
                                                                _3369 = -2;
                                                                _3380 = _3363;
                                                                float _3381 = _3379;
                                                                for (;;)
                                                                {
                                                                    if (!(_3369 <= 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3612 = _3524 + (vec2(float(_3369), float(_3367)) * (_3586 * 0.5));
                                                                    vec4 _3623 = texelFetch(_5064, ivec4(clamp(ivec2(_3612 * vec2(_3538)), ivec2(0), _3538 - ivec2(1)), _3368, 0).xyz, 0);
                                                                    float _3624 = _3623.x;
                                                                    float _3807 = dot(_3561, vec3(vec2((_3612.x * 2.0) - 1.0, 1.0 - (_3612.y * 2.0)) / vec2(_3509), 1.0));
                                                                    if (abs(_3807) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3794 = _3562 / _3807;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3794 = _3365.w;
                                                                    }
                                                                    float _3814 = 2.0 * ((length(_3612 - _3524) * _3573) * _3365.w);
                                                                    if (_3624 < (((_3779.x + (_3779.y / max(max(clamp(_3794, _3365.w - _3814, _3365.w + _3814) - _3572, _3515 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5))
                                                                    {
                                                                        _3380 += (_3779.y / min(((_3624 * 2.0) - 1.0) - _3779.x, -9.9999999747524270787835121154785e-07));
                                                                        _3381 += 1.0;
                                                                    }
                                                                    _3369++;
                                                                    continue;
                                                                }
                                                                _3367++;
                                                                _3363 = _3380;
                                                                _3379 = _3381;
                                                                continue;
                                                            }
                                                            if (_3379 <= 0.0)
                                                            {
                                                                _3361 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                float _3663 = max(_3363 / _3379, 0.0500000007450580596923828125);
                                                                float _3671 = clamp(((_3574 * max(_3365.w - _3663, 0.0)) / (_3663 * _3365.w)) * 0.5, 1.0 / _3532, 24.0 / _3532);
                                                                float _3678 = fract(52.98291778564453125 * fract(dot(_3524 * vec2(_3538), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                float _3679 = sin(_3678);
                                                                float _3680 = cos(_3678);
                                                                _3369 = 0;
                                                                _3380 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_3369 < 12))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3701 = vec2((_1765_comp[_3369].x * _3680) - (_1765_comp[_3369].y * _3679), (_1765_comp[_3369].x * _3679) + (_1765_comp[_3369].y * _3680)) * _3671;
                                                                    vec2 _3702 = _3524 + _3701;
                                                                    float _3850 = dot(_3561, vec3(vec2((_3702.x * 2.0) - 1.0, 1.0 - (_3702.y * 2.0)) / vec2(_3509), 1.0));
                                                                    if (abs(_3850) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3837 = _3562 / _3850;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3837 = _3365.w;
                                                                    }
                                                                    float _3857 = 2.0 * ((length(_3701) * _3573) * _3365.w);
                                                                    _3369++;
                                                                    _3380 += spvShadowLod0(_5066, vec4(vec3(_3702, float(_3368)), ((_3779.x + (_3779.y / max(max(clamp(_3837, _3365.w - _3857, _3365.w + _3857) - _3572, _3515 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5));
                                                                    continue;
                                                                }
                                                                _3361 = _3380 * 0.083333335816860198974609375;
                                                            }
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    int _3751 = 966 + (_3397 >> 1);
                                                    if ((_3362[_3391] & 1) != 0)
                                                    {
                                                        _3747 = uFieldRows_1._member0[_3751].zw;
                                                    }
                                                    else
                                                    {
                                                        _3747 = uFieldRows_1._member0[_3751].xy;
                                                    }
                                                    float _3408 = _3747.y / ((-1.0) - _3747.x);
                                                    if (_3400.w <= _3408)
                                                    {
                                                        _3361 = 1.0;
                                                    }
                                                    else
                                                    {
                                                        vec3 _3415 = _3400.xyz / vec3(_3400.w);
                                                        if (any(greaterThan(abs(_3415.xy), vec2(0.980000019073486328125))))
                                                        {
                                                            vec3 _3432 = vec3(_3400.xy / vec2(max(length(vec3(_3746[0].xyz)), 0.001000000047497451305389404296875)), _3400.w - _3408);
                                                            if (dot(_3432, _3432) < 2.25)
                                                            {
                                                                _3363 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                _3363 = -2.0;
                                                            }
                                                            _3361 = _3363;
                                                        }
                                                        else
                                                        {
                                                            _3365 = _3400;
                                                            _3366 = _3746;
                                                            _3364 = _3415;
                                                            _3368 = _3397;
                                                            vec3 _3507 = vec3(_3366[0].xyz);
                                                            float _3509 = max(length(_3507), 0.001000000047497451305389404296875);
                                                            int _3783 = 966 + (_3368 >> 1);
                                                            if ((_3368 & 1) != 0)
                                                            {
                                                                _3779 = uFieldRows_1._member0[_3783].zw;
                                                            }
                                                            else
                                                            {
                                                                _3779 = uFieldRows_1._member0[_3783].xy;
                                                            }
                                                            float _3515 = _3779.y / ((-1.0) - _3779.x);
                                                            vec2 _3524 = vec2((_3364.x * 0.5) + 0.5, 0.5 - (_3364.y * 0.5));
                                                            uvec3 _3526 = uvec3(textureSize(_5064, 0));
                                                            uint _3527 = _3526.x;
                                                            float _3532 = float(max(_3527, 1u));
                                                            ivec2 _3538 = ivec2(int(_3527), int(_3526.y));
                                                            vec3 _3561 = vec3(dot(_3507, _349) / _3509, dot(vec3(_3366[1].xyz), _349) / _3509, dot(vec3(_3366[3].xyz), _349));
                                                            float _3562 = dot(_3561, vec3((_3364.x * _3365.w) / _3509, (_3364.y * _3365.w) / _3509, _3365.w));
                                                            float _3572 = (0.014999999664723873138427734375 + (0.0030000000260770320892333984375 * _3365.w)) + (1.5 * ((_3365.w * (2.0 / _3509)) / float(max(_3527, 1u))));
                                                            float _3573 = 2.0 / _3509;
                                                            float _3574 = weightSum / _3573;
                                                            float _3577 = max(_3365.w * 0.25, _3515 + 0.00999999977648258209228515625);
                                                            float _3586 = clamp(((_3574 * 0.5) * max(_3365.w - _3577, 0.0)) / (_3577 * _3365.w), 2.0 / _3532, 32.0 / _3532);
                                                            _3367 = -2;
                                                            _3363 = 0.0;
                                                            float _3379 = 0.0;
                                                            for (;;)
                                                            {
                                                                if (!(_3367 <= 2))
                                                                {
                                                                    break;
                                                                }
                                                                _3369 = -2;
                                                                _3380 = _3363;
                                                                float _3381 = _3379;
                                                                for (;;)
                                                                {
                                                                    if (!(_3369 <= 2))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3612 = _3524 + (vec2(float(_3369), float(_3367)) * (_3586 * 0.5));
                                                                    vec4 _3623 = texelFetch(_5064, ivec4(clamp(ivec2(_3612 * vec2(_3538)), ivec2(0), _3538 - ivec2(1)), _3368, 0).xyz, 0);
                                                                    float _3624 = _3623.x;
                                                                    float _3807 = dot(_3561, vec3(vec2((_3612.x * 2.0) - 1.0, 1.0 - (_3612.y * 2.0)) / vec2(_3509), 1.0));
                                                                    if (abs(_3807) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3794 = _3562 / _3807;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3794 = _3365.w;
                                                                    }
                                                                    float _3814 = 2.0 * ((length(_3612 - _3524) * _3573) * _3365.w);
                                                                    if (_3624 < (((_3779.x + (_3779.y / max(max(clamp(_3794, _3365.w - _3814, _3365.w + _3814) - _3572, _3515 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5))
                                                                    {
                                                                        _3380 += (_3779.y / min(((_3624 * 2.0) - 1.0) - _3779.x, -9.9999999747524270787835121154785e-07));
                                                                        _3381 += 1.0;
                                                                    }
                                                                    _3369++;
                                                                    continue;
                                                                }
                                                                _3367++;
                                                                _3363 = _3380;
                                                                _3379 = _3381;
                                                                continue;
                                                            }
                                                            if (_3379 <= 0.0)
                                                            {
                                                                _3361 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                float _3663 = max(_3363 / _3379, 0.0500000007450580596923828125);
                                                                float _3671 = clamp(((_3574 * max(_3365.w - _3663, 0.0)) / (_3663 * _3365.w)) * 0.5, 1.0 / _3532, 24.0 / _3532);
                                                                float _3678 = fract(52.98291778564453125 * fract(dot(_3524 * vec2(_3538), vec2(0.067110560834407806396484375, 0.005837149918079376220703125)))) * 6.283185482025146484375;
                                                                float _3679 = sin(_3678);
                                                                float _3680 = cos(_3678);
                                                                _3369 = 0;
                                                                _3380 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_3369 < 12))
                                                                    {
                                                                        break;
                                                                    }
                                                                    vec2 _3701 = vec2((_1765_comp[_3369].x * _3680) - (_1765_comp[_3369].y * _3679), (_1765_comp[_3369].x * _3679) + (_1765_comp[_3369].y * _3680)) * _3671;
                                                                    vec2 _3702 = _3524 + _3701;
                                                                    float _3850 = dot(_3561, vec3(vec2((_3702.x * 2.0) - 1.0, 1.0 - (_3702.y * 2.0)) / vec2(_3509), 1.0));
                                                                    if (abs(_3850) > 9.9999997473787516355514526367188e-05)
                                                                    {
                                                                        _3837 = _3562 / _3850;
                                                                    }
                                                                    else
                                                                    {
                                                                        _3837 = _3365.w;
                                                                    }
                                                                    float _3857 = 2.0 * ((length(_3701) * _3573) * _3365.w);
                                                                    _3369++;
                                                                    _3380 += spvShadowLod0(_5066, vec4(vec3(_3702, float(_3368)), ((_3779.x + (_3779.y / max(max(clamp(_3837, _3365.w - _3857, _3365.w + _3857) - _3572, _3515 + 0.004999999888241291046142578125), 9.9999997473787516355514526367188e-05))) * 0.5) + 0.5));
                                                                    continue;
                                                                }
                                                                _3361 = _3380 * 0.083333335816860198974609375;
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        if (_3361 == (-1.0))
                                        {
                                            vec3 _1851 = _368 - p.cameraFrame.xyz;
                                            {
                                                if (chosen[k] < 0)
                                                {
                                                    _3873 = true;
                                                }
                                                else
                                                {
                                                    _3873 = chosen[k] >= 160;
                                                }
                                                if (_3873)
                                                {
                                                    _3872 = -1.0;
                                                }
                                                else
                                                {
                                                    int _3897 = chosen[k] * 6;
                                                    if (c.record.data[(chosen[k] * 24) + 3].z <= 0.0)
                                                    {
                                                        _3872 = -1.0;
                                                    }
                                                    else
                                                    {
                                                        uvec3 _3909 = uvec3(textureSize(_5069, 0));
                                                        uint _3874 = _3909.x;
                                                        uint _3875 = _3909.y;
                                                        float _3877 = 0.25;
                                                        int _3878 = 0;
                                                        for (;;)
                                                        {
                                                            if (!(_3878 < 6))
                                                            {
                                                                break;
                                                            }
                                                            int _3924 = ((_3897 + _3878) * 4) + 2;
                                                            _3877 = max(_3877, dot(c.record.data[_3924].xyz, _1851) + c.record.data[_3924].w);
                                                            _3878++;
                                                            continue;
                                                        }
                                                        vec3 _3948 = _1851 + (_349 * (0.0500000007450580596923828125 + (1.5 * ((_3877 * 2.0) / float(max(_3874, 1u))))));
                                                        float _3879 = -1000000015047466219876688855040.0;
                                                        int _3880 = _3897;
                                                        _3878 = 0;
                                                        for (;;)
                                                        {
                                                            if (!(_3878 < 6))
                                                            {
                                                                break;
                                                            }
                                                            int _3958 = _3897 + _3878;
                                                            int _3960 = (_3958 * 4) + 2;
                                                            float _3966 = dot(c.record.data[_3960].xyz, _3948) + c.record.data[_3960].w;
                                                            if (_3966 > _3879)
                                                            {
                                                                _3879 = _3966;
                                                                _3880 = _3958;
                                                            }
                                                            _3878++;
                                                            continue;
                                                        }
                                                        int _3978 = _3880 * 4;
                                                        int _3979 = _3978 + 3;
                                                        if (c.record.data[_3979].z <= 0.0)
                                                        {
                                                            _3872 = -1.0;
                                                        }
                                                        else
                                                        {
                                                            int _3988 = _3978 + 1;
                                                            if (_3879 <= (c.record.data[_3979].y / ((-1.0) - c.record.data[_3979].x)))
                                                            {
                                                                _3872 = 1.0;
                                                            }
                                                            else
                                                            {
                                                                vec2 _4010 = vec2(dot(c.record.data[_3978].xyz, _3948) + c.record.data[_3978].w, dot(c.record.data[_3988].xyz, _3948) + c.record.data[_3988].w) / vec2(_3879);
                                                                ivec2 _4022 = ivec2(int(_3874), int(_3875));
                                                                float _4036 = (0.0500000007450580596923828125 + (0.004999999888241291046142578125 * _3879)) + (2.0 * ((_3879 * (2.0 / max(length(c.record.data[_3978].xyz), 0.001000000047497451305389404296875))) / float(max(_3874, 1u))));
                                                                int _4039 = int(c.record.data[_3979].w + 0.5);
                                                                vec2 _4043 = (vec2((_4010.x * 0.5) + 0.5, 0.5 - (_4010.y * 0.5)) * vec2(_4022)) - vec2(0.5);
                                                                vec2 _4044 = floor(_4043);
                                                                ivec2 _4047 = ivec2(_4044) - ivec2(1);
                                                                vec2 _4048 = _4043 - _4044;
                                                                int _3883 = 0;
                                                                float _3881 = 0.0;
                                                                float _3882 = 0.0;
                                                                for (;;)
                                                                {
                                                                    if (!(_3883 < 4))
                                                                    {
                                                                        break;
                                                                    }
                                                                    int _3885 = 0;
                                                                    float _3884 = _3882;
                                                                    for (;;)
                                                                    {
                                                                        if (!(_3885 < 4))
                                                                        {
                                                                            break;
                                                                        }
                                                                        int _4067 = _3885;
                                                                        vec2 _4132 = clamp(vec2(1.0) - (abs(vec2(float(_4067) - 1.0, float(_3883) - 1.0) - _4048) * vec2(0.5)), vec2(0.0), vec2(1.0));
                                                                        float _4099 = _4132.x * _4132.y;
                                                                        if ((c.record.data[_3979].y / min(((texelFetch(_5069, ivec4(clamp(_4047 + ivec2(_4067, _3883), ivec2(0), _4022 - ivec2(1)), _4039, 0).xyz, 0).x * 2.0) - 1.0) - c.record.data[_3979].x, -9.9999999747524270787835121154785e-07)) >= (_3879 - _4036))
                                                                        {
                                                                            _3877 = _4099;
                                                                        }
                                                                        else
                                                                        {
                                                                            _3877 = 0.0;
                                                                        }
                                                                        _3885++;
                                                                        _3881 += _3877;
                                                                        _3884 += _4099;
                                                                        continue;
                                                                    }
                                                                    _3883++;
                                                                    _3882 = _3884;
                                                                    continue;
                                                                }
                                                                _3872 = _3881 / max(_3882, 9.9999997473787516355514526367188e-05);
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                            mapped = _3872;
                                        }
                                        else
                                        {
                                            mapped = _3361;
                                        }
                                        if (mapped >= 0.0)
                                        {
                                            if (mapped < 1.0)
                                            {
                                                float _2209 = 1.0 - mapped;
                                                blocked_1 = blocked + _2209;
                                                penumbraSum_1 = penumbraSum + (_2209 * 0.0500000007450580596923828125);
                                            }
                                            else
                                            {
                                                blocked_1 = blocked;
                                                penumbraSum_1 = penumbraSum;
                                            }
                                            visibleSum += mapped;
                                            mappedLitSum += mapped;
                                        }
                                        else
                                        {
                                            vec3 rayDirection = toTarget / vec3(_1136);
                                            vec3 _2232 = _368 - p.cameraFrame.xyz;
                                            float _2234 = _1136 - penumbra;
                                            float _2236 = max(dot(rayDirection, _349), 0.0);
                                            if (_1056)
                                            {
                                                sunlit = dot(-rayDirection, axis);
                                            }
                                            else
                                            {
                                                sunlit = 0.0;
                                            }
                                            _4133 = false;
                                            {
                                                t = 0.0;
                                                float _4160 = min(_2234, 1.0);
                                                float _4135 = 0.0;
                                                int _4136 = 1;
                                                for (;;)
                                                {
                                                    if (!(_4136 <= 16))
                                                    {
                                                        break;
                                                    }
                                                    float _4172 = _4160 * (float(_4136) * 0.0625);
                                                    vec4 _4178 = spvWorkaroundRowMajor(p.viewToWorld) * vec4(_2232 + (rayDirection * _4172), 0.0);
                                                    float _4180 = _4178.z;
                                                    if (_4180 <= p.unproject.z)
                                                    {
                                                        break;
                                                    }
                                                    float _4413 = _4178.z;
                                                    vec2 _4424 = (vec2((_4178.x * p.unproject.x) / _4413, ((-_4178.y) * p.unproject.y) / _4413) * 0.5) + vec2(0.5);
                                                    if (any(lessThan(_4424, vec2(0.0))))
                                                    {
                                                        _4137 = true;
                                                    }
                                                    else
                                                    {
                                                        _4137 = any(greaterThan(_4424, vec2(1.0)));
                                                    }
                                                    if (_4137)
                                                    {
                                                        break;
                                                    }
                                                    vec4 _4429 = textureLod(_5056, _4424, 0.0);
                                                    float _4430 = _4429.x;
                                                    if (_4430 > 0.0)
                                                    {
                                                        float _4443 = ((2.0 * p.unproject.z) * p.unproject.w) / ((p.unproject.w + p.unproject.z) - ((1.0 - (2.0 * _4430)) * (p.unproject.w - p.unproject.z)));
                                                        float _4204 = _4180 - _4443;
                                                        if (_4204 > 0.0199999995529651641845703125)
                                                        {
                                                            _4138 = _4204 < max(0.0500000007450580596923828125, 0.00999999977648258209228515625 * _4443);
                                                        }
                                                        else
                                                        {
                                                            _4138 = false;
                                                        }
                                                        if (_4138)
                                                        {
                                                            t = _4172;
                                                            _4133 = true;
                                                            _4134 = true;
                                                            break;
                                                        }
                                                    }
                                                    _4135 = _4172;
                                                    _4136++;
                                                    continue;
                                                }
                                                if (!(_4133))
                                                {
                                                    if (f.levels.x <= 0)
                                                    {
                                                        _4133 = true;
                                                        _4134 = false;
                                                    }
                                                    else
                                                    {
                                                        float _4235 = 0.5 * f.origin.data[0].w;
                                                        float _4237 = max(_4135, _4235);
                                                        float _4238 = _2234 - _4235;
                                                        vec3 _4240 = _2232 + (rayDirection * _4237);
                                                        _4444 = false;
                                                        {
                                                            _4139 = false;
                                                            int _4446 = 0;
                                                            for (;;)
                                                            {
                                                                bool _4458_ladder_break = false;
                                                                {
                                                                    if (!(_4446 < f.levels.x))
                                                                    {
                                                                        _4458_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _4474 = (_4240 - f.origin.data[_4446].xyz) / vec3(f.origin.data[_4446].w);
                                                                        float _4478 = float(f.levels.y) - 0.5;
                                                                        if (any(lessThan(_4474, vec3(0.5))))
                                                                        {
                                                                            _4447 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _4447 = any(greaterThan(_4474, vec3(_4478)));
                                                                        }
                                                                        if (!(_4447))
                                                                        {
                                                                            _4139 = true;
                                                                            float _4589 = ((textureLod(_5071, vec3(_4474.x / float(f.levels.y), _4474.y / float(f.levels.y), ((float(_4446) * float(f.levels.y)) + _4474.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4446];
                                                                            vec3 _4496 = min(_4474 - vec3(0.5), vec3(_4478) - _4474);
                                                                            float _4504 = clamp(1.0 - (min(_4496.x, min(_4496.y, _4496.z)) * 0.125), 0.0, 1.0);
                                                                            if (_4504 <= 0.0)
                                                                            {
                                                                                _4447 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4447 = (_4446 + 1) >= f.levels.x;
                                                                            }
                                                                            if (_4447)
                                                                            {
                                                                                _4444 = true;
                                                                                _4445 = _4589;
                                                                                _4458_ladder_break = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                int _4518 = _4446 + 1;
                                                                                vec3 _4525 = (_4240 - f.origin.data[_4518].xyz) / vec3(f.origin.data[_4518].w);
                                                                                if (any(lessThan(_4525, vec3(0.5))))
                                                                                {
                                                                                    _4447 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4447 = any(greaterThan(_4525, vec3(_4478)));
                                                                                }
                                                                                if (_4447)
                                                                                {
                                                                                    _4444 = true;
                                                                                    _4445 = _4589;
                                                                                    _4458_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4444 = true;
                                                                                    _4445 = mix(_4589, ((textureLod(_5071, vec3(_4525.x / float(f.levels.y), _4525.y / float(f.levels.y), ((float(_4518) * float(f.levels.y)) + _4525.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4518], _4504);
                                                                                    _4458_ladder_break = true;
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                if (_4458_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _4446++;
                                                                continue;
                                                            }
                                                            if (!(_4444))
                                                            {
                                                                _4444 = true;
                                                                _4445 = 1000000.0;
                                                            }
                                                        }
                                                        vec3 _4243 = _2232 + (rayDirection * _4238);
                                                        _4630 = false;
                                                        {
                                                            _4141 = false;
                                                            int _4632 = 0;
                                                            for (;;)
                                                            {
                                                                bool _4644_ladder_break = false;
                                                                {
                                                                    if (!(_4632 < f.levels.x))
                                                                    {
                                                                        _4644_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        vec3 _4660 = (_4243 - f.origin.data[_4632].xyz) / vec3(f.origin.data[_4632].w);
                                                                        float _4664 = float(f.levels.y) - 0.5;
                                                                        if (any(lessThan(_4660, vec3(0.5))))
                                                                        {
                                                                            _4633 = true;
                                                                        }
                                                                        else
                                                                        {
                                                                            _4633 = any(greaterThan(_4660, vec3(_4664)));
                                                                        }
                                                                        if (!(_4633))
                                                                        {
                                                                            _4141 = true;
                                                                            float _4775 = ((textureLod(_5071, vec3(_4660.x / float(f.levels.y), _4660.y / float(f.levels.y), ((float(_4632) * float(f.levels.y)) + _4660.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4632];
                                                                            vec3 _4682 = min(_4660 - vec3(0.5), vec3(_4664) - _4660);
                                                                            float _4690 = clamp(1.0 - (min(_4682.x, min(_4682.y, _4682.z)) * 0.125), 0.0, 1.0);
                                                                            if (_4690 <= 0.0)
                                                                            {
                                                                                _4633 = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4633 = (_4632 + 1) >= f.levels.x;
                                                                            }
                                                                            if (_4633)
                                                                            {
                                                                                _4630 = true;
                                                                                _4631 = _4775;
                                                                                _4644_ladder_break = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                int _4704 = _4632 + 1;
                                                                                vec3 _4711 = (_4243 - f.origin.data[_4704].xyz) / vec3(f.origin.data[_4704].w);
                                                                                if (any(lessThan(_4711, vec3(0.5))))
                                                                                {
                                                                                    _4633 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4633 = any(greaterThan(_4711, vec3(_4664)));
                                                                                }
                                                                                if (_4633)
                                                                                {
                                                                                    _4630 = true;
                                                                                    _4631 = _4775;
                                                                                    _4644_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4630 = true;
                                                                                    _4631 = mix(_4775, ((textureLod(_5071, vec3(_4711.x / float(f.levels.y), _4711.y / float(f.levels.y), ((float(_4704) * float(f.levels.y)) + _4711.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4704], _4690);
                                                                                    _4644_ladder_break = true;
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                                if (_4644_ladder_break)
                                                                {
                                                                    break;
                                                                }
                                                                _4632++;
                                                                continue;
                                                            }
                                                            if (!(_4630))
                                                            {
                                                                _4630 = true;
                                                                _4631 = 1000000.0;
                                                            }
                                                        }
                                                        _4137 = true;
                                                        float _4143 = 0.0;
                                                        int _4145 = 0;
                                                        float _4144 = _4237;
                                                        for (;;)
                                                        {
                                                            bool _4247_ladder_break = false;
                                                            {
                                                                if (_4145 < 64)
                                                                {
                                                                    _4138 = _4144 < _4238;
                                                                }
                                                                else
                                                                {
                                                                    _4138 = false;
                                                                }
                                                                if (!_4138)
                                                                {
                                                                    _4247_ladder_break = true;
                                                                }
                                                                else
                                                                {
                                                                    vec3 _4261 = _2232 + (rayDirection * _4144);
                                                                    _4816 = false;
                                                                    {
                                                                        _4146 = false;
                                                                        _4147 = f.origin.data[0].w;
                                                                        int _4818 = 0;
                                                                        for (;;)
                                                                        {
                                                                            bool _4830_ladder_break = false;
                                                                            {
                                                                                if (!(_4818 < f.levels.x))
                                                                                {
                                                                                    _4830_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    vec3 _4846 = (_4261 - f.origin.data[_4818].xyz) / vec3(f.origin.data[_4818].w);
                                                                                    float _4850 = float(f.levels.y) - 0.5;
                                                                                    if (any(lessThan(_4846, vec3(0.5))))
                                                                                    {
                                                                                        _4819 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4819 = any(greaterThan(_4846, vec3(_4850)));
                                                                                    }
                                                                                    if (!(_4819))
                                                                                    {
                                                                                        _4146 = true;
                                                                                        float _4961 = ((textureLod(_5071, vec3(_4846.x / float(f.levels.y), _4846.y / float(f.levels.y), ((float(_4818) * float(f.levels.y)) + _4846.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4818];
                                                                                        _4147 = f.origin.data[_4818].w;
                                                                                        vec3 _4868 = min(_4846 - vec3(0.5), vec3(_4850) - _4846);
                                                                                        float _4876 = clamp(1.0 - (min(_4868.x, min(_4868.y, _4868.z)) * 0.125), 0.0, 1.0);
                                                                                        if (_4876 <= 0.0)
                                                                                        {
                                                                                            _4819 = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            _4819 = (_4818 + 1) >= f.levels.x;
                                                                                        }
                                                                                        if (_4819)
                                                                                        {
                                                                                            _4816 = true;
                                                                                            _4817 = _4961;
                                                                                            _4830_ladder_break = true;
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            int _4890 = _4818 + 1;
                                                                                            vec3 _4897 = (_4261 - f.origin.data[_4890].xyz) / vec3(f.origin.data[_4890].w);
                                                                                            if (any(lessThan(_4897, vec3(0.5))))
                                                                                            {
                                                                                                _4819 = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _4819 = any(greaterThan(_4897, vec3(_4850)));
                                                                                            }
                                                                                            if (_4819)
                                                                                            {
                                                                                                _4816 = true;
                                                                                                _4817 = _4961;
                                                                                                _4830_ladder_break = true;
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                _4147 = mix(f.origin.data[_4818].w, f.origin.data[_4890].w, _4876);
                                                                                                _4816 = true;
                                                                                                _4817 = mix(_4961, ((textureLod(_5071, vec3(_4897.x / float(f.levels.y), _4897.y / float(f.levels.y), ((float(_4890) * float(f.levels.y)) + _4897.z) / float(f.levels.y * f.levels.x)), 0.0).x * 2.0) - 1.0) * f.range[_4890], _4876);
                                                                                                _4830_ladder_break = true;
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                            if (_4830_ladder_break)
                                                                            {
                                                                                break;
                                                                            }
                                                                            _4818++;
                                                                            continue;
                                                                        }
                                                                        if (!(_4816))
                                                                        {
                                                                            _4816 = true;
                                                                            _4817 = 1000000.0;
                                                                        }
                                                                    }
                                                                    if (!_4146)
                                                                    {
                                                                        _4133 = true;
                                                                        _4134 = false;
                                                                        _4247_ladder_break = true;
                                                                    }
                                                                    else
                                                                    {
                                                                        if (_4137)
                                                                        {
                                                                            if (_4143 <= 0.0)
                                                                            {
                                                                                _4148 = _4144 + (1.5 * _4147);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4148 = _4143;
                                                                            }
                                                                            if (_4817 <= 0.0)
                                                                            {
                                                                                _4149 = _4144 < _4148;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4149 = false;
                                                                            }
                                                                            if (_4149)
                                                                            {
                                                                                _4144 += (_4147 * 0.25);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4149 = false;
                                                                                float _4306 = 0.25 * _4147;
                                                                                if (_4139)
                                                                                {
                                                                                    _4150 = _4445 + ((_4144 - _4237) * _2236);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4150 = originLift + (_4144 * _2236);
                                                                                }
                                                                                float _4319 = _1136 - _4144;
                                                                                bool _4320 = sunlit <= 0.0;
                                                                                if (_4320)
                                                                                {
                                                                                    _4151 = 1000000000.0;
                                                                                }
                                                                                else
                                                                                {
                                                                                    if (_4141)
                                                                                    {
                                                                                        _4135 = _4631 + ((_4238 - _4144) * sunlit);
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4135 = _4319 * sunlit;
                                                                                    }
                                                                                    _4151 = _4135;
                                                                                }
                                                                                if (_4320)
                                                                                {
                                                                                    _4152 = _4319 < (1.5 * _4147);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4152 = false;
                                                                                }
                                                                                bool _4340 = _4817 < ((0.5 * _4147) * clamp(_4144 / (2.0 * _4147), 0.0, 1.0));
                                                                                if (_4340)
                                                                                {
                                                                                    if (_4152)
                                                                                    {
                                                                                        _4153 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4153 = _4817 >= (_4150 - _4306);
                                                                                    }
                                                                                    if (_4153)
                                                                                    {
                                                                                        _4154 = true;
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        _4154 = _4817 >= (_4151 - (0.25 * _4147));
                                                                                    }
                                                                                    _4153 = _4154;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4153 = false;
                                                                                }
                                                                                if (_4153)
                                                                                {
                                                                                    nearMiss = 1.0;
                                                                                }
                                                                                if (!_4152)
                                                                                {
                                                                                    _4154 = _4340;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4154 = false;
                                                                                }
                                                                                if (_4154)
                                                                                {
                                                                                    _4155 = _4817 < (_4150 - _4306);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4155 = false;
                                                                                }
                                                                                if (_4155)
                                                                                {
                                                                                    _4156 = _4817 < (_4151 - (0.25 * _4147));
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4156 = false;
                                                                                }
                                                                                if (_4156)
                                                                                {
                                                                                    t = _4144;
                                                                                    _4133 = true;
                                                                                    _4134 = true;
                                                                                    _4247_ladder_break = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4137 = _4149;
                                                                                    _4144 += max(_4817, _4147 * 0.25);
                                                                                }
                                                                            }
                                                                        }
                                                                        else
                                                                        {
                                                                            _4149 = _4137;
                                                                            _4148 = _4143;
                                                                            float _4306 = 0.25 * _4147;
                                                                            if (_4139)
                                                                            {
                                                                                _4150 = _4445 + ((_4144 - _4237) * _2236);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4150 = originLift + (_4144 * _2236);
                                                                            }
                                                                            float _4319 = _1136 - _4144;
                                                                            bool _4320 = sunlit <= 0.0;
                                                                            if (_4320)
                                                                            {
                                                                                _4151 = 1000000000.0;
                                                                            }
                                                                            else
                                                                            {
                                                                                if (_4141)
                                                                                {
                                                                                    _4135 = _4631 + ((_4238 - _4144) * sunlit);
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4135 = _4319 * sunlit;
                                                                                }
                                                                                _4151 = _4135;
                                                                            }
                                                                            if (_4320)
                                                                            {
                                                                                _4152 = _4319 < (1.5 * _4147);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4152 = false;
                                                                            }
                                                                            bool _4340 = _4817 < ((0.5 * _4147) * clamp(_4144 / (2.0 * _4147), 0.0, 1.0));
                                                                            if (_4340)
                                                                            {
                                                                                if (_4152)
                                                                                {
                                                                                    _4153 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4153 = _4817 >= (_4150 - _4306);
                                                                                }
                                                                                if (_4153)
                                                                                {
                                                                                    _4154 = true;
                                                                                }
                                                                                else
                                                                                {
                                                                                    _4154 = _4817 >= (_4151 - (0.25 * _4147));
                                                                                }
                                                                                _4153 = _4154;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4153 = false;
                                                                            }
                                                                            if (_4153)
                                                                            {
                                                                                nearMiss = 1.0;
                                                                            }
                                                                            if (!_4152)
                                                                            {
                                                                                _4154 = _4340;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4154 = false;
                                                                            }
                                                                            if (_4154)
                                                                            {
                                                                                _4155 = _4817 < (_4150 - _4306);
                                                                            }
                                                                            else
                                                                            {
                                                                                _4155 = false;
                                                                            }
                                                                            if (_4155)
                                                                            {
                                                                                _4156 = _4817 < (_4151 - (0.25 * _4147));
                                                                            }
                                                                            else
                                                                            {
                                                                                _4156 = false;
                                                                            }
                                                                            if (_4156)
                                                                            {
                                                                                t = _4144;
                                                                                _4133 = true;
                                                                                _4134 = true;
                                                                                _4247_ladder_break = true;
                                                                            }
                                                                            else
                                                                            {
                                                                                _4137 = _4149;
                                                                                _4144 += max(_4817, _4147 * 0.25);
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                            if (_4247_ladder_break)
                                                            {
                                                                break;
                                                            }
                                                            _4143 = _4148;
                                                            _4145++;
                                                            continue;
                                                        }
                                                        if (!(_4133))
                                                        {
                                                            _4133 = true;
                                                            _4134 = false;
                                                        }
                                                    }
                                                }
                                            }
                                            if (!_4134)
                                            {
                                                sourceWidth = visibleSum + 1.0;
                                                blocked_1 = blocked;
                                                penumbraSum_1 = penumbraSum;
                                            }
                                            else
                                            {
                                                if (onRect)
                                                {
                                                    sourceWidth = length(p.lampRect.data[chosen[k]].xyz) + p.lampRect.data[chosen[k]].w;
                                                }
                                                else
                                                {
                                                    sourceWidth = 2.0 * _1017;
                                                }
                                                float _2909 = sourceWidth;
                                                sourceWidth = visibleSum;
                                                blocked_1 = blocked + 1.0;
                                                penumbraSum_1 = penumbraSum + ((_2909 * t) / max(_1136 - t, 0.0500000007450580596923828125));
                                            }
                                            visibleSum = sourceWidth;
                                            fieldRays += 1.0;
                                            nearMissSum += nearMiss;
                                        }
                                    }
                                }
                            }
                            if (_138_ladder_break)
                            {
                                break;
                            }
                            k++;
                            blocked = blocked_1;
                            penumbraSum = penumbraSum_1;
                            continue;
                        }
                        if (blocked > 0.0)
                        {
                            penumbra = clamp(penumbraSum / blocked, 0.00200000009499490261077880859375, 1.0);
                        }
                        else
                        {
                            penumbra = 0.00200000009499490261077880859375;
                        }
                        if (f.levels.z == 2)
                        {
                            imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(mappedLitSum * 0.5, 0.00200000009499490261077880859375 + (fieldRays * 0.5), 0.0, 0.0));
                        }
                        else
                        {
                            if (f.levels.z != 0)
                            {
                                imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(blocked * 0.5, max(nearMissSum * 0.5, 0.00200000009499490261077880859375), 0.0, 0.0));
                            }
                            else
                            {
                                if (rawNoise)
                                {
                                    frame = _362;
                                }
                                else
                                {
                                    frame = 0.0;
                                }
                                imageStore(uVisibility, ivec2(gl_GlobalInvocationID.xy), vec4(visibleSum * 0.5, penumbra, frame, 0.0));
                            }
                        }
                    }
                }
            }
        }
    }
}

