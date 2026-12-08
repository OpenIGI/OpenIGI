struct Params_std140_0
{
    @align(16) size_0 : vec4<f32>,
    @align(16) control_0 : vec4<f32>,
};

@binding(12) @group(0) var<uniform> p_0 : Params_std140_0;
@binding(0) @group(0) var uCurrent_0 : texture_2d<f32>;

@binding(2) @group(0) var uDilatedVelocity_0 : texture_2d<f32>;

@binding(4) @group(0) var uPrevGuide_0 : texture_2d<f32>;

@binding(5) @group(0) var uPrevGuideSampler_0 : sampler;

@binding(10) @group(0) var uThinGeometry_0 : texture_2d<f32>;

@binding(8) @group(0) var uRejection_0 : texture_storage_2d<rgba32float, write>;

@binding(6) @group(0) var uParallaxRejection_0 : texture_2d<f32>;

@binding(7) @group(0) var uParallaxRejectionSampler_0 : sampler;

@binding(9) @group(0) var uGuide_0 : texture_storage_2d<rgba16float, write>;

fn RegionCount_0( r_0 : i32) -> u32
{
    var _S1 : i32 = i32(2) * r_0;
    return u32((i32(16) + _S1) * (i32(8) + _S1));
}

fn RegionCell_0( i_0 : u32,  r_1 : i32) -> vec2<i32>
{
    var extent_0 : i32 = i32(16) + i32(2) * r_1;
    var _S2 : i32 = i32(i_0);
    var _S3 : i32 = _S2 % extent_0;
    var _S4 : i32 = _S2 / extent_0;
    return vec2<i32>(_S3, _S4) - vec2<i32>(r_1);
}

var<workgroup> sInput_0 : array<f32, i32(1680)>;

var<workgroup> sHistory_0 : array<f32, i32(1680)>;

fn StripStart_0( lid_0 : u32,  r_2 : i32,  stripRows_0 : i32,  q_0 : ptr<function, vec2<i32>>) -> i32
{
    var _S5 : i32 = i32(2) * r_2;
    var columns_0 : i32 = i32(16) + _S5;
    var _S6 : i32 = i32(lid_0);
    var strip_0 : i32 = _S6 / columns_0;
    var _S7 : i32 = _S6 % columns_0;
    var _S8 : i32 = strip_0 * stripRows_0;
    (*q_0) = vec2<i32>(_S7, _S8) - vec2<i32>(r_2);
    return clamp(i32(8) + _S5 - _S8, i32(0), stripRows_0);
}

struct Row3_0
{
     l_0 : vec3<f32>,
     m_0 : vec3<f32>,
     r_3 : vec3<f32>,
};

fn MakeRow_0( l_1 : vec3<f32>,  m_1 : vec3<f32>,  r_4 : vec3<f32>) -> Row3_0
{
    var row_0 : Row3_0;
    row_0.l_0 = l_1;
    row_0.m_0 = m_1;
    row_0.r_3 = r_4;
    return row_0;
}

fn WindowMin_0( a_0 : Row3_0,  b_0 : Row3_0,  c_0 : Row3_0) -> vec3<f32>
{
    return min(min(min(a_0.l_0, a_0.m_0), min(a_0.r_3, b_0.l_0)), min(min(b_0.m_0, b_0.r_3), min(min(c_0.l_0, c_0.m_0), c_0.r_3)));
}

fn WindowMax_0( a_1 : Row3_0,  b_1 : Row3_0,  c_1 : Row3_0) -> vec3<f32>
{
    return max(max(max(a_1.l_0, a_1.m_0), max(a_1.r_3, b_1.l_0)), max(max(b_1.m_0, b_1.r_3), max(max(c_1.l_0, c_1.m_0), c_1.r_3)));
}

var<workgroup> sMid_0 : array<f32, i32(1404)>;

var<workgroup> sInClamped_0 : array<f32, i32(1152)>;

fn Binomial_0( x_0 : i32,  y_0 : i32) -> f32
{
    var wx_0 : f32;
    if(x_0 == i32(0))
    {
        wx_0 = 0.5f;
    }
    else
    {
        wx_0 = 0.25f;
    }
    var wy_0 : f32;
    if(y_0 == i32(0))
    {
        wy_0 = 0.5f;
    }
    else
    {
        wy_0 = 0.25f;
    }
    return wx_0 * wy_0;
}

fn WindowBlur_0( a_2 : Row3_0,  b_2 : Row3_0,  c_2 : Row3_0) -> vec3<f32>
{
    return a_2.l_0 * vec3<f32>(Binomial_0(i32(-1), i32(-1))) + a_2.m_0 * vec3<f32>(Binomial_0(i32(0), i32(-1))) + a_2.r_3 * vec3<f32>(Binomial_0(i32(1), i32(-1))) + b_2.l_0 * vec3<f32>(Binomial_0(i32(-1), i32(0))) + b_2.m_0 * vec3<f32>(Binomial_0(i32(0), i32(0))) + b_2.r_3 * vec3<f32>(Binomial_0(i32(1), i32(0))) + c_2.l_0 * vec3<f32>(Binomial_0(i32(-1), i32(1))) + c_2.m_0 * vec3<f32>(Binomial_0(i32(0), i32(1))) + c_2.r_3 * vec3<f32>(Binomial_0(i32(1), i32(1)));
}

var<workgroup> sBlur_0 : array<f32, i32(1152)>;

fn WindowSum_0( a_3 : Row3_0,  b_3 : Row3_0,  c_3 : Row3_0) -> vec3<f32>
{
    return a_3.l_0 + a_3.m_0 + a_3.r_3 + b_3.l_0 + b_3.m_0 + b_3.r_3 + c_3.l_0 + c_3.m_0 + c_3.r_3;
}

fn WindowDifference_0( ra_0 : Row3_0,  rb_0 : Row3_0,  rc_0 : Row3_0,  ca_0 : Row3_0,  cb_0 : Row3_0,  cc_0 : Row3_0) -> vec3<f32>
{
    return abs(ra_0.l_0 - ca_0.l_0) + abs(ra_0.m_0 - ca_0.m_0) + abs(ra_0.r_3 - ca_0.r_3) + abs(rb_0.l_0 - cb_0.l_0) + abs(rb_0.m_0 - cb_0.m_0) + abs(rb_0.r_3 - cb_0.r_3) + abs(rc_0.l_0 - cc_0.l_0) + abs(rc_0.m_0 - cc_0.m_0) + abs(rc_0.r_3 - cc_0.r_3);
}

fn Order_0( a_4 : ptr<function, vec3<f32>>,  b_4 : ptr<function, vec3<f32>>)
{
    var lo_0 : vec3<f32> = min((*a_4), (*b_4));
    (*b_4) = max((*a_4), (*b_4));
    (*a_4) = lo_0;
    return;
}

fn Median9_0( v_0 : array<vec3<f32>, i32(9)>) -> vec3<f32>
{
    var p0_0 : vec3<f32> = v_0[i32(0)];
    var p1_0 : vec3<f32> = v_0[i32(1)];
    var p2_0 : vec3<f32> = v_0[i32(2)];
    var p3_0 : vec3<f32> = v_0[i32(3)];
    var p4_0 : vec3<f32> = v_0[i32(4)];
    var p5_0 : vec3<f32> = v_0[i32(5)];
    var p6_0 : vec3<f32> = v_0[i32(6)];
    var p7_0 : vec3<f32> = v_0[i32(7)];
    var p8_0 : vec3<f32> = v_0[i32(8)];
    Order_0(&(p1_0), &(p2_0));
    Order_0(&(p4_0), &(p5_0));
    Order_0(&(p7_0), &(p8_0));
    Order_0(&(p0_0), &(p1_0));
    Order_0(&(p3_0), &(p4_0));
    Order_0(&(p6_0), &(p7_0));
    Order_0(&(p1_0), &(p2_0));
    Order_0(&(p4_0), &(p5_0));
    Order_0(&(p7_0), &(p8_0));
    Order_0(&(p0_0), &(p3_0));
    Order_0(&(p5_0), &(p8_0));
    Order_0(&(p4_0), &(p7_0));
    Order_0(&(p3_0), &(p6_0));
    Order_0(&(p1_0), &(p4_0));
    Order_0(&(p2_0), &(p5_0));
    Order_0(&(p4_0), &(p7_0));
    Order_0(&(p4_0), &(p2_0));
    Order_0(&(p6_0), &(p4_0));
    Order_0(&(p4_0), &(p2_0));
    return p4_0;
}

