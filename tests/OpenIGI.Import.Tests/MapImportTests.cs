using System.Text;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.GoldSrc;
using OpenIGI.Import.Igi1;
using OpenIGI.Import.Sources;
using OpenIGI.TestSupport;
using Xunit;
using Xunit.Abstractions;

namespace OpenIGI.Import.Tests;

public sealed class MapImportTests(ITestOutputHelper output) : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "openigi-import-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Left behind in temp: not the importer's failure.
        }
    }

    [Fact]
    public void A_folders_maps_are_listed_with_what_they_are_for()
    {
        string map = WriteRoom();

        MapSummary summary = Assert.Single(MapSources.List(Path.GetDirectoryName(map)!, [GoldSrcReader.Instance]));

        Assert.Equal("room", summary.Name);
        Assert.Equal(MapKind.BombDefusal, summary.Kind);
        Assert.True(summary.IsPlayable);
        Assert.Equal("Bomb defusal · 1 site · 1 + 1 starts", summary.Description);
        Assert.Same(GoldSrcReader.Instance, MapSources.ReaderFor(map, [GoldSrcReader.Instance]));
    }

    [RequiresGameDataFact]
    public void An_import_writes_the_mission_its_layout_its_manifest_and_its_choices()
    {
        string map = WriteRoom();
        MapImportResult result = MapImport.Run(Request(map, AssetLook.Original), planner: null);

        string folder = MapImport.FolderFor(101);
        MapImportManifest manifest = MapImportManifest.FromJson(Encoding.UTF8.GetString(File(result, $"{folder}/{MapImport.ManifestName}")))!;
        Assert.Equal("cs16:room", manifest.Key);
        Assert.Equal(result.Scene.Fingerprint, manifest.Fingerprint);
        Assert.Equal(1, manifest.BaseMission);
        Assert.NotNull(AssetChoices.FromJson(Encoding.UTF8.GetString(File(result, $"{folder}/{MapImport.ChoicesName}"))));
        Assert.Contains(result.Files, static f => f.GamePath == Igi1LevelBuilder.LayoutPath(101));
        Assert.Contains(result.Files, static f => f.GamePath == "missions/location0/level101/objects.qvm");
    }

    [RequiresCs16Fact]
    public void The_installed_maps_are_found_where_steam_put_them()
    {
        MapInstall install = Assert.Single(MapSources.Installed([GoldSrcReader.Instance]));
        IReadOnlyList<MapSummary> maps = MapSources.List(install.MapsFolder, [install.Reader]);

        Assert.Equal(install.Maps, maps.Count);
        foreach (MapSummary summary in maps)
        {
            output.WriteLine($"{summary.Name,-14} {summary.Description}");
        }

        Assert.All(maps, static m => Assert.True(m.IsPlayable, m.Name));
    }

    private string WriteRoom()
    {
        string maps = Path.Combine(_folder, "cstrike", "maps");
        Directory.CreateDirectory(maps);
        string path = Path.Combine(maps, "room.bsp");
        System.IO.File.WriteAllBytes(path, GoldSrcFixture.Room());
        return path;
    }

    private static MapImportRequest Request(string map, AssetLook look)
    {
        string root = GameData.Resolve("missions/location0/level1");
        List<(string, ReadOnlyMemory<byte>)> files = [.. Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(p => (Path.GetRelativePath(root, p).Replace('\\', '/'), (ReadOnlyMemory<byte>)System.IO.File.ReadAllBytes(p)))];
        Igi1ImportBase level = new("missions/location0/level1", System.IO.File.ReadAllBytes(Path.Combine(root, "mission.qvm")), files);
        return new MapImportRequest(map, GoldSrcReader.Instance, 101, "Room", 1, level, new AssetChoices { Look = look });
    }

    private static byte[] File(MapImportResult result, string gamePath) => Assert.Single(result.Files, f => f.GamePath == gamePath).Bytes;
}
