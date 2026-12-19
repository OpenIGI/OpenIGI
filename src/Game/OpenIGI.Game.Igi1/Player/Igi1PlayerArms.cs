using OpenIGI.Game.Hardcore;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>
/// The player armed with a given set of guns, the rounds in each clip, its loose rounds and the gun in its hand -- and that set
/// read back off it. A save game puts the player back as it was this way, and so does a hardcore run's next mission.
/// </summary>
public static class Igi1PlayerArms
{
    /// <summary>What the player carries now, and the health it has left.</summary>
    /// <param name="rig">The player's rig.</param>
    /// <param name="life">Its life.</param>
    /// <returns>The kit.</returns>
    public static CarriedKit Capture(PlayerCamera rig, Igi1PlayerLife life)
    {
        ArgumentNullException.ThrowIfNull(rig);
        ArgumentNullException.ThrowIfNull(life);
        PlayerWeapons? weapons = rig.Weapons;
        return CarriedKit.Of(
            (weapons?.Carried ?? []).Select(static c => new CarriedGun(c.Weapon.WeaponId, c.Gun.State.RoundsInClip)),
            (weapons?.Ammunition.Contents ?? new Dictionary<int, int>()).Select(static p => new CarriedAmmo(p.Key, p.Value)),
            weapons?.WantedWeaponId ?? -1,
            life.Health.RemainingFraction);
    }

    /// <summary>Arms the player afresh: everything it held let go, then each gun carried with its clip's rounds, the loose rounds
    /// added, and the gun in hand asked for.</summary>
    /// <param name="rig">The player's rig.</param>
    /// <param name="guns">The guns, first picked up first.</param>
    /// <param name="ammunition">The loose rounds.</param>
    /// <param name="inHand">The gun in hand, by weapon id; -1 leaves it to the weapon cycle.</param>
    /// <param name="weaponTypes">The game's weapons.</param>
    /// <param name="ammoTypes">The game's ammunition, each gun's rounds found by its calibre.</param>
    /// <returns>Whether it carries anything.</returns>
    public static bool Arm(
        PlayerCamera rig,
        IEnumerable<CarriedGun> guns,
        IEnumerable<CarriedAmmo> ammunition,
        int inHand,
        WeaponTypeRegistry weaponTypes,
        AmmoTypeRegistry? ammoTypes)
    {
        ArgumentNullException.ThrowIfNull(rig);
        ArgumentNullException.ThrowIfNull(guns);
        ArgumentNullException.ThrowIfNull(ammunition);
        ArgumentNullException.ThrowIfNull(weaponTypes);
        if (rig.Weapons is not { } weapons)
        {
            return false;
        }

        // Out of death first, when the level it is armed in had killed it: only a living hand is armed.
        rig.ReviveWeapons();
        weapons.Disarm();
        foreach (CarriedGun carried in guns)
        {
            if (!Weapons.Igi1GarroteWeapon.TryResolve(weaponTypes, carried.Weapon, out WeaponType type))
            {
                continue;
            }

            AmmoType? ammo = ammoTypes is { } table && table.TryGetByCalibre(type.CalibreId, out AmmoType found) ? found : null;
            if (rig.Carry(type, ammo) && weapons.Carried.Count > 0 && weapons.Carried[^1].Gun is { } gun && gun.Weapon.WeaponId == carried.Weapon)
            {
                gun.State.RoundsInClip = carried.Rounds;
            }
        }

        foreach (CarriedAmmo loose in ammunition)
        {
            weapons.Ammunition.Add(loose.Ammo, loose.Count - weapons.Ammunition.Count(loose.Ammo));
        }

        if (inHand >= 0)
        {
            weapons.RequestWeapon(inHand);
        }

        return weapons.Carried.Count > 0;
    }
}
