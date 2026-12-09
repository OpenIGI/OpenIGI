using OpenIGI.Presentation;
using OpenIGI.Presentation.Hud.Remastered;
using OpenIGI.UI.Kit;

namespace OpenIGI.Host.Menu;

/// <summary>
/// The played game's weapon pictures as the menu draws them: each the kill feed's white silhouette, pointing right, made the
/// first time it is asked for and kept until the game played changes or the menu is let go.
/// </summary>
/// <param name="pictures">Makes and lets go the menu's pictures.</param>
/// <param name="art">The played game's weapon pictures; null where it has none.</param>
internal sealed class WeaponPictures(MenuPictureLoader pictures, Func<IWeaponPictures?> art) : IDisposable
{
    private readonly Dictionary<string, UiPicture?> _known = new(StringComparer.Ordinal);
    private string? _title;
    private IWeaponPictures? _art;

    /// <summary>Gets a weapon's picture.</summary>
    /// <param name="title">The game played, by id.</param>
    /// <param name="weaponKey">The weapon's key: its script id.</param>
    /// <returns>The picture, or <see langword="null"/> where the game has none for it.</returns>
    public UiPicture? Get(string title, string weaponKey)
    {
        if (_title != title)
        {
            Dispose();
            _title = title;
            _art = art();
        }

        if (!_known.TryGetValue(weaponKey, out UiPicture? picture))
        {
            picture = _art?.Picture(weaponKey) is { } asset && HudSilhouettes.FirstFrame(asset, mirror: _art.FacesLeft) is { } image
                ? pictures.Make(image)
                : null;
            _known[weaponKey] = picture;
        }

        return picture;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (UiPicture? picture in _known.Values)
        {
            if (picture is { } made)
            {
                pictures.Release(made);
            }
        }

        _known.Clear();
        _title = null;
        _art = null;
    }
}
