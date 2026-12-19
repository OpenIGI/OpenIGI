using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>How far one guard is onto an intruder: the rungs of the modern mind's ladder. <b>Not retail.</b></summary>
/// <remarks>Ordered by how much it matters, so the greater of two is the one a display tells.</remarks>
public enum StealthTier
{
    /// <summary>Nothing is wrong: his behaviour script runs him, his patrol and his idles, though his eyes still fill the meter.</summary>
    Unaware,

    /// <summary>Something caught his eye or ear: he stops, looks, and goes to see what it was.</summary>
    Suspicious,

    /// <summary>He knows someone is here: he hunts from where he last knew them to be.</summary>
    Searching,

    /// <summary>He has the intruder: he fights.</summary>
    Combat,
}

/// <summary>How the whole base stands. <b>Not retail.</b></summary>
public enum BaseAlert
{
    /// <summary>Nothing has happened.</summary>
    Calm,

    /// <summary>Something has happened and is not forgotten: every guard sees further, notices sooner and hears more.</summary>
    Alert,

    /// <summary>The alarm is up: the base fights.</summary>
    Alarm,
}

/// <summary>Where in a guard's view a human stands. <b>Not retail.</b></summary>
public enum SightZone
{
    /// <summary>Out of his view, or behind something.</summary>
    None,

    /// <summary>At the edge of his eye: his secondary cone, wide and short.</summary>
    Peripheral,

    /// <summary>In front of him: his primary cone.</summary>
    Primary,
}

/// <summary>How a human is moving, as a watcher reads it. <b>Not retail.</b></summary>
public enum StealthGait
{
    /// <summary>Standing or sitting still.</summary>
    Still,

    /// <summary>Walking.</summary>
    Walking,

    /// <summary>Running.</summary>
    Running,
}

/// <summary>What a guard's mind is about inside its tier: the step it is on. <b>Not retail.</b></summary>
public enum StealthStep
{
    /// <summary>Unaware: his script has him.</summary>
    Scripted,

    /// <summary>Suspicious: stopped, turning to what he noticed.</summary>
    Notice,

    /// <summary>Suspicious or searching: walking or running to where it was.</summary>
    Approach,

    /// <summary>Suspicious or searching: there, looking about.</summary>
    LookAround,

    /// <summary>Searching: going to the place the base's belief says the intruder most likely is.</summary>
    Sweep,

    /// <summary>Searching: running to the alarm to set it off, before searching on.</summary>
    RaiseAlarm,

    /// <summary>Combat: fighting.</summary>
    Engage,

    /// <summary>Combat: he has lost sight of the intruder and holds on where he last saw them.</summary>
    LostContact,

    /// <summary>Done: handing himself back to his script.</summary>
    StandDown,

    /// <summary>Called by a friend to help him look into something: joining him, then looking apart from him.</summary>
    Assist,

    /// <summary>Holding where he is, watching the place a friend has gone to check.</summary>
    Hold,

    /// <summary>Suspicious: caught off his guard by an enemy right by him, frozen a moment before he fights.</summary>
    Surprised,

    /// <summary>Searching: down by a body he has come to, seeing what became of the man, before the base hears of it.</summary>
    CheckBody,
}

/// <summary>What one guard's eyes made of one human this sweep, for his mind to weigh. <b>Not retail.</b></summary>
/// <param name="HumanId">Who: a runtime id, or the player's.</param>
/// <param name="Feet">Where his feet are, in world units.</param>
/// <param name="Distance">How far from the guard's eye, in world units.</param>
/// <param name="Zone">Where in the guard's view he stands; <see cref="SightZone.None"/> when he is not seen.</param>
/// <param name="Range">How far the cone he stands in reaches, in world units.</param>
/// <param name="Visibility">How easily he is made out: light, stance and movement (<see cref="TargetVisibility"/>), nought to one.</param>
/// <param name="Alive">Whether he is alive: a dead one is a body.</param>
/// <param name="Stance">How he stands or moves, which tells on how long the guard takes to make him out.</param>
/// <param name="Bearing">How far off straight ahead of the guard's eye he is, radians.</param>
/// <param name="Unwatched">
/// Whether he has never yet had this guard in his own view: a guard he has had no chance to see takes longer to be sure of him
/// (<see cref="StealthTuning.UnwatchedTimeScale"/>).
/// </param>
public readonly record struct StealthSighting(
    int HumanId,
    Vector3d Feet,
    double Distance,
    SightZone Zone,
    double Range,
    float Visibility,
    bool Alive,
    TargetStance Stance = TargetStance.Standing,
    float Bearing = 0f,
    bool Unwatched = false);

