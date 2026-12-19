using OpenIGI.Game.World;
using OpenIGI.Game.Player;
using OpenIGI.UI.Animation;
using System.Globalization;

namespace OpenIGI.Presentation.Rendering;

/// <summary>How the player completes an offered interaction.</summary>
public enum InteractionPromptMethod
{
    /// <summary>One press does it — a switch, an unlocked door, a ladder, a fence, a wire, a gun.</summary>
    Press,

    /// <summary>Use has to stay down for the whole authored duration; releasing it cancels.</summary>
    Hold,
}

/// <summary>
/// The wording, method and geometry of the remaster's world-anchored interaction prompt.
/// </summary>
/// <remarks>
/// Pure decisions only, exactly as <see cref="RemasteredHudPresentation"/> is: the marker's placement
/// is a projection of a world point, its wording is a function of the resolved task, and both are
/// testable without a device. The drawing itself lives on <see cref="IRemasteredHudPresenter"/>.
/// </remarks>
public static class InteractionPromptPresentation
{
    /// <summary>The simulation's fixed tick rate, for turning an authored duration into seconds.</summary>
    public const float TicksPerSecond = 30f;

    /// <summary>Whether the modern world-anchored prompt owns the interaction callout.</summary>
    /// <remarks>
    /// It is part of the remaster HUD, so it can only be on while that HUD is: the retail presentation
    /// draws the original's action sprites and must stay exactly as shipped.
    /// </remarks>
    public static bool UsesWorldPrompt(bool remasteredHudEnabled, bool interactionPromptEnabled) =>
        remasteredHudEnabled && interactionPromptEnabled;

    /// <summary>Decides whether the offer is a press or a held action.</summary>
    /// <remarks>
    /// The held states are exactly the ones the retail tick cancels on release (<c>picklock_loop</c>,
    /// the cabinet search, <c>typecomp_loop</c>, the generic state and the explosive placement). A
    /// fence climb is committed once it starts and a wire is ridden, so both read as a press.
    /// </remarks>
    public static InteractionPromptMethod Method(in InteractionPromptTarget target)
    {
        if (target.DurationTicks <= 0)
        {
            return InteractionPromptMethod.Press;
        }

        return target.Type switch
        {
            InteractionActivateType.Door => target.Locked ? InteractionPromptMethod.Hold : InteractionPromptMethod.Press,
            InteractionActivateType.Cabinet or InteractionActivateType.Terminal
                or InteractionActivateType.Generic or InteractionActivateType.PlaceExplosive =>
                    InteractionPromptMethod.Hold,
            _ => InteractionPromptMethod.Press,
        };
    }

    /// <summary>Names the action in the words a player reads, not the ones the level data uses.</summary>
    /// <remarks>
    /// The door is decided first because its verb depends on live state — locked offers the lock, and
    /// an open door offers to close. Everything else asks the task's own action sprite before falling
    /// back to the activation type, since the sprite is what the level author chose for it.
    /// </remarks>
    public static string Title(in InteractionPromptTarget target)
    {
        if (target.Title is { } own)
        {
            return own;
        }

        if (target.Type == InteractionActivateType.Door)
        {
            return target.Locked ? "Pick Lock" : target.DoorOpen ? "Close Door" : "Open Door";
        }

        return target.ActionSprite switch
        {
            "a_ladder.spr" => "Climb Ladder",
            "a_wire.spr" => "Ride Zipline",
            "a_fence.spr" => "Climb Fence",
            "action_pressbutton.spr" => "Use Switch",
            "action_comput.spr" => "Use Computer",
            "action_searchcab.spr" => "Search Cabinet",
            "a_gun.spr" or "stationary.spr" => "Mount Gun",

            // Port-added, and the reason the sprite is consulted before the type: the original has no
            // drivable vehicle, so nothing in the retail activation range says "drive".
            "a_vehicle.spr" => "Drive",
            "weapon.spr" => "Take Weapon",
            "note.spr" => "Read Note",
            "anya.spr" => "Talk",
            "a_codepad.spr" => "Use Keypad",
            "a_silent.spr" => "Silent Kill",
            _ => TitleForType(target.Type),
        };
    }

