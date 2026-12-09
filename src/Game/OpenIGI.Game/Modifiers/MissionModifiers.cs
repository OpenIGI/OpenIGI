namespace OpenIGI.Game.Modifiers;

/// <summary>The mission modifiers in force, as one immutable value.</summary>
/// <remarks>
/// <see cref="None"/> is the mission as it ships; every member's default is the unmodified game's. Built from the variables
/// by <see cref="Current"/>, or by hand for a test or a preset.
/// </remarks>
public sealed record MissionModifiers
{
    /// <summary>Gets the set with nothing changed.</summary>
    public static MissionModifiers None { get; } = new();

    /// <summary>Gets the seed the randomizers draw from.</summary>
    public int Seed { get; init; }

    /// <summary>Gets a value indicating whether each guard carries another gun of its kind.</summary>
    public bool GuardWeapons { get; init; }

    /// <summary>Gets a value indicating whether guards on one graph trade their posts.</summary>
    public bool GuardPosts { get; init; }

    /// <summary>Gets how the player's starting kit is chosen.</summary>
    public LoadoutRandomizer Loadout { get; init; }

    /// <summary>Gets a value indicating whether the level's pickups trade places among their kind.</summary>
    public bool Pickups { get; init; }

    /// <summary>Gets a value indicating whether any damage kills the player.</summary>
    public bool OneHit { get; init; }

    /// <summary>Gets a value indicating whether medipacks are taken out of the mission.</summary>
    public bool NoMedipacks { get; init; }

    /// <summary>Gets how much ammunition the level hands out.</summary>
    public AmmoSupply Ammo { get; init; }

    /// <summary>Gets what fails the mission on top of its own rules.</summary>
    public FailRule FailOn { get; init; }

    /// <summary>Gets a value indicating whether guards fight sharper than on hard.</summary>
    public bool SharpGuards { get; init; }

    /// <summary>Gets the multiplier on how much a guard takes to bring down.</summary>
    public float GuardHealth { get; init; } = 1f;

    /// <summary>Gets a value indicating whether firing takes nothing.</summary>
    public bool InfiniteAmmo { get; init; }

    /// <summary>Gets the multiplier on gravity's pull on the player.</summary>
    public float Gravity { get; init; } = 1f;

    /// <summary>Gets the multiplier on the player's movement.</summary>
    public float Speed { get; init; } = 1f;

    /// <summary>Gets a value indicating whether the player's rounds burst where they land.</summary>
    public bool ExplosiveRounds { get; init; }

    /// <summary>Gets a value indicating whether the HUD is hidden.</summary>
    public bool NoHud { get; init; }

    /// <summary>Gets a value indicating whether a headshot slows time for a moment.</summary>
    public bool HeadshotSlowMotion { get; init; }

    /// <summary>Gets a value indicating whether the mission fails past one and a half times its top rank's time.</summary>
    public bool TimeLimit { get; init; }

    /// <summary>Gets how many steps the player's maximum health is cut by.</summary>
    public RuleStep Frailty { get; init; }

    /// <summary>Gets how many steps the player takes more damage by.</summary>
    public RuleStep DamageTaken { get; init; }

    /// <summary>Gets how many steps the guards hear shots further by.</summary>
    public RuleStep GuardHearing { get; init; }

    /// <summary>Gets what a dead guard's gun holds.</summary>
    public DropSupply Drops { get; init; }

    /// <summary>Gets how many steps guard generators send more by.</summary>
    public RuleStep Waves { get; init; }

    /// <summary>Gets how many steps the player's health comes back by.</summary>
    public RuleStep Regeneration { get; init; }

    /// <summary>Gets how many steps the player's aim is steadier by.</summary>
    public RuleStep SteadyAim { get; init; }

    /// <summary>Gets how many steps headshots and silent kills earn more by.</summary>
    public RuleStep Bounty { get; init; }

