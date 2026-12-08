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
    var _S1 : i32 = i32(8) + i32(2) * r_0;
    return u32(_S1 * _S1);
}

fn RegionCell_0( i_0 : u32,  r_1 : i32) -> vec2<i32>
{
    var extent_0 : i32 = i32(8) + i32(2) * r_1;
    var _S2 : i32 = i32(i_0);
    var _S3 : i32 = _S2 % extent_0;
    var _S4 : i32 = _S2 / extent_0;
    return vec2<i32>(_S3, _S4) - vec2<i32>(r_1);
}

var<workgroup> sInput_0 : array<f32, i32(1200)>;

var<workgroup> sHistory_0 : array<f32, i32(1200)>;

fn StripStart_0( lid_0 : u32,  r_2 : i32,  stripRows_0 : i32,  q_0 : ptr<function, vec2<i32>>) -> i32
{
    var columns_0 : i32 = i32(8) + i32(2) * r_2;
    var _S5 : i32 = i32(lid_0);
    var strip_0 : i32 = _S5 / columns_0;
    var _S6 : i32 = _S5 % columns_0;
    var _S7 : i32 = strip_0 * stripRows_0;
    (*q_0) = vec2<i32>(_S6, _S7) - vec2<i32>(r_2);
    return clamp(columns_0 - _S7, i32(0), stripRows_0);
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

var<workgroup> sMid_0 : array<f32, i32(972)>;

var<workgroup> sInClamped_0 : array<f32, i32(768)>;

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

var<workgroup> sBlur_0 : array<f32, i32(768)>;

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
@workgroup_size(8, 8, 1)
fn computeMain(@builtin(workgroup_id) groupId_0 : vec3<u32>, @builtin(local_invocation_id) localId_0 : vec3<u32>, @builtin(local_invocation_index) lid_1 : u32)
{
    var boxLo_0 : vec3<f32>;
    var boxHi_0 : vec3<f32>;
    var _S8 : i32;
    var _S9 : vec2<i32>;
    var _S10 : vec2<i32>;
    var _S11 : vec2<i32>;
    var _S12 : vec3<f32>;
    var _S13 : vec2<i32> = vec2<i32>(p_0.size_0.xy);
    var _S14 : vec2<i32> = _S13 - vec2<i32>(i32(1));
    var origin_0 : vec2<i32> = vec2<i32>(groupId_0.xy) * vec2<i32>(i32(8), i32(8));
    var _S15 : vec2<i32> = vec2<i32>(localId_0.xy);
    var px_0 : vec2<i32> = origin_0 + _S15;
    var _S16 : f32 = p_0.control_0.x;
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
        var t_0 : vec2<i32> = clamp(origin_0 + q_1, vec2<i32>(i32(0), i32(0)), _S14);
        var _S17 : vec3<i32> = vec3<i32>(t_0, i32(0));
        var _S18 : vec3<f32> = vec3<f32>(0.0f);
        var x_1 : vec3<f32> = max((textureLoad((uCurrent_0), ((_S17)).xy, ((_S17)).z)).xyz, _S18) * vec3<f32>(_S16);
        var inputValue_0 : vec3<f32> = x_1 / (x_1 + vec3<f32>(0.17000000178813934f));
        var historyValue_0 : vec3<f32> = max((textureSampleLevel((uPrevGuide_0), (uPrevGuideSampler_0), (clamp((vec2<f32>(t_0) + vec2<f32>(0.5f)) * p_0.size_0.zw - (textureLoad((uDilatedVelocity_0), ((_S17)).xy, ((_S17)).z)).xy, vec2<f32>(0.0f), vec2<f32>(1.0f))), (0.0f))).xyz, _S18);
        var at_0 : i32 = ((q_1.y + i32(6)) * i32(20) + (q_1.x + i32(6))) * i32(3);
        sInput_0[at_0] = inputValue_0.x;
        var _S19 : i32 = at_0 + i32(1);
        sInput_0[_S19] = inputValue_0.y;
        var _S20 : i32 = at_0 + i32(2);
        sInput_0[_S20] = inputValue_0.z;
        sHistory_0[at_0] = historyValue_0.x;
        sHistory_0[_S19] = historyValue_0.y;
        sHistory_0[_S20] = historyValue_0.z;
        i_1 = i_1 + u32(64);
    }
    workgroupBarrier();
    var _S21 : i32 = _S15.y;
    var _S22 : i32 = _S15.x;
    var _S23 : i32 = ((_S21 + i32(6)) * i32(20) + (_S22 + i32(6))) * i32(3);
    var _S24 : i32 = _S23 + i32(1);
    var _S25 : i32 = _S23 + i32(2);
    var inputPx_0 : vec3<f32> = vec3<f32>(sInput_0[_S23], sInput_0[_S24], sInput_0[_S25]);
    var historyPx_0 : vec3<f32> = vec3<f32>(sHistory_0[_S23], sHistory_0[_S24], sHistory_0[_S25]);
    var q_2 : vec2<i32>;
    var rows_0 : i32 = StripStart_0(lid_1, i32(5), i32(6), &(q_2));
    var cb_1 : Row3_0;
    var rb_1 : Row3_0;
    if(rows_0 > i32(0))
    {
        const _S26 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S27 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S28 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S29 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[(((q_2 + _S26 + _S27).y + i32(6)) * i32(20) + ((q_2 + _S26 + _S27).x + i32(6))) * i32(3)], sInput_0[(((q_2 + _S26 + _S27).y + i32(6)) * i32(20) + ((q_2 + _S26 + _S27).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q_2 + _S26 + _S27).y + i32(6)) * i32(20) + ((q_2 + _S26 + _S27).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q_2 + _S26).y + i32(6)) * i32(20) + ((q_2 + _S26).x + i32(6))) * i32(3)], sInput_0[(((q_2 + _S26).y + i32(6)) * i32(20) + ((q_2 + _S26).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q_2 + _S26).y + i32(6)) * i32(20) + ((q_2 + _S26).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q_2 + _S26 + _S28).y + i32(6)) * i32(20) + ((q_2 + _S26 + _S28).x + i32(6))) * i32(3)], sInput_0[(((q_2 + _S26 + _S28).y + i32(6)) * i32(20) + ((q_2 + _S26 + _S28).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q_2 + _S26 + _S28).y + i32(6)) * i32(20) + ((q_2 + _S26 + _S28).x + i32(6))) * i32(3) + i32(2)]));
        var _S30 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[(((q_2 + _S27).y + i32(6)) * i32(20) + ((q_2 + _S27).x + i32(6))) * i32(3)], sInput_0[(((q_2 + _S27).y + i32(6)) * i32(20) + ((q_2 + _S27).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q_2 + _S27).y + i32(6)) * i32(20) + ((q_2 + _S27).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[((q_2.y + i32(6)) * i32(20) + (q_2.x + i32(6))) * i32(3)], sInput_0[((q_2.y + i32(6)) * i32(20) + (q_2.x + i32(6))) * i32(3) + i32(1)], sInput_0[((q_2.y + i32(6)) * i32(20) + (q_2.x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q_2 + _S28).y + i32(6)) * i32(20) + ((q_2 + _S28).x + i32(6))) * i32(3)], sInput_0[(((q_2 + _S28).y + i32(6)) * i32(20) + ((q_2 + _S28).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q_2 + _S28).y + i32(6)) * i32(20) + ((q_2 + _S28).x + i32(6))) * i32(3) + i32(2)]));
        if(i32(0) < rows_0)
        {
            var _S31 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(1));
            var _S32 : vec2<i32> = _S31 + _S27;
            var _S33 : i32 = ((_S32.y + i32(6)) * i32(20) + (_S32.x + i32(6))) * i32(3);
            var _S34 : i32 = ((_S31.y + i32(6)) * i32(20) + (_S31.x + i32(6))) * i32(3);
            var _S35 : vec2<i32> = _S31 + _S28;
            var _S36 : i32 = ((_S35.y + i32(6)) * i32(20) + (_S35.x + i32(6))) * i32(3);
            var n_0 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S33], sInput_0[_S33 + i32(1)], sInput_0[_S33 + i32(2)]), vec3<f32>(sInput_0[_S34], sInput_0[_S34 + i32(1)], sInput_0[_S34 + i32(2)]), vec3<f32>(sInput_0[_S36], sInput_0[_S36 + i32(1)], sInput_0[_S36 + i32(2)]));
            var _S37 : i32 = q_2.y;
            var _S38 : i32 = q_2.x;
            var at_1 : i32 = ((_S37 + i32(5)) * i32(18) + (_S38 + i32(5))) * i32(3);
            var _S39 : i32 = ((_S37 + i32(6)) * i32(20) + (_S38 + i32(6))) * i32(3);
            var v_1 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S39], sHistory_0[_S39 + i32(1)], sHistory_0[_S39 + i32(2)]), WindowMin_0(_S29, _S30, n_0), WindowMax_0(_S29, _S30, n_0));
            sMid_0[at_1] = v_1.x;
            sMid_0[at_1 + i32(1)] = v_1.y;
            sMid_0[at_1 + i32(2)] = v_1.z;
            cb_1 = _S30;
            rb_1 = n_0;
        }
        else
        {
            cb_1 = _S29;
            rb_1 = _S30;
        }
        if(i32(1) < rows_0)
        {
            var c_4 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(1));
            var _S40 : vec2<i32> = c_4 + vec2<i32>(i32(0), i32(1));
            var _S41 : vec2<i32> = _S40 + _S27;
            var _S42 : i32 = ((_S41.y + i32(6)) * i32(20) + (_S41.x + i32(6))) * i32(3);
            var _S43 : i32 = ((_S40.y + i32(6)) * i32(20) + (_S40.x + i32(6))) * i32(3);
            var _S44 : vec2<i32> = _S40 + _S28;
            var _S45 : i32 = ((_S44.y + i32(6)) * i32(20) + (_S44.x + i32(6))) * i32(3);
            var n_1 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S42], sInput_0[_S42 + i32(1)], sInput_0[_S42 + i32(2)]), vec3<f32>(sInput_0[_S43], sInput_0[_S43 + i32(1)], sInput_0[_S43 + i32(2)]), vec3<f32>(sInput_0[_S45], sInput_0[_S45 + i32(1)], sInput_0[_S45 + i32(2)]));
            var _S46 : i32 = c_4.y;
            var _S47 : i32 = c_4.x;
            var at_2 : i32 = ((_S46 + i32(5)) * i32(18) + (_S47 + i32(5))) * i32(3);
            var _S48 : i32 = ((_S46 + i32(6)) * i32(20) + (_S47 + i32(6))) * i32(3);
            var v_2 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S48], sHistory_0[_S48 + i32(1)], sHistory_0[_S48 + i32(2)]), WindowMin_0(cb_1, rb_1, n_1), WindowMax_0(cb_1, rb_1, n_1));
            sMid_0[at_2] = v_2.x;
            sMid_0[at_2 + i32(1)] = v_2.y;
            sMid_0[at_2 + i32(2)] = v_2.z;
            cb_1 = rb_1;
            rb_1 = n_1;
        }
        if(i32(2) < rows_0)
        {
            var c_5 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(2));
            var _S49 : vec2<i32> = c_5 + vec2<i32>(i32(0), i32(1));
            var _S50 : vec2<i32> = _S49 + _S27;
            var _S51 : i32 = ((_S50.y + i32(6)) * i32(20) + (_S50.x + i32(6))) * i32(3);
            var _S52 : i32 = ((_S49.y + i32(6)) * i32(20) + (_S49.x + i32(6))) * i32(3);
            var _S53 : vec2<i32> = _S49 + _S28;
            var _S54 : i32 = ((_S53.y + i32(6)) * i32(20) + (_S53.x + i32(6))) * i32(3);
            var n_2 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S51], sInput_0[_S51 + i32(1)], sInput_0[_S51 + i32(2)]), vec3<f32>(sInput_0[_S52], sInput_0[_S52 + i32(1)], sInput_0[_S52 + i32(2)]), vec3<f32>(sInput_0[_S54], sInput_0[_S54 + i32(1)], sInput_0[_S54 + i32(2)]));
            var _S55 : i32 = c_5.y;
            var _S56 : i32 = c_5.x;
            var at_3 : i32 = ((_S55 + i32(5)) * i32(18) + (_S56 + i32(5))) * i32(3);
            var _S57 : i32 = ((_S55 + i32(6)) * i32(20) + (_S56 + i32(6))) * i32(3);
            var v_3 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S57], sHistory_0[_S57 + i32(1)], sHistory_0[_S57 + i32(2)]), WindowMin_0(cb_1, rb_1, n_2), WindowMax_0(cb_1, rb_1, n_2));
            sMid_0[at_3] = v_3.x;
            sMid_0[at_3 + i32(1)] = v_3.y;
            sMid_0[at_3 + i32(2)] = v_3.z;
            cb_1 = rb_1;
            rb_1 = n_2;
        }
        if(i32(3) < rows_0)
        {
            var c_6 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(3));
            var _S58 : vec2<i32> = c_6 + vec2<i32>(i32(0), i32(1));
            var _S59 : vec2<i32> = _S58 + _S27;
            var _S60 : i32 = ((_S59.y + i32(6)) * i32(20) + (_S59.x + i32(6))) * i32(3);
            var _S61 : i32 = ((_S58.y + i32(6)) * i32(20) + (_S58.x + i32(6))) * i32(3);
            var _S62 : vec2<i32> = _S58 + _S28;
            var _S63 : i32 = ((_S62.y + i32(6)) * i32(20) + (_S62.x + i32(6))) * i32(3);
            var n_3 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S60], sInput_0[_S60 + i32(1)], sInput_0[_S60 + i32(2)]), vec3<f32>(sInput_0[_S61], sInput_0[_S61 + i32(1)], sInput_0[_S61 + i32(2)]), vec3<f32>(sInput_0[_S63], sInput_0[_S63 + i32(1)], sInput_0[_S63 + i32(2)]));
            var _S64 : i32 = c_6.y;
            var _S65 : i32 = c_6.x;
            var at_4 : i32 = ((_S64 + i32(5)) * i32(18) + (_S65 + i32(5))) * i32(3);
            var _S66 : i32 = ((_S64 + i32(6)) * i32(20) + (_S65 + i32(6))) * i32(3);
            var v_4 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S66], sHistory_0[_S66 + i32(1)], sHistory_0[_S66 + i32(2)]), WindowMin_0(cb_1, rb_1, n_3), WindowMax_0(cb_1, rb_1, n_3));
            sMid_0[at_4] = v_4.x;
            sMid_0[at_4 + i32(1)] = v_4.y;
            sMid_0[at_4 + i32(2)] = v_4.z;
            cb_1 = rb_1;
            rb_1 = n_3;
        }
        if(i32(4) < rows_0)
        {
            var c_7 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(4));
            var _S67 : vec2<i32> = c_7 + vec2<i32>(i32(0), i32(1));
            var _S68 : vec2<i32> = _S67 + _S27;
            var _S69 : i32 = ((_S68.y + i32(6)) * i32(20) + (_S68.x + i32(6))) * i32(3);
            var _S70 : i32 = ((_S67.y + i32(6)) * i32(20) + (_S67.x + i32(6))) * i32(3);
            var _S71 : vec2<i32> = _S67 + _S28;
            var _S72 : i32 = ((_S71.y + i32(6)) * i32(20) + (_S71.x + i32(6))) * i32(3);
            var n_4 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S69], sInput_0[_S69 + i32(1)], sInput_0[_S69 + i32(2)]), vec3<f32>(sInput_0[_S70], sInput_0[_S70 + i32(1)], sInput_0[_S70 + i32(2)]), vec3<f32>(sInput_0[_S72], sInput_0[_S72 + i32(1)], sInput_0[_S72 + i32(2)]));
            var _S73 : i32 = c_7.y;
            var _S74 : i32 = c_7.x;
            var at_5 : i32 = ((_S73 + i32(5)) * i32(18) + (_S74 + i32(5))) * i32(3);
            var _S75 : i32 = ((_S73 + i32(6)) * i32(20) + (_S74 + i32(6))) * i32(3);
            var v_5 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S75], sHistory_0[_S75 + i32(1)], sHistory_0[_S75 + i32(2)]), WindowMin_0(cb_1, rb_1, n_4), WindowMax_0(cb_1, rb_1, n_4));
            sMid_0[at_5] = v_5.x;
            sMid_0[at_5 + i32(1)] = v_5.y;
            sMid_0[at_5 + i32(2)] = v_5.z;
            cb_1 = rb_1;
            rb_1 = n_4;
        }
        if(i32(5) < rows_0)
        {
            var c_8 : vec2<i32> = q_2 + vec2<i32>(i32(0), i32(5));
            var _S76 : vec2<i32> = c_8 + vec2<i32>(i32(0), i32(1));
            var _S77 : vec2<i32> = _S76 + _S27;
            var _S78 : i32 = ((_S77.y + i32(6)) * i32(20) + (_S77.x + i32(6))) * i32(3);
            var _S79 : i32 = ((_S76.y + i32(6)) * i32(20) + (_S76.x + i32(6))) * i32(3);
            var _S80 : vec2<i32> = _S76 + _S28;
            var _S81 : i32 = ((_S80.y + i32(6)) * i32(20) + (_S80.x + i32(6))) * i32(3);
            var n_5 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S78], sInput_0[_S78 + i32(1)], sInput_0[_S78 + i32(2)]), vec3<f32>(sInput_0[_S79], sInput_0[_S79 + i32(1)], sInput_0[_S79 + i32(2)]), vec3<f32>(sInput_0[_S81], sInput_0[_S81 + i32(1)], sInput_0[_S81 + i32(2)]));
            var _S82 : i32 = c_8.y;
            var _S83 : i32 = c_8.x;
            var at_6 : i32 = ((_S82 + i32(5)) * i32(18) + (_S83 + i32(5))) * i32(3);
            var _S84 : i32 = ((_S82 + i32(6)) * i32(20) + (_S83 + i32(6))) * i32(3);
            var v_6 : vec3<f32> = clamp(vec3<f32>(sHistory_0[_S84], sHistory_0[_S84 + i32(1)], sHistory_0[_S84 + i32(2)]), WindowMin_0(cb_1, rb_1, n_5), WindowMax_0(cb_1, rb_1, n_5));
            sMid_0[at_6] = v_6.x;
            sMid_0[at_6 + i32(1)] = v_6.y;
            sMid_0[at_6 + i32(2)] = v_6.z;
        }
    }
    workgroupBarrier();
    var q_3 : vec2<i32>;
    var rows_1 : i32 = StripStart_0(lid_1, i32(4), i32(4), &(q_3));
    if(rows_1 > i32(0))
    {
        const _S85 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S86 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S87 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S88 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[(((q_3 + _S85 + _S86).y + i32(5)) * i32(18) + ((q_3 + _S85 + _S86).x + i32(5))) * i32(3)], sMid_0[(((q_3 + _S85 + _S86).y + i32(5)) * i32(18) + ((q_3 + _S85 + _S86).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_3 + _S85 + _S86).y + i32(5)) * i32(18) + ((q_3 + _S85 + _S86).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_3 + _S85).y + i32(5)) * i32(18) + ((q_3 + _S85).x + i32(5))) * i32(3)], sMid_0[(((q_3 + _S85).y + i32(5)) * i32(18) + ((q_3 + _S85).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_3 + _S85).y + i32(5)) * i32(18) + ((q_3 + _S85).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_3 + _S85 + _S87).y + i32(5)) * i32(18) + ((q_3 + _S85 + _S87).x + i32(5))) * i32(3)], sMid_0[(((q_3 + _S85 + _S87).y + i32(5)) * i32(18) + ((q_3 + _S85 + _S87).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_3 + _S85 + _S87).y + i32(5)) * i32(18) + ((q_3 + _S85 + _S87).x + i32(5))) * i32(3) + i32(2)]));
        var _S89 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[(((q_3 + _S86).y + i32(5)) * i32(18) + ((q_3 + _S86).x + i32(5))) * i32(3)], sMid_0[(((q_3 + _S86).y + i32(5)) * i32(18) + ((q_3 + _S86).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_3 + _S86).y + i32(5)) * i32(18) + ((q_3 + _S86).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[((q_3.y + i32(5)) * i32(18) + (q_3.x + i32(5))) * i32(3)], sMid_0[((q_3.y + i32(5)) * i32(18) + (q_3.x + i32(5))) * i32(3) + i32(1)], sMid_0[((q_3.y + i32(5)) * i32(18) + (q_3.x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_3 + _S87).y + i32(5)) * i32(18) + ((q_3 + _S87).x + i32(5))) * i32(3)], sMid_0[(((q_3 + _S87).y + i32(5)) * i32(18) + ((q_3 + _S87).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_3 + _S87).y + i32(5)) * i32(18) + ((q_3 + _S87).x + i32(5))) * i32(3) + i32(2)]));
        if(i32(0) < rows_1)
        {
            var _S90 : vec2<i32> = q_3 + vec2<i32>(i32(0), i32(1));
            var _S91 : vec2<i32> = _S90 + _S86;
            var _S92 : i32 = ((_S91.y + i32(5)) * i32(18) + (_S91.x + i32(5))) * i32(3);
            var _S93 : i32 = ((_S90.y + i32(5)) * i32(18) + (_S90.x + i32(5))) * i32(3);
            var _S94 : vec2<i32> = _S90 + _S87;
            var _S95 : i32 = ((_S94.y + i32(5)) * i32(18) + (_S94.x + i32(5))) * i32(3);
            var n_6 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S92], sMid_0[_S92 + i32(1)], sMid_0[_S92 + i32(2)]), vec3<f32>(sMid_0[_S93], sMid_0[_S93 + i32(1)], sMid_0[_S93 + i32(2)]), vec3<f32>(sMid_0[_S95], sMid_0[_S95 + i32(1)], sMid_0[_S95 + i32(2)]));
            var _S96 : i32 = q_3.y;
            var _S97 : i32 = q_3.x;
            var at_7 : i32 = ((_S96 + i32(4)) * i32(16) + (_S97 + i32(4))) * i32(3);
            var _S98 : i32 = ((_S96 + i32(6)) * i32(20) + (_S97 + i32(6))) * i32(3);
            var v_7 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S98], sInput_0[_S98 + i32(1)], sInput_0[_S98 + i32(2)]), WindowMin_0(_S88, _S89, n_6), WindowMax_0(_S88, _S89, n_6));
            sInClamped_0[at_7] = v_7.x;
            sInClamped_0[at_7 + i32(1)] = v_7.y;
            sInClamped_0[at_7 + i32(2)] = v_7.z;
            cb_1 = _S89;
            rb_1 = n_6;
        }
        else
        {
            cb_1 = _S88;
            rb_1 = _S89;
        }
        if(i32(1) < rows_1)
        {
            var c_9 : vec2<i32> = q_3 + vec2<i32>(i32(0), i32(1));
            var _S99 : vec2<i32> = c_9 + vec2<i32>(i32(0), i32(1));
            var _S100 : vec2<i32> = _S99 + _S86;
            var _S101 : i32 = ((_S100.y + i32(5)) * i32(18) + (_S100.x + i32(5))) * i32(3);
            var _S102 : i32 = ((_S99.y + i32(5)) * i32(18) + (_S99.x + i32(5))) * i32(3);
            var _S103 : vec2<i32> = _S99 + _S87;
            var _S104 : i32 = ((_S103.y + i32(5)) * i32(18) + (_S103.x + i32(5))) * i32(3);
            var n_7 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S101], sMid_0[_S101 + i32(1)], sMid_0[_S101 + i32(2)]), vec3<f32>(sMid_0[_S102], sMid_0[_S102 + i32(1)], sMid_0[_S102 + i32(2)]), vec3<f32>(sMid_0[_S104], sMid_0[_S104 + i32(1)], sMid_0[_S104 + i32(2)]));
            var _S105 : i32 = c_9.y;
            var _S106 : i32 = c_9.x;
            var at_8 : i32 = ((_S105 + i32(4)) * i32(16) + (_S106 + i32(4))) * i32(3);
            var _S107 : i32 = ((_S105 + i32(6)) * i32(20) + (_S106 + i32(6))) * i32(3);
            var v_8 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S107], sInput_0[_S107 + i32(1)], sInput_0[_S107 + i32(2)]), WindowMin_0(cb_1, rb_1, n_7), WindowMax_0(cb_1, rb_1, n_7));
            sInClamped_0[at_8] = v_8.x;
            sInClamped_0[at_8 + i32(1)] = v_8.y;
            sInClamped_0[at_8 + i32(2)] = v_8.z;
            cb_1 = rb_1;
            rb_1 = n_7;
        }
        if(i32(2) < rows_1)
        {
            var c_10 : vec2<i32> = q_3 + vec2<i32>(i32(0), i32(2));
            var _S108 : vec2<i32> = c_10 + vec2<i32>(i32(0), i32(1));
            var _S109 : vec2<i32> = _S108 + _S86;
            var _S110 : i32 = ((_S109.y + i32(5)) * i32(18) + (_S109.x + i32(5))) * i32(3);
            var _S111 : i32 = ((_S108.y + i32(5)) * i32(18) + (_S108.x + i32(5))) * i32(3);
            var _S112 : vec2<i32> = _S108 + _S87;
            var _S113 : i32 = ((_S112.y + i32(5)) * i32(18) + (_S112.x + i32(5))) * i32(3);
            var n_8 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S110], sMid_0[_S110 + i32(1)], sMid_0[_S110 + i32(2)]), vec3<f32>(sMid_0[_S111], sMid_0[_S111 + i32(1)], sMid_0[_S111 + i32(2)]), vec3<f32>(sMid_0[_S113], sMid_0[_S113 + i32(1)], sMid_0[_S113 + i32(2)]));
            var _S114 : i32 = c_10.y;
            var _S115 : i32 = c_10.x;
            var at_9 : i32 = ((_S114 + i32(4)) * i32(16) + (_S115 + i32(4))) * i32(3);
            var _S116 : i32 = ((_S114 + i32(6)) * i32(20) + (_S115 + i32(6))) * i32(3);
            var v_9 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S116], sInput_0[_S116 + i32(1)], sInput_0[_S116 + i32(2)]), WindowMin_0(cb_1, rb_1, n_8), WindowMax_0(cb_1, rb_1, n_8));
            sInClamped_0[at_9] = v_9.x;
            sInClamped_0[at_9 + i32(1)] = v_9.y;
            sInClamped_0[at_9 + i32(2)] = v_9.z;
            cb_1 = rb_1;
            rb_1 = n_8;
        }
        if(i32(3) < rows_1)
        {
            var c_11 : vec2<i32> = q_3 + vec2<i32>(i32(0), i32(3));
            var _S117 : vec2<i32> = c_11 + vec2<i32>(i32(0), i32(1));
            var _S118 : vec2<i32> = _S117 + _S86;
            var _S119 : i32 = ((_S118.y + i32(5)) * i32(18) + (_S118.x + i32(5))) * i32(3);
            var _S120 : i32 = ((_S117.y + i32(5)) * i32(18) + (_S117.x + i32(5))) * i32(3);
            var _S121 : vec2<i32> = _S117 + _S87;
            var _S122 : i32 = ((_S121.y + i32(5)) * i32(18) + (_S121.x + i32(5))) * i32(3);
            var n_9 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S119], sMid_0[_S119 + i32(1)], sMid_0[_S119 + i32(2)]), vec3<f32>(sMid_0[_S120], sMid_0[_S120 + i32(1)], sMid_0[_S120 + i32(2)]), vec3<f32>(sMid_0[_S122], sMid_0[_S122 + i32(1)], sMid_0[_S122 + i32(2)]));
            var _S123 : i32 = c_11.y;
            var _S124 : i32 = c_11.x;
            var at_10 : i32 = ((_S123 + i32(4)) * i32(16) + (_S124 + i32(4))) * i32(3);
            var _S125 : i32 = ((_S123 + i32(6)) * i32(20) + (_S124 + i32(6))) * i32(3);
            var v_10 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S125], sInput_0[_S125 + i32(1)], sInput_0[_S125 + i32(2)]), WindowMin_0(cb_1, rb_1, n_9), WindowMax_0(cb_1, rb_1, n_9));
            sInClamped_0[at_10] = v_10.x;
            sInClamped_0[at_10 + i32(1)] = v_10.y;
            sInClamped_0[at_10 + i32(2)] = v_10.z;
        }
    }
    workgroupBarrier();
    var q_4 : vec2<i32>;
    var rows_2 : i32 = StripStart_0(lid_1, i32(5), i32(6), &(q_4));
    if(rows_2 > i32(0))
    {
        const _S126 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S127 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S128 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S129 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[(((q_4 + _S126 + _S127).y + i32(6)) * i32(20) + ((q_4 + _S126 + _S127).x + i32(6))) * i32(3)], sHistory_0[(((q_4 + _S126 + _S127).y + i32(6)) * i32(20) + ((q_4 + _S126 + _S127).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_4 + _S126 + _S127).y + i32(6)) * i32(20) + ((q_4 + _S126 + _S127).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_4 + _S126).y + i32(6)) * i32(20) + ((q_4 + _S126).x + i32(6))) * i32(3)], sHistory_0[(((q_4 + _S126).y + i32(6)) * i32(20) + ((q_4 + _S126).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_4 + _S126).y + i32(6)) * i32(20) + ((q_4 + _S126).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_4 + _S126 + _S128).y + i32(6)) * i32(20) + ((q_4 + _S126 + _S128).x + i32(6))) * i32(3)], sHistory_0[(((q_4 + _S126 + _S128).y + i32(6)) * i32(20) + ((q_4 + _S126 + _S128).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_4 + _S126 + _S128).y + i32(6)) * i32(20) + ((q_4 + _S126 + _S128).x + i32(6))) * i32(3) + i32(2)]));
        var _S130 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[(((q_4 + _S127).y + i32(6)) * i32(20) + ((q_4 + _S127).x + i32(6))) * i32(3)], sHistory_0[(((q_4 + _S127).y + i32(6)) * i32(20) + ((q_4 + _S127).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_4 + _S127).y + i32(6)) * i32(20) + ((q_4 + _S127).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[((q_4.y + i32(6)) * i32(20) + (q_4.x + i32(6))) * i32(3)], sHistory_0[((q_4.y + i32(6)) * i32(20) + (q_4.x + i32(6))) * i32(3) + i32(1)], sHistory_0[((q_4.y + i32(6)) * i32(20) + (q_4.x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_4 + _S128).y + i32(6)) * i32(20) + ((q_4 + _S128).x + i32(6))) * i32(3)], sHistory_0[(((q_4 + _S128).y + i32(6)) * i32(20) + ((q_4 + _S128).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_4 + _S128).y + i32(6)) * i32(20) + ((q_4 + _S128).x + i32(6))) * i32(3) + i32(2)]));
        if(i32(0) < rows_2)
        {
            var _S131 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(1));
            var _S132 : vec2<i32> = _S131 + _S127;
            var _S133 : i32 = ((_S132.y + i32(6)) * i32(20) + (_S132.x + i32(6))) * i32(3);
            var _S134 : i32 = ((_S131.y + i32(6)) * i32(20) + (_S131.x + i32(6))) * i32(3);
            var _S135 : vec2<i32> = _S131 + _S128;
            var _S136 : i32 = ((_S135.y + i32(6)) * i32(20) + (_S135.x + i32(6))) * i32(3);
            var n_10 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S133], sHistory_0[_S133 + i32(1)], sHistory_0[_S133 + i32(2)]), vec3<f32>(sHistory_0[_S134], sHistory_0[_S134 + i32(1)], sHistory_0[_S134 + i32(2)]), vec3<f32>(sHistory_0[_S136], sHistory_0[_S136 + i32(1)], sHistory_0[_S136 + i32(2)]));
            var _S137 : i32 = q_4.y;
            var _S138 : i32 = q_4.x;
            var at_11 : i32 = ((_S137 + i32(5)) * i32(18) + (_S138 + i32(5))) * i32(3);
            var _S139 : i32 = ((_S137 + i32(6)) * i32(20) + (_S138 + i32(6))) * i32(3);
            var v_11 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S139], sInput_0[_S139 + i32(1)], sInput_0[_S139 + i32(2)]), WindowMin_0(_S129, _S130, n_10), WindowMax_0(_S129, _S130, n_10));
            sMid_0[at_11] = v_11.x;
            sMid_0[at_11 + i32(1)] = v_11.y;
            sMid_0[at_11 + i32(2)] = v_11.z;
            cb_1 = _S130;
            rb_1 = n_10;
        }
        else
        {
            cb_1 = _S129;
            rb_1 = _S130;
        }
        if(i32(1) < rows_2)
        {
            var c_12 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(1));
            var _S140 : vec2<i32> = c_12 + vec2<i32>(i32(0), i32(1));
            var _S141 : vec2<i32> = _S140 + _S127;
            var _S142 : i32 = ((_S141.y + i32(6)) * i32(20) + (_S141.x + i32(6))) * i32(3);
            var _S143 : i32 = ((_S140.y + i32(6)) * i32(20) + (_S140.x + i32(6))) * i32(3);
            var _S144 : vec2<i32> = _S140 + _S128;
            var _S145 : i32 = ((_S144.y + i32(6)) * i32(20) + (_S144.x + i32(6))) * i32(3);
            var n_11 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S142], sHistory_0[_S142 + i32(1)], sHistory_0[_S142 + i32(2)]), vec3<f32>(sHistory_0[_S143], sHistory_0[_S143 + i32(1)], sHistory_0[_S143 + i32(2)]), vec3<f32>(sHistory_0[_S145], sHistory_0[_S145 + i32(1)], sHistory_0[_S145 + i32(2)]));
            var _S146 : i32 = c_12.y;
            var _S147 : i32 = c_12.x;
            var at_12 : i32 = ((_S146 + i32(5)) * i32(18) + (_S147 + i32(5))) * i32(3);
            var _S148 : i32 = ((_S146 + i32(6)) * i32(20) + (_S147 + i32(6))) * i32(3);
            var v_12 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S148], sInput_0[_S148 + i32(1)], sInput_0[_S148 + i32(2)]), WindowMin_0(cb_1, rb_1, n_11), WindowMax_0(cb_1, rb_1, n_11));
            sMid_0[at_12] = v_12.x;
            sMid_0[at_12 + i32(1)] = v_12.y;
            sMid_0[at_12 + i32(2)] = v_12.z;
            cb_1 = rb_1;
            rb_1 = n_11;
        }
        if(i32(2) < rows_2)
        {
            var c_13 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(2));
            var _S149 : vec2<i32> = c_13 + vec2<i32>(i32(0), i32(1));
            var _S150 : vec2<i32> = _S149 + _S127;
            var _S151 : i32 = ((_S150.y + i32(6)) * i32(20) + (_S150.x + i32(6))) * i32(3);
            var _S152 : i32 = ((_S149.y + i32(6)) * i32(20) + (_S149.x + i32(6))) * i32(3);
            var _S153 : vec2<i32> = _S149 + _S128;
            var _S154 : i32 = ((_S153.y + i32(6)) * i32(20) + (_S153.x + i32(6))) * i32(3);
            var n_12 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S151], sHistory_0[_S151 + i32(1)], sHistory_0[_S151 + i32(2)]), vec3<f32>(sHistory_0[_S152], sHistory_0[_S152 + i32(1)], sHistory_0[_S152 + i32(2)]), vec3<f32>(sHistory_0[_S154], sHistory_0[_S154 + i32(1)], sHistory_0[_S154 + i32(2)]));
            var _S155 : i32 = c_13.y;
            var _S156 : i32 = c_13.x;
            var at_13 : i32 = ((_S155 + i32(5)) * i32(18) + (_S156 + i32(5))) * i32(3);
            var _S157 : i32 = ((_S155 + i32(6)) * i32(20) + (_S156 + i32(6))) * i32(3);
            var v_13 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S157], sInput_0[_S157 + i32(1)], sInput_0[_S157 + i32(2)]), WindowMin_0(cb_1, rb_1, n_12), WindowMax_0(cb_1, rb_1, n_12));
            sMid_0[at_13] = v_13.x;
            sMid_0[at_13 + i32(1)] = v_13.y;
            sMid_0[at_13 + i32(2)] = v_13.z;
            cb_1 = rb_1;
            rb_1 = n_12;
        }
        if(i32(3) < rows_2)
        {
            var c_14 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(3));
            var _S158 : vec2<i32> = c_14 + vec2<i32>(i32(0), i32(1));
            var _S159 : vec2<i32> = _S158 + _S127;
            var _S160 : i32 = ((_S159.y + i32(6)) * i32(20) + (_S159.x + i32(6))) * i32(3);
            var _S161 : i32 = ((_S158.y + i32(6)) * i32(20) + (_S158.x + i32(6))) * i32(3);
            var _S162 : vec2<i32> = _S158 + _S128;
            var _S163 : i32 = ((_S162.y + i32(6)) * i32(20) + (_S162.x + i32(6))) * i32(3);
            var n_13 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S160], sHistory_0[_S160 + i32(1)], sHistory_0[_S160 + i32(2)]), vec3<f32>(sHistory_0[_S161], sHistory_0[_S161 + i32(1)], sHistory_0[_S161 + i32(2)]), vec3<f32>(sHistory_0[_S163], sHistory_0[_S163 + i32(1)], sHistory_0[_S163 + i32(2)]));
            var _S164 : i32 = c_14.y;
            var _S165 : i32 = c_14.x;
            var at_14 : i32 = ((_S164 + i32(5)) * i32(18) + (_S165 + i32(5))) * i32(3);
            var _S166 : i32 = ((_S164 + i32(6)) * i32(20) + (_S165 + i32(6))) * i32(3);
            var v_14 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S166], sInput_0[_S166 + i32(1)], sInput_0[_S166 + i32(2)]), WindowMin_0(cb_1, rb_1, n_13), WindowMax_0(cb_1, rb_1, n_13));
            sMid_0[at_14] = v_14.x;
            sMid_0[at_14 + i32(1)] = v_14.y;
            sMid_0[at_14 + i32(2)] = v_14.z;
            cb_1 = rb_1;
            rb_1 = n_13;
        }
        if(i32(4) < rows_2)
        {
            var c_15 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(4));
            var _S167 : vec2<i32> = c_15 + vec2<i32>(i32(0), i32(1));
            var _S168 : vec2<i32> = _S167 + _S127;
            var _S169 : i32 = ((_S168.y + i32(6)) * i32(20) + (_S168.x + i32(6))) * i32(3);
            var _S170 : i32 = ((_S167.y + i32(6)) * i32(20) + (_S167.x + i32(6))) * i32(3);
            var _S171 : vec2<i32> = _S167 + _S128;
            var _S172 : i32 = ((_S171.y + i32(6)) * i32(20) + (_S171.x + i32(6))) * i32(3);
            var n_14 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S169], sHistory_0[_S169 + i32(1)], sHistory_0[_S169 + i32(2)]), vec3<f32>(sHistory_0[_S170], sHistory_0[_S170 + i32(1)], sHistory_0[_S170 + i32(2)]), vec3<f32>(sHistory_0[_S172], sHistory_0[_S172 + i32(1)], sHistory_0[_S172 + i32(2)]));
            var _S173 : i32 = c_15.y;
            var _S174 : i32 = c_15.x;
            var at_15 : i32 = ((_S173 + i32(5)) * i32(18) + (_S174 + i32(5))) * i32(3);
            var _S175 : i32 = ((_S173 + i32(6)) * i32(20) + (_S174 + i32(6))) * i32(3);
            var v_15 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S175], sInput_0[_S175 + i32(1)], sInput_0[_S175 + i32(2)]), WindowMin_0(cb_1, rb_1, n_14), WindowMax_0(cb_1, rb_1, n_14));
            sMid_0[at_15] = v_15.x;
            sMid_0[at_15 + i32(1)] = v_15.y;
            sMid_0[at_15 + i32(2)] = v_15.z;
            cb_1 = rb_1;
            rb_1 = n_14;
        }
        if(i32(5) < rows_2)
        {
            var c_16 : vec2<i32> = q_4 + vec2<i32>(i32(0), i32(5));
            var _S176 : vec2<i32> = c_16 + vec2<i32>(i32(0), i32(1));
            var _S177 : vec2<i32> = _S176 + _S127;
            var _S178 : i32 = ((_S177.y + i32(6)) * i32(20) + (_S177.x + i32(6))) * i32(3);
            var _S179 : i32 = ((_S176.y + i32(6)) * i32(20) + (_S176.x + i32(6))) * i32(3);
            var _S180 : vec2<i32> = _S176 + _S128;
            var _S181 : i32 = ((_S180.y + i32(6)) * i32(20) + (_S180.x + i32(6))) * i32(3);
            var n_15 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S178], sHistory_0[_S178 + i32(1)], sHistory_0[_S178 + i32(2)]), vec3<f32>(sHistory_0[_S179], sHistory_0[_S179 + i32(1)], sHistory_0[_S179 + i32(2)]), vec3<f32>(sHistory_0[_S181], sHistory_0[_S181 + i32(1)], sHistory_0[_S181 + i32(2)]));
            var _S182 : i32 = c_16.y;
            var _S183 : i32 = c_16.x;
            var at_16 : i32 = ((_S182 + i32(5)) * i32(18) + (_S183 + i32(5))) * i32(3);
            var _S184 : i32 = ((_S182 + i32(6)) * i32(20) + (_S183 + i32(6))) * i32(3);
            var v_16 : vec3<f32> = clamp(vec3<f32>(sInput_0[_S184], sInput_0[_S184 + i32(1)], sInput_0[_S184 + i32(2)]), WindowMin_0(cb_1, rb_1, n_15), WindowMax_0(cb_1, rb_1, n_15));
            sMid_0[at_16] = v_16.x;
            sMid_0[at_16 + i32(1)] = v_16.y;
            sMid_0[at_16 + i32(2)] = v_16.z;
        }
    }
    workgroupBarrier();
    var q_5 : vec2<i32>;
    var rows_3 : i32 = StripStart_0(lid_1, i32(4), i32(4), &(q_5));
    if(rows_3 > i32(0))
    {
        const _S185 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S186 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S187 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S188 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[(((q_5 + _S185 + _S186).y + i32(5)) * i32(18) + ((q_5 + _S185 + _S186).x + i32(5))) * i32(3)], sMid_0[(((q_5 + _S185 + _S186).y + i32(5)) * i32(18) + ((q_5 + _S185 + _S186).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_5 + _S185 + _S186).y + i32(5)) * i32(18) + ((q_5 + _S185 + _S186).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_5 + _S185).y + i32(5)) * i32(18) + ((q_5 + _S185).x + i32(5))) * i32(3)], sMid_0[(((q_5 + _S185).y + i32(5)) * i32(18) + ((q_5 + _S185).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_5 + _S185).y + i32(5)) * i32(18) + ((q_5 + _S185).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_5 + _S185 + _S187).y + i32(5)) * i32(18) + ((q_5 + _S185 + _S187).x + i32(5))) * i32(3)], sMid_0[(((q_5 + _S185 + _S187).y + i32(5)) * i32(18) + ((q_5 + _S185 + _S187).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_5 + _S185 + _S187).y + i32(5)) * i32(18) + ((q_5 + _S185 + _S187).x + i32(5))) * i32(3) + i32(2)]));
        var _S189 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[(((q_5 + _S186).y + i32(5)) * i32(18) + ((q_5 + _S186).x + i32(5))) * i32(3)], sMid_0[(((q_5 + _S186).y + i32(5)) * i32(18) + ((q_5 + _S186).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_5 + _S186).y + i32(5)) * i32(18) + ((q_5 + _S186).x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[((q_5.y + i32(5)) * i32(18) + (q_5.x + i32(5))) * i32(3)], sMid_0[((q_5.y + i32(5)) * i32(18) + (q_5.x + i32(5))) * i32(3) + i32(1)], sMid_0[((q_5.y + i32(5)) * i32(18) + (q_5.x + i32(5))) * i32(3) + i32(2)]), vec3<f32>(sMid_0[(((q_5 + _S187).y + i32(5)) * i32(18) + ((q_5 + _S187).x + i32(5))) * i32(3)], sMid_0[(((q_5 + _S187).y + i32(5)) * i32(18) + ((q_5 + _S187).x + i32(5))) * i32(3) + i32(1)], sMid_0[(((q_5 + _S187).y + i32(5)) * i32(18) + ((q_5 + _S187).x + i32(5))) * i32(3) + i32(2)]));
        if(i32(0) < rows_3)
        {
            var _S190 : vec2<i32> = q_5 + vec2<i32>(i32(0), i32(1));
            var _S191 : vec2<i32> = _S190 + _S186;
            var _S192 : i32 = ((_S191.y + i32(5)) * i32(18) + (_S191.x + i32(5))) * i32(3);
            var _S193 : i32 = ((_S190.y + i32(5)) * i32(18) + (_S190.x + i32(5))) * i32(3);
            var _S194 : vec2<i32> = _S190 + _S187;
            var _S195 : i32 = ((_S194.y + i32(5)) * i32(18) + (_S194.x + i32(5))) * i32(3);
            var n_16 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S192], sMid_0[_S192 + i32(1)], sMid_0[_S192 + i32(2)]), vec3<f32>(sMid_0[_S193], sMid_0[_S193 + i32(1)], sMid_0[_S193 + i32(2)]), vec3<f32>(sMid_0[_S195], sMid_0[_S195 + i32(1)], sMid_0[_S195 + i32(2)]));
            var at_17 : i32 = ((q_5.y + i32(6)) * i32(20) + (q_5.x + i32(6))) * i32(3);
            var v_17 : vec3<f32> = clamp(vec3<f32>(sHistory_0[at_17], sHistory_0[at_17 + i32(1)], sHistory_0[at_17 + i32(2)]), WindowMin_0(_S188, _S189, n_16), WindowMax_0(_S188, _S189, n_16));
            sHistory_0[at_17] = v_17.x;
            sHistory_0[at_17 + i32(1)] = v_17.y;
            sHistory_0[at_17 + i32(2)] = v_17.z;
            cb_1 = _S189;
            rb_1 = n_16;
        }
        else
        {
            cb_1 = _S188;
            rb_1 = _S189;
        }
        if(i32(1) < rows_3)
        {
            var c_17 : vec2<i32> = q_5 + vec2<i32>(i32(0), i32(1));
            var _S196 : vec2<i32> = c_17 + vec2<i32>(i32(0), i32(1));
            var _S197 : vec2<i32> = _S196 + _S186;
            var _S198 : i32 = ((_S197.y + i32(5)) * i32(18) + (_S197.x + i32(5))) * i32(3);
            var _S199 : i32 = ((_S196.y + i32(5)) * i32(18) + (_S196.x + i32(5))) * i32(3);
            var _S200 : vec2<i32> = _S196 + _S187;
            var _S201 : i32 = ((_S200.y + i32(5)) * i32(18) + (_S200.x + i32(5))) * i32(3);
            var n_17 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S198], sMid_0[_S198 + i32(1)], sMid_0[_S198 + i32(2)]), vec3<f32>(sMid_0[_S199], sMid_0[_S199 + i32(1)], sMid_0[_S199 + i32(2)]), vec3<f32>(sMid_0[_S201], sMid_0[_S201 + i32(1)], sMid_0[_S201 + i32(2)]));
            var at_18 : i32 = ((c_17.y + i32(6)) * i32(20) + (c_17.x + i32(6))) * i32(3);
            var v_18 : vec3<f32> = clamp(vec3<f32>(sHistory_0[at_18], sHistory_0[at_18 + i32(1)], sHistory_0[at_18 + i32(2)]), WindowMin_0(cb_1, rb_1, n_17), WindowMax_0(cb_1, rb_1, n_17));
            sHistory_0[at_18] = v_18.x;
            sHistory_0[at_18 + i32(1)] = v_18.y;
            sHistory_0[at_18 + i32(2)] = v_18.z;
            cb_1 = rb_1;
            rb_1 = n_17;
        }
        if(i32(2) < rows_3)
        {
            var c_18 : vec2<i32> = q_5 + vec2<i32>(i32(0), i32(2));
            var _S202 : vec2<i32> = c_18 + vec2<i32>(i32(0), i32(1));
            var _S203 : vec2<i32> = _S202 + _S186;
            var _S204 : i32 = ((_S203.y + i32(5)) * i32(18) + (_S203.x + i32(5))) * i32(3);
            var _S205 : i32 = ((_S202.y + i32(5)) * i32(18) + (_S202.x + i32(5))) * i32(3);
            var _S206 : vec2<i32> = _S202 + _S187;
            var _S207 : i32 = ((_S206.y + i32(5)) * i32(18) + (_S206.x + i32(5))) * i32(3);
            var n_18 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S204], sMid_0[_S204 + i32(1)], sMid_0[_S204 + i32(2)]), vec3<f32>(sMid_0[_S205], sMid_0[_S205 + i32(1)], sMid_0[_S205 + i32(2)]), vec3<f32>(sMid_0[_S207], sMid_0[_S207 + i32(1)], sMid_0[_S207 + i32(2)]));
            var at_19 : i32 = ((c_18.y + i32(6)) * i32(20) + (c_18.x + i32(6))) * i32(3);
            var v_19 : vec3<f32> = clamp(vec3<f32>(sHistory_0[at_19], sHistory_0[at_19 + i32(1)], sHistory_0[at_19 + i32(2)]), WindowMin_0(cb_1, rb_1, n_18), WindowMax_0(cb_1, rb_1, n_18));
            sHistory_0[at_19] = v_19.x;
            sHistory_0[at_19 + i32(1)] = v_19.y;
            sHistory_0[at_19 + i32(2)] = v_19.z;
            cb_1 = rb_1;
            rb_1 = n_18;
        }
        if(i32(3) < rows_3)
        {
            var c_19 : vec2<i32> = q_5 + vec2<i32>(i32(0), i32(3));
            var _S208 : vec2<i32> = c_19 + vec2<i32>(i32(0), i32(1));
            var _S209 : vec2<i32> = _S208 + _S186;
            var _S210 : i32 = ((_S209.y + i32(5)) * i32(18) + (_S209.x + i32(5))) * i32(3);
            var _S211 : i32 = ((_S208.y + i32(5)) * i32(18) + (_S208.x + i32(5))) * i32(3);
            var _S212 : vec2<i32> = _S208 + _S187;
            var _S213 : i32 = ((_S212.y + i32(5)) * i32(18) + (_S212.x + i32(5))) * i32(3);
            var n_19 : Row3_0 = MakeRow_0(vec3<f32>(sMid_0[_S210], sMid_0[_S210 + i32(1)], sMid_0[_S210 + i32(2)]), vec3<f32>(sMid_0[_S211], sMid_0[_S211 + i32(1)], sMid_0[_S211 + i32(2)]), vec3<f32>(sMid_0[_S213], sMid_0[_S213 + i32(1)], sMid_0[_S213 + i32(2)]));
            var at_20 : i32 = ((c_19.y + i32(6)) * i32(20) + (c_19.x + i32(6))) * i32(3);
            var v_20 : vec3<f32> = clamp(vec3<f32>(sHistory_0[at_20], sHistory_0[at_20 + i32(1)], sHistory_0[at_20 + i32(2)]), WindowMin_0(cb_1, rb_1, n_19), WindowMax_0(cb_1, rb_1, n_19));
            sHistory_0[at_20] = v_20.x;
            sHistory_0[at_20 + i32(1)] = v_20.y;
            sHistory_0[at_20 + i32(2)] = v_20.z;
        }
    }
    workgroupBarrier();
    var q_6 : vec2<i32>;
    var rows_4 : i32 = StripStart_0(lid_1, i32(3), i32(4), &(q_6));
    var ca_1 : Row3_0;
    var ba_0 : Row3_0;
    if(rows_4 > i32(0))
    {
        const _S214 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S215 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S216 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S217 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[(((q_6 + _S214 + _S215).y + i32(4)) * i32(16) + ((q_6 + _S214 + _S215).x + i32(4))) * i32(3)], sInClamped_0[(((q_6 + _S214 + _S215).y + i32(4)) * i32(16) + ((q_6 + _S214 + _S215).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q_6 + _S214 + _S215).y + i32(4)) * i32(16) + ((q_6 + _S214 + _S215).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q_6 + _S214).y + i32(4)) * i32(16) + ((q_6 + _S214).x + i32(4))) * i32(3)], sInClamped_0[(((q_6 + _S214).y + i32(4)) * i32(16) + ((q_6 + _S214).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q_6 + _S214).y + i32(4)) * i32(16) + ((q_6 + _S214).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q_6 + _S214 + _S216).y + i32(4)) * i32(16) + ((q_6 + _S214 + _S216).x + i32(4))) * i32(3)], sInClamped_0[(((q_6 + _S214 + _S216).y + i32(4)) * i32(16) + ((q_6 + _S214 + _S216).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q_6 + _S214 + _S216).y + i32(4)) * i32(16) + ((q_6 + _S214 + _S216).x + i32(4))) * i32(3) + i32(2)]));
        var _S218 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[(((q_6 + _S215).y + i32(4)) * i32(16) + ((q_6 + _S215).x + i32(4))) * i32(3)], sInClamped_0[(((q_6 + _S215).y + i32(4)) * i32(16) + ((q_6 + _S215).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q_6 + _S215).y + i32(4)) * i32(16) + ((q_6 + _S215).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[((q_6.y + i32(4)) * i32(16) + (q_6.x + i32(4))) * i32(3)], sInClamped_0[((q_6.y + i32(4)) * i32(16) + (q_6.x + i32(4))) * i32(3) + i32(1)], sInClamped_0[((q_6.y + i32(4)) * i32(16) + (q_6.x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q_6 + _S216).y + i32(4)) * i32(16) + ((q_6 + _S216).x + i32(4))) * i32(3)], sInClamped_0[(((q_6 + _S216).y + i32(4)) * i32(16) + ((q_6 + _S216).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q_6 + _S216).y + i32(4)) * i32(16) + ((q_6 + _S216).x + i32(4))) * i32(3) + i32(2)]));
        var _S219 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[(((q_6 + _S214 + _S215).y + i32(6)) * i32(20) + ((q_6 + _S214 + _S215).x + i32(6))) * i32(3)], sHistory_0[(((q_6 + _S214 + _S215).y + i32(6)) * i32(20) + ((q_6 + _S214 + _S215).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_6 + _S214 + _S215).y + i32(6)) * i32(20) + ((q_6 + _S214 + _S215).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_6 + _S214).y + i32(6)) * i32(20) + ((q_6 + _S214).x + i32(6))) * i32(3)], sHistory_0[(((q_6 + _S214).y + i32(6)) * i32(20) + ((q_6 + _S214).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_6 + _S214).y + i32(6)) * i32(20) + ((q_6 + _S214).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_6 + _S214 + _S216).y + i32(6)) * i32(20) + ((q_6 + _S214 + _S216).x + i32(6))) * i32(3)], sHistory_0[(((q_6 + _S214 + _S216).y + i32(6)) * i32(20) + ((q_6 + _S214 + _S216).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_6 + _S214 + _S216).y + i32(6)) * i32(20) + ((q_6 + _S214 + _S216).x + i32(6))) * i32(3) + i32(2)]));
        var _S220 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[(((q_6 + _S215).y + i32(6)) * i32(20) + ((q_6 + _S215).x + i32(6))) * i32(3)], sHistory_0[(((q_6 + _S215).y + i32(6)) * i32(20) + ((q_6 + _S215).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_6 + _S215).y + i32(6)) * i32(20) + ((q_6 + _S215).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[((q_6.y + i32(6)) * i32(20) + (q_6.x + i32(6))) * i32(3)], sHistory_0[((q_6.y + i32(6)) * i32(20) + (q_6.x + i32(6))) * i32(3) + i32(1)], sHistory_0[((q_6.y + i32(6)) * i32(20) + (q_6.x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sHistory_0[(((q_6 + _S216).y + i32(6)) * i32(20) + ((q_6 + _S216).x + i32(6))) * i32(3)], sHistory_0[(((q_6 + _S216).y + i32(6)) * i32(20) + ((q_6 + _S216).x + i32(6))) * i32(3) + i32(1)], sHistory_0[(((q_6 + _S216).y + i32(6)) * i32(20) + ((q_6 + _S216).x + i32(6))) * i32(3) + i32(2)]));
        if(i32(0) < rows_4)
        {
            var _S221 : vec2<i32> = q_6 + vec2<i32>(i32(0), i32(1));
            var _S222 : vec2<i32> = _S221 + _S215;
            var _S223 : i32 = _S222.y;
            var _S224 : i32 = _S222.x;
            var _S225 : i32 = ((_S223 + i32(4)) * i32(16) + (_S224 + i32(4))) * i32(3);
            var _S226 : i32 = _S221.y;
            var _S227 : i32 = _S221.x;
            var _S228 : i32 = ((_S226 + i32(4)) * i32(16) + (_S227 + i32(4))) * i32(3);
            var _S229 : vec2<i32> = _S221 + _S216;
            var _S230 : i32 = _S229.y;
            var _S231 : i32 = _S229.x;
            var _S232 : i32 = ((_S230 + i32(4)) * i32(16) + (_S231 + i32(4))) * i32(3);
            var inext_0 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[_S225], sInClamped_0[_S225 + i32(1)], sInClamped_0[_S225 + i32(2)]), vec3<f32>(sInClamped_0[_S228], sInClamped_0[_S228 + i32(1)], sInClamped_0[_S228 + i32(2)]), vec3<f32>(sInClamped_0[_S232], sInClamped_0[_S232 + i32(1)], sInClamped_0[_S232 + i32(2)]));
            var _S233 : i32 = ((_S223 + i32(6)) * i32(20) + (_S224 + i32(6))) * i32(3);
            var _S234 : i32 = ((_S226 + i32(6)) * i32(20) + (_S227 + i32(6))) * i32(3);
            var _S235 : i32 = ((_S230 + i32(6)) * i32(20) + (_S231 + i32(6))) * i32(3);
            var hnext_0 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S233], sHistory_0[_S233 + i32(1)], sHistory_0[_S233 + i32(2)]), vec3<f32>(sHistory_0[_S234], sHistory_0[_S234 + i32(1)], sHistory_0[_S234 + i32(2)]), vec3<f32>(sHistory_0[_S235], sHistory_0[_S235 + i32(1)], sHistory_0[_S235 + i32(2)]));
            var _S236 : i32 = q_6.y;
            var _S237 : i32 = q_6.x;
            var at_21 : i32 = ((_S236 + i32(4)) * i32(16) + (_S237 + i32(4))) * i32(3);
            var v_21 : vec3<f32> = WindowBlur_0(_S217, _S218, inext_0);
            sBlur_0[at_21] = v_21.x;
            sBlur_0[at_21 + i32(1)] = v_21.y;
            sBlur_0[at_21 + i32(2)] = v_21.z;
            var at_22 : i32 = ((_S236 + i32(5)) * i32(18) + (_S237 + i32(5))) * i32(3);
            var v_22 : vec3<f32> = WindowBlur_0(_S219, _S220, hnext_0);
            sMid_0[at_22] = v_22.x;
            sMid_0[at_22 + i32(1)] = v_22.y;
            sMid_0[at_22 + i32(2)] = v_22.z;
            cb_1 = _S218;
            rb_1 = inext_0;
            ca_1 = _S220;
            ba_0 = hnext_0;
        }
        else
        {
            cb_1 = _S217;
            rb_1 = _S218;
            ca_1 = _S219;
            ba_0 = _S220;
        }
        if(i32(1) < rows_4)
        {
            var c_20 : vec2<i32> = q_6 + vec2<i32>(i32(0), i32(1));
            var _S238 : vec2<i32> = c_20 + vec2<i32>(i32(0), i32(1));
            var _S239 : vec2<i32> = _S238 + _S215;
            var _S240 : i32 = _S239.y;
            var _S241 : i32 = _S239.x;
            var _S242 : i32 = ((_S240 + i32(4)) * i32(16) + (_S241 + i32(4))) * i32(3);
            var _S243 : i32 = _S238.y;
            var _S244 : i32 = _S238.x;
            var _S245 : i32 = ((_S243 + i32(4)) * i32(16) + (_S244 + i32(4))) * i32(3);
            var _S246 : vec2<i32> = _S238 + _S216;
            var _S247 : i32 = _S246.y;
            var _S248 : i32 = _S246.x;
            var _S249 : i32 = ((_S247 + i32(4)) * i32(16) + (_S248 + i32(4))) * i32(3);
            var inext_1 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[_S242], sInClamped_0[_S242 + i32(1)], sInClamped_0[_S242 + i32(2)]), vec3<f32>(sInClamped_0[_S245], sInClamped_0[_S245 + i32(1)], sInClamped_0[_S245 + i32(2)]), vec3<f32>(sInClamped_0[_S249], sInClamped_0[_S249 + i32(1)], sInClamped_0[_S249 + i32(2)]));
            var _S250 : i32 = ((_S240 + i32(6)) * i32(20) + (_S241 + i32(6))) * i32(3);
            var _S251 : i32 = ((_S243 + i32(6)) * i32(20) + (_S244 + i32(6))) * i32(3);
            var _S252 : i32 = ((_S247 + i32(6)) * i32(20) + (_S248 + i32(6))) * i32(3);
            var hnext_1 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S250], sHistory_0[_S250 + i32(1)], sHistory_0[_S250 + i32(2)]), vec3<f32>(sHistory_0[_S251], sHistory_0[_S251 + i32(1)], sHistory_0[_S251 + i32(2)]), vec3<f32>(sHistory_0[_S252], sHistory_0[_S252 + i32(1)], sHistory_0[_S252 + i32(2)]));
            var _S253 : i32 = c_20.y;
            var _S254 : i32 = c_20.x;
            var at_23 : i32 = ((_S253 + i32(4)) * i32(16) + (_S254 + i32(4))) * i32(3);
            var v_23 : vec3<f32> = WindowBlur_0(cb_1, rb_1, inext_1);
            sBlur_0[at_23] = v_23.x;
            sBlur_0[at_23 + i32(1)] = v_23.y;
            sBlur_0[at_23 + i32(2)] = v_23.z;
            var at_24 : i32 = ((_S253 + i32(5)) * i32(18) + (_S254 + i32(5))) * i32(3);
            var v_24 : vec3<f32> = WindowBlur_0(ca_1, ba_0, hnext_1);
            sMid_0[at_24] = v_24.x;
            sMid_0[at_24 + i32(1)] = v_24.y;
            sMid_0[at_24 + i32(2)] = v_24.z;
            cb_1 = rb_1;
            rb_1 = inext_1;
            ca_1 = ba_0;
            ba_0 = hnext_1;
        }
        if(i32(2) < rows_4)
        {
            var c_21 : vec2<i32> = q_6 + vec2<i32>(i32(0), i32(2));
            var _S255 : vec2<i32> = c_21 + vec2<i32>(i32(0), i32(1));
            var _S256 : vec2<i32> = _S255 + _S215;
            var _S257 : i32 = _S256.y;
            var _S258 : i32 = _S256.x;
            var _S259 : i32 = ((_S257 + i32(4)) * i32(16) + (_S258 + i32(4))) * i32(3);
            var _S260 : i32 = _S255.y;
            var _S261 : i32 = _S255.x;
            var _S262 : i32 = ((_S260 + i32(4)) * i32(16) + (_S261 + i32(4))) * i32(3);
            var _S263 : vec2<i32> = _S255 + _S216;
            var _S264 : i32 = _S263.y;
            var _S265 : i32 = _S263.x;
            var _S266 : i32 = ((_S264 + i32(4)) * i32(16) + (_S265 + i32(4))) * i32(3);
            var inext_2 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[_S259], sInClamped_0[_S259 + i32(1)], sInClamped_0[_S259 + i32(2)]), vec3<f32>(sInClamped_0[_S262], sInClamped_0[_S262 + i32(1)], sInClamped_0[_S262 + i32(2)]), vec3<f32>(sInClamped_0[_S266], sInClamped_0[_S266 + i32(1)], sInClamped_0[_S266 + i32(2)]));
            var _S267 : i32 = ((_S257 + i32(6)) * i32(20) + (_S258 + i32(6))) * i32(3);
            var _S268 : i32 = ((_S260 + i32(6)) * i32(20) + (_S261 + i32(6))) * i32(3);
            var _S269 : i32 = ((_S264 + i32(6)) * i32(20) + (_S265 + i32(6))) * i32(3);
            var hnext_2 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S267], sHistory_0[_S267 + i32(1)], sHistory_0[_S267 + i32(2)]), vec3<f32>(sHistory_0[_S268], sHistory_0[_S268 + i32(1)], sHistory_0[_S268 + i32(2)]), vec3<f32>(sHistory_0[_S269], sHistory_0[_S269 + i32(1)], sHistory_0[_S269 + i32(2)]));
            var _S270 : i32 = c_21.y;
            var _S271 : i32 = c_21.x;
            var at_25 : i32 = ((_S270 + i32(4)) * i32(16) + (_S271 + i32(4))) * i32(3);
            var v_25 : vec3<f32> = WindowBlur_0(cb_1, rb_1, inext_2);
            sBlur_0[at_25] = v_25.x;
            sBlur_0[at_25 + i32(1)] = v_25.y;
            sBlur_0[at_25 + i32(2)] = v_25.z;
            var at_26 : i32 = ((_S270 + i32(5)) * i32(18) + (_S271 + i32(5))) * i32(3);
            var v_26 : vec3<f32> = WindowBlur_0(ca_1, ba_0, hnext_2);
            sMid_0[at_26] = v_26.x;
            sMid_0[at_26 + i32(1)] = v_26.y;
            sMid_0[at_26 + i32(2)] = v_26.z;
            cb_1 = rb_1;
            rb_1 = inext_2;
            ca_1 = ba_0;
            ba_0 = hnext_2;
        }
        if(i32(3) < rows_4)
        {
            var c_22 : vec2<i32> = q_6 + vec2<i32>(i32(0), i32(3));
            var _S272 : vec2<i32> = c_22 + vec2<i32>(i32(0), i32(1));
            var _S273 : vec2<i32> = _S272 + _S215;
            var _S274 : i32 = _S273.y;
            var _S275 : i32 = _S273.x;
            var _S276 : i32 = ((_S274 + i32(4)) * i32(16) + (_S275 + i32(4))) * i32(3);
            var _S277 : i32 = _S272.y;
            var _S278 : i32 = _S272.x;
            var _S279 : i32 = ((_S277 + i32(4)) * i32(16) + (_S278 + i32(4))) * i32(3);
            var _S280 : vec2<i32> = _S272 + _S216;
            var _S281 : i32 = _S280.y;
            var _S282 : i32 = _S280.x;
            var _S283 : i32 = ((_S281 + i32(4)) * i32(16) + (_S282 + i32(4))) * i32(3);
            var _S284 : i32 = ((_S274 + i32(6)) * i32(20) + (_S275 + i32(6))) * i32(3);
            var _S285 : i32 = ((_S277 + i32(6)) * i32(20) + (_S278 + i32(6))) * i32(3);
            var _S286 : i32 = ((_S281 + i32(6)) * i32(20) + (_S282 + i32(6))) * i32(3);
            var hnext_3 : Row3_0 = MakeRow_0(vec3<f32>(sHistory_0[_S284], sHistory_0[_S284 + i32(1)], sHistory_0[_S284 + i32(2)]), vec3<f32>(sHistory_0[_S285], sHistory_0[_S285 + i32(1)], sHistory_0[_S285 + i32(2)]), vec3<f32>(sHistory_0[_S286], sHistory_0[_S286 + i32(1)], sHistory_0[_S286 + i32(2)]));
            var _S287 : i32 = c_22.y;
            var _S288 : i32 = c_22.x;
            var at_27 : i32 = ((_S287 + i32(4)) * i32(16) + (_S288 + i32(4))) * i32(3);
            var v_27 : vec3<f32> = WindowBlur_0(cb_1, rb_1, MakeRow_0(vec3<f32>(sInClamped_0[_S276], sInClamped_0[_S276 + i32(1)], sInClamped_0[_S276 + i32(2)]), vec3<f32>(sInClamped_0[_S279], sInClamped_0[_S279 + i32(1)], sInClamped_0[_S279 + i32(2)]), vec3<f32>(sInClamped_0[_S283], sInClamped_0[_S283 + i32(1)], sInClamped_0[_S283 + i32(2)])));
            sBlur_0[at_27] = v_27.x;
            sBlur_0[at_27 + i32(1)] = v_27.y;
            sBlur_0[at_27 + i32(2)] = v_27.z;
            var at_28 : i32 = ((_S287 + i32(5)) * i32(18) + (_S288 + i32(5))) * i32(3);
            var v_28 : vec3<f32> = WindowBlur_0(ca_1, ba_0, hnext_3);
            sMid_0[at_28] = v_28.x;
            sMid_0[at_28 + i32(1)] = v_28.y;
            sMid_0[at_28 + i32(2)] = v_28.z;
        }
    }
    workgroupBarrier();
    const _S289 : vec3<f32> = vec3<f32>(1.00000001504746622e+30f, 1.00000001504746622e+30f, 1.00000001504746622e+30f);
    const _S290 : vec3<f32> = vec3<f32>(-1.00000001504746622e+30f, -1.00000001504746622e+30f, -1.00000001504746622e+30f);
    const _S291 : vec2<i32> = vec2<i32>(i32(-1), i32(-1));
    var _S292 : vec2<i32> = _S15 + _S291;
    var _S293 : i32 = ((_S292.y + i32(4)) * i32(16) + (_S292.x + i32(4))) * i32(3);
    var _S294 : i32 = _S293 + i32(1);
    var _S295 : i32 = _S293 + i32(2);
    var s_0 : vec3<f32> = vec3<f32>(sInClamped_0[_S293], sInClamped_0[_S294], sInClamped_0[_S295]);
    const _S296 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
    var _S297 : vec2<i32> = _S15 + _S296;
    var _S298 : i32 = ((_S297.y + i32(4)) * i32(16) + (_S297.x + i32(4))) * i32(3);
    var _S299 : i32 = _S298 + i32(1);
    var _S300 : i32 = _S298 + i32(2);
    var s_1 : vec3<f32> = vec3<f32>(sInClamped_0[_S298], sInClamped_0[_S299], sInClamped_0[_S300]);
    const _S301 : vec2<i32> = vec2<i32>(i32(1), i32(-1));
    var _S302 : vec2<i32> = _S15 + _S301;
    var _S303 : i32 = ((_S302.y + i32(4)) * i32(16) + (_S302.x + i32(4))) * i32(3);
    var _S304 : i32 = _S303 + i32(1);
    var _S305 : i32 = _S303 + i32(2);
    var s_2 : vec3<f32> = vec3<f32>(sInClamped_0[_S303], sInClamped_0[_S304], sInClamped_0[_S305]);
    const _S306 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
    var _S307 : vec2<i32> = _S15 + _S306;
    var _S308 : i32 = ((_S307.y + i32(4)) * i32(16) + (_S307.x + i32(4))) * i32(3);
    var _S309 : i32 = _S308 + i32(1);
    var _S310 : i32 = _S308 + i32(2);
    var s_3 : vec3<f32> = vec3<f32>(sInClamped_0[_S308], sInClamped_0[_S309], sInClamped_0[_S310]);
    var _S311 : i32 = ((_S21 + i32(4)) * i32(16) + (_S22 + i32(4))) * i32(3);
    var _S312 : i32 = _S311 + i32(1);
    var _S313 : i32 = _S311 + i32(2);
    var s_4 : vec3<f32> = vec3<f32>(sInClamped_0[_S311], sInClamped_0[_S312], sInClamped_0[_S313]);
    const _S314 : vec2<i32> = vec2<i32>(i32(1), i32(0));
    var _S315 : vec2<i32> = _S15 + _S314;
    var _S316 : i32 = ((_S315.y + i32(4)) * i32(16) + (_S315.x + i32(4))) * i32(3);
    var _S317 : i32 = _S316 + i32(1);
    var _S318 : i32 = _S316 + i32(2);
    var s_5 : vec3<f32> = vec3<f32>(sInClamped_0[_S316], sInClamped_0[_S317], sInClamped_0[_S318]);
    const _S319 : vec2<i32> = vec2<i32>(i32(-1), i32(1));
    var _S320 : vec2<i32> = _S15 + _S319;
    var _S321 : i32 = ((_S320.y + i32(4)) * i32(16) + (_S320.x + i32(4))) * i32(3);
    var _S322 : i32 = _S321 + i32(1);
    var _S323 : i32 = _S321 + i32(2);
    var s_6 : vec3<f32> = vec3<f32>(sInClamped_0[_S321], sInClamped_0[_S322], sInClamped_0[_S323]);
    const _S324 : vec2<i32> = vec2<i32>(i32(0), i32(1));
    var _S325 : vec2<i32> = _S15 + _S324;
    var _S326 : i32 = ((_S325.y + i32(4)) * i32(16) + (_S325.x + i32(4))) * i32(3);
    var _S327 : i32 = _S326 + i32(1);
    var _S328 : i32 = _S326 + i32(2);
    var s_7 : vec3<f32> = vec3<f32>(sInClamped_0[_S326], sInClamped_0[_S327], sInClamped_0[_S328]);
    const _S329 : vec2<i32> = vec2<i32>(i32(1), i32(1));
    var _S330 : vec2<i32> = _S15 + _S329;
    var _S331 : i32 = ((_S330.y + i32(4)) * i32(16) + (_S330.x + i32(4))) * i32(3);
    var _S332 : i32 = _S331 + i32(1);
    var _S333 : i32 = _S331 + i32(2);
    var s_8 : vec3<f32> = vec3<f32>(sInClamped_0[_S331], sInClamped_0[_S332], sInClamped_0[_S333]);
    var _S334 : i32 = ((_S21 + i32(5)) * i32(18) + (_S22 + i32(5))) * i32(3);
    var disagreement_0 : vec3<f32> = max(abs(vec3<f32>(sBlur_0[_S311], sBlur_0[_S312], sBlur_0[_S313]) - vec3<f32>(sMid_0[_S334], sMid_0[_S334 + i32(1)], sMid_0[_S334 + i32(2)])), (max(max(max(max(max(max(max(max(max(_S290, s_0), s_1), s_2), s_3), s_4), s_5), s_6), s_7), s_8) - min(min(min(min(min(min(min(min(min(_S289, s_0), s_1), s_2), s_3), s_4), s_5), s_6), s_7), s_8)) * vec3<f32>(0.25f) + vec3<f32>(0.000244140625f));
    var q4_0 : vec2<i32>;
    var rows4_0 : i32 = StripStart_0(lid_1, i32(2), i32(3), &(q4_0));
    const _S335 : vec3<f32> = vec3<f32>(0.0f, 0.0f, 0.0f);
    var _S336 : Row3_0 = MakeRow_0(_S335, _S335, _S335);
    var bb_0 : Row3_0;
    var ra_1 : Row3_0;
    if(rows4_0 > i32(0))
    {
        const _S337 : vec2<i32> = vec2<i32>(i32(0), i32(-1));
        const _S338 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
        const _S339 : vec2<i32> = vec2<i32>(i32(1), i32(0));
        var _S340 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[(((q4_0 + _S337 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S338).x + i32(4))) * i32(3)], sInClamped_0[(((q4_0 + _S337 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S338).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q4_0 + _S337 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S338).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q4_0 + _S337).y + i32(4)) * i32(16) + ((q4_0 + _S337).x + i32(4))) * i32(3)], sInClamped_0[(((q4_0 + _S337).y + i32(4)) * i32(16) + ((q4_0 + _S337).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q4_0 + _S337).y + i32(4)) * i32(16) + ((q4_0 + _S337).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q4_0 + _S337 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S339).x + i32(4))) * i32(3)], sInClamped_0[(((q4_0 + _S337 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S339).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q4_0 + _S337 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S339).x + i32(4))) * i32(3) + i32(2)]));
        var _S341 : Row3_0 = MakeRow_0(vec3<f32>(sBlur_0[(((q4_0 + _S337 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S338).x + i32(4))) * i32(3)], sBlur_0[(((q4_0 + _S337 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S338).x + i32(4))) * i32(3) + i32(1)], sBlur_0[(((q4_0 + _S337 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S338).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sBlur_0[(((q4_0 + _S337).y + i32(4)) * i32(16) + ((q4_0 + _S337).x + i32(4))) * i32(3)], sBlur_0[(((q4_0 + _S337).y + i32(4)) * i32(16) + ((q4_0 + _S337).x + i32(4))) * i32(3) + i32(1)], sBlur_0[(((q4_0 + _S337).y + i32(4)) * i32(16) + ((q4_0 + _S337).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sBlur_0[(((q4_0 + _S337 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S339).x + i32(4))) * i32(3)], sBlur_0[(((q4_0 + _S337 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S339).x + i32(4))) * i32(3) + i32(1)], sBlur_0[(((q4_0 + _S337 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S337 + _S339).x + i32(4))) * i32(3) + i32(2)]));
        var _S342 : Row3_0 = MakeRow_0(vec3<f32>(sBlur_0[(((q4_0 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S338).x + i32(4))) * i32(3)], sBlur_0[(((q4_0 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S338).x + i32(4))) * i32(3) + i32(1)], sBlur_0[(((q4_0 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S338).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sBlur_0[((q4_0.y + i32(4)) * i32(16) + (q4_0.x + i32(4))) * i32(3)], sBlur_0[((q4_0.y + i32(4)) * i32(16) + (q4_0.x + i32(4))) * i32(3) + i32(1)], sBlur_0[((q4_0.y + i32(4)) * i32(16) + (q4_0.x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sBlur_0[(((q4_0 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S339).x + i32(4))) * i32(3)], sBlur_0[(((q4_0 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S339).x + i32(4))) * i32(3) + i32(1)], sBlur_0[(((q4_0 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S339).x + i32(4))) * i32(3) + i32(2)]));
        var _S343 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[(((q4_0 + _S337 + _S338).y + i32(6)) * i32(20) + ((q4_0 + _S337 + _S338).x + i32(6))) * i32(3)], sInput_0[(((q4_0 + _S337 + _S338).y + i32(6)) * i32(20) + ((q4_0 + _S337 + _S338).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q4_0 + _S337 + _S338).y + i32(6)) * i32(20) + ((q4_0 + _S337 + _S338).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q4_0 + _S337).y + i32(6)) * i32(20) + ((q4_0 + _S337).x + i32(6))) * i32(3)], sInput_0[(((q4_0 + _S337).y + i32(6)) * i32(20) + ((q4_0 + _S337).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q4_0 + _S337).y + i32(6)) * i32(20) + ((q4_0 + _S337).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q4_0 + _S337 + _S339).y + i32(6)) * i32(20) + ((q4_0 + _S337 + _S339).x + i32(6))) * i32(3)], sInput_0[(((q4_0 + _S337 + _S339).y + i32(6)) * i32(20) + ((q4_0 + _S337 + _S339).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q4_0 + _S337 + _S339).y + i32(6)) * i32(20) + ((q4_0 + _S337 + _S339).x + i32(6))) * i32(3) + i32(2)]));
        var _S344 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[(((q4_0 + _S338).y + i32(6)) * i32(20) + ((q4_0 + _S338).x + i32(6))) * i32(3)], sInput_0[(((q4_0 + _S338).y + i32(6)) * i32(20) + ((q4_0 + _S338).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q4_0 + _S338).y + i32(6)) * i32(20) + ((q4_0 + _S338).x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[((q4_0.y + i32(6)) * i32(20) + (q4_0.x + i32(6))) * i32(3)], sInput_0[((q4_0.y + i32(6)) * i32(20) + (q4_0.x + i32(6))) * i32(3) + i32(1)], sInput_0[((q4_0.y + i32(6)) * i32(20) + (q4_0.x + i32(6))) * i32(3) + i32(2)]), vec3<f32>(sInput_0[(((q4_0 + _S339).y + i32(6)) * i32(20) + ((q4_0 + _S339).x + i32(6))) * i32(3)], sInput_0[(((q4_0 + _S339).y + i32(6)) * i32(20) + ((q4_0 + _S339).x + i32(6))) * i32(3) + i32(1)], sInput_0[(((q4_0 + _S339).y + i32(6)) * i32(20) + ((q4_0 + _S339).x + i32(6))) * i32(3) + i32(2)]));
        cb_1 = MakeRow_0(vec3<f32>(sInClamped_0[(((q4_0 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S338).x + i32(4))) * i32(3)], sInClamped_0[(((q4_0 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S338).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q4_0 + _S338).y + i32(4)) * i32(16) + ((q4_0 + _S338).x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[((q4_0.y + i32(4)) * i32(16) + (q4_0.x + i32(4))) * i32(3)], sInClamped_0[((q4_0.y + i32(4)) * i32(16) + (q4_0.x + i32(4))) * i32(3) + i32(1)], sInClamped_0[((q4_0.y + i32(4)) * i32(16) + (q4_0.x + i32(4))) * i32(3) + i32(2)]), vec3<f32>(sInClamped_0[(((q4_0 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S339).x + i32(4))) * i32(3)], sInClamped_0[(((q4_0 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S339).x + i32(4))) * i32(3) + i32(1)], sInClamped_0[(((q4_0 + _S339).y + i32(4)) * i32(16) + ((q4_0 + _S339).x + i32(4))) * i32(3) + i32(2)]));
        rb_1 = _S344;
        ca_1 = _S340;
        ba_0 = _S341;
        bb_0 = _S342;
        ra_1 = _S343;
    }
    else
    {
        cb_1 = _S336;
        rb_1 = _S336;
        ca_1 = _S336;
        ba_0 = _S336;
        bb_0 = _S336;
        ra_1 = _S336;
    }
    for(;;)
    {
        for(;;)
        {
            for(;;)
            {
                if(i32(0) >= rows4_0)
                {
                    _S8 = i32(0);
                    break;
                }
                var _S345 : vec2<i32> = q4_0;
                const _S346 : vec2<i32> = vec2<i32>(i32(0), i32(1));
                var _S347 : vec2<i32> = q4_0 + _S346;
                const _S348 : vec2<i32> = vec2<i32>(i32(-1), i32(0));
                var _S349 : vec2<i32> = _S347 + _S348;
                var _S350 : i32 = _S349.y;
                var _S351 : i32 = _S349.x;
                var _S352 : i32 = ((_S350 + i32(4)) * i32(16) + (_S351 + i32(4))) * i32(3);
                var _S353 : i32 = _S352 + i32(1);
                var _S354 : i32 = _S352 + i32(2);
                var _S355 : i32 = _S347.y;
                var _S356 : i32 = _S347.x;
                var _S357 : i32 = ((_S355 + i32(4)) * i32(16) + (_S356 + i32(4))) * i32(3);
                var _S358 : i32 = _S357 + i32(1);
                var _S359 : i32 = _S357 + i32(2);
                const _S360 : vec2<i32> = vec2<i32>(i32(1), i32(0));
                var _S361 : vec2<i32> = _S347 + _S360;
                var _S362 : i32 = _S361.y;
                var _S363 : i32 = _S361.x;
                var _S364 : i32 = ((_S362 + i32(4)) * i32(16) + (_S363 + i32(4))) * i32(3);
                var _S365 : i32 = _S364 + i32(1);
                var _S366 : i32 = _S364 + i32(2);
                var cn_0 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[_S352], sInClamped_0[_S353], sInClamped_0[_S354]), vec3<f32>(sInClamped_0[_S357], sInClamped_0[_S358], sInClamped_0[_S359]), vec3<f32>(sInClamped_0[_S364], sInClamped_0[_S365], sInClamped_0[_S366]));
                var bn_0 : Row3_0 = MakeRow_0(vec3<f32>(sBlur_0[_S352], sBlur_0[_S353], sBlur_0[_S354]), vec3<f32>(sBlur_0[_S357], sBlur_0[_S358], sBlur_0[_S359]), vec3<f32>(sBlur_0[_S364], sBlur_0[_S365], sBlur_0[_S366]));
                var _S367 : i32 = ((_S350 + i32(6)) * i32(20) + (_S351 + i32(6))) * i32(3);
                var _S368 : i32 = ((_S355 + i32(6)) * i32(20) + (_S356 + i32(6))) * i32(3);
                var _S369 : i32 = ((_S362 + i32(6)) * i32(20) + (_S363 + i32(6))) * i32(3);
                var rn_0 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S367], sInput_0[_S367 + i32(1)], sInput_0[_S367 + i32(2)]), vec3<f32>(sInput_0[_S368], sInput_0[_S368 + i32(1)], sInput_0[_S368 + i32(2)]), vec3<f32>(sInput_0[_S369], sInput_0[_S369 + i32(1)], sInput_0[_S369 + i32(2)]));
                var _S370 : i32 = q4_0.y;
                var _S371 : i32 = q4_0.x;
                var _S372 : i32 = ((_S370 + i32(5)) * i32(18) + (_S371 + i32(5))) * i32(3);
                var fh_0 : vec3<f32> = vec3<f32>(sMid_0[_S372], sMid_0[_S372 + i32(1)], sMid_0[_S372 + i32(2)]);
                var _S373 : Row3_0 = cb_1;
                var _S374 : Row3_0 = rb_1;
                var inLo_0 : vec3<f32> = WindowMin_0(ca_1, cb_1, cn_0);
                var inHi_0 : vec3<f32> = WindowMax_0(ca_1, cb_1, cn_0);
                var boxLo_1 : vec3<f32> = WindowMin_0(ba_0, bb_0, bn_0);
                var boxHi_1 : vec3<f32> = WindowMax_0(ba_0, bb_0, bn_0);
                var sumIn_0 : vec3<f32> = WindowSum_0(ca_1, cb_1, cn_0);
                var sumDiff_0 : vec3<f32> = WindowDifference_0(ra_1, rb_1, rn_0, ca_1, cb_1, cn_0);
                if((p_0.control_0.w) > 0.0f)
                {
                    var _S375 : vec3<i32> = vec3<i32>(clamp(origin_0 + _S345, vec2<i32>(i32(0), i32(0)), _S14), i32(0));
                    var relax_0 : f32 = saturate((textureLoad((uThinGeometry_0), ((_S375)).xy, ((_S375)).z)).y * p_0.control_0.w);
                    if(relax_0 > 0.0078740157186985f)
                    {
                        var _S376 : vec2<i32> = _S345 + _S291;
                        var _S377 : i32 = ((_S376.y + i32(5)) * i32(18) + (_S376.x + i32(5))) * i32(3);
                        var b_5 : vec3<f32> = vec3<f32>(sMid_0[_S377], sMid_0[_S377 + i32(1)], sMid_0[_S377 + i32(2)]);
                        var _S378 : vec2<i32> = _S345 + _S296;
                        var _S379 : i32 = ((_S378.y + i32(5)) * i32(18) + (_S378.x + i32(5))) * i32(3);
                        var b_6 : vec3<f32> = vec3<f32>(sMid_0[_S379], sMid_0[_S379 + i32(1)], sMid_0[_S379 + i32(2)]);
                        var _S380 : vec2<i32> = _S345 + _S301;
                        var _S381 : i32 = ((_S380.y + i32(5)) * i32(18) + (_S380.x + i32(5))) * i32(3);
                        var b_7 : vec3<f32> = vec3<f32>(sMid_0[_S381], sMid_0[_S381 + i32(1)], sMid_0[_S381 + i32(2)]);
                        var _S382 : vec2<i32> = _S345 + _S306;
                        var _S383 : i32 = ((_S382.y + i32(5)) * i32(18) + (_S382.x + i32(5))) * i32(3);
                        var b_8 : vec3<f32> = vec3<f32>(sMid_0[_S383], sMid_0[_S383 + i32(1)], sMid_0[_S383 + i32(2)]);
                        var b_9 : vec3<f32> = vec3<f32>(sMid_0[_S372], sMid_0[_S372 + i32(1)], sMid_0[_S372 + i32(2)]);
                        var _S384 : vec2<i32> = _S345 + _S314;
                        var _S385 : i32 = ((_S384.y + i32(5)) * i32(18) + (_S384.x + i32(5))) * i32(3);
                        var b_10 : vec3<f32> = vec3<f32>(sMid_0[_S385], sMid_0[_S385 + i32(1)], sMid_0[_S385 + i32(2)]);
                        var _S386 : vec2<i32> = _S345 + _S319;
                        var _S387 : i32 = ((_S386.y + i32(5)) * i32(18) + (_S386.x + i32(5))) * i32(3);
                        var b_11 : vec3<f32> = vec3<f32>(sMid_0[_S387], sMid_0[_S387 + i32(1)], sMid_0[_S387 + i32(2)]);
                        var _S388 : vec2<i32> = _S345 + _S324;
                        var _S389 : i32 = ((_S388.y + i32(5)) * i32(18) + (_S388.x + i32(5))) * i32(3);
                        var b_12 : vec3<f32> = vec3<f32>(sMid_0[_S389], sMid_0[_S389 + i32(1)], sMid_0[_S389 + i32(2)]);
                        var _S390 : vec2<i32> = _S345 + _S329;
                        var _S391 : i32 = ((_S390.y + i32(5)) * i32(18) + (_S390.x + i32(5))) * i32(3);
                        var b_13 : vec3<f32> = vec3<f32>(sMid_0[_S391], sMid_0[_S391 + i32(1)], sMid_0[_S391 + i32(2)]);
                        var _S392 : vec3<f32> = vec3<f32>(relax_0);
                        var _S393 : vec3<f32> = mix(boxHi_1, max(boxHi_1, max(max(max(max(max(max(max(max(max(_S290, b_5), b_6), b_7), b_8), b_9), b_10), b_11), b_12), b_13)), _S392);
                        boxLo_0 = mix(boxLo_1, min(boxLo_1, min(min(min(min(min(min(min(min(min(_S289, b_5), b_6), b_7), b_8), b_9), b_10), b_11), b_12), b_13)), _S392);
                        boxHi_0 = _S393;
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
                var _S394 : vec3<f32> = vec3<f32>(9.0f);
                var _S395 : vec3<f32> = vec3<f32>(8.0f);
                var _S396 : vec3<f32> = vec3<f32>(0.00048828125f);
                var err_0 : vec3<f32> = max(max(_S396, min(abs((_S394 * abs(_S374.m_0 - _S373.m_0) - sumDiff_0) / _S395), abs((_S394 * _S373.m_0 - sumIn_0) / _S395))), (inHi_0 - inLo_0) / vec3<f32>(16.0f)) + vec3<f32>(0.00048828125f);
                var removed_0 : vec3<f32> = abs(clamp(fh_0, boxLo_0 - err_0, boxHi_0 + err_0) - fh_0);
                var at_29 : i32 = ((_S370 + i32(6)) * i32(20) + (_S371 + i32(6))) * i32(3);
                sHistory_0[at_29] = removed_0.x;
                sHistory_0[at_29 + i32(1)] = removed_0.y;
                sHistory_0[at_29 + i32(2)] = removed_0.z;
                _S8 = i32(2);
                _S9 = _S346;
                _S10 = _S348;
                _S11 = _S360;
                ca_1 = cn_0;
                ba_0 = rn_0;
                ra_1 = bn_0;
                _S12 = _S396;
                break;
            }
            if(_S8 != i32(2))
            {
                break;
            }
            _S8 = i32(1);
            break;
        }
        if(_S8 != i32(1))
        {
            break;
        }
        for(;;)
        {
            for(;;)
            {
                if(i32(1) >= rows4_0)
                {
                    _S8 = i32(0);
                    break;
                }
                var q_7 : vec2<i32> = q4_0 + _S324;
                var _S397 : vec2<i32> = q_7 + _S9;
                var _S398 : vec2<i32> = _S397 + _S10;
                var _S399 : i32 = _S398.y;
                var _S400 : i32 = _S398.x;
                var _S401 : i32 = ((_S399 + i32(4)) * i32(16) + (_S400 + i32(4))) * i32(3);
                var _S402 : i32 = _S401 + i32(1);
                var _S403 : i32 = _S401 + i32(2);
                var _S404 : i32 = _S397.y;
                var _S405 : i32 = _S397.x;
                var _S406 : i32 = ((_S404 + i32(4)) * i32(16) + (_S405 + i32(4))) * i32(3);
                var _S407 : i32 = _S406 + i32(1);
                var _S408 : i32 = _S406 + i32(2);
                var _S409 : vec2<i32> = _S397 + _S11;
                var _S410 : i32 = _S409.y;
                var _S411 : i32 = _S409.x;
                var _S412 : i32 = ((_S410 + i32(4)) * i32(16) + (_S411 + i32(4))) * i32(3);
                var _S413 : i32 = _S412 + i32(1);
                var _S414 : i32 = _S412 + i32(2);
                var cn_1 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[_S401], sInClamped_0[_S402], sInClamped_0[_S403]), vec3<f32>(sInClamped_0[_S406], sInClamped_0[_S407], sInClamped_0[_S408]), vec3<f32>(sInClamped_0[_S412], sInClamped_0[_S413], sInClamped_0[_S414]));
                var bn_1 : Row3_0 = MakeRow_0(vec3<f32>(sBlur_0[_S401], sBlur_0[_S402], sBlur_0[_S403]), vec3<f32>(sBlur_0[_S406], sBlur_0[_S407], sBlur_0[_S408]), vec3<f32>(sBlur_0[_S412], sBlur_0[_S413], sBlur_0[_S414]));
                var _S415 : i32 = ((_S399 + i32(6)) * i32(20) + (_S400 + i32(6))) * i32(3);
                var _S416 : i32 = ((_S404 + i32(6)) * i32(20) + (_S405 + i32(6))) * i32(3);
                var _S417 : i32 = ((_S410 + i32(6)) * i32(20) + (_S411 + i32(6))) * i32(3);
                var rn_1 : Row3_0 = MakeRow_0(vec3<f32>(sInput_0[_S415], sInput_0[_S415 + i32(1)], sInput_0[_S415 + i32(2)]), vec3<f32>(sInput_0[_S416], sInput_0[_S416 + i32(1)], sInput_0[_S416 + i32(2)]), vec3<f32>(sInput_0[_S417], sInput_0[_S417 + i32(1)], sInput_0[_S417 + i32(2)]));
                var _S418 : i32 = q_7.y;
                var _S419 : i32 = q_7.x;
                var _S420 : i32 = ((_S418 + i32(5)) * i32(18) + (_S419 + i32(5))) * i32(3);
                var fh_1 : vec3<f32> = vec3<f32>(sMid_0[_S420], sMid_0[_S420 + i32(1)], sMid_0[_S420 + i32(2)]);
                var _S421 : Row3_0 = ca_1;
                var _S422 : Row3_0 = ba_0;
                var inLo_1 : vec3<f32> = WindowMin_0(cb_1, ca_1, cn_1);
                var inHi_1 : vec3<f32> = WindowMax_0(cb_1, ca_1, cn_1);
                var boxLo_2 : vec3<f32> = WindowMin_0(bb_0, ra_1, bn_1);
                var boxHi_2 : vec3<f32> = WindowMax_0(bb_0, ra_1, bn_1);
                var sumIn_1 : vec3<f32> = WindowSum_0(cb_1, ca_1, cn_1);
                var sumDiff_1 : vec3<f32> = WindowDifference_0(rb_1, ba_0, rn_1, cb_1, ca_1, cn_1);
                if((p_0.control_0.w) > 0.0f)
                {
                    var _S423 : vec3<i32> = vec3<i32>(clamp(origin_0 + q_7, vec2<i32>(i32(0), i32(0)), _S14), i32(0));
                    var relax_1 : f32 = saturate((textureLoad((uThinGeometry_0), ((_S423)).xy, ((_S423)).z)).y * p_0.control_0.w);
                    if(relax_1 > 0.0078740157186985f)
                    {
                        var _S424 : vec2<i32> = q_7 + _S291;
                        var _S425 : i32 = ((_S424.y + i32(5)) * i32(18) + (_S424.x + i32(5))) * i32(3);
                        var b_14 : vec3<f32> = vec3<f32>(sMid_0[_S425], sMid_0[_S425 + i32(1)], sMid_0[_S425 + i32(2)]);
                        var _S426 : vec2<i32> = q_7 + _S296;
                        var _S427 : i32 = ((_S426.y + i32(5)) * i32(18) + (_S426.x + i32(5))) * i32(3);
                        var b_15 : vec3<f32> = vec3<f32>(sMid_0[_S427], sMid_0[_S427 + i32(1)], sMid_0[_S427 + i32(2)]);
                        var _S428 : vec2<i32> = q_7 + _S301;
                        var _S429 : i32 = ((_S428.y + i32(5)) * i32(18) + (_S428.x + i32(5))) * i32(3);
                        var b_16 : vec3<f32> = vec3<f32>(sMid_0[_S429], sMid_0[_S429 + i32(1)], sMid_0[_S429 + i32(2)]);
                        var _S430 : vec2<i32> = q_7 + _S306;
                        var _S431 : i32 = ((_S430.y + i32(5)) * i32(18) + (_S430.x + i32(5))) * i32(3);
                        var b_17 : vec3<f32> = vec3<f32>(sMid_0[_S431], sMid_0[_S431 + i32(1)], sMid_0[_S431 + i32(2)]);
                        var b_18 : vec3<f32> = vec3<f32>(sMid_0[_S420], sMid_0[_S420 + i32(1)], sMid_0[_S420 + i32(2)]);
                        var _S432 : vec2<i32> = q_7 + _S314;
                        var _S433 : i32 = ((_S432.y + i32(5)) * i32(18) + (_S432.x + i32(5))) * i32(3);
                        var b_19 : vec3<f32> = vec3<f32>(sMid_0[_S433], sMid_0[_S433 + i32(1)], sMid_0[_S433 + i32(2)]);
                        var _S434 : vec2<i32> = q_7 + _S319;
                        var _S435 : i32 = ((_S434.y + i32(5)) * i32(18) + (_S434.x + i32(5))) * i32(3);
                        var b_20 : vec3<f32> = vec3<f32>(sMid_0[_S435], sMid_0[_S435 + i32(1)], sMid_0[_S435 + i32(2)]);
                        var _S436 : vec2<i32> = q_7 + _S324;
                        var _S437 : i32 = ((_S436.y + i32(5)) * i32(18) + (_S436.x + i32(5))) * i32(3);
                        var b_21 : vec3<f32> = vec3<f32>(sMid_0[_S437], sMid_0[_S437 + i32(1)], sMid_0[_S437 + i32(2)]);
                        var _S438 : vec2<i32> = q_7 + _S329;
                        var _S439 : i32 = ((_S438.y + i32(5)) * i32(18) + (_S438.x + i32(5))) * i32(3);
                        var b_22 : vec3<f32> = vec3<f32>(sMid_0[_S439], sMid_0[_S439 + i32(1)], sMid_0[_S439 + i32(2)]);
                        var _S440 : vec3<f32> = vec3<f32>(relax_1);
                        var _S441 : vec3<f32> = mix(boxHi_2, max(boxHi_2, max(max(max(max(max(max(max(max(max(_S290, b_14), b_15), b_16), b_17), b_18), b_19), b_20), b_21), b_22)), _S440);
                        boxLo_0 = mix(boxLo_2, min(boxLo_2, min(min(min(min(min(min(min(min(min(_S289, b_14), b_15), b_16), b_17), b_18), b_19), b_20), b_21), b_22)), _S440);
                        boxHi_0 = _S441;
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
                var _S442 : vec3<f32> = vec3<f32>(9.0f);
                var _S443 : vec3<f32> = vec3<f32>(8.0f);
                var err_1 : vec3<f32> = max(max(_S12, min(abs((_S442 * abs(_S422.m_0 - _S421.m_0) - sumDiff_1) / _S443), abs((_S442 * _S421.m_0 - sumIn_1) / _S443))), (inHi_1 - inLo_1) / vec3<f32>(16.0f)) + vec3<f32>(0.00048828125f);
                var removed_1 : vec3<f32> = abs(clamp(fh_1, boxLo_0 - err_1, boxHi_0 + err_1) - fh_1);
                var at_30 : i32 = ((_S418 + i32(6)) * i32(20) + (_S419 + i32(6))) * i32(3);
                sHistory_0[at_30] = removed_1.x;
                sHistory_0[at_30 + i32(1)] = removed_1.y;
                sHistory_0[at_30 + i32(2)] = removed_1.z;
                _S8 = i32(2);
                cb_1 = cn_1;
                rb_1 = rn_1;
                bb_0 = bn_1;
                break;
            }
            if(_S8 != i32(2))
            {
                break;
            }
            _S8 = i32(1);
            break;
        }
        if(_S8 != i32(1))
        {
            break;
        }
        for(;;)
        {
            for(;;)
            {
                if(i32(2) >= rows4_0)
                {
                    _S8 = i32(0);
                    break;
                }
                var q_8 : vec2<i32> = q4_0 + vec2<i32>(i32(0), i32(2));
                var _S444 : vec2<i32> = q_8 + _S9;
                var _S445 : vec2<i32> = _S444 + _S10;
                var _S446 : i32 = _S445.y;
                var _S447 : i32 = _S445.x;
                var _S448 : i32 = ((_S446 + i32(4)) * i32(16) + (_S447 + i32(4))) * i32(3);
                var _S449 : i32 = _S448 + i32(1);
                var _S450 : i32 = _S448 + i32(2);
                var _S451 : i32 = _S444.y;
                var _S452 : i32 = _S444.x;
                var _S453 : i32 = ((_S451 + i32(4)) * i32(16) + (_S452 + i32(4))) * i32(3);
                var _S454 : i32 = _S453 + i32(1);
                var _S455 : i32 = _S453 + i32(2);
                var _S456 : vec2<i32> = _S444 + _S11;
                var _S457 : i32 = _S456.y;
                var _S458 : i32 = _S456.x;
                var _S459 : i32 = ((_S457 + i32(4)) * i32(16) + (_S458 + i32(4))) * i32(3);
                var _S460 : i32 = _S459 + i32(1);
                var _S461 : i32 = _S459 + i32(2);
                var cn_2 : Row3_0 = MakeRow_0(vec3<f32>(sInClamped_0[_S448], sInClamped_0[_S449], sInClamped_0[_S450]), vec3<f32>(sInClamped_0[_S453], sInClamped_0[_S454], sInClamped_0[_S455]), vec3<f32>(sInClamped_0[_S459], sInClamped_0[_S460], sInClamped_0[_S461]));
                var bn_2 : Row3_0 = MakeRow_0(vec3<f32>(sBlur_0[_S448], sBlur_0[_S449], sBlur_0[_S450]), vec3<f32>(sBlur_0[_S453], sBlur_0[_S454], sBlur_0[_S455]), vec3<f32>(sBlur_0[_S459], sBlur_0[_S460], sBlur_0[_S461]));
                var _S462 : i32 = ((_S446 + i32(6)) * i32(20) + (_S447 + i32(6))) * i32(3);
                var _S463 : i32 = ((_S451 + i32(6)) * i32(20) + (_S452 + i32(6))) * i32(3);
                var _S464 : i32 = ((_S457 + i32(6)) * i32(20) + (_S458 + i32(6))) * i32(3);
                var _S465 : i32 = q_8.y;
                var _S466 : i32 = q_8.x;
                var _S467 : i32 = ((_S465 + i32(5)) * i32(18) + (_S466 + i32(5))) * i32(3);
                var fh_2 : vec3<f32> = vec3<f32>(sMid_0[_S467], sMid_0[_S467 + i32(1)], sMid_0[_S467 + i32(2)]);
                var _S468 : Row3_0 = cb_1;
                var _S469 : Row3_0 = rb_1;
                var inLo_2 : vec3<f32> = WindowMin_0(ca_1, cb_1, cn_2);
                var inHi_2 : vec3<f32> = WindowMax_0(ca_1, cb_1, cn_2);
                var boxLo_3 : vec3<f32> = WindowMin_0(ra_1, bb_0, bn_2);
                var boxHi_3 : vec3<f32> = WindowMax_0(ra_1, bb_0, bn_2);
                var sumIn_2 : vec3<f32> = WindowSum_0(ca_1, cb_1, cn_2);
                var sumDiff_2 : vec3<f32> = WindowDifference_0(ba_0, rb_1, MakeRow_0(vec3<f32>(sInput_0[_S462], sInput_0[_S462 + i32(1)], sInput_0[_S462 + i32(2)]), vec3<f32>(sInput_0[_S463], sInput_0[_S463 + i32(1)], sInput_0[_S463 + i32(2)]), vec3<f32>(sInput_0[_S464], sInput_0[_S464 + i32(1)], sInput_0[_S464 + i32(2)])), ca_1, cb_1, cn_2);
                if((p_0.control_0.w) > 0.0f)
                {
                    var _S470 : vec3<i32> = vec3<i32>(clamp(origin_0 + q_8, vec2<i32>(i32(0), i32(0)), _S14), i32(0));
                    var relax_2 : f32 = saturate((textureLoad((uThinGeometry_0), ((_S470)).xy, ((_S470)).z)).y * p_0.control_0.w);
                    if(relax_2 > 0.0078740157186985f)
                    {
                        var _S471 : vec2<i32> = q_8 + _S291;
                        var _S472 : i32 = ((_S471.y + i32(5)) * i32(18) + (_S471.x + i32(5))) * i32(3);
                        var b_23 : vec3<f32> = vec3<f32>(sMid_0[_S472], sMid_0[_S472 + i32(1)], sMid_0[_S472 + i32(2)]);
                        var _S473 : vec2<i32> = q_8 + _S296;
                        var _S474 : i32 = ((_S473.y + i32(5)) * i32(18) + (_S473.x + i32(5))) * i32(3);
                        var b_24 : vec3<f32> = vec3<f32>(sMid_0[_S474], sMid_0[_S474 + i32(1)], sMid_0[_S474 + i32(2)]);
                        var _S475 : vec2<i32> = q_8 + _S301;
                        var _S476 : i32 = ((_S475.y + i32(5)) * i32(18) + (_S475.x + i32(5))) * i32(3);
                        var b_25 : vec3<f32> = vec3<f32>(sMid_0[_S476], sMid_0[_S476 + i32(1)], sMid_0[_S476 + i32(2)]);
                        var _S477 : vec2<i32> = q_8 + _S306;
                        var _S478 : i32 = ((_S477.y + i32(5)) * i32(18) + (_S477.x + i32(5))) * i32(3);
                        var b_26 : vec3<f32> = vec3<f32>(sMid_0[_S478], sMid_0[_S478 + i32(1)], sMid_0[_S478 + i32(2)]);
                        var b_27 : vec3<f32> = vec3<f32>(sMid_0[_S467], sMid_0[_S467 + i32(1)], sMid_0[_S467 + i32(2)]);
                        var _S479 : vec2<i32> = q_8 + _S314;
                        var _S480 : i32 = ((_S479.y + i32(5)) * i32(18) + (_S479.x + i32(5))) * i32(3);
                        var b_28 : vec3<f32> = vec3<f32>(sMid_0[_S480], sMid_0[_S480 + i32(1)], sMid_0[_S480 + i32(2)]);
                        var _S481 : vec2<i32> = q_8 + _S319;
                        var _S482 : i32 = ((_S481.y + i32(5)) * i32(18) + (_S481.x + i32(5))) * i32(3);
                        var b_29 : vec3<f32> = vec3<f32>(sMid_0[_S482], sMid_0[_S482 + i32(1)], sMid_0[_S482 + i32(2)]);
                        var _S483 : vec2<i32> = q_8 + _S324;
                        var _S484 : i32 = ((_S483.y + i32(5)) * i32(18) + (_S483.x + i32(5))) * i32(3);
                        var b_30 : vec3<f32> = vec3<f32>(sMid_0[_S484], sMid_0[_S484 + i32(1)], sMid_0[_S484 + i32(2)]);
                        var _S485 : vec2<i32> = q_8 + _S329;
                        var _S486 : i32 = ((_S485.y + i32(5)) * i32(18) + (_S485.x + i32(5))) * i32(3);
                        var b_31 : vec3<f32> = vec3<f32>(sMid_0[_S486], sMid_0[_S486 + i32(1)], sMid_0[_S486 + i32(2)]);
                        var _S487 : vec3<f32> = vec3<f32>(relax_2);
                        var _S488 : vec3<f32> = mix(boxHi_3, max(boxHi_3, max(max(max(max(max(max(max(max(max(_S290, b_23), b_24), b_25), b_26), b_27), b_28), b_29), b_30), b_31)), _S487);
                        boxLo_0 = mix(boxLo_3, min(boxLo_3, min(min(min(min(min(min(min(min(min(_S289, b_23), b_24), b_25), b_26), b_27), b_28), b_29), b_30), b_31)), _S487);
                        boxHi_0 = _S488;
                    }
                    else
                    {
                        boxLo_0 = boxLo_3;
                        boxHi_0 = boxHi_3;
                    }
                }
                else
                {
                    boxLo_0 = boxLo_3;
                    boxHi_0 = boxHi_3;
                }
                var _S489 : vec3<f32> = vec3<f32>(9.0f);
                var _S490 : vec3<f32> = vec3<f32>(8.0f);
                var err_2 : vec3<f32> = max(max(_S12, min(abs((_S489 * abs(_S469.m_0 - _S468.m_0) - sumDiff_2) / _S490), abs((_S489 * _S468.m_0 - sumIn_2) / _S490))), (inHi_2 - inLo_2) / vec3<f32>(16.0f)) + vec3<f32>(0.00048828125f);
                var removed_2 : vec3<f32> = abs(clamp(fh_2, boxLo_0 - err_2, boxHi_0 + err_2) - fh_2);
                var at_31 : i32 = ((_S465 + i32(6)) * i32(20) + (_S466 + i32(6))) * i32(3);
                sHistory_0[at_31] = removed_2.x;
                sHistory_0[at_31 + i32(1)] = removed_2.y;
                sHistory_0[at_31 + i32(2)] = removed_2.z;
                _S8 = i32(2);
                break;
            }
            if(_S8 != i32(2))
            {
                break;
            }
            _S8 = i32(1);
            break;
        }
        if(_S8 != i32(1))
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
        var q_9 : vec2<i32> = RegionCell_0(i_1, i32(1));
        var values_0 : array<vec3<f32>, i32(9)>;
        var _S491 : vec2<i32> = q_9 + _S291;
        var _S492 : i32 = ((_S491.y + i32(6)) * i32(20) + (_S491.x + i32(6))) * i32(3);
        values_0[i32(0)] = vec3<f32>(sHistory_0[_S492], sHistory_0[_S492 + i32(1)], sHistory_0[_S492 + i32(2)]);
        var _S493 : vec2<i32> = q_9 + _S296;
        var _S494 : i32 = ((_S493.y + i32(6)) * i32(20) + (_S493.x + i32(6))) * i32(3);
        values_0[i32(1)] = vec3<f32>(sHistory_0[_S494], sHistory_0[_S494 + i32(1)], sHistory_0[_S494 + i32(2)]);
        var _S495 : vec2<i32> = q_9 + _S301;
        var _S496 : i32 = ((_S495.y + i32(6)) * i32(20) + (_S495.x + i32(6))) * i32(3);
        values_0[i32(2)] = vec3<f32>(sHistory_0[_S496], sHistory_0[_S496 + i32(1)], sHistory_0[_S496 + i32(2)]);
        var _S497 : vec2<i32> = q_9 + _S306;
        var _S498 : i32 = ((_S497.y + i32(6)) * i32(20) + (_S497.x + i32(6))) * i32(3);
        values_0[i32(3)] = vec3<f32>(sHistory_0[_S498], sHistory_0[_S498 + i32(1)], sHistory_0[_S498 + i32(2)]);
        var _S499 : i32 = q_9.y;
        var _S500 : i32 = q_9.x;
        var _S501 : i32 = ((_S499 + i32(6)) * i32(20) + (_S500 + i32(6))) * i32(3);
        values_0[i32(4)] = vec3<f32>(sHistory_0[_S501], sHistory_0[_S501 + i32(1)], sHistory_0[_S501 + i32(2)]);
        var _S502 : vec2<i32> = q_9 + _S314;
        var _S503 : i32 = ((_S502.y + i32(6)) * i32(20) + (_S502.x + i32(6))) * i32(3);
        values_0[i32(5)] = vec3<f32>(sHistory_0[_S503], sHistory_0[_S503 + i32(1)], sHistory_0[_S503 + i32(2)]);
        var _S504 : vec2<i32> = q_9 + _S319;
        var _S505 : i32 = ((_S504.y + i32(6)) * i32(20) + (_S504.x + i32(6))) * i32(3);
        values_0[i32(6)] = vec3<f32>(sHistory_0[_S505], sHistory_0[_S505 + i32(1)], sHistory_0[_S505 + i32(2)]);
        var _S506 : vec2<i32> = q_9 + _S324;
        var _S507 : i32 = ((_S506.y + i32(6)) * i32(20) + (_S506.x + i32(6))) * i32(3);
        values_0[i32(7)] = vec3<f32>(sHistory_0[_S507], sHistory_0[_S507 + i32(1)], sHistory_0[_S507 + i32(2)]);
        var _S508 : vec2<i32> = q_9 + _S329;
        var _S509 : i32 = ((_S508.y + i32(6)) * i32(20) + (_S508.x + i32(6))) * i32(3);
        values_0[i32(8)] = vec3<f32>(sHistory_0[_S509], sHistory_0[_S509 + i32(1)], sHistory_0[_S509 + i32(2)]);
        var at_32 : i32 = ((_S499 + i32(4)) * i32(16) + (_S500 + i32(4))) * i32(3);
        var v_29 : vec3<f32> = Median9_0(values_0);
        sBlur_0[at_32] = v_29.x;
        sBlur_0[at_32 + i32(1)] = v_29.y;
        sBlur_0[at_32 + i32(2)] = v_29.z;
        i_1 = i_1 + u32(64);
    }
    workgroupBarrier();
    var _S510 : bool;
    if((px_0.x) >= (_S13.x))
    {
        _S510 = true;
    }
    else
    {
        _S510 = (px_0.y) >= (_S13.y);
    }
    if(_S510)
    {
        return;
    }
    var factor_0 : vec3<f32> = saturate(vec3<f32>(1.0f) - max(max(max(max(max(max(max(max(max(_S335, vec3<f32>(sBlur_0[_S293], sBlur_0[_S294], sBlur_0[_S295])), vec3<f32>(sBlur_0[_S298], sBlur_0[_S299], sBlur_0[_S300])), vec3<f32>(sBlur_0[_S303], sBlur_0[_S304], sBlur_0[_S305])), vec3<f32>(sBlur_0[_S308], sBlur_0[_S309], sBlur_0[_S310])), vec3<f32>(sBlur_0[_S311], sBlur_0[_S312], sBlur_0[_S313])), vec3<f32>(sBlur_0[_S316], sBlur_0[_S317], sBlur_0[_S318])), vec3<f32>(sBlur_0[_S321], sBlur_0[_S322], sBlur_0[_S323])), vec3<f32>(sBlur_0[_S326], sBlur_0[_S327], sBlur_0[_S328])), vec3<f32>(sBlur_0[_S331], sBlur_0[_S332], sBlur_0[_S333])) / max(disagreement_0, vec3<f32>(9.99999997475242708e-07f)));
    var _S511 : f32 = min(factor_0.x, min(factor_0.y, factor_0.z));
    var _S512 : vec2<u32> = vec2<u32>(px_0);
    textureStore((uRejection_0), (_S512), (vec4<f32>(_S511, 0.0f, 0.0f, 0.0f)));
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
        total_0 = saturate(1.0f - 4.0f * _S511);
    }
    textureStore((uGuide_0), (_S512), (vec4<f32>(mix(historyPx_0, inputPx_0, vec3<f32>(max(p_0.control_0.y, max(1.0f - _S511, total_0)))), 1.0f)));
    return;
}

