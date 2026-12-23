using System.Buffers.Binary;
using System.Text;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Vfs;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Engine.Tests;

/// <summary>Covers container detection, exploding and the registry-before-disk lookup order.</summary>
public sealed class ResourceRegistryTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("openigi-res").FullName;

    /// <inheritdoc/>
    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void RegistersAnUnknownBufferAsOneOpaqueResource()
    {
        ResourceRegistry registry = CreateRegistry();

        ResourceEntry entry = registry.Register("LOCAL:common/textures/a.tex", "LOOP\0\0\0\0"u8.ToArray());

        Assert.Equal(ResourceKind.RawFile, entry.Kind);
        Assert.Equal(1, registry.Count);
        Assert.Null(entry.Parent);
    }

    [Fact]
    public void ExplodesAnArchiveIntoItsNamedEntries()
    {
        ResourceRegistry registry = CreateRegistry();
        byte[] archive = new IlffWriter("IRES")
            .AddName("LOCAL:common/textures/a.tex")
            .AddBody([1, 2, 3])
            .AddName("LOCAL:common/textures/b.tex")
            .AddBody([4])
            .ToArray();

        ResourceEntry container = registry.Register("LOCAL:common/textures/textures.res", archive);

        Assert.Equal(ResourceKind.Container, container.Kind);
        Assert.Equal(3, registry.Count);

        Assert.True(registry.TryGetEntry("LOCAL:common/textures/a.tex", out ResourceEntry? first));
        Assert.Equal(ResourceKind.Body, first.Kind);
        Assert.Equal([1, 2, 3], first.Data.ToArray());
        Assert.Equal("LOCAL:common/textures/textures.res", first.Parent);
    }

    [Fact]
    public void KeepsContextStringEntriesDistinctFromBodies()
    {
        ResourceRegistry registry = CreateRegistry();
        byte[] archive = new IlffWriter("IRES")
            .AddName("OBJ_1_COMPLETE")
            .AddContextString("Objective 1 Complete.")
            .ToArray();

        registry.Register("LANGUAGE:objectives.res", archive);

        Assert.True(registry.TryGetEntry("OBJ_1_COMPLETE", out ResourceEntry? entry));
        Assert.Equal(ResourceKind.ContextString, entry.Kind);
    }

    [Fact]
    public void RegistersAModelContainerWhole()
    {
        // A .mef is an ILFF container as well, but nothing inside it is addressable by name.
        ResourceRegistry registry = CreateRegistry();
        byte[] model = new IlffWriter("OCEM").AddChunk("HSEM", [1, 2, 3, 4]).ToArray();

        ResourceEntry entry = registry.Register("LOCAL:models/level1.mef", model);

        Assert.Equal(ResourceKind.RawFile, entry.Kind);
        Assert.Equal(1, registry.Count);
    }

    [Fact]
    public void ExplodesAFlatResourceArchive()
    {
        ResourceRegistry registry = CreateRegistry();
        byte[] archive = new FlatResourceWriter()
            .Add("first.dat", [1, 2])
            .Add("second.dat", [3])
            .ToArray();

        ResourceEntry container = registry.Register("LOCAL:dev/pack.res", archive);

        Assert.Equal(ResourceKind.Container, container.Kind);
        Assert.True(registry.TryGetEntry("first.dat", out ResourceEntry? first));
        Assert.Equal([1, 2], first.Data.ToArray());
        Assert.True(registry.TryGetEntry("second.dat", out ResourceEntry? second));
        Assert.Equal([3], second.Data.ToArray());
    }

    [Fact]
    public void ChecksTheRegistryBeforeTheDisk()
    {
        Write("common/textures/a.tex", "on disk");

        ResourceRegistry registry = CreateRegistry();
        registry.Register("LOCAL:common/textures/a.tex", "registered"u8.ToArray());

        Assert.Equal("registered", LoadText(registry, "LOCAL:common/textures/a.tex"));
    }

    [Fact]
    public void FallsBackToTheDiskAndCachesTheResult()
    {
        Write("common/textures/a.tex", "on disk");

        ResourceRegistry registry = CreateRegistry();
        Assert.Equal("on disk", LoadText(registry, "LOCAL:common/textures/a.tex"));
        Assert.Equal(1, registry.Count);

        File.Delete(Path.Combine(_root, "common/textures/a.tex"));
        Assert.Equal("on disk", LoadText(registry, "LOCAL:common/textures/a.tex"));
    }

    [Fact]
    public void AliasDiskCacheFollowsARebinding()
    {
        Write("missions/level1/AI/2220.qvm", "level one");
        Write("missions/level2/AI/2220.qvm", "level two");

        var fileSystem = new VirtualFileSystem();
        fileSystem.RegisterDevice(new LocalFileDevice(_root));
        fileSystem.SetAlias(VirtualFileSystem.MissionAlias, "LOCAL:missions/level1/");
        var registry = new ResourceRegistry(fileSystem);

        Assert.Equal("level one", LoadText(registry, "MISSION:AI/2220.qvm"));

        fileSystem.SetAlias(VirtualFileSystem.MissionAlias, "LOCAL:missions/level2/");

        Assert.Equal("level two", LoadText(registry, "MISSION:AI/2220.qvm"));
        Assert.True(registry.TryGetEntry("LOCAL:missions/level1/AI/2220.qvm", out _));
        Assert.True(registry.TryGetEntry("LOCAL:missions/level2/AI/2220.qvm", out _));
        Assert.False(registry.TryGetEntry("MISSION:AI/2220.qvm", out _));
    }

    [Fact]
    public void ExplodesAnArchiveItLoadsFromDisk()
    {
        byte[] archive = new IlffWriter("IRES")
            .AddName("LOCAL:common/textures/a.tex")
            .AddBody([7, 7, 7])
            .ToArray();
        WriteBytes("common/textures/textures.res", archive);

        ResourceRegistry registry = CreateRegistry();
        registry.Load("LOCAL:common/textures/textures.res");

        Assert.True(registry.TryGetEntry("LOCAL:common/textures/a.tex", out ResourceEntry? entry));
        Assert.Equal([7, 7, 7], entry.Data.ToArray());
    }

    [Fact]
    public void FreeingAnArchiveRemovesItsEntries()
    {
        ResourceRegistry registry = CreateRegistry();
        byte[] archive = new IlffWriter("IRES").AddName("a.tex").AddBody([1]).ToArray();
        registry.Register("LOCAL:pack.res", archive);
        registry.Register("LOCAL:standalone.dat", new byte[] { 9 });

        Assert.True(registry.Free("LOCAL:pack.res"));

        Assert.False(registry.TryGetEntry("a.tex", out _));
        Assert.True(registry.TryGetEntry("LOCAL:standalone.dat", out _));
        Assert.False(registry.Free("LOCAL:pack.res"));
    }

    [Fact]
    public void KeepsTheFirstRegistrationOfADuplicateName()
    {
        ResourceRegistry registry = CreateRegistry();
        registry.Register("LOCAL:a.dat", new byte[] { 1 });
        registry.Register("LOCAL:a.dat", new byte[] { 2 });

        Assert.Equal(1, registry.Count);
        Assert.True(registry.TryGetEntry("LOCAL:a.dat", out ResourceEntry? entry));
        Assert.Equal([1], entry.Data.ToArray());
    }

    [Fact]
    public void CanReplaceEntriesWhenAnArchiveRebindsAResourceNamespace()
    {
        ResourceRegistry registry = CreateRegistry();
        byte[] first = new IlffWriter("IRES")
            .AddName("LOCAL:textures/015_05_1.tex")
            .AddBody([1])
            .ToArray();
        byte[] second = new IlffWriter("IRES")
            .AddName("LOCAL:textures/015_05_1.tex")
            .AddBody([2])
            .ToArray();

        registry.Register("LOCAL:level1/textures/level1.res", first);
        registry.Register("LOCAL:level8/textures/level8.res", second, replaceExisting: true);

        Assert.True(registry.TryGetEntry("LOCAL:textures/015_05_1.tex", out ResourceEntry? entry));
        Assert.Equal([2], entry.Data.ToArray());
    }

    [Fact]
    public void NormalizesBackslashesInNames()
    {
        ResourceRegistry registry = CreateRegistry();
        registry.Register(@"LOCAL:menusystem\mainmenu.qsc", new byte[] { 1 });

        Assert.True(registry.TryGetEntry("LOCAL:menusystem/mainmenu.qsc", out _));
    }

    [Fact]
    public void MissingResourcesAreFatal()
    {
        ResourceRegistry registry = CreateRegistry();

        Assert.False(registry.TryLoad("LOCAL:absent.dat", out _));
        Assert.Throws<EngineFatalException>(() => registry.Load("LOCAL:absent.dat"));
    }

    [Fact]
    public void ACorruptArchiveIsFatal()
    {
        ResourceRegistry registry = CreateRegistry();
        byte[] archive = new IlffWriter("IRES").AddName("a.tex").AddBody([1]).ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(archive.AsSpan(8), 6);

        EngineFatalException error = Assert.Throws<EngineFatalException>(
            () => registry.Register("LOCAL:pack.res", archive));
        Assert.Contains("Error in resource file", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ClearRemovesEverything()
    {
        ResourceRegistry registry = CreateRegistry();
        registry.Register("LOCAL:a.dat", new byte[] { 1 });
        registry.Clear();

        Assert.Equal(0, registry.Count);
    }

    /// <summary>A loose file's override goes in and comes out again when the folder is bypassed.</summary>
    /// <remarks>
    /// The terrain atlases, the sky layers and the menu scripts are loose files, and they are the half of
    /// the installation that never passes through an archive. An archived entry is swapped in place
    /// because the registry is holding the shipped bytes anyway; a loose one has no such copy, so the
    /// reapply forgets it instead and the next load resolves the name again. Without that, a pack went
    /// on to every wall in the level and the ground under it never moved -- in either direction.
    /// </remarks>
    [Fact]
    public void ReapplyingSwapsALooseFileBothWays()
    {
        string overrideRoot = Path.Combine(_root, "overrides");
        Directory.CreateDirectory(Path.Combine(overrideRoot, "missions", "level1", "terrain"));
        File.WriteAllBytes(
            Path.Combine(overrideRoot, "missions", "level1", "terrain", "terrain.tex"),
            [9, 9, 9, 9]);

        Directory.CreateDirectory(Path.Combine(_root, "missions", "level1", "terrain"));
        File.WriteAllBytes(Path.Combine(_root, "missions", "level1", "terrain", "terrain.tex"), [1, 2]);

        ResourceRegistry registry = CreateRegistry();
        ResourceOverrides overrides = new(overrideRoot);
        _ = overrides.Rescan();
        registry.Overrides = overrides;

        const string Name = "LOCAL:missions/level1/terrain/terrain.tex";

        Assert.True(registry.TryLoad(Name, out ReadOnlyMemory<byte> replaced));
        Assert.Equal(new byte[] { 9, 9, 9, 9 }, replaced.ToArray());
        Assert.Equal(1, registry.OverriddenCount);

        overrides.Bypassed = true;
        Assert.Equal(1, registry.ReapplyOverrides());

        Assert.True(registry.TryLoad(Name, out ReadOnlyMemory<byte> shipped));
        Assert.Equal(new byte[] { 1, 2 }, shipped.ToArray());

        overrides.Bypassed = false;
        Assert.Equal(1, registry.ReapplyOverrides());

        Assert.True(registry.TryLoad(Name, out ReadOnlyMemory<byte> again));
        Assert.Equal(new byte[] { 9, 9, 9, 9 }, again.ToArray());
    }

    /// <summary>
    /// An archived entry follows the content layers as they are switched: the top layer's bytes, then the next
    /// layer's, then the game's own, each swapped in place by a reapply and marked with the file it came from.
    /// </summary>
    [Fact]
    public void ReapplyingFollowsTheLayersForAnArchivedEntry()
    {
        foreach ((string layer, byte value) in new[] { ("top", (byte)7), ("bottom", (byte)8) })
        {
            string folder = Path.Combine(_root, layer, "common", "textures");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "a.tex"), [value]);
        }

        ResourceOverrides overrides = new(
        [
            new OverrideLayer("top", "Top", Path.Combine(_root, "top")),
            new OverrideLayer("bottom", "Bottom", Path.Combine(_root, "bottom")),
        ]);
        _ = overrides.Rescan();

        ResourceRegistry registry = CreateRegistry();
        registry.Overrides = overrides;
        byte[] archive = new IlffWriter("IRES").AddName("LOCAL:common/textures/a.tex").AddBody([1, 2, 3]).ToArray();
        registry.Register("LOCAL:common/textures/textures.res", archive);

        const string Name = "LOCAL:common/textures/a.tex";
        Assert.Equal(new byte[] { 7 }, registry.Load(Name).ToArray());
        Assert.True(registry.IsOverridden(Name));
        string? top = registry.OverrideStamp(Name);
        Assert.NotNull(top);
        int generation = registry.OverrideGeneration;
        Assert.Equal(0, registry.ReapplyOverrides());
        Assert.Equal(generation + 1, registry.OverrideGeneration);

        overrides.SetEnabled("top", false, out _);
        Assert.Equal(1, registry.ReapplyOverrides());
        Assert.Equal(generation + 2, registry.OverrideGeneration);
        Assert.Equal([Name], registry.LastReapplied);
        Assert.Equal(new byte[] { 8 }, registry.Load(Name).ToArray());
        Assert.NotEqual(top, registry.OverrideStamp(Name));

        overrides.SetEnabled("bottom", false, out _);
        Assert.Equal(1, registry.ReapplyOverrides());
        Assert.Equal(new byte[] { 1, 2, 3 }, registry.Load(Name).ToArray());
        Assert.False(registry.IsOverridden(Name));
        Assert.Null(registry.OverrideStamp(Name));

        overrides.SetEnabled("top", true, out _);
        Assert.Equal(1, registry.ReapplyOverrides());
        Assert.Equal(new byte[] { 7 }, registry.Load(Name).ToArray());
        Assert.Equal(top, registry.OverrideStamp(Name));
    }

    /// <summary>
    /// An override archive beside a level's own (the editor's project, a mod) both replaces the entries the level ships and
    /// adds the ones it does not: a model made for the level is registered with the archive's own, named as they are.
    /// </summary>
    [Fact]
    public void AnOverrideArchiveAddsTheEntriesTheShippedArchiveLacks()
    {
        string folder = Path.Combine(_root, "project", "missions", "m", "models");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(
            Path.Combine(folder, "m.res"),
            new IlffWriter("IRES").AddName("LOCAL:models/old.mef").AddBody([7]).AddName("LOCAL:models/new.mef").AddBody([9, 9]).ToArray());
        ResourceOverrides overrides = new([new OverrideLayer("project", "Project", Path.Combine(_root, "project"))]);
        _ = overrides.Rescan();

        ResourceRegistry registry = CreateRegistry();
        registry.Overrides = overrides;
        registry.Register("LOCAL:missions/m/models/m.res", new IlffWriter("IRES").AddName("LOCAL:models/old.mef").AddBody([1, 2, 3]).ToArray());

        Assert.Equal(new byte[] { 7 }, registry.Load("LOCAL:models/old.mef").ToArray());
        Assert.True(registry.TryGetEntry("LOCAL:models/new.mef", out ResourceEntry? added));
        Assert.Equal(new byte[] { 9, 9 }, added.Data.ToArray());
        Assert.Equal("LOCAL:missions/m/models/m.res", added.Parent);
        Assert.True(registry.IsOverridden("LOCAL:models/new.mef"));
    }

    private ResourceRegistry CreateRegistry()
    {
        var vfs = new VirtualFileSystem();
        vfs.RegisterDevice(new LocalFileDevice(_root));
        return new ResourceRegistry(vfs);
    }

    private static string LoadText(ResourceRegistry registry, string name) =>
        Encoding.UTF8.GetString(registry.Load(name).Span);

    private void Write(string relativePath, string contents) =>
        WriteBytes(relativePath, Encoding.UTF8.GetBytes(contents));

    private void WriteBytes(string relativePath, byte[] contents)
    {
        string path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, contents);
    }
}
