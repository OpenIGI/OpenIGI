using System.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.Textures;
using OpenIGI.Formats.World;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.Igi1;
using OpenIGI.Import.Scene;
using OpenIGI.TestSupport;
using Xunit;
using Xunit.Abstractions;

namespace OpenIGI.Import.Tests;

public sealed class EquivalentsTests(ITestOutputHelper output)
{
    [Fact]
    public void A_picture_is_nearest_itself_and_nearer_a_like_one_than_an_unlike_one()
    {
        PictureSignature sand = PictureSignature.Of(Flat(200, 170, 120));
        PictureSignature paler = PictureSignature.Of(Flat(210, 180, 130));
        PictureSignature grass = PictureSignature.Of(Flat(60, 140, 50));

        Assert.Equal(0, sand.DistanceTo(sand), 9);
        Assert.True(sand.DistanceTo(paler) < sand.DistanceTo(grass));
        Assert.False(sand.IsCutOut);
        Assert.True(PictureSignature.Of(Holed()).IsCutOut);
    }

    [Fact]
    public void A_fence_is_only_ever_offered_fences_and_a_wall_only_walls()
    {
        Igi1TextureCatalogue catalogue = Catalogue();

        IReadOnlyList<EquivalentCandidate> forFence = EquivalentMatcher.Candidates(PictureSignature.Of(Holed()), SurfaceKind.MetalGrate, catalogue);
        IReadOnlyList<EquivalentCandidate> forWall = EquivalentMatcher.Candidates(PictureSignature.Of(Flat(200, 170, 120)), SurfaceKind.Concrete, catalogue);

        Assert.Equal(["fence"], forFence.Select(static c => c.Entry.Name));
        Assert.DoesNotContain(forWall, static c => c.Entry.Signature.IsCutOut);
    }

    [Fact]
    public void Of_two_alike_pictures_the_one_made_of_the_same_stuff_wins()
    {
        Igi1TextureCatalogue catalogue = Catalogue();

        EquivalentCandidate best = EquivalentMatcher.Candidates(PictureSignature.Of(Flat(200, 170, 120)), SurfaceKind.Sand, catalogue)[0];

        // Both tans look alike; the one the game makes ground of wins over the one it makes wood of.
        Assert.Equal("tan_ground", best.Entry.Name);
        Assert.Contains("dirt", best.Why, StringComparison.Ordinal);
        Assert.True(best.Confidence > EquivalentMatcher.ReviewBelow);
    }

    [Fact]
    public void Each_look_chooses_as_it_says_and_a_persons_choice_outlives_the_look()
    {
        Igi1TextureCatalogue catalogue = Catalogue();
        PictureSignature tan = PictureSignature.Of(Flat(200, 170, 120));
        IReadOnlyList<EquivalentCandidate> candidates = EquivalentMatcher.Candidates(tan, SurfaceKind.Sand, catalogue);

        Assert.True(new AssetChoices { Look = AssetLook.Original }.Resolve("sandwall", tan, candidates, null).KeepsSource);
        Assert.Equal("tan_ground", new AssetChoices { Look = AssetLook.Igi }.Resolve("sandwall", tan, candidates, null).Igi);
        Assert.True(new AssetChoices { Look = AssetLook.Mixed }.Resolve("exit_sign", tan, candidates, null).KeepsSource);
        Assert.Equal("tan_ground", new AssetChoices { Look = AssetLook.Mixed }.Resolve("sandwall", tan, candidates, null).Igi);

        AssetChoices mine = new() { Look = AssetLook.Original };
        mine.Textures["sandwall"] = new TextureChoice("sandwall", "tan_wood", TextureFit.Natural, ChoiceOrigin.Person);
        Assert.Equal("tan_wood", mine.Resolve("sandwall", tan, candidates, null).Igi);

        AssetChoices library = new();
        library.Textures["sandwall"] = new TextureChoice("sandwall", "tan_wood", TextureFit.Natural, ChoiceOrigin.Person);
        TextureChoice remembered = new AssetChoices { Look = AssetLook.Igi }.Resolve("sandwall", tan, candidates, library);
        Assert.Equal(("tan_wood", ChoiceOrigin.Library), (remembered.Igi, remembered.Origin));
    }

    [Fact]
    public void Choices_are_names_and_numbers_and_read_back_as_written()
    {
        AssetChoices choices = new() { Look = AssetLook.Mixed };
        choices.Textures["sandwall"] = new TextureChoice("sandwall", "316_04_1", new TextureFit(Scale: 2, RotationDegrees: 90, Tone: 0.3), ChoiceOrigin.Person);
        choices.Textures["{fence"] = new TextureChoice("{fence", null, TextureFit.Natural, ChoiceOrigin.Suggested);

        string json = choices.ToJson();
        AssetChoices read = AssetChoices.FromJson(json)!;

        Assert.Equal(AssetLook.Mixed, read.Look);
        Assert.Equal(choices.Textures["sandwall"], read.Textures["SANDWALL"]);
        Assert.True(read.Textures["{fence"].KeepsSource);
        Assert.DoesNotContain("keepsSource", json, StringComparison.Ordinal);
    }

