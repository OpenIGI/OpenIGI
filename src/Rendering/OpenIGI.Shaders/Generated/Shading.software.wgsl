@binding(0) @group(0) var uBaseColour_0 : texture_2d<f32>;

@binding(2) @group(0) var uMaterial_0 : texture_2d<f32>;

@binding(3) @group(0) var uBaked_0 : texture_2d<f32>;

@binding(4) @group(0) var uDepth_0 : texture_depth_2d;

struct _MatrixStorage_float4x4_ColMajorstd140_0
{
    @align(16) data_0 : array<vec4<f32>, i32(4)>,
};

struct _Array_std140_matrixx3Cfloatx2C4x2C4x3E4_0
{
    @align(16) data_1 : array<_MatrixStorage_float4x4_ColMajorstd140_0, i32(4)>,
};

struct FlashlightParams_std140_0
{
    @align(16) position_0 : vec4<f32>,
    @align(16) axis_0 : vec4<f32>,
    @align(16) up_0 : vec4<f32>,
    @align(16) colour_0 : vec4<f32>,
    @align(16) cone_0 : vec4<f32>,
    @align(16) control_0 : vec4<f32>,
};

struct Gi_std140_0
{
    @align(16) unproject_0 : vec4<f32>,
    @align(16) probeOrigin_0 : vec4<f32>,
    @align(16) probeInvCount_0 : vec4<f32>,
    @align(16) probeMisc_0 : vec4<f32>,
    @align(16) probeSky_0 : vec4<f32>,
    @align(16) camera_0 : vec4<f32>,
    @align(16) giParams_0 : vec4<f32>,
    @align(16) viewToWorld_0 : _MatrixStorage_float4x4_ColMajorstd140_0,
    @align(16) cascadeSplits_0 : vec4<f32>,
    @align(16) shadowConfig_0 : vec4<f32>,
    @align(16) cascadeMatrix_0 : _Array_std140_matrixx3Cfloatx2C4x2C4x3E4_0,
    @align(16) wetness0_0 : vec4<f32>,
    @align(16) wetness1_0 : vec4<f32>,
    @align(16) shelterMap0_0 : vec4<f32>,
    @align(16) shelterMap1_0 : vec4<f32>,
    @align(16) shelterMap2_0 : vec4<f32>,
    @align(16) fog_0 : vec4<f32>,
    @align(16) flashlight_0 : FlashlightParams_std140_0,
    @align(16) snow0_0 : vec4<f32>,
    @align(16) snow1_0 : vec4<f32>,
    @align(16) snow2_0 : vec4<f32>,
    @align(16) snow3_0 : vec4<f32>,
    @align(16) snow4_0 : vec4<f32>,
};

@binding(13) @group(0) var<uniform> gi_0 : Gi_std140_0;
struct Light_std140_0
{
    @align(16) sunDirectionModel_0 : vec4<f32>,
    @align(16) sunColourScale_0 : vec4<f32>,
    @align(16) ambient_0 : vec4<f32>,
    @align(16) sky_0 : vec4<f32>,
    @align(16) moon_0 : vec4<f32>,
    @align(16) stars_0 : vec4<f32>,
};

@binding(0) @group(3) var<uniform> light_0 : Light_std140_0;
@binding(32) @group(0) var uFogVolume_0 : texture_3d<f32>;

@binding(33) @group(0) var uFogVolumeSampler_0 : sampler;

@binding(20) @group(0) var uSkyView_0 : texture_2d<f32>;

@binding(21) @group(0) var uSkyViewSampler_0 : sampler;

@binding(22) @group(0) var uTransmittanceLut_0 : texture_2d<f32>;

@binding(23) @group(0) var uTransmittanceLutSampler_0 : sampler;

@binding(1) @group(0) var uNormal_0 : texture_2d<f32>;

@binding(18) @group(0) var uOcclusion_0 : texture_2d<f32>;

@binding(19) @group(0) var uOcclusionSampler_0 : sampler;

@binding(14) @group(0) var uScreenGi_0 : texture_2d<f32>;

@binding(15) @group(0) var uScreenGiSampler_0 : sampler;

@binding(36) @group(0) var uFlashlightShadow_0 : texture_2d<f32>;

@binding(39) @group(0) var uNearShelter_0 : texture_2d<f32>;

@binding(34) @group(0) var uShelterMap_0 : texture_2d<f32>;

@binding(38) @group(0) var uSnowPrints_0 : texture_2d<f32>;

@binding(26) @group(0) var uSunShadow_0 : texture_2d<f32>;

@binding(27) @group(0) var uSunShadowSampler_0 : sampler;

@binding(16) @group(0) var uShadowMap_0 : texture_depth_2d_array;

@binding(17) @group(0) var uShadowMapSampler_0 : sampler_comparison;

struct Lamps_std140_0
{
    @align(16) control_1 : vec4<f32>,
    @align(16) source_0 : vec4<f32>,
    @align(16) positionRadius_0 : array<vec4<f32>, i32(160)>,
    @align(16) colourIntensity_0 : array<vec4<f32>, i32(160)>,
    @align(16) direction_0 : array<vec4<f32>, i32(160)>,
    @align(16) rect_0 : array<vec4<f32>, i32(160)>,
};

@binding(28) @group(0) var<uniform> lamps_0 : Lamps_std140_0;
@binding(29) @group(0) var uLampVisibility_0 : texture_2d<f32>;

@binding(37) @group(0) var<storage, read> uLampGrid_0 : array<u32>;

@binding(5) @group(0) var uProbeRed_0 : texture_3d<f32>;

@binding(6) @group(0) var uProbeRedSampler_0 : sampler;

@binding(7) @group(0) var uProbeGreen_0 : texture_3d<f32>;

@binding(8) @group(0) var uProbeGreenSampler_0 : sampler;

@binding(9) @group(0) var uProbeBlue_0 : texture_3d<f32>;

@binding(10) @group(0) var uProbeBlueSampler_0 : sampler;

@binding(11) @group(0) var uProbeDistance_0 : texture_3d<f32>;

@binding(12) @group(0) var uProbeDistanceSampler_0 : sampler;

@binding(24) @group(0) var uSkyIrradiance_0 : texture_2d<f32>;

fn rsqrt_0( x_0 : f32) -> f32
{
    return 1.0f / sqrt(x_0);
}

var<private> kRippleOffset_0 : array<vec2<f32>, i32(4)> = array<vec2<f32>, i32(4)>( vec2<f32>(0.0f, 0.0f), vec2<f32>(0.43000000715255737f, 0.70999997854232788f), vec2<f32>(0.79000002145767212f, 0.23999999463558197f), vec2<f32>(0.17000000178813934f, 0.46000000834465027f) );
var<private> kShadowDisc_0 : array<vec2<f32>, i32(12)> = array<vec2<f32>, i32(12)>( vec2<f32>(-0.32600000500679016f, -0.40599998831748962f), vec2<f32>(-0.8399999737739563f, -0.07400000095367432f), vec2<f32>(-0.69599997997283936f, 0.45699998736381531f), vec2<f32>(-0.20299999415874481f, 0.62099999189376831f), vec2<f32>(0.96200001239776611f, -0.19499999284744263f), vec2<f32>(0.47299998998641968f, -0.47999998927116394f), vec2<f32>(0.51899999380111694f, 0.76700001955032349f), vec2<f32>(0.18500000238418579f, -0.89300000667572021f), vec2<f32>(0.50700002908706665f, 0.06400000303983688f), vec2<f32>(0.89600002765655518f, 0.41200000047683716f), vec2<f32>(-0.32199999690055847f, -0.93300002813339233f), vec2<f32>(-0.79199999570846558f, -0.59799998998641968f) );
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

struct FullscreenVaryings_0
{
    @builtin(position) position_1 : vec4<f32>,
    @location(0) uv_0 : vec2<f32>,
};

fn FullscreenTriangle_0( vertexIndex_0 : u32) -> FullscreenVaryings_0
{
    var output_0 : FullscreenVaryings_0;
    var _S2 : f32 = f32((((vertexIndex_0 << (u32(1)))) & (u32(2))));
    var _S3 : f32 = f32((vertexIndex_0 & (u32(2))));
    output_0.uv_0 = vec2<f32>(_S2, _S3);
    output_0.position_1 = vec4<f32>(_S2 * 2.0f - 1.0f, OpenIgiClipY_0(1.0f - _S3 * 2.0f), 0.0f, 1.0f);
    return output_0;
}

@vertex
fn vertexMain(@builtin(vertex_index) index_0 : u32) -> FullscreenVaryings_0
{
    return FullscreenTriangle_0(index_0);
}

fn LoadGBuffer_0( image_0 : texture_2d<f32>,  position_2 : vec4<f32>) -> vec4<f32>
{
    var _S4 : vec3<i32> = vec3<i32>(vec2<i32>(position_2.xy), i32(0));
    return (textureLoad((image_0), ((_S4)).xy, ((_S4)).z));
}

fn LoadGBuffer_1( image_1 : texture_depth_2d,  position_3 : vec4<f32>) -> vec4<f32>
{
    var _S5 : vec3<i32> = vec3<i32>(vec2<i32>(position_3.xy), i32(0));
    return vec4<f32>((textureLoad((image_1), ((_S5)).xy, ((_S5)).z)), 0.0f, 0.0f, 0.0f);
}

fn DecodeEmissiveStrength_0( material_0 : vec4<f32>) -> f32
{
    var packed_0 : f32 = material_0.y * 255.0f - 128.0f;
    var _S6 : f32;
    if(packed_0 > 0.5f)
    {
        _S6 = packed_0 / 16.0f;
    }
    else
    {
        _S6 = 1.0f;
    }
    return _S6;
}

fn ApplyFog_0( colour_1 : vec3<f32>,  uv_1 : vec2<f32>,  viewZ_0 : f32) -> vec3<f32>
{
    if((gi_0.fog_0.z) <= 0.0f)
    {
        return colour_1;
    }
    var fog_1 : vec4<f32> = (textureSampleLevel((uFogVolume_0), (uFogVolumeSampler_0), (vec3<f32>(uv_1, clamp((log2(max(viewZ_0 * gi_0.fog_0.x + gi_0.fog_0.y, 9.99999997475242708e-07f)) * gi_0.fog_0.z - 1.0f) * gi_0.fog_0.w, 0.0f, 1.0f))), (0.0f)));
    return colour_1 * vec3<f32>(fog_1.w) + fog_1.xyz;
}

fn SkyViewUv_0( worldDir_0 : vec3<f32>,  viewHeight_0 : f32) -> vec2<f32>
{
    var beta_0 : f32 = acos(clamp(sqrt(max(0.0f, viewHeight_0 * viewHeight_0 - 4.04496e+07f)) / viewHeight_0, -1.0f, 1.0f));
    var zenithHorizonAngle_0 : f32 = 3.14159274101257324f - beta_0;
    var viewZenithAngle_0 : f32 = acos(clamp(worldDir_0.z, -1.0f, 1.0f));
    var v_0 : f32;
    if(viewZenithAngle_0 < zenithHorizonAngle_0)
    {
        v_0 = (1.0f - sqrt(max(0.0f, 1.0f - viewZenithAngle_0 / zenithHorizonAngle_0))) * 0.5f;
    }
    else
    {
        v_0 = sqrt(max(0.0f, (viewZenithAngle_0 - zenithHorizonAngle_0) / max(beta_0, 9.99999997475242708e-07f))) * 0.5f + 0.5f;
    }
    var azimuth_0 : f32 = atan2(worldDir_0.y, worldDir_0.x);
    var azimuth_1 : f32;
    if(azimuth_0 < 0.0f)
    {
        azimuth_1 = azimuth_0 + 6.28318548202514648f;
    }
    else
    {
        azimuth_1 = azimuth_0;
    }
    return vec2<f32>(azimuth_1 / 6.28318548202514648f, v_0);
}

fn SkyViewHeldAboveHorizon_0( uv_2 : vec2<f32>,  rows_0 : f32) -> vec2<f32>
{
    var _S7 : vec2<f32> = uv_2;
    _S7[i32(1)] = min(uv_2.y, (floor(rows_0 * 0.5f) - 1.0f) / max(rows_0 - 1.0f, 1.0f));
    return _S7;
}

fn SkyViewInset_0( uv_3 : vec2<f32>,  size_0 : vec2<f32>) -> vec2<f32>
{
    return uv_3 * ((size_0 - vec2<f32>(1.0f)) / size_0) + vec2<f32>(0.5f) / size_0;
}

fn SampleSkyViewUv_0( skyView_0 : texture_2d<f32>,  skyViewSampler_0 : sampler,  uv_4 : vec2<f32>) -> vec3<f32>
{
    var width_0 : u32;
    var height_0 : u32;
    {var dim = textureDimensions((skyView_0));((width_0)) = dim.x;((height_0)) = dim.y;};
    return (textureSampleLevel((skyView_0), (skyViewSampler_0), (SkyViewInset_0(uv_4, vec2<f32>(f32(width_0), f32(height_0)))), (0.0f))).xyz;
}

fn SampleSkyBackground_0( skyView_1 : texture_2d<f32>,  skyViewSampler_1 : sampler,  worldDir_1 : vec3<f32>,  viewHeight_1 : f32) -> vec3<f32>
{
    var width_1 : u32;
    var height_1 : u32;
    {var dim = textureDimensions((skyView_1));((width_1)) = dim.x;((height_1)) = dim.y;};
    return SampleSkyViewUv_0(skyView_1, skyViewSampler_1, SkyViewHeldAboveHorizon_0(SkyViewUv_0(worldDir_1, viewHeight_1), f32(height_1)));
}

fn SunDisc_0( worldRay_0 : vec3<f32>,  sunDirection_0 : vec3<f32>,  illuminance_0 : vec3<f32>,  pixelAngle_0 : f32) -> vec3<f32>
{
    var cosine_0 : f32 = dot(worldRay_0, sunDirection_0);
    var _S8 : bool;
    if(cosine_0 <= 0.99900001287460327f)
    {
        _S8 = true;
    }
    else
    {
        _S8 = (sunDirection_0.z) <= -0.01999999955296516f;
    }
    if(_S8)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var angle_0 : f32 = acos(saturate(cosine_0));
    var _S9 : f32 = max(0.00467999977990985f, pixelAngle_0);
    var _S10 : f32 = pixelAngle_0 * 0.5f;
    var cover_0 : f32 = 1.0f - smoothstep(_S9 - _S10, _S9 + _S10, angle_0);
    if(cover_0 <= 0.0f)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var r_0 : f32 = saturate(angle_0 / _S9);
    return min(illuminance_0 / vec3<f32>(max(6.28318548202514648f * (1.0f - cos(_S9)), 9.99999993922529029e-09f)), vec3<f32>(4000.0f, 4000.0f, 4000.0f)) * vec3<f32>(((0.40000000596046448f + 0.60000002384185791f * sqrt(max(1.0f - r_0 * r_0, 0.0f))) * cover_0));
}

fn RayIntersectSphere_0( origin_0 : vec3<f32>,  direction_1 : vec3<f32>,  radius_0 : f32) -> vec2<f32>
{
    var a_0 : f32 = dot(direction_1, direction_1);
    var b_0 : f32 = 2.0f * dot(origin_0, direction_1);
    var discriminant_0 : f32 = b_0 * b_0 - 4.0f * a_0 * (dot(origin_0, origin_0) - radius_0 * radius_0);
    if(discriminant_0 < 0.0f)
    {
        return vec2<f32>(-1.0f, -1.0f);
    }
    var root_0 : f32 = sqrt(discriminant_0);
    var _S11 : f32 = - b_0;
    var _S12 : f32 = 2.0f * a_0;
    return vec2<f32>((_S11 - root_0) / _S12, (_S11 + root_0) / _S12);
}

fn TransmittanceParamsToUv_0( viewHeight_2 : f32,  viewZenithCos_0 : f32) -> vec2<f32>
{
    var horizon_0 : f32 = sqrt(7.668e+05f);
    var _S13 : f32 = viewHeight_2 * viewHeight_2;
    var rho_0 : f32 = sqrt(max(0.0f, _S13 - 4.04496e+07f));
    var dMin_0 : f32 = 6420.0f - viewHeight_2;
    return vec2<f32>((max(0.0f, - viewHeight_2 * viewZenithCos_0 + sqrt(max(0.0f, _S13 * (viewZenithCos_0 * viewZenithCos_0 - 1.0f) + 4.12164e+07f))) - dMin_0) / (rho_0 + horizon_0 - dMin_0), rho_0 / horizon_0);
}

fn DecodeTransmittance_0( t_0 : vec3<f32>) -> vec3<f32>
{
    return t_0 * t_0;
}

fn SunTransmittance_0( sunDir_0 : vec3<f32>,  viewHeightKm_0 : f32) -> vec3<f32>
{
    var ground_0 : vec2<f32> = RayIntersectSphere_0(vec3<f32>(0.0f, 0.0f, viewHeightKm_0), sunDir_0, 6360.0f);
    var _S14 : bool;
    if((ground_0.x) > 0.0f)
    {
        _S14 = true;
    }
    else
    {
        _S14 = (ground_0.y) > 0.0f;
    }
    if(_S14)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    return DecodeTransmittance_0((textureSampleLevel((uTransmittanceLut_0), (uTransmittanceLutSampler_0), (TransmittanceParamsToUv_0(viewHeightKm_0, sunDir_0.z)), (0.0f))).xyz);
}

fn NightCelestial_0( worldDir_2 : vec3<f32>,  moonDir_0 : vec3<f32>) -> vec3<f32>
{
    var meridian_0 : vec3<f32> = moonDir_0 - vec3<f32>(dot(moonDir_0, vec3<f32>(0.0f, 0.62000000476837158f, 0.7850000262260437f))) * vec3<f32>(0.0f, 0.62000000476837158f, 0.7850000262260437f);
    var meridianLength_0 : f32 = length(meridian_0);
    var axisX_0 : vec3<f32>;
    if(meridianLength_0 > 0.00009999999747379f)
    {
        axisX_0 = meridian_0 / vec3<f32>(meridianLength_0);
    }
    else
    {
        axisX_0 = vec3<f32>(1.0f, 0.0f, 0.0f);
    }
    return vec3<f32>(dot(worldDir_2, axisX_0), dot(worldDir_2, cross(vec3<f32>(0.0f, 0.62000000476837158f, 0.7850000262260437f), axisX_0)), dot(worldDir_2, vec3<f32>(0.0f, 0.62000000476837158f, 0.7850000262260437f)));
}

fn NightCubeFace_0( d_0 : vec3<f32>,  uv_5 : ptr<function, vec2<f32>>) -> u32
{
    var a_1 : vec3<f32> = abs(d_0);
    var _S15 : f32 = a_1.x;
    var _S16 : f32 = a_1.y;
    var _S17 : bool;
    if(_S15 >= _S16)
    {
        _S17 = _S15 >= (a_1.z);
    }
    else
    {
        _S17 = false;
    }
    var _S18 : u32;
    if(_S17)
    {
        (*uv_5) = d_0.yz / vec2<f32>(_S15);
        if((d_0.x) > 0.0f)
        {
            _S18 = u32(0);
        }
        else
        {
            _S18 = u32(1);
        }
        return _S18;
    }
    var _S19 : f32 = a_1.z;
    if(_S16 >= _S19)
    {
        (*uv_5) = d_0.xz / vec2<f32>(_S16);
        if((d_0.y) > 0.0f)
        {
            _S18 = u32(2);
        }
        else
        {
            _S18 = u32(3);
        }
        return _S18;
    }
    (*uv_5) = d_0.xy / vec2<f32>(_S19);
    if((d_0.z) > 0.0f)
    {
        _S18 = u32(4);
    }
    else
    {
        _S18 = u32(5);
    }
    return _S18;
}

