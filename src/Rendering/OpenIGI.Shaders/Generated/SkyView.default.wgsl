struct Params_std140_0
{
    @align(16) size_0 : vec4<f32>,
    @align(16) sunDir_0 : vec4<f32>,
    @align(16) sunColour_0 : vec4<f32>,
    @align(16) misc_0 : vec4<f32>,
    @align(16) moonDir_0 : vec4<f32>,
    @align(16) moonColour_0 : vec4<f32>,
};

@binding(5) @group(0) var<uniform> p_0 : Params_std140_0;
@binding(0) @group(0) var uTransmittanceLut_0 : texture_2d<f32>;

@binding(1) @group(0) var uTransmittanceLutSampler_0 : sampler;

@binding(2) @group(0) var uMultiScatterLut_0 : texture_2d<f32>;

@binding(3) @group(0) var uMultiScatterLutSampler_0 : sampler;

@binding(4) @group(0) var uSkyView_0 : texture_storage_2d<rgba16float, write>;

fn rsqrt_0( x_0 : f32) -> f32
{
    return 1.0f / sqrt(x_0);
}

fn RayIntersectSphere_0( origin_0 : vec3<f32>,  direction_0 : vec3<f32>,  radius_0 : f32) -> vec2<f32>
{
    var a_0 : f32 = dot(direction_0, direction_0);
    var b_0 : f32 = 2.0f * dot(origin_0, direction_0);
    var discriminant_0 : f32 = b_0 * b_0 - 4.0f * a_0 * (dot(origin_0, origin_0) - radius_0 * radius_0);
    if(discriminant_0 < 0.0f)
    {
        return vec2<f32>(-1.0f, -1.0f);
    }
    var root_0 : f32 = sqrt(discriminant_0);
    var _S1 : f32 = - b_0;
    var _S2 : f32 = 2.0f * a_0;
    return vec2<f32>((_S1 - root_0) / _S2, (_S1 + root_0) / _S2);
}

fn MiePhase_0( g_0 : f32,  cosTheta_0 : f32) -> f32
{
    var _S3 : f32 = g_0 * g_0;
    var denominator_0 : f32 = 1.0f + _S3 + 2.0f * g_0 * cosTheta_0;
    return (1.0f - _S3) / (12.56637096405029297f * denominator_0 * sqrt(max(denominator_0, 9.99999993922529029e-09f)));
}

fn RayleighPhase_0( cosTheta_1 : f32) -> f32
{
    return 0.05968310311436653f * (1.0f + cosTheta_1 * cosTheta_1);
}

struct AtmosphereSample_0
{
     scattering_0 : vec3<f32>,
     extinction_0 : vec3<f32>,
     mieScattering_0 : vec3<f32>,
     rayleighScattering_0 : vec3<f32>,
};

fn SampleAtmosphere_0( position_0 : vec3<f32>) -> AtmosphereSample_0
{
    var _S4 : f32 = max(0.0f, length(position_0) - 6360.0f);
    var _S5 : f32 = - _S4;
    var rayleighDensity_0 : f32 = exp(_S5 / 8.0f);
    var mieDensity_0 : f32 = exp(_S5 / 1.20000004768371582f);
    var ozoneDensity_0 : f32;
    if(_S4 < 25.0f)
    {
        ozoneDensity_0 = saturate(_S4 / 15.0f - 0.66666668653488159f);
    }
    else
    {
        ozoneDensity_0 = saturate(_S5 / 15.0f + 2.66666674613952637f);
    }
    var s_0 : AtmosphereSample_0;
    var _S6 : vec3<f32> = vec3<f32>(0.00580199994146824f, 0.01355800032615662f, 0.03310000151395798f) * vec3<f32>(rayleighDensity_0);
    s_0.rayleighScattering_0 = _S6;
    var mieScattering_1 : f32 = 0.00399600015953183f * mieDensity_0;
    var mieExtinction_0 : f32 = 0.00443999981507659f * mieDensity_0;
    var _S7 : vec3<f32> = vec3<f32>(mieScattering_1, mieScattering_1, mieScattering_1);
    s_0.mieScattering_0 = _S7;
    s_0.scattering_0 = _S7 + _S6;
    s_0.extinction_0 = vec3<f32>(mieExtinction_0, mieExtinction_0, mieExtinction_0) + _S6 + vec3<f32>(0.00065000000176951f, 0.00188100000377744f, 0.00008499999967171f) * vec3<f32>(ozoneDensity_0);
    return s_0;
}

