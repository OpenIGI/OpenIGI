using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Weapons;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>The modern guard's trigger: he fires soon, in bursts, never into a friend, and reloads when he must.</summary>
public sealed class FireControllerTests
{
    private const double Metre = StealthTuning.Metre;

    private static readonly Vector3d Ahead = new(0, 10 * Metre, 1.5 * Metre);

    /// <summary>A target seen in front of him at ten metres takes a first round inside a second.</summary>
    [Fact]
    public void TheFirstRoundLeavesWithinASecond()
    {
        Gun gun = new(clip: 30);
        FireController fire = Controller(new StealthTuning(), gun);

        int first = -1;
        for (int tick = 0; tick < 60 && first < 0; tick++)
        {
            FireOrder order = fire.Update(Seen(tick, gun));
            first = order.Action == FireAction.Fire ? tick : -1;
            gun.Spend(order);
        }

        Assert.InRange(first, 1, 29);
    }

    /// <summary>Reaction grows with distance and out of the corner of his eye, and with the difficulty.</summary>
    [Fact]
    public void ReactionDependsOnDistanceSideAndDifficulty()
    {
        StealthTuning normal = new();
        int near = FireController.ReactionTicksFor(normal, 5 * Metre, peripheral: false);
        int far = FireController.ReactionTicksFor(normal, 50 * Metre, peripheral: false);
        int side = FireController.ReactionTicksFor(normal, 5 * Metre, peripheral: true);

        Assert.True(far > near);
        Assert.Equal(near + normal.PeripheralReactionTicks, side);
        Assert.True(FireController.ReactionTicksFor(StealthTuning.For(AiDifficulty.Hard), 5 * Metre, false) < near);
        Assert.True(FireController.ReactionTicksFor(StealthTuning.For(AiDifficulty.Easy), 5 * Metre, false) > near);
    }

    /// <summary>On a target he keeps seeing, the trigger is never let go longer than his gun's pause, bar the reload.</summary>
    [Fact]
    public void FireIsNeverHeldLongOnAVisibleTarget()
    {
        Gun gun = new(clip: 30);
        FireController fire = Controller(new StealthTuning(), gun);

        int held = 0, longest = 0, rounds = 0;
        for (int tick = 0; tick < 600; tick++)
        {
            FireOrder order = fire.Update(Seen(tick, gun));
            gun.Spend(order);
            if (tick < fire.ReadyTick || order.Action == FireAction.Reload)
            {
                held = 0;
                continue;
            }

            if (order.Action == FireAction.Fire)
            {
                rounds++;
                held = 0;
            }
            else
            {
                Assert.Equal(FireHold.Pausing, order.Why);
                longest = Math.Max(longest, ++held);
            }
        }

        Assert.InRange(longest, 1, 27);
        Assert.True(rounds > 100, $"only {rounds} rounds in twenty seconds");
        Assert.True(fire.BurstsFired > 3);
    }

    /// <summary>A friend in the line of fire stops the trigger, and nothing else does.</summary>
    [Fact]
    public void AFriendInTheLineHoldsFire()
    {
        Gun gun = new(clip: 30);
        FireController fire = Controller(new StealthTuning(), gun);
        for (int tick = 0; tick < 40; tick++)
        {
            FireOrder order = fire.Update(Seen(tick, gun) with { FriendInLine = true });
            Assert.NotEqual(FireAction.Fire, order.Action);
            gun.Spend(order);
        }

        Assert.Equal(FireHold.Friend, fire.Update(Seen(40, gun) with { FriendInLine = true }).Why);
        Assert.Equal(FireAction.Fire, fire.Update(Seen(41, gun)).Action);
    }

