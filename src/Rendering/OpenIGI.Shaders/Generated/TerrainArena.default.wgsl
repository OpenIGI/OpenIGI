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
fn vertexMain( _S5 : vertexInput_0, @builtin(instance_index) instance_0 : u32) -> Varyings_0
{
    var _S6 : MeshPush_std430_0 = pushBlocks_0[instance_0];
    push_0.modelViewProjection_0 = mat4x4<f32>(_S6.modelViewProjection_0.data_0[i32(0)][i32(0)], _S6.modelViewProjection_0.data_0[i32(1)][i32(0)], _S6.modelViewProjection_0.data_0[i32(2)][i32(0)], _S6.modelViewProjection_0.data_0[i32(3)][i32(0)], _S6.modelViewProjection_0.data_0[i32(0)][i32(1)], _S6.modelViewProjection_0.data_0[i32(1)][i32(1)], _S6.modelViewProjection_0.data_0[i32(2)][i32(1)], _S6.modelViewProjection_0.data_0[i32(3)][i32(1)], _S6.modelViewProjection_0.data_0[i32(0)][i32(2)], _S6.modelViewProjection_0.data_0[i32(1)][i32(2)], _S6.modelViewProjection_0.data_0[i32(2)][i32(2)], _S6.modelViewProjection_0.data_0[i32(3)][i32(2)], _S6.modelViewProjection_0.data_0[i32(0)][i32(3)], _S6.modelViewProjection_0.data_0[i32(1)][i32(3)], _S6.modelViewProjection_0.data_0[i32(2)][i32(3)], _S6.modelViewProjection_0.data_0[i32(3)][i32(3)]);
    push_0.markerExposure_0 = _S6.markerExposure_0;
    push_0.normalKey0_0 = _S6.normalKey0_0;
    push_0.normalKey1_0 = _S6.normalKey1_0;
    push_0.normalKey2_0 = _S6.normalKey2_0;
    var output_0 : Varyings_0;
    output_0.pushIndex_0 = instance_0;
    var record_0 : u32 = uTerrainChunkRecord_0[_S5.chunk_0];
    if(record_0 == u32(4294967295))
    {
        var _S7 : vec4<f32> = vec4<f32>(0.0f);
        var _S8 : vec2<f32> = vec2<f32>(0.0f);
        var _S9 : vec3<f32> = vec3<f32>(0.0f);
        output_0.position_0 = _S7;
        output_0.diffuseUv_0 = _S8;
        output_0.lightmapUv_0 = _S8;
        output_0.color_0 = _S7;
        output_0.normal_0 = _S9;
        output_0.fade_0 = 0.0f;
        output_0.fog_0 = 0.0f;
        output_0.reflection_0 = _S9;
        output_0.pushIndex_0 = u32(0);
        output_0.position_0 = vec4<f32>(2.0f, 2.0f, 2.0f, 1.0f);
        output_0.pushIndex_0 = instance_0;
        return output_0;
    }
    var at_0 : u32 = record_0 * u32(6);
    push_0.modelViewProjection_0 = transpose(mat4x4<f32>(uTerrainChunks_0[at_0], uTerrainChunks_0[at_0 + u32(1)], uTerrainChunks_0[at_0 + u32(2)], uTerrainChunks_0[at_0 + u32(3)]));
    var _S10 : vec3<f32> = uTerrainChunks_0[at_0 + u32(4)].xyz;
    push_0.normalKey0_0.x = _S10.x;
    push_0.normalKey0_0.y = _S10.y;
    push_0.normalKey0_0.z = _S10.z;
    var _S11 : vec3<f32> = uTerrainChunks_0[at_0 + u32(5)].xyz;
    push_0.normalKey1_0.x = _S11.x;
    push_0.normalKey1_0.y = _S11.y;
    push_0.normalKey1_0.z = _S11.z;
    var _S12 : vec3<f32> = vec3<f32>(push_0.markerExposure_0.z);
    var localPosition_0 : vec3<f32> = _S5.position_1 + _S12 * (_S5.previousPosition_0 - _S5.position_1);
    var localNormal_0 : vec3<f32> = _S5.normal_1 + _S12 * (_S5.previousNormal_0 - _S5.normal_1);
    const _S13 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    output_0.reflection_0 = _S13;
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
    var _S14 : bool = terrain_0 > 0.5f;
    var fogDensity_0 : f32;
    var localPosition_1 : vec3<f32>;
    var diffuseUv_2 : vec2<f32>;
    if(_S14)
    {
        var ramp_0 : vec3<f32> = push_0.normalKey0_0.xyz;
        var target_0 : vec3<f32> = _S5.position_1 + push_0.normalKey1_0.xyz + _S5.normal_1;
        var morph_1 : f32 = clamp((max(abs(target_0.x), max(abs(target_0.y), abs(target_0.z))) * ramp_0.x - ramp_0.y) * ramp_0.z, 0.0f, 1.0f);
        var _S15 : vec3<f32> = _S5.position_1 + _S5.normal_1 * vec3<f32>(morph_1);
        var diffuseUv_3 : vec2<f32> = _S5.diffuseUv_1 + _S5.lightmapUv_1 * vec2<f32>(morph_1);
        var material_0 : f32 = TerrainPassWeight_0(_S5.colorBgra_1, morph_1);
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
        localPosition_1 = _S15;
        diffuseUv_2 = diffuseUv_3;
    }
    else
    {
        localPosition_1 = localPosition_0;
        diffuseUv_2 = _S5.diffuseUv_1;
    }
    var clip_0 : vec4<f32> = (((vec4<f32>(localPosition_1, 1.0f)) * (push_0.modelViewProjection_0)));
    var _S16 : bool;
    if((abs(push_0.markerExposure_0.x)) > 0.5f)
    {
        _S16 = (push_0.markerExposure_0.x) < 1.5f;
    }
    else
    {
        _S16 = false;
    }
    if(_S16)
    {
        fogDensity_0 = push_0.normalKey2_0.w;
    }
    else
    {
        fogDensity_0 = 0.0f;
    }
    var _S17 : bool = fogDensity_0 > 0.0f;
    var handed_0 : f32;
    if(_S17)
    {
        handed_0 = clamp(exp(- fogDensity_0 * max(clip_0.w, 0.0f)), 0.0f, 1.0f);
    }
    else
    {
        handed_0 = 1.0f;
    }
    output_0.fog_0 = handed_0;
    if(_S17)
    {
        _S16 = terrain_0 < 0.5f;
    }
    else
    {
        _S16 = false;
    }
    if(_S16)
    {
        _S16 = (push_0.normalKey1_0.w) > 0.0f;
    }
    else
    {
        _S16 = false;
    }
    if(_S16)
    {
        output_0.fog_0 = clamp(push_0.normalKey1_0.w - fogDensity_0 * clip_0.w, 0.0f, 1.0f);
    }
    clip_0[i32(1)] = OpenIgiClipY_0(clip_0.y);
    clip_0[i32(2)] = (clip_0.w - clip_0.z) * 0.5f;
    output_0.position_0 = clip_0;
    output_0.diffuseUv_0 = diffuseUv_2;
    output_0.lightmapUv_0 = _S5.lightmapUv_1;
    var _S18 : vec4<f32>;
    if(_S14)
    {
        _S18 = vec4<f32>(1.0f, 1.0f, 1.0f, 1.0f);
    }
    else
    {
        _S18 = _S5.colorBgra_1.zyxw;
    }
    output_0.color_0 = _S18;
    var sunModel_0 : vec3<f32> = push_0.normalKey0_0.xyz;
    if((abs(push_0.markerExposure_0.x)) > 0.5f)
    {
        _S16 = terrain_0 < 0.5f;
    }
    else
    {
        _S16 = false;
    }
    if(_S16)
    {
        _S16 = (push_0.normalKey0_0.w) >= 0.0f;
    }
    else
    {
        _S16 = false;
    }
    if(_S16)
    {
        _S16 = (dot(sunModel_0, sunModel_0)) > 9.99999993922529029e-09f;
    }
    else
    {
        _S16 = false;
    }
    if(_S16)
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
        var _S19 : vec3<f32> = output_0.color_0.xyz * clamp(vec3<f32>(cSunAmbientRed_0, cSunAmbientGreen_0, cSunAmbientBlue_0) + vec3<f32>(cSunRed_0, cSunGreen_0, cSunBlue_0) * vec3<f32>(max(handed_0, 0.0f)), vec3<f32>(0.0f), vec3<f32>(1.0f));
        output_0.color_0.x = _S19.x;
        output_0.color_0.y = _S19.y;
        output_0.color_0.z = _S19.z;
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
            localPosition_1 = _S13;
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

@id(0) override cAlphaReference_0 : f32 = 0.50196081399917603f;

fn EncodeSrgb_0( c_0 : vec3<f32>) -> vec3<f32>
{
    return mix(vec3<f32>(1.0549999475479126f) * pow(max(c_0, vec3<f32>(0.0f, 0.0f, 0.0f)), vec3<f32>(0.4166666567325592f, 0.4166666567325592f, 0.4166666567325592f)) - vec3<f32>(0.05499999970197678f), c_0 * vec3<f32>(12.92000007629394531f), step(c_0, vec3<f32>(0.00313080009073019f, 0.00313080009073019f, 0.00313080009073019f)));
}

fn SampledDisplay_0( sampled_0 : vec3<f32>) -> vec3<f32>
{
    var _S20 : vec3<f32>;
    if(cSamplerDecodes_0 != i32(0))
    {
        _S20 = EncodeSrgb_0(sampled_0);
    }
    else
    {
        _S20 = sampled_0;
    }
    return _S20;
}

fn DecodeSrgb_0( c_1 : vec3<f32>) -> vec3<f32>
{
    return mix(pow(max((c_1 + vec3<f32>(0.05499999970197678f)) / vec3<f32>(1.0549999475479126f), vec3<f32>(0.0f, 0.0f, 0.0f)), vec3<f32>(2.40000009536743164f, 2.40000009536743164f, 2.40000009536743164f)), c_1 / vec3<f32>(12.92000007629394531f), step(c_1, vec3<f32>(0.04044999927282333f, 0.04044999927282333f, 0.04044999927282333f)));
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
    @location(3) normal_2 : vec3<f32>,
    @location(4) fade_1 : f32,
    @location(5) fog_1 : f32,
    @location(6) reflection_1 : vec3<f32>,
    @interpolate(flat) @location(7) pushIndex_1 : u32,
};

@fragment
fn fragmentMain( _S21 : pixelInput_0, @builtin(position) position_2 : vec4<f32>) -> pixelOutput_0
{
    var _S22 : MeshPush_std430_0 = pushBlocks_0[_S21.pushIndex_1];
    push_0.modelViewProjection_0 = mat4x4<f32>(_S22.modelViewProjection_0.data_0[i32(0)][i32(0)], _S22.modelViewProjection_0.data_0[i32(1)][i32(0)], _S22.modelViewProjection_0.data_0[i32(2)][i32(0)], _S22.modelViewProjection_0.data_0[i32(3)][i32(0)], _S22.modelViewProjection_0.data_0[i32(0)][i32(1)], _S22.modelViewProjection_0.data_0[i32(1)][i32(1)], _S22.modelViewProjection_0.data_0[i32(2)][i32(1)], _S22.modelViewProjection_0.data_0[i32(3)][i32(1)], _S22.modelViewProjection_0.data_0[i32(0)][i32(2)], _S22.modelViewProjection_0.data_0[i32(1)][i32(2)], _S22.modelViewProjection_0.data_0[i32(2)][i32(2)], _S22.modelViewProjection_0.data_0[i32(3)][i32(2)], _S22.modelViewProjection_0.data_0[i32(0)][i32(3)], _S22.modelViewProjection_0.data_0[i32(1)][i32(3)], _S22.modelViewProjection_0.data_0[i32(2)][i32(3)], _S22.modelViewProjection_0.data_0[i32(3)][i32(3)]);
    push_0.markerExposure_0 = _S22.markerExposure_0;
    push_0.normalKey0_0 = _S22.normalKey0_0;
    push_0.normalKey1_0 = _S22.normalKey1_0;
    push_0.normalKey2_0 = _S22.normalKey2_0;
    var diffuse_0 : vec4<f32> = (textureSample((uDiffuse_0), (uDiffuseSampler_0), (_S21.diffuseUv_4)));
    var marker_0 : f32 = push_0.markerExposure_0.x;
    var translucent_0 : bool = marker_0 < 0.0f;
    var _S23 : bool;
    if(!translucent_0)
    {
        _S23 = (diffuse_0.w) < cAlphaReference_0;
    }
    else
    {
        _S23 = false;
    }
    if(_S23)
    {
        discard;
    }
    var lightmap_0 : vec3<f32> = SampledDisplay_0((textureSample((uLightmap_0), (uLightmapSampler_0), (_S21.lightmapUv_2))).xyz);
    if((abs(push_0.normalKey0_0.w)) > 0.5f)
    {
        _S23 = true;
    }
    else
    {
        _S23 = marker_0 < 0.5f;
    }
    var modelTint_0 : vec3<f32>;
    if(_S23)
    {
        modelTint_0 = vec3<f32>(1.0f, 1.0f, 1.0f);
    }
    else
    {
        modelTint_0 = push_0.normalKey1_0.xyz;
    }
    var _S24 : bool = (abs(marker_0)) > 0.5f;
    if(_S24)
    {
        _S23 = cLinearScene_0 == i32(0);
    }
    else
    {
        _S23 = false;
    }
    var lightmapGain_0 : f32;
    if(_S23)
    {
        lightmapGain_0 = push_0.markerExposure_0.y;
    }
    else
    {
        lightmapGain_0 = 1.0f;
    }
    var base_0 : vec3<f32> = SampledDisplay_0(diffuse_0.xyz) * lightmap_0 * vec3<f32>(lightmapGain_0) * _S21.color_1.xyz * vec3<f32>(_S21.fade_1) * modelTint_0;
    var base_1 : vec3<f32>;
    if(cReflective_0 != i32(0))
    {
        base_1 = base_0 + SampledDisplay_0((textureSample((uEnvironment_0), (uEnvironmentSampler_0), (normalize(_S21.reflection_1).xzy))).xyz);
    }
    else
    {
        base_1 = base_0;
    }
    var alpha_0 : f32;
    if(translucent_0)
    {
        alpha_0 = diffuse_0.w * _S21.color_1.w;
    }
    else
    {
        if(marker_0 > 1.5f)
        {
            lightmapGain_0 = 0.0f;
        }
        else
        {
            lightmapGain_0 = marker_0;
        }
        alpha_0 = lightmapGain_0;
    }
    if(_S24)
    {
        var fogShare_0 : f32;
        if((push_0.normalKey0_0.w) < -0.5f)
        {
            fogShare_0 = _S21.color_1.x;
        }
        else
        {
            fogShare_0 = 1.0f;
        }
        var shown_0 : vec3<f32> = mix(push_0.normalKey2_0.xyz * vec3<f32>(fogShare_0), base_1, vec3<f32>(_S21.fog_1));
        if(cLinearScene_0 != i32(0))
        {
            var _S25 : pixelOutput_0 = pixelOutput_0( vec4<f32>(DecodeSrgb_0(max(shown_0, vec3<f32>(0.0f, 0.0f, 0.0f))) * vec3<f32>(push_0.markerExposure_0.y), alpha_0) );
            return _S25;
        }
        var _S26 : pixelOutput_0 = pixelOutput_0( vec4<f32>(shown_0, alpha_0) );
        return _S26;
    }
    if(cLinearScene_0 != i32(0))
    {
        base_1 = DecodeSrgb_0(max(base_1, vec3<f32>(0.0f, 0.0f, 0.0f)));
    }
    var keyDirection_0 : vec3<f32> = normalize(push_0.normalKey2_0.xyz);
    var normal_3 : vec3<f32> = normalize(_S21.normal_2);
    const toEye_1 : vec3<f32> = vec3<f32>(0.0f, 0.0f, -1.0f);
    var keyColour_0 : vec3<f32> = vec3<f32>(push_0.normalKey0_0.w, push_0.normalKey1_0.w, push_0.normalKey2_0.w);
    var ambientColour_0 : vec3<f32> = vec3<f32>(push_0.markerExposure_0.w, push_0.markerExposure_0.w, push_0.markerExposure_0.w);
    var _S27 : vec3<f32> = vec3<f32>(0.34999999403953552f);
    var specularColour_0 : vec3<f32> = mix(vec3<f32>(0.03999999910593033f, 0.03999999910593033f, 0.03999999910593033f), base_1, _S27);
    var _S28 : vec3<f32> = vec3<f32>(max(dot(normal_3, keyDirection_0), 0.0f));
    var gloss_0 : f32 = exp2(7.05000019073486328f);
    var rim_0 : f32 = pow(1.0f - saturate(abs(dot(normal_3, toEye_1))), 4.0f);
    var _S29 : vec3<f32> = specularColour_0 * keyColour_0;
    var _S30 : pixelOutput_0 = pixelOutput_0( vec4<f32>((base_1 * vec3<f32>(0.64999997615814209f) * (ambientColour_0 + keyColour_0 * _S28 + keyColour_0 * vec3<f32>(0.25f) * vec3<f32>(max(dot(normal_3, normalize(vec3<f32>(0.55000001192092896f, -0.20000000298023224f, -0.55000001192092896f))), 0.0f))) + min(ambientColour_0, _S27) * vec3<f32>(mix(0.55000001192092896f, 1.0f, saturate(0.5f + 0.5f * reflect((vec3<f32>(0) - toEye_1), normal_3).y))) * (max(specularColour_0, vec3<f32>(0.03999999910593033f)) + vec3<f32>((0.07500000298023224f * rim_0))) + _S29 * vec3<f32>((pow(max(dot(normal_3, normalize(keyDirection_0 + toEye_1)), 0.0f), gloss_0) * (gloss_0 + 8.0f) / 25.0f)) * _S28 + _S29 * vec3<f32>(rim_0) * vec3<f32>(0.34999999403953552f) * vec3<f32>(0.60000002384185791f)) * vec3<f32>(push_0.markerExposure_0.y), alpha_0) );
    return _S30;
}