fn TransmittanceParamsToUv_0( viewHeight_0 : f32,  viewZenithCos_0 : f32) -> vec2<f32>
{
    var horizon_0 : f32 = sqrt(7.668e+05f);
    var _S8 : f32 = viewHeight_0 * viewHeight_0;
    var rho_0 : f32 = sqrt(max(0.0f, _S8 - 4.04496e+07f));
    var dMin_0 : f32 = 6420.0f - viewHeight_0;
    return vec2<f32>((max(0.0f, - viewHeight_0 * viewZenithCos_0 + sqrt(max(0.0f, _S8 * (viewZenithCos_0 * viewZenithCos_0 - 1.0f) + 4.12164e+07f))) - dMin_0) / (rho_0 + horizon_0 - dMin_0), rho_0 / horizon_0);
}

fn DecodeTransmittance_0( t_0 : vec3<f32>) -> vec3<f32>
{
    return t_0 * t_0;
}

fn SampleTransmittanceLut_0( viewHeight_1 : f32,  lightZenithCos_0 : f32) -> vec3<f32>
{
    return DecodeTransmittance_0((textureSampleLevel((uTransmittanceLut_0), (uTransmittanceLutSampler_0), (TransmittanceParamsToUv_0(viewHeight_1, lightZenithCos_0)), (0.0f))).xyz);
}

fn NearestHit_0( roots_0 : vec2<f32>) -> f32
{
    var _S9 : f32 = roots_0.x;
    var _S10 : bool = _S9 < 0.0f;
    var _S11 : bool;
    if(_S10)
    {
        _S11 = (roots_0.y) < 0.0f;
    }
    else
    {
        _S11 = false;
    }
    if(_S11)
    {
        return -1.0f;
    }
    if(_S10)
    {
        return max(0.0f, roots_0.y);
    }
    var _S12 : f32 = roots_0.y;
    if(_S12 < 0.0f)
    {
        return max(0.0f, _S9);
    }
    return max(0.0f, min(_S9, _S12));
}

fn SampleMultiScattering_0( worldPos_0 : vec3<f32>,  lightZenithCos_1 : f32) -> vec3<f32>
{
    return (textureSampleLevel((uMultiScatterLut_0), (uMultiScatterLutSampler_0), (clamp(vec2<f32>(lightZenithCos_1 * 0.5f + 0.5f, (length(worldPos_0) - 6360.0f) / 60.0f), vec2<f32>(0.0f), vec2<f32>(1.0f))), (0.0f))).xyz;
}

struct ScatteringResult_0
{
     luminance_0 : vec3<f32>,
     opticalDepth_0 : vec3<f32>,
     transmittance_0 : vec3<f32>,
     multiScatteringAs1_0 : vec3<f32>,
};

