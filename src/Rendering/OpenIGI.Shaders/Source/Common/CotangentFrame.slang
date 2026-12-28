/// A tangent frame recovered from the screen-space derivatives of the position and the texture
/// coordinate, rather than from tangents the mesh does not carry [Mikkelsen 2010].
///
/// This game's models were authored before tangent frames were something anyone stored, so deriving
/// one is the only way a tangent-space map can be applied to them at all. The frame is returned as
/// its three axes rather than as a matrix, because a matrix constructor fills columns in GLSL and
/// rows in Slang and the GLSL this replaces multiplied by columns.
struct SurfaceDerivatives
{
    float3 dPositionX;
    float3 dPositionY;
    float2 dUvX;
    float2 dUvY;
};

SurfaceDerivatives SurfaceGradients(float3 position, float2 uv)
{
    SurfaceDerivatives gradients;
    gradients.dPositionX = ddx(position);
    gradients.dPositionY = ddy(position);
    gradients.dUvX = ddx(uv);
    gradients.dUvY = ddy(uv);
    return gradients;
}

void CotangentFrame(
    float3 normal,
    SurfaceDerivatives gradients,
    out float3 tangentAxis,
    out float3 bitangentAxis)
{
    float3 dPositionX = gradients.dPositionX;
    float3 dPositionY = gradients.dPositionY;
    float2 dUvX = gradients.dUvX;
    float2 dUvY = gradients.dUvY;

    float3 crossY = cross(dPositionY, normal);
    float3 crossX = cross(normal, dPositionX);
    float3 tangent = (crossY * dUvX.x) + (crossX * dUvY.x);
    float3 bitangent = (crossY * dUvX.y) + (crossX * dUvY.y);

    // A degenerate UV layout -- a collapsed triangle, or geometry with no meaningful mapping -- gives
    // both axes zero length, and normalising that is a NaN which propagates through the whole
    // G-buffer. The reciprocal square root of the LARGER axis scales both, so the frame stays
    // orthogonal, and the max keeps it finite.
    float scale = rsqrt(max(max(dot(tangent, tangent), dot(bitangent, bitangent)), 1e-8));
    tangentAxis = tangent * scale;
    bitangentAxis = bitangent * scale;
}

void CotangentFrame(
    float3 normal,
    float3 position,
    float2 uv,
    out float3 tangentAxis,
    out float3 bitangentAxis)
{
    CotangentFrame(normal, SurfaceGradients(position, uv), tangentAxis, bitangentAxis);
}
