struct _Array_std140_float4_0
{
    @align(16) data_0 : array<vec4<f32>, i32(4)>,
};

struct SLANG_ParameterGroup_Globals_std140_0
{
    @align(16) uClipmapOrigin_0 : array<vec4<f32>, i32(4)>,
    @align(16) uSkySh_0 : array<vec4<f32>, i32(7)>,
    @align(16) uUnproject_0 : vec4<f32>,
    @align(16) uPrevUnproject_0 : vec4<f32>,
    @align(16) uViewToWorld0_0 : vec3<f32>,
    @align(16) uViewToWorld1_0 : vec3<f32>,
    @align(16) uViewToWorld2_0 : vec3<f32>,
    @align(16) uCameraToCache_0 : vec3<f32>,
    @align(16) uTraceOrigin_0 : vec3<f32>,
    @align(16) uPrevWorldToView0_0 : vec3<f32>,
    @align(16) uPrevWorldToView1_0 : vec3<f32>,
    @align(16) uPrevWorldToView2_0 : vec3<f32>,
    @align(16) uPrevCameraToCache_0 : vec3<f32>,
    @align(16) uColourWorldToView0_0 : vec3<f32>,
    @align(16) uColourWorldToView1_0 : vec3<f32>,
    @align(16) uColourWorldToView2_0 : vec3<f32>,
    @align(16) uColourCameraToCache_0 : vec3<f32>,
    @align(16) uAtlasSize_0 : vec3<f32>,
    @align(16) uLookupMin_0 : vec3<f32>,
    @align(16) uSkyColour_0 : vec3<f32>,
    @align(16) uGroundSun_0 : vec3<f32>,
    @align(16) uClipmapRange_0 : _Array_std140_float4_0,
    @align(16) uShadowLevels_0 : i32,
    @align(4) uShadowResolution_0 : i32,
    @align(8) uLookupBuckets_0 : i32,
    @align(4) uLookupCell_0 : f32,
    @align(16) uScreenWidth_0 : i32,
    @align(4) uScreenHeight_0 : i32,
    @align(8) uProbeStep_0 : i32,
    @align(4) uMaxRayIntensity_0 : f32,
    @align(16) uScreenTraceSteps_0 : i32,
    @align(4) uScreenTraceDistance_0 : f32,
    @align(8) uScreenThickness_0 : f32,
    @align(4) uSkyShValid_0 : i32,
    @align(16) uBounceScale_0 : f32,
    @align(4) uDebugSource_0 : i32,
    @align(16) uTerrainMap0_0 : vec4<f32>,
    @align(16) uTerrainMap1_0 : vec4<f32>,
    @align(16) uShelterMap0_0 : vec4<f32>,
    @align(16) uShelterMap1_0 : vec4<f32>,
    @align(16) uShelterMap2_0 : vec4<f32>,
    @align(16) uHasHistory_0 : i32,
    @align(4) uFrameIndex_0 : i32,
    @align(8) uMaxAccumulated_0 : i32,
    @align(4) uHasVelocity_0 : i32,
    @align(16) uGatherPass_0 : i32,
};

@binding(49) @group(0) var<uniform> Globals_0 : SLANG_ParameterGroup_Globals_std140_0;
@binding(39) @group(0) var uSceneDepth_0 : texture_depth_2d;

@binding(71) @group(0) var uSceneDepthSampler_0 : sampler;

@binding(40) @group(0) var uSceneNormal_0 : texture_2d<f32>;

@binding(72) @group(0) var uSceneNormalSampler_0 : sampler;

@binding(42) @group(0) var uPositionHistory_0 : texture_2d<f32>;

@binding(43) @group(0) var uSceneColour_0 : texture_2d<f32>;

@binding(75) @group(0) var uSceneColourSampler_0 : sampler;

@binding(37) @group(0) var uClipmaps_0 : texture_3d<f32>;

@binding(69) @group(0) var uClipmapsSampler_0 : sampler;

@binding(46) @group(0) var uTerrainHeights_0 : texture_2d<f32>;

@binding(19) @group(0) var<storage, read_write> uCells_0 : array<vec2<i32>>;

@binding(33) @group(0) var uAlbedo_0 : texture_2d<f32>;

@binding(20) @group(0) var<storage, read_write> uCellPages_0 : array<i32>;

@binding(16) @group(0) var<storage, read> uPages_0 : array<vec4<f32>>;

@binding(65) @group(0) var uAlbedoSampler_0 : sampler;

@binding(36) @group(0) var uDepth_0 : texture_2d<f32>;

@binding(68) @group(0) var uDepthSampler_0 : sampler;

@binding(38) @group(0) var uFinal_0 : texture_2d<f32>;

@binding(70) @group(0) var uFinalSampler_0 : sampler;

@binding(47) @group(0) var uRoofs_0 : texture_2d<f32>;

@binding(0) @group(0) var uIndirect_0 : texture_storage_2d<rgba16float, write>;

@binding(1) @group(0) var uPosition_0 : texture_storage_2d<rgba16float, write>;

fn rsqrt_0( x_0 : f32) -> f32
{
    return 1.0f / sqrt(x_0);
}

fn ProbeTileOffset_0( frame_0 : i32,  step_0 : i32) -> vec2<i32>
{
    return max(vec2<i32>(i32(0), i32(0)), vec2<i32>(step_0 / i32(2), step_0 / i32(2)) - vec2<i32>((frame_0 & (i32(1))), (((frame_0 >> (u32(1)))) & (i32(1)))));
}

fn DepthBilinearLoaded_0( depth_0 : texture_depth_2d,  uv_0 : vec2<f32>) -> f32
{
    var width_0 : u32;
    var height_0 : u32;
    {var dim = textureDimensions((depth_0));((width_0)) = dim.x;((height_0)) = dim.y;};
    var last_0 : vec2<i32> = vec2<i32>(i32(width_0) - i32(1), i32(height_0) - i32(1));
    var position_0 : vec2<f32> = uv_0 * vec2<f32>(f32(width_0), f32(height_0)) - vec2<f32>(0.5f);
    var floored_0 : vec2<f32> = floor(position_0);
    var weight_0 : vec2<f32> = position_0 - floored_0;
    var _S1 : vec2<i32> = vec2<i32>(floored_0);
    const _S2 : vec2<i32> = vec2<i32>(i32(0), i32(0));
    var _S3 : vec3<i32> = vec3<i32>(clamp(_S1, _S2, last_0), i32(0));
    var _S4 : vec3<i32> = vec3<i32>(clamp(_S1 + vec2<i32>(i32(1), i32(0)), _S2, last_0), i32(0));
    var _S5 : vec3<i32> = vec3<i32>(clamp(_S1 + vec2<i32>(i32(0), i32(1)), _S2, last_0), i32(0));
    var _S6 : vec3<i32> = vec3<i32>(clamp(_S1 + vec2<i32>(i32(1), i32(1)), _S2, last_0), i32(0));
    var _S7 : f32 = weight_0.x;
    return mix(mix((textureLoad((depth_0), ((_S3)).xy, ((_S3)).z)), (textureLoad((depth_0), ((_S4)).xy, ((_S4)).z)), _S7), mix((textureLoad((depth_0), ((_S5)).xy, ((_S5)).z)), (textureLoad((depth_0), ((_S6)).xy, ((_S6)).z)), _S7), weight_0.y);
}

fn DepthBilinear_0( depth_1 : texture_depth_2d,  linear_0 : sampler,  uv_1 : vec2<f32>) -> f32
{
    return DepthBilinearLoaded_0(depth_1, uv_1);
}

fn IsSkyDepth_0( depth_2 : f32) -> bool
{
    return depth_2 <= 0.0f;
}

fn ViewPositionAt_0( uv_2 : vec2<f32>,  depth_3 : f32) -> vec3<f32>
{
    var near_0 : f32 = Globals_0.uUnproject_0.z;
    var far_0 : f32 = Globals_0.uUnproject_0.w;
    var viewZ_0 : f32 = 2.0f * near_0 * far_0 / (far_0 + near_0 - (1.0f - 2.0f * depth_3) * (far_0 - near_0));
    var ndc_0 : vec2<f32> = uv_2 * vec2<f32>(2.0f) - vec2<f32>(1.0f);
    return vec3<f32>(ndc_0.x * viewZ_0 / Globals_0.uUnproject_0.x, -1.0f * (ndc_0.y * viewZ_0) / Globals_0.uUnproject_0.y, viewZ_0);
}

fn ViewFacetNormal_0( uv_3 : vec2<f32>,  viewPosition_0 : vec3<f32>) -> vec3<f32>
{
    var texel_0 : vec2<f32> = vec2<f32>(1.0f) / vec2<f32>(f32(Globals_0.uScreenWidth_0), f32(Globals_0.uScreenHeight_0));
    var _S8 : vec2<f32> = vec2<f32>(texel_0.x, 0.0f);
    var _S9 : vec2<f32> = uv_3 + _S8;
    var right_0 : vec3<f32> = ViewPositionAt_0(_S9, DepthBilinear_0(uSceneDepth_0, uSceneDepthSampler_0, _S9));
    var _S10 : vec2<f32> = uv_3 - _S8;
    var left_0 : vec3<f32> = ViewPositionAt_0(_S10, DepthBilinear_0(uSceneDepth_0, uSceneDepthSampler_0, _S10));
    var _S11 : vec2<f32> = vec2<f32>(0.0f, texel_0.y);
    var _S12 : vec2<f32> = uv_3 + _S11;
    var down_0 : vec3<f32> = ViewPositionAt_0(_S12, DepthBilinear_0(uSceneDepth_0, uSceneDepthSampler_0, _S12));
    var _S13 : vec2<f32> = uv_3 - _S11;
    var up_0 : vec3<f32> = ViewPositionAt_0(_S13, DepthBilinear_0(uSceneDepth_0, uSceneDepthSampler_0, _S13));
    var _S14 : f32 = viewPosition_0.z;
    var alongX_0 : vec3<f32>;
    if((abs(right_0.z - _S14)) < (abs(_S14 - left_0.z)))
    {
        alongX_0 = right_0 - viewPosition_0;
    }
    else
    {
        alongX_0 = viewPosition_0 - left_0;
    }
    var alongY_0 : vec3<f32>;
    if((abs(down_0.z - _S14)) < (abs(_S14 - up_0.z)))
    {
        alongY_0 = down_0 - viewPosition_0;
    }
    else
    {
        alongY_0 = viewPosition_0 - up_0;
    }
    var facet_0 : vec3<f32> = cross(alongX_0, alongY_0);
    var length2_0 : f32 = dot(facet_0, facet_0);
    if(length2_0 <= 9.99999968265522539e-21f)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var facet_1 : vec3<f32> = facet_0 * vec3<f32>(rsqrt_0(length2_0));
    if((dot(facet_1, viewPosition_0)) > 0.0f)
    {
        alongX_0 = (vec3<f32>(0) - facet_1);
    }
    else
    {
        alongX_0 = facet_1;
    }
    return alongX_0;
}

