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

    [Theory]
    [InlineData(AiDifficulty.Easy, 27, 18, 11, 9)]
    [InlineData(AiDifficulty.Normal, 18, 12, 8, 6)]
    [InlineData(AiDifficulty.Hard, 12, 9, 6, 5)]
    public void FirstTriggerFromExposure(AiDifficulty difficulty, int calm, int suspicious, int combat, int hit)
    {
        foreach (int metres in (ReadOnlySpan<int>)[10, 5, 2])
        {
            for (int phase = 0; phase < 4; phase++)
            {
                foreach ((string state, int limit) in new[] { ("calm", calm), ("suspicious", suspicious), ("combat", combat), ("hit", hit) })
                {
                    (Igi1HumanAi brain, GuardMind mind) = Guard(1f, difficulty: difficulty, phase: phase);
                    brain.SetCombat(AiType.GuardAk, Parameters(), static () => new AiCombatWeaponState(30, 30, 30, WeaponCategory.Gun));
                    Vector3d feet = new(0, metres * Metre, 0);
                    AiDetectionCandidate target = PlayerAt(feet, false) with
                    {
                        Mark = feet + new Vector3d(0, 0, Igi1HumanAi.DetectionMarkAboveFeet(false)),
                    };
                    const int Start = 60;
                    // Spawn runs CREATE only. Have a live guard before presenting the target.
                    brain.TickAmong(0, Nobody, 0);
                    StealthStimulus damage = new(StealthStimulusKind.Damage, feet, target.Id);
                    if (state == "combat")
                    {
                        mind.Hear(damage, 0);
                        for (int tick = 1; tick < Start; tick++)
                        {
                            brain.TickAmong(tick, Nobody, 0);
                            Assert.False(brain.Combat.PullTrigger);
                        }

                        Assert.Equal(StealthTier.Combat, mind.Tier);
                    }
                    else if (state == "hit")
                    {
                        mind.Hear(damage, Start);
                    }
                    else if (state == "suspicious")
                    {
                        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, feet, target.Id), Start);
                        Assert.Equal(StealthTier.Suspicious, mind.Tier);
                    }

                    int first = -1;
                    for (int elapsed = 0; elapsed <= 120; elapsed++)
                    {
                        brain.TickAmong(Start + elapsed, [target], 0);
                        if (brain.Combat.PullTrigger)
                        {
                            first = elapsed;
                            Assert.True(brain.SeesTarget);
                            Assert.Equal(0f, brain.HitProbability);
                            break;
                        }
                    }

                    Assert.True(first >= Math.Max(1, limit - 4) && first <= limit,
                        $"{difficulty} {state} {metres}m phase {phase}, trigger at {first}, expected by {limit}, {mind.Step} {mind.Reason}");
                }
            }
        }
    }

    /// <summary>A player standing in the open at ten metres must be identified before the trigger is pulled.</summary>
    [Fact]
    public void AnExposedPlayerIsRecognisedBeforeTheFirstShot()
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 1f);
        AiDetectionCandidate player = Player(metresAhead: 10, crouching: false);

        int tick = 0;
        for (; tick < 150 && mind.Tier != StealthTier.Combat; tick++)
        {
            brain.TickAmong(tick, [player], 0.0);
        }

        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.InRange(tick, 1, 18);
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

    /// <summary>
    /// His first rounds at a player he has just seen go wide, for a second and a half from when he saw him; and how the player
    /// moves is read off his feet: walking at the guard, two metres a second dead on; walking across him, square to the line.
    /// </summary>
    /// <param name="across">Whether the player walks across the guard, or at him.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HisFirstRoundsGoWideAndThePlayersMovementIsRead(bool across)
    {
        int clip = 30;
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 1f);
        brain.SetCombat(AiType.GuardAk, Parameters(), () => new AiCombatWeaponState(clip, 30, 30, WeaponCategory.Gun));
        Igi1StealthGuard guard = (Igi1StealthGuard)mind.Agent;

        int seen = -1, wide = 0, canHit = -1;
        Vector3d feet = default;
        int tick = 0;
        for (; tick < 400 && canHit < 0; tick++)
        {
            feet = new Vector3d(0, 12 * Metre, 0);
            brain.TickAmong(tick, [PlayerAt(feet, crouching: false)], 0.0);
            seen = seen < 0 && mind.Tier == StealthTier.Combat && brain.SeesTarget ? tick : seen;
            if (brain.Combat.PullTrigger)
            {
                wide += guard.LastFire.HitProbability == 0f ? 1 : 0;
                canHit = guard.LastFire.HitProbability > 0f ? tick : canHit;
                clip = clip > 0 ? clip - 1 : 30;
            }
            else if (brain.Combat.PressReload)
            {
                clip = 30;
            }
        }

        Assert.True(seen >= 0, $"never fought him in sight: {mind.Tier} {mind.Reason}");
        Assert.True(wide >= 3, $"only {wide} rounds went wide");
        Assert.InRange(canHit - seen, 43, 43 + 40);

        // He walks on from there for a second, at two metres a second.
        double step = 2.0 * Metre / StealthTuning.TicksPerSecond;
        for (int end = tick + 30; tick < end; tick++)
        {
            feet = across ? new Vector3d(feet.X + step, feet.Y, 0) : new Vector3d(0, feet.Y - step, 0);
            brain.TickAmong(tick, [PlayerAt(feet, crouching: false)], 0.0);
        }

        TargetExposure exposure = guard.ExposureOf(AiDetectionCandidate.PlayerId, brain.EyePosition(), brain.TargetAimPoint);
        Assert.Equal(2f, exposure.Speed, 0.2f);
        Assert.Equal(across ? 90f : 0f, exposure.HeadingOff, 12f);
        Assert.Equal(0f, exposure.Covered);
        Assert.Equal(1, exposure.Attackers);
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

    /// <summary>
    /// A modern guard who finds the player shouts once, one of the game's six shouts, in his own voice; the game's own shout
    /// for a fight is not asked for. A classic guard still asks for the game's.
    /// </summary>
    [Fact]
    public void HeShoutsOnceWithOneOfTheGamesShoutsAndAClassicGuardKeepsTheGamesOwn()
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 1f);
        brain.SetCombat(AiType.GuardAk, Parameters(), () => new AiCombatWeaponState(30, 30, 30, WeaponCategory.Gun));
        List<(string Name, bool Attached)> said = [];
        brain.SetScriptSound((name, attached) => said.Add((name, attached)));

        Igi1HumanAi classic = new(graph: null, Vector3d.Zero, facing: 0f, phase: 0, seed: 1);
        classic.SetCombat(AiType.GuardAk, Parameters(), () => new AiCombatWeaponState(30, 30, 30, WeaponCategory.Gun));

        AiDetectionCandidate player = Player(metresAhead: 12, crouching: false);
        int gamesForHim = 0, gamesForClassic = 0;
        for (int tick = 0; tick < 300; tick++)
        {
            brain.TickAmong(tick, [player], 0.0);
            classic.TickAmong(tick, [player], 0.0);
            gamesForHim += brain.DetectionShoutRequestedThisTick ? 1 : 0;
            gamesForClassic += classic.DetectionShoutRequestedThisTick ? 1 : 0;
        }

        Assert.Equal(StealthTier.Combat, mind.Tier);
        (string name, bool attached) = Assert.Single(said);
        Assert.Matches("^detected_0[1-6]$", name);
        Assert.True(attached);
        Assert.Equal(Bark.Detected, mind.LastBark);
        Assert.Equal(0, gamesForHim);
        Assert.Equal(1, gamesForClassic);
    }

    /// <summary>The shouts come one after another with none made twice running, and every one of the six is made.</summary>
    [Fact]
    public void NoShoutIsMadeTwiceRunning()
    {
        Igi1Stealth stealth = new(new StealthDirector(new StealthTuning()), new FixedLight(1f));
        int seed = 3;
        int Draw(int bound)
        {
            seed = (seed * 31) + 7;
            return (seed & 0x7FFF) % bound;
        }

        HashSet<string> made = [];
        string last = string.Empty;
        for (int i = 0; i < 200; i++)
        {
            string shout = stealth.NextShout(Draw);
            Assert.NotEqual(last, shout);
            Assert.Matches("^detected_0[1-6]$", shout);
            made.Add(last = shout);
        }

        Assert.Equal(6, made.Count);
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

    /// <summary>
    /// The game's noises are told apart by what made them and how close they were: footsteps a way off are looked into and close
    /// by searched for; a round striking by him is as good as one past his head, and one a way off still means a shooter; a
    /// thing thrown is only a noise; a quiet shot right by him is a shot.
    /// </summary>
    /// <param name="sound">What is heard: "walk", "strike", "thrown" or "quiet shot".</param>
    /// <param name="metres">How far from him.</param>
    /// <param name="tier">What it leaves him.</param>
    /// <param name="why">What he makes of it.</param>
    [Theory]
    [InlineData("walk", 8.0, StealthTier.Suspicious, "heard footsteps")]
    [InlineData("walk", 5.0, StealthTier.Searching, "heard someone close by")]
    [InlineData("strike", 3.0, StealthTier.Searching, "round cracked past")]
    [InlineData("strike", 8.0, StealthTier.Searching, "a round struck near")]
    [InlineData("thrown", 6.0, StealthTier.Suspicious, "heard something land")]
    [InlineData("quiet shot", 1.0, StealthTier.Searching, "heard a shot")]
    [InlineData("quiet shot", 2.0, StealthTier.Suspicious, "heard something")]
    public void TheGamesNoisesAreToldApartByWhatMadeThemAndHowClose(string sound, double metres, StealthTier tier, string why)
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 1f);
        brain.TickAmong(0, Nobody, 0.0);
        Vector3d at = new(0, -metres * Metre, 0);
        bool heard = sound switch
        {
            "walk" => brain.ReceiveWalk(at, at, 10 * Metre),
            "strike" => brain.ReceiveGroundImpact(at, new Vector3d(0, -60 * Metre, 0), 10 * Metre),
            "thrown" => brain.ReceiveHumanNoise(AiEvent.GroundImpact, at, at, 8 * Metre, HeardEvent.ThrownObject),
            // A shot is fired from a gun held up, level with his ears.
            _ => brain.HearGunshot(new Vector3d(at.X, at.Y, brain.EyePosition().Z), 3 * Metre, fromSameSide: false, shooter: AiDetectionCandidate.PlayerId),
        };

        Assert.True(heard);
        Assert.Equal(tier, mind.Tier);
        Assert.Equal(why, mind.Reason);
    }

    /// <summary>
    /// Rounds the game puts past his head are counted, and four within a second keep him down; rounds striking the ground by
    /// him, taken for rounds past him, are not.
    /// </summary>
    /// <param name="past">Whether the rounds go past his head, or strike the ground by him.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RoundsPastHisHeadAreCountedAndStrikesByHimAreNot(bool past)
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(light: 1f);
        Vector3d shooter = new(0, -60 * Metre, 0);
        for (int tick = 0; tick < 4; tick++)
        {
            brain.TickAmong(tick, Nobody, 0.0);
            Vector3d eye = brain.EyePosition();
            bool felt = past
                ? brain.ReceiveGunshotMiss(new Vector3d(Metre, -60 * Metre, eye.Z), new Vector3d(Metre, 60 * Metre, eye.Z), shooter)
                : brain.ReceiveGroundImpact(new Vector3d(0, -3 * Metre, 0), shooter, 10 * Metre);
            Assert.True(felt);
        }

        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.Equal("round cracked past", mind.Reason);
        Assert.Equal(past, mind.SuppressedAt(brain.LastTick + 1));
    }

    /// <summary>A low wall off to the side is useful under fire, but an unopposed guard shoots from his post.</summary>
    /// <param name="type">The guard or patrol combat arm.</param>
    [Theory]
    [InlineData(AiType.GuardAk)]
    [InlineData(AiType.PatrolAk)]
    public void AGuardWithAClearShotDoesNotRunToTheWall(AiType type)
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(1f, GraphWithSideStep());
        brain.SetLineOfSight(static (from, to, _) => from.X < 4 * Metre || from.Z > 1.2 * Metre || to.Y < Metre);
        int ammo = 30;
        brain.SetCombat(type, Parameters(), () => new AiCombatWeaponState(ammo, 30, 30, WeaponCategory.Gun));
        AiDetectionCandidate player = Player(15, crouching: false);
        Igi1StealthGuard guard = (Igi1StealthGuard)mind.Agent;
        int engaged = -1, first = -1;
        for (int tick = 0; tick < 240 && guard.Fire.BurstsFired < 2; tick++)
        {
            brain.TickAmong(tick, [player], 0);
            if (mind.Tier == StealthTier.Combat)
            {
                engaged = engaged < 0 ? tick : engaged;
                Assert.False(mind.HasMoveGoal, $"tick {tick}, ammo {ammo}, {mind.Reason}");
                Assert.False(brain.HasRoute);
            }

            if (brain.Combat.PullTrigger)
            {
                first = first < 0 ? tick : first;
                ammo--;
            }
        }

        Assert.True(engaged >= 0);
        Assert.InRange(first - engaged, 0, StealthTuning.TicksPerSecond);
        Assert.Equal(2, guard.Fire.BurstsFired);
        int goal = guard.Stealth.Director.ChooseCover(mind, player.Feet, CoverNeed.Engaged, out _);
        Assert.True(goal >= 0);
        Assert.Equal(2, guard.SearchGraph!.IdOf(goal));
    }

    /// <summary>Seeing the player over low cover must not strand a guard behind it with a fifth of a magazine.</summary>
    [Fact]
    public void AGuardBehindCoverReloadsAndComesBackUpWithThePlayerInSight()
    {
        GraphFile graph = GraphFile.Read(GraphFileWriter.Write(3,
            [new(1, Vector3d.Zero), new(2, new Vector3d(0, 12 * Metre, 0))], [new(1, 2, 1)]));
        (Igi1HumanAi brain, GuardMind mind) = Guard(1f, graph);
        brain.SetLineOfSight(static (from, to, _) => from.Z > 1.2 * Metre || to.Y < Metre);
        int ammo = 30;
        brain.SetCombat(AiType.GuardAk, Parameters(), () => new AiCombatWeaponState(ammo, 30, 30, WeaponCategory.Gun));
        AiDetectionCandidate player = Player(12, crouching: false);
        int tick = 0;
        while (tick < 120 && !brain.SeesTarget)
        {
            brain.TickAmong(tick++, [player], 0);
        }

        Assert.True(brain.SeesTarget);
        Assert.True(mind.Peek.InCover);
        Assert.False(mind.Peek.Hidden(tick));
        ammo = 6;
        mind.Peek.Hold(PeekStance.In, tick, 5);
        int reload = -1, fired = -1;
        for (int end = tick + 90; tick < end && fired < 0; tick++)
        {
            brain.TickAmong(tick, [player], 0);
            if (brain.Combat.PressReload)
            {
                reload = tick;
                ammo = 30;
            }

            if (brain.Combat.PullTrigger)
            {
                Assert.False(mind.Peek.Hidden(tick));
                fired = tick;
            }
        }

        Assert.True(reload >= 0);
        Assert.InRange(fired - reload, 1, StealthTuning.TicksPerSecond);
    }

    /// <summary>With a friendly in front, he holds even wild fire. As the line clears he drops the detour and fires.</summary>
    [Fact]
    public void ABlockedGuardResumesFireAsSoonAsHisFriendClearsTheLine()
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(1f, GraphWithSideStep());
        brain.SetCombat(AiType.GuardAk, Parameters(), static () => new AiCombatWeaponState(30, 30, 30, WeaponCategory.Gun));
        Igi1StealthGuard guard = (Igi1StealthGuard)mind.Agent;
        Igi1HumanAi friend = new(null, new Vector3d(0, 5 * Metre, 0), 0f, 0, 2) { RuntimeId = 401 };
        friend.Attach(control => new Igi1StealthGuard(control, guard.Stealth), NullLogger.Instance);
        AiDetectionCandidate player = Player(15, crouching: false);
        int tick = 0;
        while (tick < 150 && mind.Tier != StealthTier.Combat)
        {
            brain.TickAmong(tick++, [player], 0);
        }

        Assert.Equal(StealthTier.Combat, mind.Tier);
        guard.Spray(StealthTuning.TicksPerSecond);
        while (tick < 240 && !guard.Moving)
        {
            brain.TickAmong(tick++, [player], 0);
            Assert.False(brain.Combat.PullTrigger);
        }

        Assert.True(guard.Moving);
        Assert.Equal(FireHold.Friend, guard.LastFire.Why);
        guard.Stealth.Director.Discharge(friend.BehaviourOf<Igi1StealthGuard>()!.Mind);
        for (int end = tick + 10; tick < end && !brain.Combat.PullTrigger; tick++)
        {
            brain.TickAmong(tick, [player], 0);
        }

        Assert.True(brain.Combat.PullTrigger, $"tick {tick}, {mind.Step}, {mind.Reason}, {guard.LastFire}, facing {brain.Facing}, {brain.SeesTarget}, {guard.Moving}");
        brain.TickAmong(tick, [player], 0);
        Assert.False(guard.Moving);
        Assert.False(mind.HasMoveGoal);
    }

    /// <summary>A new target needs a fresh aim even when the previous target was in the middle of a burst.</summary>
    [Fact]
    public void SwitchingTargetsDropsThePreviousBurst()
    {
        (Igi1HumanAi brain, GuardMind mind) = Guard(1f);
        brain.SetCombat(AiType.GuardAk, Parameters(), static () => new AiCombatWeaponState(30, 30, 30, WeaponCategory.Gun));
        AiDetectionCandidate far = Player(15, crouching: false);
        AiDetectionCandidate near = Player(6, crouching: false) with { Id = 401 };
        Igi1StealthGuard guard = (Igi1StealthGuard)mind.Agent;
        int tick = 0;
        while (tick < 150 && !brain.Combat.PullTrigger)
        {
            brain.TickAmong(tick++, [far], 0);
        }

        Assert.True(brain.Combat.PullTrigger);
        Assert.True(guard.Fire.BurstLeft > 0);
        while (tick < 300 && mind.FocusHuman != near.Id)
        {
            brain.TickAmong(tick++, [far, near], 0);
        }

        Assert.Equal(near.Id, brain.TargetId);
        Assert.False(brain.Combat.PullTrigger);
        Assert.Equal(FireHold.Reacting, guard.LastFire.Why);
        Assert.Equal(0, guard.Fire.BurstLeft);
        Assert.Equal(brain.TargetAimPoint, guard.LastFire.Point);
        for (int end = tick + 30; tick < end && !brain.Combat.PullTrigger; tick++)
        {
            brain.TickAmong(tick, [far, near], 0);
        }

        Assert.True(brain.Combat.PullTrigger);
        Assert.Equal(near.Id, mind.FocusHuman);
    }

    private static GraphFile GraphWithSideStep() => GraphFile.Read(GraphFileWriter.Write(4,
            [new(1, Vector3d.Zero), new(2, new Vector3d(5 * Metre, 0, 0)), new(3, new Vector3d(0, 15 * Metre, 0))],
            [new(1, 2, 1), new(1, 3, 1)]));

    private static (Igi1HumanAi Brain, GuardMind Mind) Guard(float light, GraphFile? graph = null,
        AiDifficulty difficulty = AiDifficulty.Normal, int phase = 0)
    {
        Igi1Stealth stealth = new(new StealthDirector(StealthTuning.For(difficulty)), new FixedLight(light));
        Igi1HumanAi brain = new(graph, Vector3d.Zero, facing: 0f, phase, seed: 1) { RuntimeId = 400 };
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
