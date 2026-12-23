// The tracks pressed into the lying snow: boots, bodies and wheels, read from a height map of the ground around
// the eye and shaded into the cover wherever it lies. Include after the Gi block and the uSnowPrints binding.
//
// Nothing is drawn for them. Where the cover lies on level ground, the view ray is followed down into the map
// until it meets the floor of whatever was pressed there -- so a print is seen into, its near wall hiding part
// of its floor -- and the floor it meets lends the surface its slope, a darkening in the hollow, and the sun's
// shadow cast across it by the print's own rim. The undisturbed cover reads as height nought, so away from a
// print nothing changes, and there is no edge anywhere but the edge of the print itself.
//
// A texel holds the snow's height against the undisturbed cover in metres, the height of the surface it was
// pressed into (against gi.snow1.y, in two halves, coarse and fine), and whether anything was written: a print counts only on a
// surface at the height it was made, so the deck of a bridge does not show the prints on the road under it.

static const float kTrackDeepest = 0.14;

// The deepest the shading draws a print (SnowPrints.ShadedDeepestMetres). A print deeper than this, in snow built as
// a surface of its own, has the rest of its depth pressed into that surface (SnowLayerTile): the shading draws the top
// of it, the surface the depth below, and neither draws the other's share. Near the eye the surface takes the whole
// print, rims and all, and the shading draws none of its shape.
static const float kTrackShadedDeepest = 0.12;

// How wide the band inside the edge of the surface's whole-print square is over which it takes the print over from
// the shading (SnowLayerTile.WholePrintFadeMetres).
static const float kTrackWholeFade = 2.0;

// Which share of the map is read: how deep a print may go (metres), and whether its raised rims count (1) or not (0).
typedef float2 TrackShare;

TrackShare TrackAll()
{
    return TrackShare(100.0, 1.0);
}
// Enough steps that one never crosses more than a cell or two even at a grazing look, and the floor found
// between two of them is closed on by halving, so a print's wall is a line and not a stair.
static const int kTrackSteps = 24;
static const int kTrackRefinements = 5;

struct SnowTrackShade
{
    float3 normal;
    float hollow;
    float sun;
};

// How much a texel pressed into a surface at one height counts at a point at another, nought to one. Where the
// snow is only shaded, a print counts on the surface it was made on and not on a deck or a floor above or below
// it. Where it is built as a surface of its own, the point shaded stands anywhere from that surface up to the
// top of the snow on it, so the band reaches up by the snow's depth.
float SnowTrackGate(float surface, float z)
{
    float above = z - surface;
    float reach = gi.snow4.x > 0.0 ? gi.snow0.y + 0.1 : 0.0;
    float off = above < 0.0 ? -above : max(above - reach, 0.0);
    return saturate(2.0 - (off * 2.5));
}

// One texel of the map, by world cell; nought outside the window or where nothing was written.
float4 SnowTrackTexel(int2 cell)
{
    int size = int(gi.snow2.w);
    int2 local = cell - int2(gi.snow2.xy);
    if (any(local < 0) || any(local >= size))
    {
        return float4(0.0, 0.0, 0.0, 0.0);
    }

    int2 at = ((cell % size) + size) % size;
    return uSnowPrints.Load(int3(at, 0));
}

// The snow's height against the cover at a world point, blended from the four cells round it, counting only
// cells pressed into a surface near this one's height.
float SnowTrackHeight(float2 world, float z, TrackShare share)
{
    float2 g = world / gi.snow2.z - 0.5;
    int2 c = int2(floor(g));
    float2 f = g - float2(c);

    float4 a = SnowTrackTexel(c);
    float4 b = SnowTrackTexel(c + int2(1, 0));
    float4 d = SnowTrackTexel(c + int2(0, 1));
    float4 e = SnowTrackTexel(c + int2(1, 1));

    float4 heights = float4(a.r, b.r, d.r, e.r);
    float4 surfaces = float4(a.g, b.g, d.g, e.g) * 8.0 + float4(a.b, b.b, d.b, e.b) + gi.snow1.y;
    float4 written = float4(a.a, b.a, d.a, e.a);
    float4 here = written * float4(
        SnowTrackGate(surfaces.x, z), SnowTrackGate(surfaces.y, z), SnowTrackGate(surfaces.z, z), SnowTrackGate(surfaces.w, z));
    heights = clamp(heights, -share.x, 1000.0 * share.y) * here;

    return lerp(lerp(heights.x, heights.y, f.x), lerp(heights.z, heights.w, f.x), f.y);
}

