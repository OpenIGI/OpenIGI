using OpenIGI.Core.Numerics;
using OpenIGI.Formats.World;
using OpenIGI.Import.Igi1;
using OpenIGI.Import.Procedural;
using OpenIGI.Import.Scene;
using Xunit;

namespace OpenIGI.Import.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void A_generated_building_packs_into_models_the_game_reads_back()
    {
        ShapeBuilder shape = Architecture.Building(new ShapeBuilder("house"), new BuildingSpec(10, 8, 2));
        ImportedScene scene = shape.Build();
        scene.Props.Add(new ImportedProp(0, Vector3d.Zero, Matrix3f.Identity));

        Igi1ModelPacker packer = new Igi1ModelPacker(scene, new Igi1WorldFrame(Vector3d.Zero), Igi1SurfaceMaterials.Retail, new Igi1ImportOptions(), propPrefix: "ga001_").Pack();

        Assert.NotEmpty(packer.Models);
        Assert.All(packer.Models, m => Assert.StartsWith("ga001_", m.Name, StringComparison.Ordinal));
        int triangles = packer.Models.Sum(m => MefModel.Read(MefWriter.Write(m.Source)).Triangles().Count());
        Assert.True(triangles >= shape.Triangles / 2, $"{triangles} triangles read back of {shape.Triangles} built.");

        // Two storeys of 3.2 m and a 1 m parapet: the shape stands 7.4 m tall on its origin.
        (Vector3d min, Vector3d max) = scene.Bounds();
        Assert.Equal(-0.05, min.Z, 3);
        Assert.Equal(7.4, max.Z, 3);
        Assert.Equal(10, max.X - min.X, 3);
    }
}