    /// <summary>A target just lost is fired at where he was, poorly, for three to four seconds, and then not at all.</summary>
    [Fact]
    public void ALostTargetIsFiredAtWhereHeWasForThreeToFourSeconds()
    {
        StealthTuning tuning = new();
        Gun gun = new(clip: 300);
        FireController fire = Controller(tuning, gun);
        int tick = 0;
        for (; tick < 40; tick++)
        {
            gun.Spend(fire.Update(Seen(tick, gun)));
        }

        int lost = tick - 1;
        int fired = 0;
        for (; tick <= lost + tuning.HoldFireLeastTicks; tick++)
        {
            FireOrder order = fire.Update(Unseen(tick, lost, gun));
            Assert.NotEqual(FireAction.Hold, order.Action);
            if (order.Action == FireAction.Fire)
            {
                fired++;
                Assert.Equal(tuning.SuppressHitProbability, order.HitProbability);
            }

            gun.Spend(order);
        }

        Assert.True(fired > 20, $"he fired only {fired} rounds where the target was");
        for (; tick <= lost + tuning.HoldFireMostTicks; tick++)
        {
            gun.Spend(fire.Update(Unseen(tick, lost, gun)));
        }

        FireOrder after = fire.Update(Unseen(tick, lost, gun));
        Assert.Equal(FireAction.Hold, after.Action);
        Assert.Equal(FireHold.NoTarget, after.Why);
    }

    /// <summary>An empty clip is reloaded to full before he fires again, and a low one is topped up out of sight.</summary>
    [Fact]
    public void HeReloadsWhenEmptyAndWhenLowOutOfSight()
    {
        Gun gun = new(clip: 30) { Ammo = 0 };
        FireController fire = Controller(new StealthTuning(), gun);
        Assert.Equal(FireAction.Reload, fire.Update(Seen(0, gun)).Action);
        gun.Ammo = 10;
        Assert.Equal(FireAction.Reload, fire.Update(Seen(1, gun)).Action);
        gun.Ammo = 30;
        Assert.NotEqual(FireAction.Reload, fire.Update(Seen(2, gun)).Action);

        Gun low = new(clip: 30) { Ammo = 5 };
        FireController unseen = Controller(new StealthTuning(), low);
        Assert.Equal(FireAction.Reload, unseen.Update(Unseen(500, lastSeen: 0, low)).Action);
    }

    /// <summary>
    /// Out of sight of his target, he tops his clip up once a fifth of it or less is left -- not before, and never while he sees
    /// his target with rounds still in it.
    /// </summary>
    [Fact]
    public void OutOfSightHeReloadsAtAFifthOfHisClip()
    {
        Gun fifth = new(clip: 30) { Ammo = 6 };
        Assert.Equal(FireAction.Reload, Controller(new StealthTuning(), fifth).Update(Unseen(500, lastSeen: 499, fifth)).Action);

        Gun more = new(clip: 30) { Ammo = 7 };
        Assert.NotEqual(FireAction.Reload, Controller(new StealthTuning(), more).Update(Unseen(500, lastSeen: 499, more)).Action);

        Gun seen = new(clip: 30) { Ammo = 6 };
        Assert.NotEqual(FireAction.Reload, Controller(new StealthTuning(), seen).Update(Seen(500, seen)).Action);
    }

    /// <summary>
    /// A target who has just come into his sight cannot be hit for a second and a half, though he fires at him all the while;
    /// then his rounds have the level's chance (never past the cap), and a guard over the accurate-shooter count keeps only a share.
    /// </summary>
    [Fact]
    public void HisRoundsCannotHitAtFirstAndCrowdedShootersKeepAShare()
    {
        StealthTuning tuning = new();
        Gun gun = new(clip: 300) { Hit = 1f };
        Gun other = new(clip: 300) { Hit = 1f };
        FireController accurate = Controller(tuning, gun);
        FireController crowded = Controller(tuning, other);
        int wide = 0, firstHit = -1;
        float best = 0f, share = 0f;
        for (int tick = 0; tick < 300; tick++)
        {
            FireOrder a = accurate.Update(Seen(tick, gun));
            FireOrder c = crowded.Update(Seen(tick, other) with { AccurateSlot = false });
            if (a.Action == FireAction.Fire)
            {
                wide += a.HitProbability == 0f ? 1 : 0;
                firstHit = firstHit < 0 && a.HitProbability > 0f ? tick : firstHit;
                best = Math.Max(best, a.HitProbability);
            }

            share = Math.Max(share, c.HitProbability);
            gun.Spend(a);
            other.Spend(c);
        }

        Assert.True(wide >= 5, $"only {wide} rounds went wide before he could hit");
        Assert.InRange(firstHit, 45, 45 + 31);
        Assert.Equal(0, accurate.HitDelayFrom);
        Assert.Equal(tuning.MaximumHitProbability, best);
        Assert.InRange(share, 0.01f, tuning.CrowdedAccuracyShare + 0.0001f);
    }

