using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;
using OpenIGI.Presentation.Rendering;
using Xunit;

namespace OpenIGI.Desktop.Tests;

public sealed class HdFrameMaskTests
{
    [Fact]
    public void DeskLampRodsStayOpaqueWithAClearGapAcrossMipLevels()
    {
        var frames = WindowFrame.Load(NullLogger.Instance);
        var rods = frames["216_06_1_argb8888"];
        Assert.True(rods.IsCutout);
        Assert.False(frames["400_15_1_argb8888"].IsCutout);
        var colour = Bgra32.FromRgba(31, 32, 33, 128);
        var original = TextureImage.FromPixels(256, 64, Enumerable.Repeat(colour, 256 * 64).ToArray()).WithMipChain();
        var corrected = rods.Apply(original);
        for (int level = 0; level <= 5; level++)
        {
            int width = 256 >> level;
            var pixels = corrected.GetLevel(level);
            for (int row = 0; row < pixels.Length; row += width)
            {
                Assert.Equal(colour.WithAlpha(255), pixels[row + (width / 8)]);
                Assert.Equal(0, pixels[row + (width / 2)].A);
                Assert.Equal(colour.WithAlpha(255), pixels[row + width - 1 - (width / 8)]);
            }
        }
    }

    [Fact]
    public void WatchtowerKeepsBothBraceStripsAndTheirOpenInterior()
    {
        var frame = WindowFrame.Load(NullLogger.Instance)["405_01_1_argb8888"];
        Assert.True(frame.IsCutout);
        var colour = Bgra32.FromRgba(54, 51, 42, 128);
        var original = TextureImage.FromPixels(512, 512, Enumerable.Repeat(colour, 512 * 512).ToArray()).WithMipChain();
        var corrected = frame.Apply(original);
        var top = corrected.GetLevel(0);
        Assert.Equal(255, top[(35 * 512) + 511].A);
        Assert.Equal(255, top[(511 * 512) + 35].A);
        Assert.Equal(0, top[(36 * 512) + 36].A);

        for (int level = 0; level <= 5; level++)
        {
            int width = 512 >> level;
            var pixels = corrected.GetLevel(level);
            Assert.Equal(colour.WithAlpha(255), pixels[width - 1]);
            Assert.Equal(colour.WithAlpha(255), pixels[(width - 1) * width]);
            Assert.Equal(0, pixels[^1].A);
        }
    }
}
