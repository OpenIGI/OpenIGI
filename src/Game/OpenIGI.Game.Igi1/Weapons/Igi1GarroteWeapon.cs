using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Igi1.Weapons;

/// <summary>
/// The garrote, as a weapon the player carries: in the cycle and the wheel like any other, held as the knife is held, and used from
/// behind a soldier (<see cref="CloseCombat.CloseCombatMove.Garrote"/>) rather than fired. <b>Not retail.</b>
/// </summary>
/// <remarks>In first person it is held ready in both fists (<see cref="Player.Igi1GarroteViewClips"/>); its model is drawn taut between them.</remarks>
public static class Igi1GarroteWeapon
{
    /// <summary>Its weapon id, past the retail roster's and the bomb's.</summary>
    public const int Id = 201;

    /// <summary>Its script id.</summary>
    public const string ScriptId = "WEAPON_ID_GARROTE";

    /// <summary>Finds a weapon by id in the roster, or the garrote, which is not in it.</summary>
    /// <param name="roster">The roster.</param>
    /// <param name="weaponId">The id.</param>
    /// <param name="weapon">Receives the weapon.</param>
    /// <returns>Whether it was found.</returns>
    public static bool TryResolve(WeaponTypeRegistry roster, int weaponId, out WeaponType weapon)
    {
        ArgumentNullException.ThrowIfNull(roster);
        if (roster.TryGet(weaponId, out weapon))
        {
            return true;
        }

        if (weaponId == Id && roster.Weapons.FirstOrDefault(static w => w.Category == WeaponCategory.Knife) is { } knife)
        {
            weapon = From(knife);
            return true;
        }

        return false;
    }

    /// <summary>Makes the weapon: held in both fists in first person, the body's torso as the knife's.</summary>
    /// <param name="knife">The roster's knife.</param>
    /// <returns>The garrote.</returns>
    public static WeaponType From(WeaponType knife)
    {
        ArgumentNullException.ThrowIfNull(knife);
        return new WeaponType
        {
            WeaponId = Id,
            ScriptId = ScriptId,
            DisplayName = "GARROTE",
            Description = "A wire with two grips. From behind a soldier, use takes him by the throat.",
            Category = WeaponCategory.Garrote,
            AmmoDisplay = AmmoDisplayType.None,
            CalibreId = -1,
            GunModel = string.Empty,
            StandAnimation = Player.Igi1GarroteViewClips.Stand,
            MoveAnimation = Player.Igi1GarroteViewClips.Move,
            FireAnimation1 = -1,
            FireAnimation2 = -1,
            FireAnimation3 = -1,
            ReloadAnimation = -1,
            UpperBodyStandAnimation = knife.UpperBodyStandAnimation,
            UpperBodyWalkAnimation = knife.UpperBodyWalkAnimation,
            UpperBodyRunAnimation = knife.UpperBodyRunAnimation,
            UpperBodyCrouchAnimation = knife.UpperBodyCrouchAnimation,
            UpperBodyCrouchRunAnimation = knife.UpperBodyCrouchRunAnimation,
            UpperBodyFireAnimation = -1,
            UpperBodyReloadAnimation = -1,
            SelectableWhenEmpty = true,
            Index = -1,
        };
    }
}