fn NightPcg3_0( v_1 : vec3<u32>) -> vec3<u32>
{
    var _S20 : vec3<u32> = v_1 * vec3<u32>(u32(1664525)) + vec3<u32>(u32(1013904223));
    var _S21 : vec3<u32> = _S20;
    _S21[i32(0)] = _S21[i32(0)] + _S20.y * _S20.z;
    _S21[i32(1)] = _S21[i32(1)] + _S21.z * _S21.x;
    _S21[i32(2)] = _S21[i32(2)] + _S21.x * _S21.y;
    var _S22 : vec3<u32> = (_S21 ^ (((_S21 >> (vec3<u32>(u32(16)))))));
    _S21 = _S22;
    _S21[i32(0)] = _S21[i32(0)] + _S22.y * _S22.z;
    _S21[i32(1)] = _S21[i32(1)] + _S21.z * _S21.x;
    _S21[i32(2)] = _S21[i32(2)] + _S21.x * _S21.y;
    return _S21;
}

fn NightHash3_0( cell_0 : vec3<u32>) -> vec3<f32>
{
    return vec3<f32>(NightPcg3_0(cell_0)) * vec3<f32>(2.32830643653869629e-10f);
}

fn NightCubeDirection_0( face_0 : u32,  uv_6 : vec2<f32>) -> vec3<f32>
{
    var d_1 : vec3<f32>;
    if(face_0 == u32(0))
    {
        d_1 = vec3<f32>(1.0f, uv_6.x, uv_6.y);
    }
    else
    {
        if(face_0 == u32(1))
        {
            d_1 = vec3<f32>(-1.0f, uv_6.x, uv_6.y);
        }
        else
        {
            if(face_0 == u32(2))
            {
                d_1 = vec3<f32>(uv_6.x, 1.0f, uv_6.y);
            }
            else
            {
                if(face_0 == u32(3))
                {
                    d_1 = vec3<f32>(uv_6.x, -1.0f, uv_6.y);
                }
                else
                {
                    if(face_0 == u32(4))
                    {
                        d_1 = vec3<f32>(uv_6.x, uv_6.y, 1.0f);
                    }
                    else
                    {
                        d_1 = vec3<f32>(uv_6.x, uv_6.y, -1.0f);
                    }
                }
            }
        }
    }
    return normalize(d_1);
}

fn NightStarColour_0( t_1 : f32) -> vec3<f32>
{
    if(t_1 < 0.18000000715255737f)
    {
        return vec3<f32>(0.72000002861022949f, 0.81999999284744263f, 1.0f);
    }
    if(t_1 < 0.62000000476837158f)
    {
        return vec3<f32>(0.94999998807907104f, 0.95999997854232788f, 1.0f);
    }
    if(t_1 < 0.86000001430511475f)
    {
        return vec3<f32>(1.0f, 0.92000001668930054f, 0.75999999046325684f);
    }
    return vec3<f32>(1.0f, 0.75999999046325684f, 0.51999998092651367f);
}

fn NightStarLayer_0( celestial_0 : vec3<f32>,  cellsPerFace_0 : f32,  density_0 : f32,  seed_0 : u32,  pixelAngle_1 : f32,  seconds_0 : f32,  scintillation_0 : f32) -> vec3<f32>
{
    var uv_7 : vec2<f32>;
    var face_1 : u32 = NightCubeFace_0(celestial_0, &(uv_7));
    var _S23 : vec2<f32> = vec2<f32>(0.5f);
    var _S24 : vec2<f32> = vec2<f32>(cellsPerFace_0);
    var cell_1 : vec2<f32> = floor((uv_7 * _S23 + _S23) * _S24);
    var key_0 : vec3<u32> = vec3<u32>(u32(cell_1.x), u32(cell_1.y), face_1 * u32(7919) + seed_0);
    var h_0 : vec3<f32> = NightHash3_0(key_0);
    if((h_0.z) > density_0)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var h2_0 : vec3<f32> = NightHash3_0(key_0 + vec3<u32>(u32(101), u32(211), u32(307)));
    var angle_1 : f32 = length(celestial_0 - NightCubeDirection_0(face_1, ((cell_1 + vec2<f32>(0.25f) + _S23 * h_0.xy) / _S24 - _S23) * vec2<f32>(2.0f)));
    var _S25 : f32 = max(pixelAngle_1 * 0.60000002384185791f, 0.00000999999974738f);
    var _S26 : f32 = h2_0.z;
    return NightStarColour_0(_S26) * vec3<f32>(((0.01499999966472387f + 0.98500001430511475f * pow(h2_0.x, 12.0f)) * (1.0f + scintillation_0 * 0.44999998807907104f * sin(seconds_0 * (2.0f + 6.0f * h2_0.y) + _S26 * 60.0f)) * exp(- (angle_1 * angle_1) / (2.0f * _S25 * _S25))));
}

fn NightValueNoise_0( p_0 : vec3<f32>) -> f32
{
    var i_0 : vec3<f32> = floor(p_0);
    var f_0 : vec3<f32> = p_0 - i_0;
    var f_1 : vec3<f32> = f_0 * f_0 * (vec3<f32>(3.0f) - vec3<f32>(2.0f) * f_0);
    var _S27 : vec3<u32> = vec3<u32>(vec3<i32>(i_0) + vec3<i32>(i32(4096), i32(4096), i32(4096)));
    var _S28 : f32 = f_1.x;
    var _S29 : f32 = f_1.y;
    return mix(mix(mix(NightHash3_0(_S27).x, NightHash3_0(_S27 + vec3<u32>(u32(1), u32(0), u32(0))).x, _S28), mix(NightHash3_0(_S27 + vec3<u32>(u32(0), u32(1), u32(0))).x, NightHash3_0(_S27 + vec3<u32>(u32(1), u32(1), u32(0))).x, _S28), _S29), mix(mix(NightHash3_0(_S27 + vec3<u32>(u32(0), u32(0), u32(1))).x, NightHash3_0(_S27 + vec3<u32>(u32(1), u32(0), u32(1))).x, _S28), mix(NightHash3_0(_S27 + vec3<u32>(u32(0), u32(1), u32(1))).x, NightHash3_0(_S27 + vec3<u32>(u32(1), u32(1), u32(1))).x, _S28), _S29), f_1.z);
}

fn NightSkySources_0( worldDir_3 : vec3<f32>,  moonDir_1 : vec3<f32>,  moonRadiance_0 : f32,  starRadiance_0 : f32,  cover_1 : f32,  seconds_1 : f32,  pixelAngle_2 : f32,  transmittance_0 : vec3<f32>) -> vec3<f32>
{
    const sources_0 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    var clear_0 : f32 = saturate(1.0f - cover_1);
    var _S30 : bool;
    if(starRadiance_0 > 0.0f)
    {
        _S30 = clear_0 > 0.0f;
    }
    else
    {
        _S30 = false;
    }
    var sources_1 : vec3<f32>;
    if(_S30)
    {
        var celestial_1 : vec3<f32> = NightCelestial_0(worldDir_3, moonDir_1);
        var scintillation_1 : f32 = 0.34999999403953552f + 0.64999997615814209f * saturate(1.0f - worldDir_3.z * 2.5f);
        var bandDistance_0 : f32 = dot(celestial_1, normalize(vec3<f32>(0.46000000834465027f, -0.51999998092651367f, 0.72000002861022949f)));
        sources_1 = (NightStarLayer_0(celestial_1, 55.0f, 0.5f, u32(17), pixelAngle_2, seconds_1, scintillation_1) + vec3<f32>(0.11999999731779099f) * NightStarLayer_0(celestial_1, 150.0f, 0.30000001192092896f, u32(131), pixelAngle_2, seconds_1, scintillation_1) + vec3<f32>((exp(- (bandDistance_0 * bandDistance_0) / 0.02419999986886978f) * saturate((0.55000001192092896f * NightValueNoise_0(celestial_1 * vec3<f32>(9.0f)) + 0.44999998807907104f * NightValueNoise_0(celestial_1 * vec3<f32>(23.0f))) * 1.29999995231628418f - 0.25f) * (1.0f - 0.60000002384185791f * smoothstep(0.34999999403953552f, 0.75f, NightValueNoise_0(celestial_1 * vec3<f32>(14.0f) + vec3<f32>(3.09999990463256836f, 7.69999980926513672f, 1.29999995231628418f)))) * 0.01200000010430813f)) * vec3<f32>(0.85000002384185791f, 0.89999997615814209f, 1.0f)) * vec3<f32>(starRadiance_0) * vec3<f32>((clear_0 * clear_0));
    }
    else
    {
        sources_1 = sources_0;
    }
    if(moonRadiance_0 > 0.0f)
    {
        var cosAngle_0 : f32 = dot(worldDir_3, moonDir_1);
        var angle_2 : f32 = sqrt(max(2.0f - 2.0f * cosAngle_0, 0.0f));
        var _S31 : f32 = max(pixelAngle_2, 0.00052499998128042f);
        var disc_0 : f32 = 1.0f - smoothstep(0.01049999985843897f - _S31, 0.01049999985843897f + _S31, angle_2);
        if(disc_0 > 0.0f)
        {
            var r_1 : f32 = saturate(angle_2 / 0.01049999985843897f);
            sources_1 = sources_1 + vec3<f32>(1.0f, 0.98000001907348633f, 0.93999999761581421f) * vec3<f32>((moonRadiance_0 * disc_0 * (0.62000000476837158f + 0.37999999523162842f * sqrt(max(1.0f - r_1 * r_1, 0.0f))) * (1.0f - 0.2800000011920929f * smoothstep(0.44999998807907104f, 0.80000001192092896f, NightValueNoise_0((worldDir_3 - moonDir_1) / vec3<f32>(0.01049999985843897f) * vec3<f32>(1.60000002384185791f) + vec3<f32>(11.0f, 5.0f, 2.0f)))) * saturate(1.0f - cover_1 * 1.5f)));
        }
        var _S32 : f32 = saturate(cosAngle_0);
        sources_1 = sources_1 + vec3<f32>(0.81999999284744263f, 0.87999999523162842f, 1.0f) * vec3<f32>(moonRadiance_0) * vec3<f32>((pow(_S32, 6000.0f) * 0.00600000005215406f * clear_0 + pow(_S32, 180.0f) * 0.00030000001424924f + pow(_S32, 18.0f) * 0.00060000002849847f * cover_1));
    }
    return sources_1 * transmittance_0;
}

fn DecodeShadingModel_0( material_1 : vec4<f32>) -> i32
{
    return (i32(material_1.w * 255.0f + 0.5f) & (i32(15)));
}

fn ViewPositionOf_0( uv_8 : vec2<f32>,  depth_0 : f32) -> vec3<f32>
{
    var near_0 : f32 = gi_0.unproject_0.z;
    var far_0 : f32 = gi_0.unproject_0.w;
    var viewZ_1 : f32 = 2.0f * near_0 * far_0 / (far_0 + near_0 - (1.0f - 2.0f * depth_0) * (far_0 - near_0));
    var ndc_0 : vec2<f32> = uv_8 * vec2<f32>(2.0f) - vec2<f32>(1.0f);
    return vec3<f32>(ndc_0.x * viewZ_1 / gi_0.unproject_0.x, - ndc_0.y * viewZ_1 / gi_0.unproject_0.y, viewZ_1);
}

fn DecodeGBufferNormal_0( packed_1 : vec4<f32>) -> vec3<f32>
{
    return normalize(packed_1.xyz * vec3<f32>(2.0f) - vec3<f32>(1.0f));
}

fn FlashlightShadowAt_0( position_4 : vec4<f32>) -> f32
{
    if((gi_0.flashlight_0.control_0.x) <= 0.5f)
    {
        return 1.0f;
    }
    var _S33 : vec3<i32> = vec3<i32>(vec2<i32>(position_4.xy), i32(0));
    return saturate((textureLoad((uFlashlightShadow_0), ((_S33)).xy, ((_S33)).z)).x);
}

fn DecodeMatte_0( material_2 : vec4<f32>) -> bool
{
    return ((i32(material_2.w * 255.0f + 0.5f) & (i32(16)))) != i32(0);
}

struct SnowParams_0
{
     camera_1 : vec2<f32>,
     amount_0 : f32,
     depth_1 : f32,
     lean_0 : vec2<f32>,
     sparkle_0 : f32,
};

fn Snowfall_0() -> SnowParams_0
{
    var s_0 : SnowParams_0;
    s_0.camera_1 = gi_0.camera_0.xy;
    s_0.amount_0 = max(gi_0.snow0_0.x, 0.0f);
    s_0.depth_1 = max(gi_0.snow0_0.y, 0.0f);
    s_0.lean_0 = gi_0.snow0_0.zw;
    s_0.sparkle_0 = max(gi_0.snow1_0.x, 0.0f);
    return s_0;
}

struct ShelterMap_0
{
     origin_1 : vec2<f32>,
     invCell_0 : f32,
     lowestZ_0 : f32,
     scale_0 : f32,
     headroom_0 : f32,
     reach_0 : f32,
     size_1 : vec2<f32>,
     present_0 : f32,
};

fn Roofs_0() -> ShelterMap_0
{
    var m_0 : ShelterMap_0;
    m_0.origin_1 = gi_0.shelterMap0_0.xy;
    m_0.invCell_0 = gi_0.shelterMap0_0.z;
    m_0.lowestZ_0 = gi_0.shelterMap0_0.w;
    m_0.scale_0 = gi_0.shelterMap1_0.x;
    m_0.headroom_0 = gi_0.shelterMap1_0.y;
    m_0.reach_0 = gi_0.shelterMap1_0.z;
    m_0.size_1 = gi_0.shelterMap2_0.xy;
    m_0.present_0 = gi_0.wetness1_0.w;
    return m_0;
}

fn NearRoofs_0() -> ShelterMap_0
{
    var m_1 : ShelterMap_0 = Roofs_0();
    m_1.origin_1 = gi_0.snow3_0.xy;
    m_1.invCell_0 = gi_0.snow3_0.z;
    m_1.lowestZ_0 = gi_0.snow3_0.w;
    m_1.scale_0 = gi_0.snow1_0.z;
    m_1.size_1 = vec2<f32>(gi_0.snow1_0.w, gi_0.snow1_0.w);
    var _S34 : bool;
    if((m_1.present_0) > 0.5f)
    {
        _S34 = (gi_0.snow1_0.w) > 0.0f;
    }
    else
    {
        _S34 = false;
    }
    var _S35 : f32;
    if(_S34)
    {
        _S35 = 1.0f;
    }
    else
    {
        _S35 = 0.0f;
    }
    m_1.present_0 = _S35;
    return m_1;
}

struct WetParams_0
{
     camera_2 : vec2<f32>,
     amount_1 : f32,
     coverage_0 : f32,
     puddleSize_0 : f32,
     rippleStrength_0 : f32,
     rippleSize_0 : f32,
     windStrength_0 : f32,
     seconds_2 : f32,
};

fn SnowLattice_0( s_1 : SnowParams_0) -> WetParams_0
{
    var w_0 : WetParams_0;
    w_0.camera_2 = s_1.camera_1;
    w_0.amount_1 = 0.0f;
    w_0.coverage_0 = 0.0f;
    w_0.puddleSize_0 = 1.0f;
    w_0.rippleStrength_0 = 0.0f;
    w_0.rippleSize_0 = 1.0f;
    w_0.windStrength_0 = 0.0f;
    w_0.seconds_2 = 0.0f;
    return w_0;
}

fn WetRotate_0( v_2 : vec2<f32>,  rotation_0 : vec2<f32>) -> vec2<f32>
{
    var _S36 : f32 = rotation_0.x;
    var _S37 : f32 = v_2.x;
    var _S38 : f32 = rotation_0.y;
    var _S39 : f32 = v_2.y;
    return vec2<f32>(_S36 * _S37 - _S38 * _S39, _S38 * _S37 + _S36 * _S39);
}

struct WetGrid_0
{
     uv_9 : vec2<f32>,
     base_0 : vec2<f32>,
};

fn WetGridAt_0( w_1 : WetParams_0,  relative_0 : vec3<f32>,  size_2 : f32,  rotation_1 : vec2<f32>) -> WetGrid_0
{
    var _S40 : vec2<f32> = vec2<f32>(size_2);
    var camera_3 : vec2<f32> = WetRotate_0(w_1.camera_2, rotation_1) / _S40;
    var cell_2 : vec2<f32> = floor(camera_3);
    var grid_0 : WetGrid_0;
    grid_0.uv_9 = WetRotate_0(relative_0.xy, rotation_1) / _S40 + (camera_3 - cell_2);
    grid_0.base_0 = cell_2;
    return grid_0;
}

fn WetHash_0( cell_3 : vec2<f32>) -> f32
{
    var _S41 : vec2<u32> = vec2<u32>(vec2<i32>(cell_3) + vec2<i32>(i32(1048576)));
    var h_1 : u32 = ((_S41.x * u32(73856093)) ^ ((_S41.y * u32(19349663))));
    var h_2 : u32 = ((h_1 ^ (((h_1 >> (u32(13))))))) * u32(1540483477);
    return f32((((h_2 ^ (((h_2 >> (u32(15))))))) & (u32(16777215)))) * 5.96046518808179826e-08f;
}

fn WetNoise_0( p_1 : vec2<f32>,  base_1 : vec2<f32>) -> f32
{
    var cell_4 : vec2<f32> = floor(p_1);
    var f_2 : vec2<f32> = p_1 - cell_4;
    var f_3 : vec2<f32> = f_2 * f_2 * (vec2<f32>(3.0f) - vec2<f32>(2.0f) * f_2);
    var cell_5 : vec2<f32> = cell_4 + base_1;
    var _S42 : f32 = f_3.x;
    return mix(mix(WetHash_0(cell_5), WetHash_0(cell_5 + vec2<f32>(1.0f, 0.0f)), _S42), mix(WetHash_0(cell_5 + vec2<f32>(0.0f, 1.0f)), WetHash_0(cell_5 + vec2<f32>(1.0f, 1.0f)), _S42), f_3.y);
}

fn SnowNoise_0( s_2 : SnowParams_0,  relative_1 : vec3<f32>,  size_3 : f32,  rotation_2 : vec2<f32>) -> f32
{
    var grid_1 : WetGrid_0 = WetGridAt_0(SnowLattice_0(s_2), relative_1, size_3, rotation_2);
    return WetNoise_0(grid_1.uv_9, grid_1.base_0);
}

fn WetGridAt_1( w_2 : WetParams_0,  relative_2 : vec3<f32>,  size_4 : f32) -> WetGrid_0
{
    return WetGridAt_0(w_2, relative_2, size_4, vec2<f32>(1.0f, 0.0f));
}

fn SnowBreakup_0( s_3 : SnowParams_0,  relative_3 : vec3<f32>) -> f32
{
    var fine_0 : f32 = SnowNoise_0(s_3, relative_3, 0.37000000476837158f, vec2<f32>(0.80000001192092896f, 0.60000002384185791f));
    var coarse_0 : WetGrid_0 = WetGridAt_1(SnowLattice_0(s_3), relative_3, 1.60000002384185791f);
    var fineShare_0 : f32 = mix(0.69999998807907104f, 0.2800000011920929f, saturate(s_3.amount_0));
    return saturate(WetNoise_0(coarse_0.uv_9 + vec2<f32>(((fine_0 - 0.5f) * 0.44999998807907104f)), coarse_0.base_0) * (1.0f - fineShare_0) + fine_0 * fineShare_0);
}

fn ShelterTexel_0( m_2 : ShelterMap_0,  worldXY_0 : vec2<f32>) -> vec2<i32>
{
    return vec2<i32>(floor((worldXY_0 - m_2.origin_1) * vec2<f32>(m_2.invCell_0)));
}

fn ShelterSurface_0( m_3 : ShelterMap_0,  texel_0 : vec4<f32>) -> f32
{
    var packed_2 : f32 = floor(texel_0.z * 255.0f + 0.5f) + floor(texel_0.y * 255.0f + 0.5f) * 256.0f;
    var _S43 : f32;
    if(packed_2 < 0.5f)
    {
        _S43 = -1.00000001504746622e+30f;
    }
    else
    {
        _S43 = m_3.lowestZ_0 + (packed_2 - 1.0f) * m_3.scale_0;
    }
    return _S43;
}

fn ShelterCovers_0( m_4 : ShelterMap_0,  surfaceZ_0 : f32,  worldZ_0 : f32) -> bool
{
    var _S44 : bool;
    if(surfaceZ_0 > (worldZ_0 + m_4.headroom_0))
    {
        _S44 = surfaceZ_0 < (worldZ_0 + m_4.reach_0);
    }
    else
    {
        _S44 = false;
    }
    return _S44;
}