fn GatherNormal_0( normal_0 : vec3<f32>,  eyeToSurface_0 : vec3<f32>,  uv_4 : vec2<f32>,  viewPosition_1 : vec3<f32>) -> vec3<f32>
{
    var toEye_0 : vec3<f32> = (vec3<f32>(0) - normalize(eyeToSurface_0));
    var facing_0 : f32 = dot(normal_0, toEye_0);
    if(facing_0 >= 0.0f)
    {
        return normal_0;
    }
    var viewFacet_0 : vec3<f32> = ViewFacetNormal_0(uv_4, viewPosition_1);
    var facet_2 : vec3<f32> = Globals_0.uViewToWorld0_0 * vec3<f32>(viewFacet_0.x) + Globals_0.uViewToWorld1_0 * vec3<f32>(viewFacet_0.y) + Globals_0.uViewToWorld2_0 * vec3<f32>(viewFacet_0.z);
    var _S15 : bool;
    if((dot(facet_2, facet_2)) < 0.5f)
    {
        _S15 = true;
    }
    else
    {
        _S15 = (dot(normal_0, facet_2)) <= 0.0f;
    }
    if(_S15)
    {
        return (vec3<f32>(0) - normal_0);
    }
    return normalize(normal_0 - vec3<f32>((2.0f * facing_0)) * toEye_0);
}

fn ProbeSurface_0( probe_0 : vec2<i32>,  world_0 : ptr<function, vec3<f32>>,  viewPosition_2 : ptr<function, vec3<f32>>,  worldNormal_0 : ptr<function, vec3<f32>>) -> bool
{
    const _S16 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    (*world_0) = _S16;
    (*viewPosition_2) = _S16;
    (*worldNormal_0) = vec3<f32>(0.0f, 0.0f, 1.0f);
    var uv_5 : vec2<f32> = (vec2<f32>(min(probe_0 * vec2<i32>(Globals_0.uProbeStep_0) + ProbeTileOffset_0(Globals_0.uFrameIndex_0, Globals_0.uProbeStep_0), vec2<i32>(Globals_0.uScreenWidth_0, Globals_0.uScreenHeight_0) - vec2<i32>(i32(1)))) + vec2<f32>(0.5f)) / vec2<f32>(f32(Globals_0.uScreenWidth_0), f32(Globals_0.uScreenHeight_0));
    var depth_4 : f32 = DepthBilinear_0(uSceneDepth_0, uSceneDepthSampler_0, uv_5);
    if(IsSkyDepth_0(depth_4))
    {
        return false;
    }
    var _S17 : vec3<f32> = ViewPositionAt_0(uv_5, depth_4);
    (*viewPosition_2) = _S17;
    (*world_0) = Globals_0.uCameraToCache_0 + Globals_0.uViewToWorld0_0 * vec3<f32>(_S17.x) + Globals_0.uViewToWorld1_0 * vec3<f32>(_S17.y) + Globals_0.uViewToWorld2_0 * vec3<f32>(_S17.z);
    var _S18 : vec3<f32> = normalize((textureSampleLevel((uSceneNormal_0), (uSceneNormalSampler_0), (uv_5), (0.0f))).xyz * vec3<f32>(2.0f) - vec3<f32>(1.0f));
    (*worldNormal_0) = _S18;
    (*worldNormal_0) = GatherNormal_0(_S18, (*world_0) - Globals_0.uCameraToCache_0, uv_5, (*viewPosition_2));
    return true;
}

struct HemisphereBasis_0
{
     tangent_0 : vec3<f32>,
     bitangent_0 : vec3<f32>,
     normal_1 : vec3<f32>,
};

fn BasisAround_0( normal_2 : vec3<f32>) -> HemisphereBasis_0
{
    var basis_0 : HemisphereBasis_0;
    basis_0.normal_1 = normal_2;
    var _S19 : f32 = normal_2.z;
    if(_S19 < -0.99999988079071045f)
    {
        basis_0.tangent_0 = vec3<f32>(0.0f, -1.0f, 0.0f);
        basis_0.bitangent_0 = vec3<f32>(-1.0f, 0.0f, 0.0f);
        return basis_0;
    }
    var a_0 : f32 = 1.0f / (1.0f + _S19);
    var _S20 : f32 = normal_2.x;
    var _S21 : f32 = - _S20;
    var _S22 : f32 = normal_2.y;
    var b_0 : f32 = _S21 * _S22 * a_0;
    basis_0.tangent_0 = vec3<f32>(1.0f - _S20 * _S20 * a_0, b_0, _S21);
    basis_0.bitangent_0 = vec3<f32>(b_0, 1.0f - _S22 * _S22 * a_0, - _S22);
    return basis_0;
}

fn ToView_0( world_1 : vec3<f32>) -> vec3<f32>
{
    return vec3<f32>(dot(Globals_0.uViewToWorld0_0, world_1), dot(Globals_0.uViewToWorld1_0, world_1), dot(Globals_0.uViewToWorld2_0, world_1));
}

struct GatherProbe_0
{
     basis_1 : HemisphereBasis_0,
     viewNormal_0 : vec3<f32>,
     traceFrom_0 : vec3<f32>,
};

fn BeginGather_0( world_2 : vec3<f32>,  normal_3 : vec3<f32>,  viewOrigin_0 : vec3<f32>,  probe_1 : ptr<function, GatherProbe_0>) -> bool
{
    (*probe_1).basis_1 = BasisAround_0(normal_3);
    (*probe_1).viewNormal_0 = ToView_0(normal_3);
    (*probe_1).traceFrom_0 = world_2;
    var _S23 : bool;
    if((Globals_0.uShadowLevels_0) > i32(0))
    {
        _S23 = (Globals_0.uLookupBuckets_0) > i32(0);
    }
    else
    {
        _S23 = false;
    }
    return _S23;
}

fn FrameJitter_0( probeCoord_0 : vec2<i32>,  frame_1 : i32) -> vec2<f32>
{
    var _S24 : vec2<f32> = vec2<f32>(probeCoord_0);
    var phase_0 : u32 = (u32(frame_1) & (u32(3)));
    return fract(vec2<f32>(dot(_S24, vec2<f32>(0.75487768650054932f, 0.56984031200408936f)), dot(_S24, vec2<f32>(-0.56984031200408936f, 0.75487768650054932f))) + vec2<f32>(0.125f) + vec2<f32>(f32(phase_0), f32(((phase_0 * u32(3)) & (u32(3))))) * vec2<f32>(0.25f));
}

fn Orient_0( basis_2 : HemisphereBasis_0,  local_0 : vec3<f32>) -> vec3<f32>
{
    return basis_2.tangent_0 * vec3<f32>(local_0.x) + basis_2.bitangent_0 * vec3<f32>(local_0.y) + basis_2.normal_1 * vec3<f32>(local_0.z);
}

fn ProjectToUv_0( viewPosition_3 : vec3<f32>) -> vec2<f32>
{
    var _S25 : f32 = viewPosition_3.z;
    var _S26 : vec2<f32> = vec2<f32>(0.5f);
    return vec2<f32>(viewPosition_3.x * Globals_0.uUnproject_0.x / _S25, -1.0f * (viewPosition_3.y * Globals_0.uUnproject_0.y) / _S25) * _S26 + _S26;
}

fn CapRayIntensity_0( radiance_0 : vec3<f32>) -> vec3<f32>
{
    var _S27 : f32 = max(radiance_0.x, max(radiance_0.y, radiance_0.z));
    var _S28 : vec3<f32>;
    if(_S27 > (Globals_0.uMaxRayIntensity_0))
    {
        _S28 = radiance_0 * vec3<f32>((Globals_0.uMaxRayIntensity_0 / _S27));
    }
    else
    {
        _S28 = radiance_0;
    }
    return _S28;
}

