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

    /// <summary>A target just lost is fired at where he was, poorly, for three seconds, and then not at all.</summary>
    [Fact]
    public void ALostTargetIsSuppressedBriefly()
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
        bool suppressed = false;
        for (; tick <= lost + tuning.SuppressWindowTicks; tick++)
        {
            FireOrder order = fire.Update(Unseen(tick, lost, gun));
            if (order.Action == FireAction.Fire)
            {
                suppressed = true;
                Assert.Equal(tuning.SuppressHitProbability, order.HitProbability);
            }

            gun.Spend(order);
        }

        Assert.True(suppressed);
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
    /// His first burst is half as accurate as the level's row, the next ones settle back to all of it (never past the cap),
    /// and a guard over the accurate-shooter count keeps only a share.
    /// </summary>
    [Fact]
    public void AccuracySettlesAndCrowdedShootersKeepAShare()
    {
        StealthTuning tuning = new();
        Gun gun = new(clip: 300) { Hit = 1f };
        Gun other = new(clip: 300) { Hit = 1f };
        FireController accurate = Controller(tuning, gun);
        FireController crowded = Controller(tuning, other);
        float first = -1f, best = 0f, share = 0f;
        for (int tick = 0; tick < 300; tick++)
        {
            FireOrder a = accurate.Update(Seen(tick, gun));
            FireOrder c = crowded.Update(Seen(tick, other) with { AccurateSlot = false });
            if (a.Action == FireAction.Fire)
            {
                first = first < 0f ? a.HitProbability : first;
                best = Math.Max(best, a.HitProbability);
            }

            share = Math.Max(share, c.HitProbability);
            gun.Spend(a);
            other.Spend(c);
        }

        Assert.Equal(tuning.FirstBurstAccuracy, first);
        Assert.Equal(tuning.MaximumHitProbability, best);
        Assert.InRange(share, 0.01f, tuning.CrowdedAccuracyShare + 0.0001f);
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
    /// A man beside the line, between the ends or at the target's shoulder, blocks it; one behind the shooter, beyond the target or
    /// off to the side does not.
    /// </summary>
    [Fact]
    public void TheLineOfFireIsBlockedOnlyByThoseInIt()
    {
        Vector3d from = new(0, 0, 1.5 * Metre);
        Vector3d to = new(0, 20 * Metre, 1.5 * Metre);
        double radius = 0.75 * Metre;

        Assert.True(LineOfFire.Blocks(from, to, new Vector3d(0.5 * Metre, 10 * Metre, 0), radius));
        Assert.True(LineOfFire.Blocks(from, to, new Vector3d(0.2 * Metre, 19.6 * Metre, 0), radius));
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

    private static FireSituation Unseen(int tick, int lastSeen, Gun gun) => Seen(tick, gun) with { TargetSeen = false, LastSeenTick = lastSeen };

    // A gun that drains a round on every tick the trigger is pulled and fills on a reload, as the soldiers' fire does.
    private sealed class Gun(int clip) : IFireBursts
    {
        private readonly int _clip = clip;

        public int Ammo { get; set; } = clip;

        public float Hit { get; init; } = 0.6f;

        public FireWeapon Weapon => new(Ammo, _clip, BurstSize: _clip, WeaponCategory.Gun);

        public FireBurst Begin(in FireWeapon weapon, double distance) => new(6, Hit);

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
