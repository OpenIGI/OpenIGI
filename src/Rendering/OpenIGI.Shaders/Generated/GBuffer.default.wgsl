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

fn GrassContact_0( root_0 : vec3<f32>,  start_0 : vec3<f32>,  end_0 : vec3<f32>,  age0_0 : f32,  age1_0 : f32) -> vec3<f32>
{
    var path_0 : vec3<f32> = end_0 - start_0;
    var along_0 : f32 = saturate(dot(root_0 - start_0, path_0) / max(dot(path_0, path_0), 0.00009999999747379f));
    var delta_0 : vec3<f32> = root_0 - (start_0 + vec3<f32>(along_0) * path_0);
    var _S1 : vec2<f32> = delta_0.xy;
    var _S2 : vec2<f32> = path_0.xy;
    var away_0 : vec2<f32> = _S1 - _S2 * vec2<f32>((0.11999999731779099f * rsqrt_0(0.03999999910593033f + dot(_S2, _S2))));
    return vec3<f32>(away_0 * vec2<f32>(rsqrt_0(0.00300000002607703f + dot(away_0, away_0))), (1.0f - smoothstep(0.12999999523162842f, 0.62999999523162842f, length(_S1))) * (1.0f - smoothstep(0.25f, 0.64999997615814209f, abs(delta_0.z))) * (1.0f - smoothstep(0.03500000014901161f, 0.56000000238418579f, mix(age0_0, age1_0, along_0))));
}

fn BendGrass_0( vertex_0 : vec3<f32>,  root_1 : vec3<f32>,  phase_0 : f32) -> vec3<f32>
{
    var _S3 : vec3<f32> = vertex_0;
    var stem_0 : vec3<f32> = vertex_0 - root_1;
    var _S4 : f32 = stem_0.z;
    if(_S4 <= 0.0f)
    {
        return _S3;
    }
    var time_0 : f32 = push_0.normal1_0.w;
    var flex_0 : f32 = _S4 * saturate(0.34999999403953552f + _S4 * 1.79999995231628418f);
    var _S5 : vec2<f32> = _S3.xy + vec2<f32>(1.0f, 0.41999998688697815f) * vec2<f32>((flex_0 * (0.09300000220537186f * sin(phase_0 - time_0) + 0.03799999877810478f * sin(phase_0 * 3.0f - time_0 * 4.0f))));
    _S3.x = _S5.x;
    _S3.y = _S5.y;
    var feet_0 : vec3<f32> = push_0.normal0_0.xyz;
    var recent_0 : vec3<f32> = push_0.normal1_0.xyz;
    var oldest_0 : vec3<f32> = push_0.normal2_0.xyz;
    var offset_0 : vec3<f32> = feet_0 - root_1;
    if((dot(offset_0, offset_0)) > 64.0f)
    {
        return _S3;
    }
    var touch_0 : vec3<f32> = GrassContact_0(root_1, feet_0, recent_0, 0.0f, 0.18000000715255737f);
    var wake_0 : vec3<f32> = GrassContact_0(root_1, recent_0, oldest_0, 0.18000000715255737f, 0.56000000238418579f);
    var _S6 : f32 = wake_0.z;
    var _S7 : f32 = touch_0.z;
    var _S8 : f32 = max(_S7, _S6);
    var pliancy_0 : f32 = smoothstep(0.03999999910593033f, 0.37999999523162842f, _S4);
    var _S9 : vec2<f32> = _S3.xy + (mix(touch_0.xy, wake_0.xy, vec2<f32>(smoothstep(-0.15000000596046448f, 0.15000000596046448f, _S6 - _S7))) * vec2<f32>(flex_0) * vec2<f32>(0.86000001430511475f) - stem_0.xy * vec2<f32>(0.47999998927116394f)) * vec2<f32>(_S8);
    _S3.x = _S9.x;
    _S3.y = _S9.y;
    _S3[i32(2)] = _S3[i32(2)] - _S4 * _S8 * (0.31999999284744263f + 0.31999999284744263f * pliancy_0);
    return _S3;
}

fn TerrainPassWeight_0( colorBgra_0 : vec4<f32>,  morph_0 : f32) -> f32
{
    var _S10 : f32 = colorBgra_0.x;
    var _S11 : bool;
    if(_S10 > 0.99900001287460327f)
    {
        _S11 = (colorBgra_0.y) > 0.99900001287460327f;
    }
    else
    {
        _S11 = false;
    }
    if(_S11)
    {
        _S11 = (colorBgra_0.z) > 0.99900001287460327f;
    }
    else
    {
        _S11 = false;
    }
    if(_S11)
    {
        var selector_0 : f32 = colorBgra_0.w * 3.0f;
        var _S12 : f32;
        if(selector_0 < 0.5f)
        {
            _S12 = 0.0f;
        }
        else
        {
            if(selector_0 < 1.5f)
            {
                _S12 = morph_0;
            }
            else
            {
                if(selector_0 < 2.5f)
                {
                    _S12 = 1.0f - morph_0;
                }
                else
                {
                    _S12 = 1.0f;
                }
            }
        }
        return _S12;
    }
    return colorBgra_0.z + (colorBgra_0.y - _S10) * morph_0;
}

