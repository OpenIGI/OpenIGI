struct _MatrixStorage_float4x4_ColMajorstd430_0
{
    @align(16) data_0 : array<vec4<f32>, i32(4)>,
};

struct MeshPush_std430_0
{
    @align(16) modelViewProjection_0 : _MatrixStorage_float4x4_ColMajorstd430_0,
    @align(16) markerExposure_0 : vec4<f32>,
    @align(16) normalKey0_0 : vec4<f32>,
    @align(16) normalKey1_0 : vec4<f32>,
    @align(16) normalKey2_0 : vec4<f32>,
};

@binding(0) @group(3) var<storage, read> pushBlocks_0 : array<MeshPush_std430_0>;

@binding(0) @group(2) var<storage, read> uTerrainChunkRecord_0 : array<u32>;

@binding(1) @group(2) var<storage, read> uTerrainChunks_0 : array<vec4<f32>>;

@binding(0) @group(0) var uDiffuse_0 : texture_2d<f32>;

@binding(1) @group(0) var uDiffuseSampler_0 : sampler;

@binding(2) @group(0) var uLightmap_0 : texture_2d<f32>;

@binding(3) @group(0) var uLightmapSampler_0 : sampler;

@binding(0) @group(1) var uEnvironment_0 : texture_cube<f32>;

@binding(1) @group(1) var uEnvironmentSampler_0 : sampler;

@binding(4) @group(0) var uDetail_0 : texture_2d<f32>;

@binding(5) @group(0) var uDetailSampler_0 : sampler;

fn rsqrt_0( x_0 : f32) -> f32
{
    return 1.0f / sqrt(x_0);
}

fn rsqrt_1( x_1 : vec2<f32>) -> vec2<f32>
{
    var result_0 : vec2<f32>;
    var i_0 : i32 = i32(0);
    for(;;)
    {
        if(i_0 < i32(2))
        {
        }
        else
        {
            break;
        }
        result_0[i_0] = rsqrt_0(x_1[i_0]);
        i_0 = i_0 + i32(1);
    }
    return result_0;
}

@id(12) override cLinearScene_0 : i32 = i32(0);

@id(66) override cSamplerDecodes_0 : i32 = i32(0);

@id(64) override cClipYDown_0 : i32 = i32(1);

@id(1) override cReflective_0 : i32 = i32(0);

struct MeshPush_0
{
     modelViewProjection_0 : mat4x4<f32>,
     markerExposure_0 : vec4<f32>,
     normalKey0_0 : vec4<f32>,
     normalKey1_0 : vec4<f32>,
     normalKey2_0 : vec4<f32>,
};

var<private> push_0 : MeshPush_0;

fn TerrainPassWeight_0( colorBgra_0 : vec4<f32>,  morph_0 : f32) -> f32
{
    var _S1 : f32 = colorBgra_0.x;
    var _S2 : bool;
    if(_S1 > 0.99900001287460327f)
    {
        _S2 = (colorBgra_0.y) > 0.99900001287460327f;
    }
    else
    {
        _S2 = false;
    }
    if(_S2)
    {
        _S2 = (colorBgra_0.z) > 0.99900001287460327f;
    }
    else
    {
        _S2 = false;
    }
    if(_S2)
    {
        var selector_0 : f32 = colorBgra_0.w * 3.0f;
        var _S3 : f32;
        if(selector_0 < 0.5f)
        {
            _S3 = 0.0f;
        }
        else
        {
            if(selector_0 < 1.5f)
            {
                _S3 = morph_0;
            }
            else
            {
                if(selector_0 < 2.5f)
                {
                    _S3 = 1.0f - morph_0;
                }
                else
                {
                    _S3 = 1.0f;
                }
            }
        }
        return _S3;
    }
    return colorBgra_0.z + (colorBgra_0.y - _S1) * morph_0;
}

fn IsMappedRig_0( marker_0 : f32) -> bool
{
    var _S4 : bool;
    if(marker_0 == 0.25f)
    {
        _S4 = true;
    }
    else
    {
        _S4 = marker_0 == 0.375f;
    }
    return _S4;
}

fn OpenIgiClipY_0( y_0 : f32) -> f32
{
    var _S5 : f32;
    if(cClipYDown_0 != i32(0))
    {
        _S5 = - y_0;
    }
    else
    {
        _S5 = y_0;
    }
    return _S5;
}

@id(6) override cSunAmbientRed_0 : f32 = 0.0f;

@id(7) override cSunAmbientGreen_0 : f32 = 0.0f;

@id(8) override cSunAmbientBlue_0 : f32 = 0.0f;

@id(9) override cSunRed_0 : f32 = 0.0f;

