using OpenIGI.Core.Numerics;
using OpenIGI.Game.Player;

namespace OpenIGI.Game.CloseCombat;

/// <summary>How a close-combat action is given.</summary>
public enum CloseCombatPress
{
    /// <summary>One press does it.</summary>
    Press,

    /// <summary>Pressed again and again: the struggle is won by the presses, their count filling its ring.</summary>
    Mash,

    /// <summary>One press, inside a window that is closing: its ring drains as the time to answer runs out.</summary>
    Timed,
}

/// <summary>One action a close-combat prompt offers: the key it is given with, what it does and how it is given.</summary>
/// <param name="Key">The key, by the action it is bound to.</param>
/// <param name="Verb">What it does, in sentence case.</param>
/// <param name="Press">How it is given.</param>
/// <param name="Progress">The ring: the presses' fill for a mash, the time left for a window; <see langword="null"/> for none.</param>
public readonly record struct CloseCombatPromptRow(PlayerAction Key, string Verb, CloseCombatPress Press = CloseCombatPress.Press, float? Progress = null);

/// <summary>What a close-combat prompt offers, and where it stands in the world: every action open now, each with its own key.</summary>
/// <param name="Id">Which offer it is: a different one is a new prompt.</param>
/// <param name="AnchorUnits">Where it stands, in world units: over the soldier or the body it is about.</param>
/// <param name="Rows">The actions, in the order they are drawn, the main one first.</param>
public readonly record struct CloseCombatPrompt(int Id, Vector3d AnchorUnits, IReadOnlyList<CloseCombatPromptRow> Rows)
{
    /// <summary>Gets whether one of its actions answers a closing window, which is drawn to be seen at once.</summary>
    public bool IsTimed => Rows.Any(static row => row.Press == CloseCombatPress.Timed);
}

/// <summary>Where the host finds the close-combat prompt the player's title offers now.</summary>
public interface ICloseCombatPromptSource
{
    /// <summary>Gets the prompt, or <see langword="null"/> while close combat offers nothing.</summary>
    CloseCombatPrompt? CloseCombatPrompt { get; }
}