// The snow's height at a world point drawn smooth through the sixteen cells round it -- a cubic spline, so
// neither the height nor its slope breaks at a cell's edge -- and that slope, as the rise per metre east and
// north. The bilinear blend above is cheap enough to march with, but its slope is flat across each cell and
// jumps at the next, which shaded every print as a cluster of facets a cell wide.
float SnowTrackSmooth(float2 world, float z, TrackShare share, out float2 slope)
{
    float2 g = world / gi.snow2.z - 0.5;
    int2 c = int2(floor(g));
    float2 f = g - float2(c);
    float2 r = 1.0 - f;

    float4 wx = float4(r.x * r.x * r.x, (3.0 * f.x * f.x * f.x) - (6.0 * f.x * f.x) + 4.0,
        (-3.0 * f.x * f.x * f.x) + (3.0 * f.x * f.x) + (3.0 * f.x) + 1.0, f.x * f.x * f.x) / 6.0;
    float4 wy = float4(r.y * r.y * r.y, (3.0 * f.y * f.y * f.y) - (6.0 * f.y * f.y) + 4.0,
        (-3.0 * f.y * f.y * f.y) + (3.0 * f.y * f.y) + (3.0 * f.y) + 1.0, f.y * f.y * f.y) / 6.0;
    float4 dx = float4(-0.5 * r.x * r.x, (1.5 * f.x * f.x) - (2.0 * f.x), (-1.5 * f.x * f.x) + f.x + 0.5, 0.5 * f.x * f.x);
    float4 dy = float4(-0.5 * r.y * r.y, (1.5 * f.y * f.y) - (2.0 * f.y), (-1.5 * f.y * f.y) + f.y + 0.5, 0.5 * f.y * f.y);

    float h = 0.0;
    float2 rise = float2(0.0, 0.0);
    [unroll]
    for (int j = 0; j < 4; j++)
    {
        float4 row;
        [unroll]
        for (int i = 0; i < 4; i++)
        {
            float4 t = SnowTrackTexel(c + int2(i - 1, j - 1));
            float surface = (t.g * 8.0) + t.b + gi.snow1.y;
            row[i] = clamp(t.r, -share.x, 1000.0 * share.y) * t.a * SnowTrackGate(surface, z);
        }

        h += dot(wx, row) * wy[j];
        rise.x += dot(dx, row) * wy[j];
        rise.y += dot(wx, row) * dy[j];
    }

    slope = rise / gi.snow2.z;
    return h;
}

