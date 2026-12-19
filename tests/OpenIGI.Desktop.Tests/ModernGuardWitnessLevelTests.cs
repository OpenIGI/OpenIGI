using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>
/// Mission 1 under the modern mind, for what gets about among the guards: the first to make the player out keeps it to himself
/// until he has called it, and a guard who sees a friend shot searches toward the shot and tells the base of the body.
/// </summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardWitnessLevelTests : IDisposable
{
    private const double Metre = 4096.0;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    /// <summary>Initializes a new instance of the <see cref="ModernGuardWitnessLevelTests"/> class, on the modern mind.</summary>
    public ModernGuardWitnessLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    /// <inheritdoc/>
    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    /// <summary>
    /// The player stands in front of a guard. From the tick the first guard takes them on, the base has no alarm for two seconds:
    /// he calls a second and a half on, and the alarm is up half a second after that.
    /// </summary>
    [RequiresGameDataFact]
    public void The_first_guard_to_make_the_player_out_calls_it_before_the_base_knows()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        StealthDirector director = stealth.Director;
        StealthTuning tuning = director.Tuning;
        Vector3d start = player.Body.Position;
        Vector3d stand = new(start.X, start.Y, start.Z + (1000 * Metre));

        int begin = soldiers.TickCount, last = begin, found = -1, alarm = -1, called = -1;
        bool placed = false, kept = false;
        GuardMind? finder = null;
        for (int step = 0; step < 200000 && soldiers.TickCount - begin < 900 && (found < 0 || last - found < 120); step++)
        {
            player.Body.Position = stand;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards = ModernGuardScenario.ActiveGuards(soldiers, stealth);
            if (!placed && last - begin >= 30)
            {
                foreach ((SoldierView View, Igi1HumanAi Brain, GuardMind Mind) g in guards)
                {
                    if (g.Mind.Tier == StealthTier.Unaware && g.Mind.Agent.CanBeTakenOver && ModernGuardScenario.SpotInSightOf(g.Brain, 10.0) is { } spot)
                    {
                        (stand, placed) = (spot, true);
                        break;
                    }
                }

                Assert.True(placed, "no guard had ten clear metres in front of him");
                continue;
            }

            if (found < 0)
            {
                Assert.NotEqual(BaseAlert.Alarm, director.Alert);
                finder = guards.Find(g => g.Mind.Tier == StealthTier.Combat).Mind;
                if (finder is not null)
                {
                    (found, kept) = (last, finder.KeepsItToHimself);
                }

                continue;
            }

            if (called < 0 && finder is { LastBark: Bark.Detected })
            {
                called = finder.LastBarkTick;
            }

            if (alarm < 0 && director.Alert == BaseAlert.Alarm)
            {
                alarm = last;
            }
        }

        Assert.True(found > 0, "nobody made the player out");
        Assert.True(kept, "the guard who made the player out kept nothing to himself");

        // The test reads the tick after the mind has thought on it: one tick either way.
        int heard = tuning.DetectionPassTicks + tuning.CallHeardTicks;
        Assert.InRange(called - found, tuning.DetectionPassTicks - 1, tuning.DetectionPassTicks + 1);
        Assert.InRange(alarm - found, heard - 1, heard + 1);
        Assert.True(director.TryLastKnown(AiDetectionCandidate.PlayerId, out _, out _), "the base never learned where");
    }

    /// <summary>
    /// A guard is hit by a round and falls where a friend can see him. The friend searches at once, for the player, some of the
    /// way toward where the round came from and not at the body; the base is on alert, and the body is nothing new to him.
    /// </summary>
    [RequiresGameDataFact]
    public void A_guard_who_sees_a_friend_shot_searches_toward_the_shot_and_does_not_find_the_body_afresh()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        StealthDirector director = stealth.Director;
        StealthTuning tuning = director.Tuning;
        Vector3d start = player.Body.Position;
        Vector3d gone = new(start.X, start.Y, start.Z + (1000 * Metre));
        Vector3d eye = new(0.0, 0.0, tuning.SearchEyeHeight);

        int begin = soldiers.TickCount, last = begin, shotTick = -1;
        (SoldierView View, Igi1HumanAi Brain, GuardMind Mind)? victim = null, witness = null;
        Vector3d fell = default, from = default;
        bool searchedAtOnce = false, neverTheBody = true;
        for (int step = 0; step < 200000 && soldiers.TickCount - begin < 400 && (shotTick < 0 || last - shotTick < 240); step++)
        {
            player.Body.Position = gone;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            if (victim is null && last - begin >= 30)
            {
                List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards = ModernGuardScenario.ActiveGuards(soldiers, stealth);
                foreach ((SoldierView View, Igi1HumanAi Brain, GuardMind Mind) w in guards)
                {
                    foreach ((SoldierView View, Igi1HumanAi Brain, GuardMind Mind) v in guards)
                    {
                        Vector3d to = v.Brain.Position - w.Brain.Position, ahead = w.Mind.Agent.Forward;
                        double flat = Math.Sqrt((to.X * to.X) + (to.Y * to.Y));
                        if (victim is null && !ReferenceEquals(v.Mind, w.Mind) && w.Mind.Tier == StealthTier.Unaware && w.Mind.Agent.CanBeTakenOver
                            && flat > 1.0 * Metre && flat <= tuning.FriendShotRange && ((ahead.X * to.X) + (ahead.Y * to.Y)) / flat > 0.3
                            && w.Mind.Agent.CanSee(w.Brain.Position + eye, v.Brain.Position + eye))
                        {
                            (victim, witness) = (v, w);
                        }
                    }
                }

                Assert.True(victim is not null, "no guard stood where a friend could see him");
                fell = victim!.Value.Brain.Position;
                from = new Vector3d(fell.X + (30 * Metre), fell.Y, fell.Z);
                shotTick = last;
                Assert.True(victim.Value.Brain.ReceiveDamage(from, AiDetectionCandidate.PlayerId));
                soldiers.KillForTesting(victim.Value.View);
                GuardMind saw = witness!.Value.Mind;
                searchedAtOnce = saw.Tier == StealthTier.Searching && saw.Reason == "saw a friend shot" && saw.SearchSubject == AiDetectionCandidate.PlayerId
                    && AiScenarioSupport.Horizontal(saw.Focus, fell) > 10 * Metre && AiScenarioSupport.Horizontal(saw.Focus, from) > 10 * Metre;
                continue;
            }

            if (witness is { } watching)
            {
                neverTheBody &= watching.Mind.Reason != "saw a body" && watching.Mind.Step != StealthStep.CheckBody;
            }
        }

        Assert.True(searchedAtOnce, $"the friend who saw it did not search toward the shot: {witness?.Mind.Tier} '{witness?.Mind.Reason}'");
        Assert.True(neverTheBody, "the friend who saw him shot went on to find the body as news");
        Assert.True(director.Alert >= BaseAlert.Alert, "the base was not put on alert");
    }
}
