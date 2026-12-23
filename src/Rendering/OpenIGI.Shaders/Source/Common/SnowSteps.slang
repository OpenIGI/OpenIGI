// Snow buries what stands lower than it lies deep: the lip where one slab of a yard meets the next, a kerb, the
// foot of a wall or a post. The cover is settled per pixel from which way a surface faces, so on its own a
// step face a few centimetres tall stays bare and draws a dark line across a snowfield that ought to have
// swallowed it.
//
// So a face turned from the sky looks outwards, the way it faces, for the ground in front of it, through the
// depth already drawn for the frame: if that ground is below the face and the snow on it stands higher than
// the point being shaded, the point is under the snow. A step lower than the snow is gone; a wall keeps a
// drift against its foot as deep as the snow and no more.
//
// Include after the Gi block, ViewPositionOf, and the uBaseColour, uNormal and uDepth bindings.

#ifndef OPENIGI_SNOW_STEPS_INCLUDED
#define OPENIGI_SNOW_STEPS_INCLUDED

// How much of a point the snow on the ground in front of it buries, nought to one.
float SnowStepBuried(float3 relative, float3 normal, float depth)
{
    if (depth <= 0.005 || normal.z > 0.7 || normal.z < -0.15)
    {
        return 0.0;
    }

    // A face turned to the ground has nothing in front of it for the snow to lie on.
    float across = length(normal.xy);
    if (across < 0.35)
    {
        return 0.0;
    }

    float2 outwards = normal.xy / across;
    uint width;
    uint height;
    uBaseColour.GetDimensions(width, height);
    float3x3 toView = transpose((float3x3)gi.viewToWorld);

    float ground = -1.0e30;
    float span = max(depth, 0.04);
    [unroll]
    for (int i = 1; i <= 4; i++)
    {
        float reach = span * 0.75 * float(i);
        float3 view = mul(toView, relative + float3(outwards * reach, 0.0));
        if (view.z <= gi.unproject.z)
        {
            continue;
        }

        float2 uv = (float2(view.x * gi.unproject.x, -view.y * gi.unproject.y) / view.z) * 0.5 + 0.5;
        if (any(uv <= 0.0) || any(uv >= 1.0))
        {
            continue;
        }

        int2 pixel = int2(uv * float2(width, height));
        float2 centre = (float2(pixel) + 0.5) / float2(width, height);
        float3 hit = mul(gi.viewToWorld, float4(ViewPositionOf(centre, uDepth.Load(int3(pixel, 0))), 1.0)).xyz;
        float3 hitNormal = DecodeGBufferNormal(uNormal.Load(int3(pixel, 0)));

        // Ground, below the point, and in front of it rather than across the yard behind something nearer.
        if (hitNormal.z > 0.7 && dot(hit.xy - relative.xy, outwards) > 0.0 && hit.z <= relative.z + 0.005 && length(hit.xy - relative.xy) < (reach * 2.0) + 0.05)
        {
            ground = max(ground, hit.z);
        }
    }

    // Softened over a fraction of the depth, so the line where the drift meets the face is not a hard step.
    return saturate((ground + depth - relative.z) / max(depth * 0.3, 0.005));
}

#endif
