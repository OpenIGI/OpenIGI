namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// The numbers the modern mind plays by: how fast a guard's meter fills and empties, where its rungs stand and how long each
/// step lasts. <b>Not retail</b>: the remaster's own, tuned in play, with the difficulty scaling how sharp the guards are.
/// </summary>
/// <remarks>Times are in ticks of the simulation's 30 Hz, distances in world units (4096 to the metre).</remarks>
public sealed record StealthTuning
{
    /// <summary>World units to the metre.</summary>
    public const double Metre = 4096.0;

    /// <summary>Ticks to the second.</summary>
    public const int TicksPerSecond = 30;

    /// <summary>Gets how much of the meter a full, close, clear sighting fills a second.</summary>
    public float GainPerSecond { get; init; } = 1.6f;

    /// <summary>Gets the share of a sighting's gain the edge of his eye gives (<see cref="SightZone.Peripheral"/>).</summary>
    public float PeripheralGain { get; init; } = 0.4f;

    /// <summary>Gets the share of a cone's reach a human he can hardly make out is seen at; the most visible is seen at all of it.</summary>
    public float DarkRangeShare { get; init; } = 0.35f;

    /// <summary>Gets how near, in front of him and in clear sight, he knows a human at once.</summary>
    public double InstantDistance { get; init; } = 2.0 * Metre;

    /// <summary>Gets the fewest ticks a meter takes from nothing to full, short of <see cref="InstantDistance"/>: the player's moment to react.</summary>
    public int MinimumTicksToDetect { get; init; } = 15;

    /// <summary>Gets how long the meter holds after the human is lost from sight, before it starts to fall.</summary>
    public int HoldTicks { get; init; } = 45;

    /// <summary>Gets how much of the meter falls a second once it is falling.</summary>
    public float DecayPerSecond { get; init; } = 0.12f;

    /// <summary>Gets how much falls a second while he is searching: he is slow to let it go.</summary>
    public float SearchingDecayPerSecond { get; init; } = 0.06f;

    /// <summary>Gets the meter at which he stops to look: suspicious.</summary>
    public float SuspicionThreshold { get; init; } = 0.3f;

    /// <summary>Gets the meter at which a suspicious guard is sure someone is here: searching.</summary>
    public float SearchThreshold { get; init; } = 0.7f;

    /// <summary>Gets the meter a searching guard needs to know the intruder when he sees them: he is already expecting them.</summary>
    public float SearchingCombatThreshold { get; init; } = 0.5f;

    /// <summary>Gets how a suspicious guard's eye is sharpened.</summary>
    public float SuspiciousGainScale { get; init; } = 1.3f;

    /// <summary>Gets how a searching guard's eye is sharpened.</summary>
    public float SearchingGainScale { get; init; } = 1.6f;

    /// <summary>Gets how much faster every eye fills while the base is on alert.</summary>
    public float AlertGainScale { get; init; } = 1.3f;

    /// <summary>Gets how much further every eye reaches while the base is on alert.</summary>
    public float AlertRangeScale { get; init; } = 1.2f;

    /// <summary>Gets the scale the difficulty puts on every eye.</summary>
    public float DifficultyGainScale { get; init; } = 1f;

    /// <summary>Gets how long he stands turning to what he noticed before he goes to see.</summary>
    public int NoticeTicks { get; init; } = 21;

    /// <summary>Gets the shortest he looks about once he is where it was.</summary>
    public int LookAroundMinTicks { get; init; } = 8 * TicksPerSecond;

    /// <summary>Gets the longest he looks about once he is where it was.</summary>
    public int LookAroundMaxTicks { get; init; } = 12 * TicksPerSecond;

    /// <summary>Gets how long a second thing he notices still counts with the first, which makes a suspicious guard search.</summary>
    public int SecondStimulusTicks { get; init; } = 20 * TicksPerSecond;

    /// <summary>Gets how long the intruder may be out of his sight before a fight becomes a search.</summary>
    public int LostContactTicks { get; init; } = 6 * TicksPerSecond;

    /// <summary>Gets how long a search lasts before he gives it up.</summary>
    public int SearchTicks { get; init; } = 60 * TicksPerSecond;

    /// <summary>Gets how long a search lasts while the alarm is up.</summary>
    public int AlarmSearchTicks { get; init; } = 120 * TicksPerSecond;

