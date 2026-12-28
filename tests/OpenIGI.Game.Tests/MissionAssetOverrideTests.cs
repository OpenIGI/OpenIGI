using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.World;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Exercises the bytes a world actually decodes after content layers change.</summary>
public sealed class MissionAssetOverrideTests : IDisposable
{
    private const string Model = "LOCAL:models/floor.mef";
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();

    [Fact]
    public void Replacing_a_shipped_model_changes_both_the_visible_mesh_and_the_surface_hit()
    {
        ResourceRegistry registry = Registry();
        File.WriteAllBytes(Path.Combine(Layer("level", "models"), "floor.mef"), Floor(320, 14));
        registry.Overrides!.Rescan();
        Pack(registry, "level", 80);

        Assert.Equal(320f, MefModel.Read(registry.Load(Model)).Vertices[0].Position.Z);
        AssertFloor(Open(registry, "level"), 320, 14);

        registry.Overrides.Bypassed = true;
        registry.ReapplyOverrides();
        AssertFloor(Open(registry, "level"), 80, 3);
    }

    [Fact]
    public void A_replacement_is_local_to_its_archive_even_when_two_packs_ship_the_same_name()
    {
        ResourceRegistry registry = Registry();
        File.WriteAllBytes(
            Path.Combine(Layer("level", "models"), "level.res"),
            IresWriter.Write([new(Model, IresEntryKind.Body, Floor(320, 14))]));
        registry.Overrides!.Rescan();
        Pack(registry, "common", 40);
        Pack(registry, "level", 80);

        AssertFloor(Open(registry, "common"), 40, 3);
        AssertFloor(Open(registry, "level"), 320, 14);
    }

    [Fact]
    public void Edited_and_pinned_maps_cannot_inherit_or_overwrite_the_campaigns_lamps()
    {
        ResourceRegistry registry = Registry();
        Pack(registry, "level", 80);
        LoadedPack pack = Open(registry, "level");
        MissionDescriptor descriptor = new(1, "level", "", "", 0, "level", "level", "level", "level", "level", "");
        WorldScene scene = WorldScene.FromPlacements(new LoadedMission(descriptor, pack, pack, []), []);
        string title = Guid.NewGuid().ToString("N");
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "fixtures", $"{title}-mission-1.json");
        EmissiveLightProposer.Proposal Read() =>
            EmissiveLightProposer.Propose(scene, registry, LampManifest.Empty, 1, title, NullLogger.Instance);
        LightFixture authored = new("lamp", Vector3d.UnitX, 2, Vector3f.UnitY, 1, 1, 2);