@id(10) override cSunGreen_0 : f32 = 0.0f;

@id(11) override cSunBlue_0 : f32 = 0.0f;

struct Varyings_0
{
    @builtin(position) position_0 : vec4<f32>,
    @location(0) diffuseUv_0 : vec2<f32>,
    @location(1) lightmapUv_0 : vec2<f32>,
    @location(2) color_0 : vec4<f32>,
    @location(3) normal_0 : vec3<f32>,
    @location(4) fade_0 : f32,
    @location(5) fog_0 : f32,
    @location(6) reflection_0 : vec3<f32>,
    @interpolate(flat) @location(7) pushIndex_0 : u32,
};

struct vertexInput_0
{
    @location(0) position_1 : vec3<f32>,
    @location(1) normal_1 : vec3<f32>,
    @location(2) diffuseUv_1 : vec2<f32>,
    @location(3) lightmapUv_1 : vec2<f32>,
    @location(4) colorBgra_1 : vec4<f32>,
    @location(5) previousPosition_0 : vec3<f32>,
    @location(6) previousNormal_0 : vec3<f32>,
    @location(7) chunk_0 : u32,
};

@vertex
fn vertexMain( _S6 : vertexInput_0, @builtin(instance_index) instance_0 : u32) -> Varyings_0
{
    var _S7 : MeshPush_std430_0 = pushBlocks_0[instance_0];
    push_0.modelViewProjection_0 = mat4x4<f32>(_S7.modelViewProjection_0.data_0[i32(0)][i32(0)], _S7.modelViewProjection_0.data_0[i32(1)][i32(0)], _S7.modelViewProjection_0.data_0[i32(2)][i32(0)], _S7.modelViewProjection_0.data_0[i32(3)][i32(0)], _S7.modelViewProjection_0.data_0[i32(0)][i32(1)], _S7.modelViewProjection_0.data_0[i32(1)][i32(1)], _S7.modelViewProjection_0.data_0[i32(2)][i32(1)], _S7.modelViewProjection_0.data_0[i32(3)][i32(1)], _S7.modelViewProjection_0.data_0[i32(0)][i32(2)], _S7.modelViewProjection_0.data_0[i32(1)][i32(2)], _S7.modelViewProjection_0.data_0[i32(2)][i32(2)], _S7.modelViewProjection_0.data_0[i32(3)][i32(2)], _S7.modelViewProjection_0.data_0[i32(0)][i32(3)], _S7.modelViewProjection_0.data_0[i32(1)][i32(3)], _S7.modelViewProjection_0.data_0[i32(2)][i32(3)], _S7.modelViewProjection_0.data_0[i32(3)][i32(3)]);
    push_0.markerExposure_0 = _S7.markerExposure_0;
    push_0.normalKey0_0 = _S7.normalKey0_0;
    push_0.normalKey1_0 = _S7.normalKey1_0;
    push_0.normalKey2_0 = _S7.normalKey2_0;
    var output_0 : Varyings_0;
    output_0.pushIndex_0 = instance_0;
    var record_0 : u32 = uTerrainChunkRecord_0[_S6.chunk_0];
    if(record_0 == u32(4294967295))
    {
        var _S8 : vec4<f32> = vec4<f32>(0.0f);
        var _S9 : vec2<f32> = vec2<f32>(0.0f);
        var _S10 : vec3<f32> = vec3<f32>(0.0f);
        output_0.position_0 = _S8;
        output_0.diffuseUv_0 = _S9;
        output_0.lightmapUv_0 = _S9;
        output_0.color_0 = _S8;
        output_0.normal_0 = _S10;
        output_0.fade_0 = 0.0f;
        output_0.fog_0 = 0.0f;
        output_0.reflection_0 = _S10;
        output_0.pushIndex_0 = u32(0);
        output_0.position_0 = vec4<f32>(2.0f, 2.0f, 2.0f, 1.0f);
        output_0.pushIndex_0 = instance_0;
        return output_0;
    }
    var at_0 : u32 = record_0 * u32(6);
    push_0.modelViewProjection_0 = transpose(mat4x4<f32>(uTerrainChunks_0[at_0], uTerrainChunks_0[at_0 + u32(1)], uTerrainChunks_0[at_0 + u32(2)], uTerrainChunks_0[at_0 + u32(3)]));
    var _S11 : vec3<f32> = uTerrainChunks_0[at_0 + u32(4)].xyz;
    push_0.normalKey0_0.x = _S11.x;
    push_0.normalKey0_0.y = _S11.y;
    push_0.normalKey0_0.z = _S11.z;
    var _S12 : vec3<f32> = uTerrainChunks_0[at_0 + u32(5)].xyz;
    push_0.normalKey1_0.x = _S12.x;
    push_0.normalKey1_0.y = _S12.y;
    push_0.normalKey1_0.z = _S12.z;
    var _S13 : vec3<f32> = vec3<f32>(push_0.markerExposure_0.z);
    var localPosition_0 : vec3<f32> = _S6.position_1 + _S13 * (_S6.previousPosition_0 - _S6.position_1);
    var localNormal_0 : vec3<f32> = _S6.normal_1 + _S13 * (_S6.previousNormal_0 - _S6.normal_1);
    const _S14 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    output_0.reflection_0 = _S14;
    if(cReflective_0 != i32(0))
    {
        var toEye_0 : vec3<f32> = normalize((vec3<f32>(0) - localPosition_0));
        var unitNormal_0 : vec3<f32> = normalize(localNormal_0);
        output_0.reflection_0 = vec3<f32>((2.0f * dot(toEye_0, unitNormal_0))) * unitNormal_0 - toEye_0;
    }
    output_0.fade_0 = 1.0f;
    var terrain_0 : f32;
    if((abs(push_0.markerExposure_0.x)) > 0.5f)
    {
        terrain_0 = push_0.normalKey0_0.w;
    }
    else
    {
        terrain_0 = 0.0f;
    }
    var _S15 : bool = terrain_0 > 0.5f;
    var fogDensity_0 : f32;
    var localPosition_1 : vec3<f32>;
    var diffuseUv_2 : vec2<f32>;
    if(_S15)
    {
        var ramp_0 : vec3<f32> = push_0.normalKey0_0.xyz;
        var target_0 : vec3<f32> = _S6.position_1 + push_0.normalKey1_0.xyz + _S6.normal_1;
        var morph_1 : f32 = clamp((max(abs(target_0.x), max(abs(target_0.y), abs(target_0.z))) * ramp_0.x - ramp_0.y) * ramp_0.z, 0.0f, 1.0f);
        var _S16 : vec3<f32> = _S6.position_1 + _S6.normal_1 * vec3<f32>(morph_1);
        var diffuseUv_3 : vec2<f32> = _S6.diffuseUv_1 + _S6.lightmapUv_1 * vec2<f32>(morph_1);
        var material_0 : f32 = TerrainPassWeight_0(_S6.colorBgra_1, morph_1);
        if(terrain_0 > 2.5f)
        {
            fogDensity_0 = 1.0f;
        }
        else
        {
            if(terrain_0 > 1.5f)
            {
                fogDensity_0 = 1.0f - morph_1;
            }
            else
            {
                fogDensity_0 = morph_1;
            }
            fogDensity_0 = material_0 * fogDensity_0;
        }
        output_0.fade_0 = fogDensity_0;
        localPosition_1 = _S16;
        diffuseUv_2 = diffuseUv_3;
    }
    else
    {
        localPosition_1 = localPosition_0;
        diffuseUv_2 = _S6.diffuseUv_1;
    }
    var clip_0 : vec4<f32> = (((vec4<f32>(localPosition_1, 1.0f)) * (push_0.modelViewProjection_0)));
    var _S17 : bool;
    if((abs(push_0.markerExposure_0.x)) > 0.5f)
    {
        _S17 = (push_0.markerExposure_0.x) < 1.5f;
    }
    else
    {
        _S17 = false;
    }
    if(_S17)
    {
        fogDensity_0 = push_0.normalKey2_0.w;
    }
    else
    {
        fogDensity_0 = 0.0f;
    }
    var _S18 : bool = fogDensity_0 > 0.0f;
    var handed_0 : f32;
    if(_S18)
    {
        handed_0 = clamp(exp(- fogDensity_0 * max(clip_0.w, 0.0f)), 0.0f, 1.0f);
    }
    else
    {
        handed_0 = 1.0f;
    }
    output_0.fog_0 = handed_0;
    if(_S18)
    {
        _S17 = terrain_0 < 0.5f;
    }
    else
    {
        _S17 = false;
    }
    if(_S17)
    {
        _S17 = (push_0.normalKey1_0.w) > 0.0f;
    }
    else
    {
        _S17 = false;
    }
    if(_S17)
    {
        output_0.fog_0 = clamp(push_0.normalKey1_0.w - fogDensity_0 * clip_0.w, 0.0f, 1.0f);
    }
    if(IsMappedRig_0(push_0.markerExposure_0.x))
    {
        output_0.reflection_0 = vec3<f32>(clip_0.xy * vec2<f32>(length(push_0.normalKey0_0.xyz)) / max(vec2<f32>(length(push_0.modelViewProjection_0[i32(0)].xyz), length(push_0.modelViewProjection_0[i32(1)].xyz)), vec2<f32>(9.99999993922529029e-09f)), clip_0.w);
    }
    clip_0[i32(1)] = OpenIgiClipY_0(clip_0.y);
    clip_0[i32(2)] = (clip_0.w - clip_0.z) * 0.5f;
    output_0.position_0 = clip_0;
    output_0.diffuseUv_0 = diffuseUv_2;
    output_0.lightmapUv_0 = _S6.lightmapUv_1;
    var _S19 : vec4<f32>;
    if(_S15)
    {
        _S19 = vec4<f32>(1.0f, 1.0f, 1.0f, 1.0f);
    }
    else
    {
        _S19 = _S6.colorBgra_1.zyxw;
    }
    output_0.color_0 = _S19;
    var sunModel_0 : vec3<f32> = push_0.normalKey0_0.xyz;
    if((abs(push_0.markerExposure_0.x)) > 0.5f)
    {
        _S17 = terrain_0 < 0.5f;
    }
    else
    {
        _S17 = false;
    }
    if(_S17)
    {
        _S17 = (push_0.normalKey0_0.w) >= 0.0f;
    }
    else
    {
        _S17 = false;
    }
    if(_S17)
    {
        _S17 = (dot(sunModel_0, sunModel_0)) > 9.99999993922529029e-09f;
    }
    else
    {
        _S17 = false;
    }
    if(_S17)
    {
        var normalLength_0 : f32 = length(localNormal_0);
        if(normalLength_0 > 0.0f)
        {
            handed_0 = dot(localNormal_0 / vec3<f32>(normalLength_0), sunModel_0);
        }
        else
        {
            handed_0 = 0.0f;
        }
        var _S20 : vec3<f32> = output_0.color_0.xyz * clamp(vec3<f32>(cSunAmbientRed_0, cSunAmbientGreen_0, cSunAmbientBlue_0) + vec3<f32>(cSunRed_0, cSunGreen_0, cSunBlue_0) * vec3<f32>(max(handed_0, 0.0f)), vec3<f32>(0.0f), vec3<f32>(1.0f));
        output_0.color_0.x = _S20.x;
        output_0.color_0.y = _S20.y;
        output_0.color_0.z = _S20.z;
    }
    var thirdRow_0 : vec3<f32> = push_0.normalKey2_0.xyz;
    var thirdRow_1 : vec3<f32>;
    if((abs(push_0.markerExposure_0.x)) < 0.5f)
    {
        var crossed_0 : vec3<f32> = cross(push_0.normalKey0_0.xyz, push_0.normalKey1_0.xyz);
        if((dot(thirdRow_0, thirdRow_0)) > 2.0f)
        {
            handed_0 = -1.0f;
        }
        else
        {
            handed_0 = 1.0f;
        }
        var crossedLength_0 : f32 = length(crossed_0);
        if(crossedLength_0 > 0.0f)
        {
            localPosition_1 = crossed_0 * vec3<f32>((handed_0 * length(push_0.normalKey0_0.xyz) / crossedLength_0));
        }
        else
        {
            localPosition_1 = _S14;
        }
        thirdRow_1 = localPosition_1;
    }
    else
    {
        thirdRow_1 = thirdRow_0;
    }
    output_0.normal_0 = vec3<f32>(dot(push_0.normalKey0_0.xyz, localNormal_0), dot(push_0.normalKey1_0.xyz, localNormal_0), dot(thirdRow_1, localNormal_0));
    return output_0;
}

