struct _MatrixStorage_float4x4_ColMajorstd140_0
{
    @align(16) data_0 : array<vec4<f32>, i32(4)>,
};

struct GBufferPush_std140_0
{
    @align(16) modelViewProjection_0 : _MatrixStorage_float4x4_ColMajorstd140_0,
    @align(16) normal0_0 : vec4<f32>,
    @align(16) normal1_0 : vec4<f32>,
    @align(16) normal2_0 : vec4<f32>,
    @align(16) material_0 : vec4<f32>,
};

@binding(0) @group(3) var<uniform> push_0 : GBufferPush_std140_0;
@binding(0) @group(0) var uDiffuse_0 : texture_2d<f32>;

@binding(1) @group(0) var uDiffuseSampler_0 : sampler;

@binding(4) @group(0) var uDetail_0 : texture_2d<f32>;

@binding(5) @group(0) var uDetailSampler_0 : sampler;

@binding(2) @group(0) var uLightmap_0 : texture_2d<f32>;

@binding(3) @group(0) var uLightmapSampler_0 : sampler;

struct SurfaceSettings_std140_0
{
    @align(16) surface_0 : vec4<f32>,
};

@binding(0) @group(1) var<uniform> frame_0 : SurfaceSettings_std140_0;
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

@id(66) override cSamplerDecodes_0 : i32 = i32(0);

@id(64) override cClipYDown_0 : i32 = i32(1);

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

fn OpenIgiClipY_0( y_0 : f32) -> f32
{
    var _S4 : f32;
    if(cClipYDown_0 != i32(0))
    {
        _S4 = - y_0;
    }
    else
    {
        _S4 = y_0;
    }
    return _S4;
}

fn TerrainDirection_0( encoded_0 : vec2<f32>) -> vec3<f32>
{
    var p_0 : vec2<f32> = (encoded_0 * vec2<f32>(255.0f) - vec2<f32>(127.0f)) / vec2<f32>(126.0f);
    var r2_0 : f32 = dot(p_0, p_0);
    return vec3<f32>(vec2<f32>(2.0f) * p_0, max(0.0f, 1.0f - r2_0)) / vec3<f32>((1.0f + r2_0));
}

struct Varyings_0
{
    @builtin(position) position_0 : vec4<f32>,
    @location(0) diffuseUv_0 : vec2<f32>,
    @location(1) lightmapUv_0 : vec2<f32>,
    @location(2) color_0 : vec4<f32>,
    @location(3) worldNormal_0 : vec3<f32>,
    @location(4) fade_0 : f32,
    @location(5) surfacePosition_0 : vec3<f32>,
};

struct vertexInput_0
{
    @location(0) position_1 : vec3<f32>,
    @location(1) normal_0 : vec3<f32>,
    @location(2) diffuseUv_1 : vec2<f32>,
    @location(3) lightmapUv_1 : vec2<f32>,
    @location(4) colorBgra_1 : vec4<f32>,
    @location(5) surfaceNormal_0 : vec4<f32>,
    @location(6) previousPosition_0 : vec3<f32>,
    @location(7) previousNormal_0 : vec3<f32>,
};

