using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Sprites;

namespace OpenIGI.Presentation;

/// <summary>
/// A title's picture of each of its weapons, read from its own files for whatever draws a weapon outside a mission's display --
/// the menu's carried kit. The pictures are the ones the title's HUD and the kill feed draw.
/// </summary>
public interface IWeaponPictures
{
    /// <summary>Gets a value indicating whether the title's weapon pictures point left, muzzle first.</summary>
    bool FacesLeft { get; }

    /// <summary>Gets a weapon's picture.</summary>
    /// <param name="weaponKey">The weapon's key: its script id.</param>
    /// <returns>The picture, or <see langword="null"/> where the title has none for it or its files could not be read.</returns>
    SpriteAsset? Picture(string weaponKey);
}

/// <summary>What a title needs to read its weapons' pictures.</summary>
/// <param name="FileSystem">The game's files.</param>
public readonly record struct WeaponPicturesRequest(VirtualFileSystem FileSystem);