struct SurfaceDerivatives_0
{
     dPositionX_0 : vec3<f32>,
     dPositionY_0 : vec3<f32>,
     dUvX_0 : vec2<f32>,
     dUvY_0 : vec2<f32>,
};

fn SurfaceGradients_0( position_2 : vec3<f32>,  uv_0 : vec2<f32>) -> SurfaceDerivatives_0
{
    var gradients_0 : SurfaceDerivatives_0;
    gradients_0.dPositionX_0 = dpdx(position_2);
    gradients_0.dPositionY_0 = dpdy(position_2);
    gradients_0.dUvX_0 = dpdx(uv_0);
    gradients_0.dUvY_0 = dpdy(uv_0);
    return gradients_0;
}

fn EncodeSrgb_0( c_0 : vec3<f32>) -> vec3<f32>
{
    return mix(vec3<f32>(1.0549999475479126f) * pow(max(c_0, vec3<f32>(0.0f, 0.0f, 0.0f)), vec3<f32>(0.4166666567325592f, 0.4166666567325592f, 0.4166666567325592f)) - vec3<f32>(0.05499999970197678f), c_0 * vec3<f32>(12.92000007629394531f), step(c_0, vec3<f32>(0.00313080009073019f, 0.00313080009073019f, 0.00313080009073019f)));
}