@vertex
fn vertexMain( _S5 : vertexInput_0) -> Varyings_0
{
    var output_0 : Varyings_0;
    var terrain_0 : f32 = push_0.normal0_0.w;
    var ramped_0 : bool;
    if(terrain_0 > 0.5f)
    {
        ramped_0 = terrain_0 < 2.5f;
    }
    else
    {
        ramped_0 = false;
    }
    var _S6 : vec3<f32> = vec3<f32>(push_0.normal1_0.w);
    var localPosition_0 : vec3<f32> = _S5.position_1 + _S6 * (_S5.previousPosition_0 - _S5.position_1);
    output_0.fade_0 = 1.0f;
    var morph_1 : f32;
    var localPosition_1 : vec3<f32>;
    if(ramped_0)
    {
        var ramp_0 : vec3<f32> = push_0.normal0_0.xyz;
        var target_0 : vec3<f32> = localPosition_0 + push_0.normal1_0.xyz + _S5.normal_0;
        var morph_2 : f32 = clamp((max(abs(target_0.x), max(abs(target_0.y), abs(target_0.z))) * ramp_0.x - ramp_0.y) * ramp_0.z, 0.0f, 1.0f);
        var localPosition_2 : vec3<f32> = localPosition_0 + _S5.normal_0 * vec3<f32>(morph_2);
        var material_1 : f32 = TerrainPassWeight_0(_S5.colorBgra_1, morph_2);
        if(terrain_0 > 2.5f)
        {
            morph_1 = 1.0f;
        }
        else
        {
            if(terrain_0 > 1.5f)
            {
                morph_1 = 1.0f - morph_2;
            }
            else
            {
                morph_1 = morph_2;
            }
            morph_1 = material_1 * morph_1;
        }
        output_0.fade_0 = morph_1;
        morph_1 = morph_2;
        localPosition_1 = localPosition_2;
    }
    else
    {
        morph_1 = 0.0f;
        localPosition_1 = localPosition_0;
    }
    var _S7 : vec4<f32> = (((vec4<f32>(localPosition_1, 1.0f)) * (mat4x4<f32>(push_0.modelViewProjection_0.data_0[i32(0)][i32(0)], push_0.modelViewProjection_0.data_0[i32(1)][i32(0)], push_0.modelViewProjection_0.data_0[i32(2)][i32(0)], push_0.modelViewProjection_0.data_0[i32(3)][i32(0)], push_0.modelViewProjection_0.data_0[i32(0)][i32(1)], push_0.modelViewProjection_0.data_0[i32(1)][i32(1)], push_0.modelViewProjection_0.data_0[i32(2)][i32(1)], push_0.modelViewProjection_0.data_0[i32(3)][i32(1)], push_0.modelViewProjection_0.data_0[i32(0)][i32(2)], push_0.modelViewProjection_0.data_0[i32(1)][i32(2)], push_0.modelViewProjection_0.data_0[i32(2)][i32(2)], push_0.modelViewProjection_0.data_0[i32(3)][i32(2)], push_0.modelViewProjection_0.data_0[i32(0)][i32(3)], push_0.modelViewProjection_0.data_0[i32(1)][i32(3)], push_0.modelViewProjection_0.data_0[i32(2)][i32(3)], push_0.modelViewProjection_0.data_0[i32(3)][i32(3)]))));
    var clip_0 : vec4<f32> = _S7;
    clip_0[i32(1)] = OpenIgiClipY_0(_S7.y);
    clip_0[i32(2)] = (clip_0.w - clip_0.z) * 0.5f;
    output_0.position_0 = clip_0;
    var rotate0_0 : vec3<f32> = push_0.normal0_0.xyz;
    var rotate1_0 : vec3<f32> = push_0.normal1_0.xyz;
    var rotate2_0 : vec3<f32> = push_0.normal2_0.xyz;
    var posedNormal_0 : vec3<f32> = _S5.normal_0 + _S6 * (_S5.previousNormal_0 - _S5.normal_0);
    var _S8 : f32 = _S5.surfaceNormal_0.w;
    var localNormal_0 : vec3<f32>;
    if(_S8 > 0.5f)
    {
        localNormal_0 = _S5.surfaceNormal_0.xyz * vec3<f32>(2.0f) - vec3<f32>(1.0f);
    }
    else
    {
        localNormal_0 = posedNormal_0;
    }
    var _S9 : bool;
    if(ramped_0)
    {
        _S9 = _S8 > 0.00100000004749745f;
    }
    else
    {
        _S9 = false;
    }
    if(_S9)
    {
        _S9 = _S8 < 0.99900001287460327f;
    }
    else
    {
        _S9 = false;
    }
    if(_S9)
    {
        localNormal_0 = mix(TerrainDirection_0(_S5.surfaceNormal_0.xy), TerrainDirection_0(_S5.surfaceNormal_0.zw), vec3<f32>(morph_1));
    }
    if(ramped_0)
    {
    }
    else
    {
        localNormal_0 = rotate0_0 * vec3<f32>(localNormal_0.x) + rotate1_0 * vec3<f32>(localNormal_0.y) + rotate2_0 * vec3<f32>(localNormal_0.z);
    }
    output_0.worldNormal_0 = localNormal_0;
    if(ramped_0)
    {
        localPosition_1 = localPosition_1 + push_0.normal1_0.xyz;
    }
    else
    {
        localPosition_1 = rotate0_0 * vec3<f32>(localPosition_1.x) + rotate1_0 * vec3<f32>(localPosition_1.y) + rotate2_0 * vec3<f32>(localPosition_1.z);
    }
    output_0.surfacePosition_0 = localPosition_1;
    var _S10 : vec2<f32>;
    if(ramped_0)
    {
        _S10 = _S5.diffuseUv_1 + _S5.lightmapUv_1 * vec2<f32>(morph_1);
    }
    else
    {
        _S10 = _S5.diffuseUv_1;
    }
    output_0.diffuseUv_0 = _S10;
    output_0.lightmapUv_0 = _S5.lightmapUv_1;
    var _S11 : vec4<f32>;
    if(ramped_0)
    {
        _S11 = vec4<f32>(1.0f, 1.0f, 1.0f, 1.0f);
    }
    else
    {
        _S11 = _S5.colorBgra_1.zyxw;
    }
    output_0.color_0 = _S11;
    return output_0;
}

fn GroundPatch_0( metres_0 : vec2<f32>,  rotation_0 : vec2<f32>,  period_0 : u32) -> f32
{
    var q_0 : vec2<f32> = vec2<f32>(dot(metres_0, rotation_0), dot(metres_0, vec2<f32>(- rotation_0.y, rotation_0.x))) * vec2<f32>((f32(period_0) / 256.0f));
    var f_0 : vec2<f32> = fract(q_0);
    var f_1 : vec2<f32> = f_0 * f_0 * (vec2<f32>(3.0f) - vec2<f32>(2.0f) * f_0);
    var _S12 : vec2<u32> = vec2<u32>((period_0 - u32(1)));
    var cell_0 : vec2<u32> = (vec2<u32>(vec2<i32>(floor(q_0))) & (_S12));
    var nextCell_0 : vec2<u32> = ((cell_0 + vec2<u32>(u32(1))) & (_S12));
    var _S13 : u32 = cell_0.x;
    var _S14 : u32 = nextCell_0.x;
    var _S15 : u32 = cell_0.y;
    var _S16 : u32 = nextCell_0.y;
    var h_0 : vec4<u32> = vec4<u32>(_S13, _S14, _S13, _S14) + vec4<u32>(u32(256)) * vec4<u32>(_S15, _S15, _S16, _S16);
    var _S17 : vec4<u32> = vec4<u32>(u32(8));
    var h_1 : vec4<u32> = ((h_0 ^ (((h_0 >> (_S17)))))) * vec4<u32>(u32(2146121005));
    var values_0 : vec4<f32> = vec4<f32>(((((h_1 ^ (((h_1 >> (vec4<u32>(u32(15)))))))) * vec4<u32>(u32(2221713035))) >> (_S17))) * vec4<f32>(1.1920928955078125e-07f) - vec4<f32>(1.0f);
    var row_0 : vec2<f32> = mix(values_0.xz, values_0.yw, vec2<f32>(f_1.x));
    return mix(row_0.x, row_0.y, f_1.y);
}

fn GroundOffset_0( vertex_0 : vec2<i32>,  period_1 : u32) -> vec2<f32>
{
    var wrapped_0 : vec2<u32> = (vec2<u32>(vertex_0) & (vec2<u32>((period_1 - u32(1)))));
    var h_2 : u32 = wrapped_0.x + u32(256) * wrapped_0.y + u32(65536) * period_1;
    var h_3 : u32 = ((h_2 ^ (((h_2 >> (u32(16))))))) * u32(2146121005);
    var h_4 : u32 = ((h_3 ^ (((h_3 >> (u32(15))))))) * u32(2221713035);
    var h_5 : u32 = (h_4 ^ (((h_4 >> (u32(16))))));
    return vec2<f32>(f32((h_5 & (u32(65535)))), f32((h_5 >> (u32(16))))) / vec2<f32>(6.5536e+04f);
}

