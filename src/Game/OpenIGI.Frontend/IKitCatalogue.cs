using OpenIGI.Game.Weapons;
using OpenIGI.UI.Kit;

namespace OpenIGI.Frontend;

/// <summary>A weapon of the running game, as the menu shows one carried.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Category">What kind of weapon it is: a gun with a clip, a thing counted, or a tool.</param>
/// <param name="Calibre">The calibre it fires, which spare rounds are matched to it by; 0 for none.</param>
/// <param name="Picture">Its picture as the kill feed draws it, a white silhouette pointing right; null where there is none.</param>
public sealed record KitWeapon(string Name, WeaponCategory Category, int Calibre, UiPicture? Picture);

/// <summary>An ammunition of the running game, as the menu shows one carried.</summary>
/// <param name="Name">Its calibre's name.</param>
/// <param name="Calibre">Its calibre, which the weapons that fire it name.</param>
public sealed record KitAmmo(string Name, int Calibre);

/// <summary>The running game's weapons and ammunition by id, for the menu to show a carried kit.</summary>
public interface IKitCatalogue
{
    /// <summary>Gets a weapon.</summary>
    /// <param name="id">The weapon's id.</param>
    /// <returns>The weapon, or <see langword="null"/> where the game does not know it.</returns>
    KitWeapon? Weapon(int id);

    /// <summary>Gets an ammunition.</summary>
    /// <param name="id">The ammunition's id.</param>
    /// <returns>The ammunition, or <see langword="null"/> where the game does not know it.</returns>
    KitAmmo? Ammo(int id);
}
