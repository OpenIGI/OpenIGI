using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>A Project I.G.I. guard run by the modern mind, headless: his own eyes and ears feeding it, his own actions carrying it out.</summary>
public sealed class ModernGuardTests
{
    private const double Metre = 4096.0;
    private static readonly AiDetectionCandidate[] Nobody = [];

    /// <summary>A player standing in the open at ten metres is made out in about a second, and only then fought.</summary>
    [Fact]
    public void AnExposedPlayerIsDetectedInAboutASecond()
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 1f);
        AiDetectionCandidate player = Player(metresAhead: 10, crouching: false);

        int tick = 0;
        for (; tick < 150 && mind.Tier != StealthTier.Combat; tick++)
        {
            brain.TickAmong(tick, [player], 0.0);
        }

        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.InRange(tick, 20, 50);
        Assert.True(brain.HasCombatRecord);
        Assert.True(brain.TargetIsPlayer);
    }

    /// <summary>Crouched in the dark at fifteen metres, he walks past unseen; the original's guard would have seen him.</summary>
    [Fact]
    public void ACrouchedPlayerInTheDarkStaysUnseen()
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 0.05f);
        Igi1HumanAi classic = new(graph: null, Vector3d.Zero, facing: 0f, phase: 0, seed: 1);
        AiDetectionCandidate player = Player(metresAhead: 15, crouching: true);

        for (int tick = 0; tick < 300; tick++)
        {
            brain.TickAmong(tick, [player], 0.0);
            classic.TickAmong(tick, [player], 0.0);
        }

        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.Equal(0f, mind.AwarenessOf(AiDetectionCandidate.PlayerId));
        Assert.False(brain.HasCombatRecord);
        Assert.True(classic.HasCombatRecord);
    }

    /// <summary>A quiet noise near him takes him from his script to look about, then gives him back to it.</summary>
    [Fact]
    public void ANoiseIsInvestigatedThenLetGo()
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 1f);
        brain.TickAmong(0, Nobody, 0.0);

        Assert.True(brain.HearGunshot(new Vector3d(0, 2 * Metre, 0), 3 * Metre, fromSameSide: false, shooter: AiDetectionCandidate.PlayerId));
        Assert.Equal(0, brain.Events.PendingCount(AiEvent.Gunshot));

        Assert.True(mind.Tier == StealthTier.Suspicious, $"after hearing: {mind.Tier} {mind.Reason} activity {brain.Activity} running {brain.RunningActionName}");
        int tick = 1;
        brain.TickAmong(tick++, Nobody, 0.0);
        Assert.True(mind.Tier == StealthTier.Suspicious, $"after a tick: {mind.Tier} {mind.Step} {mind.Reason}");
        for (; tick < 600 && mind.Tier != StealthTier.Unaware; tick++)
        {
            brain.TickAmong(tick, Nobody, 0.0);
        }

        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.False(brain.HasCombatRecord);
    }

    /// <summary>A loud shot has him search rather than fight a man he has not seen, as the original's guard does.</summary>
    [Fact]
    public void ALoudShotIsSearchedNotFought()
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 1f);
        brain.TickAmong(0, Nobody, 0.0);
        brain.HearGunshot(new Vector3d(0, 20 * Metre, 0), 30 * Metre, fromSameSide: false, shooter: AiDetectionCandidate.PlayerId);
        for (int tick = 1; tick < 30; tick++)
        {
            brain.TickAmong(tick, Nobody, 0.0);
        }

        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.False(brain.HasCombatRecord);
        Assert.Equal(BaseAlert.Alert, mind.Agent is Igi1StealthGuard guard ? guard.Stealth.Director.Alert : BaseAlert.Calm);
    }

    /// <summary>
    /// A player circling a guard at five metres is shot at: the original's guard turned after him, aimed, and held his fire
    /// for as long as the pitch and the tracked aim point kept failing their two-degree gate.
    /// </summary>
    [Fact]
    public void APlayerCirclingHimIsShotAt()
    {
        int clip = 30;
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 1f);
        brain.SetCombat(AiType.GuardAk, Parameters(), () => new AiCombatWeaponState(clip, 30, 30, WeaponCategory.Gun));

        int engaged = -1, first = -1, pulls = 0;
        for (int tick = 0; tick < 450; tick++)
        {
            // A quarter of a turn every two seconds, five metres out: the classic aim-without-fire dance.
            double angle = tick * (Math.PI / 2.0) / 60.0;
            (double sin, double cos) = SimMath.SinCos(angle);
            AiDetectionCandidate player = PlayerAt(new Vector3d(-sin * 5 * Metre, cos * 5 * Metre, 0), crouching: false);
            brain.TickAmong(tick, [player], 0.0);

            if (engaged < 0 && mind.Tier == StealthTier.Combat)
            {
                engaged = tick;
            }

            if (brain.Combat.PullTrigger)
            {
                pulls++;
                first = first < 0 ? tick : first;
                clip = clip > 0 ? clip - 1 : 30;
            }
            else if (brain.Combat.PressReload)
            {
                clip = 30;
            }
        }

        Assert.True(engaged >= 0, $"never engaged: {mind.Tier} {mind.Reason}");
        Assert.True(first >= 0, $"never fired: {((Igi1StealthGuard)mind.Agent).LastFire}");
        Assert.InRange(first - engaged, 0, 30);
        Assert.True(pulls > 60, $"only {pulls} trigger ticks in fifteen seconds");
    }

    /// <summary>The fire hooks change nothing in a guard nobody attached a behaviour to.</summary>
    [Fact]
    public void AClassicGuardKeepsTheGamesOwnFight()
    {
        Igi1HumanAi brain = new(graph: null, Vector3d.Zero, facing: 0f, phase: 0, seed: 1);
        brain.SetCombat(AiType.GuardAk, Parameters(), () => new AiCombatWeaponState(30, 30, 30, WeaponCategory.Gun));
        AiDetectionCandidate player = Player(metresAhead: 10, crouching: false);
        for (int tick = 0; tick < 60; tick++)
        {
            brain.TickAmong(tick, [player], 0.0);
        }

        Assert.True(brain.HasCombatRecord);
        Assert.Null(brain.BehaviourOf<Igi1StealthGuard>());
    }

    /// <summary>A noise behind a wall, inside its reach in the open, is muffled past it and not heard at all.</summary>
    [Fact]
    public void AWallMufflesANoise()
    {
        (Igi1HumanAi open, GuardMind heard) = Guard(light: 1f);
        (Igi1HumanAi walled, GuardMind muffled) = Guard(light: 1f);
        walled.SetLineOfSight(static (_, _, _) => false);
        open.TickAmong(0, Nobody, 0.0);
        walled.TickAmong(0, Nobody, 0.0);

        // Four metres off, a noise that carries five: heard in the open, muffled to 6.4 m through a wall.
        Vector3d step = new(0, 4 * Metre, 0);
        Assert.True(open.ReceiveHumanNoise(AiEvent.Walk, step, step, 5 * Metre));
        walled.ReceiveHumanNoise(AiEvent.Walk, step, step, 5 * Metre);

        Assert.Equal(StealthTier.Suspicious, heard.Tier);
        Assert.Equal(StealthTier.Unaware, muffled.Tier);
        Assert.Equal(0, walled.Events.PendingCount(AiEvent.Walk));
    }

    /// <summary>An explosion has him search, where the original's guard would have answered it from his script.</summary>
    [Fact]
    public void AnExplosionIsSearched()
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 1f);
        brain.TickAmong(0, Nobody, 0.0);
        Assert.True(brain.ReceiveExplosion(new Vector3d(0, 6 * Metre, 0), 10 * Metre));
        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.Equal(0, brain.Events.PendingCount(AiEvent.Explosion));
    }

    private static (Igi1HumanAi Brain, GuardMind Mind) Guard(float light)
    {
        Igi1Stealth stealth = new(new StealthDirector(new StealthTuning()), new FixedLight(light));
        Igi1HumanAi brain = new(graph: null, Vector3d.Zero, facing: 0f, phase: 0, seed: 1) { RuntimeId = 400 };
        Igi1StealthGuard? made = null;
        brain.Attach(control => made = new Igi1StealthGuard(control, stealth), NullLogger.Instance);
        return (brain, made!.Mind);
    }

    private static AiDetectionCandidate Player(double metresAhead, bool crouching) => PlayerAt(new Vector3d(0, metresAhead * Metre, 0), crouching);

    private static AiDetectionCandidate PlayerAt(Vector3d feet, bool crouching)
    {
        double raise = crouching ? Igi1HumanAi.DetectionRaiseCrouchedInUnits : Igi1HumanAi.DetectionRaiseStandingInUnits;
        return new AiDetectionCandidate(AiDetectionCandidate.PlayerId, OtherSide: true, Alive: true, new Vector3d(feet.X, feet.Y, feet.Z + raise), feet, crouching, Record: null);
    }

    private static AiCombatParameters Parameters() => new(new HumanAiConfigItemTask
    {
        AiTypeName = "AITYPE_GUARD_AK",
        DifficultyName = "GD_2",
        TargetingTimeoutSeconds = 15f,
        MinimumClipFraction = 0.2f,
        RandomClipFraction = 0.2f,
        MaximumRoundsPerSequence = 30,
        HitProbabilityAtMinimumRange = 1f,
        HitProbabilityAtMaximumRange = 0.3f,
        AimPrecision = 0.6f,
    });

    private sealed class FixedLight(float light) : IBakedLight
    {
        public float? LightAt(Vector3d point) => light;
    }
}