fn IntegrateScatteredLuminance_0( worldPos_1 : vec3<f32>,  worldDir_0 : vec3<f32>,  sunDir_1 : vec3<f32>,  sunIlluminance_0 : vec3<f32>,  ground_0 : bool,  sampleCount_0 : f32,  mieRayPhase_0 : bool,  applyMultiScattering_0 : bool,  variableSampleCount_0 : bool) -> ScatteringResult_0
{
    var result_0 : ScatteringResult_0;
    const _S13 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    result_0.luminance_0 = _S13;
    result_0.opticalDepth_0 = _S13;
    const _S14 : vec3<f32> = vec3<f32>(1.0f, 1.0f, 1.0f);
    result_0.transmittance_0 = _S14;
    result_0.multiScatteringAs1_0 = _S13;
    if((dot(worldPos_1, worldPos_1)) <= 4.04496e+07f)
    {
        return result_0;
    }
    var topHits_0 : vec2<f32> = RayIntersectSphere_0(worldPos_1, worldDir_0, 6420.0f);
    var _S15 : bool;
    if((topHits_0.x) < 0.0f)
    {
        _S15 = (topHits_0.y) < 0.0f;
    }
    else
    {
        _S15 = false;
    }
    if(_S15)
    {
        return result_0;
    }
    var groundHits_0 : vec2<f32> = RayIntersectSphere_0(worldPos_1, worldDir_0, 6360.0f);
    var _S16 : f32 = groundHits_0.x;
    if(_S16 < 0.0f)
    {
        _S15 = (groundHits_0.y) < 0.0f;
    }
    else
    {
        _S15 = false;
    }
    var tMax_0 : f32;
    var tBottom_0 : f32;
    if(_S15)
    {
        tMax_0 = topHits_0.y;
        tBottom_0 = 0.0f;
    }
    else
    {
        var _S17 : f32 = max(0.0f, min(_S16, groundHits_0.y));
        tMax_0 = _S17;
        tBottom_0 = _S17;
    }
    var cosTheta_2 : f32 = dot(sunDir_1, worldDir_0);
    var _S18 : f32 = MiePhase_0(0.80000001192092896f, - cosTheta_2);
    var _S19 : f32 = RayleighPhase_0(cosTheta_2);
    var count_0 : f32;
    var countFloor_0 : f32;
    var tMaxFloor_0 : f32;
    if(variableSampleCount_0)
    {
        var count_1 : f32 = mix(4.0f, 128.0f, saturate(tMax_0 / 150.0f));
        var countFloor_1 : f32 = floor(count_1);
        var _S20 : f32 = tMax_0 * countFloor_1 / count_1;
        count_0 = count_1;
        countFloor_0 = countFloor_1;
        tMaxFloor_0 = _S20;
    }
    else
    {
        count_0 = sampleCount_0;
        countFloor_0 = sampleCount_0;
        tMaxFloor_0 = tMax_0;
    }
    var i_0 : f32 = 0.0f;
    var opticalDepth_1 : vec3<f32> = _S13;
    var throughput_0 : vec3<f32> = _S14;
    var multiScatteringAs1_1 : vec3<f32> = _S13;
    var luminance_1 : vec3<f32> = _S13;
    for(;;)
    {
        if(i_0 < count_0)
        {
        }
        else
        {
            break;
        }
        var t_1 : f32;
        var dt_0 : f32;
        if(variableSampleCount_0)
        {
            var t0_0 : f32 = i_0 / countFloor_0;
            var t1_0 : f32 = (i_0 + 1.0f) / countFloor_0;
            var t1_1 : f32 = t1_0 * t1_0;
            var t0_1 : f32 = tMaxFloor_0 * (t0_0 * t0_0);
            if(t1_1 > 1.0f)
            {
                t_1 = tMax_0;
            }
            else
            {
                t_1 = tMaxFloor_0 * t1_1;
            }
            var dt_1 : f32 = t_1 - t0_1;
            t_1 = t0_1 + 0.30000001192092896f * dt_1;
            dt_0 = dt_1;
        }
        else
        {
            var _S21 : f32 = tMax_0 / count_0;
            t_1 = tMax_0 * (i_0 + 0.30000001192092896f) / count_0;
            dt_0 = _S21;
        }
        var position_1 : vec3<f32> = worldPos_1 + vec3<f32>(t_1) * worldDir_0;
        var height_0 : f32 = length(position_1);
        var up_0 : vec3<f32> = position_1 / vec3<f32>(height_0);
        var medium_0 : AtmosphereSample_0 = SampleAtmosphere_0(position_1);
        var segmentDepth_0 : vec3<f32> = medium_0.extinction_0 * vec3<f32>(dt_0);
        var segmentTransmittance_0 : vec3<f32> = exp((vec3<f32>(0) - segmentDepth_0));
        var opticalDepth_2 : vec3<f32> = opticalDepth_1 + segmentDepth_0;
        var sunZenithCos_0 : f32 = dot(sunDir_1, up_0);
        var sunTransmittance_0 : vec3<f32> = SampleTransmittanceLut_0(height_0, sunZenithCos_0);
        var phaseScattering_0 : vec3<f32>;
        if(mieRayPhase_0)
        {
            phaseScattering_0 = medium_0.mieScattering_0 * vec3<f32>(_S18) + medium_0.rayleighScattering_0 * vec3<f32>(_S19);
        }
        else
        {
            phaseScattering_0 = medium_0.scattering_0 * vec3<f32>(0.07957746833562851f);
        }
        var planetShadow_0 : f32;
        if((NearestHit_0(RayIntersectSphere_0(position_1 + vec3<f32>(0.00100000004749745f) * up_0, sunDir_1, 6360.0f))) >= 0.0f)
        {
            planetShadow_0 = 0.0f;
        }
        else
        {
            planetShadow_0 = 1.0f;
        }
        var multiScattered_0 : vec3<f32>;
        if(applyMultiScattering_0)
        {
            multiScattered_0 = SampleMultiScattering_0(position_1, sunZenithCos_0);
        }
        else
        {
            multiScattered_0 = _S13;
        }
        var source_0 : vec3<f32> = sunIlluminance_0 * (vec3<f32>(planetShadow_0) * sunTransmittance_0 * phaseScattering_0 + multiScattered_0 * medium_0.scattering_0);
        var multiScatteringAs1_2 : vec3<f32> = multiScatteringAs1_1 + throughput_0 * medium_0.scattering_0 * vec3<f32>(dt_0);
        var luminance_2 : vec3<f32> = luminance_1 + throughput_0 * (source_0 - source_0 * segmentTransmittance_0) / max(medium_0.extinction_0, vec3<f32>(9.99999971718068537e-10f));
        var throughput_1 : vec3<f32> = throughput_0 * segmentTransmittance_0;
        i_0 = i_0 + 1.0f;
        opticalDepth_1 = opticalDepth_2;
        throughput_0 = throughput_1;
        multiScatteringAs1_1 = multiScatteringAs1_2;
        luminance_1 = luminance_2;
    }
    if(ground_0)
    {
        _S15 = tMax_0 == tBottom_0;
    }
    else
    {
        _S15 = false;
    }
    if(_S15)
    {
        _S15 = tBottom_0 > 0.0f;
    }
    else
    {
        _S15 = false;
    }
    if(_S15)
    {
        var groundPos_0 : vec3<f32> = worldPos_1 + vec3<f32>(tBottom_0) * worldDir_0;
        var groundHeight_0 : f32 = length(groundPos_0);
        var groundUp_0 : vec3<f32> = groundPos_0 / vec3<f32>(groundHeight_0);
        luminance_1 = luminance_1 + sunIlluminance_0 * SampleTransmittanceLut_0(groundHeight_0, dot(sunDir_1, groundUp_0)) * throughput_0 * vec3<f32>(saturate(dot(groundUp_0, sunDir_1))) * vec3<f32>(0.40000000596046448f) / vec3<f32>(3.14159274101257324f);
    }
    else
    {
    }
    result_0.luminance_0 = luminance_1;
    result_0.opticalDepth_0 = opticalDepth_1;
    result_0.transmittance_0 = throughput_0;
    result_0.multiScatteringAs1_0 = multiScatteringAs1_1;
    return result_0;
}

