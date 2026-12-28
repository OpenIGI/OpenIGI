using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Ilff;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Engine.Tests.Vfs;

/// <summary>A content layer's file stands in for the installation's at the same path for every reader of the file system.</summary>
public sealed class FileOverlayTests : IDisposable
{
    private readonly string _layer = Directory.CreateTempSubdirectory("openigi-overlay").FullName;

    [Fact]
    public void A_loose_file_in_a_layer_is_what_the_file_system_reads()
    {
        (VirtualFileSystem files, _) = Mount(("menusystem/mainmenu.qvm", [1, 1]));
        Layer("menusystem/mainmenu.qvm", [9, 9, 9]);
        Overlay(files);

        Assert.Equal([9, 9, 9], files.ReadAllBytes("LOCAL:menusystem/mainmenu.qvm"));
    }

    [Fact]
    public void A_file_only_a_layer_has_is_found_and_read()
    {
        (VirtualFileSystem files, _) = Mount();
        Layer("missions/location9/level1/mission.qvm", [4]);
        Overlay(files);

        Assert.True(files.Exists("LOCAL:missions/location9/level1/mission.qvm"));
        Assert.Equal([4], files.ReadAllBytes("LOCAL:missions/location9/level1/mission.qvm"));
    }

    [Fact]
    public void A_bypassed_layer_stands_in_for_nothing()
    {
        (VirtualFileSystem files, _) = Mount(("menusystem/mainmenu.qvm", [1]));
        Layer("menusystem/mainmenu.qvm", [9]);
        ResourceOverrides overrides = Overlay(files);
        overrides.Bypassed = true;

        Assert.Equal([1], files.ReadAllBytes("LOCAL:menusystem/mainmenu.qvm"));
    }

    [Fact]
    public void An_archive_is_read_whole_with_the_entries_a_layer_replaces()
    {
        byte[] archive = new IlffWriter("IRES")
            .AddName("LOCAL:common/sprites/a.tex")
            .AddBody([1, 2])
            .AddName("LOCAL:common/sprites/b.tex")
            .AddBody([3])
            .ToArray();
        (VirtualFileSystem files, _) = Mount(("common/sprites/sprites.res", archive));
        Layer("common/sprites/b.tex", [7, 7]);
        Overlay(files);

        IresArchive read = files.ReadArchive("LOCAL:common/sprites/sprites.res");

        Assert.Equal([1, 2], read.FindBody("a.tex")!.Data.ToArray());
        Assert.Equal([7, 7], read.FindBody("b.tex")!.Data.ToArray());
        Assert.Equal(archive, files.ReadAllBytes("LOCAL:common/sprites/sprites.res"));
    }

    [Fact]
    public void Leaving_a_custom_map_forgets_its_whole_archives_and_their_entries()
    {
        const string archive = "level/models/level.res";
        const string model = "LOCAL:models/addon.mef";
        (VirtualFileSystem files, _) = Mount();
        Layer(archive, new IlffWriter("IRES").AddName(model).AddBody([4]).ToArray());
        ResourceRegistry registry = new(files) { Overrides = Overlay(files) };

        Assert.True(registry.TryLoadArchive("LOCAL:" + archive, out _));
        Assert.Equal([4], registry.Load(model).ToArray());
        registry.Overrides.Bypassed = true;
        registry.ReapplyOverrides();
        Assert.False(registry.TryLoadArchive("LOCAL:" + archive, out _));
        Assert.False(registry.TryLoad(model, out _));
    }

