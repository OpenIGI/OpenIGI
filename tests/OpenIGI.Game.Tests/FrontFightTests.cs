using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Front;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Face-to-face fights: chains answered in their windows, missed, and blows coming in.</summary>
public sealed class FrontFightTests
{
    private const float Step = 1f / 30f;

    /// <summary>A guard's chain answered in its window goes on to its finish, which puts the guard out once.</summary>
    [Fact]
    public void AnAnsweredChainPutsTheGuardDown()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Guard, low: false, lethal: false);
        List<FrontMoments> seen = Run(fight, answer: FrontKey.Strike);

        Assert.Contains(seen, m => m.HasFlag(FrontMoments.Answered));
        Assert.Single(seen, m => m.HasFlag(FrontMoments.Landed));
        Assert.DoesNotContain(seen, m => m.HasFlag(FrontMoments.Missed) || m.HasFlag(FrontMoments.AttackerHurt));
        Assert.Equal(FrontNode.Done, fight.Node);
        Assert.Equal(CloseCombatOutcome.Unconscious, fight.Outcome);
    }

    /// <summary>A chain left unanswered fails: the guard hits back, and no one goes down.</summary>
    [Fact]
    public void AnUnansweredChainFailsAndTheGuardHitsBack()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Guard, low: true, lethal: false);
        List<FrontMoments> seen = Run(fight, answer: FrontKey.None);

        Assert.Contains(seen, m => m.HasFlag(FrontMoments.Missed));
        Assert.Contains(seen, m => m.HasFlag(FrontMoments.AttackerHurt));
        Assert.DoesNotContain(seen, m => m.HasFlag(FrontMoments.Landed));
        Assert.Equal(FrontNode.Done, fight.Node);
    }

    /// <summary>The wrong key in a chain's window fails it at once, and the right key after it is too late.</summary>
    [Theory]
    [InlineData(FrontKey.Counter)]
    [InlineData(FrontKey.Wrong)]
    public void TheWrongKeyFailsTheWindow(FrontKey wrong)
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Guard, low: false, lethal: false);
        AdvanceToWindow(fight);
        Assert.True(fight.Tick(Step, wrong).HasFlag(FrontMoments.Missed));
        FrontMoments late = fight.Tick(Step, FrontKey.Strike);

        Assert.False(late.HasFlag(FrontMoments.Answered));
        List<FrontMoments> seen = Run(fight, answer: FrontKey.None);
        Assert.DoesNotContain(seen, m => m.HasFlag(FrontMoments.Landed));
        Assert.DoesNotContain(seen, m => m.HasFlag(FrontMoments.Missed));
        Assert.Contains(seen, m => m.HasFlag(FrontMoments.AttackerHurt));
    }

    /// <summary>The right key pressed in the same step as a wrong one still answers the window: the right one is heard first.</summary>
    [Fact]
    public void TheRightKeyWithAWrongOneStillAnswers()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Guard, low: false, lethal: false);
        AdvanceToWindow(fight);

        Assert.True(fight.Tick(Step, FrontKey.Strike | FrontKey.Wrong).HasFlag(FrontMoments.Answered));
    }

    /// <summary>Before a window opens the answer keys do nothing, and in one the attack key neither answers nor fails it.</summary>
    [Fact]
    public void OnlyTheAnswerKeysInAWindowCount()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Guard, low: false, lethal: false);
        Assert.Equal(FrontMoments.None, fight.Tick(Step, FrontKey.Strike | FrontKey.Counter | FrontKey.Wrong) & ~FrontMoments.Hit);
        AdvanceToWindow(fight);

        Assert.Equal(FrontMoments.None, fight.Tick(Step, FrontKey.Attack) & (FrontMoments.Answered | FrontMoments.Missed));
        Assert.Equal(FrontKey.Strike, fight.Wanted);
        Assert.True(fight.Tick(Step, FrontKey.Strike).HasFlag(FrontMoments.Answered));
    }

    /// <summary>A fight's four keys sit on the four movement keys: forward strikes, right counters, left attacks, back answers nothing.</summary>
    [Fact]
    public void TheFightsKeysAreTheMovementKeys()
    {
        Assert.Equal(FrontKey.Strike, FrontKeys.FromMoves(forward: true, right: false, back: false, left: false));
        Assert.Equal(FrontKey.Counter, FrontKeys.FromMoves(forward: false, right: true, back: false, left: false));
        Assert.Equal(FrontKey.Wrong, FrontKeys.FromMoves(forward: false, right: false, back: true, left: false));
        Assert.Equal(FrontKey.Attack, FrontKeys.FromMoves(forward: false, right: false, back: false, left: true));
        Assert.Equal(FrontKey.None, FrontKeys.FromMoves(forward: false, right: false, back: false, left: false));
    }

    /// <summary>A hardened foe shoves a missed chain back and swings: unanswered, the blow lands on the attacker.</summary>
    [Fact]
    public void AHeavyShovesBackAndSwings()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Heavy, low: false, lethal: false);
        bool countered = false;
        for (int tick = 0; tick < 2000 && fight.Node != FrontNode.Done; tick++)
        {
            fight.Tick(Step, FrontKey.None);
            countered |= fight.Node == FrontNode.Counter;
        }

        Assert.True(countered);
        Assert.Equal(FrontNode.Done, fight.Node);
    }

    /// <summary>A blow coming in is turned aside by the counter key in its window; missed, it lands on the attacker.</summary>
    [Fact]
    public void AnIncomingBlowIsCounteredOrLands()
    {
        FrontFight countered = FrontFight.Incoming(FrontFoe.Guard, FrontSide.Left);
        Assert.True(countered.Tick(Step, FrontKey.Counter).HasFlag(FrontMoments.Answered));
        List<FrontMoments> after = Run(countered, answer: FrontKey.None);
        Assert.DoesNotContain(after, m => m.HasFlag(FrontMoments.AttackerHurt));

        FrontFight missed = FrontFight.Incoming(FrontFoe.Guard, FrontSide.Right);
        List<FrontMoments> seen = Run(missed, answer: FrontKey.None);
        Assert.Contains(seen, m => m.HasFlag(FrontMoments.Missed));
        Assert.Contains(seen, m => m.HasFlag(FrontMoments.AttackerHurt));
    }

    /// <summary>A civilian goes down to a single blow, with no window to answer.</summary>
    [Fact]
    public void ACivilianGoesDownToOneBlow()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Civilian, low: false, lethal: true, round: 2);
        List<FrontMoments> seen = Run(fight, answer: FrontKey.None);

        Assert.Single(seen, m => m.HasFlag(FrontMoments.Landed));
        Assert.Equal(CloseCombatOutcome.Dead, fight.Outcome);
    }

    /// <summary>With control back after a fail, the attack key starts the next chain against the same foe.</summary>
    [Fact]
    public void ControlBackAfterAFailStartsTheNextChain()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Guard, low: false, lethal: false);
        for (int tick = 0; tick < 2000 && !(fight.Node == FrontNode.Fail && fight.AttackerControls); tick++)
        {
            fight.Tick(Step, FrontKey.None);
        }

        FrontMoments moments = fight.Tick(Step, FrontKey.Attack);

        Assert.True(moments.HasFlag(FrontMoments.Chained));
        Assert.Equal(FrontNode.Attack, fight.Node);
        Assert.Equal(1, fight.Round);
        Assert.True(fight.Low);
    }

    // Runs a fight to its end, pressing the answer into every window that wants it.
    private static List<FrontMoments> Run(FrontFight fight, FrontKey answer)
    {
        List<FrontMoments> seen = [];
        for (int tick = 0; tick < 2000 && fight.Node != FrontNode.Done; tick++)
        {
            FrontKey press = answer != FrontKey.None && fight.Wanted == answer ? answer : FrontKey.None;
            seen.Add(fight.Tick(Step, press));
        }

        return seen;
    }

    private static void AdvanceToWindow(FrontFight fight)
    {
        for (int tick = 0; tick < 2000 && fight.Wanted == FrontKey.None; tick++)
        {
            fight.Tick(Step, FrontKey.None);
        }
    }
}
