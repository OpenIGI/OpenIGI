using OpenIGI.Engine.Vfs;
using OpenIGI.Frontend;
using OpenIGI.Game.Weapons;
using OpenIGI.Presentation;
using OpenIGI.Presentation.Hud.Remastered;
using OpenIGI.Presentation.Igi1;
using OpenIGI.TestSupport;
using OpenIGI.UI.Kit;
using OpenIGI.UI.Skia;

namespace OpenIGI.Frontend.Tests;

/// <summary>
/// The kit pages' weapons and rounds: a handful of Project I.G.I.'s, each with its real picture where the game's files are on
/// this machine, cut the way the game cuts them for the menu.
/// </summary>
/// <param name="images">Makes the pictures.</param>
internal sealed class FakeKitCatalogue(SkiaImageStore images) : IKitCatalogue
{
    private static readonly Dictionary<int, (string Key, string Name, WeaponCategory Category, int Calibre)> Weapons = new()
    {
        [1] = ("WEAPON_ID_BINOCULARS", "Binoculars", WeaponCategory.Binocular, 0),
        [2] = ("WEAPON_ID_MP5SD", "Mp5 SD3", WeaponCategory.Gun, 919),
        [3] = ("WEAPON_ID_GLOCK", "Glock 17", WeaponCategory.Pistol, 919),
        [4] = ("WEAPON_ID_KNIFE", "Knife", WeaponCategory.Knife, 0),
        [5] = ("WEAPON_ID_MINIMI", "Minimi", WeaponCategory.Gun, 556),
        [6] = ("WEAPON_ID_GRENADE", "Grenade", WeaponCategory.Grenade, 10000),
        [7] = ("WEAPON_ID_MEDIPACK", "Medipack", WeaponCategory.Medipack, 10005),
    };

    private static readonly Dictionary<int, int> AmmoCalibres = new() { [1] = 556, [2] = 919, [3] = 10000, [4] = 12, [5] = 10005 };

    private readonly Dictionary<int, UiPicture?> _pictures = [];
    private IWeaponPictures? _art;
    private bool _opened;

    /// <summary>The kit of the user's own run, with a grenade, a medipack and shells for no gun added.</summary>
    public static OpenIGI.Game.Hardcore.CarriedKit Sample(float health) =>
        OpenIGI.Game.Hardcore.CarriedKit.Of(
            [new(1, 0), new(2, 11), new(3, 17), new(4, 0), new(5, 100), new(6, 1), new(7, 1)],
            [new(1, 100), new(2, 49), new(3, 2), new(4, 16)],
            3,
            health);

    /// <inheritdoc/>
    public KitWeapon? Weapon(int id) =>
        Weapons.TryGetValue(id, out var weapon) ? new KitWeapon(weapon.Name, weapon.Category, weapon.Calibre, Picture(id, weapon.Key)) : null;

    /// <inheritdoc/>
    public KitAmmo? Ammo(int id) =>
        AmmoCalibres.TryGetValue(id, out int calibre) ? new KitAmmo(Calibres.Name(calibre, null), calibre) : null;

    private UiPicture? Picture(int id, string key)
    {
        if (!_pictures.TryGetValue(id, out UiPicture? picture))
        {
            picture = Art()?.Picture(key) is { } asset && HudSilhouettes.FirstFrame(asset, _art!.FacesLeft) is { } image
                ? new UiPicture(images.CreateImage(image.Width, image.Height, image.GetLevel(0)), image.Width, image.Height)
                : null;
            _pictures[id] = picture;
        }

        return picture;
    }

    private IWeaponPictures? Art()
    {
        if (!_opened)
        {
            _opened = true;
            if (GameData.IsAvailable)
            {
                VirtualFileSystem files = new();
                files.RegisterDevice(new LocalFileDevice(GameData.RequireRoot()));
                _art = new Igi1PresentationProvider().Presenters.Create<WeaponPicturesRequest, IWeaponPictures>(new WeaponPicturesRequest(files));
            }
        }

        return _art;
    }
}
