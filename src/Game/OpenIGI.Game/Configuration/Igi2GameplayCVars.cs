using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Titles;

namespace OpenIGI.Game;

/// <summary>I.G.I. 2 gameplay settings and the values selected by each experience.</summary>
/// <remarks>
/// The menu, verifier and server register the schema before a game starts. Only I.G.I. 2 interprets these
/// settings in play. The existing scopes are retained so older replays are judged against the same settings.
/// </remarks>
[CVarContainer]
public static class Igi2GameplayCVars
{
    /// <summary>Whether I.G.I. 2's player's ground speed turns with him, or drifts on as retail's does.</summary>
    /// <remarks>
    /// Retail keeps the speed pointing where it pointed when the player turns, and clears the part left pointing sideways only
    /// at the strafe step a tick, so a turn at a run slides him sideways like a car. On, the speed turns with him, as Project
    /// I.G.I.'s player's does. The Vanilla preset keeps the original response.
    /// </remarks>
    public static readonly BoolCVar SteadyTurns = Experience.Define(
        CVar.Bool(
            "g_steady_turns",
            true,
            CVarOptions.Archive | CVarOptions.Simulation,
            "I.G.I. 2's player keeps moving the way he faces as he turns. Off drifts sideways after a turn, as the original does."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Whose movement and look I.G.I. 2's player has: the game's own, or Project I.G.I.'s.</summary>
    /// <remarks>
    /// <para>
    /// <see cref="Igi2PlayerMovement.Igi1"/> stands I.G.I. 2's player on Project I.G.I.'s own body
    /// (<see cref="Player.PlayerBody"/>): its walk, run, strafe, crouch, jump and fall, played from the walk carried with the
    /// code (<see cref="Player.HumanLocomotionRootMotion"/>). It needs no separate installation. The look uses
    /// Project I.G.I.'s one-to-one mouse. What it carries, how it aims and what hurts it stay I.G.I. 2's.
    /// </para>
    /// <para>
    /// Vanilla uses the sequel's original movement. Enhanced defaults to Project I.G.I. movement.
    /// In co-op the server applies the movement choice carried in each player's command.
    /// </para>
    /// </remarks>
    public static readonly EnumCVar<Igi2PlayerMovement> Movement = Experience.Define(
        CVar.Choice(
            "g_igi2_movement",
            Igi2PlayerMovement.Igi1,
            CVarOptions.Archive | CVarOptions.Simulation,
            "Whose movement I.G.I. 2's player has: igi2, the game's own, or igi1, Project I.G.I.'s walk, jump and one-to-one mouse look.").ReadIn(GameTitle.Igi2.Id),
        vanilla: "igi2",
        enhanced: "igi1");

    /// <summary>Whether the weapons I.G.I. 2's player carries slow Project I.G.I.'s walk, as they slow the sequel's own.</summary>
    /// <remarks>
    /// The original I.G.I. 2 takes the weapon in hand in full and every other carried half off the player's speed, to half at
    /// most (<c>Weapon_GetSummedMovementSlowDown</c>); Project I.G.I. has no weight. On, the same share comes off the first
    /// game's walk and its jump's carry. Read only while <see cref="Movement"/> is <see cref="Igi2PlayerMovement.Igi1"/>.
    /// </remarks>
    public static readonly BoolCVar Igi1Weight = CVar.Bool(
        "g_igi2_igi1_weight",
        false,
        CVarOptions.Archive | CVarOptions.Simulation,
        "On Project I.G.I.'s movement, the weapons I.G.I. 2's player carries slow it as they slow the sequel's own.").ReadIn(GameTitle.Igi2.Id);

    /// <summary>What I.G.I. 2's player may carry of its primary weapons: one, as the original has it, or one of each kind.</summary>
    /// <remarks>
    /// <para>
    /// The original carries one weapon of each category, and every rifle, sniper rifle, shotgun, machine gun, submachine gun and
    /// launcher is the primary category, so taking a launcher costs the rifle. <see cref="Game.Igi2Loadout.Tactical"/> splits the
    /// primary category by the sight each weapon is defined with: the submachine guns, the launchers and the rest, one of each.
    /// The weight of every gun carried still slows the player as the original's does.
    /// </para>
    /// <para>
    /// Vanilla uses the original loadout. In co-op the server applies each player's choice.
    /// </para>
    /// </remarks>
    public static readonly EnumCVar<Igi2Loadout> Loadout = Experience.Define(
        CVar.Choice(
            "g_igi2_loadout",
            Game.Igi2Loadout.Tactical,
            CVarOptions.Archive | CVarOptions.Simulation,
            "What I.G.I. 2's player carries: original, one primary weapon; or tactical, a long gun, a submachine gun and a launcher.").ReadIn(GameTitle.Igi2.Id),
        vanilla: "original",
        enhanced: "tactical");

    /// <summary>A movement to compare against the chosen one, stepped by a key while playing and never saved.</summary>
    /// <remarks>
    /// <see cref="Igi2MovementCompare.Off"/> plays what <see cref="Movement"/> says; any other value stands in for it for the
    /// session. Not archived, so the default key that steps it (<c>DefaultBinds</c>) writes
    /// nothing a next launch starts on.
    /// </remarks>
    public static readonly EnumCVar<Igi2MovementCompare> MovementCompare = CVar.Choice(
        "g_igi2_movement_compare",
        Game.Igi2MovementCompare.Off,
        CVarOptions.None | CVarOptions.Simulation,
        "Stand in for I.G.I. 2's movement this session, to compare the two: off, igi2 or igi1.").ReadIn(GameTitle.Igi2.Id);

    private static ExperiencePresetRegistry Experience => ExperiencePresetRegistry.Default;
}
