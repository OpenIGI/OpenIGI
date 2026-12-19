using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.CloseCombat.Front;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.CloseCombat;

/// <summary>
/// The close-combat prompts both games show: what can be done to a soldier or a body, and with which key, laid out the same way
/// whatever the title.
/// </summary>
/// <remarks>
/// Every action open is its own row with its own key, so the second key a move offers (the lethal choice or a dump) is
/// never a line of text beside the first; a struggle shows its presses filling, and a fight's window shows its time running out.
/// Nothing is offered while a move plays out with nothing to press.
/// </remarks>
public static class CloseCombatPrompts
{
    // The ids prompts are told apart by: a soldier's own, or a body's, in a block of their own.
    private const int Ids = 0x7C000000;
    private const int BodyIds = Ids + 0x10000;
    private const int FinishIds = Ids + 0x20000;

    // How far over a soldier's feet a prompt about him stands: at his head standing, just over the pair held on the ground.
    private static readonly Vector3d Head = new(0.0, 0.0, WorldUnits.FromMetres(1.7));
    private static readonly Vector3d OverHold = new(0.0, 0.0, WorldUnits.FromMetres(1.0));

    /// <summary>Gets what a move is called on its prompt.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The verb, or empty for none.</returns>
    public static string Verb(CloseCombatMove move) => move switch
    {
        CloseCombatMove.Garrote or CloseCombatMove.GarroteLunge => "Garrote",
        CloseCombatMove.Choke => "Choke out",
        CloseCombatMove.NeckSnap => "Snap neck",
        CloseCombatMove.KnockOut => "Knock out",
        _ => string.Empty,
    };

    /// <summary>Gets the prompt over a soldier a move from behind can be made on.</summary>
    /// <param name="target">The soldier.</param>
    /// <param name="move">The move the use key makes.</param>
    /// <param name="fire">The lethal alternative on the fire key, or <see langword="null"/> for nothing.</param>
    /// <returns>The prompt.</returns>
    public static CloseCombatPrompt Takedown(ICloseCombatTarget target, CloseCombatMove move, string? fire)
    {
        ArgumentNullException.ThrowIfNull(target);
        return Over(target, Ids, Rows(new CloseCombatPromptRow(PlayerAction.Activate, Verb(move)), fire));
    }

    /// <summary>Gets the prompt over a soldier in the player's hold: the presses of a struggle, and the kill once it is open.</summary>
    /// <param name="victim">The soldier held.</param>
    /// <param name="clock">The move's clock.</param>
    /// <returns>The prompt, or <see langword="null"/> while the move plays out with nothing to press.</returns>
    public static CloseCombatPrompt? Hold(ICloseCombatTarget victim, CloseCombatClock clock)
    {
        ArgumentNullException.ThrowIfNull(victim);
        ArgumentNullException.ThrowIfNull(clock);
        if (!clock.CountsPresses || clock.Phase != CloseCombatPhase.Hold)
        {
            return null;
        }

        CloseCombatPromptRow struggle = new(PlayerAction.Activate, Verb(clock.Move), CloseCombatPress.Mash, clock.PressProgress);
        return new CloseCombatPrompt(
            Ids + victim.Id,
            victim.Position + OverHold,
            clock.KillAllowed ? [struggle, new CloseCombatPromptRow(PlayerAction.Fire, Verb(CloseCombatMove.NeckSnap))] : [struggle]);
    }

    /// <summary>Gets the prompt over a soldier who can be fought face to face.</summary>
    /// <param name="foe">The soldier.</param>
    /// <param name="lethalToo">Whether the fire key fights to kill.</param>
    /// <returns>The prompt.</returns>
    public static CloseCombatPrompt FightOffer(ICloseCombatTarget foe, bool lethalToo)
    {
        ArgumentNullException.ThrowIfNull(foe);
        return Over(foe, Ids, Rows(new CloseCombatPromptRow(PlayerAction.Activate, "Fight"), lethalToo ? "Fight to kill" : null));
    }

    /// <summary>Gets the prompt over a soldier being fought: the answer a window wants and the time left to give it, or the next chain.</summary>
    /// <param name="foe">The soldier.</param>
    /// <param name="fight">The fight.</param>
    /// <returns>The prompt, or <see langword="null"/> while a take plays out with nothing to press.</returns>
    public static CloseCombatPrompt? Fight(ICloseCombatTarget foe, FrontFight fight)
    {
        ArgumentNullException.ThrowIfNull(foe);
        ArgumentNullException.ThrowIfNull(fight);
        CloseCombatPromptRow? row = fight.Wanted switch
        {
            FrontKey.Strike => new CloseCombatPromptRow(PlayerAction.MoveUp, "Strike", CloseCombatPress.Timed, TimeLeft(fight)),
            FrontKey.Counter => new CloseCombatPromptRow(PlayerAction.MoveRight, "Counter", CloseCombatPress.Timed, TimeLeft(fight)),
            _ when fight.AttackerControls && fight.Node is FrontNode.Fail or FrontNode.Counter =>
                new CloseCombatPromptRow(PlayerAction.MoveLeft, "Attack"),
            _ => null,
        };

        return row is { } only ? Over(foe, Ids, [only]) : null;
    }

    /// <summary>Gets the prompt over a body on the ground: dragging it, finishing it off, either or both.</summary>
    /// <param name="id">The body's own id.</param>
    /// <param name="hips">Where its hips are, in world units.</param>
    /// <param name="drag">Whether it can be dragged.</param>
    /// <param name="finish">Whether it can be finished off.</param>
    /// <returns>The prompt, or <see langword="null"/> for neither.</returns>
    public static CloseCombatPrompt? Body(int id, Vector3d hips, bool drag, bool finish)
    {
        List<CloseCombatPromptRow> rows = [];
        if (drag)
        {
            rows.Add(new CloseCombatPromptRow(PlayerAction.Activate, "Drag body"));
        }

        if (finish)
        {
            rows.Add(new CloseCombatPromptRow(PlayerAction.Fire, "Finish off"));
        }

        return rows.Count == 0 ? null : new CloseCombatPrompt((finish ? FinishIds : BodyIds) + id, hips, rows);
    }

    /// <summary>Gets the prompt over the body in hand: letting go of it, and dumping it where there is an edge.</summary>
    /// <param name="id">The body's own id.</param>
    /// <param name="hips">Where its hips are, in world units.</param>
    /// <param name="dump">What the fire key does with it at an edge, or <see langword="null"/> where there is none.</param>
    /// <returns>The prompt.</returns>
    public static CloseCombatPrompt Dragging(int id, Vector3d hips, string? dump) =>
        new(BodyIds + id, hips, Rows(new CloseCombatPromptRow(PlayerAction.Activate, "Drop body"), dump));

    // How much of the window open now is left to answer it in, 1 to 0.
    private static float? TimeLeft(FrontFight fight)
    {
        foreach (MotionEvent mark in fight.Take.Marks)
        {
            if (mark.Kind == MotionEventKind.Window && mark.Spans(fight.Progress))
            {
                float span = mark.End - mark.At;
                return span > 0f ? Math.Clamp((mark.End - fight.Progress) / span, 0f, 1f) : 0f;
            }
        }

        return null;
    }

    private static CloseCombatPrompt Over(ICloseCombatTarget soldier, int ids, IReadOnlyList<CloseCombatPromptRow> rows) =>
        new(ids + soldier.Id, soldier.Position + Head, rows);

    private static CloseCombatPromptRow[] Rows(CloseCombatPromptRow use, string? fire) =>
        fire is null ? [use] : [use, new CloseCombatPromptRow(PlayerAction.Fire, fire)];
}