    /// <summary>Gets the modifiers the variables ask for.</summary>
    public static MissionModifiers Current => new()
    {
        Seed = ModifierCVars.Seed.Value,
        GuardWeapons = ModifierCVars.GuardWeapons.Value,
        GuardPosts = ModifierCVars.GuardPosts.Value,
        Loadout = ModifierCVars.Loadout.Value,
        Pickups = ModifierCVars.Pickups.Value,
        OneHit = ModifierCVars.OneHit.Value,
        NoMedipacks = ModifierCVars.NoMedipacks.Value,
        Ammo = ModifierCVars.Ammo.Value,
        FailOn = ModifierCVars.FailOn.Value,
        SharpGuards = ModifierCVars.SharpGuards.Value,
        GuardHealth = ModifierCVars.GuardHealth.Value,
        InfiniteAmmo = ModifierCVars.InfiniteAmmo.Value,
        Gravity = ModifierCVars.Gravity.Value,
        Speed = ModifierCVars.Speed.Value,
        ExplosiveRounds = ModifierCVars.ExplosiveRounds.Value,
        NoHud = ModifierCVars.NoHud.Value,
        HeadshotSlowMotion = ModifierCVars.HeadshotSlowMotion.Value,
        TimeLimit = ModifierCVars.TimeLimit.Value,
        Frailty = ModifierCVars.Frailty.Value,
        DamageTaken = ModifierCVars.DamageTaken.Value,
        GuardHearing = ModifierCVars.GuardHearing.Value,
        Drops = ModifierCVars.Drops.Value,
        Waves = ModifierCVars.Waves.Value,
        Regeneration = ModifierCVars.Regeneration.Value,
        SteadyAim = ModifierCVars.SteadyAim.Value,
        Bounty = ModifierCVars.Bounty.Value,
    };

    /// <summary>Puts this set in the variables, for the next run to read: what the setup page, a share code and a session do.</summary>
    /// <remarks>Set before a run's first tick, so its replay records them as the rules it began under.</remarks>
    /// <remarks>A set applied is the player's own: it is no day's challenge (<see cref="ModifierCVars.Daily"/>) until one says so.</remarks>
    public void Apply()
    {
        ModifierCVars.Daily.Value = 0;
        ModifierCVars.Seed.Value = Seed;
        ModifierCVars.GuardWeapons.Value = GuardWeapons;
        ModifierCVars.GuardPosts.Value = GuardPosts;
        ModifierCVars.Loadout.Value = Loadout;
        ModifierCVars.Pickups.Value = Pickups;
        ModifierCVars.OneHit.Value = OneHit;
        ModifierCVars.NoMedipacks.Value = NoMedipacks;
        ModifierCVars.Ammo.Value = Ammo;
        ModifierCVars.FailOn.Value = FailOn;
        ModifierCVars.SharpGuards.Value = SharpGuards;
        ModifierCVars.GuardHealth.Value = GuardHealth;
        ModifierCVars.InfiniteAmmo.Value = InfiniteAmmo;
        ModifierCVars.Gravity.Value = Gravity;
        ModifierCVars.Speed.Value = Speed;
        ModifierCVars.ExplosiveRounds.Value = ExplosiveRounds;
        ModifierCVars.NoHud.Value = NoHud;
        ModifierCVars.HeadshotSlowMotion.Value = HeadshotSlowMotion;
        ModifierCVars.TimeLimit.Value = TimeLimit;
        ModifierCVars.Frailty.Value = Frailty;
        ModifierCVars.DamageTaken.Value = DamageTaken;
        ModifierCVars.GuardHearing.Value = GuardHearing;
        ModifierCVars.Drops.Value = Drops;
        ModifierCVars.Waves.Value = Waves;
        ModifierCVars.Regeneration.Value = Regeneration;
        ModifierCVars.SteadyAim.Value = SteadyAim;
        ModifierCVars.Bounty.Value = Bounty;
    }

