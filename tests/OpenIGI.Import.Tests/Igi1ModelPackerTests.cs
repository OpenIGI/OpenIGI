using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.World;
using OpenIGI.Import.Igi1;
using OpenIGI.Import.Scene;
using Xunit;

namespace OpenIGI.Import.Tests;

public sealed class Igi1ModelPackerTests
{
    private static readonly Igi1WorldFrame Frame = new(new Vector3d(1_000_000, -2_000_000, 50_000_000));

    [Fact]
    public void A_map_lands_unmirrored_where_its_frame_puts_it()
    {
        ImportedScene scene = SceneFixtures.LYard();
        Igi1ModelPacker packer = Pack(scene);

        // Every drawn corner, placed: the long arm's far end (20, 4, 0) must be there, and its mirror (-20, 4) or a quarter
        // turn of it (-4, 20) must not.
        List<Vector3d> placed = [.. Placed(packer)];
        Vector3d far = Frame.ToUnits(new Vector3d(20, 4, 0));
        Assert.Contains(placed, p => Vector3d.Distance(p, far) < 1);
        Assert.DoesNotContain(placed, p => Vector3d.Distance(p, Frame.ToUnits(new Vector3d(-20, 4, 0))) < 1);
        Assert.DoesNotContain(placed, p => Vector3d.Distance(p, Frame.ToUnits(new Vector3d(-4, 20, 0))) < 1);
    }

    [Fact]
    public void Drawn_faces_are_stored_against_their_normals_as_the_shipped_models_are()
    {
        Igi1ModelPacker packer = Pack(SceneFixtures.LYard());

        int checkedFaces = 0;
        foreach (Igi1PackedModel model in packer.Models)
        {
            MefModel read = MefModel.Read(MefWriter.Write(model.Source));
            foreach ((int a, int b, int c) in read.Triangles())
            {
                Vector3f pa = read.Vertices[a].Position, pb = read.Vertices[b].Position, pc = read.Vertices[c].Position;
                Vector3f normal = read.Vertices[a].Normal;
                Assert.True(Vector3f.Dot(Vector3f.Cross(pb - pa, pc - pa), normal) < 0);
                checkedFaces++;
            }
        }

        Assert.Equal(6, checkedFaces);
    }

    [Fact]
    public void A_player_clip_stops_bodies_and_lets_rounds_through()
    {
        Igi1ModelPacker packer = Pack(SceneFixtures.LYard());

        int solid = 0, bodies = 0;
        foreach (Igi1PackedModel model in packer.Models)
        {
            IlffContainer container = IlffContainer.Read(MefWriter.Write(model.Source));
            solid += MefCollisionMesh.TryRead(container, 0, out MefCollisionMesh? rounds) ? rounds!.Faces.Length : 0;
            bodies += MefCollisionMesh.TryRead(container, 1, out MefCollisionMesh? feet) ? feet!.Faces.Length : 0;
        }

        // Six solid faces (floor and wall), and the clip on the bodies' level alone.
        Assert.Equal(6, solid);
        Assert.Equal(7, bodies);
    }

    [Fact]
    public void Surfaces_are_built_as_the_game_materials_they_are()
    {
        Igi1ModelPacker packer = Pack(SceneFixtures.LYard());

        HashSet<int> rows = [];
        foreach (Igi1PackedModel model in packer.Models)
        {
            if (MefCollisionMesh.TryRead(IlffContainer.Read(MefWriter.Write(model.Source)), 0, out MefCollisionMesh? mesh))
            {
                foreach (MefCollisionFace face in mesh!.Faces)
                {
                    rows.Add(mesh.GlobalMaterial(face.Material));
                }
            }
        }

        // Concrete, the quads' own collision; the retail table's row for it.
        Assert.Equal([Igi1SurfaceMaterials.RetailNames.ToList().IndexOf("Concrete")], rows);
    }

