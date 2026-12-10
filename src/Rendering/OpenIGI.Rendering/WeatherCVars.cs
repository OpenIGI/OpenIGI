using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;

namespace OpenIGI.Rendering;

/// <summary>The renderer's console variables for the weather: the authored particle weather and the remastered storm.</summary>
/// <remarks>One of the renderer's variable containers; <see cref="FrameCVars"/> says how they are reached.</remarks>
[CVarContainer]
public static class WeatherCVars
{
    /// <summary>Whether the authored level weather is rendered.</summary>
    public static readonly BoolCVar WeatherEnabled = CVar.Bool(
        "r_weather_enabled",
        true,
        CVarOptions.Archive,
        "Enable the level's rain or snow particle weather.");

    /// <summary>Which particle weather style is rendered when weather is enabled.</summary>
    public static readonly EnumCVar<WeatherKind> WeatherStyle = CVar.Choice(
        "r_weather_kind",
        global::OpenIGI.Rendering.WeatherKind.Rain,
        CVarOptions.Archive,
        "Choose rain or snow for the active level weather descriptor.");

    /// <summary>Multiplier applied to the authored weather particle fall speed.</summary>
    public static readonly NumericCVar<float> WeatherSpeed = CVar.Float(
        "r_weather_speed",
        1f,
        0f,
        2f,
        CVarOptions.Archive,
        "Weather particle speed multiplier: 0 stops falling, 1 is the tuned speed, 2 is twice as fast.");

    /// <summary>Whether weather falls in levels the retail data never gave any.</summary>
    /// <remarks>
    /// Only three of the retail missions author a <c>RainEffect</c> task, so without this the weather
    /// can only ever be looked at in those three -- which is not enough to tune it, and not enough to
    /// find the places it goes wrong. Forcing it ignores the level's own answer and uses
    /// <see cref="WeatherStyle"/> everywhere; the level's authored fall band is replaced by the
    /// renderer's own defaults, since a level with no rain task has no band to read.
    /// </remarks>
    public static readonly BoolCVar WeatherForce = CVar.Bool(
        "r_weather_force",
        false,
        CVarOptions.Archive,
        "Make r_weather_kind fall in every level, not only the ones the retail data gives weather.");