    /// <summary>The set as console statements' names and values, every modifier's, in the catalog's order with the seed first.</summary>
    /// <returns>Each variable and the text that sets it: what the command line and a co-op session hand on.</returns>
    public IReadOnlyList<(string Name, string Value)> Settings()
    {
        static string Switch(bool on) => on ? "1" : "0";
        static string Number(float value) => value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static string Choice<TEnum>(TEnum value)
            where TEnum : struct, Enum => value.ToString().ToLowerInvariant();
        return
        [
            (ModifierCVars.Seed.Name, Seed.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            (ModifierCVars.GuardWeapons.Name, Switch(GuardWeapons)),
            (ModifierCVars.GuardPosts.Name, Switch(GuardPosts)),
            (ModifierCVars.Loadout.Name, Choice(Loadout)),
            (ModifierCVars.Pickups.Name, Switch(Pickups)),
            (ModifierCVars.OneHit.Name, Switch(OneHit)),
            (ModifierCVars.NoMedipacks.Name, Switch(NoMedipacks)),
            (ModifierCVars.Ammo.Name, Choice(Ammo)),
            (ModifierCVars.FailOn.Name, Choice(FailOn)),
            (ModifierCVars.SharpGuards.Name, Switch(SharpGuards)),
            (ModifierCVars.GuardHealth.Name, Number(GuardHealth)),
            (ModifierCVars.InfiniteAmmo.Name, Switch(InfiniteAmmo)),
            (ModifierCVars.Gravity.Name, Number(Gravity)),
            (ModifierCVars.Speed.Name, Number(Speed)),
            (ModifierCVars.ExplosiveRounds.Name, Switch(ExplosiveRounds)),
            (ModifierCVars.NoHud.Name, Switch(NoHud)),
            (ModifierCVars.HeadshotSlowMotion.Name, Switch(HeadshotSlowMotion)),
            (ModifierCVars.TimeLimit.Name, Switch(TimeLimit)),
            (ModifierCVars.Frailty.Name, Choice(Frailty)),
            (ModifierCVars.DamageTaken.Name, Choice(DamageTaken)),
            (ModifierCVars.GuardHearing.Name, Choice(GuardHearing)),
            (ModifierCVars.Drops.Name, Choice(Drops)),
            (ModifierCVars.Waves.Name, Choice(Waves)),
            (ModifierCVars.Regeneration.Name, Choice(Regeneration)),
            (ModifierCVars.SteadyAim.Name, Choice(SteadyAim)),
            (ModifierCVars.Bounty.Name, Choice(Bounty)),
        ];
    }

    /// <summary>Whether a setting is one of the modifiers'.</summary>
    /// <param name="name">The setting's name.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsModifier(string name) =>
        name is not null && name.StartsWith("g_mut_", StringComparison.Ordinal);

    /// <summary>Reads a set back from settings as a replay's header or <see cref="Settings"/> gives them; others are passed over.</summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The set; a modifier not among them is off.</returns>
    public static MissionModifiers FromSettings(IEnumerable<(string Name, string Value)> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        MissionModifiers set = None;
        foreach ((string name, string value) in settings)
        {
            set = name switch
            {
                "g_mut_seed" => set with { Seed = Whole(value) },
                "g_mut_guard_weapons" => set with { GuardWeapons = On(value) },
                "g_mut_guard_posts" => set with { GuardPosts = On(value) },
                "g_mut_loadout" => set with { Loadout = Choice<LoadoutRandomizer>(value) },
                "g_mut_pickups" => set with { Pickups = On(value) },
                "g_mut_one_hit" => set with { OneHit = On(value) },
                "g_mut_no_medipacks" => set with { NoMedipacks = On(value) },
                "g_mut_ammo" => set with { Ammo = Choice<AmmoSupply>(value) },
                "g_mut_fail_on" => set with { FailOn = Choice<FailRule>(value) },
                "g_mut_sharp_guards" => set with { SharpGuards = On(value) },
                "g_mut_guard_health" => set with { GuardHealth = Real(value, 1f) },
                "g_mut_infinite_ammo" => set with { InfiniteAmmo = On(value) },
                "g_mut_gravity" => set with { Gravity = Real(value, 1f) },
                "g_mut_speed" => set with { Speed = Real(value, 1f) },
                "g_mut_explosive_rounds" => set with { ExplosiveRounds = On(value) },
                "g_mut_no_hud" => set with { NoHud = On(value) },
                "g_mut_headshot_slowmo" => set with { HeadshotSlowMotion = On(value) },
                "g_mut_time_limit" => set with { TimeLimit = On(value) },
                "g_mut_frailty" => set with { Frailty = Choice<RuleStep>(value) },
                "g_mut_damage_taken" => set with { DamageTaken = Choice<RuleStep>(value) },
                "g_mut_guard_hearing" => set with { GuardHearing = Choice<RuleStep>(value) },
                "g_mut_drops" => set with { Drops = Choice<DropSupply>(value) },
                "g_mut_waves" => set with { Waves = Choice<RuleStep>(value) },
                "g_mut_regen" => set with { Regeneration = Choice<RuleStep>(value) },
                "g_mut_steady_aim" => set with { SteadyAim = Choice<RuleStep>(value) },
                "g_mut_bounty" => set with { Bounty = Choice<RuleStep>(value) },
                _ => set,
            };
        }

        return set;

        static bool On(string text) => text.Trim() is "1" || string.Equals(text.Trim(), "true", StringComparison.OrdinalIgnoreCase);
        static int Whole(string text) =>
            int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int n) ? Math.Max(0, n) : 0;
        static float Real(string text, float fallback) =>
            float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : fallback;
        static TEnum Choice<TEnum>(string text)
            where TEnum : struct, Enum => Enum.TryParse(text, ignoreCase: true, out TEnum value) ? value : default;
    }

