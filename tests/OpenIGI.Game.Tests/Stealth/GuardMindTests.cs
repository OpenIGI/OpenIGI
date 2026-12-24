using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>One guard's modern mind climbing and leaving its ladder, driven against a guard that only records its orders.</summary>
public sealed class GuardMindTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;

    /// <summary>
    /// Someone more than half made out and then lost takes him from his script to look, then to go and see; nothing more, and he
    /// goes back to it. While he still watches them he stays at his business.
    /// </summary>
    [Fact]
    public void AGlimpseMakesHimLookGoAndGiveItUp()
    {
        (GuardMind mind, Recorder guard) = Make();
        int tick = Glimpse(mind, 40);
        Assert.Equal(StealthTier.Unaware, mind.Tier);
        for (int end = tick + 30; mind.Tier == StealthTier.Unaware && tick < end;)
        {
            mind.Think(++tick);
        }

        Assert.Equal(StealthTier.Suspicious, mind.Tier);
        Assert.Equal(1, guard.TakenOver);
        Assert.True(mind.HoldsScript);

        // Gone from sight: he looks, goes to see, looks about and gives up.
        for (int end = tick + 900; tick < end && mind.Tier != StealthTier.Unaware; tick++)
        {
            mind.Think(tick);
        }

        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.Equal(1, guard.HandedBack);
        Assert.True(guard.Moves > 0);
        Assert.True(guard.Looks > 1);
        Assert.False(mind.HoldsScript);
    }

    [Fact]
    public void ABriefOcclusionLeavesTimeForAnotherSightSweep()
    {
        (GuardMind mind, Recorder guard) = Make();
        int tick = Glimpse(mind, 40);
        for (int end = tick + 38; tick < end;)
        {
            mind.Think(++tick);
        }

        Assert.Equal(StealthStep.Notice, mind.Step);
        Assert.Equal(0, guard.Moves);
        Assert.True(guard.Looks > 0);
    }

    [Fact]
    public void ReacquiringAGlimpseStopsAnApproachBeforeItTurnsHimAway()
    {
        (GuardMind mind, Recorder guard) = Make();
        int tick = Glimpse(mind, 40);
        while (tick < 120 && mind.Step != StealthStep.Approach)
        {
            mind.Think(++tick);
        }

        Assert.Equal(StealthStep.Approach, mind.Step);
        for (int end = tick + 80; tick < end && mind.Tier != StealthTier.Combat;)
        {
            tick++;
            if (tick % 4 == 0 || mind.Step == StealthStep.Approach)
            {
                mind.Observe(Seen(15, 0.6f), tick);
            }

            mind.Think(tick);
            Assert.Equal(0, guard.Moves);
        }

        Assert.Equal(StealthTier.Combat, mind.Tier);
    }

    /// <summary>Someone less than half made out and then lost is nothing to him.</summary>
    [Fact]
    public void LessThanHalfSeenIsNothing()
    {
        (GuardMind mind, Recorder guard) = Make();
        for (int tick = Glimpse(mind, 20); tick < 200;)
        {
            mind.Think(++tick);
        }

        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.Equal(0, guard.TakenOver);
    }

    /// <summary>Having gone to look into one glimpse, a second straight after is let go: he is not sent about every few seconds.</summary>
    [Fact]
    public void AGlimpseStraightAfterAnotherIsLetGo()
    {
        (GuardMind mind, _) = Make();
        int tick = Glimpse(mind, 40);
        for (int end = tick + 30; mind.Tier == StealthTier.Unaware && tick < end;)
        {
            mind.Think(++tick);
        }

        Assert.Equal(StealthTier.Suspicious, mind.Tier);

        // Seen again at once, short of sure, and lost again: within the rest it is no second thing to him, and he does not search.
        tick = Glimpse(mind, 8, from: tick, metres: 18);
        for (int end = tick + 30; tick < end;)
        {
            mind.Think(++tick);
        }

        Assert.Equal(StealthTier.Suspicious, mind.Tier);
    }

    /// <summary>In the last fifth before he is sure, his head goes round onto whom he watches; before that it does not.</summary>
    [Fact]
    public void AboutToBeSureHisHeadTurnsOntoThem()
    {
        (GuardMind mind, _) = Make();
        StealthSighting aside = new(Player, new Vector3d(10 * Metre, 10 * Metre, 0), 14.14 * Metre, SightZone.Peripheral, 20 * Metre, 1f, Alive: true, Bearing: 0.7853982f);
        float most = 0f;
        int tick = 0;
        for (; tick < 45; tick++)
        {
            mind.Observe(aside, tick);
            mind.Think(tick);
            most = Math.Max(most, Math.Abs(mind.HeadTurn));
        }

        // A second and a half of the two and a third it takes: not yet the last fifth, his head only wanders as a calm man's does.
        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.True(most <= new StealthTuning().CalmLook.Across + 0.01f, $"his head was {most} rad round before he was nearly sure");

        float onto = 0f;
        for (; mind.Tier == StealthTier.Unaware && tick < 200; tick++)
        {
            mind.Observe(aside, tick);
            mind.Think(tick);
            onto = mind.Tier == StealthTier.Unaware ? mind.HeadTurn : onto;
        }

        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.InRange(Math.Abs(onto), 0.6f, 0.8f);
    }

    /// <summary>Watched long enough, he fights; the game hears he sees only then.</summary>
    [Fact]
    public void AFullMeterHasHimFightAndOnlyThenSee()
    {
        (GuardMind mind, Recorder guard) = Make();
        bool seenBeforeFight = false;
        for (int tick = 1; tick <= 120 && mind.Tier != StealthTier.Combat; tick++)
        {
            if (tick % 4 == 0)
            {
                seenBeforeFight |= mind.Observe(Seen(8, 1f), tick);
            }

            mind.Think(tick);
        }

        Assert.False(seenBeforeFight);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal(Player, guard.Engaged);
        Assert.True(mind.Observe(Seen(8, 1f), 200));
    }

    /// <summary>A loud shot has him search; a quiet noise only makes him wonder, and a second one has him search.</summary>
    [Fact]
    public void ShotsSearchAndASecondNoiseSearches()
    {
        (GuardMind shot, _) = Make();
        shot.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, new Vector3d(0, 30 * Metre, 0), Player), 10);
        Assert.Equal(StealthTier.Searching, shot.Tier);

        (GuardMind noise, _) = Make();
        noise.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 5 * Metre, 0), Player), 10);
        Assert.Equal(StealthTier.Suspicious, noise.Tier);
        noise.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 6 * Metre, 0), Player), 100);
        Assert.Equal(StealthTier.Searching, noise.Tier);
    }

    /// <summary>Hit from out of sight, he fights back at once; his fight then reads its own hits.</summary>
    [Fact]
    public void BeingHitIsAFight()
    {
        (GuardMind mind, Recorder guard) = Make();

        Assert.True(mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, new Vector3d(0, 20 * Metre, 0), Player), 10));
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal(Player, guard.Engaged);
        Assert.False(mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, new Vector3d(0, 20 * Metre, 0), Player), 11));
    }

    /// <summary>Out of his sight long enough, a fight becomes a search from where the intruder was last seen.</summary>
    [Fact]
    public void LosingContactTurnsAFightIntoASearch()
    {
        (GuardMind mind, _) = Make();
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, new Vector3d(0, 20 * Metre, 0), Player), 10);
        int tick = 10;
        for (; tick < 10 + new StealthTuning().LostContactTicks + 5; tick++)
        {
            mind.Think(tick);
        }

        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.Equal(new Vector3d(0, 20 * Metre, 0), mind.Focus);
    }

    /// <summary>A guard about the level's own business is not taken from it for a glimpse.</summary>
    [Fact]
    public void ASetPieceIsNotInterruptedBySuspicion()
    {
        (GuardMind mind, Recorder guard) = Make();
        guard.Busy = true;
        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 5 * Metre, 0), Player), 10);

        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.Equal(0, guard.TakenOver);
        Assert.Equal(ReactionKind.None, mind.ReactionAt(11).Kind);
    }

    /// <summary>
    /// A sudden encounter briefly freezes a calm guard. The startle can still be visible as he starts fighting.
    /// </summary>
    [Fact]
    public void AnEnemyFoundRightByHimFreezesHimBeforeHeFights()
    {
        (GuardMind mind, Recorder guard) = Make();
        int tick = 0;
        while (mind.Step != StealthStep.Surprised && tick < 120)
        {
            tick++;
            Assert.False(mind.Observe(Seen(3, 1f), tick));
            mind.Think(tick);
            Assert.True(mind.Tier <= StealthTier.Suspicious, "someone right by him is not searched for");
        }

        int caught = tick;
        Assert.Equal(StealthTier.Suspicious, mind.Tier);
        Assert.Equal(StealthStep.Surprised, mind.Step);
        Assert.Equal(0, guard.Moves);

        bool seen = false;
        for (tick++; tick < caught + new StealthTuning().SurpriseTicks; tick++)
        {
            seen |= mind.Observe(Seen(3, 1f), tick);
            mind.Think(tick);
            Assert.Equal(StealthStep.Surprised, mind.Step);
            Assert.Equal(ReactionKind.Surprise, mind.ReactionAt(tick).Kind);
        }

        Assert.False(seen);
        Assert.False(guard.Fighting);
        Assert.Equal(0, guard.Moves);
        Assert.True(mind.ReactionAt(caught + 10).Amount > 0.5f);

        mind.Observe(Seen(3, 1f), tick);
        mind.Think(tick);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal(Player, guard.Engaged);
        Assert.True(mind.Observe(Seen(3, 1f), tick + 4));
    }

    /// <summary>Hit while he stands frozen, he comes to at once and fights.</summary>
    [Fact]
    public void AGuardCaughtOffHisGuardAndHitFightsAtOnce()
    {
        (GuardMind mind, Recorder guard) = Make();
        int tick = 0;
        while (mind.Step != StealthStep.Surprised && tick < 120)
        {
            tick++;
            mind.Observe(Seen(3, 1f), tick);
            mind.Think(tick);
        }

        Assert.Equal(StealthStep.Surprised, mind.Step);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, new Vector3d(0, 3 * Metre, 0), Player), tick + 5);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal(Player, guard.Engaged);
    }

    /// <summary>With the alarm up nobody is caught off his guard: an enemy right by him is fought at once.</summary>
    [Fact]
    public void NobodyIsCaughtOffHisGuardWithTheAlarmUp()
    {
        StealthDirector director = new(new StealthTuning());
        GuardMind mind = director.Enlist(new Recorder());
        director.Raise(BaseAlert.Alarm);
        for (int tick = 1; tick <= 120 && mind.Tier != StealthTier.Combat; tick++)
        {
            mind.Observe(Seen(3, 1f), tick);
            mind.Think(tick);
            Assert.NotEqual(StealthStep.Surprised, mind.Step);
        }

        Assert.Equal(StealthTier.Combat, mind.Tier);
    }

    /// <summary>A shot close by makes him jump and roots him a moment before he runs to it; a glimpse only draws him up.</summary>
    [Fact]
    public void AShotCloseByMakesHimJumpAndRootsHimAMoment()
    {
        StealthTuning tuning = new();
        (GuardMind mind, Recorder guard) = Make();
        mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, new Vector3d(10 * Metre, 0, 0), Player), 10);
        Assert.Equal(StealthTier.Searching, mind.Tier);
        BodyReaction start = mind.ReactionAt(13);
        Assert.Equal(ReactionKind.Surprise, start.Kind);
        Assert.Equal(1f, start.Side, 0.01f);

        // His start roots him, and a shot heard close holds him a tenth of a second more at the least.
        int tick = 10;
        for (; tick < 10 + tuning.ReactionRootTicks + 3; tick++)
        {
            mind.Think(tick);
            Assert.Equal(0, guard.Moves);
        }

        for (; guard.Moves == 0 && tick < 100; tick++)
        {
            mind.Think(tick);
        }

        Assert.Equal(1, guard.Moves);
        Assert.InRange(tick - 10, tuning.ReactionRootTicks + 3, tuning.ReactionRootTicks + 10);

        (GuardMind glimpser, _) = Make();
        for (tick = Glimpse(glimpser, 40); glimpser.Tier == StealthTier.Unaware && tick < 100;)
        {
            glimpser.Think(++tick);
        }

        Assert.Equal(ReactionKind.Small, glimpser.ReactionAt(tick + 3).Kind);
    }

    /// <summary>The farther off a thing is the less it starts him, and nothing lesser starts him again while he is still getting over it.</summary>
    /// <param name="kind">What he hears.</param>
    /// <param name="metres">How far off.</param>
    /// <param name="start">How hard it takes him aback.</param>
    [Theory]
    [InlineData(StealthStimulusKind.Gunshot, 10.0, ReactionKind.Surprise)]
    [InlineData(StealthStimulusKind.Gunshot, 30.0, ReactionKind.Big)]
    [InlineData(StealthStimulusKind.Gunshot, 100.0, ReactionKind.Small)]
    [InlineData(StealthStimulusKind.Explosion, 30.0, ReactionKind.Big)]
    [InlineData(StealthStimulusKind.Noise, 5.0, ReactionKind.Big)]
    [InlineData(StealthStimulusKind.NearMiss, 100.0, ReactionKind.Surprise)]
    public void TheFartherOffAThingTheLessItStartsHim(StealthStimulusKind kind, double metres, ReactionKind start)
    {
        (GuardMind mind, _) = Make();
        mind.Hear(new StealthStimulus(kind, new Vector3d(0, metres * Metre, 0), Player), 10);
        Assert.Equal(start, mind.ReactionAt(13).Kind);

        // The same again a second later is nothing new to him: the start he is in plays on from when it began.
        float before = mind.ReactionAt(22).Amount;
        mind.Hear(new StealthStimulus(kind, new Vector3d(0, metres * Metre, 0), Player), 20);
        Assert.Equal(before, mind.ReactionAt(22).Amount);
    }

    /// <summary>Footsteps a way off: he walks over, looks about ten seconds and goes back to his business.</summary>
    [Fact]
    public void FootstepsAWayOffAreWalkedToAndLookedAboutForTenSeconds()
    {
        (GuardMind mind, Recorder guard) = Make();
        Vector3d at = new(0, 8 * Metre, 0);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, at, Player, What: HeardEvent.Footstep, Far: 0.8f), 10);
        Assert.Equal(StealthTier.Suspicious, mind.Tier);
        Assert.Equal("heard footsteps", mind.Reason);

        int tick = 10, looking = 0;
        for (; mind.Tier == StealthTier.Suspicious && tick < 900; tick++)
        {
            mind.Think(tick);
            looking += mind.Step == StealthStep.LookAround ? 1 : 0;
        }

        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.True(guard.Moves > 0);
        Assert.False(guard.Ran);

        // Then he shakes his head over it, and only then goes back.
        int shake = new StealthTuning().DismissTicks;
        Assert.InRange(looking, (10 * StealthTuning.TicksPerSecond) + shake - 2, (10 * StealthTuning.TicksPerSecond) + shake + 3);
    }

    /// <summary>Something thrown that lands near him is walked to and looked about for twenty seconds.</summary>
    [Fact]
    public void SomethingThrownIsLookedAboutForTwentySeconds()
    {
        (GuardMind mind, Recorder guard) = Make();
        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 6 * Metre, 0), Player, What: HeardEvent.ThrownObject, Far: 0.75f), 10);
        Assert.Equal("heard something land", mind.Reason);

        int tick = 10, looking = 0;
        for (; mind.Tier == StealthTier.Suspicious && tick < 1200; tick++)
        {
            mind.Think(tick);
            looking += mind.Step == StealthStep.LookAround ? 1 : 0;
        }

        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.False(guard.Ran);

        // Then he shakes his head over it, and only then goes back.
        int shake = new StealthTuning().DismissTicks;
        Assert.InRange(looking, (20 * StealthTuning.TicksPerSecond) + shake - 2, (20 * StealthTuning.TicksPerSecond) + shake + 3);
    }

    /// <summary>Footsteps close by tell him someone is right there: he searches at once, at a run.</summary>
    [Fact]
    public void FootstepsCloseByAreSearchedForAtARun()
    {
        (GuardMind mind, Recorder guard) = Make();
        Vector3d at = new(0, 3 * Metre, 0);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, at, Player, What: HeardEvent.FootstepClose, Far: 0.3f), 10);

        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.Equal(at, mind.Focus);
        for (int tick = 10; tick < 60 && guard.Moves == 0; tick++)
        {
            mind.Think(tick);
        }

        Assert.True(guard.Moves > 0);
        Assert.True(guard.Ran);
    }

    /// <summary>A round striking a way off is searched for at a run; one past his head he goes after warily, at a walk.</summary>
    [Fact]
    public void ARoundStrikingAWayOffIsRunToAndOnePastHimWalkedAfter()
    {
        (GuardMind struck, Recorder runner) = Make();
        struck.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 8 * Metre, 0), Player, What: HeardEvent.RoundStrike, Far: 0.8f), 10);
        (GuardMind missed, Recorder walker) = Make();
        missed.Hear(new StealthStimulus(StealthStimulusKind.NearMiss, new Vector3d(0, 30 * Metre, 0), Player), 10);

        Assert.Equal(StealthTier.Searching, struck.Tier);
        Assert.Equal(StealthTier.Searching, missed.Tier);
        for (int tick = 10; tick < 80; tick++)
        {
            struck.Think(tick);
            missed.Think(tick);
        }

        Assert.True(runner.Moves > 0 && runner.Ran);
        Assert.True(walker.Moves > 0 && !walker.Ran);
    }

    /// <summary>The farther off a thing was, the longer he stands before he sets off for it.</summary>
    [Fact]
    public void TheFartherOffTheLongerHeStandsBeforeHeGoes()
    {
        int near = TicksBeforeHeGoes(StealthStimulusKind.Noise, HeardEvent.ThrownObject, far: 0f);
        int far = TicksBeforeHeGoes(StealthStimulusKind.Noise, HeardEvent.ThrownObject, far: 1f);
        int nearShot = TicksBeforeHeGoes(StealthStimulusKind.Gunshot, null, far: 0f);
        int farShot = TicksBeforeHeGoes(StealthStimulusKind.Gunshot, null, far: 1f);
        StealthTuning tuning = new();

        // His start roots him first; then up to half a second for a noise, a tenth of one to one for a shot.
        Assert.InRange(near, tuning.ReactionRootTicks, tuning.ReactionRootTicks + 4);
        Assert.InRange(far, tuning.ReactionRootTicks + 12, tuning.ReactionRootTicks + 16);
        Assert.InRange(nearShot, tuning.ReactionRootTicks + 3, tuning.ReactionRootTicks + 10);
        Assert.InRange(farShot, tuning.ReactionRootTicks + 24, tuning.ReactionRootTicks + 32);
    }

    // How many ticks pass between a guard hearing a thing five metres off and his setting off for it.
    private static int TicksBeforeHeGoes(StealthStimulusKind kind, HeardEvent? what, float far)
    {
        (GuardMind mind, Recorder guard) = Make();
        mind.Hear(new StealthStimulus(kind, new Vector3d(0, 5 * Metre, 0), Player, What: what, Far: far), 10);
        int tick = 10;
        for (; guard.Moves == 0 && tick < 200; tick++)
        {
            mind.Think(tick);
        }

        return tick - 10;
    }

    /// <summary>For a second and a half after gunfire he hears, footsteps are lost on him; after that he hears them again.</summary>
    [Fact]
    public void FootstepsRightAfterGunfireAreLostOnHim()
    {
        (GuardMind mind, _) = Make();
        StealthTuning tuning = new();
        Vector3d shot = new(0, 30 * Metre, 0), steps = new(3 * Metre, 0, 0);
        Assert.True(mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, shot, Player), 10));
        Assert.Equal(shot, mind.Focus);

        StealthStimulus heard = new(StealthStimulusKind.Noise, steps, Player, What: HeardEvent.FootstepClose, Far: 0.3f);
        Assert.False(mind.Hear(heard, 10 + tuning.Events.Of(HeardEvent.Footstep).DeafTicks));
        Assert.Equal(shot, mind.Focus);

        Assert.True(mind.Hear(heard, 11 + tuning.Events.Of(HeardEvent.Footstep).DeafTicks));
        Assert.Equal(steps, mind.Focus);
    }

    /// <summary>
    /// Fighting one enemy twenty metres off, he takes no notice of another nineteen metres off, and turns on one who comes to
    /// eight.
    /// </summary>
    [Fact]
    public void HeTurnsOnAnotherEnemyOnlyWhenThatOneIsAGoodDealNearer()
    {
        const int Other = 7;
        (GuardMind mind, Recorder guard) = Make();
        int tick = 1;
        for (; tick < 300 && mind.Tier != StealthTier.Combat; tick++)
        {
            mind.Observe(Seen(20, 1f), tick);
            mind.Think(tick);
        }

        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal(Player, mind.FocusHuman);

        for (int end = tick + 300; tick < end; tick++)
        {
            mind.Observe(Seen(20, 1f), tick);
            mind.Observe(new StealthSighting(Other, new Vector3d(19 * Metre, 0, 0), 19 * Metre, SightZone.Primary, 26 * Metre, 1f, Alive: true), tick);
            mind.Think(tick);
        }

        Assert.Equal(Player, mind.FocusHuman);

        for (int end = tick + 300; tick < end && mind.FocusHuman == Player; tick++)
        {
            mind.Observe(Seen(20, 1f), tick);
            mind.Observe(new StealthSighting(Other, new Vector3d(8 * Metre, 0, 0), 8 * Metre, SightZone.Primary, 26 * Metre, 1f, Alive: true), tick);
            mind.Think(tick);
        }

        Assert.Equal(Other, mind.FocusHuman);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal(Other, guard.Engaged);
    }

    [Fact]
    public void AHitShortensOnlyTheShootersPendingReaction()
    {
        (GuardMind mind, _) = Make();
        StealthSighting player = Seen(8, 1f);
        mind.Observe(player, 4);
        mind.Observe(player with { HumanId = 7 }, 4);
        int? original = mind.Find(Player)!.ReadyTick;
        StealthStimulus hit = new(StealthStimulusKind.Damage, player.Feet, Player);
        mind.Hear(hit, 5);
        int accelerated = 5 + new StealthTuning().CloseResponse.Hit;
        Assert.True(accelerated < original);
        Assert.Equal(accelerated, mind.Find(Player)!.ReadyTick);
        Assert.Equal(original, mind.Find(7)!.ReadyTick);
        mind.Hear(hit, 6);
        Assert.Equal(accelerated, mind.Find(Player)!.ReadyTick);

        mind.Observe(player with { Zone = SightZone.None }, 8);
        mind.Hear(hit, 9);
        Assert.Null(mind.Find(Player)!.ReadyTick);
    }

    /// <summary>A searching guard sees a second enemy while still sure of one who disappeared.</summary>
    [Fact]
    public void AVisibleEnemyWinsATieWithALostOne()
    {
        (GuardMind mind, Recorder guard) = Make();
        StealthSighting first = Seen(10, 1f);
        StealthSighting second = Seen(12, 1f) with { HumanId = 7 };
        mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, first.Feet, Player), 1);
        mind.Observe(first, 2);
        mind.Find(Player)!.Raise(1f, first.Feet, 2);
        mind.Observe(first with { Zone = SightZone.None }, 3);
        mind.Observe(second, 3);
        mind.Find(second.HumanId)!.Raise(1f, second.Feet, 3);
        mind.Think(3);

        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal(second.HumanId, guard.Engaged);
    }

    private static (GuardMind Mind, Recorder Guard) Make()
    {
        StealthDirector director = new(new StealthTuning());
        Recorder guard = new();
        return (director.Enlist(guard), guard);
    }

    // Has a mind watch the player, short of sure, for some ticks -- a sweep every fourth -- and then lose them.
    private static int Glimpse(GuardMind mind, int ticks, int from = 0, double metres = 15)
    {
        int tick = from;
        for (int end = from + ticks; tick < end;)
        {
            tick++;
            if (tick % 4 == 0)
            {
                mind.Observe(Seen(metres, 0.6f), tick);
            }

            mind.Think(tick);
        }

        return tick;
    }

    private static StealthSighting Seen(double metres, float visibility) =>
        new(Player, new Vector3d(0, metres * Metre, 0), metres * Metre, SightZone.Primary, 26 * Metre, visibility, Alive: true);

    private sealed class Recorder : IStealthAgent
    {
        private int _random = 7;

        public int TakenOver { get; private set; }

        public int HandedBack { get; private set; }

        public int Moves { get; private set; }

        public bool Ran { get; private set; }

        public int Looks { get; private set; }

        public int Engaged { get; private set; } = int.MinValue;

        public bool Busy { get; set; }

        public int Id => 400;

        public Vector3d Feet => default;

        public bool Alive => true;

        public SearchGraph? SearchGraph => null;

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public bool CanBeTakenOver => !Busy;

        public bool CanSee(Vector3d eye, Vector3d target) => true;

        public bool Fighting => Engaged != int.MinValue;

        public bool Arrived => true;

        public void TakeOver()
        {
            TakenOver++;
            Engaged = int.MinValue;
        }

        public void HandBack()
        {
            HandedBack++;
            Engaged = int.MinValue;
        }

        public void MoveTo(Vector3d point, bool run)
        {
            Moves++;
            Ran |= run;
        }

        public void LookAt(Vector3d point, float seconds) => Looks++;

        public void Engage(int humanId) => Engaged = humanId;

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