    /// <summary>
    /// Out of his sight a moment and back where he went in, the target is hit at once; back three metres from there, or after
    /// twenty seconds unseen, the wait starts afresh.
    /// </summary>
    [Fact]
    public void ComingOutSomewhereElseBuysTheWaitAgainAndComingOutWhereHeWentInDoesNot()
    {
        StealthTuning tuning = new();
        Gun gun = new(clip: 100_000) { Hit = 1f };
        FireController fire = Controller(tuning, gun);
        int tick = Run(fire, gun, 0, 90, at: null, seen: true).End;

        // Hidden a second, then out where he went in.
        tick = Run(fire, gun, tick, 30, at: null, seen: false).End;
        (int same, int sameWide, tick) = Run(fire, gun, tick, 90, at: null, seen: true);
        Assert.Equal(0, sameWide);
        Assert.True(same > 0);
        Assert.Equal(0, fire.HitDelayFrom);

        // Hidden a second, then out three metres along.
        tick = Run(fire, gun, tick, 30, at: null, seen: false).End;
        int out2 = tick;
        Vector3d along = new(Ahead.X + (3 * Metre), Ahead.Y, Ahead.Z);
        (_, int alongWide, tick) = Run(fire, gun, tick, 90, at: along, seen: true);
        Assert.True(alongWide >= 5, $"only {alongWide} rounds went wide");
        Assert.Equal(out2, fire.HitDelayFrom);

        // Unseen for more than twenty seconds, then out at the very same place.
        tick = Run(fire, gun, tick, tuning.HitDelayResetTicks + 2, at: along, seen: false).End;
        int out3 = tick;
        (_, int lateWide, _) = Run(fire, gun, tick, 90, at: along, seen: true);
        Assert.True(lateWide >= 5, $"only {lateWide} rounds went wide");
        Assert.Equal(out3, fire.HitDelayFrom);
    }

    /// <summary>
    /// Bursts fired with every chance to hit that hit nothing are counted, two running in a few seconds; not those of the wait,
    /// nor those of a guard who is not one of the accurate few. A round of his that hits, or the target lost, clears the count.
    /// </summary>
    [Fact]
    public void BurstsThatShouldHaveHitAndDidNotAreCounted()
    {
        Gun gun = new(clip: 100_000) { Hit = 1f };
        Gun other = new(clip: 100_000) { Hit = 1f };
        FireController fire = Controller(new StealthTuning(), gun);
        FireController crowded = Controller(new StealthTuning(), other);
        int tick = 0;
        for (; tick < 40; tick++)
        {
            gun.Spend(fire.Update(Seen(tick, gun)));
            other.Spend(crowded.Update(Seen(tick, other) with { AccurateSlot = false }));
        }

        Assert.Equal(0, fire.CleanMisses);
        for (; tick < 400 && fire.CleanMisses < 2; tick++)
        {
            gun.Spend(fire.Update(Seen(tick, gun)));
            other.Spend(crowded.Update(Seen(tick, other) with { AccurateSlot = false }));
        }

        Assert.Equal(2, fire.CleanMisses);
        Assert.InRange(tick, 46, 46 + 120);
        Assert.Equal(0, crowded.CleanMisses);

        fire.RoundHit();
        Assert.Equal(0, fire.CleanMisses);
        for (int end = tick + 400; tick < end && fire.CleanMisses < 1; tick++)
        {
            gun.Spend(fire.Update(Seen(tick, gun)));
        }

        Assert.Equal(1, fire.CleanMisses);
        gun.Spend(fire.Update(Unseen(tick, tick - 1, gun)));
        Assert.Equal(0, fire.CleanMisses);

        fire.ForgetMisses();
        Assert.Equal(0, fire.CleanMisses);
    }

