#ifndef OPENIGI_UPSCALE_GROUP
#error "OPENIGI_UPSCALE_GROUP must be defined by the shader build."
#endif

[[vk::binding(0, 0)]] Texture2D<float4> uCurrent;
[[vk::binding(1, 0)]] SamplerState uCurrentSampler;
[[vk::binding(2, 0)]] Texture2D<float4> uDilatedVelocity;
[[vk::binding(3, 0)]] SamplerState uDilatedVelocitySampler;
[[vk::binding(4, 0)]] Texture2D<float4> uPrevGuide;
[[vk::binding(5, 0)]] SamplerState uPrevGuideSampler;
[[vk::binding(6, 0)]] Texture2D<float4> uParallaxRejection;
[[vk::binding(7, 0)]] SamplerState uParallaxRejectionSampler;
[[vk::binding(8, 0)]] [[vk::image_format("r8")]] WTexture2D<float4> uRejection;
[[vk::binding(9, 0)]] [[vk::image_format("rgba16f")]] WTexture2D<float4> uGuide;
[[vk::binding(10, 0)]] Texture2D<float4> uThinGeometry;
[[vk::binding(11, 0)]] SamplerState uThinGeometrySampler;

struct Params
{
    float4 size;
    float4 control;
};

[[vk::binding(12, 0)]] ConstantBuffer<Params> p;

// The group is GROUP wide and GROUP_Y tall. Square unless the build says otherwise: Direct3D 12 allows a
// group 32 KiB of shared memory, which a sixteen-square tile does not fit, and sixteen by eight does.
#define GROUP OPENIGI_UPSCALE_GROUP
#ifdef OPENIGI_UPSCALE_GROUP_Y
#define GROUP_Y OPENIGI_UPSCALE_GROUP_Y
#else
#define GROUP_Y OPENIGI_UPSCALE_GROUP
#endif

#include "../Common/Unroll.slang"

// The shading verdict of the temporal upscaler: does the reprojected history still LOOK like this
// frame? 1 means it does; toward 0, the history has to give way.
//
// Both images are taken into a compressive space first, then each is clamped into the other's local
// range and back again (two rounds of mutual neighbourhood clamping), which strips the differences that
// are only aliasing -- a texel that one frame's jitter caught and the other's missed. What remains is
// compared after a small binomial blur: the energy a box around this frame's neighbourhood would have
// to remove from the blurred history, against how much the two disagree at all. That energy is
// median-filtered (it is speckly) and spread over a 3x3 before it is turned into the verdict.
//
// The pass also writes this frame's guide: the colour the next frame compares against, which follows
// this frame where the history was rejected and keeps the history where it was not.
//
// Every stage is a 3x3 filter over the previous one, so the work is tiled through group-shared memory:
// each stage is evaluated over the group plus the apron the stages after it still need, and only the
// two base images are clamped at the frame's edge.

// Each tile's extent across (T_) and down (H_). A row is T_ cells long, so T_ is what indexes it.
static const int R_LOAD = 6;
static const int T_LOAD = GROUP + 12;
static const int H_LOAD = GROUP_Y + 12;
static const int R_MID = 5;
static const int T_MID = GROUP + 10;
static const int H_MID = GROUP_Y + 10;
static const int R_IN = 4;
static const int T_IN = GROUP + 8;
static const int H_IN = GROUP_Y + 8;

// This frame and the reprojected guide, in the compressive space (radius 6). The guide's tile is reused
// twice: once the first-round clamp has read the last of the raw guide it holds the second-round clamped
// history, cell for cell (stage 2b), and once the blur has read that it holds the removed energy. The
// second-round history only ever lived from stage 2b to stage 3, and a tile of its own was the 6.75 KiB that
// kept the sixteen-wide group out of Direct3D 12's 32 KiB.
groupshared float sInput[T_LOAD * H_LOAD * 3];
groupshared float sHistory[T_LOAD * H_LOAD * 3];

// The first-round clamps (radius 5): the history clamped into this frame's range, then this frame
// clamped into the history's, then the blurred second-round history.
groupshared float sMid[T_MID * H_MID * 3];