fn OpenIgiClipY_0( y_0 : f32) -> f32
{
    var _S13 : f32;
    if(cClipYDown_0 != i32(0))
    {
        _S13 = - y_0;
    }
    else
    {
        _S13 = y_0;
    }
    return _S13;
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
fn vertexMain( _S14 : vertexInput_0) -> Varyings_0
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
    var grass_0 : bool = terrain_0 == -1.375f;
    var poseBlend_0 : f32;
    if(grass_0)
    {
        poseBlend_0 = 0.0f;
    }
    else
    {
        poseBlend_0 = push_0.normal1_0.w;
    }
    var localPosition_0 : vec3<f32> = _S14.position_1 + vec3<f32>(poseBlend_0) * (_S14.previousPosition_0 - _S14.position_1);
    output_0.fade_0 = 1.0f;
    var morph_1 : f32;
    var localPosition_1 : vec3<f32>;
    if(grass_0)
    {
        var _S15 : vec3<f32> = BendGrass_0(localPosition_0, vec3<f32>(_S14.diffuseUv_1, _S14.lightmapUv_1.x), _S14.lightmapUv_1.y);
        morph_1 = 0.0f;
        localPosition_1 = _S15;
    }
    else
    {
        if(ramped_0)
        {
            var ramp_0 : vec3<f32> = push_0.normal0_0.xyz;
            var target_0 : vec3<f32> = localPosition_0 + push_0.normal1_0.xyz + _S14.normal_0;
            var morph_2 : f32 = clamp((max(abs(target_0.x), max(abs(target_0.y), abs(target_0.z))) * ramp_0.x - ramp_0.y) * ramp_0.z, 0.0f, 1.0f);
            var localPosition_2 : vec3<f32> = localPosition_0 + _S14.normal_0 * vec3<f32>(morph_2);
            var material_1 : f32 = TerrainPassWeight_0(_S14.colorBgra_1, morph_2);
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
    }
    var _S16 : vec4<f32> = (((vec4<f32>(localPosition_1, 1.0f)) * (mat4x4<f32>(push_0.modelViewProjection_0.data_0[i32(0)][i32(0)], push_0.modelViewProjection_0.data_0[i32(1)][i32(0)], push_0.modelViewProjection_0.data_0[i32(2)][i32(0)], push_0.modelViewProjection_0.data_0[i32(3)][i32(0)], push_0.modelViewProjection_0.data_0[i32(0)][i32(1)], push_0.modelViewProjection_0.data_0[i32(1)][i32(1)], push_0.modelViewProjection_0.data_0[i32(2)][i32(1)], push_0.modelViewProjection_0.data_0[i32(3)][i32(1)], push_0.modelViewProjection_0.data_0[i32(0)][i32(2)], push_0.modelViewProjection_0.data_0[i32(1)][i32(2)], push_0.modelViewProjection_0.data_0[i32(2)][i32(2)], push_0.modelViewProjection_0.data_0[i32(3)][i32(2)], push_0.modelViewProjection_0.data_0[i32(0)][i32(3)], push_0.modelViewProjection_0.data_0[i32(1)][i32(3)], push_0.modelViewProjection_0.data_0[i32(2)][i32(3)], push_0.modelViewProjection_0.data_0[i32(3)][i32(3)]))));
    var clip_0 : vec4<f32> = _S16;
    clip_0[i32(1)] = OpenIgiClipY_0(_S16.y);
    clip_0[i32(2)] = (clip_0.w - clip_0.z) * 0.5f;
    output_0.position_0 = clip_0;
    var rotate0_0 : vec3<f32> = push_0.normal0_0.xyz;
    var rotate1_0 : vec3<f32> = push_0.normal1_0.xyz;
    var rotate2_0 : vec3<f32> = push_0.normal2_0.xyz;
    var posedNormal_0 : vec3<f32> = _S14.normal_0 + vec3<f32>(poseBlend_0) * (_S14.previousNormal_0 - _S14.normal_0);
    var _S17 : f32 = _S14.surfaceNormal_0.w;
    var localNormal_0 : vec3<f32>;
    if(_S17 > 0.5f)
    {
        localNormal_0 = _S14.surfaceNormal_0.xyz * vec3<f32>(2.0f) - vec3<f32>(1.0f);
    }
    else
    {
        localNormal_0 = posedNormal_0;
    }
    var _S18 : bool;
    if(ramped_0)
    {
        _S18 = _S17 > 0.00100000004749745f;
    }
    else
    {
        _S18 = false;
    }
    if(_S18)
    {
        _S18 = _S17 < 0.99900001287460327f;
    }
    else
    {
        _S18 = false;
    }
    if(_S18)
    {
        localNormal_0 = mix(TerrainDirection_0(_S14.surfaceNormal_0.xy), TerrainDirection_0(_S14.surfaceNormal_0.zw), vec3<f32>(morph_1));
    }
    if(ramped_0)
    {
        _S18 = true;
    }
    else
    {
        _S18 = grass_0;
    }
    if(_S18)
    {
    }
    else
    {
        localNormal_0 = rotate0_0 * vec3<f32>(localNormal_0.x) + rotate1_0 * vec3<f32>(localNormal_0.y) + rotate2_0 * vec3<f32>(localNormal_0.z);
    }
    output_0.worldNormal_0 = localNormal_0;
    if(grass_0)
    {
    }
    else
    {
        if(ramped_0)
        {
            localPosition_1 = localPosition_1 + push_0.normal1_0.xyz;
        }
        else
        {
            localPosition_1 = rotate0_0 * vec3<f32>(localPosition_1.x) + rotate1_0 * vec3<f32>(localPosition_1.y) + rotate2_0 * vec3<f32>(localPosition_1.z);
        }
    }
    output_0.surfacePosition_0 = localPosition_1;
    var _S19 : vec2<f32>;
    if(ramped_0)
    {
        _S19 = _S14.diffuseUv_1 + _S14.lightmapUv_1 * vec2<f32>(morph_1);
    }
    else
    {
        _S19 = _S14.diffuseUv_1;
    }
    output_0.diffuseUv_0 = _S19;
    output_0.lightmapUv_0 = _S14.lightmapUv_1;
    var _S20 : vec4<f32>;
    if(ramped_0)
    {
        _S20 = vec4<f32>(1.0f, 1.0f, 1.0f, 1.0f);
    }
    else
    {
        _S20 = _S14.colorBgra_1.zyxw;
    }
    output_0.color_0 = _S20;
    return output_0;
}

fn GroundPatch_0( metres_0 : vec2<f32>,  rotation_0 : vec2<f32>,  period_0 : u32) -> f32
{
    var q_0 : vec2<f32> = vec2<f32>(dot(metres_0, rotation_0), dot(metres_0, vec2<f32>(- rotation_0.y, rotation_0.x))) * vec2<f32>((f32(period_0) / 256.0f));
    var f_0 : vec2<f32> = fract(q_0);
    var f_1 : vec2<f32> = f_0 * f_0 * (vec2<f32>(3.0f) - vec2<f32>(2.0f) * f_0);
    var _S21 : vec2<u32> = vec2<u32>((period_0 - u32(1)));
    var cell_0 : vec2<u32> = (vec2<u32>(vec2<i32>(floor(q_0))) & (_S21));
    var nextCell_0 : vec2<u32> = ((cell_0 + vec2<u32>(u32(1))) & (_S21));
    var _S22 : u32 = cell_0.x;
    var _S23 : u32 = nextCell_0.x;
    var _S24 : u32 = cell_0.y;
    var _S25 : u32 = nextCell_0.y;
    var h_0 : vec4<u32> = vec4<u32>(_S22, _S23, _S22, _S23) + vec4<u32>(u32(256)) * vec4<u32>(_S24, _S24, _S25, _S25);
    var _S26 : vec4<u32> = vec4<u32>(u32(8));
    var h_1 : vec4<u32> = ((h_0 ^ (((h_0 >> (_S26)))))) * vec4<u32>(u32(2146121005));
    var values_0 : vec4<f32> = vec4<f32>(((((h_1 ^ (((h_1 >> (vec4<u32>(u32(15)))))))) * vec4<u32>(u32(2221713035))) >> (_S26))) * vec4<f32>(1.1920928955078125e-07f) - vec4<f32>(1.0f);
    var row_0 : vec2<f32> = mix(values_0.xz, values_0.yw, vec2<f32>(f_1.x));
    return mix(row_0.x, row_0.y, f_1.y);
}

fn GroundOffset_0( vertex_1 : vec2<i32>,  period_1 : u32) -> vec2<f32>
{
    var wrapped_0 : vec2<u32> = (vec2<u32>(vertex_1) & (vec2<u32>((period_1 - u32(1)))));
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
    var _S27 : vec2<i32> = vec2<i32>(floor(grid_0));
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
        corner_0 = _S27 + vec2<i32>(i32(1), i32(1));
    }
    else
    {
        corner_0 = _S27;
    }
    var a_0 : vec2<f32> = uv_0 + GroundOffset_0(corner_0, period_2);
    var b_0 : vec2<f32> = uv_0 + GroundOffset_0(_S27 + vec2<i32>(i32(1), i32(0)), period_2);
    var c_0 : vec2<f32> = uv_0 + GroundOffset_0(_S27 + vec2<i32>(i32(0), i32(1)), period_2);
    if(upper_0)
    {
        p_1 = p_1.yx;
    }
    var x_2 : vec4<f32> = (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (a_0), (dx_0), (dy_0)));
    var y_1 : vec4<f32> = (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (b_0), (dx_0), (dy_0)));
    var z_0 : vec4<f32> = (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (c_0), (dx_0), (dy_0)));
    var _S28 : f32 = p_1.x;
    var _S29 : f32 = p_1.y;
    var weights_0 : vec3<f32> = saturate(vec3<f32>(1.0f - _S28 - _S29, _S28, _S29));
    var weights_1 : vec3<f32> = weights_0 * (weights_0 * (vec3<f32>(0.25f) + vec3<f32>(x_2.w, y_1.w, z_0.w)));
    var weights_2 : vec3<f32> = weights_1 / vec3<f32>((weights_1.x + weights_1.y + weights_1.z));
    var value_0 : GroundSurface_0;
    var _S30 : f32 = weights_2.x;
    var _S31 : f32 = weights_2.y;
    var _S32 : f32 = weights_2.z;
    value_0.colour_0 = x_2.xyz * vec3<f32>(_S30) + y_1.xyz * vec3<f32>(_S31) + z_0.xyz * vec3<f32>(_S32);
    value_0.detail_0 = (textureSampleGrad((uDetail_0), (uDetailSampler_0), (a_0), (dx_0), (dy_0))) * vec4<f32>(_S30) + (textureSampleGrad((uDetail_0), (uDetailSampler_0), (b_0), (dx_0), (dy_0))) * vec4<f32>(_S31) + (textureSampleGrad((uDetail_0), (uDetailSampler_0), (c_0), (dx_0), (dy_0))) * vec4<f32>(_S32);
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
        var _S33 : vec2<f32> = vec2<f32>(0.25f);
        surface_1 = SampleGround_0(metres_2, uv_1 * _S33, dx_1 * _S33, dy_1 * _S33, period_3 / u32(4));
    }
    else
    {
        surface_1 = SampleGround_0(metres_2, uv_1, dx_1, dy_1, period_3);
        if(farWeight_0 > 0.0f)
        {
            var _S34 : vec2<f32> = vec2<f32>(0.25f);
            var coarse_0 : GroundSurface_0 = SampleGround_0(metres_2, uv_1 * _S34, dx_1 * _S34, dy_1 * _S34, period_3 / u32(4));
            surface_1.colour_0 = mix(surface_1.colour_0, coarse_0.colour_0, vec3<f32>(farWeight_0));
            surface_1.detail_0 = mix(surface_1.detail_0, coarse_0.detail_0, vec4<f32>(farWeight_0));
        }
    }
    if(blendHd_0)
    {
        var hd_0 : vec3<f32> = (textureSampleGrad((uLightmap_0), (uLightmapSampler_0), (input_0.diffuseUv_0), (dpdx(input_0.diffuseUv_0)), (dpdy(input_0.diffuseUv_0)))).xyz;
        var mean_0 : vec3<f32> = (textureSampleLevel((uDiffuse_0), (uDiffuseSampler_0), (vec2<f32>(0.5f)), (10.0f))).xyz;
        var _S35 : vec3<f32> = vec3<f32>(0.00800000037997961f);
        var _S36 : vec3<f32> = vec3<f32>(1.0f);
        var _S37 : vec3<f32> = vec3<f32>(0.01999999955296516f);
        surface_1.colour_0 = mix(surface_1.colour_0 * mix(_S36, clamp((mix((textureSampleLevel((uLightmap_0), (uLightmapSampler_0), (input_0.diffuseUv_0), (2.5f))).xyz, hd_0, vec3<f32>(0.40000000596046448f)) + _S35) / (mean_0 + _S35), vec3<f32>(0.11999999731779099f), vec3<f32>(4.5f)), vec3<f32>(0.89999997615814209f)), hd_0 * mix(_S36, clamp((surface_1.colour_0 + _S37) / (mean_0 + _S37), vec3<f32>(0.31999999284744263f), vec3<f32>(2.40000009536743164f)), vec3<f32>(0.75999999046325684f)), vec3<f32>(smoothstep(3.0f, 16.0f, distance_0)));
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
    var _S38 : vec3<f32>;
    if(cSamplerDecodes_0 != i32(0))
    {
        _S38 = sampled_0;
    }
    else
    {
        _S38 = DecodeSrgb_0(sampled_0);
    }
    return _S38;
}