fn DeckLight_0( colour_0 : vec3<f32>,  elevation_0 : f32) -> f32
{
    return dot(colour_0, vec3<f32>(0.3333333432674408f, 0.3333333432674408f, 0.3333333432674408f)) * max(elevation_0, 0.10000000149011612f * smoothstep(-0.15000000596046448f, 0.10000000149011612f, elevation_0));
}

fn CloudTint_0( sunHeight_0 : f32,  dusk_0 : f32,  up_1 : f32) -> vec3<f32>
{
    return mix(mix(mix(vec3<f32>(0.63999998569488525f, 0.77999997138977051f, 1.0f), vec3<f32>(0.87999999523162842f, 0.93000000715255737f, 1.0f), vec3<f32>(smoothstep(-0.15000000596046448f, 0.15000000596046448f, sunHeight_0))), vec3<f32>(1.12000000476837158f, 0.77999997138977051f, 0.62000000476837158f), vec3<f32>((smoothstep(-0.11999999731779099f, 0.03999999910593033f, sunHeight_0) * (1.0f - smoothstep(0.03999999910593033f, 0.34999999403953552f, sunHeight_0)) * 0.80000001192092896f))), mix(vec3<f32>(0.81000000238418579f, 0.28999999165534973f, 0.18000000715255737f), vec3<f32>(0.34000000357627869f, 0.34999999403953552f, 0.41999998688697815f), vec3<f32>(smoothstep(0.0f, 0.36000001430511475f, up_1))), vec3<f32>(dusk_0));
}

