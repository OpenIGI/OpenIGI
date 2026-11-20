using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.Scene;
using Xunit;

namespace OpenIGI.Import.Tests;

public sealed class SurfaceBoardTests
{
    [Fact]
    public void A_persons_choice_outlives_a_change_of_look_and_a_reset_brings_back_the_suggestion()
    {
        SurfaceBoard board = Board(AssetLook.Igi);
        string suggested = board.Find("floor")!.Choice.Igi!;

        board.Choose(["floor"], null);
        board.SetLook(AssetLook.Mixed);
        Assert.True(board.Find("floor")!.Choice.KeepsSource);
        Assert.Equal(ChoiceOrigin.Person, board.Find("floor")!.Choice.Origin);

        board.Suggest(["floor"]);
        Assert.Equal(suggested, board.Find("floor")!.Choice.Igi);
        Assert.Equal(ChoiceOrigin.Suggested, board.Find("floor")!.Choice.Origin);
    }

    [Fact]
    public void A_snapshot_put_back_undoes_exactly()
    {
        SurfaceBoard board = Board(AssetLook.Igi);
        AssetChoices before = board.Snapshot();
        string current = board.Current().ToJson();

        board.Choose(["floor"], "grey_wall");
        board.SetFit("floor", new TextureFit(Scale: 2, Tone: 0.5));
        Assert.Equal(2, board.Find("floor")!.Choice.Fit.Scale);

        board.Restore(before);
        Assert.Equal(current, board.Current().ToJson());
    }

    [Fact]
    public void The_summary_counts_and_the_review_queue_follow_the_choices()
    {
        SurfaceBoard board = Board(AssetLook.Original);
        int changes = 0;
        board.Changed += () => changes++;

        SurfaceCounts original = board.Counts;
        board.SetLook(AssetLook.Igi);
        SurfaceCounts swapped = board.Counts;

        Assert.Equal(original.Total, swapped.Total);
        Assert.True(swapped.Igi > original.Igi);
        Assert.Equal(1, original.Missing);
        Assert.All(board.ReviewQueue, static p => Assert.True(p.NeedsReview));
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Alike_textures_are_made_of_the_same_stuff_and_look_close()
    {
        ImportedScene scene = SceneFixtures.LYard();
        scene.Textures.Add(new ImportedTexture("floor_b", Flat(141, 131, 121)));
        scene.Materials.Add(new ImportedMaterial("floor_b", scene.Textures.Count - 1, SurfaceKind.Sand));
        SceneFixtures.Quad(scene.World[0], new(0, 0, 5), new(4, 0, 5), new(4, 4, 5), new(0, 4, 5), scene.Materials.Count - 1);
        SurfaceBoard board = new(scene, Planner(), new AssetChoices { Look = AssetLook.Igi });

        Assert.Equal(["floor", "floor_b"], board.Alike("floor"));

        board.Choose(board.Alike("floor"), "grey_wall");
        Assert.All(board.Alike("floor"), t => Assert.Equal("grey_wall", board.Find(t)!.Choice.Igi));
    }

    [Fact]
    public void A_persons_choices_are_remembered_for_the_next_map()
    {
        SurfaceBoard board = Board(AssetLook.Igi);
        board.Choose(["floor"], "tan_ground");
        AssetChoices library = new();

        board.RememberIn(library);
        SurfaceBoard next = new(SceneFixtures.LYard(), Planner(), new AssetChoices { Look = AssetLook.Igi }, library);

        Assert.Equal(("tan_ground", ChoiceOrigin.Library), (next.Find("floor")!.Choice.Igi, next.Find("floor")!.Choice.Origin));
    }

    private static SurfaceBoard Board(AssetLook look) => new(SceneFixtures.LYard(), Planner(), new AssetChoices { Look = look });

    private static SurfacePlanner Planner() => new(
        new Igi1TextureCatalogue(
        [
            new Igi1TextureEntry("tan_ground", "a.res", 64, 64, PictureSignature.Of(Flat(200, 170, 120)), SurfaceKind.Dirt, 0.25, 900),
            new Igi1TextureEntry("grey_wall", "a.res", 64, 64, PictureSignature.Of(Flat(128, 128, 128)), SurfaceKind.Concrete, 0.3, 400),
        ]),
        static (_, _) => TexWriter.WriteTexture(Flat(10, 20, 30), TexFile.Version11));

    private static TextureImage Flat(byte r, byte g, byte b)
    {
        Bgra32[] pixels = new Bgra32[16 * 16];
        Array.Fill(pixels, Bgra32.FromRgb(r, g, b));
        return TextureImage.FromPixels(16, 16, pixels);
    }
}
