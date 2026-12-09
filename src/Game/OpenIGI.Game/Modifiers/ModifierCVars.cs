using OpenIGI.Core.Configuration;
using OpenIGI.Core.Titles;

namespace OpenIGI.Game.Modifiers;

/// <summary>How the player's starting kit is chosen.</summary>
public enum LoadoutRandomizer
{
    /// <summary>The kit the mission declares.</summary>
    Off,

    /// <summary>A seeded kit drawn from a balanced pool: a sidearm, a long gun and a mission's tools kept.</summary>
    Random,

    /// <summary>Only a sidearm, a knife and the mission's tools: everything else is taken from the level.</summary>
    Scavenger,
}

/// <summary>What ends a mission early, on top of what the mission itself fails on.</summary>
public enum FailRule
{
    /// <summary>Only the mission's own failures.</summary>
    Off,

    /// <summary>An alarm raised anywhere fails the mission.</summary>
    Alarm,

    /// <summary>Being seen by a guard or a camera fails the mission.</summary>
    Spotted,
}

/// <summary>How much ammunition the level hands out.</summary>
public enum AmmoSupply
{
    /// <summary>What the mission declares.</summary>
    Normal,

    /// <summary>Three quarters of every starting block and box.</summary>
    Lean,

    /// <summary>Half of every starting block and box.</summary>
    Scarce,

    /// <summary>A quarter of every starting block and box.</summary>
    Starved,
}

/// <summary>How far a stepped modifier goes: off, or one or two steps of its own size.</summary>
public enum RuleStep
{
    /// <summary>The game's own.</summary>
    Off,

    /// <summary>One step.</summary>
    One,

    /// <summary>Two steps.</summary>
    Two,
}

/// <summary>What a guard's dropped gun holds, against the full magazine the game gives it.</summary>
public enum DropSupply
{
    /// <summary>A full magazine, as the game drops it.</summary>
    Normal,

    /// <summary>Half a magazine.</summary>
    Half,

    /// <summary>Nothing in it.</summary>
    Empty,

    /// <summary>A quarter more than a magazine.</summary>
    Extra,

    /// <summary>Half as much again as a magazine.</summary>
    Plenty,
}

/// <summary>
/// The mission modifiers: optional rules a player picks before a mission, each off by default and none of them the
/// original's.
/// </summary>
/// <remarks>
/// <para>
/// Nothing here is archived: every launch starts with the mission as it ships. The setup page, the share code and the
/// command line (<c>+g_mut_seed 1234</c>, <c>-modifiers &lt;code&gt;</c>) set them before a run's first tick. Read them
/// through <see cref="MissionModifiers.Current"/> rather than one by one.
/// </para>
/// <para>
/// Every one that changes what the level does is flagged <see cref="CVarOptions.Simulation"/>: a replay records it, the
/// checker plays the run again under it, and the run's rules (<see cref="Replays.Ruleset"/>) are told apart by it, so a
/// modified run is ranked on a board of its own instead of against the unmodified game. The two that only change what is
/// drawn -- the HUD and the slow motion -- are not, and earn nothing on the score.
/// </para>
/// <para>
/// Modifiers built only for Project I.G.I.'s levels are scoped to it (<see cref="CVarScope.ReadIn"/>), so a run of another
/// game is not held to them and its page does not offer them.
/// </para>
/// </remarks>
[CVarContainer]
public static class ModifierCVars
{
    private const CVarOptions Rule = CVarOptions.Simulation;

    /// <summary>The seed every randomizer draws from; nought draws the same as any other seed.</summary>
    public static readonly NumericCVar<int> Seed = CVar.Int(
        "g_mut_seed", 0, 0, int.MaxValue, Rule,
        "The seed the mission modifiers' randomizers draw from.");

    /// <summary>
    /// The day whose challenge the run is played as, <c>yyyyMMdd</c>; nought for none. Set beside the day's modifiers
    /// (<see cref="DailyChallenge"/>), it ranks the run on that day's board rather than a custom set's.
    /// </summary>
    public static readonly NumericCVar<int> Daily = CVar.Int(
        "g_mut_daily", 0, 0, 99991231, Rule,
        "The day whose challenge is played, as yyyyMMdd; 0 for none.");

