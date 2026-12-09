using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Igi1.Modifiers;

/// <summary>Rewrites the kit a Project I.G.I. mission starts its player with, as the mission modifiers ask.</summary>
/// <remarks>
/// <para>
/// Applied to the loadout the level declares wherever it is read -- the mission's own player, a co-op partner, a restock --
/// so every reader hands out the same kit. A pure function of the declared kit, the seed and the mission.
/// </para>
/// <para>
/// A random kit trades each sidearm for a sidearm and each long gun for a long gun, with four magazines of rounds for each new
/// gun; scavenger keeps one sidearm with three. The mission's tools -- binoculars, knife, explosives, grenades -- are kept
/// either way, because objectives are built on them. Scarce and starved ammunition scale every block of rounds; no medipacks
/// takes them out.
/// </para>
/// </remarks>
public static class Igi1LoadoutModifiers
{
    private const string Medipack = "WEAPON_ID_MEDIPACK";
    private const string MedipackAmmo = "AMMO_ID_MEDIPACK";

    // The long guns a random kit may hold: the guards' rifles and the scoped Dragunov.
    private static readonly string[] LongGuns = [.. Igi1LevelModifiers.Rifles, "WEAPON_ID_DRAGUNOV"];

    // What counts as a long gun to be traded: the pool and the other scoped rifles a mission hands out.
    private static readonly HashSet<string> Traded =
    [
        .. LongGuns, "WEAPON_ID_PSG1", "WEAPON_ID_PSG1SD", "WEAPON_ID_MP5", "WEAPON_ID_MAC10", "WEAPON_ID_UZIX2",
        "WEAPON_ID_TYPE64SMG", "WEAPON_ID_SMG2",
    ];

    /// <summary>Rewrites a declared kit.</summary>
    /// <param name="declared">What the level declares.</param>
    /// <param name="modifiers">The modifiers in force.</param>
    /// <param name="missionId">The mission.</param>
    /// <param name="roster">The weapon table, for each gun's calibre and magazine.</param>
    /// <param name="ammunition">The ammunition table.</param>
    /// <returns>The kit to hand out; <paramref name="declared"/> itself when nothing applies.</returns>
    public static PlayerLoadout Apply(
        PlayerLoadout declared,
        MissionModifiers modifiers,
        int missionId,
        WeaponTypeRegistry roster,
        AmmoTypeRegistry ammunition)
    {
        ArgumentNullException.ThrowIfNull(declared);
        ArgumentNullException.ThrowIfNull(modifiers);
        ArgumentNullException.ThrowIfNull(roster);
        ArgumentNullException.ThrowIfNull(ammunition);
        if (modifiers.Loadout == LoadoutRandomizer.Off && !modifiers.NoMedipacks && modifiers.Ammo == AmmoSupply.Normal)
        {
            return declared;
        }

        List<LoadoutWeapon> weapons = [.. declared.Weapons];
        List<LoadoutAmmo> rounds = [.. declared.Ammunition];
        if (modifiers.Loadout != LoadoutRandomizer.Off)
        {
            Rearm(weapons, rounds, modifiers, missionId, roster, ammunition);
        }

        if (modifiers.NoMedipacks)
        {
            weapons.RemoveAll(static w => string.Equals(w.WeaponId, Medipack, StringComparison.Ordinal));
            rounds.RemoveAll(static a => string.Equals(a.AmmoId, MedipackAmmo, StringComparison.Ordinal));
        }

        if (modifiers.AmmoScale < 1f)
        {
            for (int i = 0; i < rounds.Count; i++)
            {
                if (!string.Equals(rounds[i].AmmoId, MedipackAmmo, StringComparison.Ordinal))
                {
                    rounds[i] = rounds[i] with { Count = Scaled(rounds[i].Count, modifiers.AmmoScale) };
                }
            }
        }

        return PlayerLoadout.Of(weapons, rounds);
    }

    /// <summary>A count of rounds scaled down, never to nothing when there were some.</summary>
    /// <param name="count">The count.</param>
    /// <param name="scale">The scale, at most one.</param>
    /// <returns>The scaled count.</returns>
    public static int Scaled(int count, float scale) => count <= 0 ? count : Math.Max(1, (int)MathF.Ceiling(count * scale));

    private static void Rearm(
        List<LoadoutWeapon> weapons,
        List<LoadoutAmmo> rounds,
        MissionModifiers modifiers,
        int missionId,
        WeaponTypeRegistry roster,
        AmmoTypeRegistry ammunition)
    {
        IgiRandom random = ModifierRandom.For(modifiers.Seed, missionId, ModifierDraw.Loadout);
        HashSet<int> dropped = [];
        List<(string Weapon, int Magazines)> added = [];
        bool scavenger = modifiers.Loadout == LoadoutRandomizer.Scavenger;
        bool sidearm = false;
        for (int i = weapons.Count - 1; i >= 0; i--)
        {
            LoadoutWeapon weapon = weapons[i];
            bool pistol = Igi1LevelModifiers.Pistols.Contains(weapon.WeaponId);
            if (!pistol && !Traded.Contains(weapon.WeaponId))
            {
                continue;
            }

            Calibre(roster, weapon.WeaponId, dropped);
            if (scavenger && !pistol)
            {
                weapons.RemoveAt(i);
                continue;
            }

            string chosen = ModifierRandom.Pick(random, pistol ? Igi1LevelModifiers.Pistols : LongGuns);
            sidearm |= pistol;
            weapons[i] = weapon with { TaskType = "Gun", WeaponId = chosen };
            added.Add((chosen, scavenger ? 3 : 4));
        }

        if (scavenger && !sidearm)
        {
            string chosen = ModifierRandom.Pick(random, Igi1LevelModifiers.Pistols);
            weapons.Add(new LoadoutWeapon("Gun", chosen, 0));
            added.Add((chosen, 3));
        }

        // The rounds of the guns taken away go with them; each gun handed out brings its own.
        rounds.RemoveAll(a => ammunition.TryGetByScriptId(a.AmmoId, out AmmoType type) && dropped.Contains(type.CalibreId));
        foreach ((string weapon, int magazines) in added)
        {
            if (roster.TryGetByScriptId(weapon, out WeaponType type)
                && ammunition.TryGetByCalibre(type.CalibreId, out AmmoType ammo))
            {
                int count = Math.Max(1, type.RoundsPerClip) * magazines;
                int at = rounds.FindIndex(a => string.Equals(a.AmmoId, ammo.ScriptId, StringComparison.Ordinal));
                if (at >= 0)
                {
                    rounds[at] = rounds[at] with { Count = rounds[at].Count + count };
                }
                else
                {
                    rounds.Add(new LoadoutAmmo(ammo.ScriptId, count));
                }
            }
        }
    }

    private static void Calibre(WeaponTypeRegistry roster, string weapon, HashSet<int> into)
    {
        if (roster.TryGetByScriptId(weapon, out WeaponType type) && type.CalibreId >= 0)
        {
            into.Add(type.CalibreId);
        }
    }
}