    /// <summary>Gets the most he takes to approach a place before he looks about from where he got to.</summary>
    public int ApproachTimeoutTicks { get; init; } = 25 * TicksPerSecond;

    /// <summary>Gets how long a guard takes to fire his first round at a target he has just seen: 0.45 s on Normal.</summary>
    public int ReactionTicks { get; init; } = 14;

    /// <summary>Gets the reaction added per metre of distance to the target: 0.01 s.</summary>
    public float ReactionTicksPerMetre { get; init; } = 0.3f;

    /// <summary>Gets the reaction added when the target was caught out of the corner of his eye: 0.3 s.</summary>
    public int PeripheralReactionTicks { get; init; } = 9;

    /// <summary>Gets how long after losing sight a guard re-acquires at half his reaction: 1 s.</summary>
    public int QuickReacquireTicks { get; init; } = 30;

    /// <summary>Gets how long after last seeing the target a guard still fires where he was: 3 s.</summary>
    public int SuppressWindowTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets the chance a round fired to suppress hits.</summary>
    public float SuppressHitProbability { get; init; } = 0.15f;

    /// <summary>Gets how many guards may fire accurately at one target at once; the rest suppress.</summary>
    public int AccurateShooters { get; init; } = 2;

    /// <summary>Gets the share of his accuracy a guard over <see cref="AccurateShooters"/> keeps.</summary>
    public float CrowdedAccuracyShare { get; init; } = 0.35f;

    /// <summary>Gets the share of the level's accuracy regained with each burst fired at a target without losing him, back up to all of it.</summary>
    public float AccuracyGainPerBurst { get; init; } = 0.25f;

    /// <summary>Gets the share of his accuracy a guard's first burst at a target has: half, as the original's own first burst.</summary>
    public float FirstBurstAccuracy { get; init; } = 0.5f;

    /// <summary>Gets the most any one round's chance to hit may be.</summary>
    public float MaximumHitProbability { get; init; } = 0.95f;

    /// <summary>Gets how near the line of fire a friend may stand before a guard holds his fire: 0.75 m.</summary>
    public double FriendlyLineRadius { get; init; } = 0.75 * Metre;

    /// <summary>Gets the narrowest yaw a guard must settle within to fire: 3°.</summary>
    public float MinimumFireYaw { get; init; } = 0.05235988f;

    /// <summary>Gets the width at the target a guard must settle within to fire: 0.6 m.</summary>
    public double FireSettleWidth { get; init; } = 0.6 * Metre;

    /// <summary>Gets the share of the clip below which a guard reloads while he cannot see his target: 30%.</summary>
    public float ReloadWhenUnseenShare { get; init; } = 0.3f;

    /// <summary>Gets the least a searcher looks about at each place he searches: three seconds.</summary>
    public int SearchLookMinTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets the most a searcher looks about at each place he searches: five seconds.</summary>
    public int SearchLookMaxTicks { get; init; } = 5 * TicksPerSecond;

    /// <summary>Gets the least radius the belief is laid over about where an intruder was last known to be: four metres.</summary>
    public double SearchSeedRadius { get; init; } = 4.0 * Metre;

    /// <summary>Gets how much wider than a noise's own uncertainty the belief is laid about it.</summary>
    public double SearchSeedSpreadScale { get; init; } = 1.5;

    /// <summary>Gets how often the belief spreads along the graph: every fifth of a second.</summary>
    public int SearchDiffuseTicks { get; init; } = 6;

    /// <summary>Gets the share of a node's belief that spreads to its neighbours each step.</summary>
    public float SearchDiffuseShare { get; init; } = 0.15f;

    /// <summary>Gets how far a searcher clears the nodes he can see: twenty metres.</summary>
    public double SearchClearRange { get; init; } = 20.0 * Metre;

    /// <summary>Gets the cosine of the widest angle off where he looks that a searcher clears a node at: seventy degrees.</summary>
    public double SearchClearConeCosine { get; init; } = 0.3420201433;

    /// <summary>Gets how near a node must be to be cleared without a sight line: two and a half metres.</summary>
    public double SearchClearNear { get; init; } = 2.5 * Metre;

