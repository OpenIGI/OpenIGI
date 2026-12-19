using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// A guard's fight from cover: behind it half a second, longer for a turn to make; out for three tenths at least and as long as
/// he fired lately; reloading behind it; the trigger held till he is all the way out; and a friend's order kept to.
/// </summary>
public sealed class CoverPeekTests
{
    private static readonly StealthTuning Tuning = new();

    /// <summary>Into cover he gets behind it, waits half a second, then looks out.</summary>
    [Fact]
    public void Behind_cover_he_waits_half_a_second_then_looks_out()
    {
        CoverPeek peek = new(Tuning);
        peek.Take(PeekKind.Over, 10);

        Assert.Equal(PeekStance.In, peek.Stance);
        Assert.Equal(PeekStance.In, Run(peek, 11, 10 + Tuning.PeekWaitTicks - 1, Facing()));
        Assert.Equal(PeekStance.Out, Run(peek, 10 + Tuning.PeekWaitTicks, 10 + Tuning.PeekWaitTicks, Facing()));
    }

    /// <summary>Facing well away from the enemy, he waits longer behind it -- four seconds a unit of turn, four thirds of a second at most.</summary>
    [Fact]
    public void A_turn_to_make_keeps_him_behind_cover_longer()
    {
        CoverPeek peek = OutAt(0);
        int back = Tuning.PeekOutTicks + 1;
        Run(peek, back, back, Facing(cosine: 0.75f));

        Assert.Equal(PeekStance.In, peek.Stance);
        Assert.Equal(PeekStance.In, Run(peek, back + 1, back + 29, Facing(cosine: 0.75f)));
        Assert.Equal(PeekStance.Out, Run(peek, back + 30, back + 30, Facing(cosine: 0.75f)));

        CoverPeek away = OutAt(0);
        Run(away, back, back, Facing(cosine: -1f));
        Assert.Equal(PeekStance.In, Run(away, back + 1, back + Tuning.PeekLongestWaitTicks - 1, Facing(cosine: -1f)));
        Assert.Equal(PeekStance.Out, Run(away, back + Tuning.PeekLongestWaitTicks, back + Tuning.PeekLongestWaitTicks, Facing(cosine: -1f)));
    }

    /// <summary>With a fifth of his clip or less he stays behind cover to reload, and looks out once he has.</summary>
    [Fact]
    public void Low_on_rounds_he_reloads_behind_cover()
    {
        CoverPeek peek = new(Tuning);
        peek.Take(PeekKind.Left, 0);

        Assert.Equal(PeekStance.In, Run(peek, 1, 60, new PeekSituation(0, 0.2f, Reloading: false, -1, 1f)));
        Assert.Equal(PeekStance.In, Run(peek, 61, 90, new PeekSituation(0, 0.5f, Reloading: true, -1, 1f)));
        Assert.Equal(PeekStance.Out, Run(peek, 91, 91, Facing()));
    }

    /// <summary>Out, and not firing, he stays three tenths of a second and gets back behind cover.</summary>
    [Fact]
    public void Out_and_not_firing_he_looks_three_tenths_of_a_second()
    {
        CoverPeek peek = OutAt(0);

        Assert.Equal(PeekStance.Out, Run(peek, 1, Tuning.PeekOutTicks, Facing()));
        Assert.Equal(PeekStance.In, Run(peek, Tuning.PeekOutTicks + 1, Tuning.PeekOutTicks + 1, Facing()));
    }

    /// <summary>Out and firing, he stays out till five seconds after his last shot.</summary>
    [Fact]
    public void Out_and_firing_he_stays_out_five_seconds_past_his_last_shot()
    {
        CoverPeek peek = OutAt(0);
        const int lastShot = 20;

        Assert.Equal(PeekStance.Out, Run(peek, 1, lastShot + Tuning.PeekFiringTicks, Facing(lastShot)));
        Assert.Equal(PeekStance.In, Run(peek, lastShot + Tuning.PeekFiringTicks + 1, lastShot + Tuning.PeekFiringTicks + 1, Facing(lastShot)));
    }