fn ScreenTraceRadiance_0( viewOrigin_1 : vec3<f32>,  viewNormal_1 : vec3<f32>,  viewDir_0 : vec3<f32>,  radiance_1 : ptr<function, vec3<f32>>) -> bool
{
    var hitFraction_0 : f32;
    (*radiance_1) = vec3<f32>(0.0f, 0.0f, 0.0f);
    var _S29 : bool;
    if((Globals_0.uScreenTraceSteps_0) <= i32(0))
    {
        _S29 = true;
    }
    else
    {
        _S29 = (viewDir_0.z) == 0.0f;
    }
    if(_S29)
    {
        return false;
    }
    var origin_0 : vec3<f32> = viewOrigin_1 + viewNormal_1 * vec3<f32>(0.01999999955296516f);
    var farPoint_0 : vec3<f32> = origin_0 + viewDir_0 * vec3<f32>(Globals_0.uScreenTraceDistance_0);
    var farPoint_1 : vec3<f32>;
    if((farPoint_0.z) < (Globals_0.uUnproject_0.z + 0.00999999977648258f))
    {
        farPoint_1 = origin_0 + viewDir_0 * vec3<f32>(((Globals_0.uUnproject_0.z + 0.00999999977648258f - origin_0.z) / viewDir_0.z));
    }
    else
    {
        farPoint_1 = farPoint_0;
    }
    var _S30 : f32 = farPoint_1.z;
    if(_S30 <= (Globals_0.uUnproject_0.z))
    {
        return false;
    }
    var startUv_0 : vec2<f32> = ProjectToUv_0(origin_0);
    var travel_0 : vec2<f32> = ProjectToUv_0(farPoint_1) - startUv_0;
    var used_0 : i32 = i32(clamp(length(travel_0 / (vec2<f32>(1.0f) / vec2<f32>(f32(Globals_0.uScreenWidth_0), f32(Globals_0.uScreenHeight_0)))), 1.0f, f32(Globals_0.uScreenTraceSteps_0)));
    var stride_0 : f32 = 1.0f / f32(used_0);
    var _S31 : f32 = fract(52.98291778564453125f * fract(dot(startUv_0 * vec2<f32>(f32(Globals_0.uScreenWidth_0), f32(Globals_0.uScreenHeight_0)) + vec2<f32>((5.58823776245117188f * f32(((Globals_0.uFrameIndex_0) & (i32(3)))))), vec2<f32>(0.06711056083440781f, 0.00583714991807938f)))) * stride_0;
    var previous_0 : f32 = 0.0f;
    var i_0 : i32 = i32(1);
    for(;;)
    {
        if(i_0 <= i32(256))
        {
        }
        else
        {
            hitFraction_0 = -1.0f;
            break;
        }
        if(i_0 > used_0)
        {
            hitFraction_0 = -1.0f;
            break;
        }
        var t_0 : f32 = f32(i_0) * stride_0 + _S31;
        if(t_0 > 1.0f)
        {
            hitFraction_0 = -1.0f;
            break;
        }
        var uv_6 : vec2<f32> = startUv_0 + travel_0 * vec2<f32>(t_0);
        if((any((uv_6 < vec2<f32>(0.0f, 0.0f)))))
        {
            _S29 = true;
        }
        else
        {
            _S29 = (any((uv_6 > vec2<f32>(1.0f, 1.0f))));
        }
        if(_S29)
        {
            hitFraction_0 = -1.0f;
            break;
        }
        var _S32 : f32 = origin_0.z;
        var sceneDepth_0 : f32 = ViewPositionAt_0(uv_6, DepthBilinear_0(uSceneDepth_0, uSceneDepthSampler_0, uv_6)).z;
        var difference_0 : f32 = 1.0f / mix(1.0f / _S32, 1.0f / _S30, t_0) - sceneDepth_0;
        var _S33 : bool;
        if(difference_0 > 0.0f)
        {
            _S33 = difference_0 < (Globals_0.uScreenThickness_0 + sceneDepth_0 * 0.01999999955296516f);
        }
        else
        {
            _S33 = false;
        }
        if(_S33)
        {
            hitFraction_0 = previous_0;
            var high_0 : f32 = t_0;
            var refine_0 : i32 = i32(0);
            for(;;)
            {
                if(refine_0 < i32(4))
                {
                }
                else
                {
                    break;
                }
                var mid_0 : f32 = (hitFraction_0 + high_0) * 0.5f;
                var midUv_0 : vec2<f32> = startUv_0 + travel_0 * vec2<f32>(mid_0);
                if((1.0f / mix(1.0f / _S32, 1.0f / _S30, mid_0) - ViewPositionAt_0(midUv_0, DepthBilinear_0(uSceneDepth_0, uSceneDepthSampler_0, midUv_0)).z) > 0.0f)
                {
                    high_0 = mid_0;
                }
                else
                {
                    hitFraction_0 = mid_0;
                }
                refine_0 = refine_0 + i32(1);
            }
            hitFraction_0 = high_0;
            break;
        }
        var _S34 : i32 = i_0 + i32(1);
        previous_0 = t_0;
        i_0 = _S34;
    }
    if(hitFraction_0 <= 0.0f)
    {
        return false;
    }
    var hitUv_0 : vec2<f32> = startUv_0 + travel_0 * vec2<f32>(hitFraction_0);
    var hitNormal_0 : vec3<f32> = ToView_0((textureSampleLevel((uSceneNormal_0), (uSceneNormalSampler_0), (hitUv_0), (0.0f))).xyz * vec3<f32>(2.0f) - vec3<f32>(1.0f));
    if((dot(hitNormal_0, viewDir_0)) >= 0.0f)
    {
        return false;
    }
    var hitView_0 : vec3<f32> = ViewPositionAt_0(hitUv_0, DepthBilinear_0(uSceneDepth_0, uSceneDepthSampler_0, hitUv_0));
    var hitWorld_0 : vec3<f32> = Globals_0.uCameraToCache_0 + Globals_0.uViewToWorld0_0 * vec3<f32>(hitView_0.x) + Globals_0.uViewToWorld1_0 * vec3<f32>(hitView_0.y) + Globals_0.uViewToWorld2_0 * vec3<f32>(hitView_0.z);
    var _S35 : f32 = hitWorld_0.x;
    var _S36 : f32 = hitWorld_0.y;
    var _S37 : f32 = hitWorld_0.z;
    var colourView_0 : vec3<f32> = Globals_0.uColourWorldToView0_0 * vec3<f32>((_S35 - Globals_0.uColourCameraToCache_0.x)) + Globals_0.uColourWorldToView1_0 * vec3<f32>((_S36 - Globals_0.uColourCameraToCache_0.y)) + Globals_0.uColourWorldToView2_0 * vec3<f32>((_S37 - Globals_0.uColourCameraToCache_0.z));
    if((Globals_0.uHasHistory_0) == i32(0))
    {
        _S29 = true;
    }
    else
    {
        _S29 = (colourView_0.z) <= (Globals_0.uUnproject_0.z);
    }
    if(_S29)
    {
        return false;
    }
    var colourUv_0 : vec2<f32> = ProjectToUv_0(colourView_0);
    if((any((colourUv_0 < vec2<f32>(0.0f, 0.0f)))))
    {
        _S29 = true;
    }
    else
    {
        _S29 = (any((colourUv_0 > vec2<f32>(1.0f, 1.0f))));
    }
    if(_S29)
    {
        return false;
    }
    var prevView_0 : vec3<f32> = Globals_0.uPrevWorldToView0_0 * vec3<f32>((_S35 - Globals_0.uPrevCameraToCache_0.x)) + Globals_0.uPrevWorldToView1_0 * vec3<f32>((_S36 - Globals_0.uPrevCameraToCache_0.y)) + Globals_0.uPrevWorldToView2_0 * vec3<f32>((_S37 - Globals_0.uPrevCameraToCache_0.z));
    var _S38 : f32 = prevView_0.z;
    if(_S38 <= (Globals_0.uUnproject_0.z))
    {
        return false;
    }
    var probeFrameUv_0 : vec2<f32> = ProjectToUv_0(prevView_0);
    var probeGrid_0 : vec2<i32> = (vec2<i32>(Globals_0.uScreenWidth_0, Globals_0.uScreenHeight_0) + vec2<i32>((Globals_0.uProbeStep_0 - i32(1)))) / vec2<i32>(Globals_0.uProbeStep_0);
    var _S39 : vec2<i32> = vec2<i32>(probeFrameUv_0 * vec2<f32>(f32(Globals_0.uScreenWidth_0), f32(Globals_0.uScreenHeight_0))) / vec2<i32>(Globals_0.uProbeStep_0);
    var _S40 : vec3<i32> = vec3<i32>(clamp(_S39, vec2<i32>(i32(0), i32(0)), probeGrid_0 - vec2<i32>(i32(1), i32(1))), i32(0));
    var prevProbePos_0 : vec4<f32> = (textureLoad((uPositionHistory_0), ((_S40)).xy, ((_S40)).z));
    var hitWorldNormal_0 : vec3<f32> = normalize(Globals_0.uViewToWorld0_0 * vec3<f32>(hitNormal_0.x) + Globals_0.uViewToWorld1_0 * vec3<f32>(hitNormal_0.y) + Globals_0.uViewToWorld2_0 * vec3<f32>(hitNormal_0.z));
    var probeSpan_0 : f32 = 2.0f * _S38 * f32(Globals_0.uProbeStep_0) / (Globals_0.uUnproject_0.y * f32(Globals_0.uScreenHeight_0));
    if((prevProbePos_0.w) <= 0.0f)
    {
        _S29 = true;
    }
    else
    {
        _S29 = (abs(dot(prevProbePos_0.xyz + Globals_0.uPrevCameraToCache_0 - hitWorld_0, hitWorldNormal_0))) > (max(0.10000000149011612f, 2.0f * probeSpan_0));
    }
    if(_S29)
    {
        return false;
    }
    var hitColour_0 : vec4<f32> = (textureSampleLevel((uSceneColour_0), (uSceneColourSampler_0), (colourUv_0), (0.0f)));
    if((hitColour_0.w) < 0.5f)
    {
        return false;
    }
    (*radiance_1) = CapRayIntensity_0(hitColour_0.xyz);
    return true;
}

fn DistanceAt_0( world_3 : vec3<f32>,  known_0 : ptr<function, bool>,  raw_0 : ptr<function, f32>,  resolved_0 : ptr<function, f32>) -> f32
{
    (*known_0) = false;
    (*raw_0) = 0.0f;
    (*resolved_0) = Globals_0.uClipmapOrigin_0[i32(0)].w;
    var level_0 : i32 = i32(0);
    for(;;)
    {
        if(level_0 < (Globals_0.uShadowLevels_0))
        {
        }
        else
        {
            break;
        }
        var _S41 : f32 = Globals_0.uClipmapOrigin_0[level_0].w;
        var voxel_0 : vec3<f32> = (world_3 - Globals_0.uClipmapOrigin_0[level_0].xyz) / vec3<f32>(_S41);
        var _S42 : bool;
        if((any((voxel_0 < vec3<f32>(0.5f, 0.5f, 0.5f)))))
        {
            _S42 = true;
        }
        else
        {
            _S42 = (any((voxel_0 > vec3<f32>(f32(Globals_0.uShadowResolution_0) - 0.5f, f32(Globals_0.uShadowResolution_0) - 0.5f, f32(Globals_0.uShadowResolution_0) - 0.5f))));
        }
        if(_S42)
        {
            level_0 = level_0 + i32(1);
            continue;
        }
        var uvw_0 : vec3<f32> = vec3<f32>(voxel_0.x / f32(Globals_0.uShadowResolution_0), voxel_0.y / f32(Globals_0.uShadowResolution_0), (f32(level_0) * f32(Globals_0.uShadowResolution_0) + voxel_0.z) / f32(Globals_0.uShadowResolution_0 * Globals_0.uShadowLevels_0));
        (*known_0) = true;
        (*raw_0) = (textureSampleLevel((uClipmaps_0), (uClipmapsSampler_0), (uvw_0), (0.0f))).x;
        (*resolved_0) = _S41;
        return ((*raw_0) * 2.0f - 1.0f) * Globals_0.uClipmapRange_0.data_0[level_0].x;
    }
    return 1.0e+06f;
}