    /// <summary>A target rushing him can be hit in half the time; one hidden to the chest up close takes longer than one in the open there.</summary>
    [Fact]
    public void TheWaitGoesByHowTheTargetIsExposed()
    {
        Assert.Equal(45, FirstHit(new TargetExposure(0f, 0f, 0f, 1), 10));
        Assert.InRange(FirstHit(new TargetExposure(2f, 0f, 0f, 1), 10), 22, 23);
        Assert.Equal(45, FirstHit(new TargetExposure(2f, 90f, 0f, 1), 10));

        // Three metres off: 0.65 of the wait in the open, the whole of it hidden to the chest, 0.455 of it with four on him.
        Assert.Equal(29, FirstHit(new TargetExposure(0f, 0f, 0f, 1), 3));
        Assert.Equal(45, FirstHit(new TargetExposure(0f, 0f, 0.6f, 1), 3));
        Assert.InRange(FirstHit(new TargetExposure(0f, 0f, 0f, 4), 3), 20, 21);
    }

    /// <summary>The settle tolerance is three degrees far off and widens to keep 0.6 m at the target up close.</summary>
    [Fact]
    public void TheSettleWidensUpClose()
    {
        StealthTuning tuning = new();
        Assert.Equal(tuning.MinimumFireYaw, FireController.YawToleranceAt(tuning, 40 * Metre));
        float near = FireController.YawToleranceAt(tuning, 2 * Metre);
        Assert.InRange(near, 0.28f, 0.30f);
    }

    /// <summary>
    /// A man beside the line, between the ends or at the target's shoulder -- this side of him or just past him -- blocks it; one
    /// behind the shooter, well beyond the target or off to the side does not.
    /// </summary>
    [Fact]
    public void TheLineOfFireIsBlockedOnlyByThoseInIt()
    {
        Vector3d from = new(0, 0, 1.5 * Metre);
        Vector3d to = new(0, 20 * Metre, 1.5 * Metre);
        double radius = 0.75 * Metre;

        Assert.True(LineOfFire.Blocks(from, to, new Vector3d(0.5 * Metre, 10 * Metre, 0), radius));
        Assert.True(LineOfFire.Blocks(from, to, new Vector3d(0.2 * Metre, 19.6 * Metre, 0), radius));
        Assert.True(LineOfFire.Blocks(from, to, new Vector3d(0.3 * Metre, 20.5 * Metre, 0), radius));
        Assert.False(LineOfFire.Blocks(from, to, new Vector3d(0, 21 * Metre, 0), radius));
        Assert.False(LineOfFire.Blocks(from, to, new Vector3d(2 * Metre, 10 * Metre, 0), radius));
        Assert.False(LineOfFire.Blocks(from, to, new Vector3d(0, -3 * Metre, 0), radius));
        Assert.False(LineOfFire.Blocks(from, to, new Vector3d(0, 25 * Metre, 0), radius));
        Assert.False(LineOfFire.Blocks(from, to, new Vector3d(0, 10 * Metre, -6 * Metre), radius));
    }

    /// <summary>Two guards may shoot accurately at a man; a third suppresses until one of them stops asking.</summary>
    [Fact]
    public void OnlyTwoShootAccuratelyAtOnce()
    {
        StealthDirector director = new(new StealthTuning());
        Assert.True(director.ClaimAccurate(1, -1, 0));
        Assert.True(director.ClaimAccurate(2, -1, 0));
        Assert.False(director.ClaimAccurate(3, -1, 0));
        Assert.True(director.ClaimAccurate(1, -1, 10));
        Assert.True(director.ClaimAccurate(4, -2, 10));

        // Guard 2 stops asking; after a second his place lapses and guard 3 takes it.
        Assert.True(director.ClaimAccurate(1, -1, 40));
        Assert.True(director.ClaimAccurate(3, -1, 40));
    }

