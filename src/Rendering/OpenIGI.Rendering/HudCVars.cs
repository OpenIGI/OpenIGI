using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;

namespace OpenIGI.Rendering;

/// <summary>The renderer's console variables for the interface laid over play: the HUD, prompts, the map computer, binoculars and messages.</summary>
/// <remarks>One of the renderer's variable containers; <see cref="FrameCVars"/> says how they are reached.</remarks>
[CVarContainer]
public static class HudCVars
{
    /// <summary>Whether gameplay uses the remaster HUD instead of IGI1's retail StatusScreen.</summary>
    /// <remarks>
    /// Both presentations stay loaded so this can switch live from the console or settings screen.
    /// Vanilla selects the recovered retail path; the other presets retain the remaster HUD by default.
    /// </remarks>
    public static readonly BoolCVar RemasteredHud = Experience.Define(
        CVar.Bool(
            "r_remastered_hud",
            true,
            CVarOptions.Archive,
            "Draw the remaster HUD. Off uses IGI1's original health, weapon, action and timer display."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>How much the original HUD's 640x480 art is magnified; nought fits it to the screen.</summary>
    /// <remarks>
    /// Nought (the default) magnifies it by however many whole times the screen holds 640x480, which is 2x at 1080p.
    /// One draws it 1:1, as the original does at every resolution, small and in the corners of a large screen; above
    /// that is a fixed magnification. Only the original HUD -- the remastered one has its own sizing -- and a
    /// <c>-uiscale</c> given on the command line still wins.
    /// </remarks>
    public static readonly NumericCVar<int> RetailHudScale = CVar.Int(
        "hud_retail_scale",
        0,
        0,
        8,
        CVarOptions.Archive,
        "Magnify the original HUD: 0 fits it to the screen's height, 1 draws it at its own size as the original does.");

    /// <summary>Whether the remastered HUD is laid over the picture as if projected on a visor.</summary>
    /// <remarks>
    /// The display bends a little with the visor, splits its colours at the edges, carries scanlines, flickers in, glows,
    /// and shakes and reddens at its corners when the player is hit (<see cref="HudFxSettings"/>). Only while
    /// <see cref="RemasteredHud"/> is on; off draws the remastered HUD flat.
    /// </remarks>
    public static readonly BoolCVar HudFx = Experience.Define(
        CVar.Bool(
            "r_hud_fx",
            true,
            CVarOptions.Archive,
            "With the remaster HUD, project it as on a visor: curvature, fringe, scanlines, glow and hit effects."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>How strongly the remastered HUD's visor effects are applied, nought to one.</summary>
    public static readonly NumericCVar<float> HudFxIntensity = Experience.Define(
        CVar.Float(
            "r_hud_fx_intensity",
            1f,
            0f,
            1f,
            CVarOptions.Archive,
            "Strength of the remaster HUD's visor effects, 0 to 1."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>How much of the remastered HUD stays on screen.</summary>
    /// <remarks>
    /// Full keeps everything up. Contextual dims the weapon and the inventory when nothing about them changes and brings them
    /// back on a reload, a switch, low rounds, a hit or an alarm. Minimal shows only what is urgent.
    /// </remarks>
    public static readonly EnumCVar<HudDensity> HudDensity = Experience.Define(
        CVar.Choice(
            "r_hud_density",
            global::OpenIGI.Rendering.HudDensity.Contextual,
            CVarOptions.Archive,
            "How much of the remaster HUD stays up: full, contextual or minimal."),
        vanilla: "full",
        enhanced: "contextual");

    /// <summary>Whether the remastered HUD trails the view a little as it turns, as a visor's display would.</summary>
    public static readonly BoolCVar HudSway = Experience.Define(
        CVar.Bool(
            "r_hud_sway",
            true,
            CVarOptions.Archive,
            "With the remaster HUD, let it trail the view a few pixels as it turns, then settle."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>
    /// Whether the remastered HUD says in a word, at the top of the screen, how far the soldiers are onto the player -- and under
    /// the modern AI marks who: an arc round the crosshair the way each is, and where they last saw you. The marks over their
    /// heads are a switch of their own (<see cref="HudThreatMarks"/>).
    /// </summary>
    public static readonly BoolCVar HudThreat = Experience.Define(
        CVar.Bool(
            "r_hud_threat",
            true,
            CVarOptions.Archive,
            "With the remaster HUD, say at the top of the screen how far the soldiers are onto you: searching, suspicious, alarm, detected. Under the modern AI, also mark each soldier noticing you and where they last saw you."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>
    /// Whether the remastered threat display also marks each soldier noticing the player over his head: a ? while he wonders or
    /// searches, a ! once he has the player. Off in every preset.
    /// </summary>
    public static readonly BoolCVar HudThreatMarks = Experience.Define(
        CVar.Bool(
            "r_hud_threat_marks",
            false,
            CVarOptions.Archive,
            "With the remaster HUD's threats shown, a ? over each soldier wondering about you or searching, and a ! once he has you."),
        vanilla: "0",
        enhanced: "0");

    /// <summary>Whether the remastered threat display sounds as the soldiers come onto the player and lose it.</summary>
    public static readonly BoolCVar HudThreatSounds = Experience.Define(
        CVar.Bool(
            "r_hud_threat_sounds",
            true,
            CVarOptions.Archive,
            "With the remaster HUD's threats shown, a short sound as a soldier starts noticing you, is sure of you, starts fighting you, and when they give you up."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Whether the remastered display draws its own crosshair, one for each kind of weapon, in place of the original's.</summary>
    public static readonly BoolCVar Crosshair = Experience.Define(
        CVar.Bool(
            "r_crosshair",
            true,
            CVarOptions.Archive,
            "With the remaster HUD, a clean crosshair shaped to each kind of weapon that opens as you fire and turns red over an enemy."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Whether the remastered display says under the crosshair when the weapon runs low or empty.</summary>
    public static readonly BoolCVar AmmoCue = Experience.Define(
        CVar.Bool(
            "r_ammo_cue",
            true,
            CVarOptions.Archive,
            "With the remaster HUD, a word under the crosshair when the weapon runs low: LOW AMMO, RELOAD, NO AMMO."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>The sound a teammate going down plays, by its name in the title's sound table; empty for none.</summary>
    public static readonly StringCVar DownedSound = CVar.Text(
        "hud_down_sound",
        "camera_beep_al",
        CVarOptions.Archive,
        "The sound when a teammate goes down in co-op, by its name in the game's sound table (camera_beep_al, mapcomp_02...); empty for none.");

    /// <summary>The colour vision the interface is drawn for: 0 full, 1 deuteranopia, 2 protanopia, 3 tritanopia.</summary>
    public static readonly NumericCVar<int> ColourVision = CVar.Int(
        "r_colorblind", 0, 0, 3, CVarOptions.Archive,
        "Draw the interface for colour blindness: 0 off, 1 deuteranopia (red-green), 2 protanopia (red-green), 3 tritanopia (blue-yellow).");

    /// <summary>The remastered crosshair's colour, by its place in the crosshair's colours.</summary>
    public static readonly NumericCVar<int> CrosshairColour = CVar.Int(
        "r_crosshair_color", 0, 0, 6, CVarOptions.Archive,
        "The crosshair's colour: 0 white, 1 green, 2 yellow, 3 cyan, 4 magenta, 5 red, 6 the HUD's orange.");

    /// <summary>The remastered crosshair's ticks' length, in hundredths of their own.</summary>
    public static readonly NumericCVar<int> CrosshairSize = CVar.Int(
        "r_crosshair_size", 100, 50, 300, CVarOptions.Archive, "The crosshair's ticks' length, in percent.");

    /// <summary>The remastered crosshair's ticks' thickness, in hundredths of their own.</summary>
    public static readonly NumericCVar<int> CrosshairThickness = CVar.Int(
        "r_crosshair_thickness", 100, 50, 300, CVarOptions.Archive, "The crosshair's ticks' thickness, in percent.");

    /// <summary>How far the remastered crosshair's ticks stand further out than the weapon's spread puts them, in design pixels.</summary>
    public static readonly NumericCVar<int> CrosshairGap = CVar.Int(
        "r_crosshair_gap", 0, 0, 20, CVarOptions.Archive, "Extra space between the crosshair's centre and its ticks.");

    /// <summary>The remastered crosshair's opacity, in percent.</summary>
    public static readonly NumericCVar<int> CrosshairOpacity = CVar.Int(
        "r_crosshair_opacity", 92, 20, 100, CVarOptions.Archive, "The crosshair's opacity, in percent.");

    /// <summary>Whether the remastered crosshair has a dot at its centre.</summary>
    public static readonly BoolCVar CrosshairDot = CVar.Bool(
        "r_crosshair_dot", false, CVarOptions.Archive, "A dot at the crosshair's centre.");

    /// <summary>Whether the remastered crosshair's ticks have a faint dark edge, to read on bright ground.</summary>
    public static readonly BoolCVar CrosshairOutline = CVar.Bool(
        "r_crosshair_outline", true, CVarOptions.Archive, "A faint dark edge round the crosshair, so it reads on bright ground.");

    /// <summary>Whether the remastered crosshair opens with the weapon's spread, or holds still.</summary>
    public static readonly BoolCVar CrosshairDynamic = CVar.Bool(
        "r_crosshair_dynamic", true, CVarOptions.Archive, "The crosshair opens as you move and fire, showing the weapon's spread; off, it holds still.");

    /// <summary>Whether a session lists its kills in the corner and announces the player's own.</summary>
    public static readonly BoolCVar KillFeed = CVar.Bool(
        "hud_killfeed", true, CVarOptions.Archive, "In multiplayer and co-op, list the kills in the top right corner and announce your own.");

    /// <summary>Whether a single-player mission lists the player's kills of the level's soldiers as a session's feed does.</summary>
    public static readonly BoolCVar KillFeedSinglePlayer = Experience.Define(
        CVar.Bool(
            "hud_killfeed_singleplayer",
            false,
            CVarOptions.Archive,
            "In single player too, list your kills of the level's soldiers in the top right corner, with the weapon and any headshot."),
        vanilla: "0",
        enhanced: null);

    /// <summary>Whether the crosshair marks a hit and confirms a kill.</summary>
    public static readonly BoolCVar HitMarkers = Experience.Define(
        CVar.Bool(
            "r_hit_markers",
            true,
            CVarOptions.Archive,
            "On the crosshair, either display's, a mark when a round hits and a red cross when it kills: soldiers and other players."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Whether a hit and a kill sound a short tick.</summary>
    public static readonly BoolCVar HitSounds = Experience.Define(
        CVar.Bool(
            "r_hit_sounds",
            true,
            CVarOptions.Archive,
            "A short tick when a round hits and a deeper one when it kills, in either display: soldiers and other players."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Gets or sets whether a multiplayer session is being played, which marks and sounds every hit whatever the settings.</summary>
    /// <remarks>
    /// A player fighting players needs to know its rounds landed: the session shows <see cref="HitMarkers"/> and sounds
    /// <see cref="HitSounds"/> however they are set, in either display, and leaves the settings themselves as they were for the
    /// game played alone. The host sets it while a session runs.
    /// </remarks>
    public static bool InSession { get; set; }

    /// <summary>Gets whether a hit and a kill are marked on the crosshair now: by the setting, or always in a session.</summary>
    public static bool ShowsHitMarkers => InSession || HitMarkers.Value;

    /// <summary>Gets whether a hit and a kill sound now: by the setting, or always in a session.</summary>
    public static bool SoundsHits => InSession || HitSounds.Value;

    /// <summary>Whether a sniper aiming at the player shows the glint of his scope.</summary>
    public static readonly BoolCVar ScopeGlint = Experience.Define(
        CVar.Bool(
            "r_scope_glint",
            true,
            CVarOptions.Archive,
            "With the remaster HUD, a sniper who has you in his sights shows the glint of his scope."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>
    /// Whether the objective being worked on is projected onto its place in the level: off unless the player turns it on, the
    /// Enhanced preset leaving it as it stands.
    /// </summary>
    public static readonly BoolCVar WorldObjective = Experience.Define(
        CVar.Bool(
            "r_world_objective",
            false,
            CVarOptions.Archive,
            "With the remaster HUD, project the current objective onto its place in the level."),
        vanilla: "0",
        enhanced: null);

    /// <summary>Whether to show the bottom-centre action strip for usable objects.</summary>
    /// <remarks>
    /// <para>
    /// The remastered strip stays at the bottom centre of the safe area. It shows the bound
    /// control, the action art and name, and a segmented meter while a timed action runs.
    /// Off returns the remaster HUD to its single centred line of text.
    /// </para>
    /// <para>
    /// Presentation only, and only while <see cref="RemasteredHud"/> is on. What can be used, from where,
    /// and for how long is decided by the retail activation scan either way; this changes where the
    /// player reads it. Off under vanilla with the rest of the remaster, which keeps the original's
    /// action sprites.
    /// </para>
    /// </remarks>
    public static readonly BoolCVar InteractionPrompt = Experience.Define(
        CVar.Bool(
            "r_interaction_prompt",
            true,
            CVarOptions.Archive,
            "Show usable actions at the bottom centre of the remastered HUD. Off uses centred text."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Whether the C-key map computer is the remaster's interface rather than the retail one.</summary>
    /// <remarks>
    /// <para>
    /// Two entirely separate presentations of the same data. Off is the original's: a low-resolution
    /// <c>mapcomputer.mef</c> panel held up in front of the camera, its aperture filled by a 4:3 screen
    /// set in the game's own bitmap faces. On is a full-screen interface set in the shell's Barlow,
    /// reached through a camera move and a phosphor display transform, with no device model at all.
    /// </para>
    /// <para>
    /// Off under vanilla for the reason everything else is: <c>-vanilla</c> and <c>-vanillarender</c>
    /// exist to put the original's picture on screen, and a redesigned computer is not that. The retail
    /// path is kept whole rather than emulated by the new one — it is the regression gate, and a gate
    /// that shares an implementation with the thing it is gating is not a gate.
    /// </para>
    /// </remarks>
    public static readonly BoolCVar TacticalComputer = Experience.Define(
        CVar.Bool(
            "r_computer_tactical",
            true,
            CVarOptions.Archive,
            "Draw the map computer as the full-screen tactical interface. Off is the retail handheld panel."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Whether the remastered binocular applies its glass-lens display transform.</summary>
    /// <remarks>
    /// The optics tint, highlight bloom and bezel vignette are a resolve-time display transform over the
    /// finished picture, raised as the device comes up. Off under vanilla for the reason the tactical
    /// computer is: the retail binocular is the regression gate and must stay untouched.
    /// </remarks>
    public static readonly BoolCVar BinocularLens = Experience.Define(
        CVar.Bool(
            "r_binocular_lens",
            true,
            CVarOptions.Archive,
            "Apply the remastered binocular's glass-lens transform (tint, bloom, bezel vignette)."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Whether binocular-detected enemies are given a through-wall silhouette glow.</summary>
    /// <remarks>
    /// A team-coloured selection glow drawn over each scanned soldier while the remastered optics are up,
    /// so a marked contact stays legible through cover. Off under vanilla with the rest of the remaster.
    /// </remarks>
    public static readonly BoolCVar BinocularOutline = Experience.Define(
        CVar.Bool(
            "r_binocular_outline",
            true,
            CVarOptions.Archive,
            "Glow binocular-detected enemies through walls while the remastered optics are up."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Whether the binoculars' highlight is drawn in the silhouette style rather than as a glow.</summary>
    /// <remarks>
    /// On, a marked contact is filled faintly and outlined softly over the finished picture, by its group, and the highlight
    /// fades towards the screen's edges; off, it is the glow of <see cref="BinocularOutline"/>, drawn into the scene. Only
    /// while that is on.
    /// </remarks>
    public static readonly BoolCVar BinocularSilhouette = Experience.Define(
        CVar.Bool(
            "r_binocular_silhouette",
            true,
            CVarOptions.Archive,
            "Draw the binoculars' highlight as a soft outline over a faint fill, rather than as a glow."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>The remastered binocular detector's range at the default zoom, in metres.</summary>
    /// <remarks>
    /// A modern optics touch: the detector has a finite range rather than tagging every enemy in the
    /// frustum however far off, and that range grows as the operator zooms in -- from this value at the
    /// default field of view up to <see cref="BinocularRangeZoomed"/> at the tightest zoom. The vanilla
    /// optics ignore both and stay retail-uncapped.
    /// </remarks>
    public static readonly NumericCVar<float> BinocularRange = Experience.Define(
        CVar.Float(
            "r_binocular_range",
            150f,
            50f,
            4000f,
            CVarOptions.Archive,
            "Range, in metres, the remastered binocular detector marks a contact at, at the default zoom."),
        vanilla: "150",
        enhanced: "150");

    /// <summary>The remastered binocular detector's range at the tightest zoom, in metres.</summary>
    /// <remarks>
    /// The range scales from <see cref="BinocularRange"/> at the default field of view to this at the
    /// closest magnification, so leaning into the optics sees further, the way a real scope resolves a
    /// distant figure the naked view cannot.
    /// </remarks>
    public static readonly NumericCVar<float> BinocularRangeZoomed = Experience.Define(
        CVar.Float(
            "r_binocular_range_zoomed",
            250f,
            50f,
            4000f,
            CVarOptions.Archive,
            "Range, in metres, the remastered binocular detector marks a contact at, at the tightest zoom."),
        vanilla: "250",
        enhanced: "250");

    /// <summary>Whether a title's thermal optics are seen through the remastered sensor rather than the original's heat ramp.</summary>
    /// <remarks>
    /// On, the world is re-imaged as heat under a vector eyepiece (<see cref="ThermalDisplaySettings"/>); off, the original's
    /// infrared view, its bodies in the heat ramp and its frame over them. Off under vanilla, where the original is the gate.
    /// Needs the offscreen scene; without it the original's view is drawn whatever this says.
    /// </remarks>
    public static readonly BoolCVar ThermalRemastered = Experience.Define(
        CVar.Bool(
            "r_thermal_remastered",
            true,
            CVarOptions.Archive,
            "See through thermal optics with the remastered sensor: the world as heat, people glowing. Off is the original's view."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>How the remastered thermal sensor colours heat.</summary>
    public static readonly EnumCVar<ThermalPalette> ThermalPalette = Experience.Define(
        CVar.Choice(
            "r_thermal_palette",
            global::OpenIGI.Rendering.ThermalPalette.WhiteHot,
            CVarOptions.Archive,
            "How the remastered thermal sensor colours heat: whitehot, blackhot, ironbow or rainbow."),
        vanilla: "whitehot",
        enhanced: "whitehot");

    /// <summary>How strong the remastered thermal sensor's grain and fixed-pattern noise are.</summary>
    public static readonly NumericCVar<float> ThermalNoise = Experience.Define(
        CVar.Float(
            "r_thermal_noise",
            1f,
            0f,
            2f,
            CVarOptions.Archive,
            "Strength of the remastered thermal sensor's grain and fixed-pattern noise; 0 is a clean picture."),
        vanilla: "1",
        enhanced: "1");

    /// <summary>Whether the mission's status messages are drawn as the remaster's comms cards.</summary>
    /// <remarks>
    /// <para>
    /// Presentation only. Both paths draw the same messages at the same moments, in the same order, with
    /// the same typewriter: when a message arrives is decided by the simulation, and neither renderer can
    /// reach that. Off is the original's placement and bitmap face; on is a card set in the shell's Barlow.
    /// </para>
    /// <para>
    /// This preference only applies while <see cref="RemasteredHud"/> is on. The retail HUD always uses
    /// its own bitmap message block and original display timing.
    /// </para>
    /// </remarks>
    public static readonly BoolCVar TacticalMessages = Experience.Define(
        CVar.Bool(
            "r_messages_tactical",
            true,
            CVarOptions.Archive,
            "With the remaster HUD, draw mission messages as tactical cards. Off is the retail message block."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>How strongly the screen washes red when the player is hit.</summary>
    /// <remarks>
    /// <para>
    /// A multiplier on the alpha of the full-screen quad <c>HumanPlayer_DrawDamageFlash</c>
    /// (<c>0x4bb770</c>) paints, where 1 is the original's own strength and 0 removes it. The decay is
    /// untouched either way: this changes how red the wash is, not how long it lasts, so the feedback
    /// still tells the player which direction the hit came from and for exactly as long.
    /// </para>
    /// <para>
    /// Below 1 by default outside vanilla. The original's full-strength wash was tuned for a 640x480
    /// display a good distance from the player's face; the same alpha across a modern screen is enough
    /// to hide the thing that is shooting at you, which turns a damage cue into a punishment.
    /// </para>
    /// </remarks>
    public static readonly NumericCVar<float> DamageFlash = Experience.Define(
        CVar.Float(
            "r_damage_flash",
            0.55f,
            0f,
            1f,
            CVarOptions.Archive,
            "How red the screen goes when you are hit. 1 is the original's strength, 0 removes it."),
        vanilla: "1",
        enhanced: "0.55");

    /// <summary>A session overlay to lay over the picture with made-up players, for looking at its design; empty for none.</summary>
    /// <remarks>
    /// A developer's tool for reviewing the overlays without a session: one of <c>scoreboard</c>, <c>scoreboard_team</c>,
    /// <c>chat</c>, <c>chat_open</c>, <c>revive</c>, <c>downed</c>, <c>controls</c>, <c>teammenu</c>, <c>buymenu</c>,
    /// <c>mapvote</c>, <c>match</c> or <c>all</c>. Set with <c>-runat</c> while a lockstep capture runs, so one run takes a
    /// still of each.
    /// </remarks>
    public static readonly StringCVar OverlayPreview = CVar.Text(
        "r_hud_overlay_preview",
        string.Empty,
        CVarOptions.Developer | CVarOptions.Hidden,
        "Lay a session overlay over play with made-up players, to look at: scoreboard, scoreboard_team, chat, chat_open, revive, downed, controls, teammenu, buymenu, mapvote, match, missionscore (a completed mission's rank screen), missionscore_coop (a co-op squad's), replay (the replay viewer's bar), replay_parted (one that parted from its recording), race (a race's timer and splits), prompts, door, lock, ladder, fight, garrote or all.");

    /// <summary>The registry the renderer's own settings describe themselves to.</summary>
    private static ExperiencePresetRegistry Experience => ExperiencePresetRegistry.Default;
    private static GraphicsPresetRegistry Presets => GraphicsPresetRegistry.Default;
}