    /// <summary>Gets a value indicating whether anything is changed at all.</summary>
    public bool Any => this != None with { Seed = Seed };

    /// <summary>Gets a value indicating whether any randomizer reads the seed.</summary>
    public bool Randomizes => GuardWeapons || GuardPosts || Loadout != LoadoutRandomizer.Off || Pickups;

    /// <summary>Gets a value indicating whether any is built into the level as it comes up -- its tree rewritten, its kit and
    /// pickups changed, its guards' combat rows chosen -- so a level built without them, the menu's backdrop, cannot stand in
    /// for it.</summary>
    public bool RewritesLevel =>
        Randomizes || NoMedipacks || Ammo != AmmoSupply.Normal || SharpGuards
        || Frailty != RuleStep.Off || DamageTaken != RuleStep.Off || Waves != RuleStep.Off;

    /// <summary>Gets the multiplier on the ammunition the level hands out.</summary>
    public float AmmoScale => Ammo switch
    {
        AmmoSupply.Lean => 0.75f,
        AmmoSupply.Scarce => 0.5f,
        AmmoSupply.Starved => 0.25f,
        _ => 1f,
    };

    /// <summary>Gets the multiplier on the player's maximum health: fifteen per cent less a step of frailty.</summary>
    public float MaxHealthScale => 1f - (0.15f * (int)Frailty);

    /// <summary>Gets the multiplier on the damage the player takes: fifteen per cent more a step.</summary>
    public float DamageTakenScale => 1f + (0.15f * (int)DamageTaken);

    /// <summary>Gets the multiplier on how far the guards hear the player's shots: a fifth further a step.</summary>
    public float HearingScale => 1f + (0.2f * (int)GuardHearing);

    /// <summary>Gets the multiplier on the magazine a dead guard's gun holds.</summary>
    public float DropScale => Drops switch
    {
        DropSupply.Half => 0.5f,
        DropSupply.Empty => 0f,
        DropSupply.Extra => 1.25f,
        DropSupply.Plenty => 1.5f,
        _ => 1f,
    };

    /// <summary>Gets the share of the player's maximum health that comes back every two seconds once unhurt for five.</summary>
    public float RegenerationShare => 0.01f * (int)Regeneration;

    /// <summary>Gets the multiplier on the player's recoil and spread: fifteen per cent less a step.</summary>
    public float AimScale => 1f - (0.15f * (int)SteadyAim);

    /// <summary>Gets the multiplier on the points headshots and silent kills earn: a fifth more a step.</summary>
    public float BountyScale => 1f + (0.2f * (int)Bounty);
}
