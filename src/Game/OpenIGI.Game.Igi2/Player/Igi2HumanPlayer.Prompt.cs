using System.Runtime.CompilerServices;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.Igi2.Interaction;
using OpenIGI.Game.Igi2.Soldiers;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi2.Player;

/// <content>
/// What the player could work now, described for the prompt that stands at the thing: the action menu's first item when it is a
/// thing to work, or the timed action running, with its progress. Not retail: the original lists these in its action menu on the
/// status screen; the remaster's display stands the one that would be done in the level instead.
/// </content>
public sealed partial class Igi2HumanPlayer
{
    // How far under the eye a prompt stands at the least: about the chest, so a thing whose origin is on the floor -- a door's
    // hinge foot, a terminal's base -- is not marked at the player's feet.
    private static readonly double ChestBelowEye = WorldUnits.FromMetres(0.45);

    /// <summary>Gets what the player could work now, for the prompt that stands at it.</summary>
    /// <param name="eye">The player's eye, in world units.</param>
    /// <returns>The offer, or <see langword="null"/> when the menu's first item is not a thing to work, or there is none.</returns>
    public InteractionPromptTarget? InteractionPromptNow(Vector3d eye)
    {
        if (_closeCombat.Busy || _front.Busy || _finisher.Busy)
        {
            return null;
        }

        if (IsActivating)
        {
            // A timed action is marked while it runs, with its progress; anything else the player is doing is not offered.
            return IsProgressBar && ActivatingTarget is { } working
                ? Describe(working, eye, TimedActionTime > 0 ? Math.Clamp((float)TimedActionTimer / TimedActionTime, 0f, 1f) : 1f)
                : null;
        }

        if (ActionMenu.NoDrawTimeout != 0)
        {
            return null;
        }

        if (ActionMenu.Items.FirstOrDefault().Item is not IIgi2Activatable target)
        {
            return null;
        }

        InteractionPromptTarget prompt = Describe(target, eye, progress: null);
        if (target is not Igi2HumanSoldier soldier)
        {
            return prompt;
        }

        // Front fights and finishes share the soldier's ordinary activation sprite.
        if (EvaluateTarget is null)
        {
            return prompt with { Title = soldier.IsUnconscious ? "Finish off" : "Fight" };
        }

        CloseCombatMove move = OfferedMove(soldier);
        return move == CloseCombatMove.None ? prompt : prompt with { Title = CloseCombatPrompts.Verb(move) };
    }

    // A thing to work as the prompt reads it.
    private static InteractionPromptTarget Describe(IIgi2Activatable target, Vector3d eye, float? progress)
    {
        IIgi2Door? door = target as IIgi2Door;
        bool picking = door is { IsLocked: true, IsPickable: true };
        float seconds = picking ? door!.PickLockTime : target is IIgi2WorkedActivatable worked ? worked.ActivateTime : 0f;
        return new InteractionPromptTarget(
            RuntimeHelpers.GetHashCode(target),
            TypeOf(target.Kind),
            Igi2ActionBadge.Of(target),
            Anchor(target, eye),
            (int)MathF.Round(seconds * Igi2DoorTask.TicksPerSecond),
            picking,

            // Open, or told to open: working it closes it.
            door is { Status: 0 or 2 },
            progress);
    }

    // Where the prompt stands: the thing's middle, raised to the player's chest where that is below it, but not past its top.
    private static Vector3d Anchor(IIgi2Activatable target, Vector3d eye)
    {
        Vector3d centre = target.Centre;
        double chest = eye.Z - ChestBelowEye;
        return centre.Z >= chest ? centre : new Vector3d(centre.X, centre.Y, Math.Min(chest, centre.Z + target.Radius));
    }

    // The kinds of thing to work, as the prompt words them.
    private static InteractionActivateType TypeOf(Igi2ActivateKind kind) => kind switch
    {
        Igi2ActivateKind.Switch => InteractionActivateType.Switch,
        Igi2ActivateKind.Door => InteractionActivateType.Door,
        Igi2ActivateKind.Cabinet => InteractionActivateType.Cabinet,
        Igi2ActivateKind.Terminal => InteractionActivateType.Terminal,
        Igi2ActivateKind.StationaryGun => InteractionActivateType.StationaryGun,
        Igi2ActivateKind.Wire => InteractionActivateType.Wire,
        Igi2ActivateKind.Ladder => InteractionActivateType.Ladder,
        Igi2ActivateKind.Fence => InteractionActivateType.Fence,
        Igi2ActivateKind.GenericTba => InteractionActivateType.Generic,
        _ => InteractionActivateType.None,
    };
}