fn SampledDisplay_0( sampled_0 : vec3<f32>) -> vec3<f32>
{
    var _S21 : vec3<f32>;
    if(cSamplerDecodes_0 != i32(0))
    {
        _S21 = EncodeSrgb_0(sampled_0);
    }
    else
    {
        _S21 = sampled_0;
    }
    return _S21;
}

@id(0) override cAlphaReference_0 : f32 = 0.50196081399917603f;

fn DecodeSrgb_0( c_1 : vec3<f32>) -> vec3<f32>
{
    return mix(pow(max((c_1 + vec3<f32>(0.05499999970197678f)) / vec3<f32>(1.0549999475479126f), vec3<f32>(0.0f, 0.0f, 0.0f)), vec3<f32>(2.40000009536743164f, 2.40000009536743164f, 2.40000009536743164f)), c_1 / vec3<f32>(12.92000007629394531f), step(c_1, vec3<f32>(0.04044999927282333f, 0.04044999927282333f, 0.04044999927282333f)));
}

fn CotangentFrame_0( normal_2 : vec3<f32>,  gradients_1 : SurfaceDerivatives_0,  tangentAxis_0 : ptr<function, vec3<f32>>,  bitangentAxis_0 : ptr<function, vec3<f32>>)
{
    var crossY_0 : vec3<f32> = cross(gradients_1.dPositionY_0, normal_2);
    var crossX_0 : vec3<f32> = cross(normal_2, gradients_1.dPositionX_0);
    var tangent_0 : vec3<f32> = crossY_0 * vec3<f32>(gradients_1.dUvX_0.x) + crossX_0 * vec3<f32>(gradients_1.dUvY_0.x);
    var bitangent_0 : vec3<f32> = crossY_0 * vec3<f32>(gradients_1.dUvX_0.y) + crossX_0 * vec3<f32>(gradients_1.dUvY_0.y);
    var _S22 : vec3<f32> = vec3<f32>(rsqrt_0(max(max(dot(tangent_0, tangent_0), dot(bitangent_0, bitangent_0)), 9.99999993922529029e-09f)));
    (*tangentAxis_0) = tangent_0 * _S22;
    (*bitangentAxis_0) = bitangent_0 * _S22;
    return;
}

