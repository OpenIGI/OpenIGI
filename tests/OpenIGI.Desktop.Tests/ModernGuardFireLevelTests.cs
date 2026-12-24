using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Mission one played with the modern mind: a guard under the player's fire flinches, and enough of it puts his head down.</summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardFireLevelTests : IDisposable
{
    private const double Metre = 4096.0;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    public ModernGuardFireLevelTests(Xunit.Abstractions.ITestOutputHelper output)
    {
        _output = output;
        GameplayCVars.AiModel.Value = AiModel.Modern;
    }

    [RequiresGameDataTheory]
    [InlineData("easy", 27)]
    [InlineData("normal", 18)]
    [InlineData("hard", 12)]
    public void CloseRangeOpeningShot(string difficulty, int limit)
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMission(_support, device, 1, saves: false, difficulty);
        Assert.Equal(limit, stealth.Director.Tuning.CloseResponse.Calm);
        PlayerCamera player = host.Player()!;
        (SoldierView watcher, Igi1HumanAi guard, GuardMind mind) = ModernGuardScenario.ActiveGuards(soldiers, stealth)[0];
        Vector3d place = ModernGuardScenario.SpotSeenBy(guard, 10);
        int start = soldiers.TickCount, trigger = -1, shot = -1;
        SoldierSimulation.SoldierRound? before = soldiers.RoundHandler;
        soldiers.SetRoundHandler((origin, aim, hit, weapon, shooter) =>
        {
            if (ReferenceEquals(shooter, watcher) && shot < 0)
            {
                shot = soldiers.TickCount - start;
            }

            before?.Invoke(origin, aim, hit, weapon, shooter);
        });

        for (int step = 0; step < 1000 && soldiers.TickCount - start < 90 && shot < 0; step++)
        {
            player.Body.Position = place;
            player.Body.Yaw = (float)Math.Atan2(guard.Position.X - place.X, guard.Position.Y - place.Y);
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (guard.Combat.PullTrigger && trigger < 0)
            {
                trigger = soldiers.TickCount - start;
            }

            Assert.False(mind.HasMoveGoal);
        }

        _output.WriteLine($"Trigger {trigger}, round {shot}, range {AiScenarioSupport.Horizontal(place, guard.Position) / Metre:F2} m, ready {mind.Find(-1)?.ReadyTick - start}");
        Assert.InRange(trigger, 1, limit);
        Assert.InRange(shot, trigger, limit);
    }

    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    /// <summary>
    /// A guard fights the player, in sight. One of the player's rounds past his head makes his body flinch and no more. Four
    /// within a second put him down: his head is down for a second or two -- behind his cover, or crouched where he stood --
    /// with his trigger held, and then he is up and fighting again, kept down six seconds from the last of them.
    /// </summary>
    [RequiresGameDataFact]
    public void A_round_past_a_fighting_guard_makes_him_flinch_and_a_burst_puts_his_head_down()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        (SoldierView view, Igi1HumanAi guard, GuardMind mind) = ModernGuardScenario.ActiveGuards(soldiers, stealth)[0];
        StealthTuning tuning = stealth.Director.Tuning;
        Vector3d place = ModernGuardScenario.SpotSeenBy(guard, 12.0);

        int rounds = 0;
        SoldierSimulation.SoldierRound? before = soldiers.RoundHandler;
        soldiers.SetRoundHandler((origin, aim, hit, weapon, shooter) =>
        {
            rounds += ReferenceEquals(shooter, view) ? 1 : 0;
            before?.Invoke(origin, aim, hit, weapon, shooter);
        });

        // One tick of the level, the player kept where he stands and alive.
        void Tick()
        {
            int now = soldiers.TickCount;
            for (int step = 0; step < 64 && soldiers.TickCount == now; step++)
            {
                player.Body.Position = place;
                player.Body.Yaw = (float)Math.Atan2(guard.Position.X - place.X, guard.Position.Y - place.Y);
                player.Body.Health.Reset();
                Assert.True(host.Step());
            }
        }

        // One of the player's rounds, a metre to the side of the guard's eye and on past him.
        void Fire()
        {
            Vector3d muzzle = new(place.X, place.Y, place.Z + (1.6 * Metre));
            Vector3d eye = guard.EyePosition();
            double dx = eye.X - muzzle.X, dy = eye.Y - muzzle.Y;
            double length = Math.Sqrt((dx * dx) + (dy * dy));
            Vector3d past = new(eye.X + (dy / length * Metre), eye.Y - (dx / length * Metre), eye.Z);
            Vector3d end = muzzle + ((past - muzzle) * 2.0);
            soldiers.NotifyGunshotMiss(muzzle, end, struck: null, muzzle);
        }

        string State() =>
            $"{mind.Tier} {mind.Step} ({mind.Reason}), peek {mind.Peek.Kind} {mind.Peek.Stance}, ducking {mind.Peek.Ducking}, moving {mind.Agent.Moving}, "
            + $"{AiScenarioSupport.Horizontal(guard.Position, place) / Metre:F1} m off";

        // He fights the player and has stopped where he fights from, looking out.
        int settled = 0;
        for (int tick = 0; tick < 900 && settled < 20; tick++)
        {
            Tick();
            bool ready = mind.Tier == StealthTier.Combat && guard.SeesTarget && !mind.Agent.Moving && !mind.Peek.Hidden(stealth.Director.Tick);
            settled = ready ? settled + 1 : 0;
        }

        Assert.True(settled >= 20, $"he never stood fighting the player in sight: {State()}");

        // One round: a flinch, and he is not kept down.
        Fire();
        ReactionKind flinch = ReactionKind.None;
        for (int tick = 0; tick < tuning.FlinchTicks; tick++)
        {
            Tick();
            flinch = view.Reaction.Kind != ReactionKind.None ? view.Reaction.Kind : flinch;
        }

        Assert.Equal(ReactionKind.Flinch, flinch);
        Assert.False(mind.SuppressedAt(stealth.Director.Tick), "one round kept him down");
        Assert.False(mind.Peek.Ducking, "one round put his head down");

        // Long enough for that round to be forgotten, and for him to be standing and looking out again.
        settled = 0;
        for (int tick = 0; tick < 900 && (tick < tuning.SuppressedCountTicks + 5 || settled < 5); tick++)
        {
            Tick();
            bool ready = mind.Tier == StealthTier.Combat && !mind.Agent.Moving && !mind.Peek.Hidden(stealth.Director.Tick);
            settled = ready ? settled + 1 : 0;
        }

        Assert.True(settled >= 5, $"he never stood looking out again: {State()}");

        // Four rounds, one every third tick.
        bool inCover = mind.Peek.InCover;
        for (int round = 0; round < tuning.SuppressedByRounds; round++)
        {
            Fire();
            for (int tick = 0; tick < 3; tick++)
            {
                Tick();
            }
        }

        int down = stealth.Director.Tick;
        Assert.True(mind.SuppressedAt(down), $"four rounds within a second did not keep him down: {State()}");
        Assert.True(mind.Peek.Hidden(down), $"his head is not down: {State()}");
        Assert.Equal(!inCover, mind.Peek.Ducking);

        // His head stays down a second or two, his trigger held and his body low; then he is up.
        int roundsBefore = rounds, firedDown = 0, hidden = 0;
        float lowest = 0f;
        ReactionKind cower = view.Reaction.Kind;
        bool up = false;
        for (int tick = 0; tick < tuning.SuppressedMostCrouchTicks + tuning.PeekMoveTicks + 30 && !up; tick++)
        {
            Tick();
            int now = stealth.Director.Tick;
            cower = view.Reaction.Kind == ReactionKind.Cower ? ReactionKind.Cower : cower;
            if (mind.Peek.Hidden(now) && (mind.Peek.Ducking || mind.Peek.Held(now)))
            {
                hidden++;
                firedDown = rounds - roundsBefore;
                lowest = Math.Max(lowest, view.CoverPeek.Kind == PeekKind.Over ? view.CoverPeek.Duck : Math.Abs(1f - Math.Abs(view.CoverPeek.Lean)));
            }
            else
            {
                up = !mind.Peek.Ducking;
            }
        }

        Assert.True(up, $"he never got up again: {State()}");
        Assert.InRange(hidden, tuning.SuppressedLeastCrouchTicks - 12, tuning.SuppressedMostCrouchTicks + 4);
        Assert.Equal(0, firedDown);
        Assert.True(lowest > 0.9f, $"his body never went all the way down: {lowest:F2}");
        if (!inCover)
        {
            Assert.Equal(ReactionKind.Cower, cower);
        }

        // Kept down six seconds from the last round, give or take the tick it was heard on, and no longer; and he fires again
        // once he is up.
        int until = down - 3 + tuning.SuppressedTicks;
        while (stealth.Director.Tick < until - 3)
        {
            Assert.True(mind.SuppressedAt(stealth.Director.Tick), $"he was let up early, {until - stealth.Director.Tick} ticks short: {State()}");
            Tick();
        }

        while (stealth.Director.Tick < until + 3)
        {
            Tick();
        }

        Assert.False(mind.SuppressedAt(stealth.Director.Tick), "he is kept down past six seconds");
        Assert.True(rounds > roundsBefore || mind.Tier != StealthTier.Combat, $"he never fired again once he was up: {State()}");
    }

    /// <summary>
    /// The player steps out twelve metres in front of a guard and stands there. The guards who fight him fire, and for about a
    /// second and a half from when the first of them saw him their rounds cannot hit: he is not hurt. Then they can.
    /// </summary>
    [RequiresGameDataFact]
    public void The_first_rounds_at_a_player_just_seen_go_wide_and_then_he_can_be_hit()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        (SoldierView watcher, Igi1HumanAi guard, GuardMind mind) = ModernGuardScenario.ActiveGuards(soldiers, stealth)[0];
        Vector3d place = ModernGuardScenario.SpotSeenBy(guard, 12.0);

        int rounds = 0, engaged = -1, firstShot = -1;
        SoldierSimulation.SoldierRound? before = soldiers.RoundHandler;
        soldiers.SetRoundHandler((origin, aim, hit, weapon, shooter) =>
        {
            rounds += shooter is null ? 0 : 1;
            if (ReferenceEquals(shooter, watcher) && firstShot < 0)
            {
                firstShot = soldiers.TickCount;
            }

            before?.Invoke(origin, aim, hit, weapon, shooter);
        });

        int seen = -1, canHit = -1, hurt = -1, wide = 0;
        int start = soldiers.TickCount, last = start;
        for (int step = 0; step < 900 * 8 && soldiers.TickCount - start < 900 && (canHit < 0 || soldiers.TickCount < canHit + 60); step++)
        {
            player.Body.Position = place;
            player.Body.Yaw = (float)Math.Atan2(guard.Position.X - place.X, guard.Position.Y - place.Y);
            hurt = hurt < 0 && player.Body.Health.Hits > 0 ? soldiers.TickCount : hurt;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            if (mind.Tier == StealthTier.Combat && firstShot < 0)
            {
                engaged = engaged < 0 ? last : engaged;
                Assert.False(mind.HasMoveGoal, $"watcher moved before firing on tick {last}: {mind.Reason}");
            }

            foreach ((_, Igi1HumanAi brain, GuardMind fighter) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
            {
                if (fighter.Tier != StealthTier.Combat || !brain.SeesTarget)
                {
                    continue;
                }

                seen = seen < 0 ? last : seen;
                FireOrder order = brain.BehaviourOf<Igi1StealthGuard>()!.LastFire;
                if (canHit < 0 && order.Action == FireAction.Fire && order.HitProbability > 0f)
                {
                    canHit = last;
                    wide = rounds;
                }
            }
        }

        string state = $"{mind.Tier} {mind.Step} ({mind.Reason}); first seen at {seen - start}, could hit at {canHit - start}, hurt at {hurt - start}";
        Assert.True(seen >= 0, $"nobody fought the player in sight: {state}");
        Assert.True(engaged >= 0 && firstShot >= engaged, $"watcher never fired after engaging: {state}");
        Assert.InRange(firstShot - engaged, 0, 2 * StealthTuning.TicksPerSecond);
        Assert.True(canHit >= 0, $"no guard's rounds could ever hit: {state}");
        Assert.InRange(canHit - seen, 35, 45 + 45);
        Assert.True(wide >= 3, $"only {wide} rounds were fired wide before any could hit: {state}");
        Assert.True(hurt < 0 || hurt >= seen + 35, $"he was hurt while no round could hit: {state}");
    }
}