fn SkyWithClouds_0( worldDir_1 : vec3<f32>,  aboveHorizon_0 : bool,  clearLuminance_0 : vec3<f32>,  transmittance_1 : vec3<f32>) -> vec4<f32>
{
    var airglow_0 : f32 = p_0.misc_0.z;
    var cover_0 : f32 = saturate(p_0.misc_0.w);
    var _S22 : f32 = max(worldDir_1.z, 0.0f);
    var glow_0 : vec3<f32> = vec3<f32>(airglow_0) * vec3<f32>(0.72000002861022949f, 0.8399999737739563f, 1.0f) * vec3<f32>(rsqrt_0(max(1.0f - 0.97228771448135376f * (1.0f - _S22 * _S22), 0.00100000004749745f))) * transmittance_1;
    var deckLit_0 : f32 = (DeckLight_0(p_0.sunColour_0.xyz, p_0.sunDir_0.z) + DeckLight_0(p_0.moonColour_0.xyz, p_0.moonDir_0.z)) * 0.25f + airglow_0 * 1.5f;
    var horizonLift_0 : f32 = 1.0f + 0.15000000596046448f * (1.0f - _S22);
    var ground_1 : f32;
    if(aboveHorizon_0)
    {
        ground_1 = 1.0f;
    }
    else
    {
        ground_1 = 0.25f;
    }
    var deck_0 : f32 = deckLit_0 * horizonLift_0 * ground_1 / 3.14159274101257324f;
    var clearSky_0 : vec3<f32> = clearLuminance_0 + glow_0 * vec3<f32>(ground_1);
    var dusk_1 : f32 = saturate(p_0.sunColour_0.w);
    var deck_1 : f32;
    var clearSky_1 : vec3<f32>;
    if(dusk_1 > 0.0f)
    {
        var forward_0 : f32 = saturate(dot(worldDir_1.xy, normalize(p_0.sunDir_0.xy)));
        var broad_0 : f32 = forward_0 * forward_0;
        var _S23 : f32 = - _S22;
        var belt_0 : f32 = exp(_S23 * 10.0f);
        var energy_0 : f32 = ground_1 * dot(p_0.sunColour_0.xyz, vec3<f32>(0.2125999927520752f, 0.71520000696182251f, 0.07220000028610229f));
        var deck_2 : f32 = deck_0 + dusk_1 * energy_0 * (0.00209999992512167f + 0.0019000000320375f * broad_0 + 0.01099999994039536f * belt_0 * (0.30000001192092896f + broad_0));
        clearSky_1 = mix(clearSky_0, clearSky_0 * vec3<f32>(0.2199999988079071f) + (vec3<f32>(0.00109999999403954f, 0.00155000004451722f, 0.00224999990314245f) * vec3<f32>((1.0f - 0.64999997615814209f * _S22)) + vec3<f32>(0.0094999996945262f, 0.0019000000320375f, 0.00109999999403954f) * vec3<f32>(exp(_S23 * 5.19999980926513672f)) * vec3<f32>((0.31999999284744263f + 1.5f * broad_0)) + vec3<f32>(0.04899999871850014f, 0.01049999985843897f, 0.0019000000320375f) * vec3<f32>(belt_0) * vec3<f32>((0.09000000357627869f + 0.9100000262260437f * broad_0)) + vec3<f32>(0.10000000149011612f, 0.04199999943375587f, 0.00899999961256981f) * vec3<f32>(exp(_S23 * 20.0f)) * vec3<f32>(pow(forward_0, 34.0f))) * vec3<f32>(energy_0), vec3<f32>(dusk_1));
        deck_1 = deck_2;
    }
    else
    {
        clearSky_1 = clearSky_0;
        deck_1 = deck_0;
    }
    var twilight_0 : f32 = p_0.sunDir_0.w * smoothstep(0.0f, 0.5f, _S22);
    var deck_3 : f32 = deck_1 + 0.14000000059604645f * twilight_0;
    return vec4<f32>(mix(clearSky_1 + vec3<f32>(0.18000000715255737f, 0.23999999463558197f, 0.36000001430511475f) * vec3<f32>(twilight_0), vec3<f32>(deck_3) * CloudTint_0(p_0.sunDir_0.z, dusk_1, _S22), vec3<f32>(cover_0)), deck_3);
}