fn RigNormal_0( input_0 : Varyings_0,  gradients_2 : SurfaceDerivatives_0,  roughness_0 : ptr<function, f32>,  metallic_0 : ptr<function, f32>) -> vec3<f32>
{
    (*roughness_0) = 0.44999998807907104f;
    (*metallic_0) = 0.34999999403953552f;
    if(!IsMappedRig_0(push_0.markerExposure_0.x))
    {
        return normalize(input_0.normal_0);
    }
    var packed_0 : vec4<f32> = (textureSampleGrad((uDetail_0), (uDetailSampler_0), (input_0.diffuseUv_0), (gradients_2.dUvX_0), (gradients_2.dUvY_0)));
    (*roughness_0) = clamp(packed_0.z, 0.11999999731779099f, 1.0f);
    (*metallic_0) = packed_0.w;
    var face_0 : vec3<f32> = cross(gradients_2.dPositionX_0, gradients_2.dPositionY_0);
    var _S23 : vec3<f32> = input_0.normal_0;
    var n_0 : vec3<f32>;
    if((dot(_S23, _S23)) > 1.00000001686238353e-16f)
    {
        n_0 = input_0.normal_0;
    }
    else
    {
        n_0 = face_0;
    }
    var n_1 : vec3<f32> = n_0 * vec3<f32>(rsqrt_0(max(dot(n_0, n_0), 1.00000000317107685e-30f)));
    if((dot(n_1, input_0.reflection_0)) > 0.0f)
    {
        n_0 = (vec3<f32>(0) - n_1);
    }
    else
    {
        n_0 = n_1;
    }
    var t_0 : vec3<f32>;
    var b_0 : vec3<f32>;
    CotangentFrame_0(n_0, gradients_2, &(t_0), &(b_0));
    var _S24 : f32 = dot(t_0, t_0);
    var _S25 : f32 = dot(b_0, b_0);
    var scales_0 : vec2<f32> = rsqrt_1(max(vec2<f32>(_S24, _S25), vec2<f32>(max(1.00000001686238353e-16f, max(_S24, _S25) * 9.99999997475242708e-07f))));
    var xy_0 : vec2<f32> = packed_0.xy * vec2<f32>(2.0f) - vec2<f32>(1.0f);
    return normalize(n_0 * vec3<f32>(sqrt(max(1.0f - dot(xy_0, xy_0), 0.00009999999747379f))) + t_0 * vec3<f32>((xy_0.x * scales_0.x)) + b_0 * vec3<f32>((xy_0.y * scales_0.y)));
}