struct GroundSurface_0
{
     colour_0 : vec3<f32>,
     detail_0 : vec4<f32>,
};

fn SampleGround_0( metres_1 : vec2<f32>,  uv_0 : vec2<f32>,  dx_0 : vec2<f32>,  dy_0 : vec2<f32>,  period_2 : u32) -> GroundSurface_0
{
    var grid_0 : vec2<f32> = metres_1 * vec2<f32>((f32(period_2) / 256.0f));
    var f_2 : vec2<f32> = fract(grid_0);
    var _S18 : vec2<i32> = vec2<i32>(floor(grid_0));
    var upper_0 : bool = (f_2.x + f_2.y) > 1.0f;
    var p_1 : vec2<f32>;
    if(upper_0)
    {
        p_1 = vec2<f32>(1.0f) - f_2;
    }
    else
    {
        p_1 = f_2;
    }
    var corner_0 : vec2<i32>;
    if(upper_0)
    {
        corner_0 = _S18 + vec2<i32>(i32(1), i32(1));
    }
    else
    {
        corner_0 = _S18;
    }
    var a_0 : vec2<f32> = uv_0 + GroundOffset_0(corner_0, period_2);
    var b_0 : vec2<f32> = uv_0 + GroundOffset_0(_S18 + vec2<i32>(i32(1), i32(0)), period_2);
    var c_0 : vec2<f32> = uv_0 + GroundOffset_0(_S18 + vec2<i32>(i32(0), i32(1)), period_2);
    if(upper_0)
    {
        p_1 = p_1.yx;
    }
    var x_2 : vec4<f32> = (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (a_0), (dx_0), (dy_0)));
    var y_1 : vec4<f32> = (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (b_0), (dx_0), (dy_0)));
    var z_0 : vec4<f32> = (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (c_0), (dx_0), (dy_0)));
    var _S19 : f32 = p_1.x;
    var _S20 : f32 = p_1.y;
    var weights_0 : vec3<f32> = saturate(vec3<f32>(1.0f - _S19 - _S20, _S19, _S20));
    var weights_1 : vec3<f32> = weights_0 * (weights_0 * (vec3<f32>(0.25f) + vec3<f32>(x_2.w, y_1.w, z_0.w)));
    var weights_2 : vec3<f32> = weights_1 / vec3<f32>((weights_1.x + weights_1.y + weights_1.z));
    var value_0 : GroundSurface_0;
    var _S21 : f32 = weights_2.x;
    var _S22 : f32 = weights_2.y;
    var _S23 : f32 = weights_2.z;
    value_0.colour_0 = x_2.xyz * vec3<f32>(_S21) + y_1.xyz * vec3<f32>(_S22) + z_0.xyz * vec3<f32>(_S23);
    value_0.detail_0 = (textureSampleGrad((uDetail_0), (uDetailSampler_0), (a_0), (dx_0), (dy_0))) * vec4<f32>(_S21) + (textureSampleGrad((uDetail_0), (uDetailSampler_0), (b_0), (dx_0), (dy_0))) * vec4<f32>(_S22) + (textureSampleGrad((uDetail_0), (uDetailSampler_0), (c_0), (dx_0), (dy_0))) * vec4<f32>(_S23);
    return value_0;
}

fn Landscape_0( input_0 : Varyings_0,  repeats_0 : f32,  blendHd_0 : bool) -> GroundSurface_0
{
    var metres_2 : vec2<f32> = input_0.surfacePosition_0.xy + push_0.normal2_0.xy;
    var uv_1 : vec2<f32> = metres_2 * vec2<f32>((repeats_0 / 256.0f));
    var period_3 : u32;
    if(repeats_0 >= 64.0f)
    {
        period_3 = u32(128);
    }
    else
    {
        period_3 = u32(32);
    }
    var dx_1 : vec2<f32> = dpdx(uv_1);
    var dy_1 : vec2<f32> = dpdy(uv_1);
    var distance_0 : f32 = length(input_0.surfacePosition_0);
    var farWeight_0 : f32 = smoothstep(5.0f, 27.0f, distance_0);
    var surface_1 : GroundSurface_0;
    if(farWeight_0 >= 1.0f)
    {
        var _S24 : vec2<f32> = vec2<f32>(0.25f);
        surface_1 = SampleGround_0(metres_2, uv_1 * _S24, dx_1 * _S24, dy_1 * _S24, period_3 / u32(4));
    }
    else
    {
        surface_1 = SampleGround_0(metres_2, uv_1, dx_1, dy_1, period_3);
        if(farWeight_0 > 0.0f)
        {
            var _S25 : vec2<f32> = vec2<f32>(0.25f);
            var coarse_0 : GroundSurface_0 = SampleGround_0(metres_2, uv_1 * _S25, dx_1 * _S25, dy_1 * _S25, period_3 / u32(4));
            surface_1.colour_0 = mix(surface_1.colour_0, coarse_0.colour_0, vec3<f32>(farWeight_0));
            surface_1.detail_0 = mix(surface_1.detail_0, coarse_0.detail_0, vec4<f32>(farWeight_0));
        }
    }
    if(blendHd_0)
    {
        var hd_0 : vec3<f32> = (textureSampleGrad((uLightmap_0), (uLightmapSampler_0), (input_0.diffuseUv_0), (dpdx(input_0.diffuseUv_0)), (dpdy(input_0.diffuseUv_0)))).xyz;
        var mean_0 : vec3<f32> = (textureSampleLevel((uDiffuse_0), (uDiffuseSampler_0), (vec2<f32>(0.5f)), (10.0f))).xyz;
        var _S26 : vec3<f32> = vec3<f32>(0.00800000037997961f);
        var _S27 : vec3<f32> = vec3<f32>(1.0f);
        var _S28 : vec3<f32> = vec3<f32>(0.01999999955296516f);
        surface_1.colour_0 = mix(surface_1.colour_0 * mix(_S27, clamp((mix((textureSampleLevel((uLightmap_0), (uLightmapSampler_0), (input_0.diffuseUv_0), (2.5f))).xyz, hd_0, vec3<f32>(0.40000000596046448f)) + _S26) / (mean_0 + _S26), vec3<f32>(0.11999999731779099f), vec3<f32>(4.5f)), vec3<f32>(0.89999997615814209f)), hd_0 * mix(_S27, clamp((surface_1.colour_0 + _S28) / (mean_0 + _S28), vec3<f32>(0.31999999284744263f), vec3<f32>(2.40000009536743164f)), vec3<f32>(0.75999999046325684f)), vec3<f32>(smoothstep(3.0f, 16.0f, distance_0)));
    }
    return surface_1;
}