@compute
@workgroup_size(8, 8, 1)
fn computeMain(@builtin(global_invocation_id) id_0 : vec3<u32>)
{
    var _S24 : vec2<i32> = vec2<i32>(id_0.xy);
    var _S25 : bool;
    if((_S24.x) >= i32(p_0.size_0.x))
    {
        _S25 = true;
    }
    else
    {
        _S25 = (_S24.y) >= i32(p_0.size_0.y);
    }
    if(_S25)
    {
        return;
    }
    var uv_0 : vec2<f32> = vec2<f32>(_S24) / max(p_0.size_0.xy - vec2<f32>(1.0f), vec2<f32>(1.0f, 1.0f));
    var viewHeight_2 : f32 = p_0.misc_0.x;
    var beta_0 : f32 = acos(clamp(sqrt(max(0.0f, viewHeight_2 * viewHeight_2 - 4.04496e+07f)) / viewHeight_2, -1.0f, 1.0f));
    var zenithHorizonAngle_0 : f32 = 3.14159274101257324f - beta_0;
    var _S26 : f32 = uv_0.y;
    var viewZenithAngle_0 : f32;
    if(_S26 < 0.5f)
    {
        var coord_0 : f32 = 1.0f - 2.0f * _S26;
        viewZenithAngle_0 = zenithHorizonAngle_0 * (1.0f - coord_0 * coord_0);
    }
    else
    {
        var coord_1 : f32 = 2.0f * _S26 - 1.0f;
        viewZenithAngle_0 = zenithHorizonAngle_0 + beta_0 * coord_1 * coord_1;
    }
    var azimuth_0 : f32 = 6.28318548202514648f * uv_0.x;
    var sinZenith_0 : f32 = sin(viewZenithAngle_0);
    var worldDir_2 : vec3<f32> = vec3<f32>(sinZenith_0 * cos(azimuth_0), sinZenith_0 * sin(azimuth_0), cos(viewZenithAngle_0));
    var worldPos_2 : vec3<f32> = vec3<f32>(0.0f, 0.0f, viewHeight_2);
    var sun_0 : ScatteringResult_0 = IntegrateScatteredLuminance_0(worldPos_2, worldDir_2, p_0.sunDir_0.xyz, p_0.sunColour_0.xyz, false, 32.0f, true, true, true);
    if((any(((p_0.moonColour_0.xyz) > vec3<f32>(0.0f, 0.0f, 0.0f)))))
    {
        _S25 = (p_0.moonDir_0.w) > 0.0f;
    }
    else
    {
        _S25 = false;
    }
    var luminance_3 : vec3<f32>;
    if(_S25)
    {
        luminance_3 = sun_0.luminance_0 + IntegrateScatteredLuminance_0(worldPos_2, worldDir_2, p_0.moonDir_0.xyz, p_0.moonColour_0.xyz * vec3<f32>(p_0.moonDir_0.w), false, 32.0f, true, true, true).luminance_0;
    }
    else
    {
        luminance_3 = sun_0.luminance_0;
    }
    textureStore((uSkyView_0), (vec2<u32>(_S24)), (SkyWithClouds_0(worldDir_2, viewZenithAngle_0 < zenithHorizonAngle_0, luminance_3, sun_0.transmittance_0)));
    return;
}

