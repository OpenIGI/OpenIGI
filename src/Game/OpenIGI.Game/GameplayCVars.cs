using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Configuration;

namespace OpenIGI.Game;

/// <summary>
/// The gameplay layer's console variables.
/// </summary>
/// <remarks>
/// <para>
/// Shared settings live here. Each game's own defaults live in <see cref="Igi1GameplayCVars"/> or <see cref="Igi2GameplayCVars"/>.
/// The <c>g_</c> prefix is the one the settings screen already builds its Gameplay page from, so the rows
/// here appear in the menu, the console and <c>settings.cfg</c> without any of the three being told.
/// </para>
/// <para>
/// Most of these only change what is drawn or heard. Those that change how the level plays -- the movement, the loadout, the
/// grenade's cook, the drops, the bodies kept -- are flagged <see cref="CVarOptions.Simulation"/>: a replay records them
/// with its inputs and plays the level again under the same values, and a ranked run's rules are the values they take.
/// <c>SimulationCVarTests</c> holds every one the simulation reads to that flag.
/// </para>
/// </remarks>
[CVarContainer]
public static class GameplayCVars
{
    /// <summary>Whether the mission clock advances automatically.</summary>
    public static readonly BoolCVar DayNightCycle = MissionTimeCVars.DayNightCycle;

    /// <summary>The duration of an automatic day in minutes of play.</summary>
    public static readonly NumericCVar<float> DayLength = MissionTimeCVars.DayLength;

    /// <summary>The initial hour of a mission, or -1 for its authored opening.</summary>
    public static readonly NumericCVar<float> TimeOfDay = MissionTimeCVars.TimeOfDay;

    /// <summary>Which experience to put the game in: the original's, or the remaster's.</summary>
    /// <remarks>
    /// Setting this writes the experience's values over every variable <see cref="ExperiencePresetRegistry"/> manages --
    /// the HUD, the markers and optics, and the gameplay additions -- which is how <c>-vanilla</c> reaches them: the flag
    /// emits <c>g_preset vanilla</c> as a start-up statement, as it emits <c>gfx_preset vanilla</c> and <c>snd_preset
    /// vanilla</c>. Not saved: what the player chose is the values themselves, which are, and a saved experience read
    /// back at start-up would write over any of them changed since.
    /// </remarks>
    public static readonly EnumCVar<ExperiencePreset> Preset = CVar.Choice(
        "g_preset",
        ExperiencePreset.Enhanced,
        CVarOptions.None,
        "Experience: vanilla puts the HUD, markers, optics and gameplay additions as the original game had them; enhanced as the remaster's.");