        try
        {
            LightFixtureStore.Save(path, [authored]);
            Assert.Equal(authored, Assert.Single(Read().Fixtures));
            byte[] baseline = File.ReadAllBytes(path);
            File.WriteAllBytes(Path.Combine(Layer("level", "models"), "floor.mef"), Floor(320, 14));
            registry.Overrides!.Rescan();
            Assert.Empty(Read().Fixtures);
            registry.Overrides.Bypassed = true;
            registry.FileSystem.Pins = new Dictionary<string, string> { ["level/objects.qvm"] = "replacement.qvm" };
            Assert.Empty(Read().Fixtures);
            Assert.Equal(baseline, File.ReadAllBytes(path));

            registry.FileSystem.Pins = null;
            Assert.Equal(authored, Assert.Single(Read().Fixtures));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Lightmaps_are_resolved_in_the_levels_archive_directory()
    {
        ResourceRegistry registry = Registry();
        File.WriteAllBytes(Path.Combine(Layer("level", "lightmaps"), "page.tex"), [5, 6]);
        registry.Overrides!.Rescan();
        Pack(registry, "level", 80);
        LoadedPack level = Open(registry, "level");
        MissionDescriptor descriptor = new(1, "level", "", "", 0, "level", "level", "level", "level", "level", "");
        LoadedMission mission = new(descriptor, level, level, []);
        registry.Register(level.Directory + LoadedMission.LightmapArchive,
            IresWriter.Write([new("LOCAL:lightmaps/page.tex", IresEntryKind.Body, new byte[] { 1, 2 })]));
        Assert.True(mission.TryReadLightmapArchive(registry, out IresArchive? archive));
        Assert.Equal(new byte[] { 5, 6 }, Assert.Single(archive!.Entries).Data.ToArray());
    }

    [Fact]
    public void Unmounting_a_map_removes_its_loose_scripts_and_added_meshes()
    {
        ResourceRegistry registry = Registry();
        File.WriteAllBytes(Path.Combine(Layer("level", "models"), "extra.mef"), Floor(320, 14));
        File.WriteAllBytes(Path.Combine(Layer("level", "scripts"), "extra.qvm"), [1, 2, 3]);
        registry.Overrides!.Rescan();
        Pack(registry, "level", 80);
        Assert.True(registry.TryLoad("LOCAL:level/scripts/extra.qvm", out _));
        Assert.True(registry.TryLoad("LOCAL:models/extra.mef", out _));
        Assert.True(registry.Overrides.Unmount(ResourceOverrides.DirectoryName, out _));
        registry.ReapplyOverrides();
        Assert.False(registry.TryLoad("LOCAL:level/scripts/extra.qvm", out _));
        Assert.False(registry.TryLoad("LOCAL:models/extra.mef", out _));
    }

    public void Dispose() => _root.Delete(recursive: true);

    private ResourceRegistry Registry()
    {
        VirtualFileSystem files = new();
        files.RegisterDevice(new LocalFileDevice(_root.FullName));
        return new ResourceRegistry(files) { Overrides = new ResourceOverrides(Path.Combine(_root.FullName, "layer")) };
    }

    private string Layer(string pack, string directory) =>
        Directory.CreateDirectory(Path.Combine(_root.FullName, "layer", pack, directory)).FullName;

    private static void Pack(ResourceRegistry registry, string name, float height)
    {
        registry.Register($"LOCAL:{name}/{name}.mtp", MtpWriter.Write(MtpContents.ForModels([("floor", [0])], ["tile"])));
        registry.Register($"LOCAL:{name}/models/{name}.res", IresWriter.Write([new(Model, IresEntryKind.Body, Floor(height, 3))]));
    }

    private static LoadedPack Open(ResourceRegistry registry, string name) =>
        LoadedPack.Open($"LOCAL:{name}/", name, registry, profile: AssetFormatProfile.Igi1);

    private static byte[] Floor(float height, int material)
    {
        Vector3f[] points = [new(0, 0, height), new(2048, 0, height), new(0, 2048, height)];
        return MefWriter.Write(new MefModelSource
        {
            Format = MefMeshFormat.Diffuse,
            Vertices = [.. points.Select(static p => new MefVertex(p, Vector3f.UnitZ, 0, 0, 0, 0))],
            Runs = [new MefDrawRun(0, 0, 3, new ushort[] { 0, 1, 2 })],
            Collision = new MefCollisionLevel(points, [new(0, 1, 2, 0)], [material]),
        });
    }

    private static void AssertFloor(LoadedPack pack, float height, int material)
    {
        Assert.True(pack.TryGetModel("floor", out MefModel? model));
        Assert.NotNull(model);
        Assert.Equal(height, model.Vertices[0].Position.Z);
        GameLoop loop = new(new ManualTimeSource());
        WorldPlacement floor = new(default, Matrix3f.Identity, pack.Instances[0], pack, model, "floor", loop.Tasks.Root);
        ObjectCollisionIndex solids = ObjectCollisionIndex.Build([floor], AssetFormatProfile.Igi1.Collision);
        Assert.True(solids.TryCast(new(256, 256, 2048), new(256, 256, -2048), out WorldRayHit hit));
        Assert.Equal(height, hit.Position.Z, 3);
        Assert.Equal(material, hit.Material);
    }
}
