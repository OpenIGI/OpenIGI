struct _MatrixStorage_float4x4_ColMajorstd140_0
{
    @align(16) data_0 : array<vec4<f32>, i32(4)>,
};

struct CardPush_std140_0
{
    @align(16) modelViewProjection_0 : _MatrixStorage_float4x4_ColMajorstd140_0,
    @align(16) normal0_0 : vec4<f32>,
    @align(16) normal1_0 : vec4<f32>,
    @align(16) normal2_0 : vec4<f32>,
    @align(16) material_0 : vec4<f32>,
};

@binding(0) @group(3) var<uniform> push_0 : CardPush_std140_0;
@binding(0) @group(0) var uDiffuse_0 : texture_2d<f32>;

@binding(1) @group(0) var uDiffuseSampler_0 : sampler;

@binding(4) @group(0) var uDetail_0 : texture_2d<f32>;

@binding(5) @group(0) var uDetailSampler_0 : sampler;

@id(66) override cSamplerDecodes_0 : i32 = i32(0);

fn rsqrt_0( x_0 : f32) -> f32
{
    return 1.0f / sqrt(x_0);
}

@id(64) override cClipYDown_0 : i32 = i32(1);

fn OpenIgiClipY_0( y_0 : f32) -> f32
{
    var _S1 : f32;
    if(cClipYDown_0 != i32(0))
    {
        _S1 = - y_0;
    }
    else
    {
        _S1 = y_0;
    }
    return _S1;
}

struct Varyings_0
{
    @builtin(position) position_0 : vec4<f32>,
    @location(0) diffuseUv_0 : vec2<f32>,
    @location(1) color_0 : vec4<f32>,
    @location(2) modelNormal_0 : vec3<f32>,
    @location(3) modelPosition_0 : vec3<f32>,
};

struct vertexInput_0
{
    @location(0) position_1 : vec3<f32>,
    @location(1) normal_0 : vec3<f32>,
    @location(2) diffuseUv_1 : vec2<f32>,
    @location(3) lightmapUv_0 : vec2<f32>,
    @location(4) colorBgra_0 : vec4<f32>,
};