    /// <summary>Out of rounds while out, he gets back behind cover to reload.</summary>
    [Fact]
    public void Reloading_out_of_cover_he_gets_back_behind_it()
    {
        CoverPeek peek = OutAt(0);

        Run(peek, 1, 1, new PeekSituation(1, 0f, Reloading: true, 0, 1f));

        Assert.Equal(PeekStance.In, peek.Stance);
    }

    /// <summary>His trigger is held while he is behind cover and while he comes out of it, till he is all the way out.</summary>
    [Fact]
    public void His_trigger_is_held_till_he_is_all_the_way_out()
    {
        CoverPeek peek = new(Tuning);
        peek.Take(PeekKind.Right, 0);
        int out_ = Tuning.PeekWaitTicks;
        Run(peek, out_, out_, Facing());

        Assert.True(peek.Hidden(out_ - 1));
        Assert.True(peek.Hidden(out_ + Tuning.PeekMoveTicks - 1));
        Assert.False(peek.Hidden(out_ + Tuning.PeekMoveTicks));
        Assert.Equal(new BodyPeek(PeekKind.Right, 1f), peek.Pose(out_ + Tuning.PeekMoveTicks));
        Assert.Equal(0.5f, peek.AmountAt(out_ + (Tuning.PeekMoveTicks / 2)), 0.01f);
    }

    /// <summary>Leaving cover he stands up out of it, and once he has, his body shows no peek and nothing holds his trigger.</summary>
    [Fact]
    public void Leaving_cover_he_stands_up_out_of_it()
    {
        CoverPeek peek = new(Tuning);
        peek.Take(PeekKind.Over, 0);

        peek.Leave(5);

        Assert.False(peek.InCover);
        Assert.False(peek.Hidden(5));
        Assert.Equal(PeekKind.Over, peek.Pose(6).Kind);
        Assert.Equal(default, peek.Pose(5 + Tuning.PeekMoveTicks));
    }

    /// <summary>A stance a friend orders is kept, whatever he would do, till the order runs out.</summary>
    [Fact]
    public void An_ordered_stance_is_kept_till_it_runs_out()
    {
        CoverPeek peek = new(Tuning);
        peek.Take(PeekKind.Over, 0);

        peek.Hold(PeekStance.In, 1, 90);

        Assert.Equal(PeekStance.In, Run(peek, 2, 90, Facing()));
        Assert.True(peek.Held(90));
        Assert.False(peek.Held(91));
        Assert.Equal(PeekStance.Out, Run(peek, 91, 91, Facing()));
    }

    /// <summary>A new way to peek from the same spot -- the enemy gone round the other side -- starts him behind cover again.</summary>
    [Fact]
    public void A_new_way_to_peek_starts_him_behind_cover_again()
    {
        CoverPeek peek = OutAt(0);

        peek.Take(PeekKind.Left, 5);
        Assert.Equal(PeekStance.In, peek.Stance);
        Assert.Equal(PeekKind.Left, peek.Kind);

        peek.Take(PeekKind.Left, 6);
        Assert.Equal(5, peek.StanceTick);
    }

    // A guard just looked out of low cover at a tick.
    private static CoverPeek OutAt(int tick)
    {
        CoverPeek peek = new(Tuning);
        peek.Take(PeekKind.Over, tick - Tuning.PeekWaitTicks);
        Run(peek, tick, tick, Facing());
        Assert.Equal(PeekStance.Out, peek.Stance);
        Assert.Equal(tick, peek.StanceTick);
        return peek;
    }

    // A full clip, facing the enemy (or turned from him), never fired or last fired at a tick.
    private static PeekSituation Facing(int lastShot = -1, float cosine = 1f) => new(0, 1f, Reloading: false, lastShot, cosine);

    // Ticks the peek from one tick to another, inclusive, in a situation; returns the stance at the end.
    private static PeekStance Run(CoverPeek peek, int from, int to, PeekSituation situation)
    {
        for (int tick = from; tick <= to; tick++)
        {
            peek.Update(situation with { Tick = tick });
        }

        return peek.Stance;
    }
}
