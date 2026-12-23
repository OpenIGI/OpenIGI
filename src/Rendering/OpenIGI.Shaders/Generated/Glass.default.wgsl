struct _MatrixStorage_float4x4_ColMajorstd140_0
{
    @align(16) data_0 : array<vec4<f32>, i32(4)>,
};

struct GlassPush_std140_0
{
    @align(16) modelViewProjection_0 : _MatrixStorage_float4x4_ColMajorstd140_0,
    @align(16) normal0_0 : vec4<f32>,
    @align(16) normal1_0 : vec4<f32>,
    @align(16) normal2_0 : vec4<f32>,
    @align(16) glass_0 : vec4<f32>,
};

@binding(0) @group(3) var<uniform> push_0 : GlassPush_std140_0;
@binding(0) @group(0) var uDiffuse_0 : texture_2d<f32>;

@binding(1) @group(0) var uDiffuseSampler_0 : sampler;

@binding(2) @group(0) var uLightmap_0 : texture_2d<f32>;

@binding(3) @group(0) var uLightmapSampler_0 : sampler;

@id(66) override cSamplerDecodes_0 : i32 = i32(0);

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

struct GlassVaryings_0
{
    @builtin(position) position_0 : vec4<f32>,
    @location(0) diffuseUv_0 : vec2<f32>,
    @location(1) lightmapUv_0 : vec2<f32>,
    @location(2) color_0 : vec4<f32>,
    @location(3) worldNormal_0 : vec3<f32>,
    @location(4) viewDepth_0 : f32,
    @location(5) fromEye_0 : vec3<f32>,
};

struct GlassVertexInput_0
{
     position_1 : vec3<f32>,
     normal_0 : vec3<f32>,
     diffuseUv_1 : vec2<f32>,
     lightmapUv_1 : vec2<f32>,
     colorBgra_0 : vec4<f32>,
     previousPosition_0 : vec3<f32>,
     previousNormal_0 : vec3<f32>,
};

fn GlassTransform_0( input_0 : GlassVertexInput_0) -> GlassVaryings_0
{
    var output_0 : GlassVaryings_0;
    output_0.diffuseUv_0 = input_0.diffuseUv_1;
    output_0.lightmapUv_0 = input_0.lightmapUv_1;
    output_0.color_0 = input_0.colorBgra_0.zyxw;
    var _S2 : vec4<f32> = (((vec4<f32>(input_0.position_1, 1.0f)) * (mat4x4<f32>(push_0.modelViewProjection_0.data_0[i32(0)][i32(0)], push_0.modelViewProjection_0.data_0[i32(1)][i32(0)], push_0.modelViewProjection_0.data_0[i32(2)][i32(0)], push_0.modelViewProjection_0.data_0[i32(3)][i32(0)], push_0.modelViewProjection_0.data_0[i32(0)][i32(1)], push_0.modelViewProjection_0.data_0[i32(1)][i32(1)], push_0.modelViewProjection_0.data_0[i32(2)][i32(1)], push_0.modelViewProjection_0.data_0[i32(3)][i32(1)], push_0.modelViewProjection_0.data_0[i32(0)][i32(2)], push_0.modelViewProjection_0.data_0[i32(1)][i32(2)], push_0.modelViewProjection_0.data_0[i32(2)][i32(2)], push_0.modelViewProjection_0.data_0[i32(3)][i32(2)], push_0.modelViewProjection_0.data_0[i32(0)][i32(3)], push_0.modelViewProjection_0.data_0[i32(1)][i32(3)], push_0.modelViewProjection_0.data_0[i32(2)][i32(3)], push_0.modelViewProjection_0.data_0[i32(3)][i32(3)]))));
    var clip_0 : vec4<f32> = _S2;
    clip_0[i32(1)] = OpenIgiClipY_0(_S2.y);
    clip_0[i32(2)] = (clip_0.w - clip_0.z) * 0.5f;
    output_0.position_0 = clip_0;
    output_0.viewDepth_0 = clip_0.w;
    output_0.worldNormal_0 = push_0.normal0_0.xyz * vec3<f32>(input_0.normal_0.x) + push_0.normal1_0.xyz * vec3<f32>(input_0.normal_0.y) + push_0.normal2_0.xyz * vec3<f32>(input_0.normal_0.z);
    output_0.fromEye_0 = push_0.normal0_0.xyz * vec3<f32>(input_0.position_1.x) + push_0.normal1_0.xyz * vec3<f32>(input_0.position_1.y) + push_0.normal2_0.xyz * vec3<f32>(input_0.position_1.z) + vec3<f32>(push_0.normal0_0.w, push_0.normal1_0.w, push_0.normal2_0.w);
    return output_0;
}

struct vertexInput_0
{
    @location(0) position_2 : vec3<f32>,
    @location(1) normal_1 : vec3<f32>,
    @location(2) diffuseUv_2 : vec2<f32>,
    @location(3) lightmapUv_2 : vec2<f32>,
    @location(4) colorBgra_1 : vec4<f32>,
    @location(5) previousPosition_1 : vec3<f32>,
    @location(6) previousNormal_1 : vec3<f32>,
};

@vertex
fn vertexMain( _S3 : vertexInput_0) -> GlassVaryings_0
{
    var _S4 : GlassVertexInput_0 = GlassVertexInput_0( _S3.position_2, _S3.normal_1, _S3.diffuseUv_2, _S3.lightmapUv_2, _S3.colorBgra_1, _S3.previousPosition_1, _S3.previousNormal_1 );
    return GlassTransform_0(_S4);
}

fn GlassSurface_0( input_1 : GlassVaryings_0) -> vec3<f32>
{
    return normalize(input_1.worldNormal_0);
}

