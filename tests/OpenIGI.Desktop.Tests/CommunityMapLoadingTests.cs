using OpenIGI.Host;
using OpenIGI.Platform.Headless;
using OpenIGI.Releases.Maps;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;
using static OpenIGI.Scripting.Qvm.QvmExpression;

namespace OpenIGI.Desktop.Tests;

[Collection(AiScenarioSupport.CollectionName)]
public sealed class CommunityMapLoadingTests
{
    private const int MapId = 907;
    private const int Marker = 1501;
    private const string Folder = "missions/location0/level907";

    [RequiresGameDataFact]
    public void Failed_installs_and_starts_leave_no_map_files_and_an_unrelated_mission_drops_the_played_map()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("openigi-community-");
        try
        {
            MapLibrary library = new(directory.FullName);
            Install(library, "duplicate", missionId: 1);
            Install(library, "no-camera", MapId);

            using AiScenarioSupport support = new();
            using RecordingGraphicsDevice device = new() { IsRecording = false };
            GameHost host = support.Host(device, new HeadlessGameWindow(),
                "-mission", "1", "-lockstep", "-skipcutscene", "-frames", "1000");
            host.Start();
            try
            {
                string original = host.ContentFingerprintOf(MapId);
                string? originalScript = host.ObjectsPathForTesting;
                Assert.NotNull(originalScript);

                Assert.NotNull(host.PlayMap("duplicate", host.StartMission, library));
                Assert.Equal(original, host.ContentFingerprintOf(MapId));
                Assert.Equal(originalScript, host.ObjectsPathForTesting);

                Assert.Throws<InvalidOperationException>(() => host.PlayMap("no-camera", id =>
                {
                    Assert.Equal(MapId, id);
                    Assert.NotEqual(original, host.ContentFingerprintOf(id));
                    throw new InvalidOperationException("The selected start was cancelled.");
                }, library));
                Assert.Equal(original, host.ContentFingerprintOf(MapId));

                Assert.Null(host.PlayMap("no-camera", host.StartMission, library));
                Assert.Equal($"{Folder}/objects.qvm", host.ObjectsPathForTesting);
                Assert.NotNull(host.MissionForTesting.LevelRoot!.Tree.FromId(Marker));
                Assert.NotEqual(original, host.ContentFingerprintOf(MapId));

                host.StartMission(MapId);
                Assert.NotNull(host.MissionForTesting.LevelRoot!.Tree.FromId(Marker));
                host.StartMission(1);
                Assert.Equal(originalScript, host.ObjectsPathForTesting);
                Assert.Equal(original, host.ContentFingerprintOf(MapId));
            }
            finally
            {
                host.Stop();
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static void Install(MapLibrary library, string name, int missionId)
    {
        byte[] mission = BuildProgram(Call("DefineMission", Int(missionId), Text("Map"), Text("Description"), Text(""), Int(0),
            Text(Folder), Text("missions/location0/common"), Text("missions/location0/level1"),
            Text("location0"), Text("level1"), Text("briefing")));
        byte[] objects = BuildProgram(
            Call("Task_DeclareParameters", Text("MapMarker")),
            Call("Task_New", Int(Marker), Text("MapMarker"), Text("marker")));
        Dictionary<string, byte[]> files = new()
        {
            [$"{Folder}/mission.qvm"] = mission,
            [$"{Folder}/objects.qvm"] = objects,
        };
        MapManifest manifest = MapPacker.Manifest(
            new MapManifest(MapManifest.CurrentSchema, name, name, "Test map", "igi1", "Test", missionId, Folder, []),
            files.Select(pair => (pair.Key, (ReadOnlyMemory<byte>)pair.Value)), _ => null);
        using MemoryStream package = new();
        MapPackage.Write(manifest, path => files[path], package);
        byte[] bytes = package.ToArray();
        library.Install(new MapListing(name, 1, name, "Test map", "igi1", "Test", DateTimeOffset.UnixEpoch,
            bytes.Length, MapPackage.Hash(bytes), 0, 0, 0), bytes);
    }
}
