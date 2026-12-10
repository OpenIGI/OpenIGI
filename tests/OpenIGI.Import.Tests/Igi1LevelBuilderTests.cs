using System.Text;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.Textures;
using OpenIGI.Formats.World;
using OpenIGI.Game.MapLogic;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Multiplayer.Modes;
using OpenIGI.Import.Igi1;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Import.Tests;

/// <summary>Builds a small map on the shipped level 1 and reads every file back as the game would.</summary>
public sealed class Igi1LevelBuilderTests
{
    private const int Id = 101;
    private const string Folder = "missions/location0/level101";

    [RequiresGameDataFact]
    public void An_imported_map_is_a_mission_whose_pack_draws_its_models()
    {
        Igi1ImportResult result = Build();

        MtpPack pack = MtpPack.Read(File(result, $"{Folder}/level1.mtp"));
        IresArchive models = IresArchive.Read(File(result, $"{Folder}/models/level1.res"));
        IresArchive textures = IresArchive.Read(File(result, $"{Folder}/textures/level1.res"));
        Assert.Equal(result.Report.Models, pack.ModelNames.Count(static n => n.StartsWith(Igi1ModelPacker.WorldPrefix, StringComparison.Ordinal)));

        foreach (MtpInstance instance in pack.Instances.Where(static i => i.Name.StartsWith("cs_", StringComparison.Ordinal)))
        {
            IresEntry entry = Assert.Single(models.Entries, e => e.Name == $"LOCAL:models/{instance.Name}.mef");
            MefModel model = MefModel.Read(entry.Data);
            foreach (MefDrawRecord record in model.DrawRecords)
            {
                Assert.True(pack.TryGetTextureName(instance, record.MaterialSlot, out string? texture));
                IresEntry picture = Assert.Single(textures.Entries, e => e.Name == $"LOCAL:textures/{texture}.tex");
                Assert.True(PackPicture.Is(picture.Data.Span));
            }
        }

        // The shipped models are all still there, so whatever the kept tasks draw resolves.
        MtpPack shipped = MtpPack.Read(System.IO.File.ReadAllBytes(GameData.Resolve("missions/location0/level1/level1.mtp")));
        Assert.Equal(shipped.ModelNames, pack.ModelNames.Take(shipped.ModelNames.Count));
    }

    [RequiresGameDataFact]
    public void The_mission_places_its_models_and_starts_the_player_on_the_attackers_start()
    {
        Igi1ImportResult result = Build();
        MissionDocument document = MissionDocument.Read(File(result, $"{Folder}/objects.qvm"));

        MissionTask[] placed = [.. document.EnumerateTasks().Where(static t => t.TypeName == Igi1LevelBuilder.ObjectType)];
        Assert.Equal(result.Report.Placements, placed.Length);
        Assert.DoesNotContain(document.EnumerateTasks(), static t => t.TypeName is "HumanSoldier" or "Building");

        MissionTask player = Assert.Single(document.EnumerateTasks(), static t => t.TypeName == "HumanPlayer");
        MpSpawn attackers = result.Layout.Spawns.First(static s => s.Team == TeamRoster.Good);
        Assert.True(player.FindParameter("Position")!.TryGetNumbers(out double[] at));
        Assert.Equal(attackers.Position, at);
    }

    [RequiresGameDataFact]
    public void The_layout_is_written_where_the_versus_modes_look_for_it()
    {
        Igi1ImportResult result = Build();

        MpLayout? layout = MpLayout.Parse(Encoding.UTF8.GetString(File(result, Igi1LevelBuilder.LayoutPath(Id)).Span), out string? problem);

        Assert.Null(problem);
        Assert.Equal("101", layout!.Map);
        Assert.Contains(layout.Points, static p => p.Kind == MpPointKind.BombSite);
    }

    [RequiresGameDataFact]
    public void A_missing_picture_is_reported_and_drawn_as_a_stand_in()
    {
        Igi1ImportResult result = Build();

        Assert.Equal(["lost"], result.Report.MissingTextures);
        MtpPack pack = MtpPack.Read(File(result, $"{Folder}/level1.mtp"));
        Assert.Contains(Igi1TexturePacker.MissingName, pack.TextureNames);
    }

    [RequiresGameDataFact]
    public void The_same_map_builds_the_same_bytes()
    {
        Igi1ImportResult first = Build();
        Igi1ImportResult second = Build();

        Assert.Equal(first.Files.Select(static f => f.GamePath), second.Files.Select(static f => f.GamePath));
        for (int i = 0; i < first.Files.Count; i++)
        {
            Assert.True(first.Files[i].Bytes.AsSpan().SequenceEqual(second.Files[i].Bytes), first.Files[i].GamePath);
        }
    }

