using System.Runtime.InteropServices;
using System.Security.Cryptography;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Igi1;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

public sealed class PlayerSkinTests
{
    private static MeshGeometry Source() => new(new Vertex3D[3], [0, 1, 2], [new MeshSubset(0, 3, 5, 0, 3)]);

    private static byte[] Encode(MeshGeometry mesh, float amount = .5f, byte[]? scales = null)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        writer.Write(scales is null ? "PSK1"u8 : "PSK2"u8);
        writer.Write(SHA256.HashData(MemoryMarshal.AsBytes(mesh.Indices.AsSpan())));
        writer.Write(4);
        writer.Write(5);
        writer.Write(4);
        if (scales is not null)
        {
            writer.Write(scales.Length);
        }

        for (ushort i = 0; i < 3; i++)
        {
            writer.Write(0f);
            writer.Write((byte)1);
            writer.Write(i);
            writer.Write(1f);
        }

        writer.Write(.001f);
        writer.Write((byte)2);
        writer.Write((ushort)0);
        writer.Write(.5f);
        writer.Write((ushort)1);
        writer.Write(amount);

        for (ushort i = 0; i < 5; i++)
        {
            writer.Write((ushort)Math.Min((int)i, 3));
            writer.Write(i * .25f);
            writer.Write(0f);
        }

        if (scales is not null)
        {
            writer.Write(scales);
        }

        ushort[] triangles = [0, 3, 2, 4, 1, 2, 0, 3, 2, 4, 1, 2];
        writer.Write(MemoryMarshal.AsBytes(triangles.AsSpan()));
        return buffer.ToArray();
    }

    [Fact]
    public void WeldedSeamFollowsPoseAndKeepsSubset()
    {
        var mesh = Source();
        var skin = PlayerSkin.Read(Encode(mesh), mesh);
        Assert.Equal(new MeshSubset(0, 12, 5, 0, 12), Assert.Single(skin.Geometry.Subsets));
        mesh.Vertices[1] = new Vertex3D(Vector3f.UnitX, default, 0, 0, 0, 0);
        mesh.Vertices[2] = new Vertex3D(Vector3f.UnitY, default, 0, 0, 0, 0);
        var first = skin.Apply(mesh.Vertices);
        Assert.Equal(new Vector3f(.5f, 0, .001f), first[3].Position);
        Assert.Equal(first[3].Position, first[4].Position);
        Assert.NotEqual(first[3], first[4]);
        mesh.Vertices[1] = new Vertex3D(Vector3f.UnitZ, default, 0, 0, 0, 0);
        var second = skin.Apply(mesh.Vertices);
        Assert.Same(first, second);
        Assert.Equal(new Vector3f(-.001f, 0, .5f), second[4].Position);
    }

    [Fact]
    public void OriginalSubsetKeepsEveryAnimatedVertexChannel()
    {
        var mesh = new MeshGeometry(new Vertex3D[3], [0, 1, 2, 2, 1, 0],
            [new MeshSubset(0, 3, 5, 0), new MeshSubset(3, 3, 8, 0, 3)]);
        var skin = PlayerSkin.Read(Encode(mesh, scales: [4, 1]), mesh);
        Assert.Equal(new MeshSubset(12, 3, 8, 0, 3), skin.Geometry.Subsets[1]);
        foreach (var normal in new[] { Vector3f.UnitX, Vector3f.UnitY })
        {
            mesh.Vertices[2] = new Vertex3D(Vector3f.UnitZ, normal, .2f, .8f, .3f, .6f);
            var posed = skin.Apply(mesh.Vertices);
            for (int i = 0; i < 3; i++)
            {
                Assert.Equal(mesh.Vertices[2 - i], posed[skin.Geometry.Indices[12 + i]]);
            }
        }

        Assert.Throws<InvalidDataException>(() => PlayerSkin.Read(Encode(mesh, scales: [4, 2]), mesh));
        Assert.Throws<InvalidDataException>(() => PlayerSkin.Read(Encode(mesh, scales: [4]), mesh));
    }

    [Fact]
    public void RejectsMismatchedRigAndMalformedWeights()
    {
        var mesh = Source();
        byte[] valid = Encode(mesh);
        Assert.Throws<InvalidDataException>(() => PlayerSkin.Read(Encode(mesh, float.NaN), mesh));
        Assert.Throws<InvalidDataException>(() => PlayerSkin.Read(Encode(mesh, .2f), mesh));
        Assert.Throws<EndOfStreamException>(() => PlayerSkin.Read(valid.AsSpan()[..^1], mesh));
        mesh.Indices[1] = 2;
        Assert.Throws<InvalidDataException>(() => PlayerSkin.Read(valid, mesh));
    }
}