    /// <summary>A flicker in the sight line cannot skip the opening reaction or keep restarting it.</summary>
    [Fact]
    public void IntermittentSightStillAllowsAReactionAndReturnFire()
    {
        Gun gun = new(clip: 30);
        FireController fire = Controller(new StealthTuning(), gun);
        fire.Update(Seen(0, gun));
        int ready = fire.ReadyTick;
        bool firedInSight = false;
        for (int tick = 1; tick <= ready + 10; tick++)
        {
            bool visible = tick % 5 != 1;
            FireOrder order = fire.Update(visible ? Seen(tick, gun) : Unseen(tick, tick - 1, gun));
            if (tick < ready)
            {
                Assert.NotEqual(FireAction.Fire, order.Action);
            }

            firedInSight |= visible && order.Action == FireAction.Fire;
        }

        Assert.True(firedInSight);
    }

    private static FireController Controller(StealthTuning tuning, Gun gun) => new(tuning, gun, bound => bound / 2);

    private static FireSituation Seen(int tick, Gun gun) => new(
        tick,
        TargetSeen: true,
        Ahead,
        10 * Metre,
        Peripheral: false,
        LastSeenTick: tick,
        gun.Weapon,
        FriendInLine: false,
        AccurateSlot: true,
        AccuracyScale: 1f);

    // The tick the first round that can hit is fired at a target so exposed, so far off, seen from tick nought, by a guard who
    // never lets his trigger go.
    private static int FirstHit(TargetExposure exposure, double metres)
    {
        Gun gun = new(clip: 100_000) { Hit = 1f, Rounds = 100_000 };
        FireController fire = Controller(new StealthTuning(), gun);
        for (int tick = 0; tick < 200; tick++)
        {
            FireOrder order = fire.Update(Seen(tick, gun) with { Distance = metres * Metre, Exposure = exposure });
            if (order.Action == FireAction.Fire && order.HitProbability > 0f)
            {
                return tick;
            }

            gun.Spend(order);
        }

        return -1;
    }

    // Runs his fire for some ticks at a target seen, or not, at a place: how many rounds could hit, how many went wide, and the tick after.
    private static (int Hits, int Wide, int End) Run(FireController fire, Gun gun, int from, int ticks, Vector3d? at, bool seen)
    {
        int hits = 0, wide = 0, tick = from;
        for (; tick < from + ticks; tick++)
        {
            FireSituation situation = seen ? Seen(tick, gun) : Unseen(tick, from - 1, gun);
            FireOrder order = fire.Update(situation with { Point = at ?? Ahead });
            if (seen && order.Action == FireAction.Fire)
            {
                hits += order.HitProbability > 0f ? 1 : 0;
                wide += order.HitProbability == 0f ? 1 : 0;
            }

            gun.Spend(order);
        }

        return (hits, wide, tick);
    }

    private static FireSituation Unseen(int tick, int lastSeen, Gun gun) => Seen(tick, gun) with { TargetSeen = false, LastSeenTick = lastSeen };

    // A gun that drains a round on every tick the trigger is pulled and fills on a reload, as the soldiers' fire does.
    private sealed class Gun(int clip) : IFireBursts
    {
        private readonly int _clip = clip;

        public int Ammo { get; set; } = clip;

        public float Hit { get; init; } = 0.6f;

        public FireWeapon Weapon => new(Ammo, _clip, BurstSize: _clip, WeaponCategory.Gun);

        public int Rounds { get; init; } = 6;

        public FireBurst Begin(in FireWeapon weapon, double distance) => new(Rounds, Hit);

        public void Spend(in FireOrder order)
        {
            if (order.Action == FireAction.Fire && Ammo > 0)
            {
                Ammo--;
            }
            else if (order.Action == FireAction.Reload)
            {
                Ammo = _clip;
            }
        }
    }
}