fn UnderNearShelter_0( m_5 : ShelterMap_0,  relative_4 : vec3<f32>) -> bool
{
    var _S45 : vec3<i32> = vec3<i32>(ShelterTexel_0(m_5, relative_4.xy + gi_0.camera_0.xy), i32(0));
    return ShelterCovers_0(m_5, ShelterSurface_0(m_5, (textureLoad((uNearShelter_0), ((_S45)).xy, ((_S45)).z))), relative_4.z + gi_0.camera_0.z);
}

fn ShelterHolds_0( m_6 : ShelterMap_0,  texel_1 : vec2<i32>) -> bool
{
    var _S46 : bool;
    if((m_6.present_0) > 0.5f)
    {
        _S46 = (texel_1.x) >= i32(0);
    }
    else
    {
        _S46 = false;
    }
    if(_S46)
    {
        _S46 = (texel_1.y) >= i32(0);
    }
    else
    {
        _S46 = false;
    }
    if(_S46)
    {
        _S46 = (texel_1.x) < i32(m_6.size_1.x);
    }
    else
    {
        _S46 = false;
    }
    if(_S46)
    {
        _S46 = (texel_1.y) < i32(m_6.size_1.y);
    }
    else
    {
        _S46 = false;
    }
    return _S46;
}

fn UnderShelter_0( relative_5 : vec3<f32>) -> bool
{
    var m_7 : ShelterMap_0 = Roofs_0();
    var at_0 : vec2<i32> = ShelterTexel_0(m_7, relative_5.xy + gi_0.camera_0.xy);
    if(!ShelterHolds_0(m_7, at_0))
    {
        return false;
    }
    var _S47 : vec3<i32> = vec3<i32>(at_0, i32(0));
    return ShelterCovers_0(m_7, ShelterSurface_0(m_7, (textureLoad((uShelterMap_0), ((_S47)).xy, ((_S47)).z))), relative_5.z + gi_0.camera_0.z);
}

fn SnowShelter_0( s_4 : SnowParams_0,  relative_6 : vec3<f32>,  normal_0 : vec3<f32>) -> f32
{
    var near_1 : ShelterMap_0 = NearRoofs_0();
    var m_8 : ShelterMap_0 = Roofs_0();
    var fine_1 : bool;
    var m_9 : ShelterMap_0;
    if((near_1.present_0) > 0.5f)
    {
        var local_0 : vec2<f32> = (relative_6.xy + gi_0.camera_0.xy - near_1.origin_1) * vec2<f32>(near_1.invCell_0);
        var _S48 : vec2<f32> = vec2<f32>(2.0f);
        if((all((local_0 > _S48))))
        {
            fine_1 = (all((local_0 < (near_1.size_1 - _S48))));
        }
        else
        {
            fine_1 = false;
        }
        if(fine_1)
        {
            m_9 = near_1;
        }
        else
        {
            m_9 = m_8;
        }
    }
    else
    {
        m_9 = m_8;
        fine_1 = false;
    }
    var cell_6 : f32 = 1.0f / max(m_9.invCell_0, 0.00009999999747379f);
    var at_1 : vec3<f32> = relative_6 + vec3<f32>(normal_0.xy * vec2<f32>(0.75f), 0.0f);
    var _S49 : vec2<f32> = vec2<f32>(0.5f);
    var _S50 : vec2<f32> = vec2<f32>(cell_6);
    var g_0 : vec2<f32> = (at_1.xy + (vec2<f32>(SnowBreakup_0(s_4, at_1), SnowBreakup_0(s_4, at_1.yxz)) - _S49) * _S50 + gi_0.camera_0.xy - m_9.origin_1) * vec2<f32>(m_9.invCell_0) - _S49;
    var low_0 : vec2<f32> = floor(g_0);
    var f_4 : vec2<f32> = g_0 - low_0;
    var middle_0 : vec2<f32> = (low_0 + _S49) * _S50 + m_9.origin_1 - gi_0.camera_0.xy;
    var a_2 : f32;
    var b_1 : f32;
    var c_0 : f32;
    var d_2 : f32;
    if(fine_1)
    {
        var _S51 : f32 = at_1.z;
        if(UnderNearShelter_0(m_9, vec3<f32>(middle_0, _S51)))
        {
            a_2 = 1.0f;
        }
        else
        {
            a_2 = 0.0f;
        }
        if(UnderNearShelter_0(m_9, vec3<f32>(middle_0 + vec2<f32>(cell_6, 0.0f), _S51)))
        {
            b_1 = 1.0f;
        }
        else
        {
            b_1 = 0.0f;
        }
        if(UnderNearShelter_0(m_9, vec3<f32>(middle_0 + vec2<f32>(0.0f, cell_6), _S51)))
        {
            c_0 = 1.0f;
        }
        else
        {
            c_0 = 0.0f;
        }
        if(UnderNearShelter_0(m_9, vec3<f32>(middle_0 + vec2<f32>(cell_6, cell_6), _S51)))
        {
            d_2 = 1.0f;
        }
        else
        {
            d_2 = 0.0f;
        }
    }
    else
    {
        var _S52 : f32 = at_1.z;
        if(UnderShelter_0(vec3<f32>(middle_0, _S52)))
        {
            a_2 = 1.0f;
        }
        else
        {
            a_2 = 0.0f;
        }
        if(UnderShelter_0(vec3<f32>(middle_0 + vec2<f32>(cell_6, 0.0f), _S52)))
        {
            b_1 = 1.0f;
        }
        else
        {
            b_1 = 0.0f;
        }
        if(UnderShelter_0(vec3<f32>(middle_0 + vec2<f32>(0.0f, cell_6), _S52)))
        {
            c_0 = 1.0f;
        }
        else
        {
            c_0 = 0.0f;
        }
        if(UnderShelter_0(vec3<f32>(middle_0 + vec2<f32>(cell_6, cell_6), _S52)))
        {
            d_2 = 1.0f;
        }
        else
        {
            d_2 = 0.0f;
        }
    }
    var _S53 : f32 = f_4.x;
    return mix(mix(a_2, b_1, _S53), mix(c_0, d_2, _S53), f_4.y);
}

