using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;
using OpenIGI.Import.Igi1;
using Xunit;

namespace OpenIGI.Import.Tests;

public sealed class TextureUpscaleTests
{
    [Theory]
    [InlineData(64, 64, 512, 4)]
    [InlineData(128, 256, 512, 2)]
    [InlineData(256, 128, 512, 2)]
    [InlineData(512, 512, 512, 1)]
    [InlineData(64, 64, 0, 1)]
    public void A_small_picture_is_doubled_towards_the_size_no_more_than_four_times(int width, int height, int reach, int factor) =>
        Assert.Equal(factor, TextureUpscale.FactorFor(width, height, reach));

    [Fact]
    public void A_flat_picture_stays_flat_and_wraps_without_a_seam()
    {
        TextureImage flat = Picture(8, 8, static (_, _) => Bgra32.FromRgb(120, 90, 60));

        TextureImage big = TextureUpscale.Enlarge(flat, 4);

        Assert.Equal((32, 32), (big.Width, big.Height));
        Assert.All(big.Pixels.ToArray(), static p => Assert.Equal(Bgra32.FromRgb(120, 90, 60), p));
    }

    [Fact]
    public void A_cut_out_stays_cut_out_with_no_half_clear_edge()
    {
        TextureImage fence = Picture(8, 8, static (x, _) => x % 2 == 0 ? new Bgra32(0, 0, 0, 0) : Bgra32.FromRgb(90, 90, 90));

        TextureImage big = TextureUpscale.Enlarge(fence, 2);

        Assert.All(big.Pixels.ToArray(), static p => Assert.True(p.A is 0 or 255));
        Assert.Contains(big.Pixels.ToArray(), static p => p.A == 0);
        Assert.Contains(big.Pixels.ToArray(), static p => p.A == 255);
    }

    private static TextureImage Picture(int w, int h, Func<int, int, Bgra32> at)
    {
        Bgra32[] pixels = new Bgra32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                pixels[(y * w) + x] = at(x, y);
            }
        }

        return TextureImage.FromPixels(w, h, pixels);
    }
}