@id(0) override cAlphaReference_0 : f32 = 0.50196081399917603f;

fn DecodeSrgb_0( c_1 : vec3<f32>) -> vec3<f32>
{
    return mix(pow(max((c_1 + vec3<f32>(0.05499999970197678f)) / vec3<f32>(1.0549999475479126f), vec3<f32>(0.0f, 0.0f, 0.0f)), vec3<f32>(2.40000009536743164f, 2.40000009536743164f, 2.40000009536743164f)), c_1 / vec3<f32>(12.92000007629394531f), step(c_1, vec3<f32>(0.04044999927282333f, 0.04044999927282333f, 0.04044999927282333f)));
}

fn SampledLinear_0( sampled_0 : vec3<f32>) -> vec3<f32>
{
    var _S29 : vec3<f32>;
    if(cSamplerDecodes_0 != i32(0))
    {
        _S29 = sampled_0;
    }
    else
    {
        _S29 = DecodeSrgb_0(sampled_0);
    }
    return _S29;
}

fn CotangentFrame_0( normal_1 : vec3<f32>,  position_2 : vec3<f32>,  uv_2 : vec2<f32>,  tangentAxis_0 : ptr<function, vec3<f32>>,  bitangentAxis_0 : ptr<function, vec3<f32>>)
{
    var dUvX_0 : vec2<f32> = dpdx(uv_2);
    var dUvY_0 : vec2<f32> = dpdy(uv_2);
    var crossY_0 : vec3<f32> = cross(dpdy(position_2), normal_1);
    var crossX_0 : vec3<f32> = cross(normal_1, dpdx(position_2));
    var tangent_0 : vec3<f32> = crossY_0 * vec3<f32>(dUvX_0.x) + crossX_0 * vec3<f32>(dUvY_0.x);
    var bitangent_0 : vec3<f32> = crossY_0 * vec3<f32>(dUvX_0.y) + crossX_0 * vec3<f32>(dUvY_0.y);
    var _S30 : vec3<f32> = vec3<f32>(rsqrt_0(max(max(dot(tangent_0, tangent_0), dot(bitangent_0, bitangent_0)), 9.99999993922529029e-09f)));
    (*tangentAxis_0) = tangent_0 * _S30;
    (*bitangentAxis_0) = bitangent_0 * _S30;
    return;
}

fn EncodeGBufferNormal_0( worldNormal_1 : vec3<f32>,  flags_0 : f32) -> vec4<f32>
{
    var _S31 : vec3<f32> = vec3<f32>(0.5f);
    return vec4<f32>(normalize(worldNormal_1) * _S31 + _S31, flags_0);
}

fn FixtureEmits_0( diffuseUv_2 : vec2<f32>,  lo_0 : u32,  hi_0 : u32) -> bool
{
    var _S32 : f32 = f32((lo_0 & (u32(255))));
    var lower_0 : vec3<f32> = vec3<f32>(_S32, f32((((lo_0 >> (u32(8)))) & (u32(255)))), f32((lo_0 >> (u32(16)))));
    var _S33 : f32 = f32((hi_0 & (u32(255))));
    var upper_1 : vec3<f32> = vec3<f32>(_S33, f32((((hi_0 >> (u32(8)))) & (u32(255)))), f32((hi_0 >> (u32(16)))));
    var vertical_0 : bool = _S32 > _S33;
    if(vertical_0)
    {
        var commonEnd_0 : f32 = lower_0.x;
        lower_0[i32(0)] = upper_1.x;
        upper_1[i32(0)] = commonEnd_0;
    }
    var _S34 : vec3<f32>;
    if(vertical_0)
    {
        _S34 = diffuseUv_2.yxx;
    }
    else
    {
        _S34 = diffuseUv_2.xyy;
    }
    var uv_3 : vec3<f32> = fract(_S34) * vec3<f32>(255.0f);
    var _S35 : f32 = uv_3.x;
    var _S36 : bool;
    if(_S35 >= (lower_0.x))
    {
        _S36 = _S35 <= (upper_1.x);
    }
    else
    {
        _S36 = false;
    }
    if(_S36)
    {
        var _S37 : f32 = uv_3.y;
        if(_S37 >= (lower_0.y))
        {
            _S36 = _S37 <= (upper_1.y);
        }
        else
        {
            _S36 = false;
        }
        if(_S36)
        {
            _S36 = true;
        }
        else
        {
            var _S38 : f32 = uv_3.z;
            if(_S38 >= (lower_0.z))
            {
                _S36 = _S38 <= (upper_1.z);
            }
            else
            {
                _S36 = false;
            }
        }
    }
    else
    {
        _S36 = false;
    }
    return _S36;
}

fn EncodeEmissiveStrength_0( strength_0 : f32) -> f32
{
    return (128.0f + clamp(strength_0, 0.0625f, 7.9375f) * 16.0f) / 255.0f;
}

fn EncodeGBufferMaterial_0( metallic_0 : f32,  specular_0 : f32,  roughness_0 : f32,  shadingModel_0 : i32) -> vec4<f32>
{
    return vec4<f32>(metallic_0, specular_0, max(roughness_0, 0.015625f), f32(shadingModel_0) / 255.0f);
}

struct GBufferTargets_0
{
    @location(0) baseColour_0 : vec4<f32>,
    @location(1) normal_2 : vec4<f32>,
    @location(2) material_2 : vec4<f32>,
    @location(3) baked_0 : vec4<f32>,
};

struct pixelInput_0
{
    @location(0) diffuseUv_3 : vec2<f32>,
    @location(1) lightmapUv_2 : vec2<f32>,
    @location(2) color_1 : vec4<f32>,
    @location(3) worldNormal_2 : vec3<f32>,
    @location(4) fade_1 : f32,
    @location(5) surfacePosition_1 : vec3<f32>,
};

