using OpenIGI.Formats.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Formats.Tests;

/// <summary>Round-trips <see cref="MtpWriter"/> through <see cref="MtpPack"/>, and rebuilds the game's own packs.</summary>
public sealed class MtpWriterTests
{
    [Fact]
    public void A_pack_of_models_reads_back_with_each_instance_on_its_textures()
    {
        MtpContents contents = MtpContents.ForModels(
            [("cs_0001", [0, 1]), ("cs_0002", [1]), ("cs_prop7", [2, 0, 1])],
            ["cs_t0000", "cs_t0001", "cs_t0002"]);

        MtpPack pack = MtpPack.Read(MtpWriter.Write(contents));

        Assert.Equal(["cs_0001", "cs_0002", "cs_prop7"], pack.ModelNames);
        Assert.Equal(["cs_t0000", "cs_t0001", "cs_t0002"], pack.TextureNames);
        Assert.Equal(3, pack.Instances.Count);
        Assert.Equal("cs_prop7", pack.Instances[2].Name);
        Assert.Equal(2, pack.Instances[2].Model.Index);
        Assert.True(pack.TryGetTextureName(pack.Instances[2], 0, out string? first));
        Assert.Equal("cs_t0002", first);
        Assert.True(pack.TryGetTextureName(pack.Instances[0], 1, out string? second));
        Assert.Equal("cs_t0001", second);
        Assert.All(pack.Materials, static m => Assert.True(m.Palette.IsNone));
    }

    [Fact]
    public void An_empty_pack_still_reads()
    {
        MtpPack pack = MtpPack.Read(MtpWriter.Write(MtpContents.ForModels([], [])));

        Assert.Empty(pack.ModelNames);
        Assert.Empty(pack.Instances);
    }

    [RequiresGameDataFact]
    public void Every_retail_pack_writes_back_byte_for_byte()
    {
        IReadOnlyList<string> packs = GameData.EnumerateFiles("*.mtp");
        Assert.NotEmpty(packs);
        foreach (string path in packs)
        {
            byte[] original = File.ReadAllBytes(path);
            byte[] written = MtpWriter.Write(MtpContents.From(MtpPack.Read(original)));
            Assert.True(original.AsSpan().SequenceEqual(written), $"{Path.GetFileName(path)} differs ({original.Length} vs {written.Length} bytes)");
        }
    }
}
