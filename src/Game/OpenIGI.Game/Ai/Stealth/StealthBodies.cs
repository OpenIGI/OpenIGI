using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>What became of a guard. <b>Not retail.</b></summary>
public enum StealthBodyState
{
    /// <summary>Alive.</summary>
    Alive,

    /// <summary>Out cold: knocked down, choked, stunned.</summary>
    Unconscious,

    /// <summary>Dead.</summary>
    Dead,
}

/// <summary>What has been done with a body. <b>Not retail.</b></summary>
[Flags]
public enum StealthBodyHandling
{
    /// <summary>Nothing: it lies where it fell, in the open.</summary>
    None = 0,

    /// <summary>Put out of sight: no guard finds it by looking.</summary>
    Hidden = 1,

    /// <summary>Being carried or dragged.</summary>
    Carried = 2,

    /// <summary>A guard has found it and the base knows.</summary>
    Reported = 4,
}

/// <summary>One guard down, as the base may come to know of him. <b>Not retail.</b></summary>
public sealed class StealthBody
{
    internal StealthBody(int id, Vector3d at, StealthBodyState state)
    {
        Id = id;
        At = at;
        State = state;
    }

    /// <summary>Gets the guard's runtime id.</summary>
    public int Id { get; }

    /// <summary>Gets where the body lies, in world units.</summary>
    public Vector3d At { get; internal set; }

    /// <summary>Gets whether he is out cold or dead.</summary>
    public StealthBodyState State { get; internal set; }

    /// <summary>Gets or sets the guard who has seen him lying there and is on his way to him, or by him, the base not yet told.</summary>
    internal GuardMind? Checker { get; set; }

    /// <summary>Gets what has been done with him.</summary>
    public StealthBodyHandling Handling { get; internal set; }

    /// <summary>Gets a value indicating whether a guard looking at him would find him: not hidden, not yet reported.</summary>
    public bool Findable => (Handling & (StealthBodyHandling.Hidden | StealthBodyHandling.Reported)) == 0;
}

/// <summary>
/// What the player's hands do to guards and their bodies, for the modern mind to know of: the garrote, a knock-out, a body
/// dragged or carried off and hidden. A title's player code calls these at its own points; the mind does the rest -- a
/// hidden body is not found, a moved one is found where it was left, a struggle is heard close by. <b>Not retail.</b>
/// </summary>
public interface IStealthBodyEvents
{
    /// <summary>A body was moved: dropped, or dragged to a new place.</summary>
    /// <param name="guardId">The guard's runtime id.</param>
    /// <param name="at">Where it lies now, in world units.</param>
    void BodyMoved(int guardId, Vector3d at);

    /// <summary>A body was put out of sight, or brought back into it.</summary>
    /// <param name="guardId">The guard's runtime id.</param>
    /// <param name="hidden">Whether it is hidden now.</param>
    void BodyHidden(int guardId, bool hidden);

    /// <summary>A body was picked up, or put down.</summary>
    /// <param name="guardId">The guard's runtime id.</param>
    /// <param name="carried">Whether it is carried now.</param>
    void BodyCarried(int guardId, bool carried);

    /// <summary>A guard was seized from behind: he struggles, which those within a few metres hear.</summary>
    /// <param name="guardId">The guard's runtime id.</param>
    /// <param name="at">Where, in world units.</param>
    void GuardGrabbed(int guardId, Vector3d at);

    /// <summary>A guard was put down by hand: out cold, or killed.</summary>
    /// <param name="guardId">The guard's runtime id.</param>
    /// <param name="lethal">Whether he was killed.</param>
    /// <param name="at">Where he lies, in world units.</param>
    void GuardSubdued(int guardId, bool lethal, Vector3d at);
}