fn DistanceAt_1( world_4 : vec3<f32>,  known_1 : ptr<function, bool>,  raw_1 : ptr<function, f32>,  resolved_1 : ptr<function, f32>) -> f32
{
    (*known_1) = false;
    (*raw_1) = 0.0f;
    (*resolved_1) = Globals_0.uClipmapOrigin_0[i32(0)].w;
    var level_1 : i32 = i32(0);
    for(;;)
    {
        if(level_1 < (Globals_0.uShadowLevels_0))
        {
        }
        else
        {
            break;
        }
        var _S43 : f32 = Globals_0.uClipmapOrigin_0[level_1].w;
        var voxel_1 : vec3<f32> = (world_4 - Globals_0.uClipmapOrigin_0[level_1].xyz) / vec3<f32>(_S43);
        var _S44 : bool;
        if((any((voxel_1 < vec3<f32>(0.5f, 0.5f, 0.5f)))))
        {
            _S44 = true;
        }
        else
        {
            _S44 = (any((voxel_1 > vec3<f32>(f32(Globals_0.uShadowResolution_0) - 0.5f, f32(Globals_0.uShadowResolution_0) - 0.5f, f32(Globals_0.uShadowResolution_0) - 0.5f))));
        }
        if(_S44)
        {
            level_1 = level_1 + i32(1);
            continue;
        }
        var uvw_1 : vec3<f32> = vec3<f32>(voxel_1.x / f32(Globals_0.uShadowResolution_0), voxel_1.y / f32(Globals_0.uShadowResolution_0), (f32(level_1) * f32(Globals_0.uShadowResolution_0) + voxel_1.z) / f32(Globals_0.uShadowResolution_0 * Globals_0.uShadowLevels_0));
        (*known_1) = true;
        (*raw_1) = (textureSampleLevel((uClipmaps_0), (uClipmapsSampler_0), (uvw_1), (0.0f))).x;
        (*resolved_1) = _S43;
        return ((*raw_1) * 2.0f - 1.0f) * Globals_0.uClipmapRange_0.data_0[level_1].x;
    }
    return 1.0e+06f;
}

fn FieldStepHits_0( field_0 : f32,  travelled_0 : f32,  resolved_2 : f32,  hitDistance_0 : ptr<function, f32>) -> bool
{
    var radius_0 : f32 = 0.5f * resolved_2 * saturate(travelled_0 / max(2.0f * resolved_2, 9.99999997475242708e-07f));
    (*hitDistance_0) = max(travelled_0 + field_0 - radius_0, 0.0f);
    return field_0 < radius_0;
}

fn VisibilityAt_0( world_5 : vec3<f32>,  normal_4 : vec3<f32>,  direction_0 : vec3<f32>,  hit_0 : ptr<function, vec3<f32>>) -> f32
{
    (*hit_0) = world_5;
    if((Globals_0.uShadowLevels_0) <= i32(0))
    {
        return 1.0f;
    }
    var _S45 : vec3<f32> = world_5 + normal_4 * vec3<f32>(Globals_0.uClipmapOrigin_0[i32(0)].w) * vec3<f32>(1.5f);
    var _S46 : f32 = Globals_0.uClipmapOrigin_0[i32(0)].w * f32(Globals_0.uShadowResolution_0) * f32((i32(1) << (u32(Globals_0.uShadowLevels_0 - i32(1)))));
    var step_1 : i32 = i32(0);
    var travelled_1 : f32 = 0.0f;
    for(;;)
    {
        var _S47 : bool;
        if(step_1 < i32(64))
        {
            _S47 = travelled_1 < _S46;
        }
        else
        {
            _S47 = false;
        }
        if(_S47)
        {
        }
        else
        {
            break;
        }
        var known_2 : bool;
        var raw_2 : f32;
        var resolved_3 : f32;
        var distance_0 : f32 = DistanceAt_1(_S45 + direction_0 * vec3<f32>(travelled_1), &(known_2), &(raw_2), &(resolved_3));
        if(!known_2)
        {
            return 1.0f;
        }
        var hitDistance_1 : f32;
        var _S48 : bool = FieldStepHits_0(distance_0, travelled_1, resolved_3, &(hitDistance_1));
        if(_S48)
        {
            (*hit_0) = _S45 + direction_0 * vec3<f32>(hitDistance_1);
            return 0.0f;
        }
        var travelled_2 : f32 = travelled_1 + max(distance_0, resolved_3 * 0.25f);
        step_1 = step_1 + i32(1);
        travelled_1 = travelled_2;
    }
    return 1.0f;
}

struct ShelterMap_0
{
     origin_1 : vec2<f32>,
     invCell_0 : f32,
     lowestZ_0 : f32,
     scale_0 : f32,
     headroom_0 : f32,
     reach_0 : f32,
     size_0 : vec2<f32>,
     present_0 : f32,
};

fn TerrainMap_0() -> ShelterMap_0
{
    var m_0 : ShelterMap_0;
    m_0.origin_1 = Globals_0.uTerrainMap0_0.xy;
    m_0.invCell_0 = Globals_0.uTerrainMap0_0.z;
    m_0.present_0 = Globals_0.uTerrainMap0_0.w;
    m_0.size_0 = Globals_0.uTerrainMap1_0.xy;
    m_0.lowestZ_0 = Globals_0.uTerrainMap1_0.z;
    m_0.scale_0 = Globals_0.uTerrainMap1_0.w;
    m_0.headroom_0 = 0.0f;
    m_0.reach_0 = 0.0f;
    return m_0;
}

fn ShelterTexel_0( m_1 : ShelterMap_0,  worldXY_0 : vec2<f32>) -> vec2<i32>
{
    return vec2<i32>(floor((worldXY_0 - m_1.origin_1) * vec2<f32>(m_1.invCell_0)));
}

fn ShelterHolds_0( m_2 : ShelterMap_0,  texel_1 : vec2<i32>) -> bool
{
    var _S49 : bool;
    if((m_2.present_0) > 0.5f)
    {
        _S49 = (texel_1.x) >= i32(0);
    }
    else
    {
        _S49 = false;
    }
    if(_S49)
    {
        _S49 = (texel_1.y) >= i32(0);
    }
    else
    {
        _S49 = false;
    }
    if(_S49)
    {
        _S49 = (texel_1.x) < i32(m_2.size_0.x);
    }
    else
    {
        _S49 = false;
    }
    if(_S49)
    {
        _S49 = (texel_1.y) < i32(m_2.size_0.y);
    }
    else
    {
        _S49 = false;
    }
    return _S49;
}

fn ShelterSurface_0( m_3 : ShelterMap_0,  texel_2 : vec4<f32>) -> f32
{
    var packed_0 : f32 = floor(texel_2.z * 255.0f + 0.5f) + floor(texel_2.y * 255.0f + 0.5f) * 256.0f;
    var _S50 : f32;
    if(packed_0 < 0.5f)
    {
        _S50 = -1.00000001504746622e+30f;
    }
    else
    {
        _S50 = m_3.lowestZ_0 + (packed_0 - 1.0f) * m_3.scale_0;
    }
    return _S50;
}

fn TerrainHeightAt_0( m_4 : ShelterMap_0,  worldXY_1 : vec2<f32>) -> f32
{
    var at_0 : vec2<i32> = ShelterTexel_0(m_4, worldXY_1);
    var _S51 : f32;
    if(ShelterHolds_0(m_4, at_0))
    {
        var _S52 : vec3<i32> = vec3<i32>(at_0, i32(0));
        _S51 = ShelterSurface_0(m_4, (textureLoad((uTerrainHeights_0), ((_S52)).xy, ((_S52)).z)));
    }
    else
    {
        _S51 = -1.00000001504746622e+30f;
    }
    return _S51;
}

fn TerrainHitDistance_0( absoluteOrigin_0 : vec3<f32>,  direction_1 : vec3<f32>,  reach_1 : f32,  wanted_0 : f32) -> f32
{
    var m_5 : ShelterMap_0 = TerrainMap_0();
    var _S53 : bool;
    if((m_5.present_0) < 0.5f)
    {
        _S53 = true;
    }
    else
    {
        _S53 = (direction_1.z) > -0.00999999977648258f;
    }
    if(_S53)
    {
        _S53 = true;
    }
    else
    {
        _S53 = (m_5.invCell_0) <= 0.0f;
    }
    if(_S53)
    {
        return -1.0f;
    }
    var _S54 : f32 = 0.5f / m_5.invCell_0;
    var previous_1 : f32 = 0.0f;
    var i_1 : i32 = i32(1);
    for(;;)
    {
        if(i_1 <= i32(64))
        {
        }
        else
        {
            break;
        }
        var _S55 : f32 = min(f32(i_1) * _S54, reach_1);
        var at_1 : vec3<f32> = absoluteOrigin_0 + direction_1 * vec3<f32>(_S55);
        if((at_1.z) <= (TerrainHeightAt_0(m_5, at_1.xy)))
        {
            var low_0 : f32 = previous_1;
            var high_1 : f32 = _S55;
            var refine_1 : i32 = i32(0);
            for(;;)
            {
                if(refine_1 < i32(4))
                {
                }
                else
                {
                    break;
                }
                var middle_0 : f32 = (low_0 + high_1) * 0.5f;
                var probe_2 : vec3<f32> = absoluteOrigin_0 + direction_1 * vec3<f32>(middle_0);
                if((probe_2.z) <= (TerrainHeightAt_0(m_5, probe_2.xy)))
                {
                    high_1 = middle_0;
                }
                else
                {
                    low_0 = middle_0;
                }
                refine_1 = refine_1 + i32(1);
            }
            return high_1;
        }
        if(_S55 >= reach_1)
        {
            break;
        }
        if(_S55 >= wanted_0)
        {
            break;
        }
        var _S56 : i32 = i_1 + i32(1);
        previous_1 = _S55;
        i_1 = _S56;
    }
    return -1.0f;
}

fn LookupBucket_0( cell_0 : vec3<i32>) -> i32
{
    return i32(((((((u32(cell_0.x) * u32(2376512323)) ^ ((u32(cell_0.y) * u32(3625334849))))) ^ ((u32(cell_0.z) * u32(3407524639))))) & (u32(Globals_0.uLookupBuckets_0 - i32(1)))));
}

fn MoverPages_0( headers_0 : i32,  index_0 : i32,  world_6 : vec3<f32>,  bias_0 : f32) -> vec2<i32>
{
    var at_2 : i32 = headers_0 + index_0 * i32(6);
    var reach_2 : f32 = (bitcast<f32>((uCellPages_0[at_2 + i32(3)]))) + bias_0;
    var toCentre_0 : vec3<f32> = world_6 - vec3<f32>((bitcast<f32>((uCellPages_0[at_2]))), (bitcast<f32>((uCellPages_0[at_2 + i32(1)]))), (bitcast<f32>((uCellPages_0[at_2 + i32(2)]))));
    var _S57 : vec2<i32>;
    if((dot(toCentre_0, toCentre_0)) > (reach_2 * reach_2))
    {
        _S57 = vec2<i32>(i32(0), i32(0));
    }
    else
    {
        _S57 = vec2<i32>(uCellPages_0[at_2 + i32(4)], uCellPages_0[at_2 + i32(5)]);
    }
    return _S57;
}

