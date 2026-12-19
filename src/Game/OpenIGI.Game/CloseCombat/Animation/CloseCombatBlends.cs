namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>Which kind of close-combat clip a body plays, for how it eases in and out of it.</summary>
public enum CloseCombatBlendKind
{
    /// <summary>A move from behind with the hands: a choke, a neck break, a knock-out.</summary>
    Takedown,

    /// <summary>A move from behind with the wire.</summary>
    Garrote,

    /// <summary>Taking hold of, dragging and letting go of a body.</summary>
    Drag,

    /// <summary>Finishing off a body on the ground.</summary>
    Finish,

    /// <summary>A face-to-face fight.</summary>
    Fight,
}

/// <summary>How long a close-combat clip takes to ease in, to hand on to the next of its move, and to ease back out to walking.</summary>
/// <param name="In">Into the move's first clip, from how the body stood.</param>
/// <param name="Change">From one of its clips to the next: a grab into its hold, a hold into its end, a drag's standing into walking.</param>
/// <param name="Out">Out of the last, back into the body's own clips.</param>
public readonly record struct ClipBlend(float In, float Change, float Out);

/// <summary>The cross-fades close combat plays its clips with, both games alike.</summary>
public static class CloseCombatBlends
{
    /// <summary>How long a victim takes to be drawn from how it stood into the move's pose.</summary>
    public const float VictimIn = 0.2f;

    /// <summary>Gets the blends of a kind of clip.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its blends, in seconds.</returns>
    public static ClipBlend Of(CloseCombatBlendKind kind) => kind switch
    {
        CloseCombatBlendKind.Garrote => new ClipBlend(5f / 30f, 0.2f, 0.3f),
        CloseCombatBlendKind.Drag => new ClipBlend(0.3f, 0.2f, 0.5f),
        CloseCombatBlendKind.Finish => new ClipBlend(0.2f, 0.2f, 0.5f),
        _ => new ClipBlend(0.2f, 0.2f, 0.4f),
    };

    /// <summary>Gets the kind of clip a move from behind plays.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The kind.</returns>
    public static CloseCombatBlendKind KindOf(CloseCombatMove move) =>
        move is CloseCombatMove.Garrote or CloseCombatMove.GarroteLunge ? CloseCombatBlendKind.Garrote : CloseCombatBlendKind.Takedown;
}