    /// <summary>Whether the bodies' IK is on: feet put on the ground and held where they plant, and a glance spread down the trunk.</summary>
    /// <remarks>
    /// <para>
    /// On, every human near the player stands with each foot on its own ground -- the hips dropped as far as the lower foot needs,
    /// each leg bent onto its foot, each foot tipped along the slope -- and a planted foot stays put while the body turns or the
    /// clip slides over it. A guard glancing aside turns his trunk a little, his neck more and his head the rest. <b>Not retail.</b>
    /// </para>
    /// <para>
    /// The pose is what a round is tested against, so this is a setting of the level's (<see cref="CVarOptions.Simulation"/>); the
    /// Vanilla experience, which the regression gate runs, has it off and the bodies stand exactly as the clips put them.
    /// </para>
    /// </remarks>
    public static readonly BoolCVar BodyIk = Experience.Define(
        CVar.Bool(
            "g_body_ik",
            true,
            CVarOptions.Archive | CVarOptions.Simulation,
            "Put the bodies' feet on the ground and hold them where they plant, and spread a glance down the trunk. Off stands them as the original's clips do."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>When the player's grenades start to burn in hand, in both games: as each shipped, or only when the player cooks them.</summary>
    /// <remarks>
    /// <para>
    /// Project I.G.I. never burns a grenade's fuse in the hand: it starts as the grenade leaves, however long the throw was held.
    /// I.G.I. 2 pulls the pin as the throw winds up, so a throw held too long goes off in hand. <see cref="Game.GrenadeCook.Manual"/>
    /// does neither: the fire key only winds the throw up, and the reload key pressed while it is held pulls the pin
    /// (<see cref="Player.GrenadeCookLatch"/>). The fuse then burns in hand, is what the grenade flies with when let go, and
    /// at nothing goes off where it is.
    /// </para>
    /// <para>
    /// Vanilla uses the original timing of the selected game. In co-op the server applies each player's choice.
    /// </para>
    /// </remarks>
    public static readonly EnumCVar<GrenadeCook> GrenadeCook = Experience.Define(
        CVar.Choice(
            "g_grenade_cook",
            Game.GrenadeCook.Manual,
            CVarOptions.Archive | CVarOptions.Simulation,
            "When grenades cook: original, as each game shipped; or manual, fire only winds the throw up and the reload key pulls the pin."),
        vanilla: "original",
        enhanced: "manual");

    /// <summary>Whether guards who see a body, dead or out cold, go to look at it.</summary>
    public static readonly BoolCVar BodyDiscovery = CVar.Bool(
        "g_body_discovery", true, CVarOptions.Archive | CVarOptions.Simulation,
        "Guards who see a body, dead or knocked out, go to investigate it. Off is the original, whose guards ignore their dead.");

    /// <summary>Whether to show the user's old single-mesh prop in place of the articulated one.</summary>
    public static readonly BoolCVar GarrotePlaceholder = CVar.Bool(
        "r_garrote_placeholder", false, CVarOptions.Archive,
        "Use placeholders/garrote_taut.obj if present. Takes effect on the next model load.");

    /// <summary>Whether a face-to-face fight slows the world through its windows, in single player.</summary>
    /// <remarks>Not a rule of the simulation: only how fast its ticks come. Never where the clock is shared (co-op, multiplayer).</remarks>
    public static readonly BoolCVar CloseCombatSlowMotion = CVar.Bool(
        "g_cc_slowmo", true, CVarOptions.Archive,
        "A fight slows time through each window to answer, in single player.");

    /// <summary>How long a fight's window to answer lasts in real time when slowed, in seconds; see <see cref="CloseCombat.Front.FrontSlowMotion"/>.</summary>
    public static readonly NumericCVar<float> CloseCombatWindowSeconds = CVar.Float(
        "g_cc_slowmo_window",
        1.8f,
        0.2f,
        5f,
        CVarOptions.Archive,
        "How many real seconds a fight's window to answer is slowed to last.");

    /// <summary>Draws what the modern enemy AI's guards think over the frame. <b>Not retail.</b></summary>
    /// <remarks>
    /// 1 labels each guard with his tier, step, meter and why; 2 adds where his attention is, where he walks to search and which
    /// way he looks, where the base last knew each intruder to be, and who is down; 3 adds the base's belief of where a lost intruder is, on
    /// every node of a searched graph. Only drawn, never simulated: a co-op client sees nothing, the host everything.
    /// </remarks>
    public static readonly NumericCVar<int> AiDebug = CVar.Int(
        "ai_debug",
        0,
        0,
        3,
        CVarOptions.Developer | CVarOptions.Hidden,
        "Draw what the modern AI's guards think: 1 their state, 2 their focus and search, 3 the search's belief.");

    /// <summary>Draws every soldier's bones and corpse shapes over the frame.</summary>
    /// <remarks>
    /// 1 names each bone where it sits; 2 also draws the capsules a ragdoll collides with, for a living
    /// soldier as the rig would build them from his current pose. For checking a rig, not for playing.
    /// </remarks>
    public static readonly NumericCVar<int> RagdollDebug = CVar.Int(
        "g_ragdoll_debug",
        0,
        0,
        2,
        CVarOptions.Developer | CVarOptions.Hidden,
        "Draw soldiers' bones: 1 names them, 2 also draws the ragdoll capsules.");

    /// <summary>Whether the player is drawn from behind rather than through their own eyes.</summary>
    /// <remarks>
    /// <para>
    /// Presentation only, and deliberately so: the eye the shot is fired from, the ear the world is
    /// heard through and everything the simulation records stay exactly where the first-person view put
    /// them. Only the point the frame is rasterised from moves, and the character the original always
    /// carried — the body <see cref="Player.HumanPlayerBody"/> describes, the one the death camera
    /// reveals — is drawn instead of the arms.
    /// </para>
    /// <para>
    /// <b>Not archived, on purpose.</b> A default key is bound to it (<c>DefaultBinds</c>), and the one
    /// rule that table has is that a key the game binds for itself must not decide what the game starts
    /// as tomorrow. A view the player flipped to while looking at a jump is not a setting they saved.
    /// </para>
    /// </remarks>
    public static readonly BoolCVar ThirdPerson = CVar.Bool(
        "g_thirdperson",
        false,
        CVarOptions.None,
        "Draw the player from behind instead of through their own eyes.");

    /// <summary>How far behind the head the third-person eye settles, in metres.</summary>
    public static readonly NumericCVar<float> ThirdPersonDistance = CVar.Float(
        "g_thirdperson_distance",
        2.6f,
        0.5f,
        8f,
        CVarOptions.Archive,
        "How far behind the player the third-person camera sits, in metres.");

    /// <summary>How far to the player's right the third-person eye sits, in metres.</summary>
    /// <remarks>
    /// The shoulder offset is what keeps the character out of the middle of the frame. It costs a
    /// truthful centred crosshair — the round still leaves the eye, which is no longer on the camera's
    /// own axis — which is why the remaster HUD projects the aim point rather than drawing a cross at
    /// the centre of the screen. Zero puts the camera exactly on the eye's sight line, where the two
    /// coincide again.
    /// </remarks>
    public static readonly NumericCVar<float> ThirdPersonShoulder = CVar.Float(
        "g_thirdperson_shoulder",
        0.55f,
        -2f,
        2f,
        CVarOptions.Archive,
        "How far right of the player the third-person camera sits, in metres. 0 centres it behind them.");

    /// <summary>How far above the eye the third-person camera sits, in metres.</summary>
    public static readonly NumericCVar<float> ThirdPersonHeight = CVar.Float(
        "g_thirdperson_height",
        0.25f,
        -1f,
        2f,
        CVarOptions.Archive,
        "How far above the player's eye the third-person camera sits, in metres.");

    /// <summary>How long the move between the two views takes, in seconds.</summary>
    /// <remarks>
    /// The whole point of the feature having a number at all: the camera travels the arc between the eye
    /// and the shoulder over this long, with zero velocity and zero acceleration at both ends, so
    /// neither entering nor leaving the view is a cut. Zero is the cut, for anyone who wants one.
    /// </remarks>
    public static readonly NumericCVar<float> ThirdPersonBlend = CVar.Float(
        "g_thirdperson_blend",
        0.35f,
        0f,
        2f,
        CVarOptions.Archive,
        "How long the camera takes to travel between the first- and third-person views, in seconds.");

    // Keep the original public fields for existing SDK clients. Every field points to the one registered
    // setting, so a console change, preset application and a mod always observe the same value.
    /// <inheritdoc cref="Igi1GameplayCVars.Saves"/>
    public static readonly BoolCVar Igi1Saves = Igi1GameplayCVars.Saves;

    /// <inheritdoc cref="Igi1GameplayCVars.Ragdoll"/>
    public static readonly BoolCVar Ragdoll = Igi1GameplayCVars.Ragdoll;

    /// <inheritdoc cref="Igi1GameplayCVars.RealisticDrops"/>
    public static readonly BoolCVar RealisticDrops = Igi1GameplayCVars.RealisticDrops;

    /// <inheritdoc cref="Igi1GameplayCVars.AiModel"/>
    public static readonly EnumCVar<Ai.AiModel> AiModel = Igi1GameplayCVars.AiModel;

    /// <inheritdoc cref="Igi1GameplayCVars.BodiesStay"/>
    public static readonly BoolCVar BodiesStay = Igi1GameplayCVars.BodiesStay;

    /// <inheritdoc cref="Igi1GameplayCVars.LampDamage"/>
    public static readonly BoolCVar LampDamage = Igi1GameplayCVars.LampDamage;

    /// <inheritdoc cref="Igi1GameplayCVars.CorpseImpacts"/>
    public static readonly BoolCVar CorpseImpacts = Igi1GameplayCVars.CorpseImpacts;

    /// <inheritdoc cref="Igi1GameplayCVars.RagdollForce"/>
    public static readonly NumericCVar<float> RagdollForce = Igi1GameplayCVars.RagdollForce;

    /// <inheritdoc cref="Igi1GameplayCVars.Garrote"/>
    public static readonly BoolCVar Garrote = Igi1GameplayCVars.Garrote;

    /// <inheritdoc cref="Igi1GameplayCVars.RagdollGravity"/>
    public static readonly NumericCVar<float> RagdollGravity = Igi1GameplayCVars.RagdollGravity;

    /// <inheritdoc cref="Igi1GameplayCVars.RagdollMuscle"/>
    public static readonly NumericCVar<float> RagdollMuscle = Igi1GameplayCVars.RagdollMuscle;

    /// <inheritdoc cref="Igi1GameplayCVars.RagdollMuscleClip"/>
    public static readonly BoolCVar RagdollMuscleClip = Igi1GameplayCVars.RagdollMuscleClip;

    /// <inheritdoc cref="Igi1GameplayCVars.RagdollSubsteps"/>
    public static readonly NumericCVar<int> RagdollSubsteps = Igi1GameplayCVars.RagdollSubsteps;

    /// <inheritdoc cref="Igi1GameplayCVars.ImpactSounds"/>
    public static readonly BoolCVar ImpactSounds = Igi1GameplayCVars.ImpactSounds;

    /// <inheritdoc cref="Igi2GameplayCVars.SteadyTurns"/>
    public static readonly BoolCVar SteadyTurns = Igi2GameplayCVars.SteadyTurns;

    /// <inheritdoc cref="Igi2GameplayCVars.Movement"/>
    public static readonly EnumCVar<Igi2PlayerMovement> Igi2Movement = Igi2GameplayCVars.Movement;

    /// <inheritdoc cref="Igi2GameplayCVars.Igi1Weight"/>
    public static readonly BoolCVar Igi2Igi1Weight = Igi2GameplayCVars.Igi1Weight;

    /// <inheritdoc cref="Igi2GameplayCVars.Loadout"/>
    public static readonly EnumCVar<Igi2Loadout> Igi2Loadout = Igi2GameplayCVars.Loadout;

    /// <inheritdoc cref="Igi2GameplayCVars.MovementCompare"/>
    public static readonly EnumCVar<Igi2MovementCompare> Igi2MovementCompare = Igi2GameplayCVars.MovementCompare;

    /// <summary>Wires the experience variable to the values it stands for.</summary>
    /// <remarks>
    /// The variable is not recomputed when one of its values is changed by hand -- it says what was asked for. Which
    /// experience the values add up to is <see cref="ExperiencePresetRegistry.Detect"/>'s, as the settings page reads it.
    /// </remarks>
    static GameplayCVars() => Preset.Changed += (_, _) => Apply(Preset.Value);

    /// <summary>Writes an experience's values over the variables it names.</summary>
    /// <param name="preset">The experience to apply. <see cref="ExperiencePreset.Custom"/> changes nothing.</param>
    public static void Apply(ExperiencePreset preset) => Experience.Apply(preset);

    private static ExperiencePresetRegistry Experience => ExperiencePresetRegistry.Default;
}