// The second-round clamped input (radius 4), and the blurred second-round input -- replaced by the median
// of the removed energy once that blur has been consumed.
groupshared float sInClamped[T_IN * H_IN * 3];
groupshared float sBlur[T_IN * H_IN * 3];

// Offsets of a cell, relative to the group's origin, into a tile of a given extent and radius.
#define TILE_INDEX(T, R, q) (((((q).y + (R)) * (T)) + ((q).x + (R))) * 3)
#define TILE_READ(tile, T, R, q) float3(tile[TILE_INDEX(T, R, q)], tile[TILE_INDEX(T, R, q) + 1], tile[TILE_INDEX(T, R, q) + 2])
#define TILE_WRITE(tile, T, R, q, v) \
    { \
        int at_ = TILE_INDEX(T, R, q); \
        float3 v_ = (v); \
        tile[at_] = v_.x; \
        tile[at_ + 1] = v_.y; \
        tile[at_ + 2] = v_.z; \
    }

// The cell a thread handles on one pass over a region of radius r around the group.
int2 RegionCell(uint i, int r)
{
    int extent = GROUP + (2 * r);
    return int2(int(i) % extent, int(i) / extent) - r;
}

uint RegionCount(int r)
{
    return uint((GROUP + (2 * r)) * (GROUP_Y + (2 * r)));
}

// The 3x3 stages walk their region in vertical strips: each thread takes one column of the region and a run
// of rows down it, and slides its 3x3 window one row at a time, so a cell costs the three reads of the row
// that comes into the window rather than all nine. Shared-memory reads were what bound this pass. The strips
// are sized so one pass of the group covers the region: STRIP_COLUMNS(r) threads across, STRIP_TPC(r) strips
// down each column, STRIP_ROWS(r) rows in each.
#define STRIP_COLUMNS(r) (GROUP + (2 * (r)))
#define STRIP_TPC(r) (((GROUP * GROUP_Y) / STRIP_COLUMNS(r)) > 0 ? ((GROUP * GROUP_Y) / STRIP_COLUMNS(r)) : 1)
#define STRIP_ROWS(r) ((GROUP_Y + (2 * (r)) + STRIP_TPC(r) - 1) / STRIP_TPC(r))

static const int S_MID = STRIP_ROWS(R_MID);
static const int S_IN = STRIP_ROWS(R_IN);
static const int S_3 = STRIP_ROWS(3);
static const int S_2 = STRIP_ROWS(2);
static const int S_1 = STRIP_ROWS(1);

// The first cell of this thread's strip in a region of radius r, and how many of its rows lie in the region:
// none for a thread the region has no strip for.
int StripStart(uint lid, int r, int stripRows, out int2 q)
{
    int columns = STRIP_COLUMNS(r);
    int strip = int(lid) / columns;
    q = int2(int(lid) % columns, strip * stripRows) - r;
    return clamp((GROUP_Y + (2 * r)) - (strip * stripRows), 0, stripRows);
}

// Three horizontally adjacent cells: one row of a 3x3 window.
struct Row3
{
    float3 l;
    float3 m;
    float3 r;
};

Row3 MakeRow(float3 l, float3 m, float3 r)
{
    Row3 row;
    row.l = l;
    row.m = m;
    row.r = r;
    return row;
}

#define TILE_ROW(tile, T, R, q) MakeRow(TILE_READ(tile, T, R, (q) + int2(-1, 0)), TILE_READ(tile, T, R, (q)), TILE_READ(tile, T, R, (q) + int2(1, 0)))

float3 WindowMin(Row3 a, Row3 b, Row3 c)
{
    return min(min(min(a.l, a.m), min(a.r, b.l)), min(min(b.m, b.r), min(min(c.l, c.m), c.r)));
}

float3 WindowMax(Row3 a, Row3 b, Row3 c)
{
    return max(max(max(a.l, a.m), max(a.r, b.l)), max(max(b.m, b.r), max(max(c.l, c.m), c.r)));
}

