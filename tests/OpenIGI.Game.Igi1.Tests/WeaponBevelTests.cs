using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Igi1.World;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

public sealed class WeaponBevelTests
{
    [Fact]
    public void HardEdgeAcrossUvSeamKeepsWindingAndTextureRegistration()
    {
        MeshGeometry original = Corner(new Vector3f(0, 0, 1));
        MeshGeometry mesh = WeaponBevels.Build(original);
        Assert.Equal(14, mesh.TriangleCount);
        Assert.Equal(2, original.TriangleCount);
        for (int s = 0; s < 2; s++)
        {
            MeshSubset subset = mesh.Subsets[s];
            Assert.Equal(s * 21, subset.IndexOffset);
            Assert.Equal(21, subset.IndexCount);
            Assert.Equal(10 + s, subset.MaterialSlot);
            float area = 0;
            for (int i = subset.IndexOffset; i < subset.IndexOffset + 21; i += 3)
            {
                Vertex3D a = mesh.Vertices[mesh.Indices[i]];
                Vector3f b = mesh.Vertices[mesh.Indices[i + 1]].Position;
                Vector3f c = mesh.Vertices[mesh.Indices[i + 2]].Position;
                Vector3f cross = Vector3f.Cross(b - a.Position, c - a.Position);
                Assert.True(Vector3f.Dot(cross, original.Vertices[s * 3].Normal) > 0);
                area += cross.Length;
                Assert.Equal(a.Position.X + s, a.DiffuseU, 5);
                Assert.Equal(a.Position.Y + a.Position.Z, a.DiffuseV, 5);
            }

            Assert.Equal(1f, area, 5);
        }

        Assert.Contains(mesh.Vertices, v => v.Normal.Y > 0.7f && v.Normal.Z > 0.7f);
    }

    [Fact]
    public void CoplanarAndOpenEdgesKeepOriginalGeometry()
    {
        MeshGeometry mesh = Corner(new Vector3f(0, -1, 0));
        Assert.Same(mesh, WeaponBevels.Build(mesh));
    }

    private static MeshGeometry Corner(Vector3f end)
    {
        Vector3f x = new(1, 0, 0), y = new(0, 1, 0), z = new(0, 0, 1);
        Vector3f n = Vector3f.Cross(end, x);
        return new MeshGeometry(
            [new(Vector3f.Zero, z, 0, 0), new(x, z, 1, 0), new(y, z, 0, 1),
             new(x, n, 2, 0), new(Vector3f.Zero, n, 1, 0), new(end, n, 1, end.Y + end.Z)],
            [0, 1, 2, 3, 4, 5], [new(0, 3, 10, -1), new(3, 3, 11, -1)]);
    }
}