    [Fact]
    public void A_stand_in_is_laid_at_the_size_the_game_lays_it()
    {
        // The source repeats once every 2 m on the L yard's floor; the stand-in goes down at the size the game lays it.
        ImportedScene scene = SceneFixtures.LYard();
        foreach (ImportedMesh mesh in scene.World)
        {
            for (int i = 0; i < mesh.Vertices.Count; i++)
            {
                ImportedVertex v = mesh.Vertices[i];
                mesh.Vertices[i] = v with { U = (float)(v.Position.X / 2), V = (float)(v.Position.Y / 2) };
            }
        }

        Igi1TextureCatalogue catalogue = Catalogue();
        SurfacePlanner planner = new(catalogue, static (_, _) => TexWriter.WriteTexture(Flat(1, 2, 3), TexFile.Version11));
        AssetChoices choices = new() { Look = AssetLook.Igi };
        IReadOnlyList<SurfacePlan> plans = planner.Plan(scene, choices);
        SurfacePlan floor = Assert.Single(plans, static p => p.Name == "floor");
        Assert.Equal(0.5, floor.RepeatsPerMetre, 3);

        Igi1StandIn standIn = planner.StandIns(plans, scene)[floor.Texture];

        Assert.Equal(catalogue.Find(floor.Choice.Igi!)!.RepeatsPerMetre / 0.5, standIn.Uv.Scale, 3);
        Assert.Equal((1f, 0f), new UvTransform(0.5, 0, 0, 0).Apply(2, 0));
        (float turnedU, float turnedV) = new UvTransform(1, 90, 0, 0).Apply(1, 0);
        Assert.Equal(0f, turnedU, 5);
        Assert.Equal(1f, turnedV, 5);
    }

    [Fact]
    public void A_toned_stand_in_is_drawn_toward_the_source_and_written_anew()
    {
        ImportedScene scene = SceneFixtures.LYard();
        SurfacePlanner planner = new(Catalogue(), static (_, _) => TexWriter.WriteTexture(Flat(100, 100, 100), TexFile.Version11));
        AssetChoices choices = new() { Look = AssetLook.Igi };
        choices.Textures["floor"] = new TextureChoice("floor", "tan_ground", new TextureFit(Tone: 1), ChoiceOrigin.Person);

        IReadOnlyList<SurfacePlan> plans = planner.Plan(scene, choices);
        Igi1StandIn standIn = planner.StandIns(plans, scene)[plans.First(static p => p.Name == "floor").Texture];

        Assert.StartsWith(SurfacePlanner.TonedPrefix, standIn.Name, StringComparison.Ordinal);
        TextureImage toned = TexFile.Load(standIn.Bytes.Span);
        // The floor's red is 140 (its picture is written blue, green, red), the game's picture's about 100: drawn all the
        // way, its red comes up by two fifths.
        Assert.InRange((int)toned.Pixels[0].R, 132, 142);
    }

    [Fact]
    public void A_missing_picture_is_stood_in_for_whatever_the_look()
    {
        ImportedScene scene = SceneFixtures.LYard();
        SurfacePlanner planner = new(Catalogue(), static (_, _) => TexWriter.WriteTexture(Flat(1, 2, 3), TexFile.Version11));

        IReadOnlyList<SurfacePlan> plans = planner.Plan(scene, new AssetChoices { Look = AssetLook.Original });

        Assert.False(Assert.Single(plans, static p => p.Name == "lost").Choice.KeepsSource);
        Assert.True(Assert.Single(plans, static p => p.Name == "floor").Choice.KeepsSource);
    }

    [RequiresGameDataFact]
    public void The_catalogue_of_the_installed_game_knows_what_its_surfaces_are_made_of()
    {
        Stopwatch clock = Stopwatch.StartNew();
        Igi1TextureCatalogue catalogue = RetailCatalogue();
        clock.Stop();

        int made = catalogue.Entries.Count(static e => e.Surface is not null);
        output.WriteLine($"{catalogue.Entries.Count} textures, {made} with a surface, {catalogue.Entries.Count(static e => e.Signature.IsCutOut)} cut-outs, {clock.ElapsedMilliseconds} ms");
        foreach (IGrouping<SurfaceKind?, Igi1TextureEntry> kind in catalogue.Entries.GroupBy(static e => e.Surface).OrderByDescending(static g => g.Count()))
        {
            output.WriteLine($"  {kind.Key?.ToString() ?? "unknown",-12} {kind.Count()}");
        }

        Assert.True(catalogue.Entries.Count > 300, $"{catalogue.Entries.Count} textures");
        Assert.True(made > catalogue.Entries.Count * 0.7, $"{made} of {catalogue.Entries.Count} have a surface");
        Assert.All(catalogue.Entries, static e => Assert.InRange(e.RepeatsPerMetre, 0.0001, 1000));
        Assert.Equal(catalogue.ToJson("k"), Igi1TextureCatalogue.FromJson(catalogue.ToJson("k"), "k")!.ToJson("k"));
        Assert.Null(Igi1TextureCatalogue.FromJson(catalogue.ToJson("k"), "other installation"));
    }