    [Fact]
    public void Removing_a_texture_override_restores_the_pack_that_won_registration()
    {
        const string texture = "LOCAL:textures/tile.tex";
        (VirtualFileSystem files, _) = Mount();
        Layer("level/textures/tile.tex", [7]);
        ResourceRegistry registry = new(files) { Overrides = Overlay(files) };
        registry.Register("LOCAL:common/textures/common.res", new IlffWriter("IRES").AddName(texture).AddBody([1]).ToArray());
        registry.Register("LOCAL:level/textures/level.res", new IlffWriter("IRES").AddName(texture).AddBody([2]).ToArray(), replaceExisting: true);

        Assert.Equal([7], registry.Load(texture).ToArray());
        registry.Overrides.Bypassed = true;
        registry.ReapplyOverrides();
        Assert.Equal([2], registry.Load(texture).ToArray());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_archive_and_the_registry_share_the_winning_replacement_buffer(bool replaceExisting)
    {
        const string archive = "level/textures/level.res";
        const string tile = "LOCAL:textures/tile.tex";
        byte[] source = new IlffWriter("IRES")
            .AddName(tile).AddBody([1])
            .AddName("LOCAL:textures/leaf.tex").AddBody([2])
            .ToArray();
        (VirtualFileSystem files, _) = Mount((archive, source));
        Layer("level/textures/tile.tex", [7, 8]);
        ResourceRegistry registry = new(files) { Overrides = Overlay(files) };
        if (replaceExisting)
        {
            registry.Register(tile, new byte[] { 9 });
        }

        Assert.True(registry.TryLoadArchive("LOCAL:" + archive, out IresArchive? read, replaceExisting));
        ReadOnlyMemory<byte> body = read.FindBody("tile.tex")!.Data;
        Assert.Equal([7, 8], body.ToArray());
        Assert.True(body.Equals(registry.Load(tile)));
        Assert.Equal([2], read.FindBody("leaf.tex")!.Data.ToArray());
        Assert.Equal(source, registry.Load("LOCAL:" + archive).ToArray());

        registry.Overrides.Bypassed = true;
        registry.ReapplyOverrides();
        Assert.Equal([1], registry.Load(tile).ToArray());
        Assert.True(registry.TryLoadArchive("LOCAL:" + archive, out IresArchive? stock));
        Assert.Equal([1], stock.FindBody("tile.tex")!.Data.ToArray());
    }

    [Fact]
    public void A_shadowed_pack_keeps_its_own_override_until_it_reclaims_the_name()
    {
        const string name = "LOCAL:models/look.mef";
        const string archive = "level/models/level.res";
        byte[] source = new IlffWriter("IRES").AddName(name).AddBody([2]).ToArray();
        (VirtualFileSystem files, _) = Mount((archive, source));
        Layer("level/models/look.mef", [7]);
        ResourceRegistry registry = new(files) { Overrides = Overlay(files) };
        registry.Register("LOCAL:common/models/common.res", new IlffWriter("IRES").AddName(name).AddBody([1]).ToArray());

        Assert.True(registry.TryLoadArchive("LOCAL:" + archive, out IresArchive? local));
        Assert.Equal([7], local.FindBody("look.mef")!.Data.ToArray());
        Assert.Equal([1], registry.Load(name).ToArray());

        Assert.True(registry.TryLoadArchive("LOCAL:" + archive, out IresArchive? winner, replaceExisting: true));
        Assert.True(winner.FindBody("look.mef")!.Data.Equals(registry.Load(name)));
        Assert.Equal([7], registry.Load(name).ToArray());
    }

    public void Dispose() => Directory.Delete(_layer, recursive: true);

    private static (VirtualFileSystem Files, MemoryFileDevice Device) Mount(params (string Path, byte[] Data)[] installed)
    {
        MemoryFileDevice device = new();
        foreach ((string path, byte[] data) in installed)
        {
            device.Add(path, data);
        }

        VirtualFileSystem files = new();
        files.RegisterDevice(device);
        return (files, device);
    }

    private void Layer(string path, byte[] data)
    {
        string file = Path.Combine(_layer, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, data);
    }

    // The layer stands in through the registry, which hands its overrides to the file system it reads.
    private ResourceOverrides Overlay(VirtualFileSystem files)
    {
        ResourceOverrides overrides = new([new OverrideLayer("mod", "Mod", _layer)]);
        overrides.Rescan();
        _ = new ResourceRegistry(files) { Overrides = overrides };
        return overrides;
    }
}
