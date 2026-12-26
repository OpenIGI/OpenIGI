using OpenIGI.Presentation.Igi1.World;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

public sealed class WeaponModelTests
{
    [Fact]
    public void ReadsPartsInLocalCoordinates()
    {
        using var reader = Triangle();
        var parts = WeaponModel.ReadParts(reader, ["body"]);
        Assert.Equal(1, parts["body"].TriangleCount);
        Assert.Equal(1f, parts["body"].Vertices[1].Position.X);
        Assert.Equal(0.25f, parts["body"].Vertices[2].DiffuseV);
    }

    [Fact]
    public void RejectsMismatchedAttachments()
    {
        using var reader = Triangle();
        Assert.Throws<InvalidDataException>(() => WeaponModel.ReadParts(reader, ["magazine"]));
    }

    [Theory]
    [InlineData(3, 0f)]
    [InlineData(2, float.NaN)]
    [InlineData(2, float.PositiveInfinity)]
    public void RejectsInvalidGeometry(int last, float position)
    {
        using var reader = Triangle(last, position);
        Assert.Throws<InvalidDataException>(() => WeaponModel.ReadParts(reader, ["body"]));
    }

    private static BinaryReader Triangle(int last = 2, float position = 0f)
    {
        using var bytes = new MemoryStream();
        using var output = new BinaryWriter(bytes);
        output.Write("OVM1"u8);
        output.Write(1);
        output.Write("body");
        output.Write(3);
        output.Write(3);
        for (int i = 0; i < 3; i++)
        {
            output.Write(i == 1 ? 1f : position);
            output.Write(i == 2 ? 1f : 0f);
            output.Write(0f);
            output.Write(0f);
            output.Write(0f);
            output.Write(1f);
            output.Write(0f);
            output.Write(0.25f);
        }

        output.Write((ushort)0);
        output.Write((ushort)1);
        output.Write((ushort)last);
        return new BinaryReader(new MemoryStream(bytes.ToArray()));
    }
}