fn ProjectOntoCard_0( page_0 : i32,  world_7 : vec3<f32>,  directionW_0 : vec3<f32>,  across_0 : ptr<function, vec2<f32>>,  halfSize_0 : ptr<function, vec2<f32>>,  behind_0 : ptr<function, f32>,  depth_5 : ptr<function, f32>,  facing_1 : ptr<function, vec3<f32>>,  directionLocal_0 : ptr<function, vec3<f32>>,  litRect_0 : ptr<function, vec4<f32>>,  cardPage_0 : ptr<function, vec4<f32>>)
{
    var _S58 : i32 = page_0 * i32(10);
    (*litRect_0) = uPages_0[_S58];
    (*cardPage_0) = uPages_0[_S58 + i32(1)];
    var centreAndHalfWidth_0 : vec4<f32> = uPages_0[_S58 + i32(2)];
    var rightAndHalfHeight_0 : vec4<f32> = uPages_0[_S58 + i32(3)];
    var upAndDepth_0 : vec4<f32> = uPages_0[_S58 + i32(4)];
    var direction_2 : vec4<f32> = uPages_0[_S58 + i32(5)];
    var row0_0 : vec4<f32> = uPages_0[_S58 + i32(6)];
    var row1_0 : vec4<f32> = uPages_0[_S58 + i32(7)];
    var row2_0 : vec4<f32> = uPages_0[_S58 + i32(8)];
    var delta_0 : vec3<f32> = world_7 - vec3<f32>(row0_0.w, row1_0.w, row2_0.w);
    var _S59 : vec3<f32> = row0_0.xyz;
    var _S60 : vec3<f32> = row1_0.xyz;
    var _S61 : vec3<f32> = row2_0.xyz;
    var local_1 : vec3<f32> = vec3<f32>(dot(_S59, delta_0), dot(_S60, delta_0), dot(_S61, delta_0));
    (*directionLocal_0) = vec3<f32>(dot(_S59, directionW_0), dot(_S60, directionW_0), dot(_S61, directionW_0));
    var relative_0 : vec3<f32> = local_1 - centreAndHalfWidth_0.xyz;
    var _S62 : vec2<f32> = max(vec2<f32>(centreAndHalfWidth_0.w, rightAndHalfHeight_0.w), vec2<f32>(9.99999997475242708e-07f, 9.99999997475242708e-07f));
    (*halfSize_0) = _S62;
    (*across_0) = vec2<f32>(dot(relative_0, rightAndHalfHeight_0.xyz), dot(relative_0, upAndDepth_0.xyz)) / _S62;
    var _S63 : vec3<f32> = direction_2.xyz;
    (*behind_0) = - dot(relative_0, _S63);
    (*depth_5) = upAndDepth_0.w;
    (*facing_1) = _S63;
    return;
}

fn SampleCardsAndAlbedoWithin_0( world_8 : vec3<f32>,  normalW_0 : vec3<f32>,  bias_1 : f32,  radiance_2 : ptr<function, vec3<f32>>,  albedo_0 : ptr<function, vec3<f32>>) -> bool
{
    const _S64 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    (*radiance_2) = _S64;
    (*albedo_0) = _S64;
    if((Globals_0.uLookupBuckets_0) <= i32(0))
    {
        return false;
    }
    var _S65 : vec2<i32> = uCells_0[LookupBucket_0(vec3<i32>(floor((world_8 - Globals_0.uLookupMin_0) / vec3<f32>(Globals_0.uLookupCell_0))))];
    var albedoWidth_0 : u32;
    var albedoHeight_0 : u32;
    {var dim = textureDimensions((uAlbedo_0));((albedoWidth_0)) = dim.x;((albedoHeight_0)) = dim.y;};
    var _S66 : vec2<f32> = vec2<f32>(f32(albedoWidth_0), f32(albedoHeight_0));
    var _S67 : vec2<i32> = uCells_0[Globals_0.uLookupBuckets_0];
    var walk_0 : i32 = i32(0);
    var weightSum_0 : f32 = 0.0f;
    for(;;)
    {
        if(walk_0 <= (_S67.y))
        {
        }
        else
        {
            break;
        }
        var _S68 : bool = walk_0 == i32(0);
        var _S69 : vec2<i32>;
        if(_S68)
        {
            _S69 = _S65;
        }
        else
        {
            _S69 = MoverPages_0(_S67.x, walk_0 - i32(1), world_8, bias_1);
        }
        var slot_0 : i32 = i32(0);
        var weightSum_1 : f32 = weightSum_0;
        for(;;)
        {
            if(slot_0 < (_S69.y))
            {
            }
            else
            {
                break;
            }
            var page_1 : i32 = uCellPages_0[_S69.x + slot_0];
            var _S70 : i32 = uCellPages_0[_S69.x + slot_0] * i32(10);
            if(((uPages_0[_S70 + i32(5)].w) > 0.5f) == _S68)
            {
                slot_0 = slot_0 + i32(1);
                continue;
            }
            var bound_0 : vec4<f32> = uPages_0[_S70 + i32(9)];
            var toCentre_1 : vec3<f32> = world_8 - bound_0.xyz;
            var reach_3 : f32 = bound_0.w + bias_1;
            if((dot(toCentre_1, toCentre_1)) > (reach_3 * reach_3))
            {
                slot_0 = slot_0 + i32(1);
                continue;
            }
            var across_1 : vec2<f32>;
            var halfSize_1 : vec2<f32>;
            var behind_1 : f32;
            var depth_6 : f32;
            var facing_2 : vec3<f32>;
            var normalLocal_0 : vec3<f32>;
            var litRect_1 : vec4<f32>;
            var cardPage_1 : vec4<f32>;
            ProjectOntoCard_0(page_1, world_8, normalW_0, &(across_1), &(halfSize_1), &(behind_1), &(depth_6), &(facing_2), &(normalLocal_0), &(litRect_1), &(cardPage_1));
            var towards_0 : f32 = dot(facing_2, normalLocal_0);
            if(towards_0 < 0.10000000149011612f)
            {
                slot_0 = slot_0 + i32(1);
                continue;
            }
            var squareness_0 : f32 = towards_0 * towards_0;
            var slack_0 : f32 = 0.5f * bias_1;
            var acrossSlack_0 : vec2<f32> = vec2<f32>(slack_0) / halfSize_1;
            var _S71 : bool;
            if((abs(across_1.x)) > (1.0f + acrossSlack_0.x))
            {
                _S71 = true;
            }
            else
            {
                _S71 = (abs(across_1.y)) > (1.0f + acrossSlack_0.y);
            }
            if(_S71)
            {
                slot_0 = slot_0 + i32(1);
                continue;
            }
            var _S72 : bool;
            if(behind_1 < (- slack_0))
            {
                _S72 = true;
            }
            else
            {
                _S72 = behind_1 > (depth_6 + slack_0);
            }
            if(_S72)
            {
                slot_0 = slot_0 + i32(1);
                continue;
            }
            var _S73 : vec2<f32> = vec2<f32>(0.5f);
            var atlasAt_0 : vec2<f32> = cardPage_1.xy + (clamp(across_1, vec2<f32>(-1.0f, -1.0f), vec2<f32>(1.0f, 1.0f)) * _S73 + _S73) * cardPage_1.zw - _S73;
            var lowCorner_0 : vec2<f32> = floor(atlasAt_0);
            var _S74 : vec2<f32> = atlasAt_0 - lowCorner_0;
            var _S75 : vec2<f32> = litRect_1.zw / max(cardPage_1.zw, vec2<f32>(9.99999997475242708e-07f, 9.99999997475242708e-07f));
            var _S76 : f32 = behind_1 / max(depth_6, 9.99999997475242708e-07f);
            var _S77 : f32 = bias_1 / max(0.5f * depth_6, 9.99999997475242708e-07f);
            var taps_0 : vec4<f32> = vec4<f32>(0.0f, 0.0f, 0.0f, 0.0f);
            var tapLight_0 : array<vec3<f32>, i32(4)>;
            var tapAlbedo_0 : array<vec3<f32>, i32(4)>;
            var tap_0 : i32 = i32(0);
            for(;;)
            {
                if(tap_0 < i32(4))
                {
                }
                else
                {
                    break;
                }
                var step_2 : vec2<f32> = vec2<f32>(f32((tap_0 & (i32(1)))), f32((tap_0 >> (u32(1)))));
                var _S78 : vec2<f32> = lowCorner_0 + step_2 + _S73;
                var centre_0 : vec2<f32> = _S78 / _S66;
                var photographed_0 : vec4<f32> = (textureSampleLevel((uAlbedo_0), (uAlbedoSampler_0), (centre_0), (0.0f)));
                var written_0 : f32;
                if((photographed_0.w) >= 0.5f)
                {
                    written_0 = 1.0f;
                }
                else
                {
                    written_0 = 0.0f;
                }
                tapAlbedo_0[tap_0] = photographed_0.xyz;
                var bilinear2_0 : vec2<f32> = mix(vec2<f32>(1.0f) - _S74, _S74, step_2);
                taps_0[tap_0] = bilinear2_0.x * bilinear2_0.y * written_0 * (1.0f - saturate((abs(_S76 - (textureSampleLevel((uDepth_0), (uDepthSampler_0), (centre_0), (0.0f))).x) - _S77) / (0.25f * _S77)));
                tapLight_0[tap_0] = (textureSampleLevel((uFinal_0), (uFinalSampler_0), ((floor(litRect_1.xy + (_S78 - cardPage_1.xy) * _S75) + _S73) / Globals_0.uAtlasSize_0.xy), (0.0f))).xyz;
                tap_0 = tap_0 + i32(1);
            }
            var coverage_0 : f32 = taps_0.x + taps_0.y + taps_0.z + taps_0.w;
            var cardWeight_0 : f32 = squareness_0 * coverage_0;
            if(cardWeight_0 <= 0.0f)
            {
                slot_0 = slot_0 + i32(1);
                continue;
            }
            var _S79 : vec3<f32> = vec3<f32>(coverage_0);
            var _S80 : vec3<f32> = vec3<f32>(cardWeight_0);
            (*radiance_2) = (*radiance_2) + max((tapLight_0[i32(0)] * vec3<f32>(taps_0.x) + tapLight_0[i32(1)] * vec3<f32>(taps_0.y) + tapLight_0[i32(2)] * vec3<f32>(taps_0.z) + tapLight_0[i32(3)] * vec3<f32>(taps_0.w)) / _S79, _S64) * _S80;
            (*albedo_0) = (*albedo_0) + (tapAlbedo_0[i32(0)] * vec3<f32>(taps_0.x) + tapAlbedo_0[i32(1)] * vec3<f32>(taps_0.y) + tapAlbedo_0[i32(2)] * vec3<f32>(taps_0.z) + tapAlbedo_0[i32(3)] * vec3<f32>(taps_0.w)) / _S79 * _S80;
            weightSum_1 = weightSum_1 + cardWeight_0;
            slot_0 = slot_0 + i32(1);
        }
        walk_0 = walk_0 + i32(1);
        weightSum_0 = weightSum_1;
    }
    if(weightSum_0 <= 0.0f)
    {
        (*radiance_2) = _S64;
        return false;
    }
    (*radiance_2) = (*radiance_2) / vec3<f32>(weightSum_0);
    (*albedo_0) = (*albedo_0) / vec3<f32>(weightSum_0);
    return true;
}

