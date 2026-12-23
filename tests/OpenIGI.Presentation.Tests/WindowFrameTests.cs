using System.Security.Cryptography;
using System.Text.Json;
using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;
using OpenIGI.Presentation.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class WindowFrameTests
{
    private static readonly int[] Crossbar = [0, 2, 4, 1];

    private static WindowFrame Frame(int barWidth = 2)
    {
        byte[] source = [10, 20];
        return new WindowFrame(JsonSerializer.SerializeToElement(new
        {
            Source = Convert.ToHexString(SHA256.HashData(source)),
            Width = 4,
            Height = 4,
            PaneAlpha = 72,
            BarsXYWH = new[] { new[] { 0, 0, barWidth, 4 }, Crossbar },
        }));
    }

    [Fact]
    public void RequiresExactArtworkAndSize()
    {
        WindowFrame frame = Frame();
        Assert.True(frame.Matches([10, 20], 4, 4));
        Assert.False(frame.Matches([10, 21], 4, 4));
        Assert.False(frame.Matches([10, 20], 2, 4));
        Assert.False(frame.Matches([10, 20], 4, 2));
        Assert.Throws<InvalidDataException>(() => Frame(5));
    }

    [Fact]
    public void RebuildsBarsAndMipsWithoutChangingTheOriginalOrRecolouringGlass()
    {
        var frame = Frame();
        var colour = Bgra32.FromRgba(17, 119, 89, 249);
        var original = TextureImage.FromPixels(4, 4, Enumerable.Repeat(colour, 16).ToArray()).WithMipChain();
        var result = frame.Apply(original);
        for (int i = 0; i < 16; i++)
        {
            Assert.Equal(colour, original.GetLevel(0)[i]);
            bool solid = i % 4 < 2 || i / 4 == 2;
            Assert.Equal(colour.WithAlpha(solid ? (byte)255 : (byte)72), result.GetLevel(0)[i]);
        }

        Assert.Equal(3, result.MipLevels);
        Assert.Equal(255, result.GetLevel(1)[0].A);
        Assert.Equal(72, result.GetLevel(1)[1].A);
        Assert.Equal(249, original.GetLevel(1)[0].A);
        var scaled = TextureImage.FromPixels(1, 1, [colour]);
        Assert.Same(scaled, frame.Apply(scaled));
    }
}
