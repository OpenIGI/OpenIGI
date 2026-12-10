using OpenIGI.Core.Numerics;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>Presses tracks into the snow, keeps them across the level, and lets the falling snow fill them.</summary>
public sealed class SnowPrintsTests
{
    private static readonly Vector3d Eye = new(6000.6, -13636.0, 42581.3);

    private static SnowPrints Trodden()
    {
        SnowPrints prints = new() { Enabled = true, DepthMetres = 0.08f, RefillPerSecond = 0.012f };
        prints.Update(Eye, 0f);
        return prints;
    }

    private static float HeightAt(SnowPrints prints, double x, double y) =>
        prints.Field.HeightAt(SnowPrintField.CellOf(x), SnowPrintField.CellOf(y));

    [Fact]
    public void ABootPressesAHollowWithARimRoundIt()
    {
        SnowPrints prints = Trodden();
        prints.Boot(Eye, heading: 0f);

        Assert.InRange(HeightAt(prints, Eye.X, Eye.Y), -0.06f, -0.03f); // the sole packs about half the snow down, not to the ground
        Assert.True(HeightAt(prints, Eye.X, Eye.Y + 0.065 + 0.025) > 0.002f, "the snow pushed out stands as a rim");
        Assert.Equal(0f, HeightAt(prints, Eye.X + 1.0, Eye.Y));
    }

    [Fact]
    public void APrintIsNoDeeperThanTheSnow()
    {
        SnowPrints prints = Trodden();
        prints.DepthMetres = 0.03f;
        prints.Boot(Eye, 0f);

        Assert.InRange(HeightAt(prints, Eye.X, Eye.Y), -0.0301f, -0.01f);
    }

    [Fact]
    public void TheFallingSnowFillsAPrintIn()
    {
        SnowPrints prints = Trodden();
        prints.RefillPerSecond = 0.5f;
        prints.Boot(Eye, 0f);
        float fresh = HeightAt(prints, Eye.X, Eye.Y);

        for (int i = 0; i < 40; i++)
        {
            prints.Update(Eye, 0.25f);
        }

        Assert.True(HeightAt(prints, Eye.X, Eye.Y) > fresh * 0.01f, "a print fills back to the cover");
        Assert.Equal(0, prints.Marks);
    }

    [Fact]
    public void APrintIsStillThereWhenTheWalkerComesBack()
    {
        SnowPrints prints = Trodden();
        prints.Boot(Eye, 0f);
        float made = HeightAt(prints, Eye.X, Eye.Y);

        // Far enough that the window leaves the print behind altogether, then back.
        Vector3d away = new(Eye.X + 200.0, Eye.Y, Eye.Z);
        prints.Update(away, 0f);
        Assert.False(prints.Field.Holds(SnowPrintField.CellOf(Eye.X), SnowPrintField.CellOf(Eye.Y)));

        prints.Update(Eye, 0f);
        Assert.Equal(made, HeightAt(prints, Eye.X, Eye.Y), 3);
    }

    [Fact]
    public void WalkingOnKeepsThePrintsAlreadyMadeAndCopiesNothingThatDidNotChange()
    {
        SnowPrints prints = Trodden();
        prints.Boot(Eye, 0f);
        float made = HeightAt(prints, Eye.X, Eye.Y);
        int origin = prints.Field.OriginX;
        prints.Field.ClearDirty();

        Vector3d on = new(Eye.X + 10.0, Eye.Y, Eye.Z);
        prints.Update(on, 0f);

        Assert.NotEqual(origin, prints.Field.OriginX);
        Assert.Equal(made, HeightAt(prints, Eye.X, Eye.Y));

        // The strip walked into held nothing, so there is nothing to copy.
        Assert.Empty(prints.Field.DirtyTiles);
    }

    [Fact]
    public void APrintIsKeptWithTheHeightOfTheSurfaceItWasMadeOn()
    {
        SnowPrints prints = Trodden();
        prints.Boot(Eye, 0f);

        Half[] tile = new Half[SnowPrintField.TileCells * SnowPrintField.TileCells * SnowPrintField.Channels];
        int cellX = SnowPrintField.CellOf(Eye.X);
        int cellY = SnowPrintField.CellOf(Eye.Y);
        int wrapX = ((cellX % SnowPrintField.Size) + SnowPrintField.Size) % SnowPrintField.Size;
        int wrapY = ((cellY % SnowPrintField.Size) + SnowPrintField.Size) % SnowPrintField.Size;
        int index = ((wrapY / SnowPrintField.TileCells) * SnowPrintField.Tiles) + (wrapX / SnowPrintField.TileCells);
        prints.Field.CopyTile(index, tile);

        int t = (((wrapY % SnowPrintField.TileCells) * SnowPrintField.TileCells) + (wrapX % SnowPrintField.TileCells)) * SnowPrintField.Channels;
        double z = prints.Field.BaseZ + ((float)tile[t + 1] * SnowPrintField.CoarseStepMetres) + (float)tile[t + 2];
        Assert.Equal(Eye.Z, z, 2);
        Assert.Equal(1f, (float)tile[t + 3]);
    }

    [Fact]
    public void AWalkerLeavesABootEveryStride()
    {
        SnowPrints prints = Trodden();
        object walker = new();
        for (int i = 0; i <= 10; i++)
        {
            prints.Footprints.BeginFrame();
            prints.Footprints.Walker(walker, new Vector3d(Eye.X + (i * 0.4), Eye.Y, Eye.Z), dead: false, facing: 0f, prints);
            prints.Footprints.EndFrame();
        }

        Assert.InRange(prints.Marks, 4, 6);
    }
}
