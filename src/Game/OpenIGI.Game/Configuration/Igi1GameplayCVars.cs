using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Titles;

namespace OpenIGI.Game;

/// <summary>Project I.G.I. gameplay settings and the values selected by each experience.</summary>
/// <remarks>
/// The menu, verifier and server register the schema before a game starts. Only Project I.G.I. interprets these
/// settings in play. The existing scopes are retained so older replays are judged against the same settings.
/// </remarks>
[CVarContainer]
public static class Igi1GameplayCVars
{
    /// <summary>Restores the pre-correction alarm clock and expression order for recordings that predate this setting.</summary>
    public static readonly BoolCVar LegacyAlarmControl = CVar.Bool(
        "g_legacy_alarm_control",
        false,
        CVarOptions.Hidden | CVarOptions.Simulation,
        "Replay compatibility for Project I.G.I. recordings made before the alarm clock correction.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Whether Project I.G.I. offers save games, which the original never had.</summary>
    /// <remarks>
    /// On: the pause menu's Save Game and Load Game, and the quick save and quick load keys, kept by I.G.I. 2's rules. Off, the
    /// mission is played through as the original has it. I.G.I. 2's save games are its own and do not read this.
    /// </remarks>
    public static readonly BoolCVar Saves = Experience.Define(
        CVar.Bool(
            "g_igi1_saves",
            true,
            CVarOptions.Archive,
            "Offer save games in Project I.G.I., which the original never had. Off plays a mission through in one go."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Whether a body starts physics immediately when it dies.</summary>
    /// <remarks>
    /// The authored clip still plays. The simulation also uses the body's limb positions for dragging, which can
    /// change where guards discover it. Replays record the solver settings even when a later impact or grip starts
    /// the body from a death animation.
    /// </remarks>
    public static readonly BoolCVar Ragdoll = Experience.Define(
        CVar.Bool(
            "g_ragdoll",
            false,
            CVarOptions.Archive | CVarOptions.Simulation,
            "Start ragdoll physics at death. In remastered play, later shots and explosions can still move a body.").ReadIn(GameTitle.Igi1.Id),
        vanilla: "0",
        enhanced: null);

    /// <summary>Whether a dropped weapon falls as a real rigid body or the way the original drops it.</summary>
    /// <remarks>
    /// <para>
    /// Off in the Vanilla preset, which drops a gun exactly as <c>GunPickup</c> does
    /// (<c>0x46C980</c>/<c>0x46CEA0</c>): laid on its side, falling straight down onto the surface
    /// under it and bouncing at half speed until it settles.
    /// </para>
    /// <para>
    /// On in every other preset: the gun leaves the hand with the body's motion and the round's knock,
    /// and falls as a rigid body with its real mass, the inertia of its own mesh and contacts against
    /// the real world triangles -- tumbling, bouncing, sliding off slopes and lying across ledges.
    /// </para>
    /// <para>
    /// The final position decides where the player can pick up the weapon. The Vanilla preset disables physics here.
    /// </para>
    /// </remarks>
    public static readonly BoolCVar RealisticDrops = Experience.Define(
        CVar.Bool(
            "g_realistic_drops",
            true,
            CVarOptions.Archive | CVarOptions.Simulation,
            "Dropped weapons fall as real rigid bodies. Off drops them the way the original does."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Which mind Project I.G.I.'s guards think with: the original's, or the remaster's stealth AI.</summary>
    /// <remarks>
    /// <para>
    /// <see cref="Ai.AiModel.Classic"/> runs every guard exactly as the game shipped: his behaviour script answers each event,
    /// and he sees the player or does not. <see cref="Ai.AiModel.Modern"/> leaves a guard who suspects nothing to that same
    /// script -- his patrol, his idles, the level's set pieces -- and takes him over from the first thing he notices: a
    /// detection meter that light, stance and movement fill, suspicion and investigation, a search from where the player was
    /// last seen, bodies found and teammates missed on the radio, and squad tactics in a fight. <b>Not retail.</b>
    /// </para>
    /// <para>
    /// How the guards play is game logic, so this is a setting of the level's (<see cref="CVarOptions.Simulation"/>). The
    /// default is the remaster's AI. The Vanilla preset chooses the original.
    /// </para>
    /// </remarks>
    public static readonly EnumCVar<Ai.AiModel> AiModel = Experience.Define(
        CVar.Choice(
            "g_ai_model",
            Ai.AiModel.Modern,
            CVarOptions.Archive | CVarOptions.Simulation,
            "Which mind Project I.G.I.'s guards think with: classic, the original's, or modern, the remaster's stealth AI.").ReadIn(GameTitle.Igi1.Id),
        vanilla: "classic",
        enhanced: "modern");

    /// <summary>Whether Project I.G.I.'s dead soldiers stay where they fell, or leave the world once out of sight as the original's do.</summary>
    /// <remarks>
    /// <para>
    /// The original's HumanAI (<c>0x44F410</c>) lets a body lie 300 ticks and then takes it out of the world on the first tick the
    /// last render did not draw it, so a corpse the player turns away from or walks past is gone when he comes back. On, every body
    /// stays for the rest of the mission.
    /// </para>
    /// <para>
    /// A <c>GuardGenerator</c>'s guard is the exception either way: the generator clones its replacement only once the body is out
    /// of the world (<c>0x487EE0</c>), so his body goes when its stay runs out, as the original's does, and his gun stays behind.
    /// </para>
    /// <para>
    /// A body can still trigger a mine. Vanilla keeps the original lifetime.
    /// </para>
    /// </remarks>
    public static readonly BoolCVar BodiesStay = Experience.Define(
        CVar.Bool(
            "g_bodies_stay",
            true,
            CVarOptions.Archive | CVarOptions.Simulation,
            "Dead soldiers stay where they fell. Off takes a body away once it is out of sight, as the original does."),
        vanilla: "0",
        enhanced: "1");

    internal const string LampDamageName = "g_lamp_damage";

    /// <summary>Whether gunfire can break light fittings and open a line of fire through them.</summary>
    public static readonly BoolCVar LampDamage = Experience.Define(
        CVar.Bool(
            LampDamageName,
            true,
            CVarOptions.Archive | CVarOptions.Simulation,
            "Let bullets shatter lamp glass and remove standalone light fittings in Project I.G.I.").ReadIn(GameTitle.Igi1.Id),
        vanilla: "0",
        enhanced: "1");

    internal const string CorpseImpactsName = "g_corpse_impacts";

    /// <summary>Whether later shots and blasts can move a body after the original death animation starts.</summary>
    public static readonly BoolCVar CorpseImpacts = Experience.Define(
        CVar.Bool(
            CorpseImpactsName,
            true,
            CVarOptions.Archive | CVarOptions.Simulation,
            "Allow follow-up shots and explosions to move bodies in Project I.G.I.").ReadIn(GameTitle.Igi1.Id),
        vanilla: "0",
        enhanced: "1");

    /// <summary>How hard shots and explosions push a ragdoll at death and afterwards.</summary>
    /// <remarks>One is the default strength. Zero leaves only the body's own motion and gravity.</remarks>
    public static readonly NumericCVar<float> RagdollForce = CVar.Float(
        "g_ragdoll_force",
        1f,
        0f,
        8f,
        CVarOptions.Archive | CVarOptions.Simulation,
        "How hard shots and explosions push bodies. 0 disables the push.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Whether the player carries a garrote as well as the mission's loadout.</summary>
    public static readonly BoolCVar Garrote = CVar.Bool(
        "g_garrote", true, CVarOptions.Archive | CVarOptions.Simulation,
        "The player carries a garrote: from behind a soldier, use takes him by the throat.");

    /// <summary>What fraction of real gravity a corpse falls at.</summary>
    /// <remarks>
    /// <para>
    /// One: real gravity. The solver falls at the original's own 9.8 m/s² — see <c>Gravity</c>, which
    /// deliberately picks that over the 18.6 the player jumps under.
    /// </para>
    /// <para>
    /// It used to default to seven tenths, on the grounds that real gravity reads fast on a corpse. It
    /// read as weightless instead: under seven tenths of a <i>g</i> a falling man hangs in the air like
    /// a man on the moon. What reads as too fast is a body that drops straight down with no collapse,
    /// and the muscle fade (<c>g_ragdoll_muscle</c>) is what fixes that.
    /// </para>
    /// </remarks>
    public static readonly NumericCVar<float> RagdollGravity = CVar.Float(
        "g_ragdoll_gravity",
        1f,
        0.1f,
        2f,
        CVarOptions.Archive | CVarOptions.Simulation,
        "How fast a corpse falls, as a fraction of real gravity. 1 is physically honest.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>For how long a corpse keeps any muscle tone, in seconds.</summary>
    /// <remarks>
    /// <para>
    /// For this long after death the joints hold — the pose the body died in, or the death clip with
    /// <c>g_ragdoll_muscle_clip</c> — with a strength that fades to nothing. Each joint lets go over its own
    /// share of it: the knees and ankles first, the trunk last. So a body shot standing keeps its trunk
    /// together while its legs give, goes where the round and gravity take it, and only then goes limp
    /// over whatever it landed on.
    /// </para>
    /// <para>
    /// Half a second, which is about how long a person shot dead keeps any tone at all. Zero is a body
    /// that is limp from the instant of death and drops like a puppet with its strings cut.
    /// </para>
    /// </remarks>
    public static readonly NumericCVar<float> RagdollMuscle = CVar.Float(
        "g_ragdoll_muscle",
        0.5f,
        0f,
        3f,
        CVarOptions.Archive | CVarOptions.Simulation,
        "Seconds a corpse keeps any muscle tone before it goes limp. 0 is limp at once.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Whether a corpse's muscles follow the death animation rather than hold the pose it died in.</summary>
    /// <remarks>
    /// <para>
    /// Off. Following the authored clip makes every death the animator's: a guard shot from behind at a
    /// window turns and folds to the floor the way the clip folds, rather than pitching forwards onto the
    /// sill. Holding the pose he died in and letting it go leaves where he ends up to the round, gravity
    /// and what is around him.
    /// </para>
    /// <para>
    /// On gives the more choreographed falls, which some prefer: the original's death animation plays out
    /// on every joint for <c>g_ragdoll_muscle</c> seconds, and only then does the body go limp and the
    /// physics take it the rest of the way.
    /// </para>
    /// </remarks>
    public static readonly BoolCVar RagdollMuscleClip = CVar.Bool(
        "g_ragdoll_muscle_clip",
        false,
        CVarOptions.Archive | CVarOptions.Simulation,
        "Corpses play the original death animation first, then go limp: authored falls instead of physical ones.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>How many solver substeps each ragdoll takes per game tick.</summary>
    /// <remarks>
    /// <para>
    /// Position-based dynamics converges with substeps far better than with iterations, so this is the
    /// dial that trades cost for stiffness — and it is the <em>only</em> convergence knob that matters,
    /// because each substep runs a single solver sweep. It is also the whole cost of the feature: every
    /// constraint in the body is projected this many times a tick.
    /// </para>
    /// <para>
    /// Eight, measured. Sixteen costs three times as much and buys nothing that can be seen — at both
    /// counts every body settles, and the joint drift left at rest is around a centimetre either way.
    /// Below about six the drift starts to show on impact.
    /// </para>
    /// </remarks>
    public static readonly NumericCVar<int> RagdollSubsteps = CVar.Int(
        "g_ragdoll_substeps",
        8,
        1,
        64,
        CVarOptions.Archive | CVarOptions.Simulation,
        "Ragdoll solver substeps per tick. Higher is stiffer and more expensive.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Whether bullet impacts are heard as well as seen.</summary>
    /// <remarks>
    /// The sounds are the material table's own six per row — dirt for terrain, the struck row for
    /// objects, the <c>Flesh</c> row for a body — picked and rate-limited exactly as the retail shot
    /// loop does (<c>BulletImpactSounds</c>).
    /// </remarks>
    public static readonly BoolCVar ImpactSounds = CVar.Bool(
        "g_impact_sounds",
        true,
        CVarOptions.Archive,
        "Play the struck material's own impact sound where a round lands.");

    private static ExperiencePresetRegistry Experience => ExperiencePresetRegistry.Default;
}