    /// <summary>Gets how often a searcher clears what he sees: every tenth of a second.</summary>
    public int SearchClearTicks { get; init; } = 3;

    /// <summary>Gets how many sight lines every searcher together may cast a tick.</summary>
    public int SearchRaysPerTick { get; init; } = 16;

    /// <summary>Gets the height of a searcher's eye over a node: 1.6 metres.</summary>
    public double SearchEyeHeight { get; init; } = 1.6 * Metre;

    /// <summary>Gets the height over a node someone hiding there is seen at: a crouching man's chest, 0.9 metres.</summary>
    public double SearchTargetHeight { get; init; } = 0.9 * Metre;

    /// <summary>Gets the distance at which a node's worth to a searcher is halved: fifteen metres.</summary>
    public double SearchGoalHalfCost { get; init; } = 15.0 * Metre;

    /// <summary>Gets how near another searcher's goal a node may not be chosen: five metres.</summary>
    public double SearchClaimRadius { get; init; } = 5.0 * Metre;

    /// <summary>Gets the least share of the remaining belief a node needs to be worth a walk: half a percent.</summary>
    public float SearchLeastGoalShare { get; init; } = 0.005f;

    /// <summary>
    /// Gets the belief below which a search is done: practically none of it left anywhere. A searcher who keeps looking about keeps
    /// taking belief away even from places he has not been, so what is left says little on its own of where he has searched; a
    /// search mostly ends when its time is up, having gone to the likeliest places first, and early only once nothing is left.
    /// </summary>
    public float ExhaustedBelief { get; init; } = 0.00001f;

    /// <summary>
    /// Gets the least a search runs before it may end searched out: twenty-five seconds. Belief spreads slower at its edge than
    /// a man can run, so a search that saw everything near at once has not yet looked where he could have got to.
    /// </summary>
    public int SearchLeastTicks { get; init; } = 25 * TicksPerSecond;

    /// <summary>Gets the most steps a belief laid from old knowledge is spread at once, for the time the intruder has had since: thirty seconds' worth.</summary>
    public int SearchMostCatchUpSteps { get; init; } = 150;

    /// <summary>Gets how long a belief nobody searches is kept: a minute.</summary>
    public int SearchMapIdleTicks { get; init; } = 60 * TicksPerSecond;

    /// <summary>Gets how often a base's guards check in by radio: every forty-five seconds, give or take <see cref="RadioJitterTicks"/>.</summary>
    public int RadioPeriodTicks { get; init; } = 45 * TicksPerSecond;

    /// <summary>Gets how much a base's radio period varies, either way: fifteen seconds.</summary>
    public int RadioJitterTicks { get; init; } = 15 * TicksPerSecond;

    /// <summary>Gets how many guards a base may find missing at one check before it goes on alert: two.</summary>
    public int MissingForAlert { get; init; } = 2;

    /// <summary>Gets how long the base stays in alarm once the siren is off and nobody fights: ninety seconds.</summary>
    public int AlarmCalmTicks { get; init; } = 90 * TicksPerSecond;

    /// <summary>Gets the longest a guard is given to reach the alarm and set it off: thirty seconds.</summary>
    public int AlarmRunTicks { get; init; } = 30 * TicksPerSecond;

    /// <summary>Gets how far a guard seized from behind is heard struggling: three metres.</summary>
    public double GrabNoiseRadius { get; init; } = 3.0 * Metre;

    /// <summary>Gets how far from a node a wall counts as cover: a metre and a half.</summary>
    public double CoverProbe { get; init; } = 1.5 * Metre;

    /// <summary>Gets the height cover is felt for to kneel behind: 0.8 metres.</summary>
    public double CoverLowHeight { get; init; } = 0.8 * Metre;

    /// <summary>Gets the height cover is felt for to stand behind: 1.5 metres.</summary>
    public double CoverHighHeight { get; init; } = 1.5 * Metre;

    /// <summary>Gets how many rays every guard together may cast a tick weighing where to stand.</summary>
    public int TacticalRaysPerTick { get; init; } = 24;

    /// <summary>Gets how often a fight's roles are dealt out again: every second.</summary>
    public int RoleTicks { get; init; } = TicksPerSecond;

    /// <summary>Gets how far from the enemy a guard is one of the group fighting him: thirty metres.</summary>
    public double SquadRange { get; init; } = 30.0 * Metre;