struct SurfaceDerivatives_0
{
     dPositionX_0 : vec3<f32>,
     dPositionY_0 : vec3<f32>,
     dUvX_0 : vec2<f32>,
     dUvY_0 : vec2<f32>,
};

fn SurfaceGradients_0( position_2 : vec3<f32>,  uv_2 : vec2<f32>) -> SurfaceDerivatives_0
{
    var gradients_0 : SurfaceDerivatives_0;
    gradients_0.dPositionX_0 = dpdx(position_2);
    gradients_0.dPositionY_0 = dpdy(position_2);
    gradients_0.dUvX_0 = dpdx(uv_2);
    gradients_0.dUvY_0 = dpdy(uv_2);
    return gradients_0;
}

fn CotangentFrame_0( normal_1 : vec3<f32>,  gradients_1 : SurfaceDerivatives_0,  tangentAxis_0 : ptr<function, vec3<f32>>,  bitangentAxis_0 : ptr<function, vec3<f32>>)
{
    var crossY_0 : vec3<f32> = cross(gradients_1.dPositionY_0, normal_1);
    var crossX_0 : vec3<f32> = cross(normal_1, gradients_1.dPositionX_0);
    var tangent_0 : vec3<f32> = crossY_0 * vec3<f32>(gradients_1.dUvX_0.x) + crossX_0 * vec3<f32>(gradients_1.dUvY_0.x);
    var bitangent_0 : vec3<f32> = crossY_0 * vec3<f32>(gradients_1.dUvX_0.y) + crossX_0 * vec3<f32>(gradients_1.dUvY_0.y);
    var _S39 : vec3<f32> = vec3<f32>(rsqrt_0(max(max(dot(tangent_0, tangent_0), dot(bitangent_0, bitangent_0)), 9.99999993922529029e-09f)));
    (*tangentAxis_0) = tangent_0 * _S39;
    (*bitangentAxis_0) = bitangent_0 * _S39;
    return;
}

