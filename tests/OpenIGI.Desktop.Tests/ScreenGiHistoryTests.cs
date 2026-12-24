using OpenIGI.Core.Numerics;
using OpenIGI.Host.Lighting;
using OpenIGI.Rendering;
using Xunit;

namespace OpenIGI.Desktop.Tests;

public sealed class ScreenGiHistoryTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Only_a_stationary_view_can_reuse_a_probe_grid(int cadence)
    {
        Matrix3f facing = Matrix3f.Identity;
        Vector3f eye = new(1f, 2f, 3f);
        DepthUnprojection lens = new(1f, 1.5f, 0.1f, 500f);
        ScreenGiHistory history = new()
        {
            PrevWorldToView = facing,
            PrevCameraToCache = eye,
            PrevUnprojection = lens,
            CadenceCursor = 1,
        };

        Assert.True(history.NeedsTrace(facing, eye, lens, cadence));
        history.HasHistory = true;
        Assert.False(history.NeedsTrace(facing, eye, lens, cadence));
        Assert.True(history.NeedsTrace(Matrix3f.RotationZ(0.01f), eye, lens, cadence));
        Assert.True(history.NeedsTrace(facing, new Vector3f(1f, 2.01f, 3f), lens, cadence));
        Assert.True(history.NeedsTrace(facing, eye, lens with { XScale = 1.01f }, cadence));
        history.CadenceCursor = cadence;
        Assert.True(history.NeedsTrace(facing, eye, lens, cadence));
    }
}