    /// <summary>Builds the qualifier line under the title, or an empty string when there is nothing to add.</summary>
    /// <remarks>
    /// Two tags at most, and only when they tell the player something the title cannot: that the thing
    /// is locked, and that use has to stay down. A held action also carries its length, because the
    /// difference between a one-second search and a nine-second lock pick decides whether the player
    /// starts it with a patrol in view.
    /// </remarks>
    public static string Detail(in InteractionPromptTarget target)
    {
        List<string> tags = [];
        if (target.Locked)
        {
            tags.Add("Locked");
        }

        if (Method(target) == InteractionPromptMethod.Hold)
        {
            float seconds = target.DurationTicks / TicksPerSecond;
            tags.Add(seconds >= 0.95f
                ? string.Create(CultureInfo.InvariantCulture, $"Hold {seconds:0}s")
                : "Hold");
        }

        // Sentence case, and a middot with single spaces around it. Letterspaced capitals are the HUD's
        // idiom for a fixed readout, but at the size this line is drawn they separate into characters
        // and the middot stops reading as a separator at all.
        return string.Join(" · ", tags);
    }

    /// <summary>Whether the strip draws a progress meter, and what it reads.</summary>
    /// <remarks>
    /// The same states the retail status handler gives a bar to, so the meter appears exactly when the
    /// original's progress display would: the timed states, never a fence, a wire or a mounted gun.
    /// </remarks>
    public static float? RingProgress(in InteractionPromptTarget target) =>
        target.Progress is { } progress ? Math.Clamp(progress, 0f, 1f) : null;

    /// <summary>Compacts a bound control's display name into something that fits inside the badge.</summary>
    /// <remarks>
    /// The badge shows the key the player actually uses, so a rebound control is never mislabelled.
    /// Long names are shortened the way every key cap is — the modifier names have conventional short
    /// forms, and anything unrecognised is cut rather than allowed to run out of the badge.
    /// </remarks>
    public static string BadgeLabel(string? boundKeyName)
    {
        if (string.IsNullOrWhiteSpace(boundKeyName))
        {
            return "USE";
        }

        string name = boundKeyName.Trim();
        if (name.StartsWith("Mouse Button ", StringComparison.OrdinalIgnoreCase))
        {
            return "M" + name["Mouse Button ".Length..];
        }

        string upper = name.ToUpperInvariant();
        string compact = upper switch
        {
            "SPACE" or "SPACEBAR" => "SPACE",
            "RETURN" or "ENTER" or "NUMPADENTER" => "ENTER",
            "LEFTCONTROL" or "RIGHTCONTROL" or "CONTROL" => "CTRL",
            "LEFTSHIFT" or "RIGHTSHIFT" or "SHIFT" => "SHIFT",
            "LEFTALT" or "RIGHTALT" or "ALT" => "ALT",
            "BACKSPACE" => "BKSP",
            "ESCAPE" => "ESC",
            "TAB" => "TAB",
            _ => upper,
        };

        if (compact.StartsWith("NUMPAD", StringComparison.Ordinal) && compact.Length > "NUMPAD".Length)
        {
            compact = "N" + compact["NUMPAD".Length..];
        }

        return compact.Length <= 5 ? compact : compact[..5];
    }

    /// <summary>Whether a badge label needs the wider key-cap shape rather than the round one.</summary>
    public static bool IsWideBadge(string badgeLabel) =>
        !string.IsNullOrEmpty(badgeLabel) && badgeLabel.Length > 2;

    private static string TitleForType(InteractionActivateType type) => type switch
    {
        InteractionActivateType.Switch => "Use Switch",
        InteractionActivateType.Cabinet => "Search Cabinet",
        InteractionActivateType.Terminal => "Use Computer",
        InteractionActivateType.StationaryGun or InteractionActivateType.MountedGunTransition => "Mount Gun",
        InteractionActivateType.Wire => "Ride Zipline",
        InteractionActivateType.Ladder => "Climb Ladder",
        InteractionActivateType.Fence => "Climb Fence",
        InteractionActivateType.PlaceExplosive => "Plant Explosive",
        _ => "Interact",
    };
}

/// <summary>The interaction marker's own wall clock (<see cref="PromptAnimation{T}"/>), an offer told apart by its task.</summary>
public sealed class InteractionPromptAnimation() : PromptAnimation<InteractionPromptTarget>(static target => target.Id);