    /// <summary>Gets the most guards a group fighting one enemy has: five.</summary>
    public int SquadMost { get; init; } = 5;

    /// <summary>Gets how many of a group keep the enemy's head down: two.</summary>
    public int Suppressors { get; init; } = 2;

    /// <summary>Gets the most cosine of the angle a flank is off the group's line to the enemy: sixty degrees or more.</summary>
    public double FlankCosine { get; init; } = 0.5;

    /// <summary>Gets the nearest a flank may be to the enemy: eight metres.</summary>
    public double FlankNear { get; init; } = 8.0 * Metre;

    /// <summary>Gets the farthest a flank may be from the enemy: twenty-five metres.</summary>
    public double FlankFar { get; init; } = 25.0 * Metre;

    /// <summary>Gets how much more a flanker's way costs through a node the enemy can see: four times.</summary>
    public float ExposedWeight { get; init; } = 4f;

    /// <summary>Gets how long a flank may take before the flanker gives it up: twenty seconds.</summary>
    public int FlankTicks { get; init; } = 20 * TicksPerSecond;

    /// <summary>Gets how far round a guard looks for a better place to stand: twenty metres.</summary>
    public double PositionRadius { get; init; } = 20.0 * Metre;

    /// <summary>Gets the range an advancing guard closes to: twelve metres.</summary>
    public double AdvanceRange { get; init; } = 12.0 * Metre;

    /// <summary>Gets the range a guard keeping the enemy's head down keeps: twenty metres.</summary>
    public double SuppressRange { get; init; } = 20.0 * Metre;

    /// <summary>Gets how long an advancing guard who has moved waits before the next of his group moves: three seconds.</summary>
    public int BoundTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets how long a guard with no line of fire waits before he moves to one: three seconds.</summary>
    public int BlindTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets how hurt a guard is before he falls back: under thirty percent left.</summary>
    public float RetreatHealth { get; init; } = 0.3f;

    /// <summary>Gets how much farther from the enemy a guard falling back goes: ten metres.</summary>
    public double RetreatDistance { get; init; } = 10.0 * Metre;

    /// <summary>Gets how long the enemy must have sat unseen in one place before a grenade is thrown at him: three seconds.</summary>
    public int DugInTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets the nearest a grenade is thrown from: eight metres.</summary>
    public double GrenadeNear { get; init; } = 8.0 * Metre;

    /// <summary>Gets the farthest a grenade is thrown from: twenty-five metres.</summary>
    public double GrenadeFar { get; init; } = 25.0 * Metre;

    /// <summary>Gets how near a friend may be to where a grenade lands: no nearer than five metres.</summary>
    public double GrenadeFriendRadius { get; init; } = 5.0 * Metre;

    /// <summary>Gets how long the base waits between grenades: ten seconds.</summary>
    public int GrenadeTicks { get; init; } = 10 * TicksPerSecond;

    /// <summary>Gets how far a guard looking about sweeps his head either side of where he faces: sixty degrees.</summary>
    public float HeadSweep { get; init; } = 1.0472f;

    /// <summary>Gets how long one sweep of his head, there and back, takes: four seconds.</summary>
    public int HeadSweepTicks { get; init; } = 4 * TicksPerSecond;

    /// <summary>Gets the farthest a guard turns his head toward what he heard or glimpsed before his body follows: seventy degrees.</summary>
    public float HeadGlanceLimit { get; init; } = 1.2217f;

    /// <summary>Gets how fast his head turns: two hundred degrees a second.</summary>
    public float HeadTurnPerTick { get; init; } = 3.4907f / TicksPerSecond;

    /// <summary>Gets the tuning for a difficulty: an easy guard is slower to notice, a hard one quicker.</summary>
    /// <param name="difficulty">The difficulty.</param>
    /// <returns>The tuning.</returns>
    public static StealthTuning For(AiDifficulty difficulty) => difficulty switch
    {
        AiDifficulty.Easy => new StealthTuning { DifficultyGainScale = 0.8f, ReactionTicks = 21 },
        AiDifficulty.Hard => new StealthTuning { DifficultyGainScale = 1.25f, ReactionTicks = 9 },
        _ => new StealthTuning(),
    };
}
