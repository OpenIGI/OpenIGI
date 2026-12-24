using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;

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

    /// <summary>How far a guard's trunk leans for each metre a second his speed has just changed by, radians (3.4°).</summary>
    public const float StartLean = 0.06f;

    /// <summary>Gets what the guards do about each kind of thing they hear.</summary>
    public EventTable Events { get; init; } = EventTable.Standard;

    /// <summary>Gets how much of the wait before a guard sets off for something heard goes by how far off it was; the rest by chance.</summary>
    public float EventDelayDistanceShare { get; init; } = 0.8f;

    /// <summary>Gets how long a guard takes to be sure of someone in his sight, by where they are, how they stand and his frame of mind.</summary>
    public DetectionTimes Detection { get; init; } = DetectionTimes.Standard;

    /// <summary>Gets how near a guard senses someone in his sight almost at once, whichever cone they are in: five metres.</summary>
    public double CloseSenseDistance { get; init; } = 5.0 * Metre;

    /// <summary>Gets how many times longer a guard takes to be sure of someone who has never yet had him in their own view: three.</summary>
    public float UnwatchedTimeScale { get; init; } = 3f;

    /// <summary>Gets half the angle of a human's own view, within which a guard counts as having been in it: forty-five degrees.</summary>
    public float WatchedHalfAngle { get; init; } = 0.7853982f;

    /// <summary>Gets the share of a cone's reach a human he can hardly make out is seen at; the most visible is seen at all of it.</summary>
    public float DarkRangeShare { get; init; } = 0.35f;


    /// <summary>Gets how long the meter holds after the human is lost from sight, before it starts to fall.</summary>
    public int HoldTicks { get; init; } = 45;

    /// <summary>Gets how much of the meter falls a second once it is falling.</summary>
    public float DecayPerSecond { get; init; } = 0.12f;

    /// <summary>Gets how much falls a second while he is searching: he is slow to let it go.</summary>
    public float SearchingDecayPerSecond { get; init; } = 0.06f;

    /// <summary>Gets the meter past which someone he then loses sight of was "something there", which he goes to look into: a half.</summary>
    public float HalfSeenThreshold { get; init; } = 0.5f;

    /// <summary>Gets how long after going to look into something half seen he does not start again for another: ten seconds.</summary>
    public int HalfSeenRestTicks { get; init; } = 10 * TicksPerSecond;

    /// <summary>Gets the meter from which he turns his head onto whom he is about to be sure of: the last fifth.</summary>
    public float AboutToDetect { get; init; } = 0.8f;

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

    /// <summary>
    /// Gets how long nobody may have seen or heard whom a guard fights, his place last known for sure, before one of them charges
    /// it and the fight becomes a search: 15 s.
    /// </summary>
    public int LostContactTicks { get; init; } = 15 * TicksPerSecond;

    /// <summary>Gets how far a guard's torch lights: 15 m, in world units.</summary>
    public double TorchReach { get; init; } = 15.0 * Metre;

    /// <summary>Gets the cosine of how far to either side of where it points a torch lights: 15 degrees.</summary>
    public double TorchCosine { get; init; } = 0.96592583;

    /// <summary>Gets how far above or below a torch's beam the middle of a body may be and still be caught by it: 0.75 m.</summary>
    public double TorchBodyReach { get; init; } = 0.75 * Metre;

    /// <summary>Gets how high a guard carries his torch: 1.3 m, in world units.</summary>
    public double TorchHeight { get; init; } = 1.3 * Metre;

    /// <summary>
    /// Gets the light a searching guard stands in below which he lights his torch (<see cref="TargetVisibility"/>'s measure):
    /// the open ground of a level made as night reads 0.27 to 0.33, and what a lamp lights there 0.39 and over.
    /// </summary>
    public float TorchOnLight { get; init; } = 0.36f;

    /// <summary>Gets the light he stands in at or above which he puts it out again.</summary>
    public float TorchOffLight { get; init; } = 0.42f;

    /// <summary>Gets how often he looks at the light he stands in, for his torch: twice a second.</summary>
    public int TorchCheckTicks { get; init; } = TicksPerSecond / 2;

    /// <summary>Gets how long a guard keeps an enemy he has just made out to himself before he calls it out: 1.5 s.</summary>
    public int DetectionPassTicks { get; init; } = 45;

    /// <summary>Gets how long after his call the base and the guards about him know: half a second.</summary>
    public int CallHeardTicks { get; init; } = TicksPerSecond / 2;

    /// <summary>Gets how far off a guard who sees the caller comes to his call: 25 m, in world units.</summary>
    public double CallSeenRange { get; init; } = 25.0 * Metre;

    /// <summary>Gets how near a friend is hit or falls for a guard to see it over the whole half of the world before him: 8 m.</summary>
    public double FriendShotRange { get; init; } = 8.0 * Metre;

    /// <summary>Gets how far off a guard looking that way sees a friend hit or fall: 20 m, in world units.</summary>
    public double FriendShotFarRange { get; init; } = 20.0 * Metre;

    /// <summary>Gets the cosine of how far off the way he looks a friend near him may be for him to see it happen: a quarter turn.</summary>
    public double FriendShotNearCosine { get; init; }

    /// <summary>Gets the cosine of how far off the way he looks a friend a way off may be for him to see it happen: 45 degrees.</summary>
    public double FriendShotFarCosine { get; init; } = 0.70710678;

    /// <summary>Gets how much of the way from his friend to whoever fired a witness begins his search: half.</summary>
    public double FriendShotLeadShare { get; init; } = 0.5;

    /// <summary>Gets the farthest from his friend a witness begins his search, however far off the shot came from: 20 m.</summary>
    public double FriendShotLeadMost { get; init; } = 20.0 * Metre;

    /// <summary>Gets how far about that place whoever fired may be, to a witness: 8 m, in world units.</summary>
    public double FriendShotSpread { get; init; } = 8.0 * Metre;

    /// <summary>Gets how long after a round hit a guard his fall counts as that round's, already seen: a fifth of a second.</summary>
    public int FriendShotFreshTicks { get; init; } = 6;

    /// <summary>Gets how near a guard goes down for one who does not see it to hear him fall: 5 m, in world units.</summary>
    public double BodyFallRange { get; init; } = 5.0 * Metre;

    /// <summary>Gets how long the enemy a guard fights is out of his sight before he turns on another he sees: half a second.</summary>
    public int TargetSwitchLostTicks { get; init; } = TicksPerSecond / 2;

    /// <summary>Gets how near his enemy is for a guard to leave him for no other: three metres, in world units.</summary>
    public double TargetKeepWithin { get; init; } = 3.0 * Metre;

    /// <summary>Gets how far off his enemy may be for the near margin to hold: five metres, in world units.</summary>
    public double TargetMidRange { get; init; } = 5.0 * Metre;

    /// <summary>Gets how far off his enemy may be for the middle margin to hold: ten metres, in world units.</summary>
    public double TargetFarRange { get; init; } = 10.0 * Metre;

    /// <summary>Gets how much nearer another enemy must be than his own, his own near: one metre, in world units.</summary>
    public double TargetNearMargin { get; init; } = 1.0 * Metre;

    /// <summary>Gets how much nearer another enemy must be than his own, his own a middling way off: two metres, in world units.</summary>
    public double TargetMidMargin { get; init; } = 2.0 * Metre;

    /// <summary>Gets how much nearer another enemy must be than his own, his own far off: five metres, in world units.</summary>
    public double TargetFarMargin { get; init; } = 5.0 * Metre;

    /// <summary>Gets that time when his place is only known about -- heard, not seen: 1 s.</summary>
    public int LostContactAboutTicks { get; init; } = TicksPerSecond;

    /// <summary>Gets how near the place he charges a guard drops from a run to a walk: 5 m.</summary>
    public double ChargeWalkDistance { get; init; } = 5.0 * Metre;

    /// <summary>Gets how long nobody's round may have hit whom a group fights before one of them goes round his side: 10 s.</summary>
    public int FlankAfterNoHitTicks { get; init; } = 10 * TicksPerSecond;

    /// <summary>Gets how long after a grenade is thrown at him one of them goes round his side: 3 s.</summary>
    public int FlankAfterGrenadeTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets how many bursts running, fired with every chance to hit, must hit nothing for a guard to move closer: 2.</summary>
    public int MissesToMove { get; init; } = 2;

    /// <summary>Gets the share of his distance from his enemy a guard moving closer goes to: 0.75.</summary>
    public double MoveCloserShare { get; init; } = 0.75;

    /// <summary>Gets how far from where he stands, straight, a guard moving closer looks for his place: 7 m.</summary>
    public double MoveCloserReach { get; init; } = 7.0 * Metre;

    /// <summary>Gets how long a search lasts before he gives it up.</summary>
    public int SearchTicks { get; init; } = 60 * TicksPerSecond;

    /// <summary>Gets how long a guard searches about a body once he has told the base of it: 30 s.</summary>
    public int BodySearchTicks { get; init; } = 30 * TicksPerSecond;

    /// <summary>Gets how near a body he is running to a guard stops: 0.8 m.</summary>
    public double BodyStopDistance { get; init; } = 0.8 * Metre;

    /// <summary>Gets how long a guard is down by a body before the base hears of it from him: three seconds.</summary>
    public int BodyCheckTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets the longest he is waited for to get back on his feet by a body before he goes on regardless: three seconds.</summary>
    public int BodyRiseTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets how far from where he saw it a body may lie, when he gets there, and still be there for him to get down by: 2 m.</summary>
    public double BodyGoneDistance { get; init; } = 2.0 * Metre;

    /// <summary>Gets how far his head tips down at a body he is down by, radians: twenty degrees.</summary>
    public float BodyCheckNod { get; init; } = -0.3490659f;

    /// <summary>Gets how near each other two guards stand to know of each other without looking: 7.5 m.</summary>
    public double NeighbourDistance { get; init; } = 7.5 * Metre;

    /// <summary>Gets how long two guards must have stood that near before each would miss the other: four seconds.</summary>
    public int NeighbourLinkTicks { get; init; } = 4 * TicksPerSecond;

    /// <summary>Gets how long after a guard goes down the ones who stood with him miss him: seven seconds.</summary>
    public int NeighbourMissTicks { get; init; } = 7 * TicksPerSecond;

    /// <summary>Gets how long a guard shakes his head over a place he found nothing at, before he goes back: 1.2 s.</summary>
    public int DismissTicks { get; init; } = 36;

    /// <summary>Gets how long each swing of that shake of his head takes: three tenths of a second.</summary>
    public int DismissSwingTicks { get; init; } = 9;

    /// <summary>Gets how far to either side his head goes in it, radians: twenty degrees.</summary>
    public float DismissTurn { get; init; } = 0.3490659f;

    /// <summary>Gets how long a search lasts while the alarm is up.</summary>
    public int AlarmSearchTicks { get; init; } = 120 * TicksPerSecond;

    /// <summary>Gets the most he takes to approach a place before he looks about from where he got to.</summary>
    public int ApproachTimeoutTicks { get; init; } = 25 * TicksPerSecond;

    /// <summary>Gets how near an enemy he is suddenly sure of catches him off his guard: 3.5 m.</summary>
    public double SurpriseDistance { get; init; } = 3.5 * Metre;

    /// <summary>Gets the pause when caught off guard at arm's length. The pose can finish while aiming.</summary>
    public int SurpriseTicks { get; init; } = 7;

    /// <summary>Gets the time for the visual startle to settle.</summary>
    public int SurprisePoseTicks { get; init; } = 2 * TicksPerSecond;

    /// <summary>Gets how long the start he gives at something he takes notice of lasts: 0.8 s.</summary>
    public int SmallReactionTicks { get; init; } = 24;

    /// <summary>Gets how long the start he gives at something that makes him jump lasts: 0.9 s.</summary>
    public int BigReactionTicks { get; init; } = 27;

    /// <summary>Gets how long a start roots a guard who was not searching to the spot before he goes to it: 0.4 s.</summary>
    public int ReactionRootTicks { get; init; } = 12;

    /// <summary>Gets how long after a start nothing lesser or alike starts him again: 3 s.</summary>
    public int ReactionRestTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets how long his flinch at a round past him lasts: 0.4 s.</summary>
    public int FlinchTicks { get; init; } = 12;

    /// <summary>Gets how long he cowers when fire puts him down: 0.8 s.</summary>
    public int CowerTicks { get; init; } = 24;

    /// <summary>Gets how many rounds past his head, close together, put a guard down: four.</summary>
    public int SuppressedByRounds { get; init; } = 4;

    /// <summary>Gets how close together those rounds must come: within a second.</summary>
    public int SuppressedCountTicks { get; init; } = TicksPerSecond;

    /// <summary>Gets how near his head a round must pass to count: 2 m, which is as wide as the game's own test for a near miss.</summary>
    public double SuppressedRadius { get; init; } = 2.0 * Metre;

    /// <summary>Gets how long fire keeps a guard down from the last round that did: 6 s.</summary>
    public int SuppressedTicks { get; init; } = 6 * TicksPerSecond;

    /// <summary>Gets the least a guard fire puts down stays crouched: 1 s.</summary>
    public int SuppressedLeastCrouchTicks { get; init; } = TicksPerSecond;

    /// <summary>Gets the most a guard fire puts down stays crouched: 2 s.</summary>
    public int SuppressedMostCrouchTicks { get; init; } = 2 * TicksPerSecond;

    /// <summary>Gets how far off a thing starts him a size less than it would close by: 15 m.</summary>
    public double ReactionNearDistance { get; init; } = 15.0 * Metre;

    /// <summary>Gets how far off a thing starts him two sizes less: 40 m.</summary>
    public double ReactionFarDistance { get; init; } = 40.0 * Metre;

    /// <summary>Gets total response times in ticks for an exposed threat directly ahead within ten metres.</summary>
    public (int Calm, int Suspicious, int Combat, int Hit) CloseResponse { get; init; } = (18, 12, 8, 6);

    /// <summary>Gets the base reaction after recognition for a distant or poorly seen target.</summary>
    public int ReactionTicks { get; init; } = 14;

    /// <summary>Gets the reaction added per metre of distance to the target: 0.01 s.</summary>
    public float ReactionTicksPerMetre { get; init; } = 0.3f;

    /// <summary>Gets the reaction added when the target was caught out of the corner of his eye: 0.3 s.</summary>
    public int PeripheralReactionTicks { get; init; } = 9;

    /// <summary>Gets how long after losing sight a guard re-acquires at half his reaction: 1 s.</summary>
    public int QuickReacquireTicks { get; init; } = 30;

    /// <summary>Gets the least a guard goes on firing where he last saw a target he has lost, before he holds his fire: 3 s.</summary>
    public int HoldFireLeastTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets the most he goes on firing there: 4 s.</summary>
    public int HoldFireMostTicks { get; init; } = 4 * TicksPerSecond;

    /// <summary>Gets the least ticks between any two calls by a base's guards, one voice at a time: 1 s.</summary>
    public int BarkLeastGapTicks { get; init; } = TicksPerSecond;

    /// <summary>Gets the least ticks between two calls made in the fight: 2 s.</summary>
    public int FightBarkGapTicks { get; init; } = 2 * TicksPerSecond;

    /// <summary>Gets the least ticks between two calls that an enemy is found: 10 s.</summary>
    public int DetectionBarkGapTicks { get; init; } = 10 * TicksPerSecond;

    /// <summary>Gets how long out of a fighting guard's sight an enemy must have been for seeing him again to be called out: 1 s.</summary>
    public int SeenAgainTicks { get; init; } = TicksPerSecond;

    /// <summary>Gets how long a guard's rounds cannot hit a target who has come into his sight, by how he is exposed.</summary>
    public HitDelay HitDelays { get; init; } = HitDelay.Standard;

    /// <summary>Gets how long a guard must have gone without seeing his target for that wait to start afresh when he sees him again: 20 s.</summary>
    public int HitDelayResetTicks { get; init; } = 20 * TicksPerSecond;

    /// <summary>Gets how far from where he was lost a target must reappear for that wait to start afresh: 2.5 m.</summary>
    public double HitDelayResetDistance { get; init; } = 2.5 * Metre;

    /// <summary>Gets the chance a round fired to suppress hits.</summary>
    public float SuppressHitProbability { get; init; } = 0.15f;

    /// <summary>Gets how many guards may fire accurately at one target at once; the rest suppress.</summary>
    public int AccurateShooters { get; init; } = 2;

    /// <summary>Gets the share of his accuracy a guard over <see cref="AccurateShooters"/> keeps.</summary>
    public float CrowdedAccuracyShare { get; init; } = 0.35f;


    /// <summary>Gets the most any one round's chance to hit may be.</summary>
    public float MaximumHitProbability { get; init; } = 0.95f;

    /// <summary>Gets how near the line of fire a friend may stand before a guard holds his fire: 0.75 m.</summary>
    public double FriendlyLineRadius { get; init; } = 0.75 * Metre;

    /// <summary>Gets the narrowest yaw a guard must settle within to fire: 3°.</summary>
    public float MinimumFireYaw { get; init; } = 0.05235988f;

    /// <summary>Gets the width at the target a guard must settle within to fire: 0.6 m.</summary>
    public double FireSettleWidth { get; init; } = 0.6 * Metre;

    /// <summary>Gets the share of the clip at or below which a guard reloads while he cannot see his target: a fifth.</summary>
    public float ReloadWhenUnseenShare { get; init; } = 0.2f;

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

    /// <summary>
    /// Gets how near a place a searching guard stands for it to be his: nobody else is sent to stand there with him, in world
    /// units.
    /// </summary>
    public double RallyTakenRadius { get; init; } = 2.5 * Metre;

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

    /// <summary>Gets the chance that a searcher, on a stretch of his walk, throws a look behind him: three in ten.</summary>
    public float SearchLookBackChance { get; init; } = 0.3f;

    /// <summary>Gets the least a searcher's look behind him is held: two seconds.</summary>
    public int SearchLookBackLeastTicks { get; init; } = 2 * TicksPerSecond;

    /// <summary>Gets the most a searcher's look behind him is held: four seconds.</summary>
    public int SearchLookBackMostTicks { get; init; } = 4 * TicksPerSecond;

    /// <summary>Gets how near either end of a stretch of his walk a searcher keeps his eyes ahead: three metres.</summary>
    public double SearchLookBackFromEnd { get; init; } = 3.0 * Metre;

    /// <summary>Gets the least of his walk a searcher must have left to throw a look behind him: five metres.</summary>
    public double SearchLookBackLeastLeft { get; init; } = 5.0 * Metre;

    /// <summary>
    /// Gets how long a stretch of a searcher's walk is, each weighed once for a look behind: eight metres, the shortest on which he
    /// can be clear of both its ends by <see cref="SearchLookBackFromEnd"/> and <see cref="SearchLookBackLeastLeft"/>.
    /// </summary>
    public double SearchLookBackStretch { get; init; } = 8.0 * Metre;

    /// <summary>Gets how far round a searcher looking behind him turns his look, over one shoulder or the other: 110 degrees.</summary>
    public float SearchLookBackTurn { get; init; } = 1.919862f;

    /// <summary>Gets the most the guard who leads a search waits before he acts on it: half a second.</summary>
    public int SearchLeaderStartMostTicks { get; init; } = TicksPerSecond / 2;

    /// <summary>Gets how long the guard a search's leader sends waits before he sets off: a second.</summary>
    public int SearchSecondStartTicks { get; init; } = TicksPerSecond;

    /// <summary>Gets how long the rest of a search wait before they act on it: three seconds.</summary>
    public int SearchOthersStartTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets the least a guard told of a search by another stands before he sets off on it: a second.</summary>
    public int SearchToldLeastTicks { get; init; } = TicksPerSecond;

    /// <summary>Gets the most a guard told of a search by another stands before he sets off on it: five seconds.</summary>
    public int SearchToldMostTicks { get; init; } = 5 * TicksPerSecond;

    /// <summary>Gets how far from where a fight lost its enemy the search for him begins: ten metres.</summary>
    public double SearchRingInner { get; init; } = 10.0 * Metre;

    /// <summary>Gets how wide the ring a search after a fight begins in is: five metres.</summary>
    public double SearchRingWidth { get; init; } = 5.0 * Metre;

    /// <summary>Gets how near the enemy himself a search after a fight never sends a searcher to stand: five metres.</summary>
    public double SearchKeepOffIntruder { get; init; } = 5.0 * Metre;

    /// <summary>Gets how long a guard who has fought, and finds his enemy again in his search, fires wild before he aims: a second.</summary>
    public int SprayTicks { get; init; } = TicksPerSecond;

    /// <summary>Gets how long a guard about to fire wild may take to get his first round off before he gives it up: two seconds.</summary>
    public int SprayWaitTicks { get; init; } = 2 * TicksPerSecond;

    /// <summary>Gets how far off his enemy a guard firing wild may face and still fire: thirty degrees.</summary>
    public float SprayYawTolerance { get; init; } = 0.5235988f;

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

    /// <summary>Gets how long to let a teammate cross the line of fire before looking for a clear shot nearby.</summary>
    public int BlockedShotTicks { get; init; } = TicksPerSecond;

    /// <summary>Gets how long a combat route may make no progress before the guard abandons it.</summary>
    public int RouteStallTicks { get; init; } = 2 * TicksPerSecond;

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

    /// <summary>Gets how long the base waits between grenades: twenty seconds.</summary>
    public int GrenadeTicks { get; init; } = 20 * TicksPerSecond;

    /// <summary>
    /// Gets how far from a thing heard or seen the guard who goes to see it may be: thirty metres. The nearest within it goes,
    /// not always the one who noticed it.
    /// </summary>
    public double InvestigateRange { get; init; } = 30.0 * Metre;

    /// <summary>Gets how far above or below a thing a guard may be and still be sent to see it, or to help: seven metres.</summary>
    public double InvestigateHeight { get; init; } = 7.0 * Metre;

    /// <summary>Gets how near two places a guard goes to see must be to be the same thing to see: six metres.</summary>
    public double InvestigateShareRadius { get; init; } = 6.0 * Metre;

    /// <summary>Gets how far from a thing to see a second guard may be to be called to help with it: twenty metres.</summary>
    public double AssistRange { get; init; } = 20.0 * Metre;

    /// <summary>Gets how far from his friend a guard called to help must be to walk over to him first: four metres.</summary>
    public double AssistJoinDistance { get; init; } = 4.0 * Metre;

    /// <summary>Gets how far short of his friend a guard called to help stops: three metres.</summary>
    public double AssistStopShort { get; init; } = 3.0 * Metre;

    /// <summary>Gets how long a guard called to help looks at his friend once with him: a second and a half.</summary>
    public int AssistLookTicks { get; init; } = (3 * TicksPerSecond) / 2;

    /// <summary>Gets how far from the thing to see the guard helping looks, apart from his friend: two metres.</summary>
    public double AssistSpread { get; init; } = 2.0 * Metre;

    /// <summary>Gets how long a guard waits on a friend who went down unseen before he calls him and goes to look: five seconds.</summary>
    public int ReportInTicks { get; init; } = 5 * TicksPerSecond;

    /// <summary>Gets how far what a guard goes to see may move before he is sent on to where it is now: four metres.</summary>
    public double RefocusDistance { get; init; } = 4.0 * Metre;

    /// <summary>Gets how long after being hit on the move a guard still makes for cover: five seconds.</summary>
    public int HitOnTheMoveTicks { get; init; } = 5 * TicksPerSecond;

    /// <summary>Gets how near the enemy a guard hit on the move must be to make for cover: twenty metres.</summary>
    public double HitCoverRange { get; init; } = 20.0 * Metre;

    /// <summary>Gets how far a guard hit on the move runs for cover: ten metres.</summary>
    public double CoverRadius { get; init; } = 10.0 * Metre;

    /// <summary>Gets how near the place he fights from a guard must stand to count as at it: one metre.</summary>
    public double CoverReach { get; init; } = 1.0 * Metre;

    /// <summary>Gets the walk to cover past which it may lie no farther from the enemy than <see cref="CoverFarRangeShare"/> of his range now: ten metres.</summary>
    public double CoverFarWalk { get; init; } = 10.0 * Metre;

    /// <summary>Gets how much farther from the enemy than he is now cover a long walk off may lie: a quarter again.</summary>
    public double CoverFarRangeShare { get; init; } = 1.25;

    /// <summary>Gets the share of his range the enemy cover a guard closing in takes may lie at, at most: four fifths.</summary>
    public double AdvanceCoverShare { get; init; } = 0.8;

    /// <summary>
    /// Gets the cosine of how far round him the enemy must go from the way his cover faced them when he took it for him to weigh
    /// it again: sixty degrees. Nearer than that, the cover he fights from stays his.
    /// </summary>
    public float CoverHoldCosine { get; init; } = 0.5f;

    /// <summary>Gets how long a guard in cover waits before he looks out again: half a second.</summary>
    public int PeekWaitTicks { get; init; } = TicksPerSecond / 2;

    /// <summary>Gets the cosine of the turn past which a guard in cover waits longer to look out: thirty degrees.</summary>
    public float PeekTurnCosine { get; init; } = 0.8660254f;

    /// <summary>Gets how much longer he waits for a turn, per unit of one less its cosine: four seconds.</summary>
    public float PeekTurnWaitSeconds { get; init; } = 4f;

    /// <summary>Gets the longest a turn makes him wait in cover: four thirds of a second.</summary>
    public int PeekLongestWaitTicks { get; init; } = 40;

    /// <summary>Gets the least a guard stays looked out of his cover: three tenths of a second.</summary>
    public int PeekOutTicks { get; init; } = 9;

    /// <summary>Gets how long after his last shot a guard looked out of his cover stays out: five seconds.</summary>
    public int PeekFiringTicks { get; init; } = 5 * TicksPerSecond;

    /// <summary>Gets how long the body takes to look out of cover or get back behind it: a quarter of a second.</summary>
    public int PeekMoveTicks { get; init; } = 8;

    /// <summary>Gets how far the lean round a wall's edge puts a guard's eye to the side, in world units: the peek pose's own.</summary>
    public double PeekLeanReach { get; init; } = PeekPose.LeanEyeReach * Metre;

    /// <summary>Gets how lately a guard in cover must have been hit, or put down by fire, to be pinned down: two seconds.</summary>
    public int PinnedHitTicks { get; init; } = 2 * TicksPerSecond;

    /// <summary>Gets how near the enemy a guard in cover must be to be pinned down: twenty metres.</summary>
    public double PinnedRange { get; init; } = 20.0 * Metre;

    /// <summary>Gets how long a friend looks out to draw the fire of whoever pins a guard down: three seconds.</summary>
    public int CoveringFireTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets how long the guard pinned down then looks out to fire, his friend covering him: a second and a half.</summary>
    public int PinnedFireTicks { get; init; } = (3 * TicksPerSecond) / 2;

    /// <summary>Gets how far from a live grenade a guard runs to be clear of it: seven metres, a frag grenade's reach.</summary>
    public double GrenadeBlastRadius { get; init; } = 7.0 * Metre;

    /// <summary>Gets how long a guard who sees a live grenade by him stands startled before he runs: half a second.</summary>
    public int GrenadeHoldTicks { get; init; } = TicksPerSecond / 2;

    /// <summary>Gets the longest a grenade he runs from can still be live: its four-second fuse.</summary>
    public int GrenadeFuseTicks { get; init; } = 4 * TicksPerSecond;

    /// <summary>
    /// Gets how a guard with nothing on his mind looks about: glances up to 22.5 degrees aside and 5 up or down, a new one every
    /// one to two seconds; head 100 and trunk 90 degrees a second, the trunk left be within 25 degrees.
    /// </summary>
    public LookMode CalmLook { get; init; } = new(0.3926991f, -0.0872665f, 0.0872665f, 1.745329f, 1.570796f, 0.4363323f, TicksPerSecond, 2 * TicksPerSecond);

    /// <summary>
    /// Gets how a guard looking into something looks about: glances up to 37.5 degrees aside, 10 down and 15 up, a new one every
    /// half to one second; head 150 and trunk 120 degrees a second, the trunk left be within 25 degrees.
    /// </summary>
    public LookMode InvestigateLook { get; init; } = new(0.6544985f, -0.1745329f, 0.2617994f, 2.617994f, 2.094395f, 0.4363323f, TicksPerSecond / 2, TicksPerSecond);

    /// <summary>
    /// Gets how a guard searching looks about: looks up to 70 degrees aside, 10 down and 15 up, each held five to ten seconds;
    /// head 150 and trunk 130 degrees a second, the trunk left be within 15 degrees.
    /// </summary>
    public LookMode SearchLook { get; init; } = new(1.22173f, -0.1745329f, 0.2617994f, 2.617994f, 2.268928f, 0.2617994f, 5 * TicksPerSecond, 10 * TicksPerSecond);

    /// <summary>Gets how a guard fighting an enemy he sees looks: straight at him, head 864 and trunk 720 degrees a second.</summary>
    public LookMode FightLook { get; init; } = new(0f, 0f, 0f, 15.07964f, 12.56637f, 0f, 0, 0);

    /// <summary>
    /// Gets how a guard in a fight looks about where he last knew his enemy: glances up to 22.5 degrees aside and 10 up or down, a
    /// new one every one to two seconds; head 110 and trunk 100 degrees a second, the trunk turning with every one.
    /// </summary>
    public LookMode LastKnownLook { get; init; } = new(0.3926991f, -0.1745329f, 0.1745329f, 1.919862f, 1.745329f, 0f, TicksPerSecond, 2 * TicksPerSecond);

    /// <summary>Gets the farthest aside a guard looks without turning his body: sixty degrees.</summary>
    public float HeadGlanceLimit { get; init; } = 1.047198f;

    /// <summary>Gets the farthest his trunk turns for a look: thirty-five degrees.</summary>
    public float TrunkLookLimit { get; init; } = 0.6108652f;

    /// <summary>Gets how long his head leads a look round before his body turns after it: three tenths of a second.</summary>
    public int LookLeadTicks { get; init; } = 9;

    /// <summary>Gets the least turn of his body in a tick that counts as his body coming round under his head: two degrees.</summary>
    public float LookCarryLeast { get; init; } = 0.0349066f;

    /// <summary>
    /// Gets how a guard with nothing on his mind turns: standing, a turn of up to thirty degrees is his upper body's and his legs
    /// stay; past it they come round at 200 degrees a second; his trunk turns at 90 degrees a second and his head at 150.
    /// </summary>
    public TurnManner CalmTurn { get; init; } = new(3.490659f, 1.570796f, 2.617994f, 0.5235988f, StartLean);

    /// <summary>Gets how a guard looking into something turns: as a calm one, his trunk at 120 degrees a second.</summary>
    public TurnManner InvestigateTurn { get; init; } = new(3.490659f, 2.094395f, 2.617994f, 0.5235988f, StartLean);

    /// <summary>Gets how a guard searching turns: as a calm one, his trunk at 130 degrees a second.</summary>
    public TurnManner SearchTurn { get; init; } = new(3.490659f, 2.268928f, 2.617994f, 0.5235988f, StartLean);

    /// <summary>Gets how a guard in a fight turns: his legs at 432 degrees a second, his trunk at 720 and his head at 864.</summary>
    public TurnManner FightTurn { get; init; } = new(7.539822f, 12.56637f, 15.07964f, 0.5235988f, StartLean);

    /// <summary>Gets how near the place he is going a guard braced for an enemy brings his gun up to his shoulder: 8 m.</summary>
    public double GunUpDistance { get; init; } = 8.0 * Metre;

    /// <summary>Gets how far from the place he lets his gun down again: a metre past where he brought it up.</summary>
    public double GunDownDistance { get; init; } = 9.0 * Metre;

    /// <summary>Gets how long a guard's hand is at his ear as he reports in.</summary>
    public int RadioTicks { get; init; } = 66;

    /// <summary>Gets the least time a guard's head stays cocked to something he heard.</summary>
    public int ListenLeastTicks { get; init; } = 45;

    /// <summary>Gets how long it stays cocked past the moment he stands making the thing out.</summary>
    public int ListenOnTicks { get; init; } = 1 * TicksPerSecond;

    /// <summary>Gets the most time it stays cocked.</summary>
    public int ListenMostTicks { get; init; } = 4 * TicksPerSecond;

    /// <summary>Gets the least time between the moments a guard standing at ease may break his stance.</summary>
    public int IdleBreakLeastTicks { get; init; } = 8 * TicksPerSecond;

    /// <summary>Gets the most time between them.</summary>
    public int IdleBreakMostTicks { get; init; } = 20 * TicksPerSecond;

    /// <summary>Gets how many such moments there are to each he does break his stance at: one guard in three at any of them.</summary>
    public int IdleBreakOneIn { get; init; } = 3;

    /// <summary>Gets how long a guard must have stood at ease before he breaks his stance.</summary>
    public int IdleBreakEaseTicks { get; init; } = 2 * TicksPerSecond;

    /// <summary>Gets the least time a guard keeps his weight on the leg he shifted it to.</summary>
    public int ShiftWeightLeastTicks { get; init; } = 6 * TicksPerSecond;

    /// <summary>Gets the most time he keeps it there.</summary>
    public int ShiftWeightMostTicks { get; init; } = 10 * TicksPerSecond;

    /// <summary>Gets how long a guard's hand is at the back of his neck.</summary>
    public int RubNeckTicks { get; init; } = 75;

    /// <summary>Gets how long a guard stretches his back.</summary>
    public int StretchTicks { get; init; } = 3 * TicksPerSecond;

    /// <summary>Gets the manner a guard's body turns and sets off in, by his state of mind.</summary>
    /// <param name="tier">His state of mind.</param>
    /// <returns>The manner.</returns>
    public TurnManner TurnOf(StealthTier tier) => tier switch
    {
        StealthTier.Combat => FightTurn,
        StealthTier.Searching => SearchTurn,
        StealthTier.Suspicious => InvestigateTurn,
        _ => CalmTurn,
    };

    /// <summary>Gets the tuning no difficulty has changed: what a body is drawn by where no mind of its own runs.</summary>
    public static StealthTuning Standard { get; } = new();

    /// <summary>Gets the tuning for a difficulty: an easy guard is slower to notice, a hard one quicker.</summary>
    /// <param name="difficulty">The difficulty.</param>
    /// <returns>The tuning.</returns>
    public static StealthTuning For(AiDifficulty difficulty) => difficulty switch
    {
        AiDifficulty.Easy => new StealthTuning { DifficultyGainScale = 0.8f, ReactionTicks = 21, CloseResponse = (27, 18, 11, 9), SurpriseTicks = 10 },
        AiDifficulty.Hard => new StealthTuning { DifficultyGainScale = 1.25f, ReactionTicks = 9, CloseResponse = (12, 9, 6, 5), SurpriseTicks = 3 },
        _ => new StealthTuning(),
    };
}
