using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.CloseCombat.Front;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>A fight slows the world through a window to answer, and gives the clock back the moment it is answered.</summary>
public sealed class FrontSlowMotionTests
{
    private const float Step = 1f / 30f;
    private const float Stretch = 1.8f;

    /// <summary>From the blow's commit, the rest of the chain's window is slowed to last the stretch; before it the clock runs.</summary>
    [Fact]
    public void AChainsWindowIsStretchedFromItsCommit()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Guard, low: false, lethal: false);
        Assert.Equal(1f, FrontSlowMotion.Scale(fight, Stretch));

        MotionEvent window = ToWindow(fight);
        float commit = window.At;
        foreach (MotionEvent mark in fight.Take.Marks)
        {
            if (mark.Kind == MotionEventKind.Commit && mark.At >= window.At && mark.At <= window.End)
            {
                commit = mark.At;
            }
        }

        while (fight.Progress < commit)
        {
            fight.Tick(Step, FrontKey.None);
        }

        float expected = Math.Clamp((window.End - commit) * fight.Take.Seconds / Stretch, 0.01f, 1f);
        Assert.Equal(expected, FrontSlowMotion.Scale(fight, Stretch), 4);
        Assert.True(expected < 1f, "a window shorter than the stretch is slowed");
    }

    /// <summary>The answer gives the clock straight back.</summary>
    [Fact]
    public void TheAnswerGivesTheClockBack()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Guard, low: false, lethal: false);
        ToWindow(fight);
        fight.Tick(Step, FrontKey.Strike);

        Assert.Equal(1f, FrontSlowMotion.Scale(fight, Stretch));
    }

    /// <summary>A blow coming in is slowed from the take's start through its window, and never sped up.</summary>
    [Fact]
    public void ABlowComingInIsSlowedThroughItsWindow()
    {
        FrontFight fight = FrontFight.Incoming(FrontFoe.Guard, FrontSide.Front);
        MotionEvent window = ToWindow(fight);

        float expected = Math.Min(1f, (window.End - window.At) * fight.Take.Seconds / Stretch);
        Assert.Equal(expected, FrontSlowMotion.Scale(fight, Stretch), 4);
    }

    /// <summary>With the slowing off, and with no fight, the clock runs at speed.</summary>
    [Fact]
    public void OffOrIdleTheClockRuns()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Guard, low: false, lethal: false);
        ToWindow(fight);

        Assert.Equal(1f, FrontSlowMotion.Scale(fight, 0f));
        Assert.Equal(1f, FrontSlowMotion.Scale(null, Stretch));
    }

    // Runs the fight on, unanswered, until a window opens, and gets it.
    private static MotionEvent ToWindow(FrontFight fight)
    {
        for (int tick = 0; tick < 600 && fight.Wanted == FrontKey.None; tick++)
        {
            fight.Tick(Step, FrontKey.None);
        }

        Assert.NotEqual(FrontKey.None, fight.Wanted);
        foreach (MotionEvent mark in fight.Take.Marks)
        {
            if (mark.Kind == MotionEventKind.Window && mark.Spans(fight.Progress))
            {
                return mark;
            }
        }

        throw new InvalidOperationException("No window open.");
    }
}
