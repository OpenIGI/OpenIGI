using OpenIGI.Core.Configuration;

namespace OpenIGI.Rendering;

/// <summary>First-person weapon mesh selection, independent of texture and lighting presets.</summary>
public enum WeaponModelMode
{
    /// <summary>Follow the individual weapon switches.</summary>
    Auto,
    /// <summary>Use the original meshes for all weapons.</summary>
    Original,
    /// <summary>Use every available replacement.</summary>
    Hd,
}

/// <summary>Saved preferences for the first game's first-person models.</summary>
[CVarContainer]
public static class WeaponModelCVars
{
    /// <summary>Global override. Switching back to Auto restores the player's individual choices.</summary>
    public static readonly EnumCVar<WeaponModelMode> Mode = CVar.Choice(
        "r_weapon_models", WeaponModelMode.Auto, CVarOptions.Archive,
        "First-person weapon models. Auto follows each weapon switch. Original and HD override all switches.");

    private static readonly BoolCVar Glock = Switch("r_weapon_model_glock", "Glock");
    private static readonly BoolCVar Colt = Switch("r_weapon_model_colt", "Colt");
    private static readonly BoolCVar DesertEagle = Switch("r_weapon_model_deserteagle", "Desert Eagle");
    private static readonly BoolCVar Uzi = Switch("r_weapon_model_uzi", "Uzi");
    private static readonly BoolCVar DualUzis = Switch("r_weapon_model_uzix2", "Dual Uzis");
    private static readonly BoolCVar Mp5Sd = Switch("r_weapon_model_mp5sd", "MP5 SD");
    private static readonly BoolCVar Ak47 = Switch("r_weapon_model_ak47", "AK-47");
    private static readonly BoolCVar M16A2 = Switch("r_weapon_model_m16a2", "M16A2");
    private static readonly BoolCVar Dragunov = Switch("r_weapon_model_dragunov", "Dragunov");
    private static readonly BoolCVar Minimi = Switch("r_weapon_model_minimi", "Minimi");
    private static readonly BoolCVar Spas12 = Switch("r_weapon_model_spas12", "SPAS-12");
    private static readonly BoolCVar Jackhammer = Switch("r_weapon_model_jackhammer", "Jackhammer");
    private static readonly BoolCVar Rpg18 = Switch("r_weapon_model_rpg18", "RPG-18");
    private static readonly BoolCVar Knife = Switch("r_weapon_model_knife", "Knife");

    // Key by the view model the renderer loads. The two Uzi configurations have distinct meshes.
    private static readonly Dictionary<string, BoolCVar> Switches = new(StringComparer.OrdinalIgnoreCase)
    {
        ["117_01_1"] = Glock,
        ["101_01_1"] = Colt,
        ["106_01_1"] = DesertEagle,
        ["111_01_1"] = Uzi,
        ["111_04_1"] = DualUzis,
        ["103_01_1"] = Mp5Sd,
        ["100_01_1"] = Ak47,
        ["108_01_1"] = M16A2,
        ["105_01_1"] = Dragunov,
        ["107_01_1"] = Minimi,
        ["109_01_1"] = Spas12,
        ["125_01_1"] = Jackhammer,
        ["110_01_1"] = Rpg18,
        ["133_01_1"] = Knife,
    };

    private static BoolCVar Switch(string name, string weapon) =>
        CVar.Bool(name, true, CVarOptions.Archive, $"Use the HD {weapon} model in Auto mode when available.");

    /// <summary>Whether to try the replacement. Unlisted models retain automatic pack support.</summary>
    public static bool AllowsReplacement(string modelName) => Mode.Value switch
    {
        WeaponModelMode.Original => false,
        WeaponModelMode.Hd => true,
        _ => !Switches.TryGetValue(modelName, out BoolCVar? enabled) || enabled.Value,
    };
}