    /// <summary>Whether the remastered storm replaces the original's rain band.</summary>
    /// <remarks>
    /// <para>
    /// Off under <c>vanilla</c>, because the original's rain is a fixed band of thin vertical streaks
    /// and that is what vanilla means here. Everywhere above it the storm is a real particle system:
    /// drops blown by a gusting wind, leaning the way they travel, sheltered by roofs and answered by
    /// splashes on the ground.
    /// </para>
    /// <para>
    /// The two never draw together. Rain that is drawn twice does not read as heavier rain, it reads
    /// as rain with a second, wrong-looking layer behind it.
    /// </para>
    /// </remarks>
    public static readonly BoolCVar Storm = Experience.Define(
        CVar.Bool(
            "r_storm",
            true,
            CVarOptions.Archive,
            "Use the remastered particle storm instead of the original's rain band."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>Whether the storm wets the ground it falls on.</summary>
    /// <remarks>
    /// <para>
    /// Separate from <see cref="Storm"/> because it is a different renderer doing different work: the
    /// storm is particles in the forward pass, and this is every surface in the frame being shaded as
    /// wet — darker, glossier, and holding standing water wherever the ground is level and low. That is
    /// deferred work, so it needs the deferred path and it costs what a handful of extra instructions
    /// per shaded pixel costs.
    /// </para>
    /// <para>
    /// It is what the rain is <em>for</em>, visually. Drops falling past a bone-dry road read as an
    /// effect laid over the level; the same drops over ground that darkens, pools and throws the sky
    /// back up at the camera read as weather the level is in.
    /// </para>
    /// </remarks>
    public static readonly BoolCVar Wetness = Presets.Define(
        CVar.Bool(
            "r_wetness",
            true,
            CVarOptions.Archive,
            "Wet the ground while it rains: darker surfaces, standing water and rain ripples."),
        vanilla: "0",
        enhanced: "0",
        high: "1",
        ultra: "1");

    /// <summary>Multiplier on the storm's drop density, from a drizzle to a downpour.</summary>
    public static readonly NumericCVar<float> StormIntensity = CVar.Float(
        "r_storm_intensity",
        1f,
        0f,
        1f,
        CVarOptions.Archive,
        "How much of the storm's tuned drop rate falls: 0 is dry, 1 is the full rate.");

    /// <summary>Whether the remastered blizzard replaces the original's snowfall.</summary>
    /// <remarks>
    /// Off under <c>vanilla</c>, as <see cref="Storm"/> is, because the original's snow is a fixed box of
    /// slow flakes and that is what vanilla means. Above it the level's snow is a blizzard: flakes driven
    /// by a gusting gale, swirling, streaming off the ground and closing the air in. The level still
    /// decides whether it snows at all; this decides only which renderer draws it.
    /// </remarks>
    public static readonly BoolCVar Blizzard = Experience.Define(
        CVar.Bool(
            "r_blizzard",
            true,
            CVarOptions.Archive,
            "Use the remastered blizzard instead of the original's snowfall."),
        vanilla: "0",
        enhanced: "1");

    /// <summary>How hard it snows, from light snow to a full blizzard.</summary>
    /// <remarks>
    /// One dial for everything a blizzard is: the snowfall, the gale, the spindrift and the whiteout all
    /// follow it along their own curves (see <see cref="BlizzardSettings.Curve"/>), so a half is a steady
    /// snow in a breeze and only the top of the range is a storm.
    /// </remarks>
    public static readonly NumericCVar<float> BlizzardIntensity = CVar.Float(
        "r_blizzard_intensity",
        0.8f,
        0f,
        1f,
        CVarOptions.Archive,
        "How hard it snows: 0 is still air, 0.5 a steady snow, 1 a full blizzard.");

    /// <summary>Multiplier on the blizzard's wind.</summary>
    public static readonly NumericCVar<float> BlizzardWind = CVar.Float(
        "r_blizzard_wind",
        1f,
        0f,
        2f,
        CVarOptions.Archive,
        "Blizzard wind multiplier: 0 lets the snow fall straight, 1 is the tuned gale, 2 twice as hard.");

    /// <summary>How much the blowing snow thickens the air.</summary>
    public static readonly NumericCVar<float> BlizzardFog = CVar.Float(
        "r_blizzard_fog",
        1f,
        0f,
        1f,
        CVarOptions.Archive,
        "How far a blizzard closes the air in: 0 leaves the level's own fog, 1 is a whiteout at full intensity.");

    /// <summary>The radius of the dense close snow around the eye, in metres.</summary>
    /// <remarks>
    /// The flakes near enough to be seen as flakes -- lit, tumbling, a centimetre across -- are kept to a short
    /// column that travels with the eye, at a density no level-wide fall could afford, and killed the moment they
    /// leave it. Further out the snow is smaller sprites, and beyond those, the fog.
    /// </remarks>
    public static readonly NumericCVar<float> BlizzardRadius = CVar.Float(
        "r_blizzard_radius",
        2.5f,
        1f,
        6f,
        CVarOptions.Archive,
        "Radius of the dense close snow around the player, in metres.");

    /// <summary>Multiplier on how hard the eddies swirl the snow.</summary>
    public static readonly NumericCVar<float> BlizzardTurbulence = CVar.Float(
        "r_blizzard_turbulence",
        1f,
        0f,
        2f,
        CVarOptions.Archive,
        "How hard the air swirls the snow: 0 is laminar, 1 the tuned eddies, 2 twice as hard.");

    /// <summary>Whether snow settles on the world while it snows.</summary>
    /// <remarks>
    /// The snow counterpart of <see cref="Wetness"/>: every surface the sky reaches whitens as the snow
    /// builds, level ground first and steep faces never, and in a wind the faces turned into it as well. Deferred
    /// work, so it needs the deferred path; on from Enhanced, since it costs a few instructions a pixel and is
    /// half of what makes a blizzard read as weather rather than an effect.
    /// </remarks>
    public static readonly BoolCVar SnowCover = Presets.Define(
        CVar.Bool(
            "r_snow_cover",
            true,
            CVarOptions.Archive,
            "Let snow settle on the ground and on roofs while it snows."),
        vanilla: "0",
        enhanced: "1",
        high: "1",
        ultra: "1");

    /// <summary>Whether feet, bodies and wheels press tracks into the lying snow.</summary>
    /// <remarks>
    /// The tracks are a height map the lying snow is shaded through, wherever it lies: the view looks down into
    /// each print, its walls take the light and the sun throws a shadow into it, and there is no separate
    /// surface near the player whose edge could show. Prints stay where they were made, across the level, until
    /// the falling snow fills them in. Cheap -- a few small uploads a frame -- so on from Enhanced up.
    /// </remarks>
    public static readonly BoolCVar SnowDeform = Presets.Define(
        CVar.Bool(
            "r_snow_deform",
            true,
            CVarOptions.Archive,
            "Press footprints, body shapes and wheel ruts into the lying snow."),
        vanilla: "0",
        enhanced: "1",
        high: "1",
        ultra: "1");

    /// <summary>Whether the lying snow is built as a surface of its own.</summary>
    /// <remarks>
    /// Rings of tiles round the eye, finer near it, standing on everything open to the sky as deep as the snow lies
    /// and torn where the ground under it jumps: a boot sinks into it and leaves a hole as deep as the snow, a
    /// walker in deep snow ploughs a trench, and the wind lays low dunes across it. Off, the snow is shaded onto
    /// the ground and the prints are looked into rather than built. A few hundred thousand triangles near the eye
    /// and a little building each frame as the eye moves, so on from Enhanced up.
    /// </remarks>
    public static readonly BoolCVar SnowLayer = Presets.Define(
        CVar.Bool(
            "r_snow_layer",
            true,
            CVarOptions.Archive,
            "Build the lying snow as a surface of its own that prints sink into."),
        vanilla: "0",
        enhanced: "1",
        high: "1",
        ultra: "1");

    /// <summary>How brightly sunlit snow glimmers.</summary>
    /// <remarks>
    /// Single crystals catching the sun: sparse points that come and go as the eye moves. Subtle by design;
    /// off on Enhanced, where the temporal resolve that steadies them may be off too.
    /// </remarks>
    public static readonly NumericCVar<float> SnowGlimmer = Presets.Define(
        CVar.Float(
            "r_snow_glimmer",
            3f,
            0f,
            DeferredLightingParameters.MaximumSnowSparkle,
            CVarOptions.Archive,
            "How brightly sunlit snow glimmers: 0 is off."),
        vanilla: "0",
        enhanced: "0",
        high: "3",
        ultra: "3");

    /// <summary>How fast the snow builds under a full snowfall, in centimetres a minute.</summary>
    public static readonly NumericCVar<float> SnowCoverRate = CVar.Float(
        "r_snow_cover_rate",
        1.5f,
        0f,
        30f,
        CVarOptions.Archive,
        "How fast snow builds under a full snowfall, in centimetres a minute.");

    /// <summary>The deepest the snow builds to, in centimetres.</summary>
    public static readonly NumericCVar<float> SnowCoverMax = CVar.Float(
        "r_snow_cover_max",
        45f,
        0f,
        60f,
        CVarOptions.Archive,
        "The deepest snow builds to, in centimetres.");

    /// <summary>How deep the snow already lies when a snowing level begins, in centimetres.</summary>
    /// <remarks>
    /// A level forced to snow starts with it lying too: started bare, it took minutes before there was snow enough to
    /// walk prints into. Set it to nought to watch a level whiten from bare ground.
    /// </remarks>
    public static readonly NumericCVar<float> SnowCoverStart = CVar.Float(
        "r_snow_cover_start",
        30f,
        0f,
        60f,
        CVarOptions.Archive,
        "How deep the snow lies when a snowing level begins, in centimetres; nought starts it bare.");

    /// <summary>The registry the renderer's own settings describe themselves to.</summary>
    private static ExperiencePresetRegistry Experience => ExperiencePresetRegistry.Default;
    private static GraphicsPresetRegistry Presets => GraphicsPresetRegistry.Default;
}