struct pixelOutput_0
{
    @location(0) output_1 : vec4<f32>,
};

struct pixelInput_0
{
    @location(0) diffuseUv_4 : vec2<f32>,
    @location(1) lightmapUv_2 : vec2<f32>,
    @location(2) color_1 : vec4<f32>,
    @location(3) normal_3 : vec3<f32>,
    @location(4) fade_1 : f32,
    @location(5) fog_1 : f32,
    @location(6) reflection_1 : vec3<f32>,
    @interpolate(flat) @location(7) pushIndex_1 : u32,
};

@fragment
fn fragmentMain( _S26 : pixelInput_0, @builtin(position) position_3 : vec4<f32>) -> pixelOutput_0
{
    var _S27 : Varyings_0 = Varyings_0( position_3, _S26.diffuseUv_4, _S26.lightmapUv_2, _S26.color_1, _S26.normal_3, _S26.fade_1, _S26.fog_1, _S26.reflection_1, _S26.pushIndex_1 );
    var _S28 : MeshPush_std430_0 = pushBlocks_0[_S26.pushIndex_1];
    push_0.modelViewProjection_0 = mat4x4<f32>(_S28.modelViewProjection_0.data_0[i32(0)][i32(0)], _S28.modelViewProjection_0.data_0[i32(1)][i32(0)], _S28.modelViewProjection_0.data_0[i32(2)][i32(0)], _S28.modelViewProjection_0.data_0[i32(3)][i32(0)], _S28.modelViewProjection_0.data_0[i32(0)][i32(1)], _S28.modelViewProjection_0.data_0[i32(1)][i32(1)], _S28.modelViewProjection_0.data_0[i32(2)][i32(1)], _S28.modelViewProjection_0.data_0[i32(3)][i32(1)], _S28.modelViewProjection_0.data_0[i32(0)][i32(2)], _S28.modelViewProjection_0.data_0[i32(1)][i32(2)], _S28.modelViewProjection_0.data_0[i32(2)][i32(2)], _S28.modelViewProjection_0.data_0[i32(3)][i32(2)], _S28.modelViewProjection_0.data_0[i32(0)][i32(3)], _S28.modelViewProjection_0.data_0[i32(1)][i32(3)], _S28.modelViewProjection_0.data_0[i32(2)][i32(3)], _S28.modelViewProjection_0.data_0[i32(3)][i32(3)]);
    push_0.markerExposure_0 = _S28.markerExposure_0;
    push_0.normalKey0_0 = _S28.normalKey0_0;
    push_0.normalKey1_0 = _S28.normalKey1_0;
    push_0.normalKey2_0 = _S28.normalKey2_0;
    var gradients_3 : SurfaceDerivatives_0 = SurfaceGradients_0(_S26.reflection_1, _S26.diffuseUv_4);
    var diffuse_0 : vec4<f32> = (textureSample((uDiffuse_0), (uDiffuseSampler_0), (_S26.diffuseUv_4)));
    var lightmap_0 : vec3<f32> = SampledDisplay_0((textureSample((uLightmap_0), (uLightmapSampler_0), (_S26.lightmapUv_2))).xyz);
    var marker_1 : f32 = push_0.markerExposure_0.x;
    var translucent_0 : bool = marker_1 < 0.0f;
    var _S29 : bool;
    if(marker_1 == -2.0f)
    {
        _S29 = (diffuse_0.w) <= 0.00392156885936856f;
    }
    else
    {
        _S29 = false;
    }
    if(_S29)
    {
        discard;
    }
    if(!translucent_0)
    {
        _S29 = (diffuse_0.w) < cAlphaReference_0;
    }
    else
    {
        _S29 = false;
    }
    if(_S29)
    {
        discard;
    }
    if((abs(push_0.normalKey0_0.w)) > 0.5f)
    {
        _S29 = true;
    }
    else
    {
        _S29 = marker_1 < 0.5f;
    }
    var modelTint_0 : vec3<f32>;
    if(_S29)
    {
        modelTint_0 = vec3<f32>(1.0f, 1.0f, 1.0f);
    }
    else
    {
        modelTint_0 = push_0.normalKey1_0.xyz;
    }
    var _S30 : bool = (abs(marker_1)) > 0.5f;
    if(_S30)
    {
        _S29 = cLinearScene_0 == i32(0);
    }
    else
    {
        _S29 = false;
    }
    var lightmapGain_0 : f32;
    if(_S29)
    {
        lightmapGain_0 = push_0.markerExposure_0.y;
    }
    else
    {
        lightmapGain_0 = 1.0f;
    }
    var base_0 : vec3<f32> = SampledDisplay_0(diffuse_0.xyz) * lightmap_0 * vec3<f32>(lightmapGain_0) * _S26.color_1.xyz * vec3<f32>(_S26.fade_1) * modelTint_0;
    var base_1 : vec3<f32>;
    if(cReflective_0 != i32(0))
    {
        var reflected_0 : vec3<f32> = (textureSample((uEnvironment_0), (uEnvironmentSampler_0), (normalize(_S26.reflection_1).xzy))).xyz;
        if(!IsMappedRig_0(marker_1))
        {
            base_1 = base_0 + SampledDisplay_0(reflected_0);
        }
        else
        {
            base_1 = base_0;
        }
    }
    else
    {
        base_1 = base_0;
    }
    var alpha_0 : f32;
    if(translucent_0)
    {
        alpha_0 = diffuse_0.w * _S26.color_1.w;
    }
    else
    {
        if(marker_1 > 1.5f)
        {
            _S29 = true;
        }
        else
        {
            _S29 = marker_1 < 0.5f;
        }
        if(_S29)
        {
            lightmapGain_0 = 0.0f;
        }
        else
        {
            lightmapGain_0 = marker_1;
        }
        alpha_0 = lightmapGain_0;
    }
    var fogShare_0 : f32;
    if(_S30)
    {
        if((push_0.normalKey0_0.w) < -0.5f)
        {
            fogShare_0 = _S26.color_1.x;
        }
        else
        {
            fogShare_0 = 1.0f;
        }
        var shown_0 : vec3<f32> = mix(push_0.normalKey2_0.xyz * vec3<f32>(fogShare_0), base_1, vec3<f32>(_S26.fog_1));
        if(cLinearScene_0 != i32(0))
        {
            var _S31 : pixelOutput_0 = pixelOutput_0( vec4<f32>(DecodeSrgb_0(max(shown_0, vec3<f32>(0.0f, 0.0f, 0.0f))) * vec3<f32>(push_0.markerExposure_0.y), alpha_0) );
            return _S31;
        }
        var _S32 : pixelOutput_0 = pixelOutput_0( vec4<f32>(shown_0, alpha_0) );
        return _S32;
    }
    if(cLinearScene_0 != i32(0))
    {
        base_1 = DecodeSrgb_0(max(base_1, vec3<f32>(0.0f, 0.0f, 0.0f)));
    }
    var keyDirection_0 : vec3<f32> = normalize(push_0.normalKey2_0.xyz);
    var fillDirection_0 : vec3<f32> = normalize(vec3<f32>(0.55000001192092896f, -0.20000000298023224f, -0.55000001192092896f));
    var roughness_1 : f32;
    var metallic_1 : f32;
    var normal_4 : vec3<f32> = RigNormal_0(_S27, gradients_3, &(roughness_1), &(metallic_1));
    var _S33 : f32 = push_0.normalKey0_0.w;
    var _S34 : f32 = push_0.normalKey1_0.w;
    var _S35 : f32 = push_0.normalKey2_0.w;
    var keyColour_0 : vec3<f32> = vec3<f32>(_S33, _S34, _S35);
    var ambientColour_0 : vec3<f32> = vec3<f32>(push_0.markerExposure_0.w, push_0.markerExposure_0.w, push_0.markerExposure_0.w);
    if(IsMappedRig_0(marker_1))
    {
        var keyColour_1 : vec3<f32> = keyColour_0 * vec3<f32>((3.20000004768371582f / (3.20000004768371582f + max(_S33, max(_S34, _S35)))));
        var _S36 : vec3<f32> = vec3<f32>(1.0f);
        var ambientColour_1 : vec3<f32> = ambientColour_0 / (_S36 + ambientColour_0);
        var v_0 : vec3<f32> = normalize((vec3<f32>(0) - _S26.reflection_1));
        var _S37 : f32 = max(dot(normal_4, v_0), 0.00100000004749745f);
        var nl_0 : f32 = saturate(dot(normal_4, keyDirection_0));
        var h_0 : vec3<f32> = keyDirection_0 + v_0;
        var h_1 : vec3<f32> = h_0 * vec3<f32>(rsqrt_0(max(dot(h_0, h_0), 9.99999993922529029e-09f)));
        var nh_0 : f32 = saturate(dot(normal_4, h_1));
        var f0_0 : vec3<f32> = mix(vec3<f32>(0.03999999910593033f), base_1, vec3<f32>(metallic_1));
        var f_0 : vec3<f32> = f0_0 + (_S36 - f0_0) * vec3<f32>(pow(1.0f - saturate(dot(v_0, h_1)), 5.0f));
        var a_0 : f32 = roughness_1 * roughness_1;
        var a2_0 : f32 = a_0 * a_0;
        var d_0 : f32 = 1.0f + nh_0 * nh_0 * (a2_0 - 1.0f);
        var _S38 : f32 = 1.0f - a2_0;
        var vis_0 : f32 = 0.5f / max(0.00009999999747379f, nl_0 * sqrt(_S37 * _S37 * _S38 + a2_0) + _S37 * sqrt(nl_0 * nl_0 * _S38 + a2_0));
        var diffuseTerm_0 : vec3<f32> = base_1 * vec3<f32>((1.0f - metallic_1));
        if(marker_1 == 0.375f)
        {
            fogShare_0 = mix(0.07999999821186066f, 1.0f, metallic_1);
        }
        else
        {
            fogShare_0 = 1.0f;
        }
        var width_0 : f32 = 0.07000000029802322f + 1.39999997615814209f * a_0;
        var fill_0 : vec3<f32> = ambientColour_1 + keyColour_1 * vec3<f32>(0.31999999284744263f);
        var lit_0 : vec3<f32> = keyColour_1 * vec3<f32>(nl_0) * ((_S36 - f_0) * diffuseTerm_0 + vec3<f32>(fogShare_0) * f_0 * vec3<f32>((a2_0 * vis_0 / (d_0 * d_0)))) + diffuseTerm_0 * (fill_0 * vec3<f32>((0.64999997615814209f + 0.34999999403953552f * saturate(dot(normal_4, fillDirection_0))))) + vec3<f32>(fogShare_0) * (f0_0 + (max(vec3<f32>((1.0f - roughness_1)), f0_0) - f0_0) * vec3<f32>(pow(1.0f - saturate(_S37), 5.0f))) * fill_0 * mix(vec3<f32>(0.34000000357627869f, 0.31000000238418579f, 0.2800000011920929f), vec3<f32>(1.1799999475479126f, 1.36000001430511475f, 1.62000000476837158f), vec3<f32>(smoothstep(- width_0, width_0, reflect((vec3<f32>(0) - v_0), normal_4).y))) * vec3<f32>((1.0f - 0.44999998807907104f * a_0));
        var _S39 : pixelOutput_0 = pixelOutput_0( vec4<f32>(lit_0 * vec3<f32>((1.0f / (1.0f + 0.44999998807907104f * max(lit_0.x, max(lit_0.y, lit_0.z))))) * vec3<f32>(push_0.markerExposure_0.y), alpha_0) );
        return _S39;
    }
    const toEye_1 : vec3<f32> = vec3<f32>(0.0f, 0.0f, -1.0f);
    var specularColour_0 : vec3<f32> = mix(vec3<f32>(0.03999999910593033f, 0.03999999910593033f, 0.03999999910593033f), base_1, vec3<f32>(metallic_1));
    var _S40 : vec3<f32> = vec3<f32>(max(dot(normal_4, keyDirection_0), 0.0f));
    var gloss_0 : f32 = exp2(1.0f + 11.0f * (1.0f - roughness_1));
    var rim_0 : f32 = pow(1.0f - saturate(abs(dot(normal_4, toEye_1))), 4.0f);
    var _S41 : vec3<f32> = specularColour_0 * keyColour_0;
    var _S42 : pixelOutput_0 = pixelOutput_0( vec4<f32>((base_1 * vec3<f32>((1.0f - metallic_1)) * (ambientColour_0 + keyColour_0 * _S40 + keyColour_0 * vec3<f32>(0.25f) * vec3<f32>(max(dot(normal_4, fillDirection_0), 0.0f))) + min(ambientColour_0, vec3<f32>(0.34999999403953552f)) * vec3<f32>(mix(0.55000001192092896f, 1.0f, saturate(0.5f + 0.5f * reflect((vec3<f32>(0) - toEye_1), normal_4).y))) * (max(specularColour_0, vec3<f32>(0.03999999910593033f)) + vec3<f32>((0.07500000298023224f * rim_0))) + _S41 * vec3<f32>((pow(max(dot(normal_4, normalize(keyDirection_0 + toEye_1)), 0.0f), gloss_0) * (gloss_0 + 8.0f) / 25.0f)) * _S40 + _S41 * vec3<f32>(rim_0) * vec3<f32>(0.34999999403953552f) * vec3<f32>((0.25f + metallic_1))) * vec3<f32>(push_0.markerExposure_0.y), alpha_0) );
    return _S42;
}