@compute
@workgroup_size(16, 8, 1)
fn computeMain(@builtin(workgroup_id) groupId_0 : vec3<u32>, @builtin(local_invocation_id) localId_0 : vec3<u32>, @builtin(local_invocation_index) lid_1 : u32)
{
    var boxLo_0 : vec3<f32>;
    var boxHi_0 : vec3<f32>;
    var _S9 : i32;
    var _S10 : vec2<i32>;
    var _S11 : vec2<i32>;
    var _S12 : vec2<i32>;
    var _S13 : vec3<f32>;
    var _S14 : vec2<i32> = vec2<i32>(p_0.size_0.xy);
    var _S15 : vec2<i32> = _S14 - vec2<i32>(i32(1));
    var origin_0 : vec2<i32> = vec2<i32>(groupId_0.xy) * vec2<i32>(i32(16), i32(8));
    var _S16 : vec2<i32> = vec2<i32>(localId_0.xy);
    var px_0 : vec2<i32> = origin_0 + _S16;
    var _S17 : f32 = p_0.control_0.x;
    var i_1 : u32 = lid_1;
    for(;;)
    {
        if(i_1 < (RegionCount_0(i32(6))))
        {
        }
        else
        {
            break;
        }
        var q_1 : vec2<i32> = RegionCell_0(i_1, i32(6));
        var t_0 : vec2<i32> = clamp(origin_0 + q_1, vec2<i32>(i32(0), i32(0)), _S15);
        var _S18 : vec3<i32> = vec3<i32>(t_0, i32(0));
        var _S19 : vec3<f32> = vec3<f32>(0.0f);
        var x_1 : vec3<f32> = max((textureLoad((uCurrent_0), ((_S18)).xy, ((_S18)).z)).xyz, _S19) * vec3<f32>(_S17);
        var inputValue_0 : vec3<f32> = x_1 / (x_1 + vec3<f32>(0.17000000178813934f));
        var historyValue_0 : vec3<f32> = max((textureSampleLevel((uPrevGuide_0), (uPrevGuideSampler_0), (clamp((vec2<f32>(t_0) + vec2<f32>(0.5f)) * p_0.size_0.zw - (textureLoad((uDilatedVelocity_0), ((_S18)).xy, ((_S18)).z)).xy, vec2<f32>(0.0f), vec2<f32>(1.0f))), (0.0f))).xyz, _S19);
        var at_0 : i32 = ((q_1.y + i32(6)) * i32(28) + (q_1.x + i32(6))) * i32(3);
        sInput_0[at_0] = inputValue_0.x;
        var _S20 : i32 = at_0 + i32(1);
        sInput_0[_S20] = inputValue_0.y;
        var _S21 : i32 = at_0 + i32(2);
        sInput_0[_S21] = inputValue_0.z;
        sHistory_0[at_0] = historyValue_0.x;
        sHistory_0[_S20] = historyValue_0.y;
        sHistory_0[_S21] = historyValue_0.z;
        i_1 = i_1 + u32(128);
    }
    workgroupBarrier();
    var _S22 : i32 = _S16.y;
    var _S23 : i32 = _S16.x;
    var _S24 : i32 = ((_S22 + i32(6)) * i32(28) + (_S23 + i32(6))) * i32(3);
    var _S25 : i32 = _S24 + i32(1);
    var _S26 : i32 = _S24 + i32(2);
    var inputPx_0 : vec3<f32> = vec3<f32>(sInput_0[_S24], sInput_0[_S25], sInput_0[_S26]);
    var historyPx_0 : vec3<f32> = vec3<f32>(sHistory_0[_S24], sHistory_0[_S25], sHistory_0[_S26]);
    var q_2 : vec2<i32>;
    var rows_0 : i32 = StripStart_0(lid_1, i32(5), i32(5), &(q_2));
    var cb_1 : Row3_0;
    var rb_1 : Row3_0;
    if(rows_0 > i32(0))
    {
        const _S27 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S28 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S29 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S30 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[(((q_2 + _S27 + _S28).y + i32(6)) * i32(28) + ((q_2 + _S27 + _S28).x + i32(6))) * i32(3)], sInput_0[(((q_2 + _S27 + _S28).y + i32(6)) * i32(28) + ((q_2 + _S27 + _S28).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q_2 + _S27 + _S28).y + i32(6)) * i32(28) + ((q_2 + _S27 + _S28).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q_2 + _S27).y + i32(6)) * i32(28) + ((q_2 + _S27).x + i32(6))) * i32(3)], sInput_0[(((q_2 + _S27).y + i32(6)) * i32(28) + ((q_2 + _S27).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q_2 + _S27).y + i32(6)) * i32(28) + ((q_2 + _S27).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q_2 + _S27 + _S29).y + i32(6)) * i32(28) + ((q_2 + _S27 + _S29).x + i32(6))) * i32(3)], sInput_0[(((q_2 + _S27 + _S29).y + i32(6)) * i32(28) + ((q_2 + _S27 + _S29).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q_2 + _S27 + _S29).y + i32(6)) * i32(28) + ((q_2 + _S27 + _S29).x + i32(6))) * i32(3) + i32(2)]));
        var _S31 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[(((q_2 + _S28).y + i32(6)) * i32(28) + ((q_2 + _S28).x + i32(6))) * i32(3)], sInput_0[(((q_2 + _S28).y + i32(6)) * i32(28) + ((q_2 + _S28).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q_2 + _S28).y + i32(6)) * i32(28) + ((q_2 + _S28).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[((q_2.y + i32(6)) * i32(28) + (q_2.x + i32(6))) * i32(3)], sInput_0[((q_2.y + i32(6)) * i32(28) + (q_2.x + i32(6))) * i32(3) + i32(1)], sInput_0[((q_2.y + i32(6)) * i32(28) + (q_2.x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q_2 + _S29).y + i32(6)) * i32(28) + ((q_2 + _S29).x + i32(6))) * i32(3)], sInput_0[(((q_2 + _S29).y + i32(6)) * i32(28) + ((q_2 + _S29).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q_2 + _S29).y + i32(6)) * i32(28) + ((q_2 + _S29).x + i32(6))) * i32(3) + i32(2)]));
        if(i32(0) < rows_0)
        {
            var _S32 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(1));
            var _S33 : vec2<i32> = _S32 + _S28;
            var _S34 : i32 = ((_S33.y + i32(6)) * i32(28) + (_S33.x + i32(6))) * i32(3);
            var _S35 : i32 = ((_S32.y + i32(6)) * i32(28) + (_S32.x + i32(6))) * i32(3);
            var _S36 : vec2<i32> = _S32 + _S29;
            var _S37 : i32 = ((_S36.y + i32(6)) * i32(28) + (_S36.x + i32(6))) * i32(3);
            var n_0 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S34], sInput_0[_S34 + i32(1)], sInput_0[_S34 + i32(2)]), vec3<f32>(sInput_0[_S35], sInput_0[_S35 + i32(1)], sInput_0[_S35 + i32(2)]), vec3<f32>(sInput_0[_S37], sInput_0[_S37 + i32(1)], sInput_0[_S37 + i32(2)]));
            var _S38 : i32 = q_2.y;
            var _S39 : i32 = q_2.x;
            var at_1 : i32 = ((_S38 + i32(5)) * i32(26) + (_S39 + i32(5))) * i32(3);
            var _S40 : i32 = ((_S38 + i32(6)) * i32(28) + (_S39 + i32(6))) * i32(3);
            var v_1 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S40], sHistory_0[_S40 + i32(1)], sHistory_0[_S40 + i32(2)]), WindowMin_0(_S30, _S31, n_0), WindowMax_0(_S30, _S31, n_0));
            sMid_0[at_1] = v_1.x;
            sMid_0[at_1 + i32(1)] = v_1.y;
            sMid_0[at_1 + i32(2)] = v_1.z;
            cb_1 = _S31;
            rb_1 = n_0;
        }
        else
        {
            cb_1 = _S30;
            rb_1 = _S31;
        }
        if(i32(1) < rows_0)
        {
            var c_4 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(1));
            var _S41 : vec2<i32> = c_4 + vec2<i32>(i32(0), i32(1));
            var _S42 : vec2<i32> = _S41 + _S28;
            var _S43 : i32 = ((_S42.y + i32(6)) * i32(28) + (_S42.x + i32(6))) * i32(3);
            var _S44 : i32 = ((_S41.y + i32(6)) * i32(28) + (_S41.x + i32(6))) * i32(3);
            var _S45 : vec2<i32> = _S41 + _S29;
            var _S46 : i32 = ((_S45.y + i32(6)) * i32(28) + (_S45.x + i32(6))) * i32(3);
            var n_1 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S43], sInput_0[_S43 + i32(1)], sInput_0[_S43 + i32(2)]), vec3<f32>(sInput_0[_S44], sInput_0[_S44 + i32(1)], sInput_0[_S44 + i32(2)]), vec3<f32>(sInput_0[_S46], sInput_0[_S46 + i32(1)], sInput_0[_S46 + i32(2)]));
            var _S47 : i32 = c_4.y;
            var _S48 : i32 = c_4.x;
            var at_2 : i32 = ((_S47 + i32(5)) * i32(26) + (_S48 + i32(5))) * i32(3);
            var _S49 : i32 = ((_S47 + i32(6)) * i32(28) + (_S48 + i32(6))) * i32(3);
            var v_2 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S49], sHistory_0[_S49 + i32(1)], sHistory_0[_S49 + i32(2)]), WindowMin_0(cb_1, rb_1, n_1), WindowMax_0(cb_1, rb_1, n_1));
            sMid_0[at_2] = v_2.x;
            sMid_0[at_2 + i32(1)] = v_2.y;
            sMid_0[at_2 + i32(2)] = v_2.z;
            cb_1 = rb_1;
            rb_1 = n_1;
        }
        if(i32(2) < rows_0)
        {
            var c_5 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(2));
            var _S50 : vec2<i32> = c_5 + vec2<i32>(i32(0), i32(1));
            var _S51 : vec2<i32> = _S50 + _S28;
            var _S52 : i32 = ((_S51.y + i32(6)) * i32(28) + (_S51.x + i32(6))) * i32(3);
            var _S53 : i32 = ((_S50.y + i32(6)) * i32(28) + (_S50.x + i32(6))) * i32(3);
            var _S54 : vec2<i32> = _S50 + _S29;
            var _S55 : i32 = ((_S54.y + i32(6)) * i32(28) + (_S54.x + i32(6))) * i32(3);
            var n_2 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S52], sInput_0[_S52 + i32(1)], sInput_0[_S52 + i32(2)]), vec3<f32>(sInput_0[_S53], sInput_0[_S53 + i32(1)], sInput_0[_S53 + i32(2)]), vec3<f32>(sInput_0[_S55], sInput_0[_S55 + i32(1)], sInput_0[_S55 + i32(2)]));
            var _S56 : i32 = c_5.y;
            var _S57 : i32 = c_5.x;
            var at_3 : i32 = ((_S56 + i32(5)) * i32(26) + (_S57 + i32(5))) * i32(3);
            var _S58 : i32 = ((_S56 + i32(6)) * i32(28) + (_S57 + i32(6))) * i32(3);
            var v_3 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S58], sHistory_0[_S58 + i32(1)], sHistory_0[_S58 + i32(2)]), WindowMin_0(cb_1, rb_1, n_2), WindowMax_0(cb_1, rb_1, n_2));
            sMid_0[at_3] = v_3.x;
            sMid_0[at_3 + i32(1)] = v_3.y;
            sMid_0[at_3 + i32(2)] = v_3.z;
            cb_1 = rb_1;
            rb_1 = n_2;
        }
        if(i32(3) < rows_0)
        {
            var c_6 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(3));
            var _S59 : vec2<i32> = c_6 + vec2<i32>(i32(0), i32(1));
            var _S60 : vec2<i32> = _S59 + _S28;
            var _S61 : i32 = ((_S60.y + i32(6)) * i32(28) + (_S60.x + i32(6))) * i32(3);
            var _S62 : i32 = ((_S59.y + i32(6)) * i32(28) + (_S59.x + i32(6))) * i32(3);
            var _S63 : vec2<i32> = _S59 + _S29;
            var _S64 : i32 = ((_S63.y + i32(6)) * i32(28) + (_S63.x + i32(6))) * i32(3);
            var n_3 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S61], sInput_0[_S61 + i32(1)], sInput_0[_S61 + i32(2)]), vec3<f32>(sInput_0[_S62], sInput_0[_S62 + i32(1)], sInput_0[_S62 + i32(2)]), vec3<f32>(sInput_0[_S64], sInput_0[_S64 + i32(1)], sInput_0[_S64 + i32(2)]));
            var _S65 : i32 = c_6.y;
            var _S66 : i32 = c_6.x;
            var at_4 : i32 = ((_S65 + i32(5)) * i32(26) + (_S66 + i32(5))) * i32(3);
            var _S67 : i32 = ((_S65 + i32(6)) * i32(28) + (_S66 + i32(6))) * i32(3);
            var v_4 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S67], sHistory_0[_S67 + i32(1)], sHistory_0[_S67 + i32(2)]), WindowMin_0(cb_1, rb_1, n_3), WindowMax_0(cb_1, rb_1, n_3));
            sMid_0[at_4] = v_4.x;
            sMid_0[at_4 + i32(1)] = v_4.y;
            sMid_0[at_4 + i32(2)] = v_4.z;
            cb_1 = rb_1;
            rb_1 = n_3;
        }
        if(i32(4) < rows_0)
        {
            var c_7 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(4));
            var _S68 : vec2<i32> = c_7 + vec2<i32>(i32(0), i32(1));
            var _S69 : vec2<i32> = _S68 + _S28;
            var _S70 : i32 = ((_S69.y + i32(6)) * i32(28) + (_S69.x + i32(6))) * i32(3);
            var _S71 : i32 = ((_S68.y + i32(6)) * i32(28) + (_S68.x + i32(6))) * i32(3);
            var _S72 : vec2<i32> = _S68 + _S29;
            var _S73 : i32 = ((_S72.y + i32(6)) * i32(28) + (_S72.x + i32(6))) * i32(3);
            var n_4 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S70], sInput_0[_S70 + i32(1)], sInput_0[_S70 + i32(2)]), vec3<f32>(sInput_0[_S71], sInput_0[_S71 + i32(1)], sInput_0[_S71 + i32(2)]), vec3<f32>(sInput_0[_S73], sInput_0[_S73 + i32(1)], sInput_0[_S73 + i32(2)]));
            var _S74 : i32 = c_7.y;
            var _S75 : i32 = c_7.x;
            var at_5 : i32 = ((_S74 + i32(5)) * i32(26) + (_S75 + i32(5))) * i32(3);
            var _S76 : i32 = ((_S74 + i32(6)) * i32(28) + (_S75 + i32(6))) * i32(3);
            var v_5 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S76], sHistory_0[_S76 + i32(1)], sHistory_0[_S76 + i32(2)]), WindowMin_0(cb_1, rb_1, n_4), WindowMax_0(cb_1, rb_1, n_4));
            sMid_0[at_5] = v_5.x;
            sMid_0[at_5 + i32(1)] = v_5.y;
            sMid_0[at_5 + i32(2)] = v_5.z;
        }
    }
    workgroupBarrier();
    var q_3 : vec2<i32>;
    var rows_1 : i32 = StripStart_0(lid_1, i32(4), i32(4), &(q_3));
    if(rows_1 > i32(0))
    {
        const _S77 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S78 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S79 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S80 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[(((q_3 + _S77 + _S78).y + i32(5)) * i32(26) + ((q_3 + _S77 + _S78).x + i32(5))) * i32(3)], sMid_0[(((q_3 + _S77 + _S78).y + i32(5)) * i32(26) + ((q_3 + _S77 + _S78).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_3 + _S77 + _S78).y + i32(5)) * i32(26) + ((q_3 + _S77 + _S78).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_3 + _S77).y + i32(5)) * i32(26) + ((q_3 + _S77).x + i32(5))) * i32(3)], sMid_0[(((q_3 + _S77).y + i32(5)) * i32(26) + ((q_3 + _S77).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_3 + _S77).y + i32(5)) * i32(26) + ((q_3 + _S77).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_3 + _S77 + _S79).y + i32(5)) * i32(26) + ((q_3 + _S77 + _S79).x + i32(5))) * i32(3)], sMid_0[(((q_3 + _S77 + _S79).y + i32(5)) * i32(26) + ((q_3 + _S77 + _S79).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_3 + _S77 + _S79).y + i32(5)) * i32(26) + ((q_3 + _S77 + _S79).x + i32(5))) * i32(3) + i32(2)]));
        var _S81 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[(((q_3 + _S78).y + i32(5)) * i32(26) + ((q_3 + _S78).x + i32(5))) * i32(3)], sMid_0[(((q_3 + _S78).y + i32(5)) * i32(26) + ((q_3 + _S78).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_3 + _S78).y + i32(5)) * i32(26) + ((q_3 + _S78).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[((q_3.y + i32(5)) * i32(26) + (q_3.x + i32(5))) * i32(3)], sMid_0[((q_3.y + i32(5)) * i32(26) + (q_3.x + i32(5))) * i32(3) + i32(1)], sMid_0[((q_3.y + i32(5)) * i32(26) + (q_3.x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_3 + _S79).y + i32(5)) * i32(26) + ((q_3 + _S79).x + i32(5))) * i32(3)], sMid_0[(((q_3 + _S79).y + i32(5)) * i32(26) + ((q_3 + _S79).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_3 + _S79).y + i32(5)) * i32(26) + ((q_3 + _S79).x + i32(5))) * i32(3) + i32(2)]));
        if(i32(0) < rows_1)
        {
            var _S82 : vec2<i32> = q_3 + vec2<i32>(i32(0), i32(1));
            var _S83 : vec2<i32> = _S82 + _S78;
            var _S84 : i32 = ((_S83.y + i32(5)) * i32(26) + (_S83.x + i32(5))) * i32(3);
            var _S85 : i32 = ((_S82.y + i32(5)) * i32(26) + (_S82.x + i32(5))) * i32(3);
            var _S86 : vec2<i32> = _S82 + _S79;
            var _S87 : i32 = ((_S86.y + i32(5)) * i32(26) + (_S86.x + i32(5))) * i32(3);
            var n_5 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S84], sMid_0[_S84 + i32(1)], sMid_0[_S84 + i32(2)]), vec3<f32>(sMid_0[_S85], sMid_0[_S85 + i32(1)], sMid_0[_S85 + i32(2)]), vec3<f32>(sMid_0[_S87], sMid_0[_S87 + i32(1)], sMid_0[_S87 + i32(2)]));
            var _S88 : i32 = q_3.y;
            var _S89 : i32 = q_3.x;
            var at_6 : i32 = ((_S88 + i32(4)) * i32(24) + (_S89 + i32(4))) * i32(3);
            var _S90 : i32 = ((_S88 + i32(6)) * i32(28) + (_S89 + i32(6))) * i32(3);
            var v_6 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S90], sInput_0[_S90 + i32(1)], sInput_0[_S90 + i32(2)]), WindowMin_0(_S80, _S81, n_5), WindowMax_0(_S80, _S81, n_5));
            sInClamped_0[at_6] = v_6.x;
            sInClamped_0[at_6 + i32(1)] = v_6.y;
            sInClamped_0[at_6 + i32(2)] = v_6.z;
            cb_1 = _S81;
            rb_1 = n_5;
        }
        else
        {
            cb_1 = _S80;
            rb_1 = _S81;
        }
        if(i32(1) < rows_1)
        {
            var c_8 : vec2<i32> = q_3 + vec2<i32>(i32(0), i32(1));
            var _S91 : vec2<i32> = c_8 + vec2<i32>(i32(0), i32(1));
            var _S92 : vec2<i32> = _S91 + _S78;
            var _S93 : i32 = ((_S92.y + i32(5)) * i32(26) + (_S92.x + i32(5))) * i32(3);
            var _S94 : i32 = ((_S91.y + i32(5)) * i32(26) + (_S91.x + i32(5))) * i32(3);
            var _S95 : vec2<i32> = _S91 + _S79;
            var _S96 : i32 = ((_S95.y + i32(5)) * i32(26) + (_S95.x + i32(5))) * i32(3);
            var n_6 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S93], sMid_0[_S93 + i32(1)], sMid_0[_S93 + i32(2)]), vec3<f32>(sMid_0[_S94], sMid_0[_S94 + i32(1)], sMid_0[_S94 + i32(2)]), vec3<f32>(sMid_0[_S96], sMid_0[_S96 + i32(1)], sMid_0[_S96 + i32(2)]));
            var _S97 : i32 = c_8.y;
            var _S98 : i32 = c_8.x;
            var at_7 : i32 = ((_S97 + i32(4)) * i32(24) + (_S98 + i32(4))) * i32(3);
            var _S99 : i32 = ((_S97 + i32(6)) * i32(28) + (_S98 + i32(6))) * i32(3);
            var v_7 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S99], sInput_0[_S99 + i32(1)], sInput_0[_S99 + i32(2)]), WindowMin_0(cb_1, rb_1, n_6), WindowMax_0(cb_1, rb_1, n_6));
            sInClamped_0[at_7] = v_7.x;
            sInClamped_0[at_7 + i32(1)] = v_7.y;
            sInClamped_0[at_7 + i32(2)] = v_7.z;
            cb_1 = rb_1;
            rb_1 = n_6;
        }
        if(i32(2) < rows_1)
        {
            var c_9 : vec2<i32> = q_3 + vec2<i32>(i32(0), i32(2));
            var _S100 : vec2<i32> = c_9 + vec2<i32>(i32(0), i32(1));
            var _S101 : vec2<i32> = _S100 + _S78;
            var _S102 : i32 = ((_S101.y + i32(5)) * i32(26) + (_S101.x + i32(5))) * i32(3);
            var _S103 : i32 = ((_S100.y + i32(5)) * i32(26) + (_S100.x + i32(5))) * i32(3);
            var _S104 : vec2<i32> = _S100 + _S79;
            var _S105 : i32 = ((_S104.y + i32(5)) * i32(26) + (_S104.x + i32(5))) * i32(3);
            var n_7 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S102], sMid_0[_S102 + i32(1)], sMid_0[_S102 + i32(2)]), vec3<f32>(sMid_0[_S103], sMid_0[_S103 + i32(1)], sMid_0[_S103 + i32(2)]), vec3<f32>(sMid_0[_S105], sMid_0[_S105 + i32(1)], sMid_0[_S105 + i32(2)]));
            var _S106 : i32 = c_9.y;
            var _S107 : i32 = c_9.x;
            var at_8 : i32 = ((_S106 + i32(4)) * i32(24) + (_S107 + i32(4))) * i32(3);
            var _S108 : i32 = ((_S106 + i32(6)) * i32(28) + (_S107 + i32(6))) * i32(3);
            var v_8 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S108], sInput_0[_S108 + i32(1)], sInput_0[_S108 + i32(2)]), WindowMin_0(cb_1, rb_1, n_7), WindowMax_0(cb_1, rb_1, n_7));
            sInClamped_0[at_8] = v_8.x;
            sInClamped_0[at_8 + i32(1)] = v_8.y;
            sInClamped_0[at_8 + i32(2)] = v_8.z;
            cb_1 = rb_1;
            rb_1 = n_7;
        }
        if(i32(3) < rows_1)
        {
            var c_10 : vec2<i32> = q_3 + vec2<i32>(i32(0), i32(3));
            var _S109 : vec2<i32> = c_10 + vec2<i32>(i32(0), i32(1));
            var _S110 : vec2<i32> = _S109 + _S78;
            var _S111 : i32 = ((_S110.y + i32(5)) * i32(26) + (_S110.x + i32(5))) * i32(3);
            var _S112 : i32 = ((_S109.y + i32(5)) * i32(26) + (_S109.x + i32(5))) * i32(3);
            var _S113 : vec2<i32> = _S109 + _S79;
            var _S114 : i32 = ((_S113.y + i32(5)) * i32(26) + (_S113.x + i32(5))) * i32(3);
            var n_8 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S111], sMid_0[_S111 + i32(1)], sMid_0[_S111 + i32(2)]), vec3<f32>(sMid_0[_S112], sMid_0[_S112 + i32(1)], sMid_0[_S112 + i32(2)]), vec3<f32>(sMid_0[_S114], sMid_0[_S114 + i32(1)], sMid_0[_S114 + i32(2)]));
            var _S115 : i32 = c_10.y;
            var _S116 : i32 = c_10.x;
            var at_9 : i32 = ((_S115 + i32(4)) * i32(24) + (_S116 + i32(4))) * i32(3);
            var _S117 : i32 = ((_S115 + i32(6)) * i32(28) + (_S116 + i32(6))) * i32(3);
            var v_9 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S117], sInput_0[_S117 + i32(1)], sInput_0[_S117 + i32(2)]), WindowMin_0(cb_1, rb_1, n_8), WindowMax_0(cb_1, rb_1, n_8));
            sInClamped_0[at_9] = v_9.x;
            sInClamped_0[at_9 + i32(1)] = v_9.y;
            sInClamped_0[at_9 + i32(2)] = v_9.z;
        }
    }
    workgroupBarrier();
    var q_4 : vec2<i32>;
    var rows_2 : i32 = StripStart_0(lid_1, i32(5), i32(5), &(q_4));
    if(rows_2 > i32(0))
    {
        const _S118 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S119 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S120 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S121 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[(((q_4 + _S118 + _S119).y + i32(6)) * i32(28) + ((q_4 + _S118 + _S119).x + i32(6))) * i32(3)], sHistory_0[(((q_4 + _S118 + _S119).y + i32(6)) * i32(28) + ((q_4 + _S118 + _S119).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_4 + _S118 + _S119).y + i32(6)) * i32(28) + ((q_4 + _S118 + _S119).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_4 + _S118).y + i32(6)) * i32(28) + ((q_4 + _S118).x + i32(6))) * i32(3)], sHistory_0[(((q_4 + _S118).y + i32(6)) * i32(28) + ((q_4 + _S118).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_4 + _S118).y + i32(6)) * i32(28) + ((q_4 + _S118).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_4 + _S118 + _S120).y + i32(6)) * i32(28) + ((q_4 + _S118 + _S120).x + i32(6))) * i32(3)], sHistory_0[(((q_4 + _S118 + _S120).y + i32(6)) * i32(28) + ((q_4 + _S118 + _S120).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_4 + _S118 + _S120).y + i32(6)) * i32(28) + ((q_4 + _S118 + _S120).x + i32(6))) * i32(3) + i32(2)]));
        var _S122 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[(((q_4 + _S119).y + i32(6)) * i32(28) + ((q_4 + _S119).x + i32(6))) * i32(3)], sHistory_0[(((q_4 + _S119).y + i32(6)) * i32(28) + ((q_4 + _S119).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_4 + _S119).y + i32(6)) * i32(28) + ((q_4 + _S119).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[((q_4.y + i32(6)) * i32(28) + (q_4.x + i32(6))) * i32(3)], sHistory_0[((q_4.y + i32(6)) * i32(28) + (q_4.x + i32(6))) * i32(3) + i32(1)], sHistory_0[((q_4.y + i32(6)) * i32(28) + (q_4.x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_4 + _S120).y + i32(6)) * i32(28) + ((q_4 + _S120).x + i32(6))) * i32(3)], sHistory_0[(((q_4 + _S120).y + i32(6)) * i32(28) + ((q_4 + _S120).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_4 + _S120).y + i32(6)) * i32(28) + ((q_4 + _S120).x + i32(6))) * i32(3) + i32(2)]));
        if(i32(0) < rows_2)
        {
            var _S123 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(1));
            var _S124 : vec2<i32> = _S123 + _S119;
            var _S125 : i32 = ((_S124.y + i32(6)) * i32(28) + (_S124.x + i32(6))) * i32(3);
            var _S126 : i32 = ((_S123.y + i32(6)) * i32(28) + (_S123.x + i32(6))) * i32(3);
            var _S127 : vec2<i32> = _S123 + _S120;
            var _S128 : i32 = ((_S127.y + i32(6)) * i32(28) + (_S127.x + i32(6))) * i32(3);
            var n_9 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S125], sHistory_0[_S125 + i32(1)], sHistory_0[_S125 + i32(2)]), vec3<f32>(sHistory_0[_S126], sHistory_0[_S126 + i32(1)], sHistory_0[_S126 + i32(2)]), vec3<f32>(sHistory_0[_S128], sHistory_0[_S128 + i32(1)], sHistory_0[_S128 + i32(2)]));
            var _S129 : i32 = q_4.y;
            var _S130 : i32 = q_4.x;
            var at_10 : i32 = ((_S129 + i32(5)) * i32(26) + (_S130 + i32(5))) * i32(3);
            var _S131 : i32 = ((_S129 + i32(6)) * i32(28) + (_S130 + i32(6))) * i32(3);
            var v_10 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S131], sInput_0[_S131 + i32(1)], sInput_0[_S131 + i32(2)]), WindowMin_0(_S121, _S122, n_9), WindowMax_0(_S121, _S122, n_9));
            sMid_0[at_10] = v_10.x;
            sMid_0[at_10 + i32(1)] = v_10.y;
            sMid_0[at_10 + i32(2)] = v_10.z;
            cb_1 = _S122;
            rb_1 = n_9;
        }
        else
        {
            cb_1 = _S121;
            rb_1 = _S122;
        }
        if(i32(1) < rows_2)
        {
            var c_11 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(1));
            var _S132 : vec2<i32> = c_11 + vec2<i32>(i32(0), i32(1));
            var _S133 : vec2<i32> = _S132 + _S119;
            var _S134 : i32 = ((_S133.y + i32(6)) * i32(28) + (_S133.x + i32(6))) * i32(3);
            var _S135 : i32 = ((_S132.y + i32(6)) * i32(28) + (_S132.x + i32(6))) * i32(3);
            var _S136 : vec2<i32> = _S132 + _S120;
            var _S137 : i32 = ((_S136.y + i32(6)) * i32(28) + (_S136.x + i32(6))) * i32(3);
            var n_10 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S134], sHistory_0[_S134 + i32(1)], sHistory_0[_S134 + i32(2)]), vec3<f32>(sHistory_0[_S135], sHistory_0[_S135 + i32(1)], sHistory_0[_S135 + i32(2)]), vec3<f32>(sHistory_0[_S137], sHistory_0[_S137 + i32(1)], sHistory_0[_S137 + i32(2)]));
            var _S138 : i32 = c_11.y;
            var _S139 : i32 = c_11.x;
            var at_11 : i32 = ((_S138 + i32(5)) * i32(26) + (_S139 + i32(5))) * i32(3);
            var _S140 : i32 = ((_S138 + i32(6)) * i32(28) + (_S139 + i32(6))) * i32(3);
            var v_11 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S140], sInput_0[_S140 + i32(1)], sInput_0[_S140 + i32(2)]), WindowMin_0(cb_1, rb_1, n_10), WindowMax_0(cb_1, rb_1, n_10));
            sMid_0[at_11] = v_11.x;
            sMid_0[at_11 + i32(1)] = v_11.y;
            sMid_0[at_11 + i32(2)] = v_11.z;
            cb_1 = rb_1;
            rb_1 = n_10;
        }
        if(i32(2) < rows_2)
        {
            var c_12 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(2));
            var _S141 : vec2<i32> = c_12 + vec2<i32>(i32(0), i32(1));
            var _S142 : vec2<i32> = _S141 + _S119;
            var _S143 : i32 = ((_S142.y + i32(6)) * i32(28) + (_S142.x + i32(6))) * i32(3);
            var _S144 : i32 = ((_S141.y + i32(6)) * i32(28) + (_S141.x + i32(6))) * i32(3);
            var _S145 : vec2<i32> = _S141 + _S120;
            var _S146 : i32 = ((_S145.y + i32(6)) * i32(28) + (_S145.x + i32(6))) * i32(3);
            var n_11 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S143], sHistory_0[_S143 + i32(1)], sHistory_0[_S143 + i32(2)]), vec3<f32>(sHistory_0[_S144], sHistory_0[_S144 + i32(1)], sHistory_0[_S144 + i32(2)]), vec3<f32>(sHistory_0[_S146], sHistory_0[_S146 + i32(1)], sHistory_0[_S146 + i32(2)]));
            var _S147 : i32 = c_12.y;
            var _S148 : i32 = c_12.x;
            var at_12 : i32 = ((_S147 + i32(5)) * i32(26) + (_S148 + i32(5))) * i32(3);
            var _S149 : i32 = ((_S147 + i32(6)) * i32(28) + (_S148 + i32(6))) * i32(3);
            var v_12 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S149], sInput_0[_S149 + i32(1)], sInput_0[_S149 + i32(2)]), WindowMin_0(cb_1, rb_1, n_11), WindowMax_0(cb_1, rb_1, n_11));
            sMid_0[at_12] = v_12.x;
            sMid_0[at_12 + i32(1)] = v_12.y;
            sMid_0[at_12 + i32(2)] = v_12.z;
            cb_1 = rb_1;
            rb_1 = n_11;
        }
        if(i32(3) < rows_2)
        {
            var c_13 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(3));
            var _S150 : vec2<i32> = c_13 + vec2<i32>(i32(0), i32(1));
            var _S151 : vec2<i32> = _S150 + _S119;
            var _S152 : i32 = ((_S151.y + i32(6)) * i32(28) + (_S151.x + i32(6))) * i32(3);
            var _S153 : i32 = ((_S150.y + i32(6)) * i32(28) + (_S150.x + i32(6))) * i32(3);
            var _S154 : vec2<i32> = _S150 + _S120;
            var _S155 : i32 = ((_S154.y + i32(6)) * i32(28) + (_S154.x + i32(6))) * i32(3);
            var n_12 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S152], sHistory_0[_S152 + i32(1)], sHistory_0[_S152 + i32(2)]), vec3<f32>(sHistory_0[_S153], sHistory_0[_S153 + i32(1)], sHistory_0[_S153 + i32(2)]), vec3<f32>(sHistory_0[_S155], sHistory_0[_S155 + i32(1)], sHistory_0[_S155 + i32(2)]));
            var _S156 : i32 = c_13.y;
            var _S157 : i32 = c_13.x;
            var at_13 : i32 = ((_S156 + i32(5)) * i32(26) + (_S157 + i32(5))) * i32(3);
            var _S158 : i32 = ((_S156 + i32(6)) * i32(28) + (_S157 + i32(6))) * i32(3);
            var v_13 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S158], sInput_0[_S158 + i32(1)], sInput_0[_S158 + i32(2)]), WindowMin_0(cb_1, rb_1, n_12), WindowMax_0(cb_1, rb_1, n_12));
            sMid_0[at_13] = v_13.x;
            sMid_0[at_13 + i32(1)] = v_13.y;
            sMid_0[at_13 + i32(2)] = v_13.z;
            cb_1 = rb_1;
            rb_1 = n_12;
        }
        if(i32(4) < rows_2)
        {
            var c_14 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(4));
            var _S159 : vec2<i32> = c_14 + vec2<i32>(i32(0), i32(1));
            var _S160 : vec2<i32> = _S159 + _S119;
            var _S161 : i32 = ((_S160.y + i32(6)) * i32(28) + (_S160.x + i32(6))) * i32(3);
            var _S162 : i32 = ((_S159.y + i32(6)) * i32(28) + (_S159.x + i32(6))) * i32(3);
            var _S163 : vec2<i32> = _S159 + _S120;
            var _S164 : i32 = ((_S163.y + i32(6)) * i32(28) + (_S163.x + i32(6))) * i32(3);
            var n_13 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S161], sHistory_0[_S161 + i32(1)], sHistory_0[_S161 + i32(2)]), vec3<f32>(sHistory_0[_S162], sHistory_0[_S162 + i32(1)], sHistory_0[_S162 + i32(2)]), vec3<f32>(sHistory_0[_S164], sHistory_0[_S164 + i32(1)], sHistory_0[_S164 + i32(2)]));
            var _S165 : i32 = c_14.y;
            var _S166 : i32 = c_14.x;
            var at_14 : i32 = ((_S165 + i32(5)) * i32(26) + (_S166 + i32(5))) * i32(3);
            var _S167 : i32 = ((_S165 + i32(6)) * i32(28) + (_S166 + i32(6))) * i32(3);
            var v_14 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S167], sInput_0[_S167 + i32(1)], sInput_0[_S167 + i32(2)]), WindowMin_0(cb_1, rb_1, n_13), WindowMax_0(cb_1, rb_1, n_13));
            sMid_0[at_14] = v_14.x;
            sMid_0[at_14 + i32(1)] = v_14.y;
            sMid_0[at_14 + i32(2)] = v_14.z;
        }
    }
    workgroupBarrier();
    var q_5 : vec2<i32>;
    var rows_3 : i32 = StripStart_0(lid_1, i32(4), i32(4), &(q_5));
    if(rows_3 > i32(0))
    {
        const _S168 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S169 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S170 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S171 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[(((q_5 + _S168 + _S169).y + i32(5)) * i32(26) + ((q_5 + _S168 + _S169).x + i32(5))) * i32(3)], sMid_0[(((q_5 + _S168 + _S169).y + i32(5)) * i32(26) + ((q_5 + _S168 + _S169).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_5 + _S168 + _S169).y + i32(5)) * i32(26) + ((q_5 + _S168 + _S169).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_5 + _S168).y + i32(5)) * i32(26) + ((q_5 + _S168).x + i32(5))) * i32(3)], sMid_0[(((q_5 + _S168).y + i32(5)) * i32(26) + ((q_5 + _S168).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_5 + _S168).y + i32(5)) * i32(26) + ((q_5 + _S168).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_5 + _S168 + _S170).y + i32(5)) * i32(26) + ((q_5 + _S168 + _S170).x + i32(5))) * i32(3)], sMid_0[(((q_5 + _S168 + _S170).y + i32(5)) * i32(26) + ((q_5 + _S168 + _S170).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_5 + _S168 + _S170).y + i32(5)) * i32(26) + ((q_5 + _S168 + _S170).x + i32(5))) * i32(3) + i32(2)]));
        var _S172 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[(((q_5 + _S169).y + i32(5)) * i32(26) + ((q_5 + _S169).x + i32(5))) * i32(3)], sMid_0[(((q_5 + _S169).y + i32(5)) * i32(26) + ((q_5 + _S169).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_5 + _S169).y + i32(5)) * i32(26) + ((q_5 + _S169).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[((q_5.y + i32(5)) * i32(26) + (q_5.x + i32(5))) * i32(3)], sMid_0[((q_5.y + i32(5)) * i32(26) + (q_5.x + i32(5))) * i32(3) + i32(1)], sMid_0[((q_5.y + i32(5)) * i32(26) + (q_5.x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_5 + _S170).y + i32(5)) * i32(26) + ((q_5 + _S170).x + i32(5))) * i32(3)], sMid_0[(((q_5 + _S170).y + i32(5)) * i32(26) + ((q_5 + _S170).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_5 + _S170).y + i32(5)) * i32(26) + ((q_5 + _S170).x + i32(5))) * i32(3) + i32(2)]));
        if(i32(0) < rows_3)
        {
            var _S173 : vec2<i32> = q_5 + vec2<i32>(i32(0), i32(1));
            var _S174 : vec2<i32> = _S173 + _S169;
            var _S175 : i32 = ((_S174.y + i32(5)) * i32(26) + (_S174.x + i32(5))) * i32(3);
            var _S176 : i32 = ((_S173.y + i32(5)) * i32(26) + (_S173.x + i32(5))) * i32(3);
            var _S177 : vec2<i32> = _S173 + _S170;
            var _S178 : i32 = ((_S177.y + i32(5)) * i32(26) + (_S177.x + i32(5))) * i32(3);
            var n_14 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S175], sMid_0[_S175 + i32(1)], sMid_0[_S175 + i32(2)]), vec3<f32>(sMid_0[_S176], sMid_0[_S176 + i32(1)], sMid_0[_S176 + i32(2)]), vec3<f32>(sMid_0[_S178], sMid_0[_S178 + i32(1)], sMid_0[_S178 + i32(2)]));
            var at_15 : i32 = ((q_5.y + i32(6)) * i32(28) + (q_5.x + i32(6))) * i32(3);
            var v_15 : vec3<f32> = clamp(vec3<f32>(sHistory_0[at_15], sHistory_0[at_15 + i32(1)], sHistory_0[at_15 + i32(2)]), WindowMin_0(_S171, _S172, n_14), WindowMax_0(_S171, _S172, n_14));
            sHistory_0[at_15] = v_15.x;
            sHistory_0[at_15 + i32(1)] = v_15.y;
            sHistory_0[at_15 + i32(2)] = v_15.z;
            cb_1 = _S172;
            rb_1 = n_14;
        }
        else
        {
            cb_1 = _S171;
            rb_1 = _S172;
        }
        if(i32(1) < rows_3)
        {
            var c_15 : vec2<i32> = q_5 + vec2<i32>(i32(0), i32(1));
            var _S179 : vec2<i32> = c_15 + vec2<i32>(i32(0), i32(1));
            var _S180 : vec2<i32> = _S179 + _S169;
            var _S181 : i32 = ((_S180.y + i32(5)) * i32(26) + (_S180.x + i32(5))) * i32(3);
            var _S182 : i32 = ((_S179.y + i32(5)) * i32(26) + (_S179.x + i32(5))) * i32(3);
            var _S183 : vec2<i32> = _S179 + _S170;
            var _S184 : i32 = ((_S183.y + i32(5)) * i32(26) + (_S183.x + i32(5))) * i32(3);
            var n_15 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S181], sMid_0[_S181 + i32(1)], sMid_0[_S181 + i32(2)]), vec3<f32>(sMid_0[_S182], sMid_0[_S182 + i32(1)], sMid_0[_S182 + i32(2)]), vec3<f32>(sMid_0[_S184], sMid_0[_S184 + i32(1)], sMid_0[_S184 + i32(2)]));
            var at_16 : i32 = ((c_15.y + i32(6)) * i32(28) + (c_15.x + i32(6))) * i32(3);
            var v_16 : vec3<f32> = clamp(vec3<f32>(sHistory_0[at_16], sHistory_0[at_16 + i32(1)], sHistory_0[at_16 + i32(2)]), WindowMin_0(cb_1, rb_1, n_15), WindowMax_0(cb_1, rb_1, n_15));
            sHistory_0[at_16] = v_16.x;
            sHistory_0[at_16 + i32(1)] = v_16.y;
            sHistory_0[at_16 + i32(2)] = v_16.z;
            cb_1 = rb_1;
            rb_1 = n_15;
        }
        if(i32(2) < rows_3)
        {
            var c_16 : vec2<i32> = q_5 + vec2<i32>(i32(0), i32(2));
            var _S185 : vec2<i32> = c_16 + vec2<i32>(i32(0), i32(1));
            var _S186 : vec2<i32> = _S185 + _S169;
            var _S187 : i32 = ((_S186.y + i32(5)) * i32(26) + (_S186.x + i32(5))) * i32(3);
            var _S188 : i32 = ((_S185.y + i32(5)) * i32(26) + (_S185.x + i32(5))) * i32(3);
            var _S189 : vec2<i32> = _S185 + _S170;
            var _S190 : i32 = ((_S189.y + i32(5)) * i32(26) + (_S189.x + i32(5))) * i32(3);
            var n_16 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S187], sMid_0[_S187 + i32(1)], sMid_0[_S187 + i32(2)]), vec3<f32>(sMid_0[_S188], sMid_0[_S188 + i32(1)], sMid_0[_S188 + i32(2)]), vec3<f32>(sMid_0[_S190], sMid_0[_S190 + i32(1)], sMid_0[_S190 + i32(2)]));
            var at_17 : i32 = ((c_16.y + i32(6)) * i32(28) + (c_16.x + i32(6))) * i32(3);
            var v_17 : vec3<f32> = clamp(vec3<f32>(sHistory_0[at_17], sHistory_0[at_17 + i32(1)], sHistory_0[at_17 + i32(2)]), WindowMin_0(cb_1, rb_1, n_16), WindowMax_0(cb_1, rb_1, n_16));
            sHistory_0[at_17] = v_17.x;
            sHistory_0[at_17 + i32(1)] = v_17.y;
            sHistory_0[at_17 + i32(2)] = v_17.z;
            cb_1 = rb_1;
            rb_1 = n_16;
        }
        if(i32(3) < rows_3)
        {
            var c_17 : vec2<i32> = q_5 + vec2<i32>(i32(0), i32(3));
            var _S191 : vec2<i32> = c_17 + vec2<i32>(i32(0), i32(1));
            var _S192 : vec2<i32> = _S191 + _S169;
            var _S193 : i32 = ((_S192.y + i32(5)) * i32(26) + (_S192.x + i32(5))) * i32(3);
            var _S194 : i32 = ((_S191.y + i32(5)) * i32(26) + (_S191.x + i32(5))) * i32(3);
            var _S195 : vec2<i32> = _S191 + _S170;
            var _S196 : i32 = ((_S195.y + i32(5)) * i32(26) + (_S195.x + i32(5))) * i32(3);
            var n_17 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S193], sMid_0[_S193 + i32(1)], sMid_0[_S193 + i32(2)]), vec3<f32>(sMid_0[_S194], sMid_0[_S194 + i32(1)], sMid_0[_S194 + i32(2)]), vec3<f32>(sMid_0[_S196], sMid_0[_S196 + i32(1)], sMid_0[_S196 + i32(2)]));
            var at_18 : i32 = ((c_17.y + i32(6)) * i32(28) + (c_17.x + i32(6))) * i32(3);
            var v_18 : vec3<f32> = clamp(vec3<f32>(sHistory_0[at_18], sHistory_0[at_18 + i32(1)], sHistory_0[at_18 + i32(2)]), WindowMin_0(cb_1, rb_1, n_17), WindowMax_0(cb_1, rb_1, n_17));
            sHistory_0[at_18] = v_18.x;
            sHistory_0[at_18 + i32(1)] = v_18.y;
            sHistory_0[at_18 + i32(2)] = v_18.z;
        }
    }
    workgroupBarrier();
    var q_6 : vec2<i32>;
    var rows_4 : i32 = StripStart_0(lid_1, i32(3), i32(3), &(q_6));
    var ca_1 : Row3_0;
    var ba_0 : Row3_0;
    if(rows_4 > i32(0))
    {
        const _S197 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S198 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S199 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S200 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[(((q_6 + _S197 + _S198).y + i32(4)) * i32(24) + ((q_6 + _S197 + _S198).x + i32(4))) * i32(3)], sInClamped_0[(((q_6 + _S197 + _S198).y + i32(4)) * i32(24) + ((q_6 + _S197 + _S198).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q_6 + _S197 + _S198).y + i32(4)) * i32(24) + ((q_6 + _S197 + _S198).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q_6 + _S197).y + i32(4)) * i32(24) + ((q_6 + _S197).x + i32(4))) * i32(3)], sInClamped_0[(((q_6 + _S197).y + i32(4)) * i32(24) + ((q_6 + _S197).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q_6 + _S197).y + i32(4)) * i32(24) + ((q_6 + _S197).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q_6 + _S197 + _S199).y + i32(4)) * i32(24) + ((q_6 + _S197 + _S199).x + i32(4))) * i32(3)], sInClamped_0[(((q_6 + _S197 + _S199).y + i32(4)) * i32(24) + ((q_6 + _S197 + _S199).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q_6 + _S197 + _S199).y + i32(4)) * i32(24) + ((q_6 + _S197 + _S199).x + i32(4))) * i32(3) + i32(2)]));
        var _S201 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[(((q_6 + _S198).y + i32(4)) * i32(24) + ((q_6 + _S198).x + i32(4))) * i32(3)], sInClamped_0[(((q_6 + _S198).y + i32(4)) * i32(24) + ((q_6 + _S198).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q_6 + _S198).y + i32(4)) * i32(24) + ((q_6 + _S198).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[((q_6.y + i32(4)) * i32(24) + (q_6.x + i32(4))) * i32(3)], sInClamped_0[((q_6.y + i32(4)) * i32(24) + (q_6.x + i32(4))) * i32(3) + i32(1)], sInClamped_0[((q_6.y + i32(4)) * i32(24) + (q_6.x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q_6 + _S199).y + i32(4)) * i32(24) + ((q_6 + _S199).x + i32(4))) * i32(3)], sInClamped_0[(((q_6 + _S199).y + i32(4)) * i32(24) + ((q_6 + _S199).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q_6 + _S199).y + i32(4)) * i32(24) + ((q_6 + _S199).x + i32(4))) * i32(3) + i32(2)]));
        var _S202 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[(((q_6 + _S197 + _S198).y + i32(6)) * i32(28) + ((q_6 + _S197 + _S198).x + i32(6))) * i32(3)], sHistory_0[(((q_6 + _S197 + _S198).y + i32(6)) * i32(28) + ((q_6 + _S197 + _S198).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_6 + _S197 + _S198).y + i32(6)) * i32(28) + ((q_6 + _S197 + _S198).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_6 + _S197).y + i32(6)) * i32(28) + ((q_6 + _S197).x + i32(6))) * i32(3)], sHistory_0[(((q_6 + _S197).y + i32(6)) * i32(28) + ((q_6 + _S197).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_6 + _S197).y + i32(6)) * i32(28) + ((q_6 + _S197).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_6 + _S197 + _S199).y + i32(6)) * i32(28) + ((q_6 + _S197 + _S199).x + i32(6))) * i32(3)], sHistory_0[(((q_6 + _S197 + _S199).y + i32(6)) * i32(28) + ((q_6 + _S197 + _S199).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_6 + _S197 + _S199).y + i32(6)) * i32(28) + ((q_6 + _S197 + _S199).x + i32(6))) * i32(3) + i32(2)]));
        var _S203 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[(((q_6 + _S198).y + i32(6)) * i32(28) + ((q_6 + _S198).x + i32(6))) * i32(3)], sHistory_0[(((q_6 + _S198).y + i32(6)) * i32(28) + ((q_6 + _S198).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_6 + _S198).y + i32(6)) * i32(28) + ((q_6 + _S198).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[((q_6.y + i32(6)) * i32(28) + (q_6.x + i32(6))) * i32(3)], sHistory_0[((q_6.y + i32(6)) * i32(28) + (q_6.x + i32(6))) * i32(3) + i32(1)], sHistory_0[((q_6.y + i32(6)) * i32(28) + (q_6.x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_6 + _S199).y + i32(6)) * i32(28) + ((q_6 + _S199).x + i32(6))) * i32(3)], sHistory_0[(((q_6 + _S199).y + i32(6)) * i32(28) + ((q_6 + _S199).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_6 + _S199).y + i32(6)) * i32(28) + ((q_6 + _S199).x + i32(6))) * i32(3) + i32(2)]));
        if(i32(0) < rows_4)
        {
            var _S204 : vec2<i32> = q_6 + vec2<i32>(i32(0), i32(1));
            var _S205 : vec2<i32> = _S204 + _S198;
            var _S206 : i32 = _S205.y;
            var _S207 : i32 = _S205.x;
            var _S208 : i32 = ((_S206 + i32(4)) * i32(24) + (_S207 + i32(4))) * i32(3);
            var _S209 : i32 = _S204.y;
            var _S210 : i32 = _S204.x;
            var _S211 : i32 = ((_S209 + i32(4)) * i32(24) + (_S210 + i32(4))) * i32(3);
            var _S212 : vec2<i32> = _S204 + _S199;
            var _S213 : i32 = _S212.y;
            var _S214 : i32 = _S212.x;
            var _S215 : i32 = ((_S213 + i32(4)) * i32(24) + (_S214 + i32(4))) * i32(3);
            var inext_0 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[_S208], sInClamped_0[_S208 + i32(1)], sInClamped_0[_S208 + i32(2)]), vec3<f32>(sInClamped_0[_S211], sInClamped_0[_S211 + i32(1)], sInClamped_0[_S211 + i32(2)]), vec3<f32>(sInClamped_0[_S215], sInClamped_0[_S215 + i32(1)], sInClamped_0[_S215 + i32(2)]));
            var _S216 : i32 = ((_S206 + i32(6)) * i32(28) + (_S207 + i32(6))) * i32(3);
            var _S217 : i32 = ((_S209 + i32(6)) * i32(28) + (_S210 + i32(6))) * i32(3);
            var _S218 : i32 = ((_S213 + i32(6)) * i32(28) + (_S214 + i32(6))) * i32(3);
            var hnext_0 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S216], sHistory_0[_S216 + i32(1)], sHistory_0[_S216 + i32(2)]), vec3<f32>(sHistory_0[_S217], sHistory_0[_S217 + i32(1)], sHistory_0[_S217 + i32(2)]), vec3<f32>(sHistory_0[_S218], sHistory_0[_S218 + i32(1)], sHistory_0[_S218 + i32(2)]));
            var _S219 : i32 = q_6.y;
            var _S220 : i32 = q_6.x;
            var at_19 : i32 = ((_S219 + i32(4)) * i32(24) + (_S220 + i32(4))) * i32(3);
            var v_19 : vec3<f32> = WindowBlur_0(_S200, _S201, inext_0);
            sBlur_0[at_19] = v_19.x;
            sBlur_0[at_19 + i32(1)] = v_19.y;
            sBlur_0[at_19 + i32(2)] = v_19.z;
            var at_20 : i32 = ((_S219 + i32(5)) * i32(26) + (_S220 + i32(5))) * i32(3);
            var v_20 : vec3<f32> = WindowBlur_0(_S202, _S203, hnext_0);
            sMid_0[at_20] = v_20.x;
            sMid_0[at_20 + i32(1)] = v_20.y;
            sMid_0[at_20 + i32(2)] = v_20.z;
            cb_1 = _S201;
            rb_1 = inext_0;
            ca_1 = _S203;
            ba_0 = hnext_0;
        }
        else
        {
            cb_1 = _S200;
            rb_1 = _S201;
            ca_1 = _S202;
            ba_0 = _S203;
        }
        if(i32(1) < rows_4)
        {
            var c_18 : vec2<i32> = q_6 + vec2<i32>(i32(0), i32(1));
            var _S221 : vec2<i32> = c_18 + vec2<i32>(i32(0), i32(1));
            var _S222 : vec2<i32> = _S221 + _S198;
            var _S223 : i32 = _S222.y;
            var _S224 : i32 = _S222.x;
            var _S225 : i32 = ((_S223 + i32(4)) * i32(24) + (_S224 + i32(4))) * i32(3);
            var _S226 : i32 = _S221.y;
            var _S227 : i32 = _S221.x;
            var _S228 : i32 = ((_S226 + i32(4)) * i32(24) + (_S227 + i32(4))) * i32(3);
            var _S229 : vec2<i32> = _S221 + _S199;
            var _S230 : i32 = _S229.y;
            var _S231 : i32 = _S229.x;
            var _S232 : i32 = ((_S230 + i32(4)) * i32(24) + (_S231 + i32(4))) * i32(3);
            var inext_1 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[_S225], sInClamped_0[_S225 + i32(1)], sInClamped_0[_S225 + i32(2)]), vec3<f32>(sInClamped_0[_S228], sInClamped_0[_S228 + i32(1)], sInClamped_0[_S228 + i32(2)]), vec3<f32>(sInClamped_0[_S232], sInClamped_0[_S232 + i32(1)], sInClamped_0[_S232 + i32(2)]));
            var _S233 : i32 = ((_S223 + i32(6)) * i32(28) + (_S224 + i32(6))) * i32(3);
            var _S234 : i32 = ((_S226 + i32(6)) * i32(28) + (_S227 + i32(6))) * i32(3);
            var _S235 : i32 = ((_S230 + i32(6)) * i32(28) + (_S231 + i32(6))) * i32(3);
            var hnext_1 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S233], sHistory_0[_S233 + i32(1)], sHistory_0[_S233 + i32(2)]), vec3<f32>(sHistory_0[_S234], sHistory_0[_S234 + i32(1)], sHistory_0[_S234 + i32(2)]), vec3<f32>(sHistory_0[_S235], sHistory_0[_S235 + i32(1)], sHistory_0[_S235 + i32(2)]));
            var _S236 : i32 = c_18.y;
            var _S237 : i32 = c_18.x;
            var at_21 : i32 = ((_S236 + i32(4)) * i32(24) + (_S237 + i32(4))) * i32(3);
            var v_21 : vec3<f32> = WindowBlur_0(cb_1, rb_1, inext_1);
            sBlur_0[at_21] = v_21.x;
            sBlur_0[at_21 + i32(1)] = v_21.y;
            sBlur_0[at_21 + i32(2)] = v_21.z;
            var at_22 : i32 = ((_S236 + i32(5)) * i32(26) + (_S237 + i32(5))) * i32(3);
            var v_22 : vec3<f32> = WindowBlur_0(ca_1, ba_0, hnext_1);
            sMid_0[at_22] = v_22.x;
            sMid_0[at_22 + i32(1)] = v_22.y;
            sMid_0[at_22 + i32(2)] = v_22.z;
            cb_1 = rb_1;
            rb_1 = inext_1;
            ca_1 = ba_0;
            ba_0 = hnext_1;
        }
        if(i32(2) < rows_4)
        {
            var c_19 : vec2<i32> = q_6 + vec2<i32>(i32(0), i32(2));
            var _S238 : vec2<i32> = c_19 + vec2<i32>(i32(0), i32(1));
            var _S239 : vec2<i32> = _S238 + _S198;
            var _S240 : i32 = _S239.y;
            var _S241 : i32 = _S239.x;
            var _S242 : i32 = ((_S240 + i32(4)) * i32(24) + (_S241 + i32(4))) * i32(3);
            var _S243 : i32 = _S238.y;
            var _S244 : i32 = _S238.x;
            var _S245 : i32 = ((_S243 + i32(4)) * i32(24) + (_S244 + i32(4))) * i32(3);
            var _S246 : vec2<i32> = _S238 + _S199;
            var _S247 : i32 = _S246.y;
            var _S248 : i32 = _S246.x;
            var _S249 : i32 = ((_S247 + i32(4)) * i32(24) + (_S248 + i32(4))) * i32(3);
            var _S250 : i32 = ((_S240 + i32(6)) * i32(28) + (_S241 + i32(6))) * i32(3);
            var _S251 : i32 = ((_S243 + i32(6)) * i32(28) + (_S244 + i32(6))) * i32(3);
            var _S252 : i32 = ((_S247 + i32(6)) * i32(28) + (_S248 + i32(6))) * i32(3);
            var hnext_2 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S250], sHistory_0[_S250 + i32(1)], sHistory_0[_S250 + i32(2)]), vec3<f32>(sHistory_0[_S251], sHistory_0[_S251 + i32(1)], sHistory_0[_S251 + i32(2)]), vec3<f32>(sHistory_0[_S252], sHistory_0[_S252 + i32(1)], sHistory_0[_S252 + i32(2)]));
            var _S253 : i32 = c_19.y;
            var _S254 : i32 = c_19.x;
            var at_23 : i32 = ((_S253 + i32(4)) * i32(24) + (_S254 + i32(4))) * i32(3);
            var v_23 : vec3<f32> = WindowBlur_0(cb_1, rb_1, MakeRow_0(vec3<f32>(sInClamped_0[_S242], sInClamped_0[_S242 + i32(1)], sInClamped_0[_S242 + i32(2)]), vec3<f32>(sInClamped_0[_S245], sInClamped_0[_S245 + i32(1)], sInClamped_0[_S245 + i32(2)]), vec3<f32>(sInClamped_0[_S249], sInClamped_0[_S249 + i32(1)], sInClamped_0[_S249 + i32(2)])));
            sBlur_0[at_23] = v_23.x;
            sBlur_0[at_23 + i32(1)] = v_23.y;
            sBlur_0[at_23 + i32(2)] = v_23.z;
            var at_24 : i32 = ((_S253 + i32(5)) * i32(26) + (_S254 + i32(5))) * i32(3);
            var v_24 : vec3<f32> = WindowBlur_0(ca_1, ba_0, hnext_2);
            sMid_0[at_24] = v_24.x;
            sMid_0[at_24 + i32(1)] = v_24.y;
            sMid_0[at_24 + i32(2)] = v_24.z;
        }
    }
    workgroupBarrier();
    const _S255 : vec3<f32> = vec3<f32>(1.00000001504746622e+30f, 1.00000001504746622e+30f, 1.00000001504746622e+30f);
    const _S256 : vec3<f32> = vec3<f32>(-1.00000001504746622e+30f, -1.00000001504746622e+30f, -1.00000001504746622e+30f);
    const _S257 : vec2<i32> = vec2<i32>(i32(-1), i32(-1));
    var _S258 : vec2<i32> = _S16 + _S257;
    var _S259 : i32 = ((_S258.y + i32(4)) * i32(24) + (_S258.x + i32(4))) * i32(3);
    var _S260 : i32 = _S259 + i32(1);
    var _S261 : i32 = _S259 + i32(2);
    var s_0 : vec3<f32> = vec3<f32>(sInClamped_0[_S259], sInClamped_0[_S260], sInClamped_0[_S261]);
    const _S262 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
    var _S263 : vec2<i32> = _S16 + _S262;
    var _S264 : i32 = ((_S263.y + i32(4)) * i32(24) + (_S263.x + i32(4))) * i32(3);
    var _S265 : i32 = _S264 + i32(1);
    var _S266 : i32 = _S264 + i32(2);
    var s_1 : vec3<f32> = vec3<f32>(sInClamped_0[_S264], sInClamped_0[_S265], sInClamped_0[_S266]);
    const _S267 : vec2<i32> = vec2<i32>(i32(1), i32(-1));
    var _S268 : vec2<i32> = _S16 + _S267;
    var _S269 : i32 = ((_S268.y + i32(4)) * i32(24) + (_S268.x + i32(4))) * i32(3);
    var _S270 : i32 = _S269 + i32(1);
    var _S271 : i32 = _S269 + i32(2);
    var s_2 : vec3<f32> = vec3<f32>(sInClamped_0[_S269], sInClamped_0[_S270], sInClamped_0[_S271]);
    const _S272 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
    var _S273 : vec2<i32> = _S16 + _S272;
    var _S274 : i32 = ((_S273.y + i32(4)) * i32(24) + (_S273.x + i32(4))) * i32(3);
    var _S275 : i32 = _S274 + i32(1);
    var _S276 : i32 = _S274 + i32(2);
    var s_3 : vec3<f32> = vec3<f32>(sInClamped_0[_S274], sInClamped_0[_S275], sInClamped_0[_S276]);
    var _S277 : i32 = ((_S22 + i32(4)) * i32(24) + (_S23 + i32(4))) * i32(3);
    var _S278 : i32 = _S277 + i32(1);
    var _S279 : i32 = _S277 + i32(2);
    var s_4 : vec3<f32> = vec3<f32>(sInClamped_0[_S277], sInClamped_0[_S278], sInClamped_0[_S279]);
    const _S280 : vec2<i32> = vec2<i32>(i32(1), i32(0));
    var _S281 : vec2<i32> = _S16 + _S280;
    var _S282 : i32 = ((_S281.y + i32(4)) * i32(24) + (_S281.x + i32(4))) * i32(3);
    var _S283 : i32 = _S282 + i32(1);
    var _S284 : i32 = _S282 + i32(2);
    var s_5 : vec3<f32> = vec3<f32>(sInClamped_0[_S282], sInClamped_0[_S283], sInClamped_0[_S284]);
    const _S285 : vec2<i32> = vec2<i32>(i32(-1), i32(1));
    var _S286 : vec2<i32> = _S16 + _S285;
    var _S287 : i32 = ((_S286.y + i32(4)) * i32(24) + (_S286.x + i32(4))) * i32(3);
    var _S288 : i32 = _S287 + i32(1);
    var _S289 : i32 = _S287 + i32(2);
    var s_6 : vec3<f32> = vec3<f32>(sInClamped_0[_S287], sInClamped_0[_S288], sInClamped_0[_S289]);
    const _S290 : vec2<i32> = vec2<i32>(i32(0), i32(1));
    var _S291 : vec2<i32> = _S16 + _S290;
    var _S292 : i32 = ((_S291.y + i32(4)) * i32(24) + (_S291.x + i32(4))) * i32(3);
    var _S293 : i32 = _S292 + i32(1);
    var _S294 : i32 = _S292 + i32(2);
    var s_7 : vec3<f32> = vec3<f32>(sInClamped_0[_S292], sInClamped_0[_S293], sInClamped_0[_S294]);
    const _S295 : vec2<i32> = vec2<i32>(i32(1), i32(1));
    var _S296 : vec2<i32> = _S16 + _S295;
    var _S297 : i32 = ((_S296.y + i32(4)) * i32(24) + (_S296.x + i32(4))) * i32(3);
    var _S298 : i32 = _S297 + i32(1);
    var _S299 : i32 = _S297 + i32(2);
    var s_8 : vec3<f32> = vec3<f32>(sInClamped_0[_S297], sInClamped_0[_S298], sInClamped_0[_S299]);
    var _S300 : i32 = ((_S22 + i32(5)) * i32(26) + (_S23 + i32(5))) * i32(3);
    var disagreement_0 : vec3<f32> = max(abs(vec3<f32>(sBlur_0[_S277], sBlur_0[_S278], sBlur_0[_S279]) - vec3<f32>(sMid_0[_S300], sMid_0[_S300 + i32(1)], sMid_0[_S300 + i32(2)])), (max(max(max(max(max(max(max(max(max(_S256, s_0), s_1), s_2), s_3), s_4), s_5), s_6), s_7), s_8) - min(min(min(min(min(min(min(min(min(_S255, s_0), s_1), s_2), s_3), s_4), s_5), s_6), s_7), s_8)) * vec3<f32>(0.25f) + vec3<f32>(0.000244140625f));
    var q4_0 : vec2<i32>;
    var rows4_0 : i32 = StripStart_0(lid_1, i32(2), i32(2), &(q4_0));
    const _S301 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    var _S302 : Row3_0 = MakeRow_0(_S301, _S301, _S301);
    var bb_0 : Row3_0;
    var ra_1 : Row3_0;
    if(rows4_0 > i32(0))
    {
        const _S303 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S304 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S305 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S306 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[(((q4_0 + _S303 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S304).x + i32(4))) * i32(3)], sInClamped_0[(((q4_0 + _S303 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S304).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q4_0 + _S303 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S304).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q4_0 + _S303).y + i32(4)) * i32(24) + ((q4_0 + _S303).x + i32(4))) * i32(3)], sInClamped_0[(((q4_0 + _S303).y + i32(4)) * i32(24) + ((q4_0 + _S303).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q4_0 + _S303).y + i32(4)) * i32(24) + ((q4_0 + _S303).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q4_0 + _S303 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S305).x + i32(4))) * i32(3)], sInClamped_0[(((q4_0 + _S303 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S305).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q4_0 + _S303 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S305).x + i32(4))) * i32(3) + i32(2)]));
        var _S307 : Row3_0 = MakeRow_0(vec3<f32>(sBlur_0[(((q4_0 + _S303 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S304).x + i32(4))) * i32(3)], sBlur_0[(((q4_0 + _S303 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S304).x + i32(4))) * i32(3) + i32(1)], sBlur_0[(((q4_0 + _S303 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S304).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sBlur_0[(((q4_0 + _S303).y + i32(4)) * i32(24) + ((q4_0 + _S303).x + i32(4))) * i32(3)], sBlur_0[(((q4_0 + _S303).y + i32(4)) * i32(24) + ((q4_0 + _S303).x + i32(4))) * i32(3) + i32(1)], sBlur_0[(((q4_0 + _S303).y + i32(4)) * i32(24) + ((q4_0 + _S303).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sBlur_0[(((q4_0 + _S303 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S305).x + i32(4))) * i32(3)], sBlur_0[(((q4_0 + _S303 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S305).x + i32(4))) * i32(3) + i32(1)], sBlur_0[(((q4_0 + _S303 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S303 + _S305).x + i32(4))) * i32(3) + i32(2)]));
        var _S308 : Row3_0 = MakeRow_0(vec3<f32>(sBlur_0[(((q4_0 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S304).x + i32(4))) * i32(3)], sBlur_0[(((q4_0 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S304).x + i32(4))) * i32(3) + i32(1)], sBlur_0[(((q4_0 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S304).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sBlur_0[((q4_0.y + i32(4)) * i32(24) + (q4_0.x + i32(4))) * i32(3)], sBlur_0[((q4_0.y + i32(4)) * i32(24) + (q4_0.x + i32(4))) * i32(3) + i32(1)], sBlur_0[((q4_0.y + i32(4)) * i32(24) + (q4_0.x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sBlur_0[(((q4_0 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S305).x + i32(4))) * i32(3)], sBlur_0[(((q4_0 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S305).x + i32(4))) * i32(3) + i32(1)], sBlur_0[(((q4_0 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S305).x + i32(4))) * i32(3) + i32(2)]));
        var _S309 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[(((q4_0 + _S303 + _S304).y + i32(6)) * i32(28) + ((q4_0 + _S303 + _S304).x + i32(6))) * i32(3)], sInput_0[(((q4_0 + _S303 + _S304).y + i32(6)) * i32(28) + ((q4_0 + _S303 + _S304).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q4_0 + _S303 + _S304).y + i32(6)) * i32(28) + ((q4_0 + _S303 + _S304).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q4_0 + _S303).y + i32(6)) * i32(28) + ((q4_0 + _S303).x + i32(6))) * i32(3)], sInput_0[(((q4_0 + _S303).y + i32(6)) * i32(28) + ((q4_0 + _S303).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q4_0 + _S303).y + i32(6)) * i32(28) + ((q4_0 + _S303).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q4_0 + _S303 + _S305).y + i32(6)) * i32(28) + ((q4_0 + _S303 + _S305).x + i32(6))) * i32(3)], sInput_0[(((q4_0 + _S303 + _S305).y + i32(6)) * i32(28) + ((q4_0 + _S303 + _S305).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q4_0 + _S303 + _S305).y + i32(6)) * i32(28) + ((q4_0 + _S303 + _S305).x + i32(6))) * i32(3) + i32(2)]));
        var _S310 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[(((q4_0 + _S304).y + i32(6)) * i32(28) + ((q4_0 + _S304).x + i32(6))) * i32(3)], sInput_0[(((q4_0 + _S304).y + i32(6)) * i32(28) + ((q4_0 + _S304).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q4_0 + _S304).y + i32(6)) * i32(28) + ((q4_0 + _S304).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[((q4_0.y + i32(6)) * i32(28) + (q4_0.x + i32(6))) * i32(3)], sInput_0[((q4_0.y + i32(6)) * i32(28) + (q4_0.x + i32(6))) * i32(3) + i32(1)], sInput_0[((q4_0.y + i32(6)) * i32(28) + (q4_0.x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q4_0 + _S305).y + i32(6)) * i32(28) + ((q4_0 + _S305).x + i32(6))) * i32(3)], sInput_0[(((q4_0 + _S305).y + i32(6)) * i32(28) + ((q4_0 + _S305).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q4_0 + _S305).y + i32(6)) * i32(28) + ((q4_0 + _S305).x + i32(6))) * i32(3) + i32(2)]));
        cb_1 = MakeRow_0(vec3<f32>(sInClamped_0[(((q4_0 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S304).x + i32(4))) * i32(3)], sInClamped_0[(((q4_0 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S304).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q4_0 + _S304).y + i32(4)) * i32(24) + ((q4_0 + _S304).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[((q4_0.y + i32(4)) * i32(24) + (q4_0.x + i32(4))) * i32(3)], sInClamped_0[((q4_0.y + i32(4)) * i32(24) + (q4_0.x + i32(4))) * i32(3) + i32(1)], sInClamped_0[((q4_0.y + i32(4)) * i32(24) + (q4_0.x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q4_0 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S305).x + i32(4))) * i32(3)], sInClamped_0[(((q4_0 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S305).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q4_0 + _S305).y + i32(4)) * i32(24) + ((q4_0 + _S305).x + i32(4))) * i32(3) + i32(2)]));
        rb_1 = _S310;
        ca_1 = _S306;
        ba_0 = _S307;
        bb_0 = _S308;
        ra_1 = _S309;
    }
    else
    {
        cb_1 = _S302;
        rb_1 = _S302;
        ca_1 = _S302;
        ba_0 = _S302;
        bb_0 = _S302;
        ra_1 = _S302;
    }
    for(;;)
    {
        for(;;)
        {
            for(;;)
            {
                if(i32(0) >= rows4_0)
                {
                    _S9 = i32(0);
                    break;
                }
                var _S311 : vec2<i32> = q4_0;
                const _S312 : vec2<i32> = vec2<i32>(i32(0), i32(1));
                var _S313 : vec2<i32> = q4_0 + _S312;
                const _S314 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
                var _S315 : vec2<i32> = _S313 + _S314;
                var _S316 : i32 = _S315.y;
                var _S317 : i32 = _S315.x;
                var _S318 : i32 = ((_S316 + i32(4)) * i32(24) + (_S317 + i32(4))) * i32(3);
                var _S319 : i32 = _S318 + i32(1);
                var _S320 : i32 = _S318 + i32(2);
                var _S321 : i32 = _S313.y;
                var _S322 : i32 = _S313.x;
                var _S323 : i32 = ((_S321 + i32(4)) * i32(24) + (_S322 + i32(4))) * i32(3);
                var _S324 : i32 = _S323 + i32(1);
                var _S325 : i32 = _S323 + i32(2);
                const _S326 : vec2<i32> = vec2<i32>(i32(1), i32(0));
                var _S327 : vec2<i32> = _S313 + _S326;
                var _S328 : i32 = _S327.y;
                var _S329 : i32 = _S327.x;
                var _S330 : i32 = ((_S328 + i32(4)) * i32(24) + (_S329 + i32(4))) * i32(3);
                var _S331 : i32 = _S330 + i32(1);
                var _S332 : i32 = _S330 + i32(2);
                var cn_0 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[_S318], sInClamped_0[_S319], sInClamped_0[_S320]), vec3<f32>(sInClamped_0[_S323], sInClamped_0[_S324], sInClamped_0[_S325]), vec3<f32>(sInClamped_0[_S330], sInClamped_0[_S331], sInClamped_0[_S332]));
                var bn_0 : Row3_0 = MakeRow_0(vec3<f32>(sBlur_0[_S318], sBlur_0[_S319], sBlur_0[_S320]), vec3<f32>(sBlur_0[_S323], sBlur_0[_S324], sBlur_0[_S325]), vec3<f32>(sBlur_0[_S330], sBlur_0[_S331], sBlur_0[_S332]));
                var _S333 : i32 = ((_S316 + i32(6)) * i32(28) + (_S317 + i32(6))) * i32(3);
                var _S334 : i32 = ((_S321 + i32(6)) * i32(28) + (_S322 + i32(6))) * i32(3);
                var _S335 : i32 = ((_S328 + i32(6)) * i32(28) + (_S329 + i32(6))) * i32(3);
                var rn_0 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S333], sInput_0[_S333 + i32(1)], sInput_0[_S333 + i32(2)]), vec3<f32>(sInput_0[_S334], sInput_0[_S334 + i32(1)], sInput_0[_S334 + i32(2)]), vec3<f32>(sInput_0[_S335], sInput_0[_S335 + i32(1)], sInput_0[_S335 + i32(2)]));
                var _S336 : i32 = q4_0.y;
                var _S337 : i32 = q4_0.x;
                var _S338 : i32 = ((_S336 + i32(5)) * i32(26) + (_S337 + i32(5))) * i32(3);
                var fh_0 : vec3<f32> = vec3<f32>(sMid_0[_S338], sMid_0[_S338 + i32(1)], sMid_0[_S338 + i32(2)]);
                var _S339 : Row3_0 = cb_1;
                var _S340 : Row3_0 = rb_1;
                var inLo_0 : vec3<f32> = WindowMin_0(ca_1, cb_1, cn_0);
                var inHi_0 : vec3<f32> = WindowMax_0(ca_1, cb_1, cn_0);
                var boxLo_1 : vec3<f32> = WindowMin_0(ba_0, bb_0, bn_0);
                var boxHi_1 : vec3<f32> = WindowMax_0(ba_0, bb_0, bn_0);
                var sumIn_0 : vec3<f32> = WindowSum_0(ca_1, cb_1, cn_0);
                var sumDiff_0 : vec3<f32> = WindowDifference_0(ra_1, rb_1, rn_0, ca_1, cb_1, cn_0);
                if((p_0.control_0.w) > 0.0f)
                {
                    var _S341 : vec3<i32> = vec3<i32>(clamp(origin_0 + _S311, vec2<i32>(i32(0), i32(0)), _S15), i32(0));
                    var relax_0 : f32 = saturate((textureLoad((uThinGeometry_0), ((_S341)).xy, ((_S341)).z)).y * p_0.control_0.w);
                    if(relax_0 > 0.0078740157186985f)
                    {
                        var _S342 : vec2<i32> = _S311 + _S257;
                        var _S343 : i32 = ((_S342.y + i32(5)) * i32(26) + (_S342.x + i32(5))) * i32(3);
                        var b_5 : vec3<f32> = vec3<f32>(sMid_0[_S343], sMid_0[_S343 + i32(1)], sMid_0[_S343 + i32(2)]);
                        var _S344 : vec2<i32> = _S311 + _S262;
                        var _S345 : i32 = ((_S344.y + i32(5)) * i32(26) + (_S344.x + i32(5))) * i32(3);
                        var b_6 : vec3<f32> = vec3<f32>(sMid_0[_S345], sMid_0[_S345 + i32(1)], sMid_0[_S345 + i32(2)]);
                        var _S346 : vec2<i32> = _S311 + _S267;
                        var _S347 : i32 = ((_S346.y + i32(5)) * i32(26) + (_S346.x + i32(5))) * i32(3);
                        var b_7 : vec3<f32> = vec3<f32>(sMid_0[_S347], sMid_0[_S347 + i32(1)], sMid_0[_S347 + i32(2)]);
                        var _S348 : vec2<i32> = _S311 + _S272;
                        var _S349 : i32 = ((_S348.y + i32(5)) * i32(26) + (_S348.x + i32(5))) * i32(3);
                        var b_8 : vec3<f32> = vec3<f32>(sMid_0[_S349], sMid_0[_S349 + i32(1)], sMid_0[_S349 + i32(2)]);
                        var b_9 : vec3<f32> = vec3<f32>(sMid_0[_S338], sMid_0[_S338 + i32(1)], sMid_0[_S338 + i32(2)]);
                        var _S350 : vec2<i32> = _S311 + _S280;
                        var _S351 : i32 = ((_S350.y + i32(5)) * i32(26) + (_S350.x + i32(5))) * i32(3);
                        var b_10 : vec3<f32> = vec3<f32>(sMid_0[_S351], sMid_0[_S351 + i32(1)], sMid_0[_S351 + i32(2)]);
                        var _S352 : vec2<i32> = _S311 + _S285;
                        var _S353 : i32 = ((_S352.y + i32(5)) * i32(26) + (_S352.x + i32(5))) * i32(3);
                        var b_11 : vec3<f32> = vec3<f32>(sMid_0[_S353], sMid_0[_S353 + i32(1)], sMid_0[_S353 + i32(2)]);
                        var _S354 : vec2<i32> = _S311 + _S290;
                        var _S355 : i32 = ((_S354.y + i32(5)) * i32(26) + (_S354.x + i32(5))) * i32(3);
                        var b_12 : vec3<f32> = vec3<f32>(sMid_0[_S355], sMid_0[_S355 + i32(1)], sMid_0[_S355 + i32(2)]);
                        var _S356 : vec2<i32> = _S311 + _S295;
                        var _S357 : i32 = ((_S356.y + i32(5)) * i32(26) + (_S356.x + i32(5))) * i32(3);
                        var b_13 : vec3<f32> = vec3<f32>(sMid_0[_S357], sMid_0[_S357 + i32(1)], sMid_0[_S357 + i32(2)]);
                        var _S358 : vec3<f32> = vec3<f32>(relax_0);
                        var _S359 : vec3<f32> = mix(boxHi_1, max(boxHi_1, max(max(max(max(max(max(max(max(max(_S256, b_5), b_6), b_7), b_8), b_9), b_10), b_11), b_12), b_13)), _S358);
                        boxLo_0 = mix(boxLo_1, min(boxLo_1, min(min(min(min(min(min(min(min(min(_S255, b_5), b_6), b_7), b_8), b_9), b_10), b_11), b_12), b_13)), _S358);
                        boxHi_0 = _S359;
                    }
                    else
                    {
                        boxLo_0 = boxLo_1;
                        boxHi_0 = boxHi_1;
                    }
                }
                else
                {
                    boxLo_0 = boxLo_1;
                    boxHi_0 = boxHi_1;
                }
                var _S360 : vec3<f32> = vec3<f32>(9.0f);
                var _S361 : vec3<f32> = vec3<f32>(8.0f);
                var _S362 : vec3<f32> = vec3<f32>(0.00048828125f);
                var err_0 : vec3<f32> = max(max(_S362, min(abs((_S360 * abs(_S340.m_0 - _S339.m_0) - sumDiff_0) / _S361), abs((_S360 * _S339.m_0 - sumIn_0) / _S361))), (inHi_0 - inLo_0) / vec3<f32>(16.0f)) + vec3<f32>(0.00048828125f);
                var removed_0 : vec3<f32> = abs(clamp(fh_0, boxLo_0 - err_0, boxHi_0 + err_0) - fh_0);
                var at_25 : i32 = ((_S336 + i32(6)) * i32(28) + (_S337 + i32(6))) * i32(3);
                sHistory_0[at_25] = removed_0.x;
                sHistory_0[at_25 + i32(1)] = removed_0.y;
                sHistory_0[at_25 + i32(2)] = removed_0.z;
                _S9 = i32(2);
                _S10 = _S312;
                _S11 = _S314;
                _S12 = _S326;
                ca_1 = cn_0;
                ba_0 = rn_0;
                ra_1 = bn_0;
                _S13 = _S362;
                break;
            }
            if(_S9 != i32(2))
            {
                break;
            }
            _S9 = i32(1);
            break;
        }
        if(_S9 != i32(1))
        {
            break;
        }
        for(;;)
        {
            for(;;)
            {
                if(i32(1) >= rows4_0)
                {
                    _S9 = i32(0);
                    break;
                }
                var q_7 : vec2<i32> = q4_0 + _S290;
                var _S363 : vec2<i32> = q_7 + _S10;
                var _S364 : vec2<i32> = _S363 + _S11;
                var _S365 : i32 = _S364.y;
                var _S366 : i32 = _S364.x;
                var _S367 : i32 = ((_S365 + i32(4)) * i32(24) + (_S366 + i32(4))) * i32(3);
                var _S368 : i32 = _S367 + i32(1);
                var _S369 : i32 = _S367 + i32(2);
                var _S370 : i32 = _S363.y;
                var _S371 : i32 = _S363.x;
                var _S372 : i32 = ((_S370 + i32(4)) * i32(24) + (_S371 + i32(4))) * i32(3);
                var _S373 : i32 = _S372 + i32(1);
                var _S374 : i32 = _S372 + i32(2);
                var _S375 : vec2<i32> = _S363 + _S12;
                var _S376 : i32 = _S375.y;
                var _S377 : i32 = _S375.x;
                var _S378 : i32 = ((_S376 + i32(4)) * i32(24) + (_S377 + i32(4))) * i32(3);
                var _S379 : i32 = _S378 + i32(1);
                var _S380 : i32 = _S378 + i32(2);
                var cn_1 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[_S367], sInClamped_0[_S368], sInClamped_0[_S369]), vec3<f32>(sInClamped_0[_S372], sInClamped_0[_S373], sInClamped_0[_S374]), vec3<f32>(sInClamped_0[_S378], sInClamped_0[_S379], sInClamped_0[_S380]));
                var bn_1 : Row3_0 = MakeRow_0(vec3<f32>(sBlur_0[_S367], sBlur_0[_S368], sBlur_0[_S369]), vec3<f32>(sBlur_0[_S372], sBlur_0[_S373], sBlur_0[_S374]), vec3<f32>(sBlur_0[_S378], sBlur_0[_S379], sBlur_0[_S380]));
                var _S381 : i32 = ((_S365 + i32(6)) * i32(28) + (_S366 + i32(6))) * i32(3);
                var _S382 : i32 = ((_S370 + i32(6)) * i32(28) + (_S371 + i32(6))) * i32(3);
                var _S383 : i32 = ((_S376 + i32(6)) * i32(28) + (_S377 + i32(6))) * i32(3);
                var _S384 : i32 = q_7.y;
                var _S385 : i32 = q_7.x;
                var _S386 : i32 = ((_S384 + i32(5)) * i32(26) + (_S385 + i32(5))) * i32(3);
                var fh_1 : vec3<f32> = vec3<f32>(sMid_0[_S386], sMid_0[_S386 + i32(1)], sMid_0[_S386 + i32(2)]);
                var _S387 : Row3_0 = ca_1;
                var _S388 : Row3_0 = ba_0;
                var inLo_1 : vec3<f32> = WindowMin_0(cb_1, ca_1, cn_1);
                var inHi_1 : vec3<f32> = WindowMax_0(cb_1, ca_1, cn_1);
                var boxLo_2 : vec3<f32> = WindowMin_0(bb_0, ra_1, bn_1);
                var boxHi_2 : vec3<f32> = WindowMax_0(bb_0, ra_1, bn_1);
                var sumIn_1 : vec3<f32> = WindowSum_0(cb_1, ca_1, cn_1);
                var sumDiff_1 : vec3<f32> = WindowDifference_0(rb_1, ba_0, MakeRow_0(vec3<f32>(sInput_0[_S381], sInput_0[_S381 + i32(1)], sInput_0[_S381 + i32(2)]), vec3<f32>(sInput_0[_S382], sInput_0[_S382 + i32(1)], sInput_0[_S382 + i32(2)]), vec3<f32>(sInput_0[_S383], sInput_0[_S383 + i32(1)], sInput_0[_S383 + i32(2)])), cb_1, ca_1, cn_1);
                if((p_0.control_0.w) > 0.0f)
                {
                    var _S389 : vec3<i32> = vec3<i32>(clamp(origin_0 + q_7, vec2<i32>(i32(0), i32(0)), _S15), i32(0));
                    var relax_1 : f32 = saturate((textureLoad((uThinGeometry_0), ((_S389)).xy, ((_S389)).z)).y * p_0.control_0.w);
                    if(relax_1 > 0.0078740157186985f)
                    {
                        var _S390 : vec2<i32> = q_7 + _S257;
                        var _S391 : i32 = ((_S390.y + i32(5)) * i32(26) + (_S390.x + i32(5))) * i32(3);
                        var b_14 : vec3<f32> = vec3<f32>(sMid_0[_S391], sMid_0[_S391 + i32(1)], sMid_0[_S391 + i32(2)]);
                        var _S392 : vec2<i32> = q_7 + _S262;
                        var _S393 : i32 = ((_S392.y + i32(5)) * i32(26) + (_S392.x + i32(5))) * i32(3);
                        var b_15 : vec3<f32> = vec3<f32>(sMid_0[_S393], sMid_0[_S393 + i32(1)], sMid_0[_S393 + i32(2)]);
                        var _S394 : vec2<i32> = q_7 + _S267;
                        var _S395 : i32 = ((_S394.y + i32(5)) * i32(26) + (_S394.x + i32(5))) * i32(3);
                        var b_16 : vec3<f32> = vec3<f32>(sMid_0[_S395], sMid_0[_S395 + i32(1)], sMid_0[_S395 + i32(2)]);
                        var _S396 : vec2<i32> = q_7 + _S272;
                        var _S397 : i32 = ((_S396.y + i32(5)) * i32(26) + (_S396.x + i32(5))) * i32(3);
                        var b_17 : vec3<f32> = vec3<f32>(sMid_0[_S397], sMid_0[_S397 + i32(1)], sMid_0[_S397 + i32(2)]);
                        var b_18 : vec3<f32> = vec3<f32>(sMid_0[_S386], sMid_0[_S386 + i32(1)], sMid_0[_S386 + i32(2)]);
                        var _S398 : vec2<i32> = q_7 + _S280;
                        var _S399 : i32 = ((_S398.y + i32(5)) * i32(26) + (_S398.x + i32(5))) * i32(3);
                        var b_19 : vec3<f32> = vec3<f32>(sMid_0[_S399], sMid_0[_S399 + i32(1)], sMid_0[_S399 + i32(2)]);
                        var _S400 : vec2<i32> = q_7 + _S285;
                        var _S401 : i32 = ((_S400.y + i32(5)) * i32(26) + (_S400.x + i32(5))) * i32(3);
                        var b_20 : vec3<f32> = vec3<f32>(sMid_0[_S401], sMid_0[_S401 + i32(1)], sMid_0[_S401 + i32(2)]);
                        var _S402 : vec2<i32> = q_7 + _S290;
                        var _S403 : i32 = ((_S402.y + i32(5)) * i32(26) + (_S402.x + i32(5))) * i32(3);
                        var b_21 : vec3<f32> = vec3<f32>(sMid_0[_S403], sMid_0[_S403 + i32(1)], sMid_0[_S403 + i32(2)]);
                        var _S404 : vec2<i32> = q_7 + _S295;
                        var _S405 : i32 = ((_S404.y + i32(5)) * i32(26) + (_S404.x + i32(5))) * i32(3);
                        var b_22 : vec3<f32> = vec3<f32>(sMid_0[_S405], sMid_0[_S405 + i32(1)], sMid_0[_S405 + i32(2)]);
                        var _S406 : vec3<f32> = vec3<f32>(relax_1);
                        var _S407 : vec3<f32> = mix(boxHi_2, max(boxHi_2, max(max(max(max(max(max(max(max(max(_S256, b_14), b_15), b_16), b_17), b_18), b_19), b_20), b_21), b_22)), _S406);
                        boxLo_0 = mix(boxLo_2, min(boxLo_2, min(min(min(min(min(min(min(min(min(_S255, b_14), b_15), b_16), b_17), b_18), b_19), b_20), b_21), b_22)), _S406);
                        boxHi_0 = _S407;
                    }
                    else
                    {
                        boxLo_0 = boxLo_2;
                        boxHi_0 = boxHi_2;
                    }
                }
                else
                {
                    boxLo_0 = boxLo_2;
                    boxHi_0 = boxHi_2;
                }
                var _S408 : vec3<f32> = vec3<f32>(9.0f);
                var _S409 : vec3<f32> = vec3<f32>(8.0f);
                var err_1 : vec3<f32> = max(max(_S13, min(abs((_S408 * abs(_S388.m_0 - _S387.m_0) - sumDiff_1) / _S409), abs((_S408 * _S387.m_0 - sumIn_1) / _S409))), (inHi_1 - inLo_1) / vec3<f32>(16.0f)) + vec3<f32>(0.00048828125f);
                var removed_1 : vec3<f32> = abs(clamp(fh_1, boxLo_0 - err_1, boxHi_0 + err_1) - fh_1);
                var at_26 : i32 = ((_S384 + i32(6)) * i32(28) + (_S385 + i32(6))) * i32(3);
                sHistory_0[at_26] = removed_1.x;
                sHistory_0[at_26 + i32(1)] = removed_1.y;
                sHistory_0[at_26 + i32(2)] = removed_1.z;
                _S9 = i32(2);
                break;
            }
            if(_S9 != i32(2))
            {
                break;
            }
            _S9 = i32(1);
            break;
        }
        if(_S9 != i32(1))
        {
            break;
        }
        break;
    }
    workgroupBarrier();
    i_1 = lid_1;
    for(;;)
    {
        if(i_1 < (RegionCount_0(i32(1))))
        {
        }
        else
        {
            break;
        }
        var q_8 : vec2<i32> = RegionCell_0(i_1, i32(1));
        var values_0 : array<vec3<f32>, i32(9)>;
        var _S410 : vec2<i32> = q_8 + _S257;
        var _S411 : i32 = ((_S410.y + i32(6)) * i32(28) + (_S410.x + i32(6))) * i32(3);
        values_0[i32(0)] = vec3<f32>(sHistory_0[_S411], sHistory_0[_S411 + i32(1)], sHistory_0[_S411 + i32(2)]);
        var _S412 : vec2<i32> = q_8 + _S262;
        var _S413 : i32 = ((_S412.y + i32(6)) * i32(28) + (_S412.x + i32(6))) * i32(3);
        values_0[i32(1)] = vec3<f32>(sHistory_0[_S413], sHistory_0[_S413 + i32(1)], sHistory_0[_S413 + i32(2)]);
        var _S414 : vec2<i32> = q_8 + _S267;
        var _S415 : i32 = ((_S414.y + i32(6)) * i32(28) + (_S414.x + i32(6))) * i32(3);
        values_0[i32(2)] = vec3<f32>(sHistory_0[_S415], sHistory_0[_S415 + i32(1)], sHistory_0[_S415 + i32(2)]);
        var _S416 : vec2<i32> = q_8 + _S272;
        var _S417 : i32 = ((_S416.y + i32(6)) * i32(28) + (_S416.x + i32(6))) * i32(3);
        values_0[i32(3)] = vec3<f32>(sHistory_0[_S417], sHistory_0[_S417 + i32(1)], sHistory_0[_S417 + i32(2)]);
        var _S418 : i32 = q_8.y;
        var _S419 : i32 = q_8.x;
        var _S420 : i32 = ((_S418 + i32(6)) * i32(28) + (_S419 + i32(6))) * i32(3);
        values_0[i32(4)] = vec3<f32>(sHistory_0[_S420], sHistory_0[_S420 + i32(1)], sHistory_0[_S420 + i32(2)]);
        var _S421 : vec2<i32> = q_8 + _S280;
        var _S422 : i32 = ((_S421.y + i32(6)) * i32(28) + (_S421.x + i32(6))) * i32(3);
        values_0[i32(5)] = vec3<f32>(sHistory_0[_S422], sHistory_0[_S422 + i32(1)], sHistory_0[_S422 + i32(2)]);
        var _S423 : vec2<i32> = q_8 + _S285;
        var _S424 : i32 = ((_S423.y + i32(6)) * i32(28) + (_S423.x + i32(6))) * i32(3);
        values_0[i32(6)] = vec3<f32>(sHistory_0[_S424], sHistory_0[_S424 + i32(1)], sHistory_0[_S424 + i32(2)]);
        var _S425 : vec2<i32> = q_8 + _S290;
        var _S426 : i32 = ((_S425.y + i32(6)) * i32(28) + (_S425.x + i32(6))) * i32(3);
        values_0[i32(7)] = vec3<f32>(sHistory_0[_S426], sHistory_0[_S426 + i32(1)], sHistory_0[_S426 + i32(2)]);
        var _S427 : vec2<i32> = q_8 + _S295;
        var _S428 : i32 = ((_S427.y + i32(6)) * i32(28) + (_S427.x + i32(6))) * i32(3);
        values_0[i32(8)] = vec3<f32>(sHistory_0[_S428], sHistory_0[_S428 + i32(1)], sHistory_0[_S428 + i32(2)]);
        var at_27 : i32 = ((_S418 + i32(4)) * i32(24) + (_S419 + i32(4))) * i32(3);
        var v_25 : vec3<f32> = Median9_0(values_0);
        sBlur_0[at_27] = v_25.x;
        sBlur_0[at_27 + i32(1)] = v_25.y;
        sBlur_0[at_27 + i32(2)] = v_25.z;
        i_1 = i_1 + u32(128);
    }
    workgroupBarrier();
    var _S429 : bool;
    if((px_0.x) >= (_S14.x))
    {
        _S429 = true;
    }
    else
    {
        _S429 = (px_0.y) >= (_S14.y);
    }
    if(_S429)
    {
        return;
    }
    var factor_0 : vec3<f32> = saturate(vec3<f32>(1.0f) - max(max(max(max(max(max(max(max(max(_S301, vec3<f32>(sBlur_0[_S259], sBlur_0[_S260], sBlur_0[_S261])), vec3<f32>(sBlur_0[_S264], sBlur_0[_S265], sBlur_0[_S266])), vec3<f32>(sBlur_0[_S269], sBlur_0[_S270], sBlur_0[_S271])), vec3<f32>(sBlur_0[_S274], sBlur_0[_S275], sBlur_0[_S276])), vec3<f32>(sBlur_0[_S277], sBlur_0[_S278], sBlur_0[_S279])), vec3<f32>(sBlur_0[_S282], sBlur_0[_S283], sBlur_0[_S284])), vec3<f32>(sBlur_0[_S287], sBlur_0[_S288], sBlur_0[_S289])), vec3<f32>(sBlur_0[_S292], sBlur_0[_S293], sBlur_0[_S294])), vec3<f32>(sBlur_0[_S297], sBlur_0[_S298], sBlur_0[_S299])) / max(disagreement_0, vec3<f32>(9.99999997475242708e-07f)));
    var _S430 : f32 = min(factor_0.x, min(factor_0.y, factor_0.z));
    var _S431 : vec2<u32> = vec2<u32>(px_0);
    textureStore((uRejection_0), (_S431), (vec4<f32>(_S430, 0.0f, 0.0f, 0.0f)));
    var parallax_0 : f32;
    if((p_0.control_0.z) > 0.5f)
    {
        parallax_0 = (textureSampleLevel((uParallaxRejection_0), (uParallaxRejectionSampler_0), ((vec2<f32>(px_0) + vec2<f32>(0.5f)) * p_0.size_0.zw), (0.0f))).x;
    }
    else
    {
        parallax_0 = 1.0f;
    }
    var total_0 : f32;
    if(parallax_0 < 0.5f)
    {
        total_0 = 1.0f;
    }
    else
    {
        total_0 = saturate(1.0f - 4.0f * _S430);
    }
    textureStore((uGuide_0), (_S431), (vec4<f32>(mix(historyPx_0, inputPx_0, vec3<f32>(max(p_0.control_0.y, max(1.0f - _S430, total_0)))), 1.0f)));
    return;
}