    [Fact]
    public void A_column_too_big_for_one_model_is_carried_on_in_more_without_losing_a_triangle()
    {
        // 140 x 140 quads with corners of their own: 78,400 vertices, more than one model holds.
        ImportedScene scene = SceneFixtures.Field(140);
        Igi1ModelPacker packer = Pack(scene, new Igi1ImportOptions { CellMetres = 1000 });

        Assert.True(packer.Models.Count >= 2);
        int drawn = 0, solid = 0;
        foreach (Igi1PackedModel model in packer.Models)
        {
            byte[] bytes = MefWriter.Write(model.Source);
            MefModel read = MefModel.Read(bytes);
            drawn += read.TriangleCount;
            solid += MefCollisionMesh.TryRead(read.Container, 0, out MefCollisionMesh? mesh) ? mesh!.Faces.Length : 0;
        }

        Assert.Equal(140 * 140 * 2, drawn);
        Assert.Equal(140 * 140 * 2 * 2, solid);
        Assert.All(packer.Placements, p => Assert.Contains(packer.Models, m => m.Name == p.Model));
    }

    [Fact]
    public void A_prop_is_one_model_placed_at_every_copy_of_it()
    {
        ImportedScene scene = SceneFixtures.LYard();
        ImportedMesh barrel = new("barrel");
        SceneFixtures.Quad(barrel, new(-0.3, 0, 0), new(0.3, 0, 0), new(0.3, 0, 1), new(-0.3, 0, 1), 0);
        scene.PropMeshes.Add(barrel);
        scene.Props.Add(new ImportedProp(0, new(5, 2, 0), Matrix3f.Identity));
        scene.Props.Add(new ImportedProp(0, new(8, 2, 0), Matrix3f.RotationZ(MathF.PI / 2)));

        Igi1ModelPacker packer = Pack(scene);

        Igi1PackedModel prop = Assert.Single(packer.Models, m => m.Name.StartsWith(Igi1ModelPacker.PropPrefix, StringComparison.Ordinal));
        Igi1Placement[] copies = [.. packer.Placements.Where(p => p.Model == prop.Name)];
        Assert.Equal(2, copies.Length);
        Assert.Equal(MathF.PI / 2, copies[1].Angles.Z, 4);

        // The turned copy's corner (0.3, 0, 0) lands at (8, 2.3, 0): turned a quarter about Z, counter-clockwise.
        Matrix3f turn = Matrix3f.FromEngineEulerAngles(copies[1].Angles.X, copies[1].Angles.Y, copies[1].Angles.Z);
        Vector3d corner = copies[1].PositionUnits + turn.Transposed().Transform(new Vector3d(0.3, 0, 0) * Igi1WorldFrame.UnitsPerMetre);
        Assert.True(Vector3d.Distance(corner, Frame.ToUnits(new Vector3d(8, 2.3, 0))) < 1);
    }

    [Fact]
    public void A_tool_material_is_never_drawn()
    {
        ImportedScene scene = SceneFixtures.LYard();
        SceneFixtures.Quad(scene.World[0], new(0, 0, 5), new(1, 0, 5), new(1, 1, 5), new(0, 1, 5), 2);

        Igi1ModelPacker packer = Pack(scene);

        Assert.DoesNotContain(packer.Models, m => m.SlotMaterials.Contains(2));
    }

    private static Igi1ModelPacker Pack(ImportedScene scene, Igi1ImportOptions? options = null) =>
        new Igi1ModelPacker(scene, Frame, Igi1SurfaceMaterials.Retail, options ?? new Igi1ImportOptions()).Pack();

    private static IEnumerable<Vector3d> Placed(Igi1ModelPacker packer)
    {
        foreach (Igi1Placement placement in packer.Placements)
        {
            Igi1PackedModel model = packer.Models.First(m => m.Name == placement.Model);
            Matrix3f turn = Matrix3f.FromEngineEulerAngles(placement.Angles.X, placement.Angles.Y, placement.Angles.Z);
            foreach (MefVertex v in model.Source.Vertices)
            {
                yield return placement.PositionUnits + turn.Transposed().Transform(v.Position.ToVector3d());
            }
        }
    }
}