    /// <summary>Hands each guard another gun of its own kind.</summary>
    public static readonly BoolCVar GuardWeapons = CVar.Bool(
        "g_mut_guard_weapons", false, Rule,
        "Randomize the guards' guns, each within its kind (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Trades the posts of guards who walk the same graph.</summary>
    public static readonly BoolCVar GuardPosts = CVar.Bool(
        "g_mut_guard_posts", false, Rule,
        "Shuffle where the guards start, among guards on the same graph (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Chooses the player's starting kit.</summary>
    public static readonly EnumCVar<LoadoutRandomizer> Loadout = CVar.Choice(
        "g_mut_loadout", LoadoutRandomizer.Off, Rule,
        "The player's starting kit: off, random or scavenger (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Trades the places of the level's gun, medipack and ammunition pickups among their own kind.</summary>
    public static readonly BoolCVar Pickups = CVar.Bool(
        "g_mut_pickups", false, Rule,
        "Shuffle where the level's guns and ammunition lie (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Any hit that would hurt the player kills him.</summary>
    public static readonly BoolCVar OneHit = CVar.Bool(
        "g_mut_one_hit", false, Rule,
        "Any damage kills the player (modifier).");

    /// <summary>Medipacks heal nothing, and none is handed out.</summary>
    public static readonly BoolCVar NoMedipacks = CVar.Bool(
        "g_mut_no_medipacks", false, Rule,
        "No medipacks: none carried, none found (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Scales the ammunition the level hands out.</summary>
    public static readonly EnumCVar<AmmoSupply> Ammo = CVar.Choice(
        "g_mut_ammo", AmmoSupply.Normal, Rule,
        "The ammunition the mission hands out: normal, lean, scarce or starved (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>What fails the mission on top of its own rules.</summary>
    public static readonly EnumCVar<FailRule> FailOn = CVar.Choice(
        "g_mut_fail_on", FailRule.Off, Rule,
        "Fail the mission when an alarm is raised or when the player is spotted (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Guards fight from the hard column, sharper still.</summary>
    public static readonly BoolCVar SharpGuards = CVar.Bool(
        "g_mut_sharp_guards", false, Rule,
        "Guards aim and react as on hard, and better (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Scales how much a guard takes to bring down.</summary>
    public static readonly NumericCVar<float> GuardHealth = CVar.Float(
        "g_mut_guard_health", 1f, 0.25f, 4f, Rule,
        "Guard toughness multiplier (modifier). 1 is the mission's own.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Firing takes nothing from the magazine.</summary>
    public static readonly BoolCVar InfiniteAmmo = CVar.Bool(
        "g_mut_infinite_ammo", false, Rule,
        "Infinite ammunition (modifier).");

    /// <summary>Scales the pull of gravity on the player.</summary>
    public static readonly NumericCVar<float> Gravity = CVar.Float(
        "g_mut_gravity", 1f, 0.25f, 1f, Rule,
        "Gravity on the player (modifier). 1 is the game's own.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Scales how fast the player moves.</summary>
    public static readonly NumericCVar<float> Speed = CVar.Float(
        "g_mut_speed", 1f, 1f, 2f, Rule,
        "Player movement speed multiplier (modifier). 1 is the game's own.");

    /// <summary>The player's rounds burst where they land.</summary>
    public static readonly BoolCVar ExplosiveRounds = CVar.Bool(
        "g_mut_explosive_rounds", false, Rule,
        "The player's rounds explode where they land (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>The HUD is not drawn. Not a rule of the simulation: nothing it does changes.</summary>
    public static readonly BoolCVar NoHud = CVar.Bool(
        "g_mut_no_hud", false, CVarOptions.None,
        "Hide the HUD for the mission (modifier).");

    /// <summary>A headshot slows the clock for a moment. Not a rule of the simulation: only how fast its ticks come.</summary>
    public static readonly BoolCVar HeadshotSlowMotion = CVar.Bool(
        "g_mut_headshot_slowmo", false, CVarOptions.None,
        "A headshot slows time for a moment, in single player (modifier).");

    /// <summary>The player's maximum health, cut by fifteen per cent a step.</summary>
    public static readonly EnumCVar<RuleStep> Frailty = CVar.Choice(
        "g_mut_frailty", RuleStep.Off, Rule,
        "Cut the player's maximum health by 15% a step (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>The damage the player takes, raised by fifteen per cent a step.</summary>
    public static readonly EnumCVar<RuleStep> DamageTaken = CVar.Choice(
        "g_mut_damage_taken", RuleStep.Off, Rule,
        "Raise the damage the player takes by 15% a step (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>How far the guards hear the player's shots, raised by a fifth a step.</summary>
    public static readonly EnumCVar<RuleStep> GuardHearing = CVar.Choice(
        "g_mut_guard_hearing", RuleStep.Off, Rule,
        "Guards hear the player's shots 20% further a step (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>The mission fails once it has run half as long again as its top rank's time.</summary>
    public static readonly BoolCVar TimeLimit = CVar.Bool(
        "g_mut_time_limit", false, Rule,
        "Fail the mission past one and a half times its top rank's time (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>What a dead guard's gun holds.</summary>
    public static readonly EnumCVar<DropSupply> Drops = CVar.Choice(
        "g_mut_drops", DropSupply.Normal, Rule,
        "What a dead guard's gun holds: normal, half, empty, extra or plenty (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Guard generators: a guard more a step, and their dead replaced a fifth sooner.</summary>
    public static readonly EnumCVar<RuleStep> Waves = CVar.Choice(
        "g_mut_waves", RuleStep.Off, Rule,
        "Guard generators send one more guard a step, and replace the dead 20% sooner (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>The player's health comes back slowly once unhurt for a while: one per cent every two seconds a step.</summary>
    public static readonly EnumCVar<RuleStep> Regeneration = CVar.Choice(
        "g_mut_regen", RuleStep.Off, Rule,
        "Heal 1% every two seconds a step, after five seconds unhurt (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>The player's recoil and spread, cut by fifteen per cent a step.</summary>
    public static readonly EnumCVar<RuleStep> SteadyAim = CVar.Choice(
        "g_mut_steady_aim", RuleStep.Off, Rule,
        "Cut the player's recoil and spread by 15% a step (modifier).").ReadIn(GameTitle.Igi1.Id);

    /// <summary>The points headshots and silent kills earn, raised by a fifth a step.</summary>
    public static readonly EnumCVar<RuleStep> Bounty = CVar.Choice(
        "g_mut_bounty", RuleStep.Off, Rule,
        "Headshots and silent kills earn 20% more points a step (modifier).").ReadIn(GameTitle.Igi1.Id);
}