// The window's binomial blur, summed in the order the 3x3 loops always summed it: top row first, left to right.
float3 WindowBlur(Row3 a, Row3 b, Row3 c)
{
    float3 sum = float3(0.0, 0.0, 0.0);
    sum += a.l * Binomial(-1, -1);
    sum += a.m * Binomial(0, -1);
    sum += a.r * Binomial(1, -1);
    sum += b.l * Binomial(-1, 0);
    sum += b.m * Binomial(0, 0);
    sum += b.r * Binomial(1, 0);
    sum += c.l * Binomial(-1, 1);
    sum += c.m * Binomial(0, 1);
    sum += c.r * Binomial(1, 1);
    return sum;
}

// The window's plain sum, in the same order.
float3 WindowSum(Row3 a, Row3 b, Row3 c)
{
    float3 sum = float3(0.0, 0.0, 0.0);
    sum += a.l;
    sum += a.m;
    sum += a.r;
    sum += b.l;
    sum += b.m;
    sum += b.r;
    sum += c.l;
    sum += c.m;
    sum += c.r;
    return sum;
}

// The sum of |raw - clamped| over the window, in the same order.
float3 WindowDifference(Row3 ra, Row3 rb, Row3 rc, Row3 ca, Row3 cb, Row3 cc)
{
    float3 sum = float3(0.0, 0.0, 0.0);
    sum += abs(ra.l - ca.l);
    sum += abs(ra.m - ca.m);
    sum += abs(ra.r - ca.r);
    sum += abs(rb.l - cb.l);
    sum += abs(rb.m - cb.m);
    sum += abs(rb.r - cb.r);
    sum += abs(rc.l - cc.l);
    sum += abs(rc.m - cc.m);
    sum += abs(rc.r - cc.r);
    return sum;
}

// One mutual-clamp stage over a region of radius R: each cell of CENTRE clamped into the 3x3 range of RANGE
// around it, written to OUT. RANGE's tile has extent TR and radius RR; CENTRE's TC and RC; OUT's TO and RO.
#define CLAMP_STAGE(R, S, RANGE, TR, RR, CENTRE, TC, RC, OUT, TO, RO) \
    { \
        int2 q_; \
        int rows_ = StripStart(lid, (R), (S), q_); \
        if (rows_ > 0) \
        { \
            Row3 a_ = TILE_ROW(RANGE, TR, RR, q_ + int2(0, -1)); \
            Row3 b_ = TILE_ROW(RANGE, TR, RR, q_); \
            OPENIGI_UNROLL for (int k_ = 0; k_ < (S); k_++) \
            { \
                if (k_ < rows_) \
                { \
                    int2 c_ = q_ + int2(0, k_); \
                    Row3 n_ = TILE_ROW(RANGE, TR, RR, c_ + int2(0, 1)); \
                    TILE_WRITE(OUT, TO, RO, c_, clamp(TILE_READ(CENTRE, TC, RC, c_), WindowMin(a_, b_, n_), WindowMax(a_, b_, n_))); \
                    a_ = b_; \
                    b_ = n_; \
                } \
            } \
        } \
    }

static const float kQ = 0.5 / 1024.0;

// The binomial weight of a 3x3 offset.
float Binomial(int x, int y)
{
    float wx = x == 0 ? 0.5 : 0.25;
    float wy = y == 0 ? 0.5 : 0.25;
    return wx * wy;
}

// Puts the per-channel smaller of two values in a and the larger in b.
void Order(inout float3 a, inout float3 b)
{
    float3 lo = min(a, b);
    b = max(a, b);
    a = lo;
}