// How the tracks change a covered point: the slope of the floor the eye sees, how deep in a hollow it is (0 to
// 1), and how much of the sun reaches it past the print's own walls (0 to 1).
SnowTrackShade SnowTracks(float3 relative, float3 normal, float cover, float3 toSun)
{
    SnowTrackShade shade;
    shade.normal = normal;
    shade.hollow = 0.0;
    shade.sun = 1.0;

    if (gi.snow2.w <= 0.0 || cover <= 0.01 || normal.z < 0.6)
    {
        return shade;
    }

    float3 world = relative + gi.camera.xyz;
    float cell = gi.snow2.z;
    float2 local = world.xy / cell - gi.snow2.xy;
    if (any(local < -2.0) || any(local > gi.snow2.w + 2.0))
    {
        return shade;
    }

    // What the shading draws of the prints. Where the snow is only shaded, all of it but what is deeper than it can
    // look. Where it is built, never the rims (the surface stands them up), and towards the eye less and less of the
    // hollow, until in the square the surface takes the whole print the shading draws none of it.
    bool built = gi.snow4.x > 0.0;
    float2 fromWhole = abs(world.xy - gi.snow4.yz);
    float whole = built ? saturate((gi.snow4.w - max(fromWhole.x, fromWhole.y)) / kTrackWholeFade) : 0.0;
    TrackShare shaded = TrackShare(kTrackShadedDeepest * (1.0 - whole), built ? 0.0 : 1.0);

    // Down into the print along the view: the march goes no further across than the deepest print could
    // hide, so at a grazing look it gives up rather than wandering off across the field.
    float2 at = world.xy;
    float h = whole >= 1.0 ? 0.0 : SnowTrackHeight(at, world.z, shaded);
    if (h < -0.002)
    {
        float3 ray = normalize(relative);
        float sink = max(-ray.z, 0.25);
        float2 across = ray.xy / sink;
        float stepDepth = kTrackDeepest / float(kTrackSteps);
        float depth = 0.0;
        float lastGap = -h;
        [loop]
        for (int i = 0; i < kTrackSteps; i++)
        {
            float2 next = at + across * stepDepth;
            float nextDepth = depth + stepDepth;
            float nextH = SnowTrackHeight(next, world.z, shaded);
            float gap = -nextH - nextDepth;
            if (gap <= 0.0)
            {
                // Met the floor between the two steps: halve the step round it, then settle where the gap closes.
                float2 above = at;
                float aboveDepth = depth;
                [unroll]
                for (int k = 0; k < kTrackRefinements; k++)
                {
                    float2 middle = (above + next) * 0.5;
                    float middleDepth = (aboveDepth + nextDepth) * 0.5;
                    float middleGap = -SnowTrackHeight(middle, world.z, shaded) - middleDepth;
                    if (middleGap > 0.0)
                    {
                        above = middle;
                        aboveDepth = middleDepth;
                        lastGap = middleGap;
                    }
                    else
                    {
                        next = middle;
                        nextDepth = middleDepth;
                        gap = middleGap;
                    }
                }

                float t = lastGap / max(lastGap - gap, 1e-5);
                at = lerp(above, next, t);
                break;
            }

            at = next;
            depth = nextDepth;
            lastGap = gap;
        }
    }

    // The slope of the shading's own share. Where the surface takes the whole print it is shaded by its own shape
    // and nothing is laid over it: the track map's cells, a sixth the size of the surface's own, drew every edge
    // of a trench as a stair of them.
    float2 slope = float2(0.0, 0.0);
    if (whole < 1.0)
    {
        SnowTrackSmooth(at, world.z, shaded, slope);
    }
    float2 unused;
    h = SnowTrackSmooth(at, world.z, TrackAll(), unused);

    if (all(abs(slope) < 1e-4) && abs(h) < 1e-4)
    {
        return shade;
    }

    shade.normal = normalize(lerp(normal, normalize(normal + float3(-slope, 0.0)), cover));
    shade.hollow = saturate(-h / max(0.1, gi.snow0.y * 0.6)) * cover;

    // The sun past the print's own walls: a short march from the floor towards it, softened over a centimetre
    // so the shadow's edge is not a stair of cells.
    // Not where the surface takes the whole print: there its own walls cast the sun's shadow, traced.
    if (toSun.z > 0.02 && h < -0.004 && whole < 1.0)
    {
        float2 towards = toSun.xy / max(length(toSun.xy), 1e-4);
        float rise = toSun.z / max(length(toSun.xy), 1e-4);
        float lit = 1.0;

        // Strides long enough to reach out of a trench as deep as the snow, not only a boot's hollow.
        float stride = max(cell * 1.5, -h * 0.35);
        [loop]
        for (int i = 1; i <= 6; i++)
        {
            float run = float(i) * stride;
            float wall = SnowTrackHeight(at + towards * run, world.z, TrackAll());
            float ray = h + rise * run;
            lit = min(lit, saturate((ray - wall) / (0.01 + (run * 0.04)) + 0.5));
        }

        // Snow is never black in its own shade: the sunlit wall opposite throws light back into the hollow and
        // the light the sun sends into the snow comes out again through the shaded side.
        shade.sun = lerp(1.0, lerp(0.5, 1.0, lit), cover * (1.0 - whole));
    }

    return shade;
}