fn SampleCardsWithin_0( world_9 : vec3<f32>,  normalW_1 : vec3<f32>,  bias_2 : f32,  radiance_3 : ptr<function, vec3<f32>>) -> bool
{
    var albedo_1 : vec3<f32>;
    var _S81 : bool = SampleCardsAndAlbedoWithin_0(world_9, normalW_1, bias_2, &((*radiance_3)), &(albedo_1));
    return _S81;
}

fn ShelterCovers_0( m_6 : ShelterMap_0,  surfaceZ_0 : f32,  worldZ_0 : f32) -> bool
{
    var _S82 : bool;
    if(surfaceZ_0 > (worldZ_0 + m_6.headroom_0))
    {
        _S82 = surfaceZ_0 < (worldZ_0 + m_6.reach_0);
    }
    else
    {
        _S82 = false;
    }
    return _S82;
}

fn UnderRoof_0( worldPoint_0 : vec3<f32>) -> bool
{
    var m_7 : ShelterMap_0;
    m_7.origin_1 = Globals_0.uShelterMap0_0.xy;
    m_7.invCell_0 = Globals_0.uShelterMap0_0.z;
    m_7.present_0 = Globals_0.uShelterMap0_0.w;
    m_7.size_0 = Globals_0.uShelterMap1_0.xy;
    m_7.lowestZ_0 = Globals_0.uShelterMap1_0.z;
    m_7.scale_0 = Globals_0.uShelterMap1_0.w;
    m_7.headroom_0 = Globals_0.uShelterMap2_0.x;
    m_7.reach_0 = Globals_0.uShelterMap2_0.y;
    var at_3 : vec2<i32> = ShelterTexel_0(m_7, worldPoint_0.xy);
    if(!ShelterHolds_0(m_7, at_3))
    {
        return false;
    }
    var _S83 : vec3<i32> = vec3<i32>(at_3, i32(0));
    return ShelterCovers_0(m_7, ShelterSurface_0(m_7, (textureLoad((uRoofs_0), ((_S83)).xy, ((_S83)).z))), worldPoint_0.z);
}