// The exact per-channel median of nine values: a 19-exchange sorting network that orders only as much
// as the middle value needs.
float3 Median9(float3 v[9])
{
    float3 p0 = v[0];
    float3 p1 = v[1];
    float3 p2 = v[2];
    float3 p3 = v[3];
    float3 p4 = v[4];
    float3 p5 = v[5];
    float3 p6 = v[6];
    float3 p7 = v[7];
    float3 p8 = v[8];
    Order(p1, p2);
    Order(p4, p5);
    Order(p7, p8);
    Order(p0, p1);
    Order(p3, p4);
    Order(p6, p7);
    Order(p1, p2);
    Order(p4, p5);
    Order(p7, p8);
    Order(p0, p3);
    Order(p5, p8);
    Order(p4, p7);
    Order(p3, p6);
    Order(p1, p4);
    Order(p2, p5);
    Order(p4, p7);
    Order(p4, p2);
    Order(p6, p4);
    Order(p4, p2);
    return p4;
}

[numthreads(GROUP, GROUP_Y, 1)]
void computeMain(uint3 groupId : SV_GroupID, uint3 localId : SV_GroupThreadID, uint lid : SV_GroupIndex)
{
    int2 size = int2(p.size.xy);
    int2 limit = size - 1;
    int2 origin = int2(groupId.xy) * int2(GROUP, GROUP_Y);
    int2 local = int2(localId.xy);
    int2 px = origin + local;
    float exposure = p.control.x;
    const uint stride = uint(GROUP * GROUP_Y);

    // Stage 0: the two base images, edge-replicated, over the full apron.
    for (uint i = lid; i < RegionCount(R_LOAD); i += stride)
    {
        int2 q = RegionCell(i, R_LOAD);
        int2 t = clamp(origin + q, int2(0, 0), limit);
        float3 x = max(uCurrent.Load(int3(t, 0)).rgb, 0.0) * exposure;
        float3 inputValue = x / (x + 0.17);
        float2 v = uDilatedVelocity.Load(int3(t, 0)).xy;
        float2 prevUv = clamp(((float2(t) + 0.5) * p.size.zw) - v, 0.0, 1.0);
        float3 historyValue = max(uPrevGuide.SampleLevel(uPrevGuideSampler, prevUv, 0.0).rgb, 0.0);
        TILE_WRITE(sInput, T_LOAD, R_LOAD, q, inputValue);
        TILE_WRITE(sHistory, T_LOAD, R_LOAD, q, historyValue);
    }

    GroupMemoryBarrierWithGroupSync();

    // This thread's own two values, kept before either tile is reused.
    float3 inputPx = TILE_READ(sInput, T_LOAD, R_LOAD, local);
    float3 historyPx = TILE_READ(sHistory, T_LOAD, R_LOAD, local);

    // Stage 1a: the history clamped into this frame's 3x3 range.
    CLAMP_STAGE(R_MID, S_MID, sInput, T_LOAD, R_LOAD, sHistory, T_LOAD, R_LOAD, sMid, T_MID, R_MID);

    GroupMemoryBarrierWithGroupSync();

    // Stage 2a: this frame clamped into the range of that clamped history.
    CLAMP_STAGE(R_IN, S_IN, sMid, T_MID, R_MID, sInput, T_LOAD, R_LOAD, sInClamped, T_IN, R_IN);

    GroupMemoryBarrierWithGroupSync();

    // Stage 1b: this frame clamped into the history's 3x3 range (reusing the stage-1a tile).
    CLAMP_STAGE(R_MID, S_MID, sHistory, T_LOAD, R_LOAD, sInput, T_LOAD, R_LOAD, sMid, T_MID, R_MID);

    GroupMemoryBarrierWithGroupSync();

    // Stage 2b: the history clamped into the range of that clamped input, written over the raw guide in
    // its own cell. Safe without another barrier: in this stage a thread reads the guide only at the cell it
    // writes, and the stages that read the guide's neighbours are behind the barrier above.
    CLAMP_STAGE(R_IN, S_IN, sMid, T_MID, R_MID, sHistory, T_LOAD, R_LOAD, sHistory, T_LOAD, R_LOAD);

    GroupMemoryBarrierWithGroupSync();

    // Stage 3: both clamped images blurred, over radius 3.
    {
        int2 q;
        int rows = StripStart(lid, 3, S_3, q);
        if (rows > 0)
        {
            Row3 ia = TILE_ROW(sInClamped, T_IN, R_IN, q + int2(0, -1));
            Row3 ib = TILE_ROW(sInClamped, T_IN, R_IN, q);
            Row3 ha = TILE_ROW(sHistory, T_LOAD, R_LOAD, q + int2(0, -1));
            Row3 hb = TILE_ROW(sHistory, T_LOAD, R_LOAD, q);
            OPENIGI_UNROLL for (int k = 0; k < S_3; k++)
            {
                if (k < rows)
                {
                    int2 c = q + int2(0, k);
                    Row3 inext = TILE_ROW(sInClamped, T_IN, R_IN, c + int2(0, 1));
                    Row3 hnext = TILE_ROW(sHistory, T_LOAD, R_LOAD, c + int2(0, 1));
                    TILE_WRITE(sBlur, T_IN, R_IN, c, WindowBlur(ia, ib, inext));
                    TILE_WRITE(sMid, T_MID, R_MID, c, WindowBlur(ha, hb, hnext));
                    ia = ib;
                    ib = inext;
                    ha = hb;
                    hb = hnext;
                }
            }
        }
    }

    GroupMemoryBarrierWithGroupSync();

    // The disagreement floor at this thread's own pixel, read before the blur tile is reused.
    float3 disagreement;
    {
        float3 lo = float3(1e30, 1e30, 1e30);
        float3 hi = float3(-1e30, -1e30, -1e30);
        OPENIGI_UNROLL for (int y = -1; y <= 1; y++)
        {
            OPENIGI_UNROLL for (int x = -1; x <= 1; x++)
            {
                float3 s = TILE_READ(sInClamped, T_IN, R_IN, local + int2(x, y));
                lo = min(lo, s);
                hi = max(hi, s);
            }
        }

        float3 fi = TILE_READ(sBlur, T_IN, R_IN, local);
        float3 fh = TILE_READ(sMid, T_MID, R_MID, local);
        disagreement = max(abs(fi - fh), ((hi - lo) * 0.25) + (kQ * 0.5));
    }

    // Stage 4: the energy a box around this frame's blurred neighbourhood removes from the blurred
    // history, over radius 2. The guide tile is free now and takes it.
    int2 q4;
    int rows4 = StripStart(lid, 2, S_2, q4);
    Row3 ca = MakeRow(float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0));
    Row3 cb = MakeRow(float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0));
    Row3 ba = MakeRow(float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0));
    Row3 bb = MakeRow(float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0));
    Row3 ra = MakeRow(float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0));
    Row3 rb = MakeRow(float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0), float3(0.0, 0.0, 0.0));
    if (rows4 > 0)
    {
        ca = TILE_ROW(sInClamped, T_IN, R_IN, q4 + int2(0, -1));
        cb = TILE_ROW(sInClamped, T_IN, R_IN, q4);
        ba = TILE_ROW(sBlur, T_IN, R_IN, q4 + int2(0, -1));
        bb = TILE_ROW(sBlur, T_IN, R_IN, q4);
        ra = TILE_ROW(sInput, T_LOAD, R_LOAD, q4 + int2(0, -1));
        rb = TILE_ROW(sInput, T_LOAD, R_LOAD, q4);
    }

    OPENIGI_UNROLL for (int k4 = 0; k4 < S_2; k4++)
    {
        if (k4 >= rows4)
        {
            break;
        }

        int2 q = q4 + int2(0, k4);
        Row3 cn = TILE_ROW(sInClamped, T_IN, R_IN, q + int2(0, 1));
        Row3 bn = TILE_ROW(sBlur, T_IN, R_IN, q + int2(0, 1));
        Row3 rn = TILE_ROW(sInput, T_LOAD, R_LOAD, q + int2(0, 1));
        float3 fh = TILE_READ(sMid, T_MID, R_MID, q);
        float3 inC = cb.m;
        float3 inRaw = rb.m;

        float3 inLo = WindowMin(ca, cb, cn);
        float3 inHi = WindowMax(ca, cb, cn);
        float3 boxLo = WindowMin(ba, bb, bn);
        float3 boxHi = WindowMax(ba, bb, bn);
        float3 sumIn = WindowSum(ca, cb, cn);
        float3 sumDiff = WindowDifference(ra, rb, rn, ca, cb, cn);
        ca = cb;
        cb = cn;
        ba = bb;
        bb = bn;
        ra = rb;
        rb = rn;

        // On a wire too thin to resolve, let the box take in the history's own range as well, since
        // the two frames legitimately disagree there every frame.
        if (p.control.w > 0.0)
        {
            int2 t = clamp(origin + q, int2(0, 0), limit);
            float relax = saturate(uThinGeometry.Load(int3(t, 0)).g * p.control.w);
            if (relax > (1.0 / 127.0))
            {
                float3 hLo = float3(1e30, 1e30, 1e30);
                float3 hHi = float3(-1e30, -1e30, -1e30);
                OPENIGI_UNROLL for (int y = -1; y <= 1; y++)
                {
                    OPENIGI_UNROLL for (int x = -1; x <= 1; x++)
                    {
                        float3 b = TILE_READ(sMid, T_MID, R_MID, q + int2(x, y));
                        hLo = min(hLo, b);
                        hHi = max(hHi, b);
                    }
                }

                boxLo = lerp(boxLo, min(boxLo, hLo), relax);
                boxHi = lerp(boxHi, max(boxHi, hHi), relax);
            }
        }

        // Slack for the box: how much the centre stands out from its neighbourhood, so a lone
        // feature the box cannot represent is not counted as removed energy.
        float3 inSize = inHi - inLo;
        float3 lapIn = abs(((9.0 * inC) - sumIn) / 8.0);
        float3 lapDiff = abs(((9.0 * abs(inRaw - inC)) - sumDiff) / 8.0);
        float3 err = max(kQ, min(lapDiff, lapIn));
        err = max(err, inSize / 16.0);
        err += kQ;

        float3 removed = abs(clamp(fh, boxLo - err, boxHi + err) - fh);
        TILE_WRITE(sHistory, T_LOAD, R_LOAD, q, removed);
    }

    GroupMemoryBarrierWithGroupSync();

    // Stage 5: the removed energy median-filtered, over radius 1, into the blur tile.
    for (uint i = lid; i < RegionCount(1); i += stride)
    {
        int2 q = RegionCell(i, 1);
        float3 values[9];
        OPENIGI_UNROLL for (int y = -1; y <= 1; y++)
        {
            OPENIGI_UNROLL for (int x = -1; x <= 1; x++)
            {
                values[((y + 1) * 3) + (x + 1)] = TILE_READ(sHistory, T_LOAD, R_LOAD, q + int2(x, y));
            }
        }

        TILE_WRITE(sBlur, T_IN, R_IN, q, Median9(values));
    }

    GroupMemoryBarrierWithGroupSync();

    if (px.x >= size.x || px.y >= size.y)
    {
        return;
    }

    float3 energy = float3(0.0, 0.0, 0.0);
    OPENIGI_UNROLL for (int y = -1; y <= 1; y++)
    {
        OPENIGI_UNROLL for (int x = -1; x <= 1; x++)
        {
            energy = max(energy, TILE_READ(sBlur, T_IN, R_IN, local + int2(x, y)));
        }
    }

    float3 factor = saturate(1.0 - (energy / max(disagreement, 1e-6)));
    float rejection = min(factor.x, min(factor.y, factor.z));
    uRejection.Store(px, float4(rejection, 0.0, 0.0, 0.0));

    // The guide follows this frame wherever the history was rejected, by parallax or by shading.
    float parallax = 1.0;
    if (p.control.z > 0.5)
    {
        float2 uv = (float2(px) + 0.5) * p.size.zw;
        parallax = uParallaxRejection.SampleLevel(uParallaxRejectionSampler, uv, 0.0).r;
    }

    float total = parallax < 0.5 ? 1.0 : saturate(1.0 - (4.0 * rejection));
    float blend = max(p.control.y, max(1.0 - rejection, total));
    uGuide.Store(px, float4(lerp(historyPx, inputPx, blend), 1.0));
}