@vertex
fn vertexMain( _S2 : vertexInput_0) -> Varyings_0
{
    var _S3 : vec4<f32> = (((vec4<f32>(_S2.position_1, 1.0f)) * (mat4x4<f32>(push_0.modelViewProjection_0.data_0[i32(0)][i32(0)], push_0.modelViewProjection_0.data_0[i32(1)][i32(0)], push_0.modelViewProjection_0.data_0[i32(2)][i32(0)], push_0.modelViewProjection_0.data_0[i32(3)][i32(0)], push_0.modelViewProjection_0.data_0[i32(0)][i32(1)], push_0.modelViewProjection_0.data_0[i32(1)][i32(1)], push_0.modelViewProjection_0.data_0[i32(2)][i32(1)], push_0.modelViewProjection_0.data_0[i32(3)][i32(1)], push_0.modelViewProjection_0.data_0[i32(0)][i32(2)], push_0.modelViewProjection_0.data_0[i32(1)][i32(2)], push_0.modelViewProjection_0.data_0[i32(2)][i32(2)], push_0.modelViewProjection_0.data_0[i32(3)][i32(2)], push_0.modelViewProjection_0.data_0[i32(0)][i32(3)], push_0.modelViewProjection_0.data_0[i32(1)][i32(3)], push_0.modelViewProjection_0.data_0[i32(2)][i32(3)], push_0.modelViewProjection_0.data_0[i32(3)][i32(3)]))));
    var clip_0 : vec4<f32> = _S3;
    clip_0[i32(1)] = OpenIgiClipY_0(_S3.y);
    clip_0[i32(2)] = (clip_0.z + clip_0.w) * 0.5f;
    var output_0 : Varyings_0;
    output_0.position_0 = clip_0;
    output_0.modelNormal_0 = _S2.normal_0;
    output_0.modelPosition_0 = _S2.position_1;
    output_0.diffuseUv_0 = _S2.diffuseUv_1;
    output_0.color_0 = _S2.colorBgra_0.zyxw;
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

fn CotangentFrame_0( normal_1 : vec3<f32>,  gradients_1 : SurfaceDerivatives_0,  tangentAxis_0 : ptr<function, vec3<f32>>,  bitangentAxis_0 : ptr<function, vec3<f32>>)
{
    var crossY_0 : vec3<f32> = cross(gradients_1.dPositionY_0, normal_1);
    var crossX_0 : vec3<f32> = cross(normal_1, gradients_1.dPositionX_0);
    var tangent_0 : vec3<f32> = crossY_0 * vec3<f32>(gradients_1.dUvX_0.x) + crossX_0 * vec3<f32>(gradients_1.dUvY_0.x);
    var bitangent_0 : vec3<f32> = crossY_0 * vec3<f32>(gradients_1.dUvX_0.y) + crossX_0 * vec3<f32>(gradients_1.dUvY_0.y);
    var _S4 : vec3<f32> = vec3<f32>(rsqrt_0(max(max(dot(tangent_0, tangent_0), dot(bitangent_0, bitangent_0)), 9.99999993922529029e-09f)));
    (*tangentAxis_0) = tangent_0 * _S4;
    (*bitangentAxis_0) = bitangent_0 * _S4;
    return;
}

fn CotangentFrame_1( normal_2 : vec3<f32>,  position_3 : vec3<f32>,  uv_1 : vec2<f32>,  tangentAxis_1 : ptr<function, vec3<f32>>,  bitangentAxis_1 : ptr<function, vec3<f32>>)
{
    CotangentFrame_0(normal_2, SurfaceGradients_0(position_3, uv_1), &((*tangentAxis_1)), &((*bitangentAxis_1)));
    return;
}

fn DecodeSrgb_0( c_0 : vec3<f32>) -> vec3<f32>
{
    return mix(pow(max((c_0 + vec3<f32>(0.05499999970197678f)) / vec3<f32>(1.0549999475479126f), vec3<f32>(0.0f, 0.0f, 0.0f)), vec3<f32>(2.40000009536743164f, 2.40000009536743164f, 2.40000009536743164f)), c_0 / vec3<f32>(12.92000007629394531f), step(c_0, vec3<f32>(0.04044999927282333f, 0.04044999927282333f, 0.04044999927282333f)));
}

fn SampledLinear_0( sampled_0 : vec3<f32>) -> vec3<f32>
{
    var _S5 : vec3<f32>;
    if(cSamplerDecodes_0 != i32(0))
    {
        _S5 = sampled_0;
    }
    else
    {
        _S5 = DecodeSrgb_0(sampled_0);
    }
    return _S5;
}

fn FixtureEmits_0( diffuseUv_2 : vec2<f32>,  lo_0 : u32,  hi_0 : u32) -> bool
{
    var _S6 : f32 = f32((lo_0 & (u32(255))));
    var lower_0 : vec3<f32> = vec3<f32>(_S6, f32((((lo_0 >> (u32(8)))) & (u32(255)))), f32((lo_0 >> (u32(16)))));
    var _S7 : f32 = f32((hi_0 & (u32(255))));
    var upper_0 : vec3<f32> = vec3<f32>(_S7, f32((((hi_0 >> (u32(8)))) & (u32(255)))), f32((hi_0 >> (u32(16)))));
    var vertical_0 : bool = _S6 > _S7;
    if(vertical_0)
    {
        var commonEnd_0 : f32 = lower_0.x;
        lower_0[i32(0)] = upper_0.x;
        upper_0[i32(0)] = commonEnd_0;
    }
    var _S8 : vec3<f32>;
    if(vertical_0)
    {
        _S8 = diffuseUv_2.yxx;
    }
    else
    {
        _S8 = diffuseUv_2.xyy;
    }
    var uv_2 : vec3<f32> = fract(_S8) * vec3<f32>(255.0f);
    var _S9 : f32 = uv_2.x;
    var _S10 : bool;
    if(_S9 >= (lower_0.x))
    {
        _S10 = _S9 <= (upper_0.x);
    }
    else
    {
        _S10 = false;
    }
    if(_S10)
    {
        var _S11 : f32 = uv_2.y;
        if(_S11 >= (lower_0.y))
        {
            _S10 = _S11 <= (upper_0.y);
        }
        else
        {
            _S10 = false;
        }
        if(_S10)
        {
            _S10 = true;
        }
        else
        {
            var _S12 : f32 = uv_2.z;
            if(_S12 >= (lower_0.z))
            {
                _S10 = _S12 <= (upper_0.z);
            }
            else
            {
                _S10 = false;
            }
        }
    }
    else
    {
        _S10 = false;
    }
    return _S10;
}

struct CardTargets_0
{
    @location(0) albedo_0 : vec4<f32>,
    @location(1) normal_3 : vec4<f32>,
    @location(2) material_1 : vec4<f32>,
    @location(3) depth_0 : vec4<f32>,
};

struct pixelInput_0
{
    @location(0) diffuseUv_3 : vec2<f32>,
    @location(1) color_1 : vec4<f32>,
    @location(2) modelNormal_1 : vec3<f32>,
    @location(3) modelPosition_1 : vec3<f32>,
};

@fragment
fn fragmentMain( _S13 : pixelInput_0, @builtin(position) position_4 : vec4<f32>) -> CardTargets_0
{
    var diffuse_0 : vec4<f32> = (textureSample((uDiffuse_0), (uDiffuseSampler_0), (_S13.diffuseUv_3)));
    var normal_4 : vec3<f32> = normalize(_S13.modelNormal_1);
    var _S14 : vec2<f32> = push_0.material_0.xy;
    var normal_5 : vec3<f32>;
    var finish_0 : vec2<f32>;
    if((push_0.normal0_0.w) > 0.5f)
    {
        var detail_0 : vec4<f32> = (textureSample((uDetail_0), (uDetailSampler_0), (_S13.diffuseUv_3)));
        var xy_0 : vec2<f32> = detail_0.xy * vec2<f32>(2.0f) - vec2<f32>(1.0f);
        var t_0 : vec3<f32>;
        var b_0 : vec3<f32>;
        CotangentFrame_1(normal_4, _S13.modelPosition_1, _S13.diffuseUv_3, &(t_0), &(b_0));
        var mapped_0 : vec3<f32> = t_0 * vec3<f32>(xy_0.x) + b_0 * vec3<f32>(xy_0.y) + normal_4 * vec3<f32>(sqrt(saturate(1.0f - dot(xy_0, xy_0))));
        if((dot(mapped_0, mapped_0)) > 9.99999993922529029e-09f)
        {
            normal_5 = normalize(mapped_0);
        }
        else
        {
            normal_5 = normal_4;
        }
        finish_0 = vec2<f32>(clamp(detail_0.z, 0.01999999955296516f, 1.0f), detail_0.w);
    }
    else
    {
        normal_5 = normal_4;
        finish_0 = _S14;
    }
    if((diffuse_0.w) < 0.5f)
    {
        discard;
    }
    var output_1 : CardTargets_0;
    output_1.albedo_0 = vec4<f32>(SampledLinear_0(diffuse_0.xyz) * DecodeSrgb_0(_S13.color_1.xyz) * vec3<f32>((1.0f - push_0.material_0.w)), 1.0f);
    var _S15 : vec3<f32> = vec3<f32>(0.5f);
    output_1.normal_3 = vec4<f32>(normal_5 * _S15 + _S15, 1.0f);
    var emission_0 : f32 = push_0.material_0.z;
    var _S16 : bool;
    if(emission_0 > 0.0f)
    {
        _S16 = (push_0.normal0_0.y) > 0.0f;
    }
    else
    {
        _S16 = false;
    }
    if(_S16)
    {
        _S16 = !FixtureEmits_0(_S13.diffuseUv_3, u32(push_0.normal0_0.x), u32(push_0.normal0_0.y));
    }
    else
    {
        _S16 = false;
    }
    var emission_1 : f32;
    if(_S16)
    {
        emission_1 = 0.0f;
    }
    else
    {
        emission_1 = emission_0;
    }
    output_1.material_1 = vec4<f32>(finish_0, emission_1, 1.0f);
    output_1.depth_0 = vec4<f32>(position_4.z, 0.0f, 0.0f, 1.0f);
    return output_1;
}