    [RequiresGameDataFact]
    public void A_maps_working_parts_are_tasks_declared_as_the_game_reads_them_with_their_own_models()
    {
        Igi1ImportResult result = Build(SceneFixtures.LYardWithParts());
        MissionDocument document = MissionDocument.Read(File(result, $"{Folder}/objects.qvm"));

        foreach (string type in new[] { MapLogicTypes.Mover, MapLogicTypes.Trigger, MapLogicTypes.Ladder })
        {
            Assert.Equal(
                MapLogicTypes.Parameters[type].Select(static p => p.Name),
                document.Declarations[type].Parameters.Select(static p => p.Name));
        }

        MissionTask trap = Assert.Single(document.EnumerateTasks(), static t => t.TypeName == MapLogicTypes.Mover);
        Assert.Equal("mousetrap", Text(trap, MapLogicTypes.NameParameter));
        Assert.Equal(180, Number(trap, "Distance"), 6);
        string model = Text(trap, MapLogicTypes.ModelParameter);
        Assert.StartsWith(Igi1ModelPacker.LogicPrefix, model, StringComparison.Ordinal);
        Assert.Contains(model, MtpPack.Read(File(result, $"{Folder}/level1.mtp")).ModelNames);

        MissionTask plate = Assert.Single(document.EnumerateTasks(), static t => t.TypeName == MapLogicTypes.Trigger);
        Assert.Equal("OnTrigger > mousetrap.Use", Text(plate, MapLogicTypes.OutputsParameter));
        Assert.True(Editor.Core.Missions.ScriptValues.TryGetBool(plate.FindParameter(MapLogicTypes.EnabledParameter)!.Arguments[0], out bool enabled) && enabled);
        MapVolume volume = MapVolume.Parse(Text(plate, MapLogicTypes.VolumeParameter));
        Assert.Equal(1.0 * Igi1WorldFrame.UnitsPerMetre, volume.Boxes[0].Max.X - volume.Boxes[0].Min.X, 3);

        // The ladder faces into the yard (+Y) with its foot on the wall, three metres of climb in level units.
        MissionTask ladder = Assert.Single(document.EnumerateTasks(), static t => t.TypeName == MapLogicTypes.Ladder);
        Assert.True(ladder.FindParameter(MapLogicTypes.OrientationParameter)!.TryGetNumbers(out double[] turn));
        Assert.Equal(0, turn[2], 6);
        Assert.True(ladder.FindParameter("Foot")!.TryGetNumbers(out double[] foot));
        Assert.True(ladder.FindParameter("Head")!.TryGetNumbers(out double[] head));
        Assert.Equal(-0.125 * Igi1WorldFrame.UnitsPerMetre, foot[1], 1);
        Assert.Equal(3 * Igi1WorldFrame.UnitsPerMetre, head[2] - foot[2], 1);
    }

    [RequiresGameDataFact]
    public void An_imported_map_brings_no_ground_its_base_levels_terrain_files_and_ground_tasks_left_behind()
    {
        Igi1ImportResult result = Build();

        Assert.DoesNotContain(result.Files, static f => f.GamePath.Contains("/terrain/", StringComparison.OrdinalIgnoreCase));
        MissionDocument document = MissionDocument.Read(File(result, $"{Folder}/objects.qvm"));
        Assert.DoesNotContain(document.EnumerateTasks(), BlankMission.IsGround);
        Assert.DoesNotContain(document.EnumerateTasks(), static t => t.Label == "TerrainModifiers");
    }

    private static string Text(MissionTask task, string parameter) =>
        task.FindParameter(parameter)?.Arguments is [Scripting.Qsc.QscStringLiteral literal] ? literal.Value : string.Empty;

    private static double Number(MissionTask task, string parameter) =>
        Assert.Single(task.FindParameter(parameter) is { } found && found.TryGetNumbers(out double[] values) ? values : []);

    private static Igi1ImportResult Build() => Build(SceneFixtures.LYard());

    private static Igi1ImportResult Build(Import.Scene.ImportedScene scene)
    {
        string root = GameData.Resolve("missions/location0/level1");
        List<(string, ReadOnlyMemory<byte>)> files = [.. Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(p => (Path.GetRelativePath(root, p).Replace('\\', '/'), (ReadOnlyMemory<byte>)System.IO.File.ReadAllBytes(p)))];
        Igi1ImportBase level = new("missions/location0/level1", System.IO.File.ReadAllBytes(Path.Combine(root, "mission.qvm")), files);
        return Igi1LevelBuilder.Build(scene, level, Id, "L Yard", null, Igi1SurfaceMaterials.Retail, new Igi1ImportOptions());
    }

    private static ReadOnlyMemory<byte> File(Igi1ImportResult result, string gamePath) =>
        Assert.Single(result.Files, f => f.GamePath.Equals(gamePath, StringComparison.OrdinalIgnoreCase)).Bytes;
}