fn PaneCosine_0( cosine_0 : f32) -> f32
{
    return sqrt(1.0f - (1.0f - cosine_0 * cosine_0) / 2.31040000915527344f);
}

fn PaneReflectance_0( cosine_1 : f32) -> vec3<f32>
{
    var c_0 : f32 = saturate(cosine_1);
    var t_0 : f32 = PaneCosine_0(c_0);
    var _S5 : f32 = 1.51999998092651367f * t_0;
    var rs_0 : f32 = (c_0 - _S5) / (c_0 + _S5);
    var _S6 : f32 = 1.51999998092651367f * c_0;
    var rp_0 : f32 = (_S6 - t_0) / (_S6 + t_0);
    var _S7 : f32 = rs_0 * rs_0;
    var _S8 : f32 = rp_0 * rp_0;
    var sheet_0 : f32 = _S7 / (1.0f + _S7) + _S8 / (1.0f + _S8);
    return vec3<f32>(sheet_0) + vec3<f32>((1.0f - sheet_0)) * (vec3<f32>(0.05200000107288361f, 0.07699999958276749f, 0.0949999988079071f) * vec3<f32>((1.0f + 0.85000002384185791f * (1.0f - c_0))));
}

fn EncodeSrgb_0( c_1 : vec3<f32>) -> vec3<f32>
{
    return mix(vec3<f32>(1.0549999475479126f) * pow(max(c_1, vec3<f32>(0.0f, 0.0f, 0.0f)), vec3<f32>(0.4166666567325592f, 0.4166666567325592f, 0.4166666567325592f)) - vec3<f32>(0.05499999970197678f), c_1 * vec3<f32>(12.92000007629394531f), step(c_1, vec3<f32>(0.00313080009073019f, 0.00313080009073019f, 0.00313080009073019f)));
}

fn SampledDisplay_0( sampled_0 : vec3<f32>) -> vec3<f32>
{
    var _S9 : vec3<f32>;
    if(cSamplerDecodes_0 != i32(0))
    {
        _S9 = EncodeSrgb_0(sampled_0);
    }
    else
    {
        _S9 = sampled_0;
    }
    return _S9;
}

fn DecodeSrgb_0( c_2 : vec3<f32>) -> vec3<f32>
{
    return mix(pow(max((c_2 + vec3<f32>(0.05499999970197678f)) / vec3<f32>(1.0549999475479126f), vec3<f32>(0.0f, 0.0f, 0.0f)), vec3<f32>(2.40000009536743164f, 2.40000009536743164f, 2.40000009536743164f)), c_2 / vec3<f32>(12.92000007629394531f), step(c_2, vec3<f32>(0.04044999927282333f, 0.04044999927282333f, 0.04044999927282333f)));
}

struct pixelOutput_0
{
    @location(0) output_1 : vec4<f32>,
};

struct pixelInput_0
{
    @location(0) diffuseUv_3 : vec2<f32>,
    @location(1) lightmapUv_3 : vec2<f32>,
    @location(2) color_1 : vec4<f32>,
    @location(3) worldNormal_1 : vec3<f32>,
    @location(4) viewDepth_1 : f32,
    @location(5) fromEye_1 : vec3<f32>,
};

@fragment
fn fragmentMain( _S10 : pixelInput_0, @builtin(position) position_3 : vec4<f32>) -> pixelOutput_0
{
    var _S11 : GlassVaryings_0 = GlassVaryings_0( position_3, _S10.diffuseUv_3, _S10.lightmapUv_3, _S10.color_1, _S10.worldNormal_1, _S10.viewDepth_1, _S10.fromEye_1 );
    var diffuse_0 : vec4<f32> = (textureSample((uDiffuse_0), (uDiffuseSampler_0), (_S10.diffuseUv_3)));
    var alpha_0 : f32 = diffuse_0.w * _S10.color_1.w;
    var normalW_0 : vec3<f32> = GlassSurface_0(_S11);
    if(alpha_0 >= 0.98039215803146362f)
    {
        discard;
    }
    if(alpha_0 < 0.01999999955296516f)
    {
        discard;
    }
    var cosine_2 : f32 = saturate(abs(dot(normalW_0, normalize(_S10.fromEye_1))));
    var through_0 : f32 = (1.0f - dot(PaneReflectance_0(cosine_2), vec3<f32>(0.2125999927520752f, 0.71520000696182251f, 0.07220000028610229f))) * exp(-0.01999999955296516f / PaneCosine_0(cosine_2));
    if((push_0.glass_0.x) > 0.5f)
    {
        var light_0 : vec3<f32>;
        if((push_0.glass_0.z) > 0.5f)
        {
            light_0 = SampledDisplay_0((textureSample((uLightmap_0), (uLightmapSampler_0), (_S10.lightmapUv_3))).xyz);
        }
        else
        {
            light_0 = vec3<f32>(push_0.glass_0.w, push_0.glass_0.w, push_0.glass_0.w);
        }
        var _S12 : pixelOutput_0 = pixelOutput_0( vec4<f32>(DecodeSrgb_0(max(SampledDisplay_0(diffuse_0.xyz) * light_0 * _S10.color_1.xyz, vec3<f32>(0.0f, 0.0f, 0.0f))) * vec3<f32>(push_0.glass_0.y) * vec3<f32>(alpha_0), 1.0f - through_0 * (1.0f - alpha_0)) );
        return _S12;
    }
    var _S13 : pixelOutput_0 = pixelOutput_0( vec4<f32>(0.0f, 0.0f, 0.0f, 1.0f - through_0) );
    return _S13;
}