    [RequiresGameDataFact]
    public void A_map_given_the_games_look_draws_the_games_own_textures_at_their_size()
    {
        Igi1TextureCatalogue catalogue = RetailCatalogue();
        ImportedScene scene = SceneFixtures.LYard();
        SurfacePlanner planner = new(catalogue, SurfacePlanner.FromInstallation(GameData.RequireRoot()));
        IReadOnlyList<SurfacePlan> plans = planner.Plan(scene, new AssetChoices { Look = AssetLook.Igi });
        IReadOnlyDictionary<int, Igi1StandIn> standIns = planner.StandIns(plans, scene);
        Assert.NotEmpty(standIns);

        string root = GameData.Resolve("missions/location0/level1");
        List<(string, ReadOnlyMemory<byte>)> files = [.. Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(p => (Path.GetRelativePath(root, p).Replace('\\', '/'), (ReadOnlyMemory<byte>)File.ReadAllBytes(p)))];
        Igi1ImportResult result = Igi1LevelBuilder.Build(
            scene, new Igi1ImportBase("missions/location0/level1", File.ReadAllBytes(Path.Combine(root, "mission.qvm")), files),
            101, "L Yard", null, Igi1SurfaceMaterials.Retail, new Igi1ImportOptions(), standIns);

        MtpPack pack = MtpPack.Read(result.Files.Single(f => f.GamePath.EndsWith("level1.mtp", StringComparison.Ordinal)).Bytes);
        IresArchive textures = IresArchive.Read(result.Files.Single(f => f.GamePath.EndsWith("textures/level1.res", StringComparison.Ordinal)).Bytes);
        foreach (Igi1StandIn standIn in standIns.Values)
        {
            Assert.Contains(standIn.Name, pack.TextureNames);
            Assert.Contains(textures.Entries, e => Path.GetFileNameWithoutExtension(e.Name).Equals(standIn.Name, StringComparison.OrdinalIgnoreCase));
        }

        foreach (SurfacePlan plan in plans)
        {
            output.WriteLine($"{plan.Name,-8} {plan.Share,6:P0} -> {plan.Choice.Igi ?? "(own)"}  {(plan.Candidates.Count > 0 ? plan.Candidates[0].Why : string.Empty)}");
        }
    }

    private static Igi1TextureCatalogue RetailCatalogue()
    {
        string root = GameData.RequireRoot();
        List<Igi1PackFiles> packs = [];
        foreach (string mtp in GameData.EnumerateFiles("*.mtp").Order(StringComparer.OrdinalIgnoreCase))
        {
            string folder = Path.GetDirectoryName(mtp)!, name = Path.GetFileNameWithoutExtension(mtp);
            string models = Path.Combine(folder, "models", name + ".res"), textures = Path.Combine(folder, "textures", name + ".res");
            if (File.Exists(models) && File.Exists(textures))
            {
                packs.Add(new Igi1PackFiles(Path.GetRelativePath(root, textures).Replace('\\', '/'), File.ReadAllBytes(mtp), File.ReadAllBytes(models), File.ReadAllBytes(textures)));
            }
        }

        return Igi1TextureCatalogue.Build(packs, Igi1SurfaceMaterials.Retail);
    }

    private static Igi1TextureCatalogue Catalogue() => new(
    [
        new Igi1TextureEntry("tan_ground", "a.res", 64, 64, PictureSignature.Of(Flat(198, 168, 118)), SurfaceKind.Dirt, 0.25, 900),
        new Igi1TextureEntry("tan_wood", "a.res", 64, 64, PictureSignature.Of(Flat(201, 171, 121)), SurfaceKind.Wood, 0.5, 900),
        new Igi1TextureEntry("grey_wall", "a.res", 64, 64, PictureSignature.Of(Flat(128, 128, 128)), SurfaceKind.Concrete, 0.3, 400),
        new Igi1TextureEntry("fence", "a.res", 64, 64, PictureSignature.Of(Holed()), SurfaceKind.MetalGrate, 1, 50),
    ]);

    private static TextureImage Flat(byte r, byte g, byte b)
    {
        Bgra32[] pixels = new Bgra32[16 * 16];
        for (int i = 0; i < pixels.Length; i++)
        {
            // A little texture, so detail and spread are not nought.
            int jitter = (i * 7 % 5) - 2;
            pixels[i] = Bgra32.FromRgb((byte)Math.Clamp(r + jitter, 0, 255), (byte)Math.Clamp(g + jitter, 0, 255), (byte)Math.Clamp(b + jitter, 0, 255));
        }

        return TextureImage.FromPixels(16, 16, pixels);
    }

    private static TextureImage Holed()
    {
        Bgra32[] pixels = new Bgra32[16 * 16];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (i % 3) == 0 ? new Bgra32(0, 0, 0, 0) : Bgra32.FromRgb(90, 90, 95);
        }

        return TextureImage.FromPixels(16, 16, pixels);
    }
}
