using OpenIGI.Game.Hardcore;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>
/// A hardcore run's kit as a Project I.G.I. mission hands it out: what the run carries in, and of the mission's own kit only the
/// tools its objectives are built on, where the run lacks them -- no gun or round besides.
/// </summary>
/// <remarks>
/// A tool is binoculars, the knife, the C4 charges or the laser designator. One the run already carries is not handed out again;
/// the charges and the designator's rounds are topped up to what the mission hands out, so a run that spent its charges in one
/// mission can still blow the next one's target.
/// </remarks>
public static class Igi1HardcoreKit
{
    /// <summary>The mission tools a hardcore run is handed where it lacks them, by script id.</summary>
    public static IReadOnlySet<string> Tools { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "WEAPON_ID_BINOCULARS",
        "WEAPON_ID_KNIFE",
        "WEAPON_ID_C4BOMB",
        "WEAPON_ID_LASERDESIGNATOR",
    };

    /// <summary>The kit a mission of a hardcore run starts with: the run's, and the mission's tools it lacks.</summary>
    /// <param name="kit">What the run carries in.</param>
    /// <param name="declared">What the mission's level hands out.</param>
    /// <param name="roster">The weapon table.</param>
    /// <param name="ammunition">The ammunition table.</param>
    /// <returns>The guns and the loose rounds to arm the player with.</returns>
    public static (IReadOnlyList<CarriedGun> Guns, IReadOnlyList<CarriedAmmo> Ammunition) WithTools(
        CarriedKit kit,
        PlayerLoadout? declared,
        WeaponTypeRegistry roster,
        AmmoTypeRegistry ammunition)
    {
        ArgumentNullException.ThrowIfNull(kit);
        ArgumentNullException.ThrowIfNull(roster);
        ArgumentNullException.ThrowIfNull(ammunition);
        List<CarriedGun> guns = [.. kit.Guns];
        Dictionary<int, int> pool = kit.Ammunition.ToDictionary(static a => a.Ammo, static a => a.Count);
        foreach (LoadoutWeapon weapon in declared?.Weapons ?? [])
        {
            if (!Tools.Contains(weapon.WeaponId) || !roster.TryGetByScriptId(weapon.WeaponId, out WeaponType type))
            {
                continue;
            }

            if (!guns.Any(g => g.Weapon == type.WeaponId))
            {
                guns.Add(new CarriedGun(type.WeaponId, 0));
            }

            // The tool's own rounds (the charges), up to what the mission hands out.
            if (type.CalibreId >= 0 && ammunition.TryGetByCalibre(type.CalibreId, out AmmoType rounds)
                && declared!.Ammunition.FirstOrDefault(a => string.Equals(a.AmmoId, rounds.ScriptId, StringComparison.Ordinal)) is { Count: > 0 } handed)
            {
                pool[rounds.AmmoId] = Math.Max(pool.GetValueOrDefault(rounds.AmmoId), handed.Count);
            }
        }

        return (guns, [.. pool.OrderBy(static p => p.Key).Select(static p => new CarriedAmmo(p.Key, p.Value))]);
    }
}