fn CotangentFrame_1( normal_2 : vec3<f32>,  position_3 : vec3<f32>,  uv_3 : vec2<f32>,  tangentAxis_1 : ptr<function, vec3<f32>>,  bitangentAxis_1 : ptr<function, vec3<f32>>)
{
    CotangentFrame_0(normal_2, SurfaceGradients_0(position_3, uv_3), &((*tangentAxis_1)), &((*bitangentAxis_1)));
    return;
}

fn EncodeGBufferNormal_0( worldNormal_1 : vec3<f32>,  flags_0 : f32) -> vec4<f32>
{
    var _S40 : vec3<f32> = vec3<f32>(0.5f);
    return vec4<f32>(normalize(worldNormal_1) * _S40 + _S40, flags_0);
}

fn FixtureEmits_0( diffuseUv_2 : vec2<f32>,  lo_0 : u32,  hi_0 : u32) -> bool
{
    var _S41 : f32 = f32((lo_0 & (u32(255))));
    var lower_0 : vec3<f32> = vec3<f32>(_S41, f32((((lo_0 >> (u32(8)))) & (u32(255)))), f32((lo_0 >> (u32(16)))));
    var _S42 : f32 = f32((hi_0 & (u32(255))));
    var upper_1 : vec3<f32> = vec3<f32>(_S42, f32((((hi_0 >> (u32(8)))) & (u32(255)))), f32((hi_0 >> (u32(16)))));
    var vertical_0 : bool = _S41 > _S42;
    if(vertical_0)
    {
        var commonEnd_0 : f32 = lower_0.x;
        lower_0[i32(0)] = upper_1.x;
        upper_1[i32(0)] = commonEnd_0;
    }
    var _S43 : vec3<f32>;
    if(vertical_0)
    {
        _S43 = diffuseUv_2.yxx;
    }
    else
    {
        _S43 = diffuseUv_2.xyy;
    }
    var uv_4 : vec3<f32> = fract(_S43) * vec3<f32>(255.0f);
    var _S44 : f32 = uv_4.x;
    var _S45 : bool;
    if(_S44 >= (lower_0.x))
    {
        _S45 = _S44 <= (upper_1.x);
    }
    else
    {
        _S45 = false;
    }
    if(_S45)
    {
        var _S46 : f32 = uv_4.y;
        if(_S46 >= (lower_0.y))
        {
            _S45 = _S46 <= (upper_1.y);
        }
        else
        {
            _S45 = false;
        }
        if(_S45)
        {
            _S45 = true;
        }
        else
        {
            var _S47 : f32 = uv_4.z;
            if(_S47 >= (lower_0.z))
            {
                _S45 = _S47 <= (upper_1.z);
            }
            else
            {
                _S45 = false;
            }
        }
    }
    else
    {
        _S45 = false;
    }
    return _S45;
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
    @location(1) normal_3 : vec4<f32>,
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
fn fragmentMain( _S48 : pixelInput_0, @builtin(position) position_4 : vec4<f32>) -> GBufferTargets_0
{
    var _S49 : Varyings_0 = Varyings_0( position_4, _S48.diffuseUv_3, _S48.lightmapUv_2, _S48.color_1, _S48.worldNormal_2, _S48.fade_1, _S48.surfacePosition_1 );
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
    var tiledMesh_0 : bool;
    if((push_0.normal0_0.w) == -2.0f)
    {
        tiledMesh_0 = (push_0.material_0.y) <= -65.0f;
    }
    else
    {
        tiledMesh_0 = false;
    }
    var uvDx_0 : vec2<f32> = dpdx(_S48.diffuseUv_3);
    var uvDy_0 : vec2<f32> = dpdy(_S48.diffuseUv_3);
    var _S50 : vec2<f32> = fract(_S48.diffuseUv_3 + vec2<f32>(0.3970000147819519f, 0.61299997568130493f));
    const pageShift_0 : vec2<f32> = vec2<f32>(0.375f, 0.625f);
    var modulation_0 : vec3<f32> = vec3<f32>(1.0f);
    var primary_0 : vec2<f32>;
    var shifted_0 : vec2<f32>;
    var grainUv_0 : vec2<f32>;
    var phase_1 : f32;
    var grainWeight_0 : f32;
    var modulation_1 : vec3<f32>;
    if(varyGround_0)
    {
        var _S51 : vec2<f32> = _S48.surfacePosition_1.xy;
        if(groundTile_0)
        {
            primary_0 = push_0.normal2_0.xy;
        }
        else
        {
            primary_0 = vec2<f32>(0.0f);
        }
        var metres_3 : vec2<f32> = _S51 + primary_0;
        var p_2 : vec2<f32> = metres_3 * vec2<f32>(0.02454369328916073f);
        var broad_0 : f32 = sin(dot(p_2, vec2<f32>(9.0f, 13.0f))) + 0.62999999523162842f * sin(dot(p_2, vec2<f32>(17.0f, -7.0f)));
        var fine_0 : f32 = sin(dot(p_2, vec2<f32>(46.0f, 31.0f))) + 0.60000002384185791f * sin(dot(p_2, vec2<f32>(-27.0f, 68.0f)));
        var _S52 : f32 = smoothstep(-1.14999997615814209f, 1.14999997615814209f, broad_0 + 0.68999999761581421f * fine_0);
        if(groundTile_0)
        {
            const _S53 : vec2<f32> = vec2<f32>(3.0f, -2.0f);
            var page_0 : vec2<f32> = _S48.diffuseUv_3 - vec2<f32>(0.00390625f);
            var _S54 : vec2<f32> = vec2<f32>(0.01400000043213367f) * sin(vec2<f32>(dot(p_2, _S53), dot(p_2, vec2<f32>(2.0f, 5.0f))));
            var primary_1 : vec2<f32> = page_0 + _S54;
            var _S55 : vec2<f32> = primary_1 + pageShift_0;
            var _S56 : vec2<f32> = page_0 * vec2<f32>(6.0f) + _S54;
            var field_0 : f32 = GroundPatch_0(metres_3, vec2<f32>(3.0f, 1.0f), u32(8));
            var soil_0 : f32 = GroundPatch_0(metres_3, _S53, u32(16));
            var grain_0 : f32 = GroundPatch_0(metres_3, vec2<f32>(5.0f, 3.0f), u32(32));
            var _S57 : f32 = smoothstep(-1.0f, 1.0f, field_0 + soil_0 + 0.54000002145767212f * fine_0 + 0.34999999403953552f * grain_0);
            var _S58 : vec3<f32> = vec3<f32>(field_0);
            var _S59 : vec3<f32> = vec3<f32>(soil_0);
            var modulation_2 : vec3<f32> = modulation_0 + (vec3<f32>(0.14000000059604645f, 0.10999999940395355f, 0.08500000089406967f) * _S58 + vec3<f32>(0.08500000089406967f, 0.11500000208616257f, 0.12999999523162842f) * _S59 + vec3<f32>((0.06499999761581421f * grain_0)));
            if(hdLandscape_0)
            {
                var modulation_3 : vec3<f32> = modulation_2 + (vec3<f32>(0.12999999523162842f, 0.07999999821186066f, 0.03999999910593033f) * _S58 + vec3<f32>(0.07000000029802322f, 0.15000000596046448f, 0.12999999523162842f) * _S59 + vec3<f32>((0.11999999731779099f * grain_0)));
                phase_1 = 0.80000001192092896f * (1.0f - smoothstep(0.12999999523162842f, 1.14999997615814209f, 512.0f * max(length(uvDx_0), length(uvDy_0))));
                modulation_1 = modulation_3;
            }
            else
            {
                phase_1 = 0.0f;
                modulation_1 = modulation_2;
            }
            var _S60 : f32 = phase_1;
            primary_0 = primary_1;
            shifted_0 = _S55;
            phase_1 = _S57;
            grainWeight_0 = _S60;
            grainUv_0 = _S56;
        }
        else
        {
            var modulation_4 : vec3<f32> = modulation_0 + vec3<f32>((0.03799999877810478f * broad_0 + 0.01200000010430813f * fine_0));
            primary_0 = _S48.diffuseUv_3;
            shifted_0 = _S50;
            phase_1 = _S52;
            grainWeight_0 = 0.0f;
            grainUv_0 = _S48.diffuseUv_3;
            modulation_1 = modulation_4;
        }
    }
    else
    {
        primary_0 = _S48.diffuseUv_3;
        shifted_0 = _S50;
        phase_1 = 0.0f;
        grainWeight_0 = 0.0f;
        grainUv_0 = _S48.diffuseUv_3;
        modulation_1 = modulation_0;
    }
    const _S61 : vec4<f32> = vec4<f32>(0.5f, 0.5f, 1.0f, 1.0f);
    var diffuse_0 : vec4<f32>;
    var scanDetail_0 : vec4<f32>;
    if(worldScan_0)
    {
        var scan_0 : GroundSurface_0 = Landscape_0(_S49, abs(push_0.normal2_0.z), hdLandscape_0);
        diffuse_0 = vec4<f32>(scan_0.colour_0, 1.0f);
        scanDetail_0 = scan_0.detail_0;
    }
    else
    {
        diffuse_0 = (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (primary_0), (uvDx_0), (uvDy_0)));
        scanDetail_0 = _S61;
    }
    var roughness_1 : f32;
    var baked_1 : vec3<f32>;
    if(varyGround_0)
    {
        var _S62 : vec3<f32> = vec3<f32>(phase_1);
        var mixed_0 : vec3<f32> = mix(diffuse_0.xyz, (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (shifted_0), (uvDx_0), (uvDy_0))).xyz, _S62);
        if(hdLandscape_0)
        {
            var hd_1 : vec3<f32> = (textureSampleGrad((uLightmap_0), (uLightmapSampler_0), (_S48.diffuseUv_3), (uvDx_0), (uvDy_0))).xyz;
            var _S63 : vec2<f32> = vec2<f32>(24.0f);
            var broad_1 : vec3<f32> = (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (primary_0), (uvDx_0 * _S63), (uvDy_0 * _S63))).xyz;
            if(grainWeight_0 > 0.0f)
            {
                var _S64 : vec2<f32> = vec2<f32>(6.0f);
                var _S65 : vec2<f32> = uvDx_0 * _S64;
                var _S66 : vec2<f32> = uvDy_0 * _S64;
                baked_1 = mix(mixed_0, mix((textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (grainUv_0), (_S65), (_S66))).xyz, (textureSampleGrad((uDiffuse_0), (uDiffuseSampler_0), (grainUv_0 + pageShift_0), (_S65), (_S66))).xyz, _S62), vec3<f32>(grainWeight_0));
            }
            else
            {
                baked_1 = mixed_0;
            }
            const luma_0 : vec3<f32> = vec3<f32>(0.2125999927520752f, 0.71520000696182251f, 0.07220000028610229f);
            var _S67 : vec2<f32> = vec2<f32>(10.0f);
            baked_1 = max(mix(hd_1, broad_1, vec3<f32>(0.25f)) + vec3<f32>(0.34000000357627869f) * (hd_1 - (textureSampleGrad((uLightmap_0), (uLightmapSampler_0), (_S48.diffuseUv_3), (uvDx_0 * _S67), (uvDy_0 * _S67))).xyz), hd_1 * vec3<f32>(0.55000001192092896f)) * vec3<f32>(clamp(1.0f + mix(3.25f, 2.75f, grainWeight_0) * (dot(baked_1 - broad_1, luma_0) / (dot(baked_1 + broad_1, luma_0) + 0.02500000037252903f)), 0.23000000417232513f, 2.5f));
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
        var _S68 : vec3<f32> = vec3<f32>(1.0f);
        var _S69 : vec3<f32> = baked_1 * (_S68 + vec3<f32>(roughness_1) * (modulation_1 - _S68));
        diffuse_0.x = _S69.x;
        diffuse_0.y = _S69.y;
        diffuse_0.z = _S69.z;
    }
    var alpha_0 : f32 = diffuse_0.w * _S48.color_1.w;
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
        if((fract(sin(dot(position_4.xy, vec2<f32>(12.98980045318603516f, 78.233001708984375f)) + push_0.normal2_0.w) * 43758.546875f)) > (clamp((alpha_0 - cAlphaReference_0) / alphaGradient_0 + 0.5f, 0.0f, 1.0f)))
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
    var _S70 : vec3<f32> = DecodeSrgb_0(_S48.color_1.xyz);
    var _S71 : vec3<f32> = vec3<f32>(_S48.fade_1);
    var albedo_0 : vec3<f32> = SampledLinear_0(diffuse_0.xyz) * _S70 * _S71;
    if(hdLandscape_0)
    {
        modulation_1 = modulation_0;
    }
    else
    {
        modulation_1 = SampledLinear_0((textureSample((uLightmap_0), (uLightmapSampler_0), (_S48.lightmapUv_2))).xyz);
    }
    var _S72 : vec3<f32> = modulation_1 * vec3<f32>(push_0.material_0.w);
    if((push_0.normal0_0.w) > 3.5f)
    {
        const _S73 : vec4<f32> = vec4<f32>(0.0f, 0.0f, 0.0f, 0.0f);
        output_1.baseColour_0 = _S73;
        output_1.normal_3 = _S73;
        output_1.material_2 = _S73;
        output_1.baked_0 = vec4<f32>(SampledLinear_0(diffuse_0.xyz) * _S70, 1.0f);
        return output_1;
    }
    var albedo_1 : vec3<f32>;
    if((push_0.normal0_0.w) > 2.5f)
    {
        var albedo_2 : vec3<f32> = albedo_0 * SampledLinear_0((textureSample((uLightmap_0), (uLightmapSampler_0), (_S48.lightmapUv_2))).xyz);
        baked_1 = vec3<f32>(push_0.material_0.w, push_0.material_0.w, push_0.material_0.w);
        albedo_1 = albedo_2;
    }
    else
    {
        baked_1 = _S72;
        albedo_1 = albedo_0;
    }
    var normal_4 : vec3<f32> = normalize(_S48.worldNormal_2);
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
    var mappedLeaf_0 : bool = (push_0.normal0_0.w) == -2.75f;
    var foliage_0 : bool;
    if((push_0.normal0_0.w) == -1.25f)
    {
        foliage_0 = true;
    }
    else
    {
        foliage_0 = mappedLeaf_0;
    }
    var matte_0 : bool;
    if((push_0.normal0_0.w) == -1.25f)
    {
        matte_0 = true;
    }
    else
    {
        matte_0 = (push_0.normal0_0.w) == -1.375f;
    }
    if(matte_0)
    {
        matte_0 = true;
    }
    else
    {
        matte_0 = (push_0.normal0_0.w) == -1.0f;
    }
    if(matte_0)
    {
        matte_0 = true;
    }
    else
    {
        matte_0 = (push_0.normal0_0.w) == -2.5f;
    }
    var _S74 : f32 = push_0.material_0.x;
    var _S75 : f32 = push_0.material_0.y;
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
        var _S76 : f32 = f32((((finish_0 >> (u32(8)))) & (u32(255)))) / 255.0f;
        roughness_1 = f32((finish_0 & (u32(255)))) / 255.0f;
        metallic_1 = _S76;
    }
    else
    {
        roughness_1 = _S74;
        metallic_1 = _S75;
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
    var normal_5 : vec3<f32>;
    if(detailStrength_0 > 0.0f)
    {
        var detail_1 : vec4<f32>;
        if(tiledMesh_0)
        {
            var code_0 : f32 = - push_0.material_0.y;
            var u_0 : f32 = floor(code_0 / 64.0f);
            var repeatCount_0 : vec2<f32> = vec2<f32>(u_0, code_0 - 64.0f * u_0);
            var micro_0 : vec2<f32> = primary_0 * repeatCount_0;
            var dx_2 : vec2<f32> = uvDx_0 * repeatCount_0;
            var dy_2 : vec2<f32> = uvDy_0 * repeatCount_0;
            var p_3 : vec2<f32> = primary_0 * vec2<f32>(6.28318548202514648f);
            var _S77 : vec4<f32> = mix((textureSampleGrad((uDetail_0), (uDetailSampler_0), (micro_0), (dx_2), (dy_2))), (textureSampleGrad((uDetail_0), (uDetailSampler_0), (micro_0 + pageShift_0), (dx_2), (dy_2))), vec4<f32>(smoothstep(-0.89999997615814209f, 0.89999997615814209f, sin(dot(p_3, vec2<f32>(3.0f, 2.0f))) + 0.69999998807907104f * sin(dot(p_3, vec2<f32>(-5.0f, 7.0f))))));
            detail_1 = _S77;
            var albedo_3 : vec3<f32> = albedo_1 * vec3<f32>(max(0.15000000596046448f, 1.0f + (_S77.w * 2.0f - 1.0f) * (1.0f - 0.55000001192092896f * smoothstep(0.34999999403953552f, 0.69999998807907104f, albedo_1.y))));
            detail_1[i32(3)] = 0.0f;
            albedo_1 = albedo_3;
        }
        else
        {
            if(worldScan_0)
            {
            }
            else
            {
                scanDetail_0 = (textureSampleGrad((uDetail_0), (uDetailSampler_0), (primary_0), (uvDx_0), (uvDy_0)));
            }
            detail_1 = scanDetail_0;
        }
        if(varyGround_0)
        {
            var _S78 : vec4<f32> = vec4<f32>(phase_1);
            detail_1 = mix(detail_1, (textureSampleGrad((uDetail_0), (uDetailSampler_0), (shifted_0), (uvDx_0), (uvDy_0))), _S78);
            if(grainWeight_0 > 0.0f)
            {
                var _S79 : vec2<f32> = vec2<f32>(6.0f);
                var _S80 : vec2<f32> = uvDx_0 * _S79;
                var _S81 : vec2<f32> = uvDy_0 * _S79;
                detail_1 = mix(detail_1, mix((textureSampleGrad((uDetail_0), (uDetailSampler_0), (grainUv_0), (_S80), (_S81))), (textureSampleGrad((uDetail_0), (uDetailSampler_0), (grainUv_0 + pageShift_0), (_S80), (_S81))), _S78), vec4<f32>(grainWeight_0));
            }
        }
        var _S82 : vec3<f32> = vec3<f32>(detail_1.xy * vec2<f32>(2.0f) - vec2<f32>(1.0f), 0.0f);
        var tangentNormal_0 : vec3<f32> = _S82;
        var _S83 : vec2<f32> = _S82.xy;
        tangentNormal_0[i32(2)] = sqrt(max(1.0f - dot(_S83, _S83), 0.0f));
        var tangentAxis_2 : vec3<f32>;
        var bitangentAxis_2 : vec3<f32>;
        if(worldScan_0)
        {
            primary_0 = _S48.surfacePosition_1.xy;
        }
        else
        {
            primary_0 = _S48.diffuseUv_3;
        }
        CotangentFrame_1(normal_4, _S48.surfacePosition_1, primary_0, &(tangentAxis_2), &(bitangentAxis_2));
        if(authored_0)
        {
            var _S84 : f32 = dot(tangentAxis_2, tangentAxis_2);
            var _S85 : f32 = dot(bitangentAxis_2, bitangentAxis_2);
            var _S86 : f32 = max(1.00000001686238353e-16f, max(_S84, _S85) * 9.99999997475242708e-07f);
            var scale_0 : vec2<f32> = rsqrt_1(max(vec2<f32>(_S84, _S85), vec2<f32>(_S86, _S86)));
            tangentAxis_2 = tangentAxis_2 * vec3<f32>(scale_0.x);
            bitangentAxis_2 = bitangentAxis_2 * vec3<f32>(scale_0.y);
        }
        var lateral_0 : vec3<f32> = tangentAxis_2 * vec3<f32>(tangentNormal_0.x) + bitangentAxis_2 * vec3<f32>(tangentNormal_0.y);
        var _S87 : vec3<f32> = lateral_0 + normal_4 * vec3<f32>(tangentNormal_0.z);
        if(groundTile_0)
        {
            normal_5 = normal_4 + lateral_0 * vec3<f32>((rsqrt_0(max(tangentNormal_0.z * tangentNormal_0.z + 9.0f * dot(lateral_0, lateral_0), 9.99999997475242708e-07f)) * push_0.material_0.y));
        }
        else
        {
            normal_5 = _S87;
        }
        var _S88 : vec3<f32> = normalize(mix(normal_4, normal_5, vec3<f32>(detailStrength_0)));
        var roughnessScale_0 : f32 = mix(1.0f, detail_1.z * 2.0f, saturate(frame_0.surface_0.x));
        if(authored_0)
        {
            phase_1 = clamp(detail_1.z, 0.01999999955296516f, 1.0f);
        }
        else
        {
            phase_1 = clamp(roughness_1 * roughnessScale_0, 0.01999999955296516f, 1.0f);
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
                var _S89 : f32 = detail_1.w;
                occlusion_0 = 1.0f;
                metallic_1 = _S89;
            }
            else
            {
                occlusion_0 = detail_1.w;
            }
        }
        roughness_1 = phase_1;
        normal_5 = _S88;
    }
    else
    {
        normal_5 = normal_4;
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
            roughness_1 = min(roughness_1 * mix(1.0f, frame_0.surface_0.y, smoothstep(0.55000001192092896f, 0.85000002384185791f, clamp(normal_5.z, 0.0f, 1.0f))), 1.0f);
        }
    }
    var dNormalX_0 : vec3<f32> = dpdx(normal_5);
    var dNormalY_0 : vec3<f32> = dpdy(normal_5);
    var roughness_2 : f32 = sqrt(min(1.0f, roughness_1 * roughness_1 + min(2.0f * (0.25f * (dot(dNormalX_0, dNormalX_0) + dot(dNormalY_0, dNormalY_0))), 0.18000000715255737f)));
    output_1.baseColour_0 = vec4<f32>(albedo_1, occlusion_0);
    var transmission_0 : f32;
    if(foliage_0)
    {
        transmission_0 = saturate(6.0f * (diffuse_0.y - diffuse_0.x) / max(diffuse_0.y, 0.00100000004749745f));
    }
    else
    {
        transmission_0 = 0.0f;
    }
    output_1.normal_3 = EncodeGBufferNormal_0(normal_5, transmission_0);
    var _S90 : bool = (push_0.material_0.z) > 0.0f;
    if(maskedFixture_0)
    {
        emits_0 = FixtureEmits_0(_S48.diffuseUv_3, u32(- push_0.material_0.x - 1.0f), u32(push_0.material_0.y));
    }
    else
    {
        emits_0 = _S90;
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
        phase_1 = EncodeEmissiveStrength_0(push_0.material_0.z);
    }
    else
    {
        if(porous_0)
        {
            groundTile_0 = true;
        }
        else
        {
            groundTile_0 = mappedLeaf_0;
        }
        if(groundTile_0)
        {
            phase_1 = 0.2800000011920929f;
        }
        else
        {
            phase_1 = 0.5f;
        }
    }
    var specular_1 : f32;
    if((push_0.normal0_0.w) > 0.5f)
    {
        var shadingModel_2 : i32 = (shadingModel_1 | (i32(32)));
        if(authoredTerrain_0)
        {
            phase_1 = 0.2800000011920929f;
        }
        else
        {
            phase_1 = 0.0f;
        }
        if(authoredTerrain_0)
        {
            grainWeight_0 = roughness_2;
        }
        else
        {
            grainWeight_0 = 1.0f;
        }
        specular_1 = phase_1;
        roughness_1 = grainWeight_0;
        shadingModel_1 = shadingModel_2;
    }
    else
    {
        specular_1 = phase_1;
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
        output_1.baseColour_0[i32(3)] = output_1.baseColour_0[i32(3)] * _S48.fade_1;
        var _S91 : vec3<f32> = output_1.normal_3.xyz * _S71;
        output_1.normal_3.x = _S91.x;
        output_1.normal_3.y = _S91.y;
        output_1.normal_3.z = _S91.z;
        var _S92 : vec3<f32> = output_1.material_2.xyz * _S71;
        output_1.material_2.x = _S92.x;
        output_1.material_2.y = _S92.y;
        output_1.material_2.z = _S92.z;
    }
    output_1.baked_0 = vec4<f32>(baked_1, 1.0f);
    return output_1;
}

