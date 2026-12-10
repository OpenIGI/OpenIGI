using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>Holds the lying snow to building while it snows, stopping at its depth, and staying put.</summary>
public sealed class SnowCoverStateTests
{
    [Fact]
    public void ItBuildsInProportionToTheSnowfall()
    {
        SnowCoverState full = new();
        SnowCoverState half = new();
        for (int i = 0; i < 60; i++)
        {
            full.Advance(1f, snowfall: 1f, metresPerMinute: 0.01f, maximumMetres: 1f);
            half.Advance(1f, snowfall: 0.5f, metresPerMinute: 0.01f, maximumMetres: 1f);
        }

        Assert.Equal(0.01f, full.DepthMetres, 4);
        Assert.Equal(0.005f, half.DepthMetres, 4);
    }

    [Fact]
    public void ItStopsAtItsDeepestAndKeepsWhatFell()
    {
        SnowCoverState state = new();
        state.Begin(0.3f);
        state.Advance(1f, 1f, 1f, maximumMetres: 0.25f);
        Assert.Equal(0.3f, state.DepthMetres, 4);

        state.Begin(0.2f);
        for (int i = 0; i < 100; i++)
        {
            state.Advance(1f, 1f, 1f, 0.25f);
        }

        Assert.Equal(0.25f, state.DepthMetres, 4);
        state.Advance(1f, snowfall: 0f, 1f, 0.25f);
        Assert.Equal(0.25f, state.DepthMetres, 4);
    }

    [Fact]
    public void AHitchDoesNotBuryTheLevel()
    {
        SnowCoverState state = new();
        state.Advance(600f, 1f, metresPerMinute: 0.6f, maximumMetres: 1f);
        Assert.True(state.DepthMetres <= 0.6f * 2f / 60f + 1e-5f);
    }

    [Fact]
    public void TheCoverIsBareUntilSnowLiesAndWholeOnceItBuries()
    {
        Assert.False(SnowCoverSettings.ForDepth(0f, 1f, 0f, 1f).IsCovered);
        SnowCoverSettings dusting = SnowCoverSettings.ForDepth(0.003f, 3f, 4f, 1f);
        SnowCoverSettings buried = SnowCoverSettings.ForDepth(0.2f, 3f, 4f, 1f);

        SnowCoverSettings full = SnowCoverSettings.ForDepth(SnowCoverSettings.BuriedDepthMetres, 3f, 4f, 1f);

        Assert.True(dusting.Amount > 0f && dusting.Amount < 1f);
        Assert.Equal(1f, full.Amount, 4);
        Assert.False(full.IsDeep);

        // Deeper than a full fall, the level ground is buried with no gaps -- and only then is the trodden
        // sheet drawn, so it never sits as a white square on ground the cover leaves patchy.
        Assert.Equal(SnowCoverSettings.DeepAmount, buried.Amount, 4);
        Assert.True(buried.IsDeep);

        // A five metre-a-second wind towards (0.6, 0.8) leans the snow five-twelfths of the way back into it.
        Assert.Equal(-0.6f * 5f / 12f, buried.LeanX, 4);
        Assert.Equal(-0.8f * 5f / 12f, buried.LeanY, 4);
    }

    [Fact]
    public void TheLeanIsCappedAtAGale()
    {
        (float x, float y) = SnowCoverSettings.Lean(40f, 0f);
        Assert.Equal(-1f, x, 4);
        Assert.Equal(0f, y, 4);
        Assert.Equal((0f, 0f), SnowCoverSettings.Lean(0f, 0f));
    }
}
