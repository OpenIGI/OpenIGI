using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>What a guard heard or felt, as finely as it tells on what he does about it. <b>Not retail.</b></summary>
public enum HeardEvent
{
    /// <summary>A noise of no particular kind.</summary>
    Noise,

    /// <summary>Someone's footsteps, a way off.</summary>
    Footstep,

    /// <summary>Someone's footsteps close by: he knows where they are.</summary>
    FootstepClose,

    /// <summary>Something thrown, landing.</summary>
    ThrownObject,

    /// <summary>A round striking something a way off from him.</summary>
    RoundStrike,

    /// <summary>A round cracking past him or striking right by him.</summary>
    RoundPast,

    /// <summary>A shot.</summary>
    Shot,

    /// <summary>A friend's shots.</summary>
    FriendFiring,

    /// <summary>An explosion.</summary>
    Explosion,

    /// <summary>A friend calling out an enemy.</summary>
    Call,

    /// <summary>A live grenade by him.</summary>
    Grenade,

    /// <summary>A round that hit him.</summary>
    Hit,

    /// <summary>A friend who stood by him has gone quiet: no sound of it, he only knows the man is not there.</summary>
    FriendGone,

    /// <summary>A friend near him hit by a round before his eyes.</summary>
    FriendShot,

    /// <summary>A friend a way off hit by a round, where he is looking.</summary>
    FriendShotFar,

    /// <summary>Someone going down right by him, out of his sight.</summary>
    BodyFall,
}

/// <summary>What a guard does about one kind of thing heard. <b>Not retail.</b></summary>
/// <param name="Reaction">How hard it takes him aback, heard near.</param>
/// <param name="Run">Whether he goes to it at a run.</param>
/// <param name="LookAboutTicks">How long he looks about once there, in ticks; nought for as long as he sees fit.</param>
/// <param name="LeastDelayTicks">The least he waits before he sets off, in ticks.</param>
/// <param name="MostDelayTicks">The most he waits before he sets off, in ticks.</param>
/// <param name="Range">How far it carries where the game has no figure of its own, in world units; nought for the game's.</param>
/// <param name="StopDistance">How far short of it he stops once he sees the place, in world units; nought for right there.</param>
/// <param name="DeafTicks">How long after gunfire he heard it is lost on him, in ticks; nought for never.</param>
public readonly record struct EventResponse(
    ReactionKind Reaction,
    bool Run,
    int LookAboutTicks,
    int LeastDelayTicks,
    int MostDelayTicks,
    double Range = 0.0,
    double StopDistance = 0.0,
    int DeafTicks = 0)
{
    /// <summary>Gets how long he waits before he sets off: longer the farther off it was, and a little by chance.</summary>
    /// <param name="far">How far off it was, as a share of how far it carries: nought to one.</param>
    /// <param name="chance">A number from nought to one of his own drawing.</param>
    /// <param name="distanceShare">How much of the wait goes by the distance; the rest goes by chance.</param>
    /// <returns>The wait, in ticks.</returns>
    public int DelayTicks(float far, float chance, float distanceShare)
    {
        float share = (Math.Clamp(far, 0f, 1f) * distanceShare) + (Math.Clamp(chance, 0f, 1f) * (1f - distanceShare));
        return LeastDelayTicks + (int)MathF.Round((MostDelayTicks - LeastDelayTicks) * share);
    }
}

/// <summary>What the guards do about each kind of thing they hear: one table for all of it. <b>Not retail.</b></summary>
public sealed class EventTable
{
    private const int Second = StealthTuning.TicksPerSecond;

    // By HeardEvent, in its order.
    private readonly EventResponse[] _rows =
    [
        new(ReactionKind.Big, Run: false, 0, 0, 15),
        new(ReactionKind.Big, Run: false, 10 * Second, 0, 15, StopDistance: 1.0 * StealthTuning.Metre, DeafTicks: 45),
        new(ReactionKind.Big, Run: true, 0, 0, 6, DeafTicks: 45),
        new(ReactionKind.Big, Run: false, 20 * Second, 0, 15, 8.0 * StealthTuning.Metre),
        new(ReactionKind.Big, Run: true, 0, 3, 18, 10.0 * StealthTuning.Metre),
        new(ReactionKind.Surprise, Run: false, 0, 3, 12, 4.0 * StealthTuning.Metre),
        new(ReactionKind.Surprise, Run: true, 0, 3, 30),
        new(ReactionKind.Surprise, Run: true, 0, 3, 30),
        new(ReactionKind.Surprise, Run: true, 0, 0, 30),
        new(ReactionKind.Big, Run: true, 0, 0, 0),
        new(ReactionKind.Surprise, Run: true, 0, 0, 0),
        new(ReactionKind.None, Run: true, 0, 0, 0),
        new(ReactionKind.Small, Run: false, 20 * Second, 0, 15, StopDistance: 2.0 * StealthTuning.Metre),
        new(ReactionKind.Surprise, Run: false, 0, 3, 6, StopDistance: 2.0 * StealthTuning.Metre),
        new(ReactionKind.Surprise, Run: false, 0, 6, 12, StopDistance: 2.0 * StealthTuning.Metre),
        new(ReactionKind.Big, Run: false, 10 * Second, 0, 12, DeafTicks: Second),
    ];

    /// <summary>Gets the table the game plays by.</summary>
    public static EventTable Standard { get; } = new();

    /// <summary>Gets what a kind of stimulus is when nothing finer is known of it.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The event.</returns>
    public static HeardEvent EventOf(StealthStimulusKind kind) => kind switch
    {
        StealthStimulusKind.Gunshot => HeardEvent.Shot,
        StealthStimulusKind.NearMiss => HeardEvent.RoundPast,
        StealthStimulusKind.Damage => HeardEvent.Hit,
        StealthStimulusKind.Alert => HeardEvent.Call,
        StealthStimulusKind.Explosion => HeardEvent.Explosion,
        StealthStimulusKind.FriendFiring => HeardEvent.FriendFiring,
        StealthStimulusKind.Grenade => HeardEvent.Grenade,
        _ => HeardEvent.Noise,
    };

    /// <summary>Gets what a guard does about a kind of thing heard.</summary>
    /// <param name="what">What he heard.</param>
    /// <returns>What he does about it.</returns>
    public EventResponse Of(HeardEvent what) => _rows[(int)what];
}