fn SurfaceNormalAt_0( hit_1 : vec3<f32>) -> vec3<f32>
{
    var known_3 : bool;
    var raw_3 : f32;
    var resolved_4 : f32;
    var _S84 : f32 = DistanceAt_0(hit_1, &(known_3), &(raw_3), &(resolved_4));
    if(!known_3)
    {
        return vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    var h_0 : f32 = 0.5f * resolved_4;
    var _S85 : vec3<f32> = vec3<f32>(h_0, 0.0f, 0.0f);
    var k_0 : bool;
    var r_0 : f32;
    var v_0 : f32;
    var _S86 : f32 = DistanceAt_0(hit_1 + _S85, &(k_0), &(r_0), &(v_0));
    var _S87 : f32 = DistanceAt_0(hit_1 - _S85, &(k_0), &(r_0), &(v_0));
    var _S88 : f32 = _S86 - _S87;
    var _S89 : vec3<f32> = vec3<f32>(0.0f, h_0, 0.0f);
    var _S90 : f32 = DistanceAt_0(hit_1 + _S89, &(k_0), &(r_0), &(v_0));
    var _S91 : f32 = DistanceAt_0(hit_1 - _S89, &(k_0), &(r_0), &(v_0));
    var _S92 : f32 = _S90 - _S91;
    var _S93 : vec3<f32> = vec3<f32>(0.0f, 0.0f, h_0);
    var _S94 : f32 = DistanceAt_0(hit_1 + _S93, &(k_0), &(r_0), &(v_0));
    var _S95 : f32 = DistanceAt_0(hit_1 - _S93, &(k_0), &(r_0), &(v_0));
    var gradient_0 : vec3<f32> = vec3<f32>(_S88, _S92, _S94 - _S95);
    var length2_1 : f32 = dot(gradient_0, gradient_0);
    var _S96 : vec3<f32>;
    if(length2_1 < 1.00000001335143196e-10f)
    {
        _S96 = vec3<f32>(0.0f, 0.0f, 0.0f);
    }
    else
    {
        _S96 = gradient_0 * vec3<f32>(rsqrt_0(length2_1));
    }
    return _S96;
}

fn LookupCardWithin_0( world_10 : vec3<f32>,  arrivingW_0 : vec3<f32>,  skin_0 : f32,  found_0 : ptr<function, vec2<f32>>,  litFound_0 : ptr<function, vec2<f32>>,  agreement_0 : ptr<function, f32>,  cardDepth_0 : ptr<function, f32>) -> bool
{
    (*cardDepth_0) = 0.0f;
    const _S97 : vec2<f32> = vec2<f32>(0.0f, 0.0f);
    (*found_0) = _S97;
    (*litFound_0) = _S97;
    (*agreement_0) = 1.0e+09f;
    if((Globals_0.uLookupBuckets_0) <= i32(0))
    {
        return false;
    }
    var _S98 : vec2<i32> = uCells_0[LookupBucket_0(vec3<i32>(floor((world_10 - Globals_0.uLookupMin_0) / vec3<f32>(Globals_0.uLookupCell_0))))];
    var albedoWidth_1 : u32;
    var albedoHeight_1 : u32;
    {var dim = textureDimensions((uAlbedo_0));((albedoWidth_1)) = dim.x;((albedoHeight_1)) = dim.y;};
    var _S99 : vec2<f32> = vec2<f32>(f32(albedoWidth_1), f32(albedoHeight_1));
    var _S100 : vec2<i32> = uCells_0[Globals_0.uLookupBuckets_0];
    var settled_0 : bool = false;
    var anyFound_0 : bool = false;
    var walk_1 : i32 = i32(0);
    for(;;)
    {
        var _S101 : bool;
        if(walk_1 <= (_S100.y))
        {
            _S101 = !settled_0;
        }
        else
        {
            _S101 = false;
        }
        if(_S101)
        {
        }
        else
        {
            break;
        }
        var _S102 : bool = walk_1 == i32(0);
        var _S103 : vec2<i32>;
        if(_S102)
        {
            _S103 = _S98;
        }
        else
        {
            _S103 = MoverPages_0(_S100.x, walk_1 - i32(1), world_10, 0.0f);
        }
        var settled_1 : bool = settled_0;
        var anyFound_1 : bool = anyFound_0;
        var slot_1 : i32 = i32(0);
        for(;;)
        {
            var _S104 : bool;
            if(slot_1 < (_S103.y))
            {
                _S104 = !settled_1;
            }
            else
            {
                _S104 = false;
            }
            if(_S104)
            {
            }
            else
            {
                break;
            }
            var page_2 : i32 = uCellPages_0[_S103.x + slot_1];
            var _S105 : i32 = uCellPages_0[_S103.x + slot_1] * i32(10);
            if(((uPages_0[_S105 + i32(5)].w) > 0.5f) == _S102)
            {
                slot_1 = slot_1 + i32(1);
                continue;
            }
            var bound_1 : vec4<f32> = uPages_0[_S105 + i32(9)];
            var toCentre_2 : vec3<f32> = world_10 - bound_1.xyz;
            var _S106 : f32 = bound_1.w;
            if((dot(toCentre_2, toCentre_2)) > (_S106 * _S106))
            {
                slot_1 = slot_1 + i32(1);
                continue;
            }
            var across_2 : vec2<f32>;
            var halfSize_2 : vec2<f32>;
            var behind_2 : f32;
            var depth_7 : f32;
            var facing_3 : vec3<f32>;
            var arrivingLocal_0 : vec3<f32>;
            var litRect_2 : vec4<f32>;
            var cardPage_2 : vec4<f32>;
            ProjectOntoCard_0(page_2, world_10, (vec3<f32>(0) - arrivingW_0), &(across_2), &(halfSize_2), &(behind_2), &(depth_7), &(facing_3), &(arrivingLocal_0), &(litRect_2), &(cardPage_2));
            var _S107 : bool;
            if((abs(across_2.x)) > 1.0f)
            {
                _S107 = true;
            }
            else
            {
                _S107 = (abs(across_2.y)) > 1.0f;
            }
            if(_S107)
            {
                slot_1 = slot_1 + i32(1);
                continue;
            }
            var _S108 : bool;
            if((dot(arrivingW_0, arrivingW_0)) > 0.5f)
            {
                _S108 = (dot(facing_3, arrivingLocal_0)) < -0.05000000074505806f;
            }
            else
            {
                _S108 = false;
            }
            if(_S108)
            {
                slot_1 = slot_1 + i32(1);
                continue;
            }
            var _S109 : bool;
            if(behind_2 < (- skin_0))
            {
                _S109 = true;
            }
            else
            {
                _S109 = behind_2 > (depth_7 + skin_0);
            }
            if(_S109)
            {
                slot_1 = slot_1 + i32(1);
                continue;
            }
            var _S110 : vec2<f32> = vec2<f32>(0.5f);
            var uv_7 : vec2<f32> = across_2 * _S110 + _S110;
            var texel_3 : vec2<f32> = (cardPage_2.xy + uv_7 * cardPage_2.zw) / _S99;
            if(((textureSampleLevel((uAlbedo_0), (uAlbedoSampler_0), (texel_3), (0.0f))).w) < 0.5f)
            {
                slot_1 = slot_1 + i32(1);
                continue;
            }
            var error_0 : f32 = abs((textureSampleLevel((uDepth_0), (uDepthSampler_0), (texel_3), (0.0f))).x * depth_7 - behind_2);
            var settled_2 : bool;
            var anyFound_2 : bool;
            if(error_0 < (*agreement_0))
            {
                (*agreement_0) = error_0;
                (*cardDepth_0) = depth_7;
                (*found_0) = texel_3;
                var _S111 : bool = error_0 < 0.01999999955296516f;
                (*litFound_0) = (litRect_2.xy + uv_7 * litRect_2.zw) / Globals_0.uAtlasSize_0.xy;
                settled_2 = _S111;
                anyFound_2 = true;
            }
            else
            {
                settled_2 = settled_1;
                anyFound_2 = anyFound_1;
            }
            settled_1 = settled_2;
            anyFound_1 = anyFound_2;
            slot_1 = slot_1 + i32(1);
        }
        var _S112 : i32 = walk_1 + i32(1);
        settled_0 = settled_1;
        anyFound_0 = anyFound_1;
        walk_1 = _S112;
    }
    return anyFound_0;
}

fn LookupCardHit_0( world_11 : vec3<f32>,  rayDirection_0 : vec3<f32>,  found_1 : ptr<function, vec2<f32>>,  litFound_1 : ptr<function, vec2<f32>>,  agreement_1 : ptr<function, f32>) -> bool
{
    var depth_8 : f32;
    var _S113 : bool = LookupCardWithin_0(world_11, rayDirection_0, 0.25f, &((*found_1)), &((*litFound_1)), &((*agreement_1)), &(depth_8));
    return _S113;
}

fn LookupCardHit_1( world_12 : vec3<f32>,  rayDirection_1 : vec3<f32>,  found_2 : ptr<function, vec2<f32>>,  litFound_2 : ptr<function, vec2<f32>>,  agreement_2 : ptr<function, f32>) -> bool
{
    var depth_9 : f32;
    var _S114 : bool = LookupCardWithin_0(world_12, rayDirection_1, 0.25f, &((*found_2)), &((*litFound_2)), &((*agreement_2)), &(depth_9));
    return _S114;
}

fn SkyRadiance_0( direction_3 : vec3<f32>) -> vec3<f32>
{
    if((Globals_0.uSkyShValid_0) == i32(0))
    {
        return Globals_0.uSkyColour_0;
    }
    var n_0 : vec4<f32> = vec4<f32>(direction_3, 1.0f);
    var q_0 : vec4<f32> = n_0.xyzz * n_0.yzzx;
    var _S115 : f32 = direction_3.x;
    var _S116 : f32 = direction_3.y;
    return max(vec3<f32>(0.0f, 0.0f, 0.0f), vec3<f32>(dot(Globals_0.uSkySh_0[i32(0)], n_0), dot(Globals_0.uSkySh_0[i32(1)], n_0), dot(Globals_0.uSkySh_0[i32(2)], n_0)) + vec3<f32>(dot(Globals_0.uSkySh_0[i32(3)], q_0), dot(Globals_0.uSkySh_0[i32(4)], q_0), dot(Globals_0.uSkySh_0[i32(5)], q_0)) + Globals_0.uSkySh_0[i32(6)].xyz * vec3<f32>((_S115 * _S115 - _S116 * _S116)));
}

struct GatherRay_0
{
     radiance_4 : vec3<f32>,
     weight_1 : f32,
     surface_0 : vec3<f32>,
     surfaceWeight_0 : f32,
     open_0 : vec3<f32>,
     unplaced_0 : f32,
     hasSurface_0 : bool,
     hasOpen_0 : bool,
     hasUnplaced_0 : bool,
};

fn GatherOneRay_0( probe_3 : GatherProbe_0,  world_13 : vec3<f32>,  normal_5 : vec3<f32>,  viewOrigin_2 : vec3<f32>,  jitter_0 : vec2<f32>,  ray_0 : i32) -> GatherRay_0
{
    var result_0 : GatherRay_0;
    const _S117 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    result_0.radiance_4 = _S117;
    result_0.weight_1 = 0.0f;
    result_0.surface_0 = _S117;
    result_0.surfaceWeight_0 = 0.0f;
    result_0.open_0 = _S117;
    result_0.unplaced_0 = 0.0f;
    result_0.hasSurface_0 = false;
    result_0.hasOpen_0 = false;
    result_0.hasUnplaced_0 = false;
    var _S118 : f32 = f32(ray_0 % i32(4));
    var _S119 : f32 = f32(ray_0 / i32(4));
    var _S120 : vec2<f32> = vec2<f32>(4.0f);
    var probeUv_0 : vec2<f32> = (vec2<f32>(_S118, _S119) + fract(jitter_0 + vec2<f32>(_S119, _S118) / _S120)) / _S120;
    var phi_0 : f32 = 6.28318548202514648f * probeUv_0.x;
    var cosTheta_0 : f32 = sqrt(probeUv_0.y);
    var sinTheta_0 : f32 = sqrt(max(0.0f, 1.0f - cosTheta_0 * cosTheta_0));
    var direction_4 : vec3<f32> = Orient_0(probe_3.basis_1, vec3<f32>(sinTheta_0 * cos(phi_0), sinTheta_0 * sin(phi_0), cosTheta_0));
    var source_0 : i32;
    var radiance_5 : vec3<f32>;
    var resolved_5 : bool;
    if((Globals_0.uScreenTraceSteps_0) > i32(0))
    {
        var screenRadiance_0 : vec3<f32>;
        var _S121 : bool = ScreenTraceRadiance_0(viewOrigin_2, probe_3.viewNormal_0, ToView_0(direction_4), &(screenRadiance_0));
        if(_S121)
        {
            source_0 = i32(1);
            radiance_5 = screenRadiance_0;
        }
        else
        {
            source_0 = i32(0);
            radiance_5 = _S117;
        }
        resolved_5 = _S121;
    }
    else
    {
        resolved_5 = false;
        source_0 = i32(0);
        radiance_5 = _S117;
    }
    var weight_2 : f32;
    if(!resolved_5)
    {
        var hit_2 : vec3<f32>;
        var _S122 : f32 = VisibilityAt_0(probe_3.traceFrom_0, normal_5, direction_4, &(hit_2));
        var fieldHit_0 : bool = _S122 <= 0.5f;
        var terrainFrom_0 : vec3<f32> = world_13 + normal_5 * vec3<f32>(0.10000000149011612f);
        var fieldT_0 : f32;
        if(fieldHit_0)
        {
            fieldT_0 = length(hit_2 - world_13);
        }
        else
        {
            fieldT_0 = 1.00000001504746622e+30f;
        }
        var terrainT_0 : f32 = TerrainHitDistance_0(terrainFrom_0 + Globals_0.uTraceOrigin_0, direction_4, 32.0f, fieldT_0);
        var fieldHit_1 : bool;
        if(terrainT_0 >= 0.0f)
        {
            if(!fieldHit_0)
            {
                fieldHit_1 = true;
            }
            else
            {
                fieldHit_1 = fieldT_0 > terrainT_0;
            }
        }
        else
        {
            fieldHit_1 = false;
        }
        if(fieldHit_1)
        {
            var terrainLight_0 : vec3<f32>;
            var _S123 : bool = SampleCardsWithin_0(terrainFrom_0 + direction_4 * vec3<f32>(terrainT_0), vec3<f32>(0.0f, 0.0f, 1.0f), 0.5f * Globals_0.uClipmapOrigin_0[i32(0)].w, &(terrainLight_0));
            if(_S123)
            {
                var radiance_6 : vec3<f32> = terrainLight_0 * vec3<f32>(Globals_0.uBounceScale_0);
                result_0.surface_0 = CapRayIntensity_0(radiance_6);
                result_0.surfaceWeight_0 = 1.0f;
                result_0.hasSurface_0 = true;
                resolved_5 = true;
                source_0 = i32(2);
                radiance_5 = radiance_6;
            }
            fieldHit_1 = false;
        }
        else
        {
            fieldHit_1 = fieldHit_0;
        }
        if(resolved_5)
        {
            weight_2 = 1.0f;
        }
        else
        {
            if(fieldHit_1)
            {
                var found_3 : vec2<f32>;
                var litFound_3 : vec2<f32>;
                var agreement_3 : f32;
                var finest_0 : f32 = Globals_0.uClipmapOrigin_0[i32(0)].w;
                var _S124 : f32 = 1.5f * finest_0;
                var _S125 : f32 = smoothstep(_S124, 2.0f * finest_0, length(hit_2 - world_13)) * smoothstep(0.75f * finest_0, _S124, dot(hit_2 - world_13, normal_5));
                if(!UnderRoof_0(world_13 + Globals_0.uTraceOrigin_0))
                {
                    resolved_5 = UnderRoof_0(hit_2 + Globals_0.uTraceOrigin_0);
                }
                else
                {
                    resolved_5 = false;
                }
                var near_1 : f32;
                if(resolved_5)
                {
                    result_0.unplaced_0 = result_0.unplaced_0 + 1.0f;
                    result_0.hasUnplaced_0 = true;
                    near_1 = 0.0f;
                }
                else
                {
                    near_1 = _S125;
                }
                var hitNormal_1 : vec3<f32>;
                if(near_1 > 0.0f)
                {
                    var hitNormal_2 : vec3<f32> = SurfaceNormalAt_0(hit_2);
                    if((dot(hitNormal_2, direction_4)) > 0.0f)
                    {
                        hitNormal_1 = (vec3<f32>(0) - hitNormal_2);
                    }
                    else
                    {
                        hitNormal_1 = hitNormal_2;
                    }
                }
                else
                {
                    hitNormal_1 = _S117;
                }
                var filtered_0 : vec3<f32>;
                if(near_1 <= 0.0f)
                {
                    weight_2 = 0.0f;
                }
                else
                {
                    if((dot(hitNormal_1, hitNormal_1)) > 0.5f)
                    {
                        var _S126 : bool = SampleCardsWithin_0(hit_2, hitNormal_1, 0.5f * finest_0, &(filtered_0));
                        resolved_5 = _S126;
                    }
                    else
                    {
                        resolved_5 = false;
                    }
                    if(resolved_5)
                    {
                        var radiance_7 : vec3<f32> = filtered_0 * vec3<f32>(Globals_0.uBounceScale_0);
                        result_0.surface_0 = CapRayIntensity_0(radiance_7);
                        result_0.surfaceWeight_0 = near_1;
                        result_0.hasSurface_0 = true;
                        source_0 = i32(2);
                        radiance_5 = radiance_7;
                        weight_2 = near_1;
                    }
                    else
                    {
                        var _S127 : bool = LookupCardHit_0(hit_2, direction_4, &(found_3), &(litFound_3), &(agreement_3));
                        if(_S127)
                        {
                            var radiance_8 : vec3<f32> = (textureSampleLevel((uFinal_0), (uFinalSampler_0), (litFound_3), (0.0f))).xyz * vec3<f32>(Globals_0.uBounceScale_0);
                            result_0.surface_0 = CapRayIntensity_0(radiance_8);
                            result_0.surfaceWeight_0 = near_1;
                            result_0.hasSurface_0 = true;
                            source_0 = i32(2);
                            radiance_5 = radiance_8;
                            weight_2 = near_1;
                        }
                        else
                        {
                            result_0.unplaced_0 = result_0.unplaced_0 + near_1;
                            result_0.hasUnplaced_0 = true;
                            weight_2 = 0.0f;
                        }
                    }
                }
            }
            else
            {
                if((direction_4.z) >= 0.0f)
                {
                    radiance_5 = SkyRadiance_0(direction_4);
                }
                else
                {
                    radiance_5 = vec3<f32>(0.25f) * (SkyRadiance_0(vec3<f32>(0.0f, 0.0f, 1.0f)) + Globals_0.uGroundSun_0);
                }
                result_0.open_0 = CapRayIntensity_0(radiance_5);
                result_0.hasOpen_0 = true;
                source_0 = i32(3);
                weight_2 = 1.0f;
            }
        }
    }
    else
    {
        weight_2 = 1.0f;
    }
    if((Globals_0.uDebugSource_0) != i32(0))
    {
        resolved_5 = source_0 != (Globals_0.uDebugSource_0);
    }
    else
    {
        resolved_5 = false;
    }
    if(resolved_5)
    {
        radiance_5 = _S117;
    }
    result_0.radiance_4 = CapRayIntensity_0(radiance_5);
    result_0.weight_1 = weight_2;
    return result_0;
}

var<workgroup> sRayRadiance_0 : array<vec4<f32>, i32(256)>;

var<workgroup> sRaySurface_0 : array<vec4<f32>, i32(256)>;

var<workgroup> sRayOpen_0 : array<vec4<f32>, i32(256)>;

var<workgroup> sRayUnplaced_0 : array<f32, i32(256)>;

struct GatherSums_0
{
     irradiance_0 : vec3<f32>,
     counted_0 : f32,
     surfaceSum_0 : vec3<f32>,
     surfaceCount_0 : f32,
     openSum_0 : vec3<f32>,
     openCount_0 : f32,
     unplaced_1 : f32,
};

fn BeginSums_0() -> GatherSums_0
{
    var sums_0 : GatherSums_0;
    const _S128 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    sums_0.irradiance_0 = _S128;
    sums_0.counted_0 = 0.0f;
    sums_0.surfaceSum_0 = _S128;
    sums_0.surfaceCount_0 = 0.0f;
    sums_0.openSum_0 = _S128;
    sums_0.openCount_0 = 0.0f;
    sums_0.unplaced_1 = 0.0f;
    return sums_0;
}

fn AddRay_0( sums_1 : ptr<function, GatherSums_0>,  r_1 : GatherRay_0)
{
    if(r_1.hasSurface_0)
    {
        (*sums_1).surfaceSum_0 = (*sums_1).surfaceSum_0 + r_1.surface_0 * vec3<f32>(r_1.surfaceWeight_0);
        (*sums_1).surfaceCount_0 = (*sums_1).surfaceCount_0 + r_1.surfaceWeight_0;
    }
    if(r_1.hasUnplaced_0)
    {
        (*sums_1).unplaced_1 = (*sums_1).unplaced_1 + r_1.unplaced_0;
    }
    if(r_1.hasOpen_0)
    {
        (*sums_1).openSum_0 = (*sums_1).openSum_0 + r_1.open_0;
        (*sums_1).openCount_0 = (*sums_1).openCount_0 + 1.0f;
    }
    (*sums_1).irradiance_0 = (*sums_1).irradiance_0 + r_1.radiance_4 * vec3<f32>(r_1.weight_1);
    (*sums_1).counted_0 = (*sums_1).counted_0 + r_1.weight_1;
    return;
}

fn FinishGather_0( sums_2 : GatherSums_0) -> vec3<f32>
{
    var _S129 : bool;
    if((sums_2.unplaced_1) > 0.0f)
    {
        if((Globals_0.uDebugSource_0) == i32(0))
        {
            _S129 = true;
        }
        else
        {
            _S129 = (Globals_0.uDebugSource_0) == i32(2);
        }
    }
    else
    {
        _S129 = false;
    }
    var irradiance_1 : vec3<f32>;
    var counted_1 : f32;
    if(_S129)
    {
        if((sums_2.surfaceCount_0) > 0.0f)
        {
            irradiance_1 = sums_2.surfaceSum_0 / vec3<f32>(sums_2.surfaceCount_0);
        }
        else
        {
            if((sums_2.openCount_0) > 0.0f)
            {
                irradiance_1 = sums_2.openSum_0 / vec3<f32>(sums_2.openCount_0);
            }
            else
            {
                irradiance_1 = SkyRadiance_0(vec3<f32>(0.0f, 0.0f, 1.0f));
            }
            irradiance_1 = irradiance_1 * vec3<f32>(0.25f);
        }
        var irradiance_2 : vec3<f32> = sums_2.irradiance_0 + irradiance_1 * vec3<f32>(sums_2.unplaced_1);
        counted_1 = sums_2.counted_0 + sums_2.unplaced_1;
        irradiance_1 = irradiance_2;
    }
    else
    {
        counted_1 = sums_2.counted_0;
        irradiance_1 = sums_2.irradiance_0;
    }
    return max(irradiance_1 * vec3<f32>((3.14159274101257324f / max(counted_1, 4.0f))), vec3<f32>(0.0f, 0.0f, 0.0f));
}

@compute
@workgroup_size(4, 4, 16)
fn computeMain(@builtin(workgroup_id) groupId_0 : vec3<u32>, @builtin(local_invocation_id) localId_0 : vec3<u32>)
{
    var probe_4 : vec2<i32> = vec2<i32>(groupId_0.xy) * vec2<i32>(i32(4)) + vec2<i32>(localId_0.xy);
    var ray_1 : i32 = i32(localId_0.z);
    var slot_2 : i32 = (i32(localId_0.y) * i32(4) + i32(localId_0.x)) * i32(16);
    var grid_0 : vec2<i32> = (vec2<i32>(Globals_0.uScreenWidth_0, Globals_0.uScreenHeight_0) + vec2<i32>((Globals_0.uProbeStep_0 - i32(1)))) / vec2<i32>(Globals_0.uProbeStep_0);
    var inside_0 : bool;
    if((probe_4.x) < (grid_0.x))
    {
        inside_0 = (probe_4.y) < (grid_0.y);
    }
    else
    {
        inside_0 = false;
    }
    const _S130 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    var world_14 : vec3<f32> = _S130;
    var viewPosition_4 : vec3<f32> = _S130;
    var worldNormal_1 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 1.0f);
    var onSurface_0 : bool;
    if(inside_0)
    {
        var _S131 : bool = ProbeSurface_0(probe_4, &(world_14), &(viewPosition_4), &(worldNormal_1));
        onSurface_0 = _S131;
    }
    else
    {
        onSurface_0 = false;
    }
    var gather_0 : GatherProbe_0;
    var gathers_0 : bool;
    if(onSurface_0)
    {
        var _S132 : bool = BeginGather_0(world_14, worldNormal_1, viewPosition_4, &(gather_0));
        gathers_0 = _S132;
    }
    else
    {
        gathers_0 = false;
    }
    var _S133 : f32;
    if(gathers_0)
    {
        var r_2 : GatherRay_0 = GatherOneRay_0(gather_0, world_14, worldNormal_1, viewPosition_4, FrameJitter_0(probe_4, Globals_0.uFrameIndex_0), ray_1);
        if(r_2.hasSurface_0)
        {
            _S133 = 1.0f;
        }
        else
        {
            _S133 = 0.0f;
        }
        var _S134 : f32;
        if(r_2.hasOpen_0)
        {
            _S134 = 2.0f;
        }
        else
        {
            _S134 = 0.0f;
        }
        var _S135 : f32 = _S133 + _S134;
        if(r_2.hasUnplaced_0)
        {
            _S133 = 4.0f;
        }
        else
        {
            _S133 = 0.0f;
        }
        var flags_0 : f32 = _S135 + _S133;
        var _S136 : i32 = slot_2 + ray_1;
        sRayRadiance_0[_S136] = vec4<f32>(r_2.radiance_4, r_2.weight_1);
        sRaySurface_0[_S136] = vec4<f32>(r_2.surface_0, r_2.surfaceWeight_0);
        sRayOpen_0[_S136] = vec4<f32>(r_2.open_0, flags_0);
        sRayUnplaced_0[_S136] = r_2.unplaced_0;
    }
    workgroupBarrier();
    if(ray_1 != i32(0))
    {
        inside_0 = true;
    }
    else
    {
        inside_0 = !inside_0;
    }
    if(inside_0)
    {
        return;
    }
    var traced_0 : vec3<f32>;
    if(onSurface_0)
    {
        if(gathers_0)
        {
            var sums_3 : GatherSums_0 = BeginSums_0();
            var k_1 : i32 = i32(0);
            for(;;)
            {
                if(k_1 < i32(16))
                {
                }
                else
                {
                    break;
                }
                var _S137 : i32 = slot_2 + k_1;
                var flags_1 : u32 = u32(sRayOpen_0[_S137].w);
                var r_3 : GatherRay_0;
                r_3.radiance_4 = sRayRadiance_0[_S137].xyz;
                r_3.weight_1 = sRayRadiance_0[_S137].w;
                r_3.surface_0 = sRaySurface_0[_S137].xyz;
                r_3.surfaceWeight_0 = sRaySurface_0[_S137].w;
                r_3.open_0 = sRayOpen_0[_S137].xyz;
                r_3.unplaced_0 = sRayUnplaced_0[_S137];
                r_3.hasSurface_0 = ((flags_1 & (u32(1)))) != u32(0);
                r_3.hasOpen_0 = ((flags_1 & (u32(2)))) != u32(0);
                r_3.hasUnplaced_0 = ((flags_1 & (u32(4)))) != u32(0);
                AddRay_0(&(sums_3), r_3);
                k_1 = k_1 + i32(1);
            }
            traced_0 = FinishGather_0(sums_3);
        }
        else
        {
            traced_0 = _S130;
        }
        if((Globals_0.uDebugSource_0) == i32(4))
        {
            var found_4 : vec2<f32>;
            var litFound_4 : vec2<f32>;
            var agreement_4 : f32;
            var _S138 : bool = LookupCardHit_1(world_14, (vec3<f32>(0) - worldNormal_1), &(found_4), &(litFound_4), &(agreement_4));
            if(_S138)
            {
                traced_0 = (textureSampleLevel((uFinal_0), (uFinalSampler_0), (litFound_4), (0.0f))).xyz;
            }
            else
            {
                traced_0 = _S130;
            }
        }
    }
    else
    {
        traced_0 = _S130;
    }
    var _S139 : vec2<u32> = vec2<u32>(probe_4);
    if(onSurface_0)
    {
        _S133 = 1.0f;
    }
    else
    {
        _S133 = 0.0f;
    }
    textureStore((uIndirect_0), (_S139), (vec4<f32>(traced_0, _S133)));
    var _S140 : vec4<f32>;
    if(onSurface_0)
    {
        _S140 = vec4<f32>(world_14 - Globals_0.uCameraToCache_0, 1.0f);
    }
    else
    {
        _S140 = vec4<f32>(0.0f, 0.0f, 0.0f, 0.0f);
    }
    textureStore((uPosition_0), (_S139), (_S140));
    return;
}

