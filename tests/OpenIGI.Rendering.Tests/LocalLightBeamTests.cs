using OpenIGI.Core.Numerics;
using OpenIGI.Rendering;
using Xunit;

namespace OpenIGI.Rendering.Tests;

/// <summary>A local light that shines in a cone: the width of its beam carried in the length of its facing.</summary>
/// <remarks>
/// The shaders' lamp cone (<c>Common/LampIrradiance.slang</c>, <c>Fog/FogScatter.slang</c>) takes a facing a unit and a half long or
/// more for a beam's, and its length less one for the cosine of the beam's half angle; a fixture's facing is never longer than a unit.
/// </remarks>
public sealed class LocalLightBeamTests
{
    // The length from which the shaders take a facing for a beam's.
    private const float BeamLength = 1.5f;

    [Theory]
    [InlineData(5f)]
    [InlineData(15f)]
    [InlineData(45f)]
    [InlineData(60f)]
    public void A_beams_facing_points_as_it_was_given_and_is_long_by_the_cosine_of_its_half_angle(float degrees)
    {
        Vector3f axis = new(0.6f, 0f, -0.8f);

        Vector3f facing = DeferredLocalLight.Beam(axis, degrees);

        float length = facing.Length;
        Assert.Equal(1f + MathF.Cos(degrees * MathF.PI / 180f), length, 4);
        Assert.True(length >= BeamLength, $"a {degrees} degree beam is {length} long: the shaders would take it for a fitting");
        Assert.Equal(axis.X, facing.X / length, 4);
        Assert.Equal(axis.Z, facing.Z / length, 4);
    }

    [Fact]
    public void A_beam_asked_wider_than_the_widest_is_the_widest()
    {
        Vector3f axis = new(0f, 0f, -1f);

        Assert.Equal(DeferredLocalLight.Beam(axis, DeferredLocalLight.WidestBeamDegrees), DeferredLocalLight.Beam(axis, 85f));
    }

    [Fact]
    public void A_beams_facing_rides_the_lamp_block_whole()
    {
        Vector3f facing = DeferredLocalLight.Beam(new Vector3f(0f, 0f, -1f), 15f);
        float[] block = new float[DeferredLampBlock.Floats];

        DeferredLampBlock.Write(block, default, [new DeferredLocalLight(new Vector3f(1f, 2f, 3f), 24f, Vector3f.One, 14f, facing, 0.03f)]);

        Assert.Equal(facing.Z, block[DeferredLampBlock.DirectionOffset + 2]);
        Assert.Equal(0.03f, block[DeferredLampBlock.DirectionOffset + 3]);
    }
}
