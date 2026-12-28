using System.Buffers.Binary;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.World;
using OpenIGI.Game.Igi2.World;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

public sealed class Igi2TerrainOverrideTests
{
    [Fact]
    public void The_level_terrain_uses_the_mounted_height_material_and_light_then_restores_the_originals()
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory();
        try
        {
            VirtualFileSystem files = new();
            files.RegisterDevice(new LocalFileDevice(temporary.FullName));
            files.SetAlias(VirtualFileSystem.MissionAlias, "LOCAL:level/");
            ResourceOverrides overrides = new(Path.Combine(temporary.FullName, "layer"));
            string maps = Directory.CreateDirectory(Path.Combine(temporary.FullName, "layer", "level", "heightmaps")).FullName;
            File.WriteAllBytes(Path.Combine(maps, "heightmaps.res"), Archive(320, 9));
            overrides.Rescan();
            ResourceRegistry resources = new(files) { Overrides = overrides };
            resources.Register("LOCAL:level/heightmaps/heightmaps.res", Archive(80, 2));
            CheckTile(resources, 320, 9);

            overrides.Bypassed = true;
            resources.ReapplyOverrides();
            CheckTile(resources, 80, 2);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static void CheckTile(ResourceRegistry resources, float height, byte material)
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        GameTask root = tree.New(null, types.Register<ContainerTask>("Container"));
        var map = (TerrainMapTask)tree.New(root, types.Register<TerrainMapTask>(TerrainMapTask.TypeName));
        map.WorldWidth = map.WorldHeight = 1;
        Igi2TerrainSurface surface = Igi2TerrainSurface.Build(root, resources);
        Assert.Same(surface, Igi2TerrainSurface.Build(root, resources));
        Igi2TerrainTile tile = Assert.Single(surface.Tiles);
        Assert.Equal(height, tile.HeightAt(0, 0));
        Assert.Equal(material, tile.MaterialAt(0, 0));
        Assert.Equal(material, tile.LightAt(0, 0).B);
    }

    private static byte[] Archive(float height, byte material) => IresWriter.Write(
    [
        new("MISSION:heightmaps/heightmap000.thm", IresEntryKind.Body, Map(Igi2TerrainMapKind.Height, BitConverter.GetBytes(height))),
        new("MISSION:heightmaps/heightmap000.tmm", IresEntryKind.Body, Map(Igi2TerrainMapKind.Material, [material])),
        new("MISSION:heightmaps/heightmap000.tlm", IresEntryKind.Body, Map(Igi2TerrainMapKind.Light, [material, 0, 0, 255])),
    ]);

    private static byte[] Map(Igi2TerrainMapKind kind, ReadOnlySpan<byte> sample)
    {
        int header = Igi2TerrainMap.HeaderSizeOf(kind);
        byte[] bytes = new byte[header + sample.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, Igi2TerrainMap.VersionWord);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(32), (int)kind);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(header - 8), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(header - 4), 1);
        sample.CopyTo(bytes.AsSpan(header));
        return bytes;
    }
}