fn SnowStepBuried_0( relative_7 : vec3<f32>,  normal_1 : vec3<f32>,  depth_2 : f32) -> f32
{
    var _S54 : bool;
    if(depth_2 <= 0.00499999988824129f)
    {
        _S54 = true;
    }
    else
    {
        _S54 = (normal_1.z) > 0.69999998807907104f;
    }
    if(_S54)
    {
        return 0.0f;
    }
    var _S55 : vec2<f32> = normal_1.xy;
    var across_0 : f32 = length(_S55);
    if(across_0 < 0.34999999403953552f)
    {
        return 0.0f;
    }
    var _S56 : vec2<f32> = _S55 / vec2<f32>(across_0);
    var width_2 : u32;
    var height_2 : u32;
    {var dim = textureDimensions((uBaseColour_0));((width_2)) = dim.x;((height_2)) = dim.y;};
    var _S57 : mat4x4<f32> = mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)]);
    var _S58 : mat3x3<f32> = transpose(mat3x3<f32>(_S57[i32(0)].xyz, _S57[i32(1)].xyz, _S57[i32(2)].xyz));
    var _S59 : f32 = max(depth_2, 0.03999999910593033f);
    var ground_1 : f32 = -1.00000001504746622e+30f;
    var i_1 : i32 = i32(1);
    for(;;)
    {
        if(i_1 <= i32(4))
        {
        }
        else
        {
            break;
        }
        var reach_1 : f32 = _S59 * 0.75f * f32(i_1);
        var view_0 : vec3<f32> = (((relative_7 + vec3<f32>(_S56 * vec2<f32>(reach_1), 0.0f)) * (_S58)));
        var _S60 : f32 = view_0.z;
        if(_S60 <= (gi_0.unproject_0.z))
        {
            i_1 = i_1 + i32(1);
            continue;
        }
        var _S61 : vec2<f32> = vec2<f32>(0.5f);
        var uv_10 : vec2<f32> = vec2<f32>(view_0.x * gi_0.unproject_0.x, - view_0.y * gi_0.unproject_0.y) / vec2<f32>(_S60) * _S61 + _S61;
        if((any((uv_10 <= vec2<f32>(0.0f)))))
        {
            _S54 = true;
        }
        else
        {
            _S54 = (any((uv_10 >= vec2<f32>(1.0f))));
        }
        if(_S54)
        {
            i_1 = i_1 + i32(1);
            continue;
        }
        var _S62 : vec3<i32> = vec3<i32>(vec2<i32>(uv_10 * vec2<f32>(f32(width_2), f32(height_2))), i32(0));
        var hit_0 : vec3<f32> = (((vec4<f32>(ViewPositionOf_0(uv_10, (textureLoad((uDepth_0), ((_S62)).xy, ((_S62)).z))), 1.0f)) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz;
        var _S63 : bool;
        if((DecodeGBufferNormal_0((textureLoad((uNormal_0), ((_S62)).xy, ((_S62)).z))).z) > 0.69999998807907104f)
        {
            _S63 = (hit_0.z) <= (relative_7.z + 0.00499999988824129f);
        }
        else
        {
            _S63 = false;
        }
        var _S64 : bool;
        if(_S63)
        {
            _S64 = (length(hit_0.xy - relative_7.xy)) < (reach_1 * 2.0f + 0.05000000074505806f);
        }
        else
        {
            _S64 = false;
        }
        var ground_2 : f32;
        if(_S64)
        {
            ground_2 = max(ground_1, hit_0.z);
        }
        else
        {
            ground_2 = ground_1;
        }
        ground_1 = ground_2;
        i_1 = i_1 + i32(1);
    }
    return saturate((ground_1 + depth_2 - relative_7.z) / max(depth_2 * 0.30000001192092896f, 0.00499999988824129f));
}

fn SnowUp_0( s_5 : SnowParams_0) -> vec3<f32>
{
    return vec3<f32>(s_5.lean_0, 1.0f);
}

fn SnowBuried_0( s_6 : SnowParams_0) -> f32
{
    return saturate((s_6.amount_0 - 1.0f) / 0.60000002384185791f);
}

fn SnowCover_0( s_7 : SnowParams_0,  relative_8 : vec3<f32>,  normal_2 : vec3<f32>) -> f32
{
    if((s_7.amount_0) <= 0.0f)
    {
        return 0.0f;
    }
    var facing_0 : f32 = dot(normal_2, SnowUp_0(s_7));
    return max(saturate(((saturate(facing_0) - (1.0f - s_7.amount_0)) * 2.5f - SnowBreakup_0(s_7, relative_8) * 3.0f) * mix(2.0f, 10.0f, saturate(s_7.amount_0)) + 0.5f) * saturate(facing_0 * 7.5f) * mix(0.44999998807907104f, 1.0f, saturate(s_7.amount_0 * 1.20000004768371582f)), SnowBuried_0(s_7) * saturate((facing_0 - 0.44999998807907104f) * 4.0f));
}

fn SnowBuriedNormal_0( s_8 : SnowParams_0,  normal_3 : vec3<f32>,  cover_2 : f32) -> vec3<f32>
{
    return normalize(mix(normal_3, vec3<f32>(0.0f, 0.0f, 1.0f), vec3<f32>((SnowBuried_0(s_8) * cover_2 * saturate((normal_3.z - 0.44999998807907104f) * 4.0f)))));
}

fn SnowNormal_0( s_9 : SnowParams_0,  relative_9 : vec3<f32>,  normal_4 : vec3<f32>) -> vec3<f32>
{
    var here_0 : f32 = SnowNoise_0(s_9, relative_9, 0.2199999988079071f, vec2<f32>(0.80000001192092896f, 0.60000002384185791f));
    return normalize(normal_4 + vec3<f32>((vec2<f32>(0) - vec2<f32>(SnowNoise_0(s_9, relative_9 + vec3<f32>(0.05000000074505806f, 0.0f, 0.0f), 0.2199999988079071f, vec2<f32>(0.80000001192092896f, 0.60000002384185791f)) - here_0, SnowNoise_0(s_9, relative_9 + vec3<f32>(0.0f, 0.05000000074505806f, 0.0f), 0.2199999988079071f, vec2<f32>(0.80000001192092896f, 0.60000002384185791f)) - here_0) * vec2<f32>(0.60000002384185791f)), 0.0f));
}

fn SnowTrackTexel_0( cell_7 : vec2<i32>) -> vec4<f32>
{
    var size_5 : i32 = i32(gi_0.snow2_0.w);
    var local_1 : vec2<i32> = cell_7 - vec2<i32>(gi_0.snow2_0.xy);
    var _S65 : bool;
    if((any((local_1 < vec2<i32>(i32(0))))))
    {
        _S65 = true;
    }
    else
    {
        _S65 = (any((local_1 >= vec2<i32>(size_5))));
    }
    if(_S65)
    {
        return vec4<f32>(0.0f, 0.0f, 0.0f, 0.0f);
    }
    var _S66 : vec2<i32> = vec2<i32>(size_5);
    var _S67 : vec2<i32> = cell_7 % _S66;
    var at_2 : vec2<i32> = (_S67 + _S66) % _S66;
    var _S68 : vec3<i32> = vec3<i32>(at_2, i32(0));
    return (textureLoad((uSnowPrints_0), ((_S68)).xy, ((_S68)).z));
}

fn SnowTrackGate_0( surface_0 : f32,  z_0 : f32) -> f32
{
    var above_0 : f32 = z_0 - surface_0;
    var reach_2 : f32;
    if((gi_0.snow4_0.x) > 0.0f)
    {
        reach_2 = gi_0.snow0_0.y + 0.10000000149011612f;
    }
    else
    {
        reach_2 = 0.0f;
    }
    var off_0 : f32;
    if(above_0 < 0.0f)
    {
        off_0 = - above_0;
    }
    else
    {
        off_0 = max(above_0 - reach_2, 0.0f);
    }
    return saturate(2.0f - off_0 * 2.5f);
}

fn SnowTrackHeight_0( world_0 : vec2<f32>,  z_1 : f32,  share_0 : vec2<f32>) -> f32
{
    var g_1 : vec2<f32> = world_0 / vec2<f32>(gi_0.snow2_0.z) - vec2<f32>(0.5f);
    var _S69 : vec2<i32> = vec2<i32>(floor(g_1));
    var f_5 : vec2<f32> = g_1 - vec2<f32>(_S69);
    var a_3 : vec4<f32> = SnowTrackTexel_0(_S69);
    var b_2 : vec4<f32> = SnowTrackTexel_0(_S69 + vec2<i32>(i32(1), i32(0)));
    var d_3 : vec4<f32> = SnowTrackTexel_0(_S69 + vec2<i32>(i32(0), i32(1)));
    var e_0 : vec4<f32> = SnowTrackTexel_0(_S69 + vec2<i32>(i32(1), i32(1)));
    var surfaces_0 : vec4<f32> = vec4<f32>(a_3.y, b_2.y, d_3.y, e_0.y) * vec4<f32>(8.0f) + vec4<f32>(a_3.z, b_2.z, d_3.z, e_0.z) + vec4<f32>(gi_0.snow1_0.y);
    var heights_0 : vec4<f32> = clamp(vec4<f32>(a_3.x, b_2.x, d_3.x, e_0.x), vec4<f32>(- share_0.x), vec4<f32>((1000.0f * share_0.y))) * (vec4<f32>(a_3.w, b_2.w, d_3.w, e_0.w) * vec4<f32>(SnowTrackGate_0(surfaces_0.x, z_1), SnowTrackGate_0(surfaces_0.y, z_1), SnowTrackGate_0(surfaces_0.z, z_1), SnowTrackGate_0(surfaces_0.w, z_1)));
    var _S70 : f32 = f_5.x;
    return mix(mix(heights_0.x, heights_0.y, _S70), mix(heights_0.z, heights_0.w, _S70), f_5.y);
}

fn SnowTrackSmooth_0( world_1 : vec2<f32>,  z_2 : f32,  share_1 : vec2<f32>,  slope_0 : ptr<function, vec2<f32>>) -> f32
{
    var g_2 : vec2<f32> = world_1 / vec2<f32>(gi_0.snow2_0.z) - vec2<f32>(0.5f);
    var _S71 : vec2<i32> = vec2<i32>(floor(g_2));
    var f_6 : vec2<f32> = g_2 - vec2<f32>(_S71);
    var r_2 : vec2<f32> = vec2<f32>(1.0f) - f_6;
    var _S72 : f32 = r_2.x;
    var _S73 : f32 = f_6.x;
    var _S74 : f32 = 3.0f * _S73;
    var _S75 : f32 = _S74 * _S73;
    var _S76 : vec4<f32> = vec4<f32>(6.0f);
    var _S77 : vec4<f32> = vec4<f32>(_S72 * _S72 * _S72, _S75 * _S73 - 6.0f * _S73 * _S73 + 4.0f, -3.0f * _S73 * _S73 * _S73 + _S75 + _S74 + 1.0f, _S73 * _S73 * _S73) / _S76;
    var _S78 : f32 = r_2.y;
    var _S79 : f32 = f_6.y;
    var _S80 : f32 = 3.0f * _S79;
    var _S81 : f32 = _S80 * _S79;
    var _S82 : vec4<f32> = vec4<f32>(_S78 * _S78 * _S78, _S81 * _S79 - 6.0f * _S79 * _S79 + 4.0f, -3.0f * _S79 * _S79 * _S79 + _S81 + _S80 + 1.0f, _S79 * _S79 * _S79) / _S76;
    var _S83 : vec4<f32> = vec4<f32>(-0.5f * _S72 * _S72, 1.5f * _S73 * _S73 - 2.0f * _S73, -1.5f * _S73 * _S73 + _S73 + 0.5f, 0.5f * _S73 * _S73);
    var _S84 : vec4<f32> = vec4<f32>(-0.5f * _S78 * _S78, 1.5f * _S79 * _S79 - 2.0f * _S79, -1.5f * _S79 * _S79 + _S79 + 0.5f, 0.5f * _S79 * _S79);
    var rise_0 : vec2<f32> = vec2<f32>(0.0f, 0.0f);
    var j_0 : i32 = i32(0);
    var h_3 : f32 = 0.0f;
    for(;;)
    {
        if(j_0 < i32(4))
        {
        }
        else
        {
            break;
        }
        var row_0 : vec4<f32>;
        var i_2 : i32 = i32(0);
        for(;;)
        {
            if(i_2 < i32(4))
            {
            }
            else
            {
                break;
            }
            var t_2 : vec4<f32> = SnowTrackTexel_0(_S71 + vec2<i32>(i_2 - i32(1), j_0 - i32(1)));
            row_0[i_2] = clamp(t_2.x, - share_1.x, 1000.0f * share_1.y) * t_2.w * SnowTrackGate_0(t_2.y * 8.0f + t_2.z + gi_0.snow1_0.y, z_2);
            i_2 = i_2 + i32(1);
        }
        var h_4 : f32 = h_3 + dot(_S77, row_0) * _S82[j_0];
        rise_0[i32(0)] = rise_0[i32(0)] + dot(_S83, row_0) * _S82[j_0];
        rise_0[i32(1)] = rise_0[i32(1)] + dot(_S77, row_0) * _S84[j_0];
        j_0 = j_0 + i32(1);
        h_3 = h_4;
    }
    (*slope_0) = rise_0 / vec2<f32>(gi_0.snow2_0.z);
    return h_3;
}

fn TrackAll_0() -> vec2<f32>
{
    return vec2<f32>(100.0f, 1.0f);
}

struct SnowTrackShade_0
{
     normal_5 : vec3<f32>,
     hollow_0 : f32,
     sun_0 : f32,
};

fn SnowTracks_0( relative_10 : vec3<f32>,  normal_6 : vec3<f32>,  cover_3 : f32,  toSun_0 : vec3<f32>) -> SnowTrackShade_0
{
    var shade_0 : SnowTrackShade_0;
    shade_0.normal_5 = normal_6;
    shade_0.hollow_0 = 0.0f;
    shade_0.sun_0 = 1.0f;
    var _S85 : bool;
    if((gi_0.snow2_0.w) <= 0.0f)
    {
        _S85 = true;
    }
    else
    {
        _S85 = cover_3 <= 0.00999999977648258f;
    }
    if(_S85)
    {
        _S85 = true;
    }
    else
    {
        _S85 = (normal_6.z) < 0.60000002384185791f;
    }
    if(_S85)
    {
        return shade_0;
    }
    var world_2 : vec3<f32> = relative_10 + gi_0.camera_0.xyz;
    var cell_8 : f32 = gi_0.snow2_0.z;
    var built_0 : bool = (gi_0.snow4_0.x) > 0.0f;
    var _S86 : vec2<f32> = world_2.xy;
    var fromWhole_0 : vec2<f32> = abs(_S86 - gi_0.snow4_0.yz);
    var whole_0 : f32;
    if(built_0)
    {
        whole_0 = saturate((gi_0.snow4_0.w - max(fromWhole_0.x, fromWhole_0.y)) / 2.0f);
    }
    else
    {
        whole_0 = 0.0f;
    }
    var _S87 : f32 = 1.0f - whole_0;
    var _S88 : f32 = 0.11999999731779099f * _S87;
    var lit_0 : f32;
    if(built_0)
    {
        lit_0 = 0.0f;
    }
    else
    {
        lit_0 = 1.0f;
    }
    var shaded_0 : vec2<f32> = vec2<f32>(_S88, lit_0);
    var _S89 : f32 = world_2.z;
    var h_5 : f32 = SnowTrackHeight_0(_S86, _S89, shaded_0);
    var at_3 : vec2<f32>;
    var i_3 : i32;
    if(h_5 < -0.0020000000949949f)
    {
        var ray_0 : vec3<f32> = normalize(relative_10);
        var _S90 : vec2<f32> = ray_0.xy / vec2<f32>(max(- ray_0.z, 0.25f));
        var _S91 : f32 = - h_5;
        at_3 = _S86;
        lit_0 = 0.0f;
        var lastGap_0 : f32 = _S91;
        i_3 = i32(0);
        for(;;)
        {
            if(i_3 < i32(24))
            {
            }
            else
            {
                break;
            }
            var next_0 : vec2<f32> = at_3 + _S90 * vec2<f32>(0.0058333333581686f);
            var nextDepth_0 : f32 = lit_0 + 0.0058333333581686f;
            var nextH_0 : f32 = SnowTrackHeight_0(next_0, _S89, shaded_0);
            var gap_0 : f32 = - nextH_0 - nextDepth_0;
            if(gap_0 <= 0.0f)
            {
                var above_1 : vec2<f32> = at_3;
                var next_1 : vec2<f32> = next_0;
                var aboveDepth_0 : f32 = lit_0;
                var nextDepth_1 : f32 = nextDepth_0;
                var gap_1 : f32 = gap_0;
                var k_0 : i32 = i32(0);
                for(;;)
                {
                    if(k_0 < i32(5))
                    {
                    }
                    else
                    {
                        break;
                    }
                    var middle_1 : vec2<f32> = (above_1 + next_1) * vec2<f32>(0.5f);
                    var middleDepth_0 : f32 = (aboveDepth_0 + nextDepth_1) * 0.5f;
                    var _S92 : f32 = SnowTrackHeight_0(middle_1, _S89, shaded_0);
                    var middleGap_0 : f32 = - _S92 - middleDepth_0;
                    if(middleGap_0 > 0.0f)
                    {
                        above_1 = middle_1;
                        aboveDepth_0 = middleDepth_0;
                        lastGap_0 = middleGap_0;
                    }
                    else
                    {
                        next_1 = middle_1;
                        nextDepth_1 = middleDepth_0;
                        gap_1 = middleGap_0;
                    }
                    k_0 = k_0 + i32(1);
                }
                at_3 = mix(above_1, next_1, vec2<f32>((lastGap_0 / max(lastGap_0 - gap_1, 0.00000999999974738f))));
                break;
            }
            var _S93 : i32 = i_3 + i32(1);
            at_3 = next_0;
            lit_0 = nextDepth_0;
            lastGap_0 = gap_0;
            i_3 = _S93;
        }
    }
    else
    {
        at_3 = _S86;
    }
    var slope_1 : vec2<f32>;
    var _S94 : f32 = SnowTrackSmooth_0(at_3, _S89, shaded_0, &(slope_1));
    var _S95 : vec2<f32> = TrackAll_0();
    var unused_0 : vec2<f32>;
    var h_6 : f32 = SnowTrackSmooth_0(at_3, _S89, _S95, &(unused_0));
    if((all(((abs(slope_1)) < vec2<f32>(0.00009999999747379f)))))
    {
        _S85 = (abs(h_6)) < 0.00009999999747379f;
    }
    else
    {
        _S85 = false;
    }
    if(_S85)
    {
        return shade_0;
    }
    shade_0.normal_5 = normalize(mix(normal_6, normalize(normal_6 + vec3<f32>((vec2<f32>(0) - slope_1), 0.0f)), vec3<f32>(cover_3)));
    var _S96 : f32 = - h_6;
    shade_0.hollow_0 = saturate(_S96 / max(0.10000000149011612f, gi_0.snow0_0.y * 0.60000002384185791f)) * cover_3;
    var _S97 : f32 = toSun_0.z;
    if(_S97 > 0.01999999955296516f)
    {
        _S85 = h_6 < -0.00400000018998981f;
    }
    else
    {
        _S85 = false;
    }
    if(_S85)
    {
        _S85 = whole_0 < 1.0f;
    }
    else
    {
        _S85 = false;
    }
    if(_S85)
    {
        var _S98 : vec2<f32> = toSun_0.xy;
        var _S99 : f32 = max(length(_S98), 0.00009999999747379f);
        var _S100 : vec2<f32> = _S98 / vec2<f32>(_S99);
        var _S101 : f32 = _S97 / _S99;
        var _S102 : f32 = max(cell_8 * 1.5f, _S96 * 0.34999999403953552f);
        lit_0 = 1.0f;
        i_3 = i32(1);
        for(;;)
        {
            if(i_3 <= i32(6))
            {
            }
            else
            {
                break;
            }
            var run_0 : f32 = f32(i_3) * _S102;
            var wall_0 : f32 = SnowTrackHeight_0(at_3 + _S100 * vec2<f32>(run_0), _S89, _S95);
            var _S103 : f32 = min(lit_0, saturate((h_6 + _S101 * run_0 - wall_0) / (0.00999999977648258f + run_0 * 0.03999999910593033f) + 0.5f));
            var _S104 : i32 = i_3 + i32(1);
            lit_0 = _S103;
            i_3 = _S104;
        }
        shade_0.sun_0 = mix(1.0f, mix(0.5f, 1.0f, lit_0), cover_3 * _S87);
    }
    return shade_0;
}

fn FlashlightOn_0( f_7 : ptr<function, FlashlightParams_std140_0>) -> bool
{
    return ((*f_7).position_0.w) > 0.0f;
}

fn FlashlightCookie_0( f_8 : ptr<function, FlashlightParams_std140_0>,  direction_2 : vec3<f32>) -> f32
{
    var _S105 : vec3<f32> = (*f_8).axis_0.xyz;
    var c_1 : f32 = dot(_S105, direction_2);
    var _S106 : bool;
    if(c_1 <= ((*f_8).axis_0.w))
    {
        _S106 = true;
    }
    else
    {
        _S106 = c_1 <= 0.0f;
    }
    if(_S106)
    {
        return 0.0f;
    }
    var r_3 : f32 = sqrt(max(1.0f - c_1 * c_1, 0.0f)) / c_1 / max((*f_8).cone_0.x, 0.00009999999747379f);
    var inner_0 : f32 = (*f_8).cone_0.y;
    var hot_0 : f32 = exp(- (r_3 * r_3 / max(0.30000001192092896f * inner_0 * inner_0, 0.00009999999747379f)));
    var body_0 : f32 = 1.0f - smoothstep(inner_0, 1.0f, r_3);
    var _S107 : f32 = r_3 - 0.86000001430511475f;
    var ring_0 : f32 = exp(- (_S107 * _S107 / 0.00400000018998981f));
    var spill_0 : f32 = (1.0f - smoothstep(1.0f, (*f_8).cone_0.z, r_3)) * (*f_8).cone_0.w;
    var side_0 : vec3<f32> = cross((*f_8).up_0.xyz, _S105);
    var sideLength_0 : f32 = length(side_0);
    var across_1 : vec3<f32>;
    if(sideLength_0 > 0.00009999999747379f)
    {
        across_1 = side_0 / vec3<f32>(sideLength_0);
    }
    else
    {
        across_1 = vec3<f32>(1.0f, 0.0f, 0.0f);
    }
    var around_0 : f32 = atan2(dot(direction_2, cross(_S105, across_1)), dot(direction_2, across_1) + 9.99999997475242708e-07f);
    return max((0.55000001192092896f * hot_0 + 0.44999998807907104f * body_0 + 0.07000000029802322f * ring_0) * (1.0f + 0.04500000178813934f * r_3 * sin(5.0f * around_0 + 1.29999995231628418f) + 0.02999999932944775f * sin(33.0f * r_3 + 2.0f * around_0)) + spill_0, 0.0f);
}

fn FlashlightIrradiance_0( f_9 : ptr<function, FlashlightParams_std140_0>,  viewPos_0 : vec3<f32>,  thrown_0 : bool,  toLight_0 : ptr<function, vec3<f32>>,  distance_0 : ptr<function, f32>) -> vec3<f32>
{
    var _S108 : vec4<f32> = (*f_9).position_0;
    var fromLens_0 : vec3<f32> = viewPos_0 - (*f_9).position_0.xyz;
    var distanceSq_0 : f32 = dot(fromLens_0, fromLens_0);
    var _S109 : f32 = sqrt(max(distanceSq_0, 9.99999993922529029e-09f));
    (*distance_0) = _S109;
    (*toLight_0) = (vec3<f32>(0) - fromLens_0) / vec3<f32>(_S109);
    var range_0 : f32 = _S108.w;
    var _S110 : bool;
    if(range_0 <= 0.0f)
    {
        _S110 = true;
    }
    else
    {
        _S110 = (*distance_0) >= range_0;
    }
    if(_S110)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var _S111 : f32 = FlashlightCookie_0(&((*f_9)), (vec3<f32>(0) - (*toLight_0)));
    if(_S111 <= 0.0f)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var ratio_0 : f32 = distanceSq_0 / (range_0 * range_0);
    var window_0 : f32 = saturate(1.0f - ratio_0 * ratio_0);
    var window_1 : f32 = window_0 * window_0;
    if(thrown_0)
    {
        _S110 = (*distance_0) > 5.0f;
    }
    else
    {
        _S110 = false;
    }
    var carry_0 : f32;
    if(_S110)
    {
        carry_0 = pow((*distance_0) / 5.0f, (*f_9).control_0.z);
    }
    else
    {
        carry_0 = 1.0f;
    }
    return (*f_9).colour_0.xyz * vec3<f32>((_S111 * window_1 * carry_0 / max(distanceSq_0, (*f_9).colour_0.w)));
}

fn FlashlightReaching_0( viewPos_1 : vec3<f32>,  normal_7 : vec3<f32>,  position_5 : vec4<f32>,  lightDir_0 : ptr<function, vec3<f32>>) -> vec3<f32>
{
    (*lightDir_0) = vec3<f32>(0.0f, 0.0f, 1.0f);
    var _S112 : FlashlightParams_std140_0 = gi_0.flashlight_0;
    var _S113 : bool = FlashlightOn_0(&(_S112));
    if(!_S113)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var _S114 : FlashlightParams_std140_0 = gi_0.flashlight_0;
    var toLightView_0 : vec3<f32>;
    var distance_1 : f32;
    var _S115 : vec3<f32> = FlashlightIrradiance_0(&(_S114), viewPos_1, true, &(toLightView_0), &(distance_1));
    const _S116 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    if((all((_S115 <= _S116))))
    {
        return _S116;
    }
    var _S117 : vec3<f32> = normalize((((vec4<f32>(toLightView_0, 0.0f)) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz);
    (*lightDir_0) = _S117;
    if((dot(normal_7, _S117)) <= 0.0f)
    {
        return _S116;
    }
    return _S115 * vec3<f32>(FlashlightShadowAt_0(position_5));
}

fn ShadowNoise_0( pixel_0 : vec2<f32>) -> f32
{
    return fract(52.98291778564453125f * fract(dot(pixel_0, vec2<f32>(0.06711056083440781f, 0.00583714991807938f))));
}

fn PcfShadow_0( cascade_0 : i32,  uv_11 : vec3<f32>,  radiusTexels_0 : f32,  pixel_1 : vec2<f32>) -> f32
{
    var texel_2 : f32 = gi_0.shadowConfig_0.w;
    var y_1 : i32;
    var sum_0 : f32;
    if(radiusTexels_0 <= 1.5f)
    {
        y_1 = i32(-1);
        sum_0 = 0.0f;
        for(;;)
        {
            if(y_1 <= i32(1))
            {
            }
            else
            {
                break;
            }
            var x_1 : i32 = i32(-1);
            for(;;)
            {
                if(x_1 <= i32(1))
                {
                }
                else
                {
                    break;
                }
                var _S118 : vec3<f32> = vec3<f32>(uv_11.xy + vec2<f32>(f32(x_1), f32(y_1)) * vec2<f32>(texel_2), f32(cascade_0));
                var sum_1 : f32 = sum_0 + (textureSampleCompareLevel((uShadowMap_0), (uShadowMapSampler_0), ((_S118)).xy, i32(((_S118)).z), (uv_11.z)));
                x_1 = x_1 + i32(1);
                sum_0 = sum_1;
            }
            y_1 = y_1 + i32(1);
        }
        return sum_0 / 9.0f;
    }
    var angle_3 : f32 = ShadowNoise_0(pixel_1) * 6.28318548202514648f;
    var _S119 : f32 = sin(angle_3);
    var _S120 : f32 = cos(angle_3);
    var _S121 : f32 = radiusTexels_0 * texel_2;
    y_1 = i32(0);
    sum_0 = 0.0f;
    for(;;)
    {
        if(y_1 < i32(12))
        {
        }
        else
        {
            break;
        }
        var _S122 : f32 = kShadowDisc_0[y_1].x;
        var _S123 : f32 = kShadowDisc_0[y_1].y;
        var _S124 : vec3<f32> = vec3<f32>(uv_11.xy + vec2<f32>(_S122 * _S120 - _S123 * _S119, _S122 * _S119 + _S123 * _S120) * vec2<f32>(_S121), f32(cascade_0));
        var sum_2 : f32 = sum_0 + (textureSampleCompareLevel((uShadowMap_0), (uShadowMapSampler_0), ((_S124)).xy, i32(((_S124)).z), (uv_11.z)));
        y_1 = y_1 + i32(1);
        sum_0 = sum_2;
    }
    return sum_0 / 12.0f;
}

fn CascadeVisibility_0( i_4 : i32,  base_2 : vec3<f32>,  worldNormal_0 : vec3<f32>,  radiusTexels_1 : f32,  pixel_2 : vec2<f32>,  inside_0 : ptr<function, bool>) -> f32
{
    var _S125 : mat4x4<f32> = mat4x4<f32>(gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(0)][i32(0)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(1)][i32(0)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(2)][i32(0)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(3)][i32(0)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(0)][i32(1)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(1)][i32(1)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(2)][i32(1)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(3)][i32(1)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(0)][i32(2)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(1)][i32(2)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(2)][i32(2)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(3)][i32(2)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(0)][i32(3)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(1)][i32(3)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(2)][i32(3)], gi_0.cascadeMatrix_0.data_1[i_4].data_0[i32(3)][i32(3)]);
    var texel_3 : f32 = 2.0f * gi_0.shadowConfig_0.w / max(length(vec3<f32>(_S125[i32(0)][i32(0)], _S125[i32(1)][i32(0)], _S125[i32(2)][i32(0)])), 9.99999997475242708e-07f);
    var depthRange_0 : f32 = 2.0f / max(length(vec3<f32>(_S125[i32(0)][i32(2)], _S125[i32(1)][i32(2)], _S125[i32(2)][i32(2)])), 9.99999997475242708e-07f);
    var clip_0 : vec4<f32> = (((vec4<f32>(base_2 + worldNormal_0 * vec3<f32>((gi_0.shadowConfig_0.z * texel_3)), 1.0f)) * (_S125)));
    var ndc_1 : vec3<f32> = clip_0.xyz / vec3<f32>(clip_0.w);
    var _S126 : bool = (all(((abs(ndc_1.xy)) <= vec2<f32>(1.0f, 1.0f))));
    (*inside_0) = _S126;
    if(!_S126)
    {
        return 1.0f;
    }
    var depth_3 : f32 = ndc_1.z * 0.5f + 0.5f - gi_0.shadowConfig_0.y * texel_3 / depthRange_0;
    var _S127 : mat4x4<f32> = mat4x4<f32>(gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(0)][i32(0)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(1)][i32(0)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(2)][i32(0)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(3)][i32(0)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(0)][i32(1)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(1)][i32(1)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(2)][i32(1)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(3)][i32(1)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(0)][i32(2)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(1)][i32(2)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(2)][i32(2)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(3)][i32(2)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(0)][i32(3)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(1)][i32(3)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(2)][i32(3)], gi_0.cascadeMatrix_0.data_1[i32(0)].data_0[i32(3)][i32(3)]);
    var _S128 : f32 = max(texel_3, 9.99999997475242708e-07f);
    var _S129 : f32 = max(radiusTexels_1 * (2.0f * gi_0.shadowConfig_0.w / max(length(vec3<f32>(_S127[i32(0)][i32(0)], _S127[i32(1)][i32(0)], _S127[i32(2)][i32(0)])), 9.99999997475242708e-07f)) / _S128, 1.0f);
    var uv_12 : vec2<f32> = vec2<f32>(ndc_1.x * 0.5f + 0.5f, 0.5f - ndc_1.y * 0.5f);
    var mapWidth_0 : u32;
    var mapHeight_0 : u32;
    var mapLayers_0 : u32;
    {var dim = textureDimensions((uShadowMap_0));((mapWidth_0)) = dim.x;((mapHeight_0)) = dim.y;((mapLayers_0)) = textureNumLayers((uShadowMap_0));};
    var _S130 : vec2<i32> = vec2<i32>(i32(mapWidth_0), i32(mapHeight_0));
    var _S131 : f32 = clamp(0.1403999924659729f / _S128, 2.0f, 16.0f);
    var angle_4 : f32 = ShadowNoise_0(pixel_2 + vec2<f32>(7.0f, 3.0f)) * 6.28318548202514648f;
    var _S132 : f32 = sin(angle_4);
    var _S133 : f32 = cos(angle_4);
    var k_1 : i32 = i32(0);
    var blockerSum_0 : f32 = 0.0f;
    var blockers_0 : f32 = 0.0f;
    for(;;)
    {
        if(k_1 < i32(12))
        {
        }
        else
        {
            break;
        }
        var _S134 : f32 = kShadowDisc_0[k_1].x;
        var _S135 : f32 = kShadowDisc_0[k_1].y;
        var _S136 : vec4<i32> = vec4<i32>(clamp(vec2<i32>((uv_12 + vec2<f32>(_S134 * _S133 - _S135 * _S132, _S134 * _S132 + _S135 * _S133) * vec2<f32>((_S131 * gi_0.shadowConfig_0.w))) * vec2<f32>(_S130)), vec2<i32>(i32(0), i32(0)), _S130 - vec2<i32>(i32(1))), i_4, i32(0));
        var stored_0 : f32 = (textureLoad((uShadowMap_0), ((_S136)).xy, i32(((_S136)).z), ((_S136)).w));
        if(stored_0 < depth_3)
        {
            var blockers_1 : f32 = blockers_0 + 1.0f;
            blockerSum_0 = blockerSum_0 + (depth_3 - stored_0);
            blockers_0 = blockers_1;
        }
        k_1 = k_1 + i32(1);
    }
    var filterTexels_0 : f32;
    if(blockers_0 > 0.0f)
    {
        filterTexels_0 = clamp(max(_S129, blockerSum_0 / blockers_0 * depthRange_0 * 0.00467999977990985f / _S128), 1.0f, 24.0f);
    }
    else
    {
        filterTexels_0 = _S129;
    }
    return PcfShadow_0(i_4, vec3<f32>(uv_12, depth_3), filterTexels_0, pixel_2);
}

fn SunVisibility_0( viewPos_2 : vec3<f32>,  worldNormal_1 : vec3<f32>,  pixel_3 : vec2<f32>) -> f32
{
    var count_0 : i32 = i32(gi_0.shadowConfig_0.x + 0.5f);
    if(count_0 <= i32(0))
    {
        return 1.0f;
    }
    var _S137 : f32 = max(gi_0.probeSky_0.w, 1.0f);
    var _S138 : vec3<f32> = (((vec4<f32>(viewPos_2, 1.0f)) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz;
    var i_5 : i32 = i32(0);
    for(;;)
    {
        if(i_5 < i32(4))
        {
        }
        else
        {
            break;
        }
        if(i_5 >= count_0)
        {
            break;
        }
        var _S139 : f32 = viewPos_2.z;
        if(_S139 > (gi_0.cascadeSplits_0[i_5]))
        {
            i_5 = i_5 + i32(1);
            continue;
        }
        var inside_1 : bool;
        var visibility_0 : f32 = CascadeVisibility_0(i_5, _S138, worldNormal_1, _S137, pixel_3, &(inside_1));
        if(!inside_1)
        {
            i_5 = i_5 + i32(1);
            continue;
        }
        var sliceStart_0 : f32;
        if(i_5 == i32(0))
        {
            sliceStart_0 = 0.0f;
        }
        else
        {
            sliceStart_0 = gi_0.cascadeSplits_0[i_5 - i32(1)];
        }
        var _S140 : f32 = max((gi_0.cascadeSplits_0[i_5] - sliceStart_0) * 0.10000000149011612f, 0.00100000004749745f);
        var toNext_0 : f32 = saturate((_S139 - (gi_0.cascadeSplits_0[i_5] - _S140)) / _S140);
        var visibility_1 : f32;
        if(toNext_0 > 0.0f)
        {
            var _S141 : i32 = i_5 + i32(1);
            if(_S141 < count_0)
            {
                var nextInside_0 : bool;
                var further_0 : f32 = CascadeVisibility_0(_S141, _S138, worldNormal_1, _S137, pixel_3, &(nextInside_0));
                if(nextInside_0)
                {
                    sliceStart_0 = further_0;
                }
                else
                {
                    sliceStart_0 = 1.0f;
                }
                visibility_1 = sliceStart_0;
            }
            else
            {
                visibility_1 = 1.0f;
            }
            visibility_1 = mix(visibility_0, visibility_1, toNext_0);
        }
        else
        {
            visibility_1 = visibility_0;
        }
        return visibility_1;
    }
    return 1.0f;
}

fn ViewDepthOf_0( depth_4 : f32) -> f32
{
    var near_2 : f32 = gi_0.unproject_0.z;
    var far_1 : f32 = gi_0.unproject_0.w;
    return 2.0f * near_2 * far_1 / (far_1 + near_2 - (1.0f - 2.0f * depth_4) * (far_1 - near_2));
}

fn ContactShadow_0( viewPos_3 : vec3<f32>,  viewSun_0 : vec3<f32>,  reach_3 : f32,  pixel_4 : vec2<f32>) -> f32
{
    var _S142 : bool;
    if(reach_3 <= 0.0f)
    {
        _S142 = true;
    }
    else
    {
        _S142 = (viewSun_0.z) <= -0.99900001287460327f;
    }
    if(_S142)
    {
        return 1.0f;
    }
    var width_3 : u32;
    var height_3 : u32;
    {var dim = textureDimensions((uDepth_0));((width_3)) = dim.x;((height_3)) = dim.y;};
    var _S143 : vec2<f32> = vec2<f32>(f32(width_3), f32(height_3));
    var stride_0 : vec3<f32> = viewSun_0 * vec3<f32>((reach_3 / 12.0f));
    var _S144 : vec3<f32> = viewPos_3 + stride_0 * vec3<f32>(ShadowNoise_0(pixel_4 + vec2<f32>(17.0f, 31.0f)));
    var _S145 : f32 = viewPos_3.z;
    var _S146 : f32 = max(0.30000001192092896f, 0.01999999955296516f * _S145);
    var _S147 : f32 = 0.00999999977648258f + 0.0020000000949949f * _S145;
    var step_0 : i32 = i32(0);
    var at_4 : vec3<f32> = _S144;
    for(;;)
    {
        if(step_0 < i32(12))
        {
        }
        else
        {
            break;
        }
        var at_5 : vec3<f32> = at_4 + stride_0;
        var _S148 : f32 = at_5.z;
        if(_S148 <= (gi_0.unproject_0.z))
        {
            break;
        }
        var uv_13 : vec2<f32> = vec2<f32>(0.5f + 0.5f * at_5.x * gi_0.unproject_0.x / _S148, 0.5f - 0.5f * at_5.y * gi_0.unproject_0.y / _S148);
        if((any((uv_13 < vec2<f32>(0.0f, 0.0f)))))
        {
            _S142 = true;
        }
        else
        {
            _S142 = (any((uv_13 > vec2<f32>(1.0f, 1.0f))));
        }
        if(_S142)
        {
            break;
        }
        var _S149 : vec3<i32> = vec3<i32>(vec2<i32>(uv_13 * _S143), i32(0));
        var sample_0 : f32 = (textureLoad((uDepth_0), ((_S149)).xy, ((_S149)).z));
        if(sample_0 <= 0.0f)
        {
            step_0 = step_0 + i32(1);
            at_4 = at_5;
            continue;
        }
        var behind_0 : f32 = _S148 - ViewDepthOf_0(sample_0);
        var _S150 : bool;
        if(behind_0 > _S147)
        {
            _S150 = behind_0 < _S146;
        }
        else
        {
            _S150 = false;
        }
        if(_S150)
        {
            return f32(step_0) / 12.0f;
        }
        step_0 = step_0 + i32(1);
        at_4 = at_5;
    }
    return 1.0f;
}

fn WetFootprint_0( ndcPerPixel_0 : f32,  viewZ_2 : f32,  xScale_0 : f32,  nDotV_0 : f32) -> f32
{
    return abs(ndcPerPixel_0 * viewZ_2) / max(xScale_0, 0.00009999999747379f) / max(nDotV_0, 0.07999999821186066f);
}

fn Weather_0() -> WetParams_0
{
    var w_3 : WetParams_0;
    w_3.camera_2 = gi_0.camera_0.xy;
    w_3.amount_1 = max(gi_0.wetness0_0.x, 0.0f);
    w_3.coverage_0 = gi_0.wetness0_0.y;
    w_3.rippleStrength_0 = gi_0.wetness0_0.z;
    w_3.seconds_2 = gi_0.wetness0_0.w;
    w_3.puddleSize_0 = gi_0.wetness1_0.x;
    w_3.rippleSize_0 = gi_0.wetness1_0.y;
    w_3.windStrength_0 = gi_0.wetness1_0.z;
    return w_3;
}

fn PuddleHeight_0( w_4 : WetParams_0,  relative_11 : vec3<f32>,  size_6 : f32) -> f32
{
    var fine_2 : WetGrid_0 = WetGridAt_0(w_4, relative_11, size_6 * 0.46000000834465027f, vec2<f32>(0.80000001192092896f, 0.60000002384185791f));
    var detail_0 : f32 = WetNoise_0(fine_2.uv_9 + vec2<f32>(11.30000019073486328f), fine_2.base_0);
    var coarse_1 : WetGrid_0 = WetGridAt_1(w_4, relative_11, size_6);
    return WetNoise_0(coarse_1.uv_9 + vec2<f32>(((detail_0 - 0.5f) * 0.40000000596046448f)), coarse_1.base_0) * 0.64999997615814209f + detail_0 * 0.34999999403953552f;
}

fn PuddleDepth_0( w_5 : WetParams_0,  relative_12 : vec3<f32>) -> f32
{
    return clamp(w_5.coverage_0, 0.0f, 1.0f) - PuddleHeight_0(w_5, relative_12, max(w_5.puddleSize_0, 0.05000000074505806f));
}

fn PuddleLevel_0( normal_8 : vec3<f32>) -> f32
{
    return clamp((normal_8.z - 0.9779999852180481f) * 60.0f, 0.0f, 1.0f);
}

fn PuddleShore_0( w_6 : WetParams_0,  relative_13 : vec3<f32>,  normal_9 : vec3<f32>) -> f32
{
    return clamp(PuddleDepth_0(w_6, relative_13) * 6.0f + 0.89999997615814209f, 0.0f, 1.0f) * PuddleLevel_0(normal_9);
}

fn DampAmount_0( w_7 : WetParams_0,  relative_14 : vec3<f32>,  normal_10 : vec3<f32>) -> f32
{
    var facing_1 : f32 = clamp(normal_10.z * 0.5f + 0.5f, 0.0f, 1.0f);
    return clamp(w_7.amount_1 * mix(0.25f, 1.0f, facing_1 * facing_1) + PuddleShore_0(w_7, relative_14, normal_10) * w_7.amount_1 * 0.44999998807907104f, 0.0f, 1.0f);
}

fn PuddleMask_0( w_8 : WetParams_0,  relative_15 : vec3<f32>,  normal_11 : vec3<f32>) -> f32
{
    return clamp(PuddleDepth_0(w_8, relative_15) * 20.0f, 0.0f, 1.0f) * PuddleLevel_0(normal_11) * w_8.amount_1;
}

fn DampRoughness_0( roughness_0 : f32,  damp_0 : f32) -> f32
{
    return mix(roughness_0, max(0.55000001192092896f, roughness_0 * 0.75f), damp_0);
}

fn WetHash3_0( cell_9 : vec2<f32>) -> vec3<f32>
{
    var _S151 : vec2<u32> = vec2<u32>(vec2<i32>(cell_9) + vec2<i32>(i32(1048576)));
    var h_7 : u32 = ((_S151.x * u32(73856093)) ^ ((_S151.y * u32(19349663))));
    var h_8 : u32 = ((h_7 ^ (((h_7 >> (u32(13))))))) * u32(1540483477);
    var h_9 : u32 = (h_8 ^ (((h_8 >> (u32(15))))));
    var g_3 : u32 = h_9 * u32(668265261);
    var g_4 : u32 = (g_3 ^ (((g_3 >> (u32(15))))));
    var k_2 : u32 = g_4 * u32(2246822507);
    return vec3<f32>(f32((h_9 & (u32(16777215)))), f32((g_4 & (u32(16777215)))), f32((((k_2 ^ (((k_2 >> (u32(13))))))) & (u32(16777215))))) * vec3<f32>(5.96046518808179826e-08f);
}

fn RippleLayer_0( uv_14 : vec2<f32>,  base_3 : vec2<f32>,  phase_0 : f32,  weight_0 : f32) -> vec2<f32>
{
    if(weight_0 <= 0.0f)
    {
        return vec2<f32>(0.0f, 0.0f);
    }
    var _S152 : f32 = mix(0.20000000298023224f, 1.0f, clamp(weight_0, 0.0f, 1.0f));
    const _S153 : vec2<f32> = vec2<f32>(0.0f, 0.0f);
    var _S154 : vec2<f32> = vec2<f32>(0.5f);
    var _S155 : vec2<f32> = floor(uv_14 - _S154);
    var j_1 : i32 = i32(0);
    var slope_2 : vec2<f32> = _S153;
    for(;;)
    {
        if(j_1 < i32(2))
        {
        }
        else
        {
            break;
        }
        var i_6 : i32 = i32(0);
        var slope_3 : vec2<f32> = slope_2;
        for(;;)
        {
            if(i_6 < i32(2))
            {
            }
            else
            {
                break;
            }
            var cell_10 : vec2<f32> = _S155 + vec2<f32>(f32(i_6), f32(j_1));
            var fromCentre_0 : vec2<f32> = uv_14 - (cell_10 + _S154);
            if((dot(fromCentre_0, fromCentre_0)) > 0.60839992761611938f)
            {
                i_6 = i_6 + i32(1);
                continue;
            }
            var h_10 : vec3<f32> = WetHash3_0(cell_10 + base_3);
            var t_3 : f32 = fract(phase_0 + h_10.x);
            var fromStrike_0 : vec2<f32> = fromCentre_0 - (h_10.yz - _S154) * _S154;
            var distance_2 : f32 = length(fromStrike_0);
            var wave_0 : f32 = sin(3.14159274101257324f * clamp((t_3 - 1.0f + (1.0f - clamp(distance_2 / 0.46000000834465027f, 0.0f, 1.0f))) * 24.0f, 0.0f, 4.0f));
            var envelope_0 : f32 = clamp(_S152 - t_3, 0.0f, 1.0f);
            var outward_0 : vec2<f32>;
            if(distance_2 > 0.00000999999974738f)
            {
                outward_0 = fromStrike_0 / vec2<f32>(distance_2);
            }
            else
            {
                outward_0 = _S153;
            }
            slope_3 = slope_3 - outward_0 * vec2<f32>((wave_0 * envelope_0 * 0.44999998807907104f));
            i_6 = i_6 + i32(1);
        }
        j_1 = j_1 + i32(1);
        slope_2 = slope_3;
    }
    return slope_2;
}

fn RainRippleSlope_0( w_9 : WetParams_0,  relative_16 : vec3<f32>,  size_7 : f32,  time_0 : f32,  intensity_0 : f32) -> vec2<f32>
{
    const _S156 : vec2<f32> = vec2<f32>(0.0f, 0.0f);
    var k_3 : i32 = i32(0);
    var slope_4 : vec2<f32> = _S156;
    for(;;)
    {
        if(k_3 < i32(4))
        {
        }
        else
        {
            break;
        }
        var weight_1 : f32 = clamp((intensity_0 - vec4<f32>(0.0f, 0.2199999988079071f, 0.43999999761581421f, 0.6600000262260437f)[k_3]) / 0.25f, 0.0f, 1.0f);
        if(weight_1 <= 0.0f)
        {
            k_3 = k_3 + i32(1);
            continue;
        }
        var grid_2 : WetGrid_0 = WetGridAt_1(w_9, relative_16, size_7 * vec4<f32>(0.51999998092651367f, 0.74000000953674316f, 0.97000002861022949f, 1.27999997138977051f)[k_3]);
        slope_4 = slope_4 + RippleLayer_0(grid_2.uv_9 + kRippleOffset_0[k_3], grid_2.base_0, fract(time_0 * vec4<f32>(0.95999997854232788f, 0.81000000238418579f, 0.88999998569488525f, 0.72000002861022949f)[k_3] + vec4<f32>(0.0f, 0.31000000238418579f, 0.57999998331069946f, 0.82999998331069946f)[k_3]), weight_1);
        k_3 = k_3 + i32(1);
    }
    return slope_4;
}

fn WindRippleSlope_0( w_10 : WetParams_0,  relative_17 : vec3<f32>,  time_1 : f32) -> vec2<f32>
{
    var grid_3 : WetGrid_0 = WetGridAt_1(w_10, relative_17, 1.79999995231628418f);
    var p_2 : vec2<f32> = grid_3.uv_9 + vec2<f32>(time_1 * 0.07999999821186066f, time_1 * 0.05000000074505806f);
    var here_1 : f32 = WetNoise_0(p_2, grid_3.base_0);
    return vec2<f32>(WetNoise_0(p_2 + vec2<f32>(0.15000000596046448f, 0.0f), grid_3.base_0) - here_1, WetNoise_0(p_2 + vec2<f32>(0.0f, 0.15000000596046448f), grid_3.base_0) - here_1);
}

struct WaterSurface_0
{
     normal_12 : vec3<f32>,
     roughness_1 : f32,
     mirror_0 : f32,
};

fn WaterSurfaceAt_0( w_11 : WetParams_0,  relative_18 : vec3<f32>,  footprint_0 : f32) -> WaterSurface_0
{
    var _S157 : f32 = max(w_11.rippleSize_0, 0.01999999955296516f);
    var slope_5 : vec2<f32> = RainRippleSlope_0(w_11, relative_18, _S157, w_11.seconds_2 * 0.60000002384185791f, w_11.rippleStrength_0) + WindRippleSlope_0(w_11, relative_18, w_11.seconds_2) * vec2<f32>(w_11.windStrength_0) * vec2<f32>(1.60000002384185791f);
    var blur_0 : f32 = clamp(footprint_0 / (_S157 * 0.5f), 0.0f, 1.0f);
    var surface_1 : WaterSurface_0;
    var _S158 : f32 = 1.0f - blur_0;
    surface_1.normal_12 = normalize(vec3<f32>(slope_5 * vec2<f32>(_S158), 1.0f));
    surface_1.roughness_1 = clamp(0.05000000074505806f + 0.2199999988079071f * clamp(w_11.rippleStrength_0, 0.0f, 1.0f) + length(slope_5) * _S158 * 0.10000000149011612f + (0.20000000298023224f * w_11.rippleStrength_0 + 0.10000000149011612f * w_11.windStrength_0) * blur_0, 0.05000000074505806f, 0.44999998807907104f);
    surface_1.mirror_0 = clamp(1.0f - blur_0 * 2.0f, 0.0f, 1.0f);
    return surface_1;
}

fn WaterFresnel_0( normal_13 : vec3<f32>,  toEye_0 : vec3<f32>) -> f32
{
    var grazing_0 : f32 = 1.0f - clamp(dot(normal_13, toEye_0), 0.0f, 1.0f);
    var squared_0 : f32 = grazing_0 * grazing_0;
    return 0.01999999955296516f + 0.98000001907348633f * squared_0 * squared_0 * grazing_0;
}

fn RainOvercast_0( w_12 : WetParams_0) -> f32
{
    return clamp(w_12.amount_1 * 5.0f, 0.0f, 1.0f);
}

fn RainReflection_0( w_13 : WetParams_0) -> f32
{
    return 1.0f - 0.75f * RainOvercast_0(w_13);
}

fn ApplyWetness_0( relative_19 : vec3<f32>,  toEye_1 : vec3<f32>,  footprint_1 : f32,  albedo_0 : ptr<function, vec3<f32>>,  normal_14 : ptr<function, vec3<f32>>,  roughness_2 : ptr<function, f32>,  waterMask_0 : ptr<function, f32>,  waterReflectance_0 : ptr<function, f32>)
{
    (*waterMask_0) = 0.0f;
    (*waterReflectance_0) = 0.0f;
    var w_14 : WetParams_0 = Weather_0();
    var _S159 : bool;
    if((w_14.amount_1) <= 0.0f)
    {
        _S159 = true;
    }
    else
    {
        _S159 = UnderShelter_0(relative_19);
    }
    if(_S159)
    {
        return;
    }
    var damp_1 : f32 = DampAmount_0(w_14, relative_19, (*normal_14));
    var puddle_0 : f32 = PuddleMask_0(w_14, relative_19, (*normal_14));
    (*waterMask_0) = puddle_0;
    (*albedo_0) = (*albedo_0) * vec3<f32>(mix(1.0f, 0.60000002384185791f, damp_1));
    (*roughness_2) = DampRoughness_0((*roughness_2), damp_1);
    if(puddle_0 <= 0.0f)
    {
        return;
    }
    var _S160 : vec3<f32> = vec3<f32>(puddle_0);
    (*albedo_0) = mix((*albedo_0), (*albedo_0) * vec3<f32>(0.30000001192092896f), _S160);
    var water_0 : WaterSurface_0 = WaterSurfaceAt_0(w_14, relative_19, footprint_1);
    (*normal_14) = normalize(mix((*normal_14), water_0.normal_12, _S160));
    (*roughness_2) = mix((*roughness_2), water_0.roughness_1, puddle_0);
    var _S161 : f32 = WaterFresnel_0((*normal_14), toEye_1) * puddle_0 * RainReflection_0(w_14);
    (*waterReflectance_0) = _S161;
    (*albedo_0) = (*albedo_0) * vec3<f32>((1.0f - _S161));
    return;
}

fn EvaluateSurface_0( baseColour_0 : vec3<f32>,  metallic_0 : f32,  specular_0 : f32,  roughness_3 : f32,  n_0 : vec3<f32>,  v_3 : vec3<f32>,  l_0 : vec3<f32>,  diffuse_0 : ptr<function, vec3<f32>>,  specularOut_0 : ptr<function, vec3<f32>>)
{
    var f0_0 : vec3<f32> = mix(vec3<f32>((0.07999999821186066f * specular_0)), baseColour_0, vec3<f32>(metallic_0));
    var _S162 : f32 = max(roughness_3, 0.01999999955296516f);
    var a_4 : f32 = _S162 * _S162;
    var aSquared_0 : f32 = a_4 * a_4;
    var halfSum_0 : vec3<f32> = v_3 + l_0;
    var h_11 : vec3<f32> = halfSum_0 * vec3<f32>(rsqrt_0(max(dot(halfSum_0, halfSum_0), 9.99999993922529029e-09f)));
    var cosNH_0 : f32 = saturate(dot(n_0, h_11));
    var cosNL_0 : f32 = saturate(dot(n_0, l_0));
    var cosNV_0 : f32 = saturate(abs(dot(n_0, v_3)) + 0.00000999999974738f);
    var ggxDenom_0 : f32 = cosNH_0 * cosNH_0 * (aSquared_0 - 1.0f) + 1.0f;
    var ndf_0 : f32 = aSquared_0 / (3.14159274101257324f * ggxDenom_0 * ggxDenom_0);
    var vis_0 : f32 = 0.5f / max(mix(2.0f * cosNL_0 * cosNV_0, cosNL_0 + cosNV_0, a_4), 9.99999997475242708e-07f);
    var fresnel_0 : vec3<f32> = f0_0 + (vec3<f32>(saturate(50.0f * f0_0.y)) - f0_0) * vec3<f32>(pow(1.0f - saturate(dot(v_3, h_11)), 5.0f));
    (*diffuse_0) = baseColour_0 * vec3<f32>((1.0f - metallic_0)) * vec3<f32>((cosNL_0 / 3.14159274101257324f));
    (*specularOut_0) = vec3<f32>((ndf_0 * vis_0)) * fresnel_0 * vec3<f32>(cosNL_0);
    return;
}

fn OvercastGlint_0( w_15 : WetParams_0,  waterMask_1 : f32) -> f32
{
    return 1.0f - waterMask_1 * RainOvercast_0(w_15);
}

fn SnowGlimmer_0( s_10 : SnowParams_0,  relative_20 : vec3<f32>,  normal_15 : vec3<f32>,  toSun_1 : vec3<f32>,  pixel_5 : vec2<f32>) -> f32
{
    var _S163 : bool;
    if((s_10.sparkle_0) <= 0.0f)
    {
        _S163 = true;
    }
    else
    {
        _S163 = (toSun_1.z) <= 0.0f;
    }
    if(_S163)
    {
        return 0.0f;
    }
    var sunward_0 : f32 = pow(saturate(dot(normal_15, toSun_1)), 10.0f);
    if(sunward_0 <= 0.0f)
    {
        return 0.0f;
    }
    var grid_4 : WetGrid_0 = WetGridAt_1(SnowLattice_0(s_10), relative_20, 0.02500000037252903f);
    var crystal_0 : f32 = WetHash_0(floor(grid_4.uv_9) + grid_4.base_0);
    return sunward_0 * (crystal_0 * crystal_0 * crystal_0) * WetHash_0(floor(pixel_5) + vec2<f32>(4099.0f, 7.0f)) * s_10.sparkle_0;
}

fn SnowTransmission_0( albedo_1 : vec3<f32>,  normal_16 : vec3<f32>,  toEye_2 : vec3<f32>,  toLight_1 : vec3<f32>,  occlusion_0 : f32) -> vec3<f32>
{
    var back_0 : f32 = occlusion_0 * mix(1.0f, pow(saturate(dot(normal_16, toLight_1) / 1.5f + 0.3333333432674408f), 1.5f) * 1.66666662693023682f, 0.89999997615814209f) / 6.28318548202514648f;
    return mix(vec3<f32>(back_0, back_0, back_0), vec3<f32>(1.0f, 1.0f, 1.0f), vec3<f32>((pow(saturate(dot(toLight_1, (vec3<f32>(0) - toEye_2))), 12.0f) * mix(3.0f, 0.10000000149011612f, 0.89999997615814209f)))) * vec3<f32>(0.15999999642372131f, 0.20000000298023224f, 0.25999999046325684f);
}

fn SampleSkyView_0( skyView_2 : texture_2d<f32>,  skyViewSampler_2 : sampler,  worldDir_4 : vec3<f32>,  viewHeight_3 : f32) -> vec3<f32>
{
    return SampleSkyViewUv_0(skyView_2, skyViewSampler_2, SkyViewUv_0(worldDir_4, viewHeight_3));
}

fn WaterSkyward_0( reflected_0 : vec3<f32>) -> f32
{
    return clamp(reflected_0.z * 20.0f, 0.0f, 1.0f);
}

fn UpsampleLampVisibility_0( uv_15 : vec2<f32>,  viewZ_3 : f32,  normal_17 : vec3<f32>) -> vec3<f32>
{
    var nearest_0 : vec2<f32>;
    var fullWidth_0 : u32;
    var fullHeight_0 : u32;
    {var dim = textureDimensions((uNormal_0));((fullWidth_0)) = dim.x;((fullHeight_0)) = dim.y;};
    var _S164 : vec2<i32> = vec2<i32>(i32(fullWidth_0) - i32(1), i32(fullHeight_0) - i32(1));
    var width_4 : u32;
    var height_4 : u32;
    {var dim = textureDimensions((uLampVisibility_0));((width_4)) = dim.x;((height_4)) = dim.y;};
    var size_8 : vec2<f32> = vec2<f32>(f32(width_4), f32(height_4));
    var _S165 : vec2<f32> = vec2<f32>(0.5f);
    var coord_0 : vec2<f32> = uv_15 * size_8 - _S165;
    var f_10 : vec2<f32> = fract(coord_0);
    var _S166 : vec2<i32> = vec2<i32>(floor(coord_0));
    var _S167 : vec2<i32> = vec2<i32>(size_8) - vec2<i32>(i32(1));
    var _S168 : f32 = f_10.x;
    var _S169 : f32 = 1.0f - _S168;
    var _S170 : f32 = f_10.y;
    var _S171 : f32 = 1.0f - _S170;
    var _S172 : vec4<f32> = vec4<f32>(_S169 * _S171, _S168 * _S171, _S169 * _S170, _S168 * _S170);
    const _S173 : vec2<f32> = vec2<f32>(0.0f, 0.0f);
    const _S174 : vec2<f32> = vec2<f32>(1.0f, 0.0f);
    var nearestGap_0 : f32 = 1.00000001504746622e+30f;
    var nearest_1 : vec2<f32> = _S174;
    var i_7 : i32 = i32(0);
    var total_0 : vec2<f32> = _S173;
    var totalWeight_0 : f32 = 0.0f;
    for(;;)
    {
        if(i_7 < i32(4))
        {
        }
        else
        {
            break;
        }
        const _S175 : vec2<i32> = vec2<i32>(i32(0), i32(0));
        var at_6 : vec2<i32> = clamp(_S166 + vec2<i32>((i_7 & (i32(1))), (i_7 >> (u32(1)))), _S175, _S167);
        var _S176 : vec3<i32> = vec3<i32>(at_6, i32(0));
        var tap_0 : vec4<f32> = (textureLoad((uLampVisibility_0), ((_S176)).xy, ((_S176)).z));
        var _S177 : f32 = tap_0.z;
        if(_S177 <= 0.0f)
        {
            i_7 = i_7 + i32(1);
            continue;
        }
        var gap_2 : f32 = abs(_S177 - viewZ_3);
        var nearestGap_1 : f32;
        if(gap_2 < nearestGap_0)
        {
            var _S178 : vec2<f32> = tap_0.xy;
            nearestGap_1 = gap_2;
            nearest_0 = _S178;
        }
        else
        {
            nearestGap_1 = nearestGap_0;
            nearest_0 = nearest_1;
        }
        var _S179 : vec3<i32> = vec3<i32>(clamp(vec2<i32>((vec2<f32>(at_6) + _S165) * (vec2<f32>(f32(fullWidth_0), f32(fullHeight_0)) / size_8)), _S175, _S164), i32(0));
        var facing_2 : f32 = saturate(dot(DecodeGBufferNormal_0((textureLoad((uNormal_0), ((_S179)).xy, ((_S179)).z))), normal_17));
        var weight_2 : f32 = _S172[i_7] * exp2(- gap_2 / max(0.02999999932944775f * viewZ_3, 0.00100000004749745f)) * facing_2 * facing_2 * facing_2 * facing_2;
        var total_1 : vec2<f32> = total_0 + tap_0.xy * vec2<f32>(weight_2);
        var totalWeight_1 : f32 = totalWeight_0 + weight_2;
        nearestGap_0 = nearestGap_1;
        nearest_1 = nearest_0;
        total_0 = total_1;
        totalWeight_0 = totalWeight_1;
        i_7 = i_7 + i32(1);
    }
    if(totalWeight_0 > 0.00009999999747379f)
    {
        nearest_0 = total_0 / vec2<f32>(totalWeight_0);
    }
    else
    {
        nearest_0 = nearest_1;
    }
    return vec3<f32>(nearest_0, saturate(totalWeight_0 * 2.0f));
}

fn LampGridCell_0( uv_16 : vec2<f32>,  viewZ_4 : f32,  cell_11 : ptr<function, u32>) -> bool
{
    (*cell_11) = u32(0);
    var tilesX_0 : u32 = uLampGrid_0[i32(0)];
    var tilesY_0 : u32 = uLampGrid_0[i32(1)];
    var _S180 : bool;
    if(tilesX_0 == u32(0))
    {
        _S180 = true;
    }
    else
    {
        _S180 = tilesY_0 == u32(0);
    }
    if(_S180)
    {
        return false;
    }
    var slices_0 : u32 = uLampGrid_0[i32(2)];
    var nearest_2 : f32 = (bitcast<f32>((uLampGrid_0[i32(3)])));
    var slicesPerOctave_0 : f32 = (bitcast<f32>((uLampGrid_0[i32(4)])));
    var tx_0 : u32 = u32(clamp(i32(floor(uv_16.x * (bitcast<f32>((uLampGrid_0[i32(5)]))))), i32(0), i32(tilesX_0) - i32(1)));
    var ty_0 : u32 = u32(clamp(i32(floor(uv_16.y * (bitcast<f32>((uLampGrid_0[i32(6)]))))), i32(0), i32(tilesY_0) - i32(1)));
    var slice_0 : i32;
    if(viewZ_4 <= nearest_2)
    {
        slice_0 = i32(0);
    }
    else
    {
        slice_0 = i32(floor(log2(viewZ_4 / nearest_2) * slicesPerOctave_0));
    }
    (*cell_11) = (u32(clamp(slice_0, i32(0), i32(slices_0) - i32(1))) * tilesY_0 + ty_0) * tilesX_0 + tx_0;
    return true;
}

fn LampGridList_0( cell_12 : u32,  first_0 : ptr<function, u32>,  count_1 : ptr<function, u32>) -> bool
{
    var at_7 : u32 = u32(8) + cell_12 * u32(32);
    (*count_1) = uLampGrid_0[at_7];
    (*first_0) = at_7 + u32(1);
    return (*count_1) != u32(4294967295);
}

fn LampGridLamp_0( first_1 : u32,  j_2 : u32) -> i32
{
    return i32(uLampGrid_0[first_1 + j_2]);
}

fn LampReachWindow_0( distanceSq_1 : f32,  reach_4 : f32) -> f32
{
    var _S181 : f32 = reach_4 * reach_4;
    if(distanceSq_1 >= _S181)
    {
        return 0.0f;
    }
    var ratio_1 : f32 = distanceSq_1 / max(_S181, 0.00009999999747379f);
    var window_2 : f32 = clamp(1.0f - ratio_1 * ratio_1, 0.0f, 1.0f);
    return window_2 * window_2;
}

fn LampFaces_0( direction_3 : vec4<f32>) -> bool
{
    var _S182 : vec3<f32> = direction_3.xyz;
    return (dot(_S182, _S182)) > 0.25f;
}

fn LampBeam_0( axisLength_0 : f32,  cosine_1 : f32) -> f32
{
    var outer_0 : f32 = axisLength_0 - 1.0f;
    return smoothstep(outer_0, mix(outer_0, 1.0f, 0.40000000596046448f), cosine_1);
}

fn LampCone_0( axis_1 : vec3<f32>,  centreDir_0 : vec3<f32>) -> f32
{
    var axisLength_1 : f32 = length(axis_1);
    var _S183 : f32 = max(dot(axis_1 / vec3<f32>(max(axisLength_1, 0.00009999999747379f)), (vec3<f32>(0) - centreDir_0)), 0.0f);
    var _S184 : f32;
    if(axisLength_1 >= 1.5f)
    {
        _S184 = LampBeam_0(axisLength_1, _S183);
    }
    else
    {
        _S184 = _S183;
    }
    return _S184;
}

fn LampSource_0( direction_4 : vec4<f32>) -> f32
{
    return clamp(direction_4.w, 0.05000000074505806f, 1.0f);
}

fn LineIrradiance_0( n_1 : vec3<f32>,  lineStart_0 : vec3<f32>,  lineDelta_0 : vec3<f32>) -> f32
{
    var startFacing_0 : f32 = dot(n_1, lineStart_0);
    var deltaFacing_0 : f32 = dot(n_1, lineDelta_0);
    var t1_0 : f32;
    var t0_0 : f32;
    if((abs(deltaFacing_0)) > 9.99999997475242708e-07f)
    {
        var crossing_0 : f32 = - startFacing_0 / deltaFacing_0;
        if(deltaFacing_0 > 0.0f)
        {
            var _S185 : f32 = max(0.0f, crossing_0);
            t1_0 = 1.0f;
            t0_0 = _S185;
        }
        else
        {
            t1_0 = min(1.0f, crossing_0);
            t0_0 = 0.0f;
        }
    }
    else
    {
        if(startFacing_0 <= 0.0f)
        {
            return 0.0f;
        }
        t1_0 = 1.0f;
        t0_0 = 0.0f;
    }
    if(t1_0 <= t0_0)
    {
        return 0.0f;
    }
    var a_5 : f32 = dot(lineDelta_0, lineDelta_0);
    var b_3 : f32 = dot(lineStart_0, lineDelta_0);
    var c_2 : f32 = dot(lineStart_0, lineStart_0);
    var det_0 : f32 = a_5 * c_2 - b_3 * b_3;
    if(det_0 <= (0.00000999999974738f * a_5 * c_2))
    {
        var middle_2 : vec3<f32> = lineStart_0 + lineDelta_0 * vec3<f32>((0.5f * (t0_0 + t1_0)));
        var _S186 : f32 = max(dot(middle_2, middle_2), 0.00009999999747379f);
        return saturate(dot(n_1, middle_2) * rsqrt_0(_S186)) / _S186 * (t1_0 - t0_0);
    }
    var _S187 : f32 = a_5 * t0_0;
    var _S188 : f32 = 2.0f * b_3;
    var _S189 : f32 = a_5 * t1_0;
    return max((startFacing_0 * (_S189 + b_3) - deltaFacing_0 * (b_3 * t1_0 + c_2)) / (det_0 * sqrt(max(_S189 * t1_0 + _S188 * t1_0 + c_2, 9.99999993922529029e-09f))) - (startFacing_0 * (_S187 + b_3) - deltaFacing_0 * (b_3 * t0_0 + c_2)) / (det_0 * sqrt(max(_S187 * t0_0 + _S188 * t0_0 + c_2, 9.99999993922529029e-09f))), 0.0f);
}

fn LampPointIrradiance_0( normal_18 : vec3<f32>,  centreDir_1 : vec3<f32>,  distanceSq_2 : f32,  source_1 : f32) -> f32
{
    return saturate(dot(normal_18, centreDir_1)) / max(distanceSq_2, source_1 * source_1);
}

fn LampShade_0( i_8 : i32,  viewPos_4 : vec3<f32>,  normal_19 : vec3<f32>,  toEye_3 : vec3<f32>,  albedo_2 : vec3<f32>,  metallic_1 : f32,  specularLevel_0 : f32,  roughness_4 : f32,  diffuseWeight_0 : ptr<function, f32>) -> vec3<f32>
{
    (*diffuseWeight_0) = 0.0f;
    var toLightView_1 : vec3<f32> = lamps_0.positionRadius_0[i_8].xyz - viewPos_4;
    var distanceSq_3 : f32 = dot(toLightView_1, toLightView_1);
    var window_3 : f32 = LampReachWindow_0(distanceSq_3, lamps_0.positionRadius_0[i_8].w);
    if(window_3 <= 0.0f)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var toCentre_0 : vec3<f32> = (((vec4<f32>(toLightView_1, 0.0f)) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz;
    var centreDir_2 : vec3<f32> = toCentre_0 * vec3<f32>(rsqrt_0(max(distanceSq_3, 9.99999993922529029e-09f)));
    var facing_3 : vec4<f32> = lamps_0.direction_0[i_8];
    var window_4 : f32;
    if(LampFaces_0(lamps_0.direction_0[i_8]))
    {
        window_4 = window_3 * LampCone_0((((vec4<f32>(facing_3.xyz, 0.0f)) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz, centreDir_2);
    }
    else
    {
        window_4 = window_3;
    }
    if(window_4 <= 0.0f)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var colour_2 : vec3<f32> = lamps_0.colourIntensity_0[i_8].xyz * vec3<f32>(lamps_0.colourIntensity_0[i_8].w) * vec3<f32>(window_4);
    var source_2 : f32 = LampSource_0(facing_3);
    var rect_1 : vec4<f32> = lamps_0.rect_0[i_8];
    var halfAxis_0 : vec3<f32> = (((vec4<f32>(lamps_0.rect_0[i_8].xyz, 0.0f)) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz;
    var irradiance_0 : f32;
    var thickness_0 : f32;
    var toSpecular_0 : vec3<f32>;
    if((dot(halfAxis_0, halfAxis_0)) > 0.00009999999747379f)
    {
        var lineStart_1 : vec3<f32> = toCentre_0 - halfAxis_0;
        var lineDelta_1 : vec3<f32> = halfAxis_0 * vec3<f32>(2.0f);
        var _S190 : f32 = LineIrradiance_0(normal_19, lineStart_1, lineDelta_1);
        var reflected_1 : vec3<f32> = reflect((vec3<f32>(0) - toEye_3), normal_19);
        var along_0 : f32 = dot(reflected_1, lineDelta_1);
        var denominator_0 : f32 = dot(lineDelta_1, lineDelta_1) - along_0 * along_0;
        if(denominator_0 > 9.99999997475242708e-07f)
        {
            irradiance_0 = (dot(reflected_1, lineStart_1) * along_0 - dot(lineStart_1, lineDelta_1)) / denominator_0;
        }
        else
        {
            irradiance_0 = 0.5f;
        }
        var _S191 : f32 = clamp(rect_1.w, 0.01999999955296516f, source_2);
        toSpecular_0 = lineStart_1 + lineDelta_1 * vec3<f32>(saturate(irradiance_0));
        irradiance_0 = _S190;
        thickness_0 = _S191;
    }
    else
    {
        var _S192 : f32 = LampPointIrradiance_0(normal_19, centreDir_2, distanceSq_3, source_2);
        toSpecular_0 = toCentre_0;
        irradiance_0 = _S192;
        thickness_0 = source_2;
    }
    var _S193 : f32 = max(dot(toSpecular_0, toSpecular_0), 9.99999997475242708e-07f);
    var specularDir_0 : vec3<f32> = toSpecular_0 * vec3<f32>(rsqrt_0(_S193));
    (*diffuseWeight_0) = dot(colour_2, vec3<f32>(0.2125999927520752f, 0.71520000696182251f, 0.07220000028610229f)) * irradiance_0;
    var _S194 : bool;
    if(irradiance_0 <= 0.0f)
    {
        _S194 = (dot(normal_19, specularDir_0)) <= 0.0f;
    }
    else
    {
        _S194 = false;
    }
    if(_S194)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var _S195 : f32 = max(roughness_4, 0.01999999955296516f);
    var alpha_0 : f32 = _S195 * _S195;
    var widened_0 : f32 = saturate(alpha_0 + thickness_0 / (2.0f * sqrt(_S193)));
    var normalisation_0 : f32 = alpha_0 / widened_0 * (alpha_0 / widened_0);
    var lobeDiffuse_0 : vec3<f32>;
    var lobeSpecular_0 : vec3<f32>;
    EvaluateSurface_0(albedo_2, metallic_1, specularLevel_0, sqrt(widened_0), normal_19, toEye_3, specularDir_0, &(lobeDiffuse_0), &(lobeSpecular_0));
    return colour_2 * (albedo_2 * vec3<f32>((1.0f - metallic_1)) * vec3<f32>(irradiance_0) + lobeSpecular_0 * vec3<f32>(normalisation_0) * vec3<f32>((1.0f / max(_S193, thickness_0 * thickness_0))) * vec3<f32>(3.14159274101257324f));
}

fn SnowOcclusionLift_0( cover_4 : f32) -> f32
{
    return cover_4 * 0.5f;
}

fn AoMultiBounce_0( albedo_3 : vec3<f32>,  visibility_2 : f32) -> vec3<f32>
{
    var _S196 : vec3<f32> = vec3<f32>(visibility_2);
    return max(vec3<f32>(visibility_2, visibility_2, visibility_2), ((_S196 * (vec3<f32>(2.04040002822875977f) * albedo_3 - vec3<f32>(0.33239999413490295f, 0.33239999413490295f, 0.33239999413490295f)) + (vec3<f32>(0.64170002937316895f, 0.64170002937316895f, 0.64170002937316895f) - vec3<f32>(4.79510021209716797f) * albedo_3)) * _S196 + (vec3<f32>(2.75519990921020508f) * albedo_3 + vec3<f32>(0.69029998779296875f, 0.69029998779296875f, 0.69029998779296875f))) * _S196);
}

fn SplitSumApprox_0( roughness_5 : f32,  cosNV_1 : f32) -> vec2<f32>
{
    var smoothness_0 : f32 = 1.0f - roughness_5;
    var _S197 : f32 = 1.03999996185302734f * (min(smoothness_0 * smoothness_0, exp2(-9.27999973297119141f * cosNV_1)) * smoothness_0 + 0.04250000044703484f - 0.02749999985098839f * roughness_5);
    return vec2<f32>(1.03999996185302734f - 0.57200002670288086f * roughness_5 - _S197, 0.02199999988079071f * roughness_5 - 0.03999999910593033f + _S197);
}

fn SpecularOcclusion_0( noV_0 : f32,  alpha_1 : f32,  visibility_3 : f32) -> f32
{
    return clamp(pow(noV_0 + visibility_3, alpha_1) - 1.0f + visibility_3, 0.0f, 1.0f);
}

fn RayleighPhase_0( cosTheta_0 : f32) -> f32
{
    return 0.05968310311436653f * (1.0f + cosTheta_0 * cosTheta_0);
}

fn MiePhase_0( g_5 : f32,  cosTheta_1 : f32) -> f32
{
    var _S198 : f32 = g_5 * g_5;
    var denominator_1 : f32 = 1.0f + _S198 + 2.0f * g_5 * cosTheta_1;
    return (1.0f - _S198) / (12.56637096405029297f * denominator_1 * sqrt(max(denominator_1, 9.99999993922529029e-09f)));
}

fn AerialPerspective_0( colour_3 : vec3<f32>,  worldRay_1 : vec3<f32>,  sunDirection_1 : vec3<f32>,  sunIlluminance_0 : vec3<f32>,  distanceKm_0 : f32) -> vec3<f32>
{
    var extinction_0 : vec3<f32> = vec3<f32>(0.00580199994146824f, 0.01355800032615662f, 0.03310000151395798f) + vec3<f32>(0.00444000028073788f, 0.00444000028073788f, 0.00444000028073788f);
    var transmittance_1 : vec3<f32> = exp((vec3<f32>(0) - extinction_0) * vec3<f32>(distanceKm_0));
    var cosTheta_2 : f32 = dot(sunDirection_1, worldRay_1);
    var _S199 : f32 = 0.00399600015953183f * MiePhase_0(0.80000001192092896f, - cosTheta_2);
    return colour_3 * transmittance_1 + (vec3<f32>(0.00580199994146824f, 0.01355800032615662f, 0.03310000151395798f) * vec3<f32>(RayleighPhase_0(cosTheta_2)) + vec3<f32>(_S199, _S199, _S199)) * sunIlluminance_0 * ((vec3<f32>(1.0f) - transmittance_1) / max(extinction_0, vec3<f32>(9.99999997475242708e-07f, 9.99999997475242708e-07f, 9.99999997475242708e-07f)));
}

fn SkyDiffuseIrradiance_0( worldNormal_2 : vec3<f32>) -> vec3<f32>
{
    var n_2 : vec4<f32> = vec4<f32>(worldNormal_2, 1.0f);
    const _S200 : vec3<i32> = vec3<i32>(i32(0), i32(0), i32(0));
    const _S201 : vec3<i32> = vec3<i32>(i32(1), i32(0), i32(0));
    const _S202 : vec3<i32> = vec3<i32>(i32(2), i32(0), i32(0));
    var q_0 : vec4<f32> = n_2.xyzz * n_2.yzzx;
    const _S203 : vec3<i32> = vec3<i32>(i32(3), i32(0), i32(0));
    const _S204 : vec3<i32> = vec3<i32>(i32(4), i32(0), i32(0));
    const _S205 : vec3<i32> = vec3<i32>(i32(5), i32(0), i32(0));
    const _S206 : vec3<i32> = vec3<i32>(i32(6), i32(0), i32(0));
    var _S207 : f32 = n_2.x;
    var _S208 : f32 = n_2.y;
    return max(vec3<f32>(0.0f, 0.0f, 0.0f), vec3<f32>(dot((textureLoad((uSkyIrradiance_0), ((_S200)).xy, ((_S200)).z)), n_2), dot((textureLoad((uSkyIrradiance_0), ((_S201)).xy, ((_S201)).z)), n_2), dot((textureLoad((uSkyIrradiance_0), ((_S202)).xy, ((_S202)).z)), n_2)) + vec3<f32>(dot((textureLoad((uSkyIrradiance_0), ((_S203)).xy, ((_S203)).z)), q_0), dot((textureLoad((uSkyIrradiance_0), ((_S204)).xy, ((_S204)).z)), q_0), dot((textureLoad((uSkyIrradiance_0), ((_S205)).xy, ((_S205)).z)), q_0)) + (textureLoad((uSkyIrradiance_0), ((_S206)).xy, ((_S206)).z)).xyz * vec3<f32>((_S207 * _S207 - _S208 * _S208)));
}

struct pixelOutput_0
{
    @location(0) output_1 : vec4<f32>,
};

struct pixelInput_0
{
    @location(0) uv_17 : vec2<f32>,
};

@fragment
fn fragmentMain( _S209 : pixelInput_0, @builtin(position) position_6 : vec4<f32>) -> pixelOutput_0
{
    var uvPixelWidth_0 : f32 = (fwidth((_S209.uv_17.x)));
    var baseColour_1 : vec4<f32> = LoadGBuffer_0(uBaseColour_0, position_6);
    var albedo_4 : vec3<f32> = baseColour_1.xyz;
    var material_3 : vec4<f32> = LoadGBuffer_0(uMaterial_0, position_6);
    var baked_0 : vec3<f32> = LoadGBuffer_0(uBaked_0, position_6).xyz;
    var depth_5 : f32 = LoadGBuffer_1(uDepth_0, position_6).x;
    var viewHeightKm_1 : f32 = gi_0.giParams_0.w;
    var debugView_0 : i32 = i32(light_0.ambient_0.w + 0.5f);
    var lampGridded_0 : bool;
    var snowCover_0 : f32;
    var paintedSky_0 : vec3<f32>;
    var background_0 : vec3<f32>;
    if(depth_5 <= 0.0f)
    {
        if(debugView_0 != i32(0))
        {
            lampGridded_0 = debugView_0 != i32(11);
        }
        else
        {
            lampGridded_0 = false;
        }
        if(lampGridded_0)
        {
            var _S210 : pixelOutput_0 = pixelOutput_0( vec4<f32>(0.0f, 0.0f, 0.0f, 1.0f) );
            return _S210;
        }
        var painted_0 : f32 = saturate(light_0.sky_0.x);
        var _S211 : vec3<f32> = albedo_4;
        if((light_0.sky_0.w) > 0.0f)
        {
            snowCover_0 = light_0.sky_0.w;
        }
        else
        {
            snowCover_0 = DecodeEmissiveStrength_0(material_3);
        }
        var paintedSky_1 : vec3<f32> = _S211 * vec3<f32>(snowCover_0);
        if((light_0.stars_0.w) < 0.5f)
        {
            paintedSky_0 = ApplyFog_0(paintedSky_1, _S209.uv_17, gi_0.unproject_0.w);
        }
        else
        {
            paintedSky_0 = paintedSky_1;
        }
        if(painted_0 >= 0.99900001287460327f)
        {
            var _S212 : pixelOutput_0 = pixelOutput_0( vec4<f32>(paintedSky_0, 1.0f) );
            return _S212;
        }
        var ndc_2 : vec2<f32> = _S209.uv_17 * vec2<f32>(2.0f) - vec2<f32>(1.0f);
        var worldRay_2 : vec3<f32> = normalize((((vec4<f32>(normalize(vec3<f32>(ndc_2.x / gi_0.unproject_0.x, - ndc_2.y / gi_0.unproject_0.y, 1.0f)), 0.0f)) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz);
        var _S213 : f32 = 2.0f * uvPixelWidth_0;
        var background_1 : vec3<f32> = SampleSkyBackground_0(uSkyView_0, uSkyViewSampler_0, worldRay_2, viewHeightKm_1) + SunDisc_0(worldRay_2, normalize((((vec4<f32>(light_0.sunDirectionModel_0.xyz, 0.0f)) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz), light_0.sunColourScale_0.xyz * vec3<f32>(light_0.sunColourScale_0.w), _S213 / max(gi_0.unproject_0.x, 0.00009999999747379f));
        if((light_0.stars_0.x) > 0.0f)
        {
            lampGridded_0 = true;
        }
        else
        {
            lampGridded_0 = (light_0.moon_0.w) > 0.0f;
        }
        if(lampGridded_0)
        {
            background_0 = background_1 + NightSkySources_0(worldRay_2, normalize(light_0.moon_0.xyz), light_0.moon_0.w, light_0.stars_0.x, light_0.stars_0.y, light_0.stars_0.z, _S213 / max(gi_0.unproject_0.x, 0.00009999999747379f), SunTransmittance_0(worldRay_2, viewHeightKm_1));
        }
        else
        {
            background_0 = background_1;
        }
        var _S214 : pixelOutput_0 = pixelOutput_0( vec4<f32>(mix(ApplyFog_0(background_0, _S209.uv_17, gi_0.unproject_0.w), paintedSky_0, vec3<f32>(painted_0)), 1.0f) );
        return _S214;
    }
    var _S215 : vec4<f32>;
    if((DecodeShadingModel_0(material_3)) == i32(0))
    {
        if(debugView_0 != i32(0))
        {
            lampGridded_0 = debugView_0 != i32(11);
        }
        else
        {
            lampGridded_0 = false;
        }
        if(lampGridded_0)
        {
            if(debugView_0 == i32(1))
            {
                _S215 = vec4<f32>(albedo_4, 1.0f);
            }
            else
            {
                _S215 = vec4<f32>(0.0f, 0.0f, 0.0f, 1.0f);
            }
            var _S216 : pixelOutput_0 = pixelOutput_0( _S215 );
            return _S216;
        }
        var _S217 : pixelOutput_0 = pixelOutput_0( vec4<f32>(ApplyFog_0(albedo_4 * vec3<f32>(DecodeEmissiveStrength_0(material_3)), _S209.uv_17, ViewPositionOf_0(_S209.uv_17, depth_5).z), 1.0f) );
        return _S217;
    }
    var normal_20 : vec3<f32> = DecodeGBufferNormal_0(LoadGBuffer_0(uNormal_0, position_6));
    var scale_1 : f32 = light_0.sunColourScale_0.w;
    var model_0 : i32 = i32(light_0.sunDirectionModel_0.w + 0.5f);
    if(debugView_0 == i32(1))
    {
        var _S218 : pixelOutput_0 = pixelOutput_0( vec4<f32>(albedo_4, 1.0f) );
        return _S218;
    }
    if(debugView_0 == i32(2))
    {
        var _S219 : vec3<f32> = vec3<f32>(0.5f);
        var _S220 : pixelOutput_0 = pixelOutput_0( vec4<f32>(normal_20 * _S219 + _S219, 1.0f) );
        return _S220;
    }
    if(debugView_0 == i32(3))
    {
        var ramp_0 : f32 = pow(clamp(ViewPositionOf_0(_S209.uv_17, depth_5).z / 400.0f, 0.0f, 1.0f), 0.4544999897480011f);
        var _S221 : pixelOutput_0 = pixelOutput_0( vec4<f32>(ramp_0, ramp_0, ramp_0, 1.0f) );
        return _S221;
    }
    if(debugView_0 == i32(4))
    {
        var _S222 : pixelOutput_0 = pixelOutput_0( vec4<f32>(material_3.z, material_3.x, material_3.w, 1.0f) );
        return _S222;
    }
    if(debugView_0 == i32(6))
    {
        var _S223 : pixelOutput_0 = pixelOutput_0( vec4<f32>(baked_0, 1.0f) );
        return _S223;
    }
    if(debugView_0 == i32(7))
    {
        var ao_0 : f32 = (textureSampleLevel((uOcclusion_0), (uOcclusionSampler_0), (_S209.uv_17), (0.0f))).x;
        var _S224 : pixelOutput_0 = pixelOutput_0( vec4<f32>(ao_0, ao_0, ao_0, 1.0f) );
        return _S224;
    }
    if(debugView_0 == i32(8))
    {
        var _S225 : pixelOutput_0 = pixelOutput_0( vec4<f32>((textureSampleLevel((uScreenGi_0), (uScreenGiSampler_0), (_S209.uv_17), (0.0f))).xyz * vec3<f32>(gi_0.giParams_0.x), 1.0f) );
        return _S225;
    }
    if(debugView_0 == i32(18))
    {
        var _S226 : f32 = material_3.z;
        var _S227 : pixelOutput_0 = pixelOutput_0( vec4<f32>(_S226, _S226, _S226, 1.0f) );
        return _S227;
    }
    if(debugView_0 == i32(19))
    {
        var _S228 : f32 = material_3.x;
        var _S229 : pixelOutput_0 = pixelOutput_0( vec4<f32>(_S228, _S228, _S228, 1.0f) );
        return _S229;
    }
    if(debugView_0 == i32(20))
    {
        var _S230 : f32 = baseColour_1.w;
        var _S231 : pixelOutput_0 = pixelOutput_0( vec4<f32>(_S230, _S230, _S230, 1.0f) );
        return _S231;
    }
    if(debugView_0 == i32(11))
    {
        albedo_4 = vec3<f32>(0.18000000715255737f, 0.18000000715255737f, 0.18000000715255737f);
    }
    if(debugView_0 == i32(28))
    {
        var torch_0 : f32 = FlashlightShadowAt_0(position_6);
        var _S232 : pixelOutput_0 = pixelOutput_0( vec4<f32>(torch_0, torch_0, torch_0, 1.0f) );
        return _S232;
    }
    var viewPos_5 : vec3<f32> = ViewPositionOf_0(_S209.uv_17, depth_5);
    var sunDirection_2 : vec3<f32> = normalize((((vec4<f32>(light_0.sunDirectionModel_0.xyz, 0.0f)) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz);
    var tracks_0 : SnowTrackShade_0;
    tracks_0.normal_5 = normal_20;
    tracks_0.hollow_0 = 0.0f;
    tracks_0.sun_0 = 1.0f;
    var _S233 : vec4<f32> = vec4<f32>(viewPos_5, 1.0f);
    var snowRelative_0 : vec3<f32> = (((_S233) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz;
    if((gi_0.snow0_0.x) > 0.0f)
    {
        lampGridded_0 = !DecodeMatte_0(material_3);
    }
    else
    {
        lampGridded_0 = false;
    }
    if(lampGridded_0)
    {
        var _S234 : SnowParams_0 = Snowfall_0();
        var open_0 : f32 = 1.0f - SnowShelter_0(_S234, snowRelative_0, normal_20);
        if(open_0 > 0.0f)
        {
            if((gi_0.snow4_0.x) > 0.0f)
            {
                snowCover_0 = 0.0f;
            }
            else
            {
                snowCover_0 = SnowStepBuried_0(snowRelative_0, normal_20, _S234.depth_1);
            }
            var _S235 : vec3<f32> = normalize(mix(normal_20, vec3<f32>(0.0f, 0.0f, 1.0f), vec3<f32>(snowCover_0)));
            normal_20 = _S235;
            snowCover_0 = max(SnowCover_0(_S234, snowRelative_0, _S235), snowCover_0) * open_0;
        }
        else
        {
            snowCover_0 = 0.0f;
        }
    }
    else
    {
        snowCover_0 = 0.0f;
    }
    var _S236 : bool = snowCover_0 > 0.0f;
    if(_S236)
    {
        var _S237 : SnowParams_0 = Snowfall_0();
        var _S238 : vec3<f32> = vec3<f32>(snowCover_0);
        var _S239 : SnowTrackShade_0 = SnowTracks_0(snowRelative_0, normalize(mix(normal_20, SnowNormal_0(_S237, snowRelative_0, SnowBuriedNormal_0(_S237, normal_20, snowCover_0)), _S238)), snowCover_0, sunDirection_2);
        tracks_0 = _S239;
        normal_20 = tracks_0.normal_5;
        albedo_4 = mix(albedo_4, vec3<f32>(0.80000001192092896f, 0.80000001192092896f, 0.80000001192092896f) * vec3<f32>((1.0f - 0.05000000074505806f * tracks_0.hollow_0)), _S238);
    }
    var trodden_0 : f32;
    if(debugView_0 == i32(31))
    {
        if((gi_0.snow2_0.w) > 0.0f)
        {
            trodden_0 = 1.0f;
        }
        else
        {
            trodden_0 = 0.0f;
        }
        var _S240 : pixelOutput_0 = pixelOutput_0( vec4<f32>(snowCover_0, snowCover_0 * (1.0f - saturate(tracks_0.hollow_0 * 4.0f)), snowCover_0 * trodden_0, 1.0f) );
        return _S240;
    }
    var flashDir_0 : vec3<f32>;
    var flashIrradiance_0 : vec3<f32> = FlashlightReaching_0(viewPos_5, normal_20, position_6, &(flashDir_0));
    var flashDiffuse_0 : vec3<f32> = albedo_4 * flashIrradiance_0 * vec3<f32>(max(dot(normal_20, flashDir_0), 0.0f));
    if(model_0 == i32(0))
    {
        var _S241 : pixelOutput_0 = pixelOutput_0( vec4<f32>(ApplyFog_0(albedo_4 * baked_0 + flashDiffuse_0, _S209.uv_17, viewPos_5.z), 1.0f) );
        return _S241;
    }
    var _S242 : f32 = max(dot(normal_20, sunDirection_2), 0.0f);
    if(_S242 > 0.0f)
    {
        lampGridded_0 = true;
    }
    else
    {
        lampGridded_0 = debugView_0 == i32(12);
    }
    if(lampGridded_0)
    {
        if((gi_0.probeMisc_0.w) > 0.5f)
        {
            trodden_0 = (textureSampleLevel((uSunShadow_0), (uSunShadowSampler_0), (_S209.uv_17), (0.0f))).x;
        }
        else
        {
            var _S243 : vec2<f32> = position_6.xy;
            var visibility_4 : f32 = SunVisibility_0(viewPos_5, normal_20, _S243);
            if(visibility_4 > 0.0f)
            {
                lampGridded_0 = (gi_0.shadowConfig_0.x) > 0.5f;
            }
            else
            {
                lampGridded_0 = false;
            }
            if(lampGridded_0)
            {
                trodden_0 = visibility_4 * ContactShadow_0(viewPos_5, (((mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])) * (vec4<f32>(sunDirection_2, 0.0f)))).xyz, gi_0.camera_0.w, _S243);
            }
            else
            {
                trodden_0 = visibility_4;
            }
        }
    }
    else
    {
        trodden_0 = 1.0f;
    }
    var visibility_5 : f32 = trodden_0 * tracks_0.sun_0;
    if(debugView_0 == i32(12))
    {
        var _S244 : pixelOutput_0 = pixelOutput_0( vec4<f32>(visibility_5, visibility_5, visibility_5, 1.0f) );
        return _S244;
    }
    if(model_0 == i32(1))
    {
        if((light_0.sky_0.z) > 0.5f)
        {
            paintedSky_0 = vec3<f32>(0.0f, 0.0f, 0.0f);
        }
        else
        {
            paintedSky_0 = light_0.sunColourScale_0.xyz * vec3<f32>(_S242) * vec3<f32>(visibility_5);
        }
        var _S245 : pixelOutput_0 = pixelOutput_0( vec4<f32>(ApplyFog_0(albedo_4 * (baked_0 + paintedSky_0) * vec3<f32>(scale_1) + flashDiffuse_0, _S209.uv_17, viewPos_5.z), 1.0f) );
        return _S245;
    }
    var metallic_2 : f32 = mix(material_3.x, 0.0f, snowCover_0);
    var specularLevel_1 : f32 = mix(material_3.y, 0.5f, snowCover_0);
    var roughness_6 : f32 = mix(material_3.z, 0.88999998569488525f, snowCover_0);
    var worldView_0 : vec3<f32> = normalize((vec3<f32>(0) - (((vec4<f32>(viewPos_5, 0.0f)) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz));
    var worldRayToPixel_0 : vec3<f32> = (vec3<f32>(0) - worldView_0);
    var waterMask_2 : f32 = 0.0f;
    var waterReflectance_1 : f32 = 0.0f;
    if((gi_0.wetness0_0.x) > 0.0f)
    {
        lampGridded_0 = !DecodeMatte_0(material_3);
    }
    else
    {
        lampGridded_0 = false;
    }
    var specularLevel_2 : f32;
    if(lampGridded_0)
    {
        ApplyWetness_0((((_S233) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz, worldView_0, WetFootprint_0(uvPixelWidth_0 * 2.0f, viewPos_5.z, gi_0.unproject_0.x, max(dot(normal_20, worldView_0), 0.00100000004749745f)), &(albedo_4), &(normal_20), &(roughness_6), &(waterMask_2), &(waterReflectance_1));
        specularLevel_2 = max(specularLevel_1, 0.5f * waterMask_2);
    }
    else
    {
        specularLevel_2 = specularLevel_1;
    }
    if(debugView_0 == i32(13))
    {
        var _S246 : vec2<f32> = vec2<f32>(0.5f);
        var _S247 : pixelOutput_0 = pixelOutput_0( vec4<f32>(waterMask_2, normal_20.xy * _S246 + _S246, 1.0f) );
        return _S247;
    }
    var _S248 : vec3<f32> = vec3<f32>(scale_1);
    var sunIlluminance_1 : vec3<f32> = light_0.sunColourScale_0.xyz * _S248;
    var surfaceDiffuse_0 : vec3<f32>;
    var surfaceSpecular_0 : vec3<f32>;
    EvaluateSurface_0(albedo_4, metallic_2, specularLevel_2, roughness_6, normal_20, worldView_0, sunDirection_2, &(surfaceDiffuse_0), &(surfaceSpecular_0));
    if(waterMask_2 > 0.0f)
    {
        surfaceSpecular_0 = surfaceSpecular_0 * vec3<f32>(OvercastGlint_0(Weather_0(), waterMask_2));
    }
    var _S249 : vec3<f32> = vec3<f32>(visibility_5);
    var sunLight_0 : vec3<f32> = (surfaceDiffuse_0 + surfaceSpecular_0) * sunIlluminance_1 * _S249;
    if(_S236)
    {
        lampGridded_0 = visibility_5 > 0.0f;
    }
    else
    {
        lampGridded_0 = false;
    }
    if(lampGridded_0)
    {
        paintedSky_0 = sunLight_0 + sunIlluminance_1 * _S249 * vec3<f32>(snowCover_0) * vec3<f32>((1.0f - saturate(tracks_0.hollow_0 * 3.0f))) * vec3<f32>(SnowGlimmer_0(Snowfall_0(), snowRelative_0, normal_20, sunDirection_2, position_6.xy));
    }
    else
    {
        paintedSky_0 = sunLight_0;
    }
    if(_S236)
    {
        paintedSky_0 = paintedSky_0 + SnowTransmission_0(albedo_4, normal_20, worldView_0, sunDirection_2, 1.0f) * sunIlluminance_1 * _S249 * vec3<f32>(snowCover_0);
    }
    if(waterReflectance_1 > 0.0f)
    {
        var reflected_2 : vec3<f32> = normalize(reflect(worldRayToPixel_0, normal_20));
        paintedSky_0 = paintedSky_0 + SampleSkyView_0(uSkyView_0, uSkyViewSampler_0, reflected_2, viewHeightKm_1) * vec3<f32>(waterReflectance_1) * vec3<f32>(WaterSkyward_0(reflected_2));
    }
    var lampCount_0 : i32 = i32(lamps_0.control_1.x + 0.5f);
    var _S250 : f32 = viewPos_5.z;
    var lampShadow_0 : vec3<f32> = UpsampleLampVisibility_0(_S209.uv_17, _S250, normal_20);
    var lampShadows_0 : bool = (lamps_0.control_1.y) > 0.5f;
    var lampOcclusion_0 : f32;
    if(lampShadows_0)
    {
        lampOcclusion_0 = clamp(lampShadow_0.x, 0.0f, 1.0f);
    }
    else
    {
        lampOcclusion_0 = 1.0f;
    }
    if(debugView_0 == i32(29))
    {
        var _S251 : f32 = saturate(lampShadow_0.x);
        var _S252 : f32 = lampShadow_0.y;
        if(_S252 > 0.00400000018998981f)
        {
            snowCover_0 = saturate(_S252);
        }
        else
        {
            snowCover_0 = 0.0f;
        }
        var _S253 : pixelOutput_0 = pixelOutput_0( vec4<f32>(_S251, snowCover_0, 0.0f, 1.0f) );
        return _S253;
    }
    var field_0 : f32;
    if(debugView_0 == i32(30))
    {
        var mapLit_0 : f32 = saturate(lampShadow_0.x);
        var _S254 : f32 = lampShadow_0.y;
        if(_S254 > 0.0f)
        {
            field_0 = saturate(_S254 - 0.0020000000949949f);
        }
        else
        {
            field_0 = 0.0f;
        }
        var _S255 : pixelOutput_0 = pixelOutput_0( vec4<f32>(saturate(1.0f - mapLit_0 - field_0), mapLit_0, field_0, 1.0f) );
        return _S255;
    }
    if(debugView_0 == i32(26))
    {
        if(lampShadows_0)
        {
            lampGridded_0 = (lampShadow_0.y) <= 0.0f;
        }
        else
        {
            lampGridded_0 = false;
        }
        if(lampGridded_0)
        {
            _S215 = vec4<f32>(0.60000002384185791f, 0.0f, 0.0f, 1.0f);
        }
        else
        {
            _S215 = vec4<f32>(lampOcclusion_0, lampOcclusion_0, lampOcclusion_0, 1.0f);
        }
        var _S256 : pixelOutput_0 = pixelOutput_0( _S215 );
        return _S256;
    }
    var lampFirst_0 : u32 = u32(0);
    var lampListed_0 : u32 = u32(0);
    var lampCell_0 : u32;
    var _S257 : bool = LampGridCell_0(_S209.uv_17, _S250, &(lampCell_0));
    if(_S257)
    {
        var _S258 : bool = LampGridList_0(lampCell_0, &(lampFirst_0), &(lampListed_0));
        lampGridded_0 = _S258;
    }
    else
    {
        lampGridded_0 = false;
    }
    var _S259 : i32;
    if(lampGridded_0)
    {
        _S259 = i32(lampListed_0);
    }
    else
    {
        _S259 = lampCount_0;
    }
    const _S260 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    var n_3 : i32 = i32(0);
    background_0 = _S260;
    for(;;)
    {
        if(n_3 < _S259)
        {
        }
        else
        {
            break;
        }
        var i_9 : i32;
        if(lampGridded_0)
        {
            i_9 = LampGridLamp_0(lampFirst_0, u32(n_3));
        }
        else
        {
            i_9 = n_3;
        }
        var lampWeight_0 : f32;
        var lampTerm_0 : vec3<f32> = LampShade_0(i_9, viewPos_5, normal_20, worldView_0, albedo_4, metallic_2, specularLevel_2, roughness_6, &(lampWeight_0)) * vec3<f32>(lampOcclusion_0);
        if((all((lampTerm_0 <= _S260))))
        {
            n_3 = n_3 + i32(1);
            continue;
        }
        var lampLight_0 : vec3<f32> = background_0 + lampTerm_0;
        paintedSky_0 = paintedSky_0 + lampTerm_0;
        background_0 = lampLight_0;
        n_3 = n_3 + i32(1);
    }
    if(debugView_0 == i32(14))
    {
        var _S261 : pixelOutput_0 = pixelOutput_0( vec4<f32>(background_0, 1.0f) );
        return _S261;
    }
    var flashLight_0 : vec3<f32>;
    if((any((flashIrradiance_0 > _S260))))
    {
        var flashDiffuseLobe_0 : vec3<f32>;
        var flashSpecularLobe_0 : vec3<f32>;
        EvaluateSurface_0(albedo_4, metallic_2, specularLevel_2, roughness_6, normal_20, worldView_0, flashDir_0, &(flashDiffuseLobe_0), &(flashSpecularLobe_0));
        var flashLight_1 : vec3<f32> = (flashDiffuseLobe_0 + flashSpecularLobe_0) * flashIrradiance_0 * vec3<f32>(3.14159274101257324f);
        var sunLight_1 : vec3<f32> = paintedSky_0 + flashLight_1;
        flashLight_0 = flashLight_1;
        paintedSky_0 = sunLight_1;
    }
    else
    {
        flashLight_0 = _S260;
    }
    if(debugView_0 == i32(27))
    {
        var _S262 : pixelOutput_0 = pixelOutput_0( vec4<f32>(flashLight_0, 1.0f) );
        return _S262;
    }
    var _S263 : vec3<f32> = vec3<f32>(metallic_2);
    var diffuseColour_0 : vec3<f32> = albedo_4 - albedo_4 * _S263;
    var gathered_0 : bool = (gi_0.giParams_0.x) > 0.0f;
    var _S264 : vec3<f32> = light_0.ambient_0.xyz;
    var _S265 : bool = !gathered_0;
    if(_S265)
    {
        lampGridded_0 = true;
    }
    else
    {
        lampGridded_0 = debugView_0 == i32(9);
    }
    if(lampGridded_0)
    {
        lampGridded_0 = (gi_0.probeOrigin_0.w) > 0.5f;
    }
    else
    {
        lampGridded_0 = false;
    }
    var indirect_0 : vec3<f32>;
    if(lampGridded_0)
    {
        var worldPos_0 : vec3<f32> = (((_S233) * (mat4x4<f32>(gi_0.viewToWorld_0.data_0[i32(0)][i32(0)], gi_0.viewToWorld_0.data_0[i32(1)][i32(0)], gi_0.viewToWorld_0.data_0[i32(2)][i32(0)], gi_0.viewToWorld_0.data_0[i32(3)][i32(0)], gi_0.viewToWorld_0.data_0[i32(0)][i32(1)], gi_0.viewToWorld_0.data_0[i32(1)][i32(1)], gi_0.viewToWorld_0.data_0[i32(2)][i32(1)], gi_0.viewToWorld_0.data_0[i32(3)][i32(1)], gi_0.viewToWorld_0.data_0[i32(0)][i32(2)], gi_0.viewToWorld_0.data_0[i32(1)][i32(2)], gi_0.viewToWorld_0.data_0[i32(2)][i32(2)], gi_0.viewToWorld_0.data_0[i32(3)][i32(2)], gi_0.viewToWorld_0.data_0[i32(0)][i32(3)], gi_0.viewToWorld_0.data_0[i32(1)][i32(3)], gi_0.viewToWorld_0.data_0[i32(2)][i32(3)], gi_0.viewToWorld_0.data_0[i32(3)][i32(3)])))).xyz + gi_0.camera_0.xyz;
        var grid_5 : vec3<f32> = (worldPos_0 + normal_20 * vec3<f32>(gi_0.probeMisc_0.x) - gi_0.probeOrigin_0.xyz) / vec3<f32>(gi_0.probeInvCount_0.w);
        var uvw_0 : vec3<f32> = (grid_5 + vec3<f32>(0.5f)) * gi_0.probeInvCount_0.xyz;
        if((all((uvw_0 >= _S260))))
        {
            lampGridded_0 = (all((uvw_0 <= vec3<f32>(1.0f, 1.0f, 1.0f))));
        }
        else
        {
            lampGridded_0 = false;
        }
        if(lampGridded_0)
        {
            var sh_0 : vec4<f32> = vec4<f32>(1.0f, normal_20.x, normal_20.y, normal_20.z);
            var probeLight_0 : vec3<f32> = vec3<f32>(max(dot((textureSampleLevel((uProbeRed_0), (uProbeRedSampler_0), (uvw_0), (0.0f))), sh_0), 0.0f), max(dot((textureSampleLevel((uProbeGreen_0), (uProbeGreenSampler_0), (uvw_0), (0.0f))), sh_0), 0.0f), max(dot((textureSampleLevel((uProbeBlue_0), (uProbeBlueSampler_0), (uvw_0), (0.0f))), sh_0), 0.0f));
            if(debugView_0 == i32(9))
            {
                var _S266 : pixelOutput_0 = pixelOutput_0( vec4<f32>(probeLight_0 * gi_0.probeSky_0.xyz, 1.0f) );
                return _S266;
            }
            var moments_0 : vec2<f32> = (textureSampleLevel((uProbeDistance_0), (uProbeDistanceSampler_0), (uvw_0), (0.0f))).xy;
            var _S267 : f32 = moments_0.x;
            var _S268 : f32 = max(moments_0.y - _S267 * _S267, 0.00009999999747379f);
            var toward_0 : f32 = length(worldPos_0 - (gi_0.probeOrigin_0.xyz + round(grid_5) * vec3<f32>(gi_0.probeInvCount_0.w)));
            if(toward_0 > _S267)
            {
                var difference_0 : f32 = toward_0 - _S267;
                var trust_0 : f32 = _S268 / (_S268 + difference_0 * difference_0);
                field_0 = trust_0 * trust_0 * trust_0;
            }
            else
            {
                field_0 = 1.0f;
            }
            indirect_0 = mix(light_0.ambient_0.xyz, probeLight_0 * gi_0.probeSky_0.xyz, vec3<f32>((field_0 * gi_0.probeMisc_0.y)));
        }
        else
        {
            indirect_0 = _S264;
        }
    }
    else
    {
        indirect_0 = _S264;
    }
    if(debugView_0 == i32(9))
    {
        var _S269 : pixelOutput_0 = pixelOutput_0( vec4<f32>(0.0f, 0.0f, 0.0f, 1.0f) );
        return _S269;
    }
    if(gathered_0)
    {
        indirect_0 = (textureSampleLevel((uScreenGi_0), (uScreenGiSampler_0), (_S209.uv_17), (0.0f))).xyz * vec3<f32>(gi_0.giParams_0.x);
    }
    var ambientVisibility_0 : f32 = baseColour_1.w;
    if((gi_0.giParams_0.z) > 0.5f)
    {
        field_0 = ambientVisibility_0 * (textureSampleLevel((uOcclusion_0), (uOcclusionSampler_0), (_S209.uv_17), (0.0f))).x;
    }
    else
    {
        field_0 = ambientVisibility_0;
    }
    var ambientVisibility_1 : f32 = saturate(field_0 + SnowOcclusionLift_0(snowCover_0)) * (1.0f - 0.20000000298023224f * tracks_0.hollow_0);
    var indirect_1 : vec3<f32>;
    if(ambientVisibility_1 < 1.0f)
    {
        var occlusion_1 : vec3<f32> = AoMultiBounce_0(albedo_4, ambientVisibility_1);
        if((gi_0.probeOrigin_0.w) > 0.5f)
        {
            lampGridded_0 = _S265;
        }
        else
        {
            lampGridded_0 = false;
        }
        if(lampGridded_0)
        {
            background_0 = mix(vec3<f32>(1.0f, 1.0f, 1.0f), occlusion_1, vec3<f32>(0.5f));
        }
        else
        {
            background_0 = occlusion_1;
        }
        indirect_1 = indirect_0 * background_0;
    }
    else
    {
        indirect_1 = indirect_0;
    }
    var noVSpecular_0 : f32 = clamp(dot(normal_20, worldView_0), 0.00009999999747379f, 1.0f);
    var _S270 : f32 = 0.07999999821186066f * specularLevel_2;
    var f0_1 : vec3<f32> = mix(vec3<f32>(_S270, _S270, _S270), albedo_4, _S263);
    var environmentBrdf_0 : vec2<f32> = SplitSumApprox_0(roughness_6, noVSpecular_0);
    var _S271 : vec3<f32> = vec3<f32>(0.31830987334251404f);
    var _S272 : f32 = clamp(50.0f * f0_1.y, 0.0f, 1.0f) * environmentBrdf_0.y;
    var ambientSpecular_0 : vec3<f32> = indirect_0 * _S271 * (f0_1 * vec3<f32>(environmentBrdf_0.x) + vec3<f32>(_S272, _S272, _S272)) * vec3<f32>(SpecularOcclusion_0(noVSpecular_0, roughness_6 * roughness_6, ambientVisibility_1));
    var reflectionCeiling_0 : f32 = gi_0.shelterMap2_0.z;
    var ambientSpecular_1 : vec3<f32>;
    if(reflectionCeiling_0 > 0.0f)
    {
        ambientSpecular_1 = ambientSpecular_0 * vec3<f32>((1.0f - clamp((reflectionCeiling_0 - roughness_6) / max(reflectionCeiling_0 * 0.25f, 0.00100000004749745f), 0.0f, 1.0f)));
    }
    else
    {
        ambientSpecular_1 = ambientSpecular_0;
    }
    var ambientSpecular_2 : vec3<f32> = ambientSpecular_1 * vec3<f32>((1.0f - waterMask_2));
    var bakedShare_0 : vec3<f32> = albedo_4 * baked_0 * vec3<f32>((light_0.sky_0.y * scale_1));
    if(gathered_0)
    {
        var _S273 : pixelOutput_0 = pixelOutput_0( vec4<f32>(ApplyFog_0(AerialPerspective_0(diffuseColour_0 * _S271 * indirect_1 + ambientSpecular_2 + paintedSky_0 + bakedShare_0, worldRayToPixel_0, sunDirection_2, sunIlluminance_1, _S250 * 0.00100000004749745f), _S209.uv_17, _S250), 1.0f) );
        return _S273;
    }
    var _S274 : pixelOutput_0 = pixelOutput_0( vec4<f32>(ApplyFog_0(AerialPerspective_0(albedo_4 * indirect_1 * _S248 + SkyDiffuseIrradiance_0(normal_20) * diffuseColour_0 + ambientSpecular_2 + paintedSky_0 + bakedShare_0, worldRayToPixel_0, sunDirection_2, sunIlluminance_1, _S250 * 0.00100000004749745f), _S209.uv_17, _S250), 1.0f) );
    return _S274;
}