/// <summary>Something a guard heard or felt, for his mind to weigh. <b>Not retail.</b></summary>
public enum StealthStimulusKind
{
    /// <summary>A quiet noise: a footstep, a door, a thrown object landing, a suppressed shot.</summary>
    Noise,

    /// <summary>A loud gunshot.</summary>
    Gunshot,

    /// <summary>A round that cracked past him or struck near him.</summary>
    NearMiss,

    /// <summary>He was hit.</summary>
    Damage,

    /// <summary>A soldier of his side called out an enemy.</summary>
    Alert,

    /// <summary>An explosion, or a grenade seen thrown.</summary>
    Explosion,

    /// <summary>A soldier of his own side firing: his friend's fight, never an intruder of its own.</summary>
    FriendFiring,

    /// <summary>A live grenade come down by him: where it lies.</summary>
    Grenade,
}

/// <summary>One thing a guard heard or felt. <b>Not retail.</b></summary>
/// <param name="Kind">What.</param>
/// <param name="Position">Where he takes it to be, in world units.</param>
/// <param name="Source">Who made it: a runtime id, or the player's.</param>
/// <param name="Spread">How far from <paramref name="Position"/> it may truly have been, in world units: a far noise's guess.</param>
/// <param name="What">What it was, more finely than its kind; <see langword="null"/> for no more than its kind says.</param>
/// <param name="Far">How far off it was, as a share of how far it carries: nought (by him) to one (barely heard).</param>
public readonly record struct StealthStimulus(
    StealthStimulusKind Kind,
    Vector3d Position,
    int Source,
    double Spread = 0.0,
    HeardEvent? What = null,
    float Far = 0f);

/// <summary>Why a guard looks for cover, which decides what cover will do. <b>Not retail.</b></summary>
public enum CoverNeed
{
    /// <summary>Hit on the move: any cover from the enemy near him.</summary>
    Hit,

    /// <summary>Fighting with nothing between him and the enemy: cover he can still fire from.</summary>
    Engaged,

    /// <summary>Closing in: cover he can fire from, nearer the enemy than he is.</summary>
    Advancing,
}

/// <summary>What a guard does for the group fighting the same enemy. <b>Not retail.</b></summary>
public enum SquadRole
{
    /// <summary>Nothing of the group's: alone, or not fighting.</summary>
    None,

    /// <summary>Keeps the enemy's head down from where he can see him.</summary>
    Suppress,

    /// <summary>Closes on the enemy, cover to cover, one of the group at a time.</summary>
    Advance,

    /// <summary>Goes round the enemy's side, out of his sight, while the others hold him.</summary>
    Flank,

    /// <summary>Throws a grenade where the enemy has dug in.</summary>
    Grenade,

    /// <summary>Falls back, hurt, to cover farther off.</summary>
    Retreat,
}

/// <summary>A guard's place in a search as it starts: how soon he acts on it. <b>Not retail.</b></summary>
public enum SearchStart
{
    /// <summary>The one who leads it: at once, or as good as.</summary>
    Leader,

    /// <summary>The one the leader sends: a moment after him.</summary>
    Second,

    /// <summary>The rest of those there: after the two of them.</summary>
    Other,

    /// <summary>One told of it by another: after standing a while, each his own.</summary>
    Told,
}