@fragment
fn fragmentMain( _S39 : pixelInput_0, @builtin(position) position_3 : vec4<f32>) -> GBufferTargets_0
{
    var _S40 : Varyings_0 = Varyings_0( position_3, _S39.diffuseUv_3, _S39.lightmapUv_2, _S39.color_1, _S39.worldNormal_2, _S39.fade_1, _S39.surfacePosition_1 );
    var output_1 : GBufferTargets_0;
    var groundTile_0 : bool;
    if((push_0.normal0_0.w) > 0.5f)
    {
        groundTile_0 = (push_0.normal0_0.w) < 2.5f;
    }
    else
    {
        groundTile_0 = false;
    }
    if(groundTile_0)
    {
        groundTile_0 = (push_0.material_0.x) == -2.0f;
    }
    else
    {
        groundTile_0 = false;
    }
    var worldScan_0 : bool;
    if(groundTile_0)
    {
        worldScan_0 = (abs(push_0.normal2_0.z)) >= 4.0f;
    }
    else
    {
        worldScan_0 = false;
    }
    var hdLandscape_0 : bool;
    if(groundTile_0)
    {
        hdLandscape_0 = (push_0.normal2_0.z) > 0.5f;
    }
    else
    {
        hdLandscape_0 = false;
    }
    var varyGround_0 : bool;
    if(groundTile_0)
    {
        varyGround_0 = !worldScan_0;
    }
    else
    {
        varyGround_0 = false;
    }
    if(varyGround_0)
    {
        varyGround_0 = true;
    }
    else
    {
        if((push_0.normal0_0.w) == -2.0f)
        {
            varyGround_0 = (push_0.material_0.y) == -1.0f;
        }
        else
        {
            varyGround_0 = false;
        }
    }
    var uvDx_0 : vec2<f32> = dpdx(_S39.diffuseUv_3);
    var uvDy_0 : vec2<f32> = dpdy(_S39.diffuseUv_3);
    var _S41 : vec2<f32> = fract(_S39.diffuseUv_3 + vec2<f32>(0.3970000147819519f, 0.61299997568130493f));
    const pageShift_0 : vec2<f32> = vec2<f32>(0.375f, 0.625f);
    var modulation_0 : vec3<f32> = vec3<f32>(1.0f);
    var primary_0 : vec2<f32>;
    var shifted_0 : vec2<f32>;
    var grainUv_0 : vec2<f32>;
    var phase_0 : f32;
    var grainWeight_0 : f32;
    var modulation_1 : vec3<f32>;
    if(varyGround_0)
    {
        var _S42 : vec2<f32> = _S39.surfacePosition_1.xy;
        if(groundTile_0)
        {
            primary_0 = push_0.normal2_0.xy;
        }
        else
        {
            primary_0 = vec2<f32>(0.0f);
        }
        var metres_3 : vec2<f32> = _S42 + primary_0;
        var p_2 : vec2<f32> = metres_3 * vec2<f32>(0.02454369328916073f);
        var broad_0 : f32 = sin(dot(p_2, vec2<f32>(9.0f, 13.0f))) + 0.62999999523162842f * sin(dot(p_2, vec2<f32>(17.0f, -7.0f)));
        var fine_0 : f32 = sin(dot(p_2, vec2<f32>(46.0f, 31.0f))) + 0.60000002384185791f * sin(dot(p_2, vec2<f32>(-27.0f, 68.0f)));
        var _S43 : f32 = smoothstep(-1.14999997615814209f, 1.14999997615814209f, broad_0 + 0.68999999761581421f * fine_0);
        if(groundTile_0)
        {
            const _S44 : vec2<f32> = vec2<f32>(3.0f, -2.0f);
            var page_0 : vec2<f32> = _S39.diffuseUv_3 - vec2<f32>(0.00390625f);
            var _S45 : vec2<f32> = vec2<f32>(0.01400000043213367f) * sin(vec2<f32>(dot(p_2, _S44), dot(p_2, vec2<f32>(2.0f, 5.0f))));
            var primary_1 : vec2<f32> = page_0 + _S45;
            var _S46 : vec2<f32> = primary_1 + pageShift_0;
            var _S47 : vec2<f32> = page_0 * vec2<f32>(6.0f) + _S45;
            var field_0 : f32 = GroundPatch_0(metres_3, vec2<f32>(3.0f, 1.0f), u32(8));
            var soil_0 : f32 = GroundPatch_0(metres_3, _S44, u32(16));
            var grain_0 : f32 = GroundPatch_0(metres_3, vec2<f32>(5.0f, 3.0f), u32(32));
            var _S48 : f32 = smoothstep(-1.0f, 1.0f, field_0 + soil_0 + 0.54000002145767212f * fine_0 + 0.34999999403953552f * grain_0);
            var _S49 : vec3<f32> = vec3<f32>(field_0);
            var _S50 : vec3<f32> = vec3<f32>(soil_0);
            var modulation_2 : vec3<f32> = modulation_0 + (vec3<f32>(0.14000000059604645f, 0.10999999940395355f, 0.08500000089406967f) * _S49 + vec3<f32>(0.08500000089406967f, 0.11500000208616257f, 0.12999999523162842f) * _S50 + vec3<f32>((0.06499999761581421f * grain_0)));
            if(hdLandscape_0)
            {
                var modulation_3 : vec3<f32> = modulation_2 + (vec3<f32>(0.12999999523162842f, 0.07999999821186066f, 0.03999999910593033f) * _S49 + vec3<f32>(0.07000000029802322f, 0.15000000596046448f, 0.12999999523162842f) * _S50 + vec3<f32>((0.11999999731779099f * grain_0)));
                phase_0 = 0.80000001192092896f * (1.0f - smoothstep(0.12999999523162842f, 1.14999997615814209f, 512.0f * max(length(uvDx_0), length(uvDy_0))));
                modulation_1 = modulation_3;
            }
            else
            {
                phase_0 = 0.0f;
                modulation_1 = modulation_2;
            }
            var _S51 : f32 = phase_0;
            primary_0 = primary_1;
            shifted_0 = _S46;
            phase_0 = _S48;
            grainWeight_0 = _S51;
            grainUv_0 = _S47;
        }
        else
        {
            var modulation_4 : vec3<f32> = modulation_0 + vec3<f32>((0.03799999877810478f * broad_0 + 0.01200000010430813f * fine_0));
            primary_0 = _S39.diffuseUv_3;
            shifted_0 = _S41;
            phase_0 = _S43;
            grainWeight_0 = 0.0f;
            grainUv_0 = _S39.diffuseUv_3;
            modulation_1 = modulation_4;
        }
    }
    else
    {
        primary_0 = _S39.diffuseUv_3;
        shifted_0 = _S41;
        phase_0 = 0.0f;
        grainWeight_0 = 0.0f;
        grainUv_0 = _S39.diffuseUv_3;
        modulation_1 = modulation_0;
    }
    const _S52 : vec4<f32> = vec4<f32>(0.5f, 0.5f, 1.0f, 1.0f);
    var diffuse_0 : vec4<f32>;
    var scanDetail_0 : vec4<f32>;
    if(worldScan_0)
    {
        var scan_0 : GroundSurface_0 = Landscape_0(_S40, abs(push_0.normal2_0.z), hdLandscape_0);
        diffuse_0 = vec4<f32>(scan_0.colour_0, 1.0f);
        scanDetail_0 = scan_0.detail_0;
    }
    else
    {
        diffuse_0 = (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (primary_0), (uvDx_0), (uvDy_0)));
        scanDetail_0 = _S52;
    }
    var roughness_1 : f32;
    var baked_1 : vec3<f32>;
    if(varyGround_0)
    {
        var _S53 : vec3<f32> = vec3<f32>(phase_0);
        var mixed_0 : vec3<f32> = mix(diffuse_0.xyz, (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (shifted_0), (uvDx_0), (uvDy_0))).xyz, _S53);
        if(hdLandscape_0)
        {
            var hd_1 : vec3<f32> = (textureSampleGrad((uLightmap_0), (uLightmapSampler_0), (_S39.diffuseUv_3), (uvDx_0), (uvDy_0))).xyz;
            var _S54 : vec2<f32> = vec2<f32>(24.0f);
            var broad_1 : vec3<f32> = (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (primary_0), (uvDx_0 * _S54), (uvDy_0 * _S54))).xyz;
            if(grainWeight_0 > 0.0f)
            {
                var _S55 : vec2<f32> = vec2<f32>(6.0f);
                var _S56 : vec2<f32> = uvDx_0 * _S55;
                var _S57 : vec2<f32> = uvDy_0 * _S55;
                baked_1 = mix(mixed_0, mix((textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (grainUv_0), (_S56), (_S57))).xyz, (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (grainUv_0 + pageShift_0), (_S56), (_S57))).xyz, _S53), vec3<f32>(grainWeight_0));
            }
            else
            {
                baked_1 = mixed_0;
            }
            const luma_0 : vec3<f32> = vec3<f32>(0.2125999927520752f, 0.71520000696182251f, 0.07220000028610229f);
            var _S58 : vec2<f32> = vec2<f32>(10.0f);
            baked_1 = max(mix(hd_1, broad_1, vec3<f32>(0.25f)) + vec3<f32>(0.34000000357627869f) * (hd_1 - (textureSampleGrad((uLightmap_0), (uLightmapSampler_0), (_S39.diffuseUv_3), (uvDx_0 * _S58), (uvDy_0 * _S58))).xyz), hd_1 * vec3<f32>(0.55000001192092896f)) * vec3<f32>(clamp(1.0f + mix(3.25f, 2.75f, grainWeight_0) * (dot(baked_1 - broad_1, luma_0) / (dot(baked_1 + broad_1, luma_0) + 0.02500000037252903f)), 0.23000000417232513f, 2.5f));
        }
        else
        {
            baked_1 = mixed_0;
        }
        if(groundTile_0)
        {
            roughness_1 = 1.0f - 0.77999997138977051f * smoothstep(0.51999998092651367f, 0.81999999284744263f, baked_1.y);
        }
        else
        {
            roughness_1 = 1.0f;
        }
        var _S59 : vec3<f32> = vec3<f32>(1.0f);
        var _S60 : vec3<f32> = baked_1 * (_S59 + vec3<f32>(roughness_1) * (modulation_1 - _S59));
        diffuse_0.x = _S60.x;
        diffuse_0.y = _S60.y;
        diffuse_0.z = _S60.z;
    }
    var alpha_0 : f32 = diffuse_0.w * _S39.color_1.w;
    var alphaGradient_0 : f32 = (fwidth((alpha_0)));
    var authoredTerrain_0 : bool;
    if((push_0.normal2_0.w) > 0.0f)
    {
        authoredTerrain_0 = alphaGradient_0 > 0.0020000000949949f;
    }
    else
    {
        authoredTerrain_0 = false;
    }
    if(authoredTerrain_0)
    {
        if((fract(sin(dot(position_3.xy, vec2<f32>(12.98980045318603516f, 78.233001708984375f)) + push_0.normal2_0.w) * 43758.546875f)) > (clamp((alpha_0 - cAlphaReference_0) / alphaGradient_0 + 0.5f, 0.0f, 1.0f)))
        {
            discard;
        }
    }
    else
    {
        if(alpha_0 < cAlphaReference_0)
        {
            discard;
        }
    }
    var _S61 : vec3<f32> = DecodeSrgb_0(_S39.color_1.xyz);
    var _S62 : vec3<f32> = vec3<f32>(_S39.fade_1);
    var albedo_0 : vec3<f32> = SampledLinear_0(diffuse_0.xyz) * _S61 * _S62;
    if(hdLandscape_0)
    {
        modulation_1 = modulation_0;
    }
    else
    {
        modulation_1 = SampledLinear_0((textureSample((uLightmap_0), (uLightmapSampler_0), (_S39.lightmapUv_2))).xyz);
    }
    var _S63 : vec3<f32> = modulation_1 * vec3<f32>(push_0.material_0.w);
    if((push_0.normal0_0.w) > 3.5f)
    {
        const _S64 : vec4<f32> = vec4<f32>(0.0f, 0.0f, 0.0f, 0.0f);
        output_1.baseColour_0 = _S64;
        output_1.normal_2 = _S64;
        output_1.material_2 = _S64;
        output_1.baked_0 = vec4<f32>(SampledLinear_0(diffuse_0.xyz) * _S61, 1.0f);
        return output_1;
    }
    var albedo_1 : vec3<f32>;
    if((push_0.normal0_0.w) > 2.5f)
    {
        var albedo_2 : vec3<f32> = albedo_0 * SampledLinear_0((textureSample((uLightmap_0), (uLightmapSampler_0), (_S39.lightmapUv_2))).xyz);
        baked_1 = vec3<f32>(push_0.material_0.w, push_0.material_0.w, push_0.material_0.w);
        albedo_1 = albedo_2;
    }
    else
    {
        baked_1 = _S63;
        albedo_1 = albedo_0;
    }
    var normal_3 : vec3<f32> = normalize(_S39.worldNormal_2);
    var porous_0 : bool = (push_0.normal0_0.w) <= -3.0f;
    if(porous_0)
    {
        albedo_1 = albedo_1 * vec3<f32>((-3.0f - push_0.normal0_0.w));
    }
    if((push_0.normal0_0.w) > 0.5f)
    {
        authoredTerrain_0 = (push_0.normal0_0.w) < 2.5f;
    }
    else
    {
        authoredTerrain_0 = false;
    }
    if(authoredTerrain_0)
    {
        authoredTerrain_0 = (push_0.material_0.x) < 0.0f;
    }
    else
    {
        authoredTerrain_0 = false;
    }
    var authored_0 : bool;
    if((push_0.normal0_0.w) < -1.5f)
    {
        authored_0 = !porous_0;
    }
    else
    {
        authored_0 = false;
    }
    if(authored_0)
    {
        authored_0 = true;
    }
    else
    {
        authored_0 = authoredTerrain_0;
    }
    var matte_0 : bool;
    if((push_0.normal0_0.w) == -1.0f)
    {
        matte_0 = true;
    }
    else
    {
        matte_0 = (push_0.normal0_0.w) == -2.5f;
    }
    var _S65 : f32 = push_0.material_0.x;
    var _S66 : f32 = push_0.material_0.y;
    var maskedFixture_0 : bool;
    if(!authoredTerrain_0)
    {
        maskedFixture_0 = (push_0.material_0.x) < 0.0f;
    }
    else
    {
        maskedFixture_0 = false;
    }
    if(maskedFixture_0)
    {
        maskedFixture_0 = (push_0.material_0.z) > 0.0f;
    }
    else
    {
        maskedFixture_0 = false;
    }
    var emits_0 : bool;
    if(maskedFixture_0)
    {
        emits_0 = !authored_0;
    }
    else
    {
        emits_0 = false;
    }
    var metallic_1 : f32;
    if(emits_0)
    {
        var finish_0 : u32 = u32(push_0.normal0_0.w * 1.31072e+05f);
        var _S67 : f32 = f32((((finish_0 >> (u32(8)))) & (u32(255)))) / 255.0f;
        roughness_1 = f32((finish_0 & (u32(255)))) / 255.0f;
        metallic_1 = _S67;
    }
    else
    {
        roughness_1 = _S65;
        metallic_1 = _S66;
    }
    var detailStrength_0 : f32;
    if(authored_0)
    {
        detailStrength_0 = 1.0f;
    }
    else
    {
        detailStrength_0 = frame_0.surface_0.x;
    }
    var occlusion_0 : f32;
    var normal_4 : vec3<f32>;
    if(detailStrength_0 > 0.0f)
    {
        var detail_1 : vec4<f32>;
        if(worldScan_0)
        {
            detail_1 = scanDetail_0;
        }
        else
        {
            detail_1 = (textureSampleGrad((uDetail_0), (uDetailSampler_0), (primary_0), (uvDx_0), (uvDy_0)));
        }
        if(varyGround_0)
        {
            var _S68 : vec4<f32> = vec4<f32>(phase_0);
            var detail_2 : vec4<f32> = mix(detail_1, (textureSampleGrad((uDetail_0), (uDetailSampler_0), (shifted_0), (uvDx_0), (uvDy_0))), _S68);
            if(grainWeight_0 > 0.0f)
            {
                var _S69 : vec2<f32> = vec2<f32>(6.0f);
                var _S70 : vec2<f32> = uvDx_0 * _S69;
                var _S71 : vec2<f32> = uvDy_0 * _S69;
                detail_1 = mix(detail_2, mix((textureSampleGrad((uDetail_0), (uDetailSampler_0), (grainUv_0), (_S70), (_S71))), (textureSampleGrad((uDetail_0), (uDetailSampler_0), (grainUv_0 + pageShift_0), (_S70), (_S71))), _S68), vec4<f32>(grainWeight_0));
            }
            else
            {
                detail_1 = detail_2;
            }
        }
        var _S72 : vec3<f32> = vec3<f32>(detail_1.xy * vec2<f32>(2.0f) - vec2<f32>(1.0f), 0.0f);
        var tangentNormal_0 : vec3<f32> = _S72;
        var _S73 : vec2<f32> = _S72.xy;
        tangentNormal_0[i32(2)] = sqrt(max(1.0f - dot(_S73, _S73), 0.0f));
        var tangentAxis_1 : vec3<f32>;
        var bitangentAxis_1 : vec3<f32>;
        if(worldScan_0)
        {
            primary_0 = _S39.surfacePosition_1.xy;
        }
        else
        {
            primary_0 = _S39.diffuseUv_3;
        }
        CotangentFrame_0(normal_3, _S39.surfacePosition_1, primary_0, &(tangentAxis_1), &(bitangentAxis_1));
        if(authored_0)
        {
            var _S74 : f32 = dot(tangentAxis_1, tangentAxis_1);
            var _S75 : f32 = dot(bitangentAxis_1, bitangentAxis_1);
            var _S76 : f32 = max(1.00000001686238353e-16f, max(_S74, _S75) * 9.99999997475242708e-07f);
            var scale_0 : vec2<f32> = rsqrt_1(max(vec2<f32>(_S74, _S75), vec2<f32>(_S76, _S76)));
            tangentAxis_1 = tangentAxis_1 * vec3<f32>(scale_0.x);
            bitangentAxis_1 = bitangentAxis_1 * vec3<f32>(scale_0.y);
        }
        var lateral_0 : vec3<f32> = tangentAxis_1 * vec3<f32>(tangentNormal_0.x) + bitangentAxis_1 * vec3<f32>(tangentNormal_0.y);
        var _S77 : vec3<f32> = lateral_0 + normal_3 * vec3<f32>(tangentNormal_0.z);
        if(groundTile_0)
        {
            normal_4 = normal_3 + lateral_0 * vec3<f32>((rsqrt_0(max(tangentNormal_0.z * tangentNormal_0.z + 9.0f * dot(lateral_0, lateral_0), 9.99999997475242708e-07f)) * push_0.material_0.y));
        }
        else
        {
            normal_4 = _S77;
        }
        var _S78 : vec3<f32> = normalize(mix(normal_3, normal_4, vec3<f32>(detailStrength_0)));
        var _S79 : f32 = detail_1.z;
        var roughnessScale_0 : f32 = mix(1.0f, _S79 * 2.0f, saturate(frame_0.surface_0.x));
        if(authored_0)
        {
            phase_0 = clamp(_S79, 0.01999999955296516f, 1.0f);
        }
        else
        {
            phase_0 = clamp(roughness_1 * roughnessScale_0, 0.01999999955296516f, 1.0f);
        }
        if(hdLandscape_0)
        {
            groundTile_0 = true;
        }
        else
        {
            groundTile_0 = worldScan_0;
        }
        if(groundTile_0)
        {
            occlusion_0 = detail_1.w;
            metallic_1 = 0.0f;
        }
        else
        {
            if(authored_0)
            {
                var _S80 : f32 = detail_1.w;
                occlusion_0 = 1.0f;
                metallic_1 = _S80;
            }
            else
            {
                occlusion_0 = detail_1.w;
            }
        }
        roughness_1 = phase_0;
        normal_4 = _S78;
    }
    else
    {
        normal_4 = normal_3;
        occlusion_0 = 1.0f;
    }
    if(porous_0)
    {
        roughness_1 = max(roughness_1, push_0.material_0.x);
    }
    else
    {
        if((frame_0.surface_0.y) != 1.0f)
        {
            groundTile_0 = !matte_0;
        }
        else
        {
            groundTile_0 = false;
        }
        if(groundTile_0)
        {
            groundTile_0 = !authored_0;
        }
        else
        {
            groundTile_0 = false;
        }
        if(groundTile_0)
        {
            roughness_1 = min(roughness_1 * mix(1.0f, frame_0.surface_0.y, smoothstep(0.55000001192092896f, 0.85000002384185791f, clamp(normal_4.z, 0.0f, 1.0f))), 1.0f);
        }
    }
    var dNormalX_0 : vec3<f32> = dpdx(normal_4);
    var dNormalY_0 : vec3<f32> = dpdy(normal_4);
    var roughness_2 : f32 = sqrt(min(1.0f, roughness_1 * roughness_1 + min(2.0f * (0.25f * (dot(dNormalX_0, dNormalX_0) + dot(dNormalY_0, dNormalY_0))), 0.18000000715255737f)));
    output_1.baseColour_0 = vec4<f32>(albedo_1, occlusion_0);
    output_1.normal_2 = EncodeGBufferNormal_0(normal_4, 0.0f);
    var _S81 : bool = (push_0.material_0.z) > 0.0f;
    if(maskedFixture_0)
    {
        emits_0 = FixtureEmits_0(_S39.diffuseUv_3, u32(- push_0.material_0.x - 1.0f), u32(push_0.material_0.y));
    }
    else
    {
        emits_0 = _S81;
    }
    var shadingModel_1 : i32;
    if(emits_0)
    {
        shadingModel_1 = i32(0);
    }
    else
    {
        shadingModel_1 = i32(1);
    }
    if(shadingModel_1 == i32(0))
    {
        phase_0 = EncodeEmissiveStrength_0(push_0.material_0.z);
    }
    else
    {
        if(porous_0)
        {
            phase_0 = 0.2800000011920929f;
        }
        else
        {
            phase_0 = 0.5f;
        }
    }
    var specular_1 : f32;
    if((push_0.normal0_0.w) > 0.5f)
    {
        var shadingModel_2 : i32 = (shadingModel_1 | (i32(32)));
        if(authoredTerrain_0)
        {
            phase_0 = 0.2800000011920929f;
        }
        else
        {
            phase_0 = 0.0f;
        }
        if(authoredTerrain_0)
        {
            grainWeight_0 = roughness_2;
        }
        else
        {
            grainWeight_0 = 1.0f;
        }
        specular_1 = phase_0;
        roughness_1 = grainWeight_0;
        shadingModel_1 = shadingModel_2;
    }
    else
    {
        specular_1 = phase_0;
        roughness_1 = roughness_2;
    }
    if(matte_0)
    {
        groundTile_0 = shadingModel_1 == i32(1);
    }
    else
    {
        groundTile_0 = false;
    }
    if(groundTile_0)
    {
        var shadingModel_3 : i32 = (shadingModel_1 | (i32(16)));
        metallic_1 = 0.0f;
        specular_1 = 0.0f;
        roughness_1 = 1.0f;
        shadingModel_1 = shadingModel_3;
    }
    output_1.material_2 = EncodeGBufferMaterial_0(metallic_1, specular_1, roughness_1, shadingModel_1);
    if(worldScan_0)
    {
        output_1.baseColour_0[i32(3)] = output_1.baseColour_0[i32(3)] * _S39.fade_1;
        var _S82 : vec3<f32> = output_1.normal_2.xyz * _S62;
        output_1.normal_2.x = _S82.x;
        output_1.normal_2.y = _S82.y;
        output_1.normal_2.z = _S82.z;
        var _S83 : vec3<f32> = output_1.material_2.xyz * _S62;
        output_1.material_2.x = _S83.x;
        output_1.material_2.y = _S83.y;
        output_1.material_2.z = _S83.z;
    }
    output_1.baked_0 = vec4<f32>(baked_1, 1.0f);
    return output_1;
}

